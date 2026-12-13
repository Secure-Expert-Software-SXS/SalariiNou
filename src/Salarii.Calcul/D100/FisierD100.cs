using System.Globalization;
using System.Xml.Linq;
using System.Xml.Schema;
using Salarii.Calcul.D112;

namespace Salarii.Calcul.D100;

/// <summary>
/// O obligație din D100. Spitalul declară doar vărsământul pentru persoanele cu handicap neîncadrate (codul 810), cu modelul
/// de completare 1# din structura ANAF: suma de plată e chiar suma datorată, fără deduceri și fără rest.
/// </summary>
public sealed record ObligatieD100(string CodOblig, string CodBugetar, DateOnly Scadenta, string NrEvid, decimal SumaDat)
{
    public decimal SumaPlata => SumaDat;

    /// <summary>Codul obligației „Vărsăminte de la persoanele juridice, pentru persoanele cu handicap neîncadrate”.</summary>
    public const string CodFondHandicap = "810";

    /// <summary>Contul bugetar al obligației 810, completat cu X până la 10 caractere (structura ANAF, câmpul 14).</summary>
    public const string ContFondHandicap = "5503XXXXXX";

    /// <summary>Vărsământul unei luni: scadența e pe 25 a lunii următoare.</summary>
    public static ObligatieD100 FondHandicap(DateOnly luna, decimal suma)
    {
        var l = new DateOnly(luna.Year, luna.Month, 1);
        var scadenta = l.AddMonths(1).AddDays(24);
        return new ObligatieD100(CodFondHandicap, ContFondHandicap, scadenta, FisierD100.NumarEvidenta(CodFondHandicap, l, scadenta), suma);
    }
}

/// <summary>Declarația D100 a unei luni: antetul (declarantul, spitalul) și obligațiile.</summary>
public sealed record DeclaratieD100
{
    /// <summary>Prima zi a lunii de raportare.</summary>
    public required DateOnly Luna { get; init; }
    public required string NumeDeclar { get; init; }
    public required string PrenumeDeclar { get; init; }
    public required string FunctieDeclar { get; init; }
    public required string Cui { get; init; }
    public required string Den { get; init; }
    public required string Adresa { get; init; }
    public string Telefon { get; init; } = "";
    public string Fax { get; init; } = "";
    public required IReadOnlyList<ObligatieD100> Obligatii { get; init; }

    /// <summary>Suma de control: toate sumele obligațiilor (datorat + deduceri + de plată + rest).</summary>
    public decimal TotalPlata => Obligatii.Sum(o => o.SumaDat + o.SumaPlata);
}

/// <summary>
/// Fișierul XML al D100 (schema ANAF <c>mfp:anaf:dgti:d100:declaratie:v2</c>, din <c>docs/anaf/</c>). Programul vechi scria
/// și câmpurile <c>suma_spons</c>, <c>suma_AMEF</c> și <c>suma_bonif</c>, pe care schema nu le are (scoase din 12/2021),
/// și e-mailul ca <c>mail</c>, nu <c>mai</c> cum cere schema; aici nu se scriu.
/// </summary>
public static class FisierD100
{
    public const string SpatiuNume = "mfp:anaf:dgti:d100:declaratie:v2";
    private static readonly XNamespace Ns = SpatiuNume;

    /// <summary>
    /// Numărul de evidență a plății (23 de cifre): „10”, codul obligației (3 cifre), „01”, luna de raportare (LLAA), scadența
    /// (ZZLLAA), „0”, „0”, „00” și suma de control (ultimele două cifre ale sumei primelor 21 de cifre), ca în structura ANAF.
    /// </summary>
    public static string NumarEvidenta(string codOblig, DateOnly luna, DateOnly scadenta)
    {
        string corp = $"10{codOblig}01{luna:MMyy}{scadenta:ddMMyy}0000";
        if (corp.Length != 21 || !corp.All(char.IsAsciiDigit))
        {
            throw new ArgumentException($"Codul obligației „{codOblig}” nu are trei cifre.", nameof(codOblig));
        }
        int suma = corp.Sum(c => c - '0');
        return corp + (suma % 100).ToString("00", CultureInfo.InvariantCulture);
    }

    private static string Intreg(decimal suma) => decimal.Truncate(suma).ToString(CultureInfo.InvariantCulture);

    public static XDocument Scrie(DeclaratieD100 d)
    {
        var radacina = new XElement(Ns + "declaratie100",
            new XAttribute("luna", d.Luna.Month),
            new XAttribute("an", d.Luna.Year),
            new XAttribute("d_anulare", 0),
            new XAttribute("nume_declar", d.NumeDeclar),
            new XAttribute("prenume_declar", d.PrenumeDeclar),
            new XAttribute("functie_declar", d.FunctieDeclar),
            new XAttribute("cui", d.Cui),
            new XAttribute("den", d.Den),
            new XAttribute("adresa", d.Adresa));
        if (d.Telefon.Length > 0)
        {
            radacina.Add(new XAttribute("telefon", d.Telefon));
        }
        if (d.Fax.Length > 0)
        {
            radacina.Add(new XAttribute("fax", d.Fax));
        }
        radacina.Add(new XAttribute("totalPlata_A", Intreg(d.TotalPlata)));
        foreach (var o in d.Obligatii)
        {
            radacina.Add(new XElement(Ns + "obligatie",
                new XAttribute("cod_oblig", o.CodOblig),
                new XAttribute("cod_bugetar", o.CodBugetar),
                new XAttribute("scadenta", o.Scadenta.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture)),
                new XAttribute("nr_evid", o.NrEvid),
                new XAttribute("suma_dat", Intreg(o.SumaDat)),
                new XAttribute("suma_ded", 0),
                new XAttribute("suma_plata", Intreg(o.SumaPlata)),
                new XAttribute("suma_rest", 0)));
        }
        return new XDocument(new XDeclaration("1.0", "UTF-8", null), radacina);
    }

    private static readonly Lazy<XmlSchemaSet> Schema = new(() =>
    {
        using var s = typeof(FisierD100).Assembly.GetManifestResourceStream("d100.xsd")
            ?? throw new InvalidOperationException("Schema D100 lipsește din program.");
        var set = new XmlSchemaSet();
        set.Add(SpatiuNume, System.Xml.XmlReader.Create(s));
        set.Compile();
        return set;
    });

    /// <summary>Ce găsește schema ANAF în fișier (fără marcă: D100 nu are angajați).</summary>
    public static IReadOnlyList<ProblemaSchema> VerificaSchema(XDocument doc)
    {
        var greseli = new List<ProblemaSchema>();
        new XDocument(doc).Validate(Schema.Value, (sursa, ev) =>
        {
            var (element, camp, valoare) = sursa switch
            {
                XAttribute at => (at.Parent?.Name.LocalName ?? "", at.Name.LocalName, at.Value),
                XElement el => (el.Name.LocalName, "", ""),
                _ => ("", "", ""),
            };
            greseli.Add(new ProblemaSchema(null, element, camp, valoare, ev.Message, false));
        });
        return greseli;
    }

    private const string UndeSetari = "completați-l în Setări, la „Datele spitalului pentru declarații”";

    /// <summary>
    /// Ce ar opri ANAF să primească declarația, cu mesaje pentru contabil (câmpul D100 în paranteză): datele spitalului și ale
    /// declarantului, apoi ce mai găsește schema (un câmp semnalat deja nu se mai spune o dată).
    /// </summary>
    public static IReadOnlyList<string> Probleme(DeclaratieD100 d)
    {
        var probleme = new List<string>();
        if (string.IsNullOrWhiteSpace(d.Cui))
        {
            probleme.Add("CUI-ul spitalului lipsește (cui). Cereți administratorului programului să-l treacă la datele spitalului.");
        }
        else if (!VerificareD112.EsteCuiValid(d.Cui))
        {
            probleme.Add($"CUI-ul spitalului „{d.Cui}” nu e corect: cifra de control nu se potrivește (cui). Cereți administratorului "
                + "programului să-l corecteze.");
        }
        if (string.IsNullOrWhiteSpace(d.Den))
        {
            probleme.Add("Denumirea spitalului lipsește (den).");
        }
        if (string.IsNullOrWhiteSpace(d.Adresa))
        {
            probleme.Add("Adresa spitalului lipsește (adresa); completați-o în Setări, la „Datele spitalului pentru declarații”.");
        }
        if (string.IsNullOrWhiteSpace(d.NumeDeclar))
        {
            probleme.Add($"Numele celui care semnează declarația lipsește (nume_declar); {UndeSetari}.");
        }
        if (string.IsNullOrWhiteSpace(d.PrenumeDeclar))
        {
            probleme.Add($"Prenumele celui care semnează declarația lipsește (prenume_declar); {UndeSetari}.");
        }
        if (string.IsNullOrWhiteSpace(d.FunctieDeclar))
        {
            probleme.Add("Funcția celui care semnează declarația lipsește (functie_declar); completați-o în Setări, la „Datele spitalului "
                + "pentru declarații”.");
        }
        foreach (var x in VerificaSchema(Scrie(d)))
        {
            if (x.Camp != "" && probleme.Any(m => m.Contains($"({x.Camp})", StringComparison.Ordinal)))
            {
                continue;
            }
            probleme.Add(x.Camp == ""
                ? $"Partea {x.Element} a declarației nu e completă; ANAF n-ar primi fișierul."
                : $"Valoarea „{x.Valoare}” din câmpul {x.Camp} nu e primită de ANAF"
                    + (x.Camp is "telefon" or "fax" ? " (cel mult 15 caractere); corectați-o în Setări." : "."));
        }
        return probleme;
    }
}
