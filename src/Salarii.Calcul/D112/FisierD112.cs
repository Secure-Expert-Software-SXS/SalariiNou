using System.Globalization;
using System.Reflection;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Schema;
using Salarii.Domeniu;

namespace Salarii.Calcul.D112;

/// <summary>Datele de identificare ale spitalului în D112 (din catalog și din setările spitalului).</summary>
public sealed record IdentitateAngajator
{
    public required string Cif { get; init; }
    public required string Den { get; init; }
    public required string Caen { get; init; }
    public required string CasaAng { get; init; }
    public string RgCom { get; init; } = "";
    public string AdrSoc { get; init; } = "";
    public string TelSoc { get; init; } = "";
    public string FaxSoc { get; init; } = "";
    public string MailSoc { get; init; } = "";
    /// <summary>Domiciliul fiscal; gol = același cu sediul (nu se mai scrie).</summary>
    public string AdrFisc { get; init; } = "";
}

/// <summary>O declarație D112 completă: antetul, spitalul și asigurații.</summary>
public sealed record DeclaratieD112
{
    /// <summary>Prima zi a lunii de raportare.</summary>
    public required DateOnly Luna { get; init; }
    /// <summary>0 = inițială, 1 = rectificativă (cu tipul ei în <see cref="TipRec"/>).</summary>
    public int DRec { get; init; }
    public int? TipRec { get; init; }
    public required string NumeDeclar { get; init; }
    public required string PrenumeDeclar { get; init; }
    public required string FunctieDeclar { get; init; }
    public required IdentitateAngajator Identitate { get; init; }
    public required AngajatorD112 Angajator { get; init; }
    public required IReadOnlyList<AsiguratD112> Asigurati { get; init; }
}

/// <summary>O problemă găsită de schema XSD a ANAF în fișier.</summary>
/// <param name="Marca">Marca asiguratului (prima), sau null pentru antet și partea angajatorului.</param>
/// <param name="Element">Elementul XML (ex. <c>asiguratA</c>).</param>
/// <param name="Camp">Atributul (câmpul D112), sau gol când e greșită structura elementelor.</param>
/// <param name="Valoare">Valoarea scrisă.</param>
/// <param name="AbatereSchema">
/// Valoare cerută de structura ANAF, dar respinsă de schema XSD publicată (schema e mai strictă sau greșită la acel câmp);
/// vezi <see cref="FisierD112.AbateriSchema"/>. Nu oprește închiderea lunii.
/// </param>
public sealed record ProblemaSchema(long? Marca, string Element, string Camp, string Valoare, string Mesaj, bool AbatereSchema)
{
    /// <summary>Mesajul pentru utilizator; detaliul tehnic al schemei e în <see cref="Mesaj"/>.</summary>
    public override string ToString() =>
        $"{(Marca is { } m ? $"Marca {m}" : "Spitalul")}: " + (Camp == ""
            ? $"partea {Element} a declarației nu e completă sau nu e la locul ei; ANAF n-ar primi fișierul."
            : Valoare == "" ? $"câmpul {Camp} ({Element}) lipsește; ANAF n-ar primi fișierul."
            : $"valoarea „{Valoare}” din câmpul {Camp} ({Element}) nu e primită de ANAF.");
}

/// <summary>
/// Fișierul XML al D112 (schema ANAF v7, de la 07/2026, din <c>docs/anaf/</c>). Numele câmpurilor din programul nou sunt
/// cele din structură, deci se scriu direct; elementele se scriu în ordinea din schemă.
/// </summary>
public static partial class FisierD112
{
    public const string SpatiuNume = "mfp:anaf:dgti:declaratie_unica:declaratie:v7";
    private static readonly XNamespace Ns = SpatiuNume;

    /// <summary>
    /// Câmpurile la care schema XSD publicată (07/2026) respinge valori pe care structura ANAF (documentul cu regulile, mai
    /// nou) le cere. DUKIntegrator, programul ANAF, le primește pe toate (verificat în decembrie 2026, cu validatorul D112
    /// din 03.11.2026); dacă o versiune nouă le respinge, se schimbă aici. Explicațiile: <c>docs/09-d112.md</c>, „Fișierul XML”.
    /// </summary>
    public static readonly IReadOnlyDictionary<(string Element, string Camp), string> AbateriSchema =
        new Dictionary<(string, string), string>
        {
            [("asiguratA", "A_sal1")] = "salariul de bază lunar; schema primește doar 1–30",
            [("asiguratA", "A_sal2")] = "salariul din raport de serviciu, 0 la contractele de muncă; schema primește doar 1–30",
            [("asiguratA", "A_1")] = "tipul de asigurat 51 (cu suma netaxabilă); schema primește doar 1–30",
            [("asiguratB1", "B1_1")] = "tipul de asigurat 51 (cu suma netaxabilă); schema primește doar 1–30",
            [("asiguratB2", "B2_1")] = "indicativul condițiilor de muncă (Nomenclatorul 7, ex. 19); schema primește doar 0–7",
            [("asigurat", "motivExc")] = "motivul excepției de la baza minimă (1–5); schema primește doar 0–1",
            [("asigurat", "asigExc")] = "2 = neexceptat de la baza minimă, cerut la timp parțial (DUKIntegrator, regula S9c3.1); schema primește doar 0–1",
            [("asiguratE3", "E3_12")] = "deducerea personală; schema primește cel mult 999 lei",
            [("angajatorA", "A_codOblig")] = "obligațiile 458 și 459 (Nomenclatorul 3); schema nu le are în listă",
            [("asiguratD", "D_9")] = "codurile de indemnizație 16, 17, 51, 91, 92 (Nomenclatorul 9, primite de DUKIntegrator); schema primește doar 01–15",
        };

    public static XDocument Scrie(DeclaratieD112 d)
    {
        var radacina = new XElement(Ns + "declaratieUnica");
        Atribut(radacina, "luna_r", d.Luna.Month);
        Atribut(radacina, "an_r", d.Luna.Year);
        Atribut(radacina, "d_rec", d.DRec);
        Atribut(radacina, "tip_rec", d.TipRec);
        Atribut(radacina, "nume_declar", d.NumeDeclar);
        Atribut(radacina, "prenume_declar", d.PrenumeDeclar);
        Atribut(radacina, "functie_declar", d.FunctieDeclar);
        radacina.Add(Angajator(d.Identitate, d.Angajator));
        int id = 0;
        foreach (var a in d.Asigurati)
        {
            radacina.Add(Asigurat(a, ++id));
        }
        return new XDocument(new XDeclaration("1.0", "UTF-8", null), radacina);
    }

    // ------------------------------------------------------------------ angajatorul

    private static XElement Angajator(IdentitateAngajator i, AngajatorD112 s)
    {
        var e = new XElement(Ns + "angajator");
        Atribut(e, "cif", i.Cif);
        Atribut(e, "rgCom", i.RgCom);
        Atribut(e, "caen", i.Caen);
        Atribut(e, "den", i.Den);
        Atribut(e, "adrSoc", i.AdrSoc);
        Atribut(e, "telSoc", i.TelSoc);
        Atribut(e, "faxSoc", i.FaxSoc);
        Atribut(e, "mailSoc", i.MailSoc);
        Atribut(e, "adrFisc", i.AdrFisc);
        Atribut(e, "casaAng", i.CasaAng);
        Atribut(e, "datCAM", s.DatCAM);
        Atribut(e, "totalPlata_A", s.TotalPlata_A);

        foreach (var o in s.A)
        {
            e.Add(Element("angajatorA", o, "A_codOblig", "A_codBugetar", "A_datorat", "A_deductibil", "A_scutit", "A_plata"));
        }
        e.Add(Element("angajatorB", s.B, "B_cnp", "B_sanatate", "B_pensie", "B_sal", "B_brutSalarii"));
        if (s.C1 is { } c1)
        {
            e.Add(Element("angajatorC1", c1, "C1_11", "C1_12", "C1_13", "C1_21", "C1_22", "C1_23", "C1_31", "C1_32", "C1_33",
                "C1_T1", "C1_T2", "C1_T", "C1_T3", "C1_5", "C1_7"));
        }
        if (s.C2 is { } c2)
        {
            var x = new XElement(Ns + "angajatorC2");
            Rand(x, c2.Rd1, "C2_11", "C2_12", "C2_13", "C2_14", "C2_15", "C2_16");
            Rand(x, c2.Rd1_1, "C2_111", "C2_112", "C2_113", "C2_114", "C2_115", "C2_116");
            Rand(x, c2.Rd1_2, "C2_121", "C2_122", "C2_123", "C2_124", "C2_125", "C2_126");
            Rand(x, c2.Rd1_3, "C2_131", "C2_132", "C2_133", "C2_134", "C2_135", "C2_136");
            Rand(x, c2.Rd1_4, "C2_141", "C2_142", "C2_143", "C2_144", "C2_145", "C2_146");
            Atribut(x, "C2_155", c2.C2_155);
            Atribut(x, "C2_156", c2.C2_156);
            Rand(x, c2.Rd2, "C2_21", "C2_22", "C2_23", "C2_24", "C2_25", "C2_26");
            Rand(x, c2.Rd2_2, "C2_211", "C2_212", "C2_213", "C2_214", "C2_215", "C2_216");
            Rand(x, c2.Rd3, "C2_31", "C2_32", null, "C2_34", null, "C2_36");
            Rand(x, c2.Rd4, "C2_41", "C2_42", null, "C2_44", null, "C2_46");
            Rand(x, c2.Rd4_1, "C2_41a", "C2_42a", null, "C2_44a", null, "C2_46a");
            Rand(x, c2.Rd5, "C2_51", "C2_52", null, "C2_54", null, "C2_56");
            Atribut(x, "C2_T6", c2.C2_T6);
            Atribut(x, "C2_10", c2.C2_10);
            Atribut(x, "C2_140", c2.C2_140);
            e.Add(x);
        }
        if (s.C3 is { } c3)
        {
            var x = new XElement(Ns + "angajatorC3");
            foreach (var (r, n) in new[] { (c3.Rd1, 1), (c3.Rd2, 2), (c3.Rd3, 3), (c3.Rd4, 4) })
            {
                Atribut(x, $"C3_{n}1", r.Cazuri);
                Atribut(x, $"C3_{n}2", r.Zile);
                Atribut(x, $"C3_{n}3", r.SumaTotala);
                Atribut(x, $"C3_{n}4", r.SumaBas);
            }
            Atribut(x, "C3_total", c3.C3_total);
            Atribut(x, "C3_suma", c3.C3_suma);
            e.Add(x);
        }
        e.Add(Element("angajatorC4", s.C4, "C4_baza", "C4_ct"));
        if (s.F1 is { } f1)
        {
            e.Add(Element("angajatorF1", f1, "F1_suma", "F1_suma_ded", "F1_suma_scut", "F1_deplata"));
        }
        return e;
    }

    private static void Rand(XElement x, RandConcediu r, string cazuri, string zile, string? zileAng, string zileFnuass,
        string? sumaAng, string sumaFnuass)
    {
        Atribut(x, cazuri, r.Cazuri);
        Atribut(x, zile, r.Zile);
        if (zileAng is not null)
        {
            Atribut(x, zileAng, r.ZileAngajator);
        }
        Atribut(x, zileFnuass, r.ZileFnuass);
        if (sumaAng is not null)
        {
            Atribut(x, sumaAng, r.SumaAngajator);
        }
        Atribut(x, sumaFnuass, r.SumaFnuass);
    }

    // ------------------------------------------------------------------ asigurații

    internal static XElement Asigurat(AsiguratD112 a, int id)
    {
        var e = new XElement(Ns + "asigurat");
        Atribut(e, "cnpAsig", a.CnpAsig);
        Atribut(e, "idAsig", id);
        Atribut(e, "numeAsig", a.NumeAsig);
        Atribut(e, "prenAsig", a.PrenAsig);
        Atribut(e, "cnpAnt", a.CnpAnt.Length > 0 ? a.CnpAnt : null);
        Atribut(e, "numeAnt", a.NumeAnt.Length > 0 ? a.NumeAnt : null);
        Atribut(e, "prenAnt", a.PrenAnt.Length > 0 ? a.PrenAnt : null);
        Atribut(e, "dataAng", a.DataAng);
        Atribut(e, "dataSf", a.DataSf);
        Atribut(e, "casaSn", a.CasaSn);
        Atribut(e, "asigCI", a.AsigCI);
        Atribut(e, "asigSO", a.AsigSO);
        Atribut(e, "asigScu", a.AsigScu == 0 ? (int?)null : a.AsigScu);
        Atribut(e, "asigExc", a.AsigExc);
        Atribut(e, "motivExc", a.AsigExc == 1 ? a.MotivExc : (int?)null);
        // „Timp_E3 = asigurat(E3_15)”: impozitul reținut persoanei.
        Atribut(e, "Timp_E3", a.E3.Sum(x => x.E3_15));

        if (a.A is { } sa)
        {
            e.Add(Element("asiguratA", sa, "A_1", "A_sal1", "A_sal2", "A_2", "A_3", "A_4", "A_5", "A_6", "A_7", "A_8", "A_9",
                "A_11", "A_12", "A_13", "A_14", "A_13P", "A_14P", "A_11P", "A_12P", "A_14D", "A_12D", "A_13S", "A_13C"));
        }
        if (a.B is { } b)
        {
            foreach (var b1 in b.B1)
            {
                var x = Element("asiguratB1", b1, "B1_1", "B1_sal1", "B1_sal2", "B1_2", "B1_3", "B1_4", "B1_5", "B1_6", "B1_7",
                    "B1_10", "B1_15");
                // Doar pentru tipurile 31 și 42 (legile din pandemie).
                AtributNenul(x, "B1_8", b1.B1_8);
                AtributNenul(x, "B1_9", b1.B1_9);
                AtributNenul(x, "B1_16", b1.B1_16);
                AtributNenul(x, "B1_17", b1.B1_17);
                e.Add(x);
            }
            if (b.B2 is { } b2)
            {
                var x = Element("asiguratB2", b2, "B2_2", "B2_3", "B2_4", "B2_5", "B2_6", "B2_7", "B2_5P", "B2_6P", "B2_7P",
                    "B2_5S", "B2_5C", "B2_6S", "B2_6C", "B2_7S", "B2_7C");
                Atribut(x, "B2_1", b2.B2_1);
                e.Add(x);
            }
            if (b.B3 is { } b3)
            {
                var x = Element("asiguratB3", b3, "B3_1", "B3_2", "B3_3", "B3_4", "B3_6", "B3_7", "B3_8", "B3_9", "B3_10",
                    "B3_11", "B3_12", "B3_13");
                AtributNenul(x, "B3_5", b3.B3_5);
                AtributNenul(x, "B3_7D", b3.B3_7D);
                AtributNenul(x, "B3_7S", b3.B3_7S);
                AtributNenul(x, "B3_7C", b3.B3_7C);
                e.Add(x);
            }
            var b4 = Element("asiguratB4", b.B4, "B4_1", "B4_2", "B4_3", "B4_5", "B4_6", "B4_7", "B4_8", "B4_7P", "B4_8P",
                "B4_5P", "B4_6P", "B4_7S", "B4_7C", "B4_8D", "B4_6D", "B4_14");
            AtributNenul(b4, "B4_18", b.B4.B4_18);
            AtributNenul(b4, "B4_20", b.B4.B4_20);
            e.Add(b4);
            foreach (var d in a.D)
            {
                var x = Element("asiguratD", d, "Data_CMI", "D_1", "D_2", "D_3", "D_4", "D_5", "D_6", "D_7", "D_8", "D_8a", "D_9",
                    "D_9a", "D_9b", "D_10", "D_11", "D_12", "D_13", "D_14a", "D_14", "D_15a", "D_15", "D_16a", "D_16", "D_17",
                    "D_18", "D_20", "D_20a", "D_21", "D_21a", "D_23", "D_28");
                Atribut(x, "D_19", d.D_19.ToString("0.00", CultureInfo.InvariantCulture));
                e.Add(x);
            }
        }
        if (a.E1 is { } e1)
        {
            e.Add(Element("asiguratE1", e1, "E1_1", "E1_2", "E1_3", "E1_4", "E1_41", "E1_42", "E1_421", "E1_422", "E1_5",
                "E1_6", "E1_7"));
        }
        if (a.E2 is { } e2)
        {
            e.Add(Element("asiguratE2", e2, "E2_1", "E2_2", "E2_3", "E2_4"));
        }
        foreach (var r in a.E3)
        {
            var x = Element("asiguratE3", r, "E3_1", "E3_2", "E3_3", "E3_4", "E3_5", "E3_6", "E3_8", "E3_61", "E3_60",
                "E3_10", "E3_9", "E3_11", "E3_12", "E3_121", "E3_122", "E3_1221", "E3_1222", "E3_13", "E3_14", "E3_15", "E3_16");
            Atribut(x, "E3_7", r.E3_7 == 0 ? (int?)null : r.E3_7);
            AtributNenul(x, "E3_59", r.E3_59);
            AtributNenul(x, "E3_69", r.E3_69);
            AtributNenul(x, "E3_90", r.E3_90);
            // Perechile (venit scutit, impozit scutit) se scriu împreună: (0, 0) sau ambele completate.
            Atribut(x, "E3_23", r.E3_23);
            Atribut(x, "E3_24", r.E3_24);
            // Venitul scutit după legea cooperației agricole: obligatoriu în schemă, 0 la spital.
            Atribut(x, "E3_19", 0);
            e.Add(x);
        }
        return e;
    }

    // ------------------------------------------------------------------ scriere

    private static XElement Element(string nume, object sursa, params string[] campuri)
    {
        var e = new XElement(Ns + nume);
        var tip = sursa.GetType();
        foreach (var c in campuri)
        {
            var p = tip.GetProperty(c, BindingFlags.Public | BindingFlags.Instance)
                ?? throw new InvalidOperationException($"{tip.Name} nu are câmpul {c}.");
            Atribut(e, c, p.GetValue(sursa));
        }
        return e;
    }

    private static void AtributNenul(XElement e, string nume, decimal valoare)
    {
        if (valoare != 0)
        {
            Atribut(e, nume, valoare);
        }
    }

    /// <summary>Scrie un câmp; valorile goale (null, text gol) nu se scriu. Sumele sunt lei întregi.</summary>
    private static void Atribut(XElement e, string nume, object? valoare)
    {
        string? text = valoare switch
        {
            null => null,
            string s => s.Trim() == "" ? null : s.Trim(),
            DateOnly d => d.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture),
            decimal m => m.ToString(m == decimal.Truncate(m) ? "0" : "0.##", CultureInfo.InvariantCulture),
            IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
            _ => valoare.ToString(),
        };
        if (text is not null)
        {
            e.SetAttributeValue(nume, text);
        }
    }

    // ------------------------------------------------------------------ verificarea cu schema

    private static readonly Lazy<XmlSchemaSet> Schema = new(() =>
    {
        var set = new XmlSchemaSet();
        using var r = NomenclatoareAnaf.SchemaD112().CreateReader();
        set.Add(SpatiuNume, r);
        set.Compile();
        return set;
    });

    /// <summary>
    /// Verifică fișierul cu schema XSD a ANAF. Fiecare greșeală spune marca, elementul și câmpul; cele de la câmpurile din
    /// <see cref="AbateriSchema"/> sunt marcate ca abateri ale schemei.
    /// </summary>
    [System.Text.RegularExpressions.GeneratedRegex("required attribute '([^']+)' is missing")]
    private static partial System.Text.RegularExpressions.Regex LipsaAtribut();

    public static IReadOnlyList<ProblemaSchema> VerificaSchema(XDocument doc, IReadOnlyList<AsiguratD112> asigurati)
    {
        var greseli = new List<ProblemaSchema>();
        var copie = new XDocument(doc);
        copie.Validate(Schema.Value, (sursa, ev) =>
        {
            var (element, camp, valoare) = sursa switch
            {
                XAttribute at => (at.Parent?.Name.LocalName ?? "", at.Name.LocalName, at.Value),
                // Un atribut obligatoriu lipsă e semnalat pe element; câmpul e în mesaj.
                XElement el when LipsaAtribut().Match(ev.Message) is { Success: true } m => (el.Name.LocalName, m.Groups[1].Value, ""),
                XElement el => (el.Name.LocalName, "", ""),
                _ => ("", "", ""),
            };
            var nod = sursa as XObject;
            var asig = (nod as XElement ?? nod?.Parent)?.AncestorsAndSelf(Ns + "asigurat").FirstOrDefault();
            long? marca = asig is not null && int.TryParse(asig.Attribute("idAsig")?.Value, out int id) && id >= 1 && id <= asigurati.Count
                ? asigurati[id - 1].Marci[0]
                : null;
            bool abatere = AbateriSchema.ContainsKey((element, camp));
            greseli.Add(new ProblemaSchema(marca, element, camp, valoare, ev.Message, abatere));
        });
        return greseli;
    }
}
