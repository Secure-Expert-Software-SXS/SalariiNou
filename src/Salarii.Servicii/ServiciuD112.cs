using System.Text;
using System.Text.Json;
using System.Xml;
using Microsoft.EntityFrameworkCore;
using Salarii.Calcul.D112;
using Salarii.Date;
using Salarii.Domeniu;

namespace Salarii.Servicii;

/// <summary>Datele spitalului din catalog (nu sunt în baza spitalului): CUI-ul, denumirea și adresa.</summary>
public sealed record SpitalCatalogD112(string Cui, string Denumire, string Adresa);

public sealed record ObligatieD112Dto(string Cod, string Denumire, decimal Datorat, decimal DePlata);

public sealed record IdentitateD112Dto(string Cui, string Denumire, string CodCaen, string CasaSanatate, string Adresa, string Declarant,
    string FunctieDeclarant);

/// <summary>O D112 descărcată din program pentru lună (cea mai nouă prima).</summary>
public sealed record DescarcareD112Dto(DateTimeOffset Data, bool Rectificativa, int? TipRec, string Utilizator, string NumeFisier, decimal TotalPlata);

/// <summary>Ce schimbă rectificativa față de declarația descărcată înainte, pe persoane.</summary>
/// <param name="Fel">„Adaugat”, „Scos”, „CnpCorectat”, „NumeCorectat”, „DateSchimbate”.</param>
public sealed record SchimbareD112Dto(long Marca, string Nume, string Fel, string Mesaj);

/// <summary>O obligație de plată în declarația de dinainte și în cea de acum (doar cele care diferă).</summary>
public sealed record DiferentaObligatieD112Dto(string Cod, string Denumire, decimal Inainte, decimal Acum);

/// <summary>Motivul unei rectificative, pentru alegere (null = rectificativă obișnuită).</summary>
public sealed record MotivRectificativaDto(int? Cod, string Denumire);

/// <summary>D112 a unei luni, cum o vede contabilul înainte să descarce fișierul.</summary>
/// <param name="Luna">Luna declarației; lipsește când nicio lună nu e calculată încă.</param>
/// <param name="LuniCalculate">Lunile calculate în acest program, de la cea mai nouă (pentru alegere).</param>
/// <param name="SePoateDescarca">Nu e nicio problemă: ANAF ar primi fișierul.</param>
/// <param name="Asigurati">Persoanele declarate (CNP-uri).</param>
/// <param name="Salariati">Persoanele cu contract de muncă (B_sal).</param>
/// <param name="Rectificativa">Declarația arătată și descărcată e rectificativă (aleasă, sau implicit după o descărcare).</param>
/// <param name="Descarcari">D112 descărcate din program pentru luna aceasta, cea mai nouă prima.</param>
/// <param name="ComparatCu">La rectificativă: descărcarea cu care se compară (cea mai nouă).</param>
public sealed record D112Dto(DateOnly? Luna, List<DateOnly> LuniCalculate, DateTimeOffset? DataCalcul, bool SePoateDescarca, string NumeFisier,
    IdentitateD112Dto? Spital, int Asigurati, int Salariati, decimal FondSalarii, List<ObligatieD112Dto> Obligatii, decimal TotalPlata,
    List<ProblemaDto> Probleme)
{
    public bool Rectificativa { get; init; }
    public int? TipRec { get; init; }
    public List<MotivRectificativaDto> MotiveRectificativa { get; init; } = [];
    public List<DescarcareD112Dto> Descarcari { get; init; } = [];
    public DescarcareD112Dto? ComparatCu { get; init; }
    public List<SchimbareD112Dto> Schimbari { get; init; } = [];
    public List<DiferentaObligatieD112Dto> DiferenteObligatii { get; init; } = [];
}

/// <summary>
/// Declarația D112 a unei luni calculate: se face din datele lunii, cu același calcul ca „Calculează luna”, și se verifică
/// cu regulile ANAF și cu schema. Dacă datele s-au schimbat după calcul, declarația nu s-ar potrivi cu statul de plată,
/// deci se cere un calcul nou. Fișierul se dă doar fără probleme.
/// </summary>
public sealed class ServiciuD112(SalariiDbContext db, ProtectieCnp protectie, SpitalCatalogD112 spital)
{
    /// <summary>CUI-ul fără „RO” (atributul plătitorilor de TVA) și fără spații: în D112 se scriu doar cifrele.</summary>
    private readonly string _cui = VerificareD112.CuiFaraRo(spital.Cui);

    /// <summary>Tipul problemelor „calculul păstrat nu mai e la zi”.</summary>
    public const string TipCalculVechi = "Luna nu e calculată la zi";

    /// <summary>Rezultatele aduse din programul vechi (istoric) nu au datele din care se face D112.</summary>
    internal const string VersiuneProgramVechi = "program vechi";

    /// <param name="rectificativa">Fără alegere: rectificativă dacă luna are deja o D112 descărcată din program.</param>
    /// <param name="tipRec">Motivul rectificativei (<see cref="RectificativaD112.Motive"/>); null = obișnuită.</param>
    public D112Dto Rezumat(DateOnly? luna = null, bool? rectificativa = null, int? tipRec = null)
    {
        var luni = LuniCalculate();
        if (luna is null && luni.Count == 0)
        {
            return new D112Dto(null, luni, null, false, "", null, 0, 0, 0, [], 0, []);
        }
        var d = Pregateste(luna, luni, rectificativa, tipRec);
        var a = d.Declaratie?.Angajator;
        var i = d.Declaratie?.Identitate;
        var x = d.Declaratie;
        var obligatii = a?.A.Where(o => o.A_datorat != 0).Select(o => new ObligatieD112Dto(o.A_codOblig,
            NomenclatoareAnaf.ObligatiiPlata.FirstOrDefault(n => n.Cod == o.A_codOblig)?.Denumire ?? "", o.A_datorat, o.A_plata)).ToList() ?? [];
        return new D112Dto(d.Luna, luni, d.DataCalcul, d.Probleme.Count == 0 && x is not null, NumeFisier(d.Luna, d.Rectificativa),
            x is null || i is null ? null : new IdentitateD112Dto(i.Cif, i.Den, i.Caen,
                NomenclatoareAnaf.CaseSanatate.FirstOrDefault(c => c.Cod == i.CasaAng)?.Denumire ?? i.CasaAng, i.AdrSoc,
                $"{x.NumeDeclar} {x.PrenumeDeclar}".Trim(), x.FunctieDeclar),
            x?.Asigurati.Count ?? 0, a?.B.B_sal ?? 0, a?.B.B_brutSalarii ?? 0, obligatii, a?.TotalPlata_A ?? 0, d.Probleme)
        {
            Rectificativa = d.Rectificativa,
            TipRec = d.TipRec,
            MotiveRectificativa = [new(null, "Rectificativă obișnuită (corectarea datelor declarate)"),
                .. RectificativaD112.Motive.Select(m => new MotivRectificativaDto(m.Key, m.Value))],
            Descarcari = d.Descarcari.Select(Dto).ToList(),
            ComparatCu = d.Rectificativa && d.Descarcari.Count > 0 ? Dto(d.Descarcari[0]) : null,
            Schimbari = d.Schimbari,
            DiferenteObligatii = d.Rectificativa && d.Descarcari.Count > 0 ? DiferenteObligatii(d.Descarcari[0], obligatii) : [],
        };
    }

    private static DescarcareD112Dto Dto(DeclaratieD112Descarcata x) =>
        new(x.Data, x.Rectificativa, x.TipRec, x.Utilizator, x.NumeFisier, x.TotalPlata);

    /// <summary>Obligațiile salvate la o descărcare.</summary>
    private sealed record ObligatieSalvata(string Cod, decimal Datorat, decimal DePlata);

    /// <summary>Un asigurat salvat la o descărcare (CNP-ul criptat cu cheia spitalului).</summary>
    private sealed record AsiguratSalvat(List<long> Marci, byte[] Cnp, string Nume, string Prenume, string Amprenta);

    private static List<DiferentaObligatieD112Dto> DiferenteObligatii(DeclaratieD112Descarcata anterior, List<ObligatieD112Dto> acum)
    {
        var inainte = (JsonSerializer.Deserialize<List<ObligatieSalvata>>(anterior.Obligatii) ?? []).ToDictionary(o => o.Cod, o => o.Datorat);
        var dupa = acum.ToDictionary(o => o.Cod, o => o.Datorat);
        return inainte.Keys.Union(dupa.Keys).Order(StringComparer.Ordinal)
            .Select(c => new DiferentaObligatieD112Dto(c, NomenclatoareAnaf.ObligatiiPlata.FirstOrDefault(n => n.Cod == c)?.Denumire ?? "",
                inainte.GetValueOrDefault(c), dupa.GetValueOrDefault(c)))
            .Where(x => x.Inainte != x.Acum).ToList();
    }

    private List<AsiguratDeclarat> Declarati(DeclaratieD112Descarcata x) =>
        (JsonSerializer.Deserialize<List<AsiguratSalvat>>(x.Asigurati) ?? [])
            .Select(a => new AsiguratDeclarat(a.Marci, protectie.Decripteaza(a.Cnp), a.Nume, a.Prenume, a.Amprenta)).ToList();

    private static string MesajSchimbare(FelSchimbareD112 fel) => fel switch
    {
        FelSchimbareD112.Adaugat => "nu era în declarația de dinainte; se adaugă.",
        FelSchimbareD112.Scos => "era în declarația de dinainte și nu mai apare; ANAF o scoate din declarație.",
        FelSchimbareD112.CnpCorectat => "CNP-ul s-a corectat; cel declarat înainte se trece în rectificativă drept „CNP anterior”.",
        FelSchimbareD112.NumeCorectat => "numele s-a corectat; cel declarat înainte se trece în rectificativă drept „nume anterior”.",
        _ => "datele declarate s-au schimbat (zile, sume, certificate medicale sau alte date ale contractului).",
    };

    /// <summary>
    /// Fișierul XML pentru ANAF (UTF-8); doar pentru o declarație fără probleme. Fiecare descărcare se ține minte, pentru
    /// rectificativele de mai târziu.
    /// </summary>
    public (string Nume, byte[] Continut) Fisier(DateOnly? luna = null, bool? rectificativa = null, int? tipRec = null)
    {
        var d = Pregateste(luna, LuniCalculate(), rectificativa, tipRec);
        if (d.Declaratie is null || d.Probleme.Count > 0)
        {
            throw new CerereInvalidaException(
                $"Declarația pe {d.Luna:MM.yyyy} are {d.Probleme.Count} {(d.Probleme.Count == 1 ? "greșeală" : "greșeli")}: reparați-le întâi "
                + "(lista e în ecranul D112), altfel ANAF n-ar primi fișierul.");
        }
        var setari = new XmlWriterSettings { Encoding = new UTF8Encoding(false), Indent = true };
        using var flux = new MemoryStream();
        using (var w = XmlWriter.Create(flux, setari))
        {
            FisierD112.Scrie(d.Declaratie).Save(w);
        }
        string nume = NumeFisier(d.Luna, d.Rectificativa);
        db.DeclaratiiD112.Add(new DeclaratieD112Descarcata
        {
            Luna = d.Luna,
            Rectificativa = d.Rectificativa,
            TipRec = d.TipRec,
            Data = DateTimeOffset.UtcNow,
            Utilizator = db.Utilizator,
            NumeFisier = nume,
            TotalPlata = d.Declaratie.Angajator.TotalPlata_A,
            Obligatii = JsonSerializer.Serialize(d.Declaratie.Angajator.A.Where(o => o.A_datorat != 0)
                .Select(o => new ObligatieSalvata(o.A_codOblig, o.A_datorat, o.A_plata))),
            Asigurati = JsonSerializer.Serialize(d.Declaratie.Asigurati.Select(RectificativaD112.Declarat)
                .Select(a => new AsiguratSalvat([.. a.Marci], protectie.Cripteaza(a.Cnp), a.Nume, a.Prenume, a.Amprenta))),
        });
        db.SaveChanges();
        return (nume, flux.ToArray());
    }

    private string NumeFisier(DateOnly luna, bool rectificativa) =>
        $"D112_{_cui}_{luna:yyyy}_{luna:MM}{(rectificativa ? "_rectificativa" : "")}.xml";

    private List<DateOnly> LuniCalculate() =>
        db.Rezultate.AsNoTracking().Where(r => !r.VersiuneMotor.StartsWith(VersiuneProgramVechi))
            .Select(r => r.Luna).Distinct().OrderByDescending(l => l).ToList();

    private sealed record Pregatire(DateOnly Luna, DateTimeOffset? DataCalcul, DeclaratieD112? Declaratie, List<ProblemaDto> Probleme,
        bool Rectificativa, int? TipRec, List<DeclaratieD112Descarcata> Descarcari, List<SchimbareD112Dto> Schimbari);

    private Pregatire Pregateste(DateOnly? luna, List<DateOnly> luni, bool? rectificativa = null, int? tipRec = null)
    {
        var l = luna is { } z ? LuniSpital.PrimaZiDinLuna(z) : luni[0];
        if (!luni.Contains(l))
        {
            throw new CerereInvalidaException($"Luna {l:MM.yyyy} nu e calculată în acest program; D112 se face după „Calculează luna”.");
        }
        var descarcari = db.DeclaratiiD112.AsNoTracking().Where(x => x.Luna == l).OrderByDescending(x => x.Id).ToList();
        bool rect = rectificativa ?? descarcari.Count > 0;
        if (tipRec is { } t && (!rect || !RectificativaD112.Motive.ContainsKey(t)))
        {
            throw new CerereInvalidaException("Motivul ales nu e unul dintre cei ai unei rectificative; alegeți din listă.");
        }
        var calcul = new ServiciuCalcul(db, protectie);
        var rulare = calcul.Ruleaza(l);
        var probleme = rulare.Probleme.Where(p => p.Grava || p.Tip == VerificareD112.TipProbleme).ToList();
        probleme.AddRange(CalculVechi(l, rulare, calcul.Nume()));

        DeclaratieD112? declaratie = null;
        var schimbari = new List<SchimbareD112Dto>();
        try
        {
            var p = rulare.Conversie.Parametri;
            var asigurati = CalculD112.Asigurati(ServiciuCalcul.ContracteD112(rulare.Conversie, rulare.Active, rulare.Intrari, rulare.Rezultat), p);
            declaratie = rulare.Conversie.DeclaratieD112(_cui, spital.Denumire, spital.Adresa, CalculD112.Angajator(asigurati, p), asigurati);
            if (rect)
            {
                // Rectificativa înlocuiește toată declarația; cu cea descărcată înainte se află ce s-a corectat.
                var anteriori = descarcari.Count > 0 ? Declarati(descarcari[0]) : [];
                declaratie = declaratie with { DRec = 1, TipRec = tipRec, Asigurati = RectificativaD112.CuDateAnterioare(asigurati, anteriori) };
                if (descarcari.Count > 0)
                {
                    schimbari = RectificativaD112.Schimbari(asigurati, anteriori)
                        .Select(s => new SchimbareD112Dto(s.Marca, s.Nume, s.Fel.ToString(), MesajSchimbare(s.Fel))).ToList();
                }
            }
            probleme.InsertRange(0, VerificareD112.ProblemeIdentitate(declaratie)
                .Select(m => new ProblemaDto(0, "Spitalul", VerificareD112.TipIdentitate, m, false)));
        }
        catch (InvalidOperationException e)
        {
            // Mesajul e deja în lista lunii (ServiciuCalcul.ProblemeD112); aici doar nu se mai face declarația.
            if (!probleme.Any(p => p.Tip == VerificareD112.TipProbleme && p.Marca == 0))
            {
                probleme.Add(new ProblemaDto(0, "Spitalul", VerificareD112.TipProbleme, $"Declarația D112 nu s-a putut calcula: {e.Message}", false));
            }
        }
        var dataCalcul = db.Rezultate.AsNoTracking().Where(r => r.Luna == l).Max(r => (DateTimeOffset?)r.DataCalcul);
        return new Pregatire(l, dataCalcul, declaratie, probleme, rect, rect ? tipRec : null, descarcari, schimbari);
    }

    /// <summary>
    /// Sumele de acum față de cele păstrate la ultimul calcul (statul de plată): D112 trebuie să declare ce s-a plătit.
    /// Într-o lună deschisă, o diferență înseamnă date schimbate după calcul; într-una închisă nu ar trebui să existe.
    /// </summary>
    private IEnumerable<ProblemaDto> CalculVechi(DateOnly l, ServiciuCalcul.Rulare rulare, Dictionary<long, string> nume)
    {
        bool inchisa = db.Luni.AsNoTracking().Any(x => x.Luna == l && x.Inchisa);
        string mesaj = inchisa
            ? "Luna e închisă, dar calculul de acum nu mai dă aceleași sume ca la închidere. Anunțați administratorul programului."
            : "Datele s-au schimbat după ultimul calcul al lunii. Calculați luna din nou, ca declarația să fie la fel cu statul de plată.";
        return new ServiciuCalcul(db, protectie).MarciSchimbate(l, rulare)
            .Select(marca => new ProblemaDto(marca, nume.GetValueOrDefault(marca, ""), TipCalculVechi, mesaj, false));
    }
}
