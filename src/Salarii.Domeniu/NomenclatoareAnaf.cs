namespace Salarii.Domeniu;

/// <summary>Un cod dintr-o listă oficială, cu denumirea lui pe ecran.</summary>
public sealed record ElementNomenclator(string Cod, string Denumire);

/// <summary>Categoria condițiilor de muncă: schimbă contribuția angajatorului la pensii (Codul fiscal, art. 138).</summary>
public enum CategorieConditiiMunca
{
    Normale,
    Deosebite,
    Speciale,
}

/// <summary>Un indicativ de condiții de muncă din D112 (Nomenclatorul 7).</summary>
public sealed record IndicativConditiiMunca(int Cod, string Denumire, CategorieConditiiMunca Categorie);

/// <summary>O obligație de plată din D112 (Nomenclatorul 3): codul obligației, codul bugetar și ce reprezintă.</summary>
public sealed record ObligatiePlata(string Cod, string CodBugetar, string Denumire);

/// <summary>
/// Listele oficiale ale declarației D112 (nomenclatoarele din structura ANAF, versiunea de la 07/2026). Țin de formatul
/// declarației, ca schema XSD din <c>docs/anaf/</c>: când ANAF schimbă formatul, se schimbă împreună cu ea.
/// </summary>
public static class NomenclatoareAnaf
{
    /// <summary>
    /// Nomenclatorul 2 – case de sănătate, aceeași listă ca în schema XSD a D112 (<c>Str_casaAngListSType</c>; un test
    /// verifică potrivirea): casele județene (codul județului), Casa Municipiului București („_B”), Casa OPSNAJ („_A”)
    /// și fosta casă a transporturilor („_T”).
    /// </summary>
    public static readonly IReadOnlyList<ElementNomenclator> CaseSanatate =
    [
        new("_B", "CAS a Municipiului București"),
        new("_A", "Casa OPSNAJ (apărare, ordine publică, siguranță națională, autoritatea judecătorească)"),
        new("_T", "CAS a Ministerului Transporturilor (CASMTCT)"),
        new("AB", "CAS Alba"), new("AR", "CAS Arad"), new("AG", "CAS Argeș"), new("BC", "CAS Bacău"), new("BH", "CAS Bihor"),
        new("BN", "CAS Bistrița-Năsăud"), new("BT", "CAS Botoșani"), new("BV", "CAS Brașov"), new("BR", "CAS Brăila"),
        new("BZ", "CAS Buzău"), new("CS", "CAS Caraș-Severin"), new("CL", "CAS Călărași"), new("CJ", "CAS Cluj"),
        new("CT", "CAS Constanța"), new("CV", "CAS Covasna"), new("DB", "CAS Dâmbovița"), new("DJ", "CAS Dolj"),
        new("GL", "CAS Galați"), new("GR", "CAS Giurgiu"), new("GJ", "CAS Gorj"), new("HR", "CAS Harghita"),
        new("HD", "CAS Hunedoara"), new("IL", "CAS Ialomița"), new("IS", "CAS Iași"), new("IF", "CAS Ilfov"),
        new("MM", "CAS Maramureș"), new("MH", "CAS Mehedinți"), new("MS", "CAS Mureș"), new("NT", "CAS Neamț"),
        new("OT", "CAS Olt"), new("PH", "CAS Prahova"), new("SM", "CAS Satu Mare"), new("SJ", "CAS Sălaj"),
        new("SB", "CAS Sibiu"), new("SV", "CAS Suceava"), new("TR", "CAS Teleorman"), new("TM", "CAS Timiș"),
        new("TL", "CAS Tulcea"), new("VS", "CAS Vaslui"), new("VL", "CAS Vâlcea"), new("VN", "CAS Vrancea"),
    ];

    /// <summary>
    /// Nomenclatorul 7 – indicativul condițiilor speciale sau deosebite (din 01.09.2024; codurile șterse de ANAF
    /// lipsesc). 0 = condiții normale. Categoria: „deosebite” la art. 27 din Legea 360/2023, „speciale” la art. 28.
    /// </summary>
    public static readonly IReadOnlyList<IndicativConditiiMunca> ConditiiMunca =
    [
        new(0, "Condiții normale", CategorieConditiiMunca.Normale),
        new(19, "Condiții deosebite (Legea 360/2023, art. 27 alin. 4)", CategorieConditiiMunca.Deosebite),
        new(11, "Condiții deosebite – transplant (Legea 360/2023, art. 27 alin. 3)", CategorieConditiiMunca.Deosebite),
        new(2, "Condiții speciale – radiații, zona I (Legea 360/2023, art. 28 alin. 1 lit. b)", CategorieConditiiMunca.Speciale),
        new(3, "Condiții speciale – radiații, zona II (Legea 360/2023, art. 28 alin. 1 lit. b)", CategorieConditiiMunca.Speciale),
        new(1, "Condiții speciale – unități miniere (art. 28 alin. 1 lit. a)", CategorieConditiiMunca.Speciale),
        new(5, "Condiții speciale – aviație (art. 28 alin. 1 lit. c)", CategorieConditiiMunca.Speciale),
        new(6, "Condiții speciale – anexele 2 și 3 din Legea 360/2023 (art. 28 alin. 1 lit. d)", CategorieConditiiMunca.Speciale),
        new(7, "Condiții speciale – artiști (art. 28 alin. 1 lit. e)", CategorieConditiiMunca.Speciale),
        new(8, "Condiții speciale – armament (art. 28 alin. 1 lit. f)", CategorieConditiiMunca.Speciale),
        new(9, "Condiții speciale – construcții de nave (art. 28 alin. 1 lit. g)", CategorieConditiiMunca.Speciale),
        new(12, "Condiții speciale – producerea energiei electrice (art. 28 alin. 1 lit. h)", CategorieConditiiMunca.Speciale),
        new(14, "Condiții speciale – construcții de mașini (art. 28 alin. 1 lit. i)", CategorieConditiiMunca.Speciale),
        new(15, "Condiții speciale – extracția minereurilor (art. 28 alin. 1 lit. j)", CategorieConditiiMunca.Speciale),
        new(17, "Condiții speciale – exploatări forestiere (art. 28 alin. 1 lit. k)", CategorieConditiiMunca.Speciale),
        new(18, "Condiții speciale – circulație feroviară (art. 28 alin. 1 lit. l)", CategorieConditiiMunca.Speciale),
    ];

    /// <summary>
    /// Nomenclatorul 3 – obligațiile de plată din secțiunea A a angajatorului (<c>A_codOblig</c>, <c>A_codBugetar</c>),
    /// doar cele care privesc salariile unui spital public, în ordinea din nomenclator; celelalte coduri sunt pentru
    /// venituri din drepturi de autor, asocieri, arendă, activități sportive și facilitățile din construcții. Codul bugetar se scrie cu X-urile
    /// din nomenclator (îl completează ANAF). Un test verifică codurile cu listele din schema XSD.
    /// </summary>
    public static readonly IReadOnlyList<ObligatiePlata> ObligatiiPlata =
    [
        new("602", "5503XXXXXX", "Impozit pe veniturile din salarii și asimilate salariilor"),
        new("412", "5503XXXXXX", "CAS datorată de asigurați"),
        new("481", "5503XXXXXX", "CAS datorată de angajator pentru condiții deosebite de muncă (4%)"),
        new("482", "5503XXXXXX", "CAS datorată de angajator pentru condiții speciale de muncă (8%)"),
        new("432", "5503XXXXXX", "CASS datorată de asigurați"),
        new("480", "20470300XX", "CAM (contribuția asiguratorie pentru muncă)"),
        new("458", "5503XXXXXX", "CAS suportată de angajator până la salariul minim (art. 146 alin. 5^6 din Codul fiscal)"),
        new("459", "5503XXXXXX", "CASS suportată de angajator până la salariul minim (art. 168 alin. 6^1 din Codul fiscal)"),
    ];

    /// <summary>
    /// Coduri din Nomenclatorul 3 al structurii ANAF (07/2026) pe care schema XSD publicată nu le are încă în listă (ca
    /// nici 486–488, ale facilităților). Structura le cere când spitalul plătește diferența până la salariul minim.
    /// </summary>
    public static readonly IReadOnlySet<string> ObligatiiLipsaDinSchema = new HashSet<string> { "458", "459" };

    /// <summary>
    /// Codurile de indemnizație ale certificatelor medicale primite în D112 (D_9, Nomenclatorul 9 al structurii ANAF): singura
    /// listă din program, folosită de verificarea D112 și de testul șablonului național. Schema XSD publicată (07/2026) are
    /// doar 01–15, dar structura cere și 17 (îngrijirea pacientului cu afecțiuni oncologice), 51 (boală infectocontagioasă
    /// cu izolare) și 91, 92 (îngrijirea copilului, cu CNP-ul lui), iar DUKIntegrator le primește, ca și pe 16 (auditul, L3).
    /// </summary>
    public static readonly IReadOnlySet<string> CoduriIndemnizatieConcediuMedical =
        new HashSet<string>([.. Enumerable.Range(1, 17).Select(i => $"{i:00}"), "51", "91", "92"]);

    public static bool EsteCasaSanatate(string? cod) => CaseSanatate.Any(c => c.Cod == cod);

    /// <summary>Codurile CAEN primite de D112 (lista din schema XSD, <c>Str_caenListSType</c>).</summary>
    public static IReadOnlySet<string> CoduriCaen => _caen.Value;

    private static readonly Lazy<IReadOnlySet<string>> _caen = new(() => ListaDinSchema("Str_caenListSType"));

    /// <summary>Schema XSD oficială a D112 (<c>docs/anaf/</c>), inclusă în program.</summary>
    public static System.Xml.Linq.XDocument SchemaD112()
    {
        using var s = typeof(NomenclatoareAnaf).Assembly.GetManifestResourceStream("d112.xsd")
            ?? throw new InvalidOperationException("Schema D112 lipsește din program.");
        return System.Xml.Linq.XDocument.Load(s);
    }

    /// <summary>Valorile permise de un tip-listă din schema D112.</summary>
    public static IReadOnlySet<string> ListaDinSchema(string tip)
    {
        System.Xml.Linq.XNamespace xs = "http://www.w3.org/2001/XMLSchema";
        var t = SchemaD112().Descendants(xs + "simpleType").SingleOrDefault(e => (string?)e.Attribute("name") == tip)
            ?? throw new InvalidOperationException($"Schema D112 nu are tipul {tip}.");
        return t.Descendants(xs + "enumeration").Select(e => (string)e.Attribute("value")!).ToHashSet(StringComparer.Ordinal);
    }

    public static IndicativConditiiMunca? Conditii(int cod) => ConditiiMunca.FirstOrDefault(c => c.Cod == cod);
}
