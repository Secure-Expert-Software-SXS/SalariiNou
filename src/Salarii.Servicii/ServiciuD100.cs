using System.Text;
using System.Xml;
using Salarii.Calcul;
using Salarii.Calcul.D100;
using Salarii.Calcul.D112;
using Salarii.Date;
using Salarii.Domeniu;
using Salarii.Servicii.Contabilitate;

namespace Salarii.Servicii;

/// <summary>Socoteala vărsământului, cum o vede contabilul (aceleași cifre ca lista lunară „Vărsământul pentru persoanele cu handicap”).</summary>
/// <param name="SubPrag">Spitalul are sub <paramref name="PragAngajati"/> angajați: nu datorează vărsământul.</param>
public sealed record FondHandicapDto(decimal NumarMediuAngajati, decimal NumarMediuCuHandicap, decimal PragAngajati, bool SubPrag,
    decimal ProcentAngajati, decimal LocuriObligatorii, decimal LocuriNeocupate, decimal SalariuMinim, decimal Suma);

/// <summary>D100 a unei luni (obligația 810), cum o vede contabilul înainte să descarce fișierul.</summary>
/// <param name="Luna">Luna declarației; lipsește când nicio lună nu e calculată încă.</param>
/// <param name="SePoateDescarca">Există o sumă de plată și nicio problemă: ANAF ar primi fișierul.</param>
/// <param name="Fond">Socoteala lunii; lipsește dacă baza nu are parametrii vărsământului.</param>
public sealed record D100Dto(DateOnly? Luna, List<DateOnly> LuniCalculate, bool SePoateDescarca, string NumeFisier,
    string Cui, string Denumire, string Adresa, string Declarant, string FunctieDeclarant, FondHandicapDto? Fond,
    string Scadenta, string NumarEvidenta, List<ProblemaDto> Probleme);

/// <summary>
/// Declarația D100 a unei luni calculate, pentru vărsământul spitalului pentru persoanele cu handicap neîncadrate (Legea
/// 448/2006, art. 78). Suma e aceeași ca în nota contabilă și în lista lunară: se socotește din datele lunii (contracte,
/// concedii fără plată, calendar), nu din rezultatele calculului. Fișierul se dă doar fără probleme și când e ceva de plată.
/// </summary>
public sealed class ServiciuD100(SalariiDbContext db, ProtectieCnp protectie, SpitalCatalogD112 spital)
{
    /// <summary>CUI-ul fără „RO” și fără spații (în D100 se scriu doar cifrele).</summary>
    private readonly string _cui = VerificareD112.CuiFaraRo(spital.Cui);

    /// <summary>Tipul problemelor cu datele spitalului (CUI, adresa, declarantul).</summary>
    public const string TipIdentitate = "Datele spitalului pentru D100";

    public D100Dto Rezumat(DateOnly? luna = null)
    {
        var luni = SumeLuna.LuniCalculate(db);
        if (luna is null && luni.Count == 0)
        {
            return new D100Dto(null, luni, false, "", "", "", "", "", "", null, "", "", []);
        }
        var (l, d, fond, probleme) = Pregateste(luna, luni);
        var o = d.Obligatii[0];
        var p = fond?.Parametri;
        return new D100Dto(l, luni, probleme.Count == 0 && o.SumaDat > 0, NumeFisier(l), d.Cui, d.Den, d.Adresa,
            $"{d.NumeDeclar} {d.PrenumeDeclar}".Trim(), d.FunctieDeclar,
            fond is null || p is null ? null : new FondHandicapDto(fond.NumarMediuAngajati, fond.NumarMediuCuHandicap, p.PragAngajati,
                fond.SubPrag, p.ProcentAngajati, fond.LocuriObligatorii, fond.LocuriNeocupate,
                Rotunjire.LaLeu(p.SalariuMinim * p.ProcentSalariuMinim / 100), fond.Suma),
            o.Scadenta.ToString("dd.MM.yyyy"), o.NrEvid, probleme);
    }

    /// <summary>Fișierul XML pentru ANAF (UTF-8); doar pentru o declarație fără probleme, cu o sumă de plată.</summary>
    public (string Nume, byte[] Continut) Fisier(DateOnly? luna = null)
    {
        var (l, d, _, probleme) = Pregateste(luna, SumeLuna.LuniCalculate(db));
        if (probleme.Count > 0)
        {
            throw new CerereInvalidaException(
                $"Declarația D100 pe {l:MM.yyyy} are {probleme.Count} {(probleme.Count == 1 ? "greșeală" : "greșeli")}: reparați-le întâi "
                + "(lista e în ecranul D100), altfel ANAF n-ar primi fișierul.");
        }
        if (d.Obligatii[0].SumaDat <= 0)
        {
            throw new CerereInvalidaException($"Pe {l:MM.yyyy} spitalul nu datorează vărsământul pentru persoanele cu handicap: "
                + "nu e nimic de declarat în D100.");
        }
        var setari = new XmlWriterSettings { Encoding = new UTF8Encoding(false), Indent = true };
        using var flux = new MemoryStream();
        using (var w = XmlWriter.Create(flux, setari))
        {
            FisierD100.Scrie(d).Save(w);
        }
        return (NumeFisier(l), flux.ToArray());
    }

    private string NumeFisier(DateOnly luna) => $"D100_{_cui}_{luna:yyyy}_{luna:MM}.xml";

    private (DateOnly Luna, DeclaratieD100 Declaratie, RezultatFondHandicap? Fond, List<ProblemaDto> Probleme) Pregateste(
        DateOnly? luna, List<DateOnly> luni)
    {
        var l = luna is { } z ? LuniSpital.PrimaZiDinLuna(z) : luni[0];
        if (!luni.Contains(l))
        {
            throw new CerereInvalidaException($"Luna {l:MM.yyyy} nu e calculată în acest program; D100 se face după „Calculează luna”.");
        }
        var conversie = new ConversieMotor(DateSpital.CitesteDin(db), l, protectie);
        var fond = conversie.FondHandicap();
        var declaratie = conversie.DeclaratieD100(_cui, spital.Denumire, spital.Adresa,
            [ObligatieD100.FondHandicap(l, fond?.Suma ?? 0)]);
        var probleme = FisierD100.Probleme(declaratie).Select(m => new ProblemaDto(0, "Spitalul", TipIdentitate, m, false)).ToList();
        if (fond is null)
        {
            probleme.Insert(0, new ProblemaDto(0, "Spitalul", TipIdentitate,
                "Lipsesc parametrii legali ai vărsământului pentru persoanele cu handicap (procentul, pragul de angajați) sau salariul "
                + "minim pentru această lună; completați-i în Setări, la „Parametri legali”.", false));
        }
        return (l, declaratie, fond, probleme);
    }
}
