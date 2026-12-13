using System.Globalization;

namespace Salarii.Domeniu;

/// <summary>Ce fel de valoare are o setare (pentru ecranul de setări și pentru verificare).</summary>
public enum TipSetare
{
    DaNu,
    Numar,
    Suma,
    Procent,
    Data,
    /// <summary>O formulă scurtă cu mărimile calculului (ex. „VenitBrut1 * 1 / 100”).</summary>
    Formula,
    /// <summary>Numele unei mărimi a fișei folosite ca bază de calcul; gol = salariul de bază.</summary>
    BazaCalcul,
    TipRetinere,
    TipSpor,
    ListaTipuriGarda,
    /// <summary>Un text scurt (adresă, nume, telefon); lungimea maximă e în definiție.</summary>
    Text,
    /// <summary>O adresă de e-mail (sau gol).</summary>
    Email,
    /// <summary>Codul CAEN (4 cifre, din lista primită de D112), sau gol.</summary>
    CodCaen,
    /// <summary>Codul unei case de sănătate (<see cref="NomenclatoareAnaf.CaseSanatate"/>), sau gol.</summary>
    CasaSanatate,
}

/// <summary>Descrierea unei setări: cum se numește pe ecran, ce înseamnă și ce valoare are la un spital nou.</summary>
/// <param name="NumarVechi">Numărul setării în programul vechi (doar pentru import și pentru cine îl caută).</param>
/// <param name="Lungime">Lungimea maximă a unui text (la <see cref="TipSetare.Text"/>), din D112.</param>
public sealed record DefinitieSetare(string Cod, string Denumire, TipSetare Tip, string ValoareImplicita, string Explicatie, int? NumarVechi,
    int Lungime = 200);

/// <summary>
/// Setările spitalului folosite de calcul, cu nume clare. Înlocuiesc setările numerotate ale programului vechi.
/// Valoarea implicită e cea a unui spital nou (șablonul național poate pune valorile legale în vigoare).
/// </summary>
public static class SetariSpital
{
    public const string CumulPeCnp = "CumulPeCnp";
    public const string FormulaSindicatMembri = "FormulaSindicatMembri";
    public const string FormulaSindicatNemembri = "FormulaSindicatNemembri";
    public const string SindicatSiLaPrima2 = "SindicatSiLaPrima2";
    public const string NrSalariiMediiPlafonareCas = "NrSalariiMediiPlafonareCas";
    public const string NrSalariiMediiPlafonareCass = "NrSalariiMediiPlafonareCass";
    public const string SporNoapteSiLaCO = "SporNoapteSiLaCO";
    public const string OreSuplimentareLaSalariuBaza = "OreSuplimentareLaSalariuBaza";
    public const string BazaOreDuble = "BazaOreDuble";
    public const string BazaOreNoapte = "BazaOreNoapte";
    public const string BazaOreSuplimentare = "BazaOreSuplimentare";
    public const string ProcentOreDuble = "ProcentOreDuble";
    public const string TipSporCovidZile = "TipSporCovidZile";
    public const string TipSporCovidGarzi = "TipSporCovidGarzi";
    public const string PlafonareDoctoratDeLa = "PlafonareDoctoratDeLa";
    public const string PlafonareDoctoratPanaLa = "PlafonareDoctoratPanaLa";
    public const string PlafonareDoctoratValoare = "PlafonareDoctoratValoare";
    public const string NeplataZi1DeLa = "NeplataZi1DeLa";
    public const string NeplataZi1PanaLa = "NeplataZi1PanaLa";
    public const string GarziNeplatite = "GarziNeplatite";
    public const string GarziNeplatiteSuntOrePenalizare = "GarziNeplatiteSuntOrePenalizare";
    public const string NormaHranaLunara = "NormaHranaLunara";
    public const string NormaHranaInVenitBrut = "NormaHranaInVenitBrut";
    public const string NormaHranaInBazaCam = "NormaHranaInBazaCam";
    public const string NormaHranaInContributii = "NormaHranaInContributii";
    public const string PlafonAnulareNormaHrana = "PlafonAnulareNormaHrana";
    public const string Oug63OreLinieGarda = "Oug63OreLinieGarda";
    public const string Oug63AsistentiProportional = "Oug63AsistentiProportional";
    public const string Oug63GarziDoarPersonalUnitate = "Oug63GarziDoarPersonalUnitate";
    public const string Oug63ZileCOSuntLucrate = "Oug63ZileCOSuntLucrate";
    public const string Prima2InBazaSomaj = "Prima2InBazaSomaj";
    public const string CassPeTichete = "CassPeTichete";
    public const string ValoareTichet = "ValoareTichet";
    public const string SmsrDeductibil = "SmsrDeductibil";
    public const string TipRetinereSmsr = "TipRetinereSmsr";
    public const string SmsrAnuleazaSindicat = "SmsrAnuleazaSindicat";
    public const string FsmaprDeductibil = "FsmaprDeductibil";
    public const string TipRetinereFsmapr = "TipRetinereFsmapr";
    public const string FsmaprAnuleazaSindicat = "FsmaprAnuleazaSindicat";
    public const string TipRetinereAvans = "TipRetinereAvans";
    public const string SumaCardEgalaCuDePlata = "SumaCardEgalaCuDePlata";
    public const string AvertizareGradatieEronata = "AvertizareGradatieEronata";
    public const string ValoareBursaRezident = "ValoareBursaRezident";
    public const string PlafonBursaRezident = "PlafonBursaRezident";
    public const string CodCaen = "CodCaen";
    public const string CasaSanatateSpital = "CasaSanatateSpital";
    public const string RegistrulComertului = "RegistrulComertului";
    public const string AdresaSediu = "AdresaSediu";
    public const string AdresaFiscala = "AdresaFiscala";
    public const string Telefon = "Telefon";
    public const string Fax = "Fax";
    public const string Email = "Email";
    public const string TransparentaTemeiGarzi = "TransparentaTemeiGarzi";
    public const string TransparentaTemeiOreDuble = "TransparentaTemeiOreDuble";
    public const string TransparentaTemeiOreNoapte = "TransparentaTemeiOreNoapte";
    public const string TransparentaTemeiOreSuplimentare = "TransparentaTemeiOreSuplimentare";
    public const string TransparentaTemeiOug63 = "TransparentaTemeiOug63";
    public const string TransparentaTemeiNormaHrana = "TransparentaTemeiNormaHrana";
    public const string TransparentaVouchere = "TransparentaVouchere";
    public const string TransparentaLimitari = "TransparentaLimitari";
    public const string DeclarantNume = "DeclarantNume";
    public const string DeclarantPrenume = "DeclarantPrenume";
    public const string DeclarantFunctie = "DeclarantFunctie";

    /// <summary>Textele pentru transparența veniturilor salariale (în ordinea din setări).</summary>
    public static readonly IReadOnlyList<string> Transparenta =
    [
        TransparentaTemeiGarzi, TransparentaTemeiOreDuble, TransparentaTemeiOreNoapte, TransparentaTemeiOreSuplimentare, TransparentaTemeiOug63,
        TransparentaTemeiNormaHrana, TransparentaVouchere, TransparentaLimitari,
    ];

    /// <summary>Semnăturile de la sfârșitul statului de plată (funcția și numele), în ordine; ca Date_Soc.Func_Semnat1..4.</summary>
    public static readonly IReadOnlyList<(string Functie, string Nume)> SemnaturiStat =
        [.. Enumerable.Range(1, 4).Select(i => ($"SemnaturaStat{i}Functie", $"SemnaturaStat{i}Nume"))];

    public static readonly IReadOnlyList<DefinitieSetare> Toate =
    [
        new(CumulPeCnp, "Contribuțiile la cumul de funcții se calculează pe persoană (CNP)", TipSetare.DaNu, "1",
            "Cine are mai multe contracte în spital plătește contribuțiile o singură dată, pe totalul veniturilor.", 91),
        new(FormulaSindicatMembri, "Cotizația de sindicat pentru membri (când sindicatul nu are formula lui)", TipSetare.Formula, "0",
            "Ex.: VenitBrut1 * 1 / 100 = 1% din venitul brut. 0 = fără cotizație.", 51),
        new(FormulaSindicatNemembri, "Contribuția la sindicat pentru nemembri", TipSetare.Formula, "0",
            "Ex.: SalBazaZl * 0.8 / 100. 0 = fără contribuție.", 52),
        new(SindicatSiLaPrima2, "Cotizația de sindicat se calculează și la prime", TipSetare.DaNu, "0", "", 66),
        new(NrSalariiMediiPlafonareCas, "Plafonarea bazei CAS, în număr de salarii medii", TipSetare.Numar, "0", "0 = fără plafonare.", 124),
        new(NrSalariiMediiPlafonareCass, "Plafonarea bazei CASS, în număr de salarii medii", TipSetare.Numar, "0", "0 = fără plafonare.", 125),
        new(SporNoapteSiLaCO, "Sporul de noapte intră și în indemnizația de concediu de odihnă", TipSetare.DaNu, "1", "", 63),
        new(OreSuplimentareLaSalariuBaza, "Orele suplimentare se calculează la salariul de bază", TipSetare.DaNu, "0", "", 64),
        new(BazaOreDuble, "Baza de calcul pentru orele plătite dublu", TipSetare.BazaCalcul, "", "Gol = salariul de bază.", 78),
        new(BazaOreNoapte, "Baza de calcul pentru orele de noapte", TipSetare.BazaCalcul, "", "Gol = salariul de bază.", 79),
        new(BazaOreSuplimentare, "Baza de calcul pentru orele suplimentare", TipSetare.BazaCalcul, "", "Gol = după setarea „Orele suplimentare se calculează la salariul de bază”.", 80),
        new(ProcentOreDuble, "Procentul pentru orele plătite dublu", TipSetare.Procent, "100", "", 128),
        new(TipSporCovidZile, "Sporul pentru condiții Covid (zile lucrate)", TipSetare.TipSpor, "0", "0 = nu se folosește.", 136),
        new(TipSporCovidGarzi, "Sporul pentru condiții Covid (gărzi)", TipSetare.TipSpor, "0", "0 = nu se folosește.", 137),
        new(PlafonareDoctoratDeLa, "Plafonarea sporului de doctorat: de la", TipSetare.Data, "", "Gol = fără plafonare.", 153),
        new(PlafonareDoctoratPanaLa, "Plafonarea sporului de doctorat: până la", TipSetare.Data, "", "Gol = fără plafonare.", 154),
        new(PlafonareDoctoratValoare, "Plafonarea sporului de doctorat: suma maximă", TipSetare.Suma, "0", "", 155),
        new(NeplataZi1DeLa, "Prima zi de concediu medical nu se plătește: de la", TipSetare.Data, "", "Gol = prima zi se plătește.", 156),
        new(NeplataZi1PanaLa, "Prima zi de concediu medical nu se plătește: până la", TipSetare.Data, "", "Gol = prima zi se plătește.", 157),
        new(GarziNeplatite, "Tipurile de gardă care înseamnă gărzi neefectuate", TipSetare.ListaTipuriGarda, "", "Se scad din plată.", 100),
        new(GarziNeplatiteSuntOrePenalizare, "Gărzile neefectuate se socotesc ore de penalizare", TipSetare.DaNu, "0", "", 101),
        new(NormaHranaLunara, "Indemnizația de hrană pe lună (pentru o lună lucrată integral)", TipSetare.Suma, "0", "", 127),
        new(NormaHranaInVenitBrut, "Indemnizația de hrană intră în venitul brut", TipSetare.DaNu, "1", "", 131),
        new(NormaHranaInBazaCam, "Indemnizația de hrană intră în baza CAM", TipSetare.DaNu, "1", "", 133),
        new(NormaHranaInContributii, "Indemnizația de hrană se adaugă la baza CAS și CASS", TipSetare.DaNu, "0",
            "Doar când nu intră deja în venitul brut.", 132),
        new(PlafonAnulareNormaHrana, "Salariul net peste care nu se mai acordă indemnizația de hrană", TipSetare.Suma, "8000", "", 149),
        new(Oug63OreLinieGarda, "OUG 63/2023: orele unei linii de gardă", TipSetare.Numar, "18", "", 144),
        new(Oug63AsistentiProportional, "OUG 63/2023: suma pentru asistenți se dă proporțional cu zilele lucrate", TipSetare.DaNu, "1", "", 146),
        new(Oug63GarziDoarPersonalUnitate, "OUG 63/2023: suma pentru gărzi doar celor cu contract de bază în unitate", TipSetare.DaNu, "0", "", 147),
        new(Oug63ZileCOSuntLucrate, "OUG 63/2023: zilele de concediu de odihnă se socotesc lucrate", TipSetare.DaNu, "1", "", 148),
        new(Prima2InBazaSomaj, "Prima intră în baza contribuției de șomaj", TipSetare.DaNu, "1", "", 67),
        new(CassPeTichete, "Se reține CASS și pe tichete (vouchere de vacanță)", TipSetare.DaNu, "0", "", 152),
        new(ValoareTichet, "Valoarea unui tichet de masă", TipSetare.Suma, "0", "0 = spitalul nu dă tichete.", 77),
        new(SmsrDeductibil, "Reținerea SMSR se scade din baza impozitului, ca sindicatul", TipSetare.DaNu, "0", "", 87),
        new(TipRetinereSmsr, "Reținerea care e cotizația SMSR", TipSetare.TipRetinere, "0", "0 = nu există.", 3),
        new(SmsrAnuleazaSindicat, "Cine plătește SMSR nu mai plătește sindicatul", TipSetare.DaNu, "0", "", 86),
        new(FsmaprDeductibil, "Reținerea FSMAPR se scade din baza impozitului, ca sindicatul", TipSetare.DaNu, "0", "", 92),
        new(TipRetinereFsmapr, "Reținerea care e cotizația FSMAPR", TipSetare.TipRetinere, "0", "0 = nu există.", 12),
        new(FsmaprAnuleazaSindicat, "Cine plătește FSMAPR nu mai plătește sindicatul", TipSetare.DaNu, "0", "", 93),
        new(TipRetinereAvans, "Reținerea care e avansul", TipSetare.TipRetinere, "0",
            "Singura reținere păstrată la cei care nu lucrează în lună. 0 = nu există.", 81),
        new(SumaCardEgalaCuDePlata, "Suma pe card este întotdeauna suma de plată", TipSetare.DaNu, "1", "", 102),
        new(AvertizareGradatieEronata, "Avertizare când gradația nu corespunde vechimii", TipSetare.DaNu, "1", "", 84),
        new(ValoareBursaRezident, "Valoarea bursei pentru medicii rezidenți", TipSetare.Suma, "0", "", 103),
        new(PlafonBursaRezident, "Plafonul de venit brut pentru bursa medicilor rezidenți", TipSetare.Suma, "0", "", 104),

        // Datele spitalului din declarații (D112); în programul vechi, în Date_Soc.dbf. Numele și CUI-ul sunt în
        // catalogul spitalelor. Lungimile sunt cele din schema D112.
        new(CodCaen, "Codul CAEN", TipSetare.CodCaen, "", "Activitatea principală. La un spital: de obicei 8610 (activități de asistență spitalicească).", null),
        new(CasaSanatateSpital, "Casa de sănătate a spitalului", TipSetare.CasaSanatate, "", "Casa din județul în care spitalul are sediul.", null),
        new(RegistrulComertului, "Numărul de la registrul comerțului", TipSetare.Text, "", "Gol dacă spitalul nu e înregistrat la registrul comerțului.", null, 14),
        new(AdresaSediu, "Adresa sediului", TipSetare.Text, "", "", null, 1000),
        new(AdresaFiscala, "Adresa domiciliului fiscal", TipSetare.Text, "", "Gol = aceeași cu adresa sediului.", null, 1000),
        new(Telefon, "Telefonul", TipSetare.Text, "", "", null, 15),
        new(Fax, "Faxul", TipSetare.Text, "", "Gol dacă nu există.", null, 15),
        new(Email, "Adresa de e-mail", TipSetare.Email, "", "", null),
        new(DeclarantNume, "Numele celui care semnează declarațiile", TipSetare.Text, "", "De obicei managerul sau directorul financiar-contabil.", null, 75),
        new(DeclarantPrenume, "Prenumele celui care semnează declarațiile", TipSetare.Text, "", "", null, 75),
        new(DeclarantFunctie, "Funcția celui care semnează declarațiile", TipSetare.Text, "", "", null, 50),

        // Textele din „Transparența veniturilor salariale” (Legea-cadru nr. 153/2017 art. 33): temeiurile legale ale drepturilor
        // care nu sunt sporuri din nomenclator (acelea au temeiul la Nomenclatoare, Sporuri), voucherele și limitările.
        // Valorile implicite sunt cele din programul vechi (exp_transparentaveniturisalariale), de verificat de spital.
        new(TransparentaTemeiGarzi, "Temeiul legal al gărzilor", TipSetare.Text,
            "cap. II art. 3 alin. (2) și (3) din anexa nr. II la Legea-cadru nr. 153/2017", "", null, 300),
        new(TransparentaTemeiOreDuble, "Temeiul legal al muncii în zilele de repaus și de sărbătoare", TipSetare.Text,
            "cap. II art. 2 alin. (1) din anexa nr. II la Legea-cadru nr. 153/2017", "", null, 300),
        new(TransparentaTemeiOreNoapte, "Temeiul legal al sporului pentru munca de noapte", TipSetare.Text, "", "", null, 300),
        new(TransparentaTemeiOreSuplimentare, "Temeiul legal al plății orelor suplimentare", TipSetare.Text, "", "", null, 300),
        new(TransparentaTemeiOug63, "Temeiul legal al sumelor din OUG 63/2023", TipSetare.Text, "art. 3^1 din OG nr. 42/2023", "", null, 300),
        new(TransparentaTemeiNormaHrana, "Temeiul legal al indemnizației de hrană", TipSetare.Text,
            "art. 18 alin. (5) din Legea-cadru nr. 153/2017", "", null, 300),
        new(TransparentaVouchere, "Voucherele de vacanță: valoarea anuală și temeiul legal", TipSetare.Text, "",
            "Ex.: „Nu se acordă în 2027 (temeiul legal care le suspendă)” sau „1.450 lei pe an, ...”.", null, 300),
        new(TransparentaLimitari, "Limitările venitului salarial și temeiul lor", TipSetare.Text,
            "Suma sporurilor, compensațiilor, adaosurilor, primelor, premiilor și indemnizațiilor nu poate depăși 30% din suma salariilor de bază (art. 25 din Legea-cadru nr. 153/2017).",
            "", null, 300),

        // Semnăturile de pe statul de plată (în programul vechi, Date_Soc.dbf).
        .. SemnaturiStat.SelectMany((x, i) => new DefinitieSetare[]
        {
            new(x.Functie, $"Semnătura {i + 1}: funcția", TipSetare.Text, "",
                (i == 0 ? "Ex.: Manager, Director financiar-contabil, Întocmit. " : "") + "Gol = fără această semnătură.", null, 60),
            new(x.Nume, $"Semnătura {i + 1}: numele", TipSetare.Text, "", "", null, 60),
        }),
    ];

    /// <summary>
    /// Setările folosite doar la scrierea declarațiilor și a documentelor (identificarea spitalului, declarantul, semnăturile
    /// statului): nu schimbă nici sumele, nici problemele lunii, deci o schimbare a lor după calcul nu cere un calcul nou și
    /// se folosește valoarea de acum. Casa de sănătate nu e aici: intră în verificările D112 ale lunii.
    /// </summary>
    public static readonly IReadOnlySet<string> DoarPentruDeclaratii = new HashSet<string>(
        new[] { CodCaen, RegistrulComertului, AdresaSediu, AdresaFiscala, Telefon, Fax, Email, DeclarantNume, DeclarantPrenume, DeclarantFunctie }
            .Concat(SemnaturiStat.SelectMany(x => new[] { x.Functie, x.Nume })).Concat(Transparenta));


    /// <summary>Setările pe grupe, în ordinea din ecranul de setări (fiecare setare e într-o singură grupă).</summary>
    public static readonly IReadOnlyList<(string Titlu, string[] Coduri)> Grupe =
    [
        ("Contribuții", [CumulPeCnp, NrSalariiMediiPlafonareCas, NrSalariiMediiPlafonareCass, Prima2InBazaSomaj, CassPeTichete]),
        ("Sindicat și alte cotizații", [FormulaSindicatMembri, FormulaSindicatNemembri, SindicatSiLaPrima2,
            TipRetinereSmsr, SmsrDeductibil, SmsrAnuleazaSindicat, TipRetinereFsmapr, FsmaprDeductibil, FsmaprAnuleazaSindicat]),
        ("Ore și sporuri", [SporNoapteSiLaCO, OreSuplimentareLaSalariuBaza, BazaOreSuplimentare, BazaOreNoapte, BazaOreDuble, ProcentOreDuble,
            TipSporCovidZile, TipSporCovidGarzi, PlafonareDoctoratDeLa, PlafonareDoctoratPanaLa, PlafonareDoctoratValoare]),
        ("Gărzi", [GarziNeplatite, GarziNeplatiteSuntOrePenalizare]),
        ("Concedii medicale", [NeplataZi1DeLa, NeplataZi1PanaLa]),
        ("Indemnizația de hrană și tichetele", [NormaHranaLunara, NormaHranaInVenitBrut, NormaHranaInBazaCam, NormaHranaInContributii,
            PlafonAnulareNormaHrana, ValoareTichet]),
        ("OUG 63/2023", [Oug63OreLinieGarda, Oug63AsistentiProportional, Oug63GarziDoarPersonalUnitate, Oug63ZileCOSuntLucrate]),
        ("Plata și altele", [TipRetinereAvans, SumaCardEgalaCuDePlata, ValoareBursaRezident, PlafonBursaRezident, AvertizareGradatieEronata]),
        ("Datele spitalului pentru declarații", [CodCaen, CasaSanatateSpital, RegistrulComertului, AdresaSediu, AdresaFiscala, Telefon, Fax, Email,
            DeclarantNume, DeclarantPrenume, DeclarantFunctie]),
        ("Semnăturile de pe statul de plată", [.. SemnaturiStat.SelectMany(x => new[] { x.Functie, x.Nume })]),
        ("Transparența veniturilor salariale", [.. Transparenta]),
    ];

    /// <summary>
    /// Bazele de calcul cunoscute pentru setările de tip <see cref="TipSetare.BazaCalcul"/> (pe lângă ele, câmpurile
    /// importate din fișa veche): numele mărimii și cum se cheamă pe ecran.
    /// </summary>
    public static readonly IReadOnlyList<(string Cod, string Denumire)> BazeCalcul =
    [
        ("SALBAZAZL", "Salariul de bază al zilelor lucrate"),
        ("SALBAZA", "Salariul de bază întreg"),
        ("SALTARIFAR", "Salariul tarifar"),
        ("SALT201803", "Salariul tarifar din martie 2018"),
    ];

    private static readonly Dictionary<string, DefinitieSetare> PeCod = Toate.ToDictionary(d => d.Cod);

    public static DefinitieSetare Definitie(string cod) =>
        PeCod.TryGetValue(cod, out var d) ? d : throw new ArgumentException($"Setare necunoscută: „{cod}”.");

    public static bool Exista(string cod) => PeCod.ContainsKey(cod);

    /// <summary>Mesajul de eroare pentru o valoare greșită, sau null dacă valoarea e bună.</summary>
    public static string? Verifica(string cod, string valoare)
    {
        var d = Definitie(cod);
        var v = valoare.Trim();
        bool numar = decimal.TryParse(v, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var n);
        return d.Tip switch
        {
            TipSetare.DaNu when v is not ("1" or "0") => $"„{d.Denumire}”: alegeți Da sau Nu.",
            TipSetare.Numar or TipSetare.Suma or TipSetare.Procent when !numar || n < 0 => $"„{d.Denumire}”: scrieți un număr (cu punct pentru zecimale).",
            TipSetare.TipRetinere or TipSetare.TipSpor when !long.TryParse(v, out _) => $"„{d.Denumire}”: alegeți un tip din listă.",
            TipSetare.Data when v.Length > 0 && !DateOnly.TryParseExact(v, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _)
                => $"„{d.Denumire}”: data nu e validă.",
            TipSetare.ListaTipuriGarda when v.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Any(x => !long.TryParse(x, out _))
                => $"„{d.Denumire}”: alegeți tipurile de gardă din listă.",
            TipSetare.Formula when v.Length == 0 => $"„{d.Denumire}”: scrieți formula sau 0.",
            TipSetare.Text when v.Length > d.Lungime => $"„{d.Denumire}”: cel mult {d.Lungime} caractere.",
            TipSetare.Email when v.Length > 200 || (v.Length > 0 && !System.Net.Mail.MailAddress.TryCreate(v, out _))
                => $"„{d.Denumire}”: adresa de e-mail nu e validă.",
            TipSetare.CodCaen when v.Length > 0 && !NomenclatoareAnaf.CoduriCaen.Contains(v)
                => $"„{d.Denumire}”: „{v}” nu e un cod CAEN primit în D112 (4 cifre, ex. 8610).",
            TipSetare.CasaSanatate when v.Length > 0 && !NomenclatoareAnaf.EsteCasaSanatate(v) => $"„{d.Denumire}”: alegeți casa din listă.",
            _ => null,
        };
    }

    public static string Text(bool v) => v ? "1" : "0";

    public static string Text(decimal v) => v.ToString(CultureInfo.InvariantCulture);

    public static string Text(DateOnly? v) => v?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "";

    public static string Text(IEnumerable<long> v) => string.Join(",", v.Order());
}
