using System.Text;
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

/// <summary>D112 a unei luni, cum o vede contabilul înainte să descarce fișierul.</summary>
/// <param name="Luna">Luna declarației; lipsește când nicio lună nu e calculată încă.</param>
/// <param name="LuniCalculate">Lunile calculate în acest program, de la cea mai nouă (pentru alegere).</param>
/// <param name="SePoateDescarca">Nu e nicio problemă: ANAF ar primi fișierul.</param>
/// <param name="Asigurati">Persoanele declarate (CNP-uri).</param>
/// <param name="Salariati">Persoanele cu contract de muncă (B_sal).</param>
public sealed record D112Dto(DateOnly? Luna, List<DateOnly> LuniCalculate, DateTimeOffset? DataCalcul, bool SePoateDescarca, string NumeFisier,
    IdentitateD112Dto? Spital, int Asigurati, int Salariati, decimal FondSalarii, List<ObligatieD112Dto> Obligatii, decimal TotalPlata,
    List<ProblemaDto> Probleme);

/// <summary>
/// Declarația D112 a unei luni calculate: se face din datele lunii, cu același calcul ca „Calculează luna”, și se verifică
/// cu regulile ANAF și cu schema. Dacă datele s-au schimbat după calcul, declarația nu s-ar potrivi cu statul de plată,
/// deci se cere un calcul nou. Fișierul se dă doar fără probleme.
/// </summary>
public sealed class ServiciuD112(SalariiDbContext db, ProtectieCnp protectie, SpitalCatalogD112 spital)
{
    /// <summary>CUI-ul fără „RO” (atributul plătitorilor de TVA) și fără spații: în D112 se scriu doar cifrele.</summary>
    private readonly string _cui = CuiFaraRo(spital.Cui);

    public static string CuiFaraRo(string cui)
    {
        string c = string.Concat(cui.Where(ch => !char.IsWhiteSpace(ch)));
        return c.StartsWith("RO", StringComparison.OrdinalIgnoreCase) ? c[2..] : c;
    }

    /// <summary>Tipul problemelor „calculul păstrat nu mai e la zi”.</summary>
    public const string TipCalculVechi = "Luna nu e calculată la zi";

    /// <summary>Rezultatele aduse din programul vechi (istoric) nu au datele din care se face D112.</summary>
    private const string VersiuneProgramVechi = "program vechi";

    public D112Dto Rezumat(DateOnly? luna = null)
    {
        var luni = LuniCalculate();
        if (luna is null && luni.Count == 0)
        {
            return new D112Dto(null, luni, null, false, "", null, 0, 0, 0, [], 0, []);
        }
        var d = Pregateste(luna, luni);
        var a = d.Declaratie?.Angajator;
        var i = d.Declaratie?.Identitate;
        var x = d.Declaratie;
        return new D112Dto(d.Luna, luni, d.DataCalcul, d.Probleme.Count == 0 && x is not null, NumeFisier(d.Luna),
            x is null || i is null ? null : new IdentitateD112Dto(i.Cif, i.Den, i.Caen,
                NomenclatoareAnaf.CaseSanatate.FirstOrDefault(c => c.Cod == i.CasaAng)?.Denumire ?? i.CasaAng, i.AdrSoc,
                $"{x.NumeDeclar} {x.PrenumeDeclar}".Trim(), x.FunctieDeclar),
            x?.Asigurati.Count ?? 0, a?.B.B_sal ?? 0, a?.B.B_brutSalarii ?? 0,
            a?.A.Where(o => o.A_datorat != 0).Select(o => new ObligatieD112Dto(o.A_codOblig,
                NomenclatoareAnaf.ObligatiiPlata.FirstOrDefault(n => n.Cod == o.A_codOblig)?.Denumire ?? "", o.A_datorat, o.A_plata)).ToList() ?? [],
            a?.TotalPlata_A ?? 0, d.Probleme);
    }

    /// <summary>Fișierul XML pentru ANAF (UTF-8); doar pentru o declarație fără probleme.</summary>
    public (string Nume, byte[] Continut) Fisier(DateOnly? luna = null)
    {
        var d = Pregateste(luna, LuniCalculate());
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
        return (NumeFisier(d.Luna), flux.ToArray());
    }

    private string NumeFisier(DateOnly luna) => $"D112_{_cui}_{luna:yyyy}_{luna:MM}.xml";

    private List<DateOnly> LuniCalculate() =>
        db.Rezultate.AsNoTracking().Where(r => !r.VersiuneMotor.StartsWith(VersiuneProgramVechi))
            .Select(r => r.Luna).Distinct().OrderByDescending(l => l).ToList();

    private sealed record Pregatire(DateOnly Luna, DateTimeOffset? DataCalcul, DeclaratieD112? Declaratie, List<ProblemaDto> Probleme);

    private Pregatire Pregateste(DateOnly? luna, List<DateOnly> luni)
    {
        var l = luna is { } z ? LuniSpital.PrimaZiDinLuna(z) : luni[0];
        if (!luni.Contains(l))
        {
            throw new CerereInvalidaException($"Luna {l:MM.yyyy} nu e calculată în acest program; D112 se face după „Calculează luna”.");
        }
        var calcul = new ServiciuCalcul(db, protectie);
        var rulare = calcul.Ruleaza(l);
        var probleme = rulare.Probleme.Where(p => p.Grava || p.Tip == VerificareD112.TipProbleme).ToList();
        probleme.AddRange(CalculVechi(l, rulare, calcul.Nume()));

        DeclaratieD112? declaratie = null;
        try
        {
            var p = rulare.Conversie.Parametri;
            var asigurati = CalculD112.Asigurati(ServiciuCalcul.ContracteD112(rulare.Conversie, rulare.Active, rulare.Intrari, rulare.Rezultat), p);
            declaratie = rulare.Conversie.DeclaratieD112(_cui, spital.Denumire, spital.Adresa, CalculD112.Angajator(asigurati, p), asigurati);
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
        return new Pregatire(l, dataCalcul, declaratie, probleme);
    }

    /// <summary>
    /// Sumele de acum față de cele păstrate la ultimul calcul (statul de plată): D112 trebuie să declare ce s-a plătit.
    /// Într-o lună deschisă, o diferență înseamnă date schimbate după calcul; într-una închisă nu ar trebui să existe.
    /// </summary>
    private IEnumerable<ProblemaDto> CalculVechi(DateOnly l, ServiciuCalcul.Rulare rulare, Dictionary<long, string> nume)
    {
        var marci = rulare.Date.Contracte.ToDictionary(c => c.Id, c => c.Marca);
        var pastrate = db.Rezultate.AsNoTracking().Where(r => r.Luna == l).AsEnumerable()
            .Where(r => marci.ContainsKey(r.ContractId))
            .ToDictionary(r => marci[r.ContractId], r => (r.VenitBrut, r.Cas, r.Cass, r.Impozit, r.DePlata));
        var acum = rulare.Rezultat.Rezultate.ToDictionary(r => r.Marca,
            r => (r.VenitBrut, r.Contributii.Cas, r.Contributii.Cass, r.Contributii.Impozit, r.Plata.DePlata));
        bool inchisa = db.Luni.AsNoTracking().Any(x => x.Luna == l && x.Inchisa);
        string mesaj = inchisa
            ? "Luna e închisă, dar calculul de acum nu mai dă aceleași sume ca la închidere. Anunțați administratorul programului."
            : "Datele s-au schimbat după ultimul calcul al lunii. Calculați luna din nou, ca declarația să fie la fel cu statul de plată.";
        foreach (long marca in pastrate.Keys.Union(acum.Keys).Order())
        {
            if (!pastrate.TryGetValue(marca, out var vechi) || !acum.TryGetValue(marca, out var nou) || vechi != nou)
            {
                yield return new ProblemaDto(marca, nume.GetValueOrDefault(marca, ""), TipCalculVechi, mesaj, false);
            }
        }
    }
}
