namespace Salarii.Domeniu;

// Parametrii legali și setările spitalului. Toate au perioadă de valabilitate (gol = fără sfârșit), ca o lună
// recalculată mai târziu să folosească exact valorile de atunci.

/// <summary>Codurile parametrilor legali numerici.</summary>
public static class CoduriParametri
{
    public const string SalariuMinim = "SalariuMinim";
    public const string SalariuMinimStudiiSuperioare = "SalariuMinimStudiiSuperioare";
    public const string SalariuMediu = "SalariuMediu";
    public const string ProcentSomaj = "ProcentSomaj";
    public const string ProcentCas = "ProcentCas";
    public const string ProcentCass = "ProcentCass";
    public const string ProcentImpozitTichete = "ProcentImpozitTichete";
    public const string ProcentSporNoapte = "ProcentSporNoapte";
    public const string ProcentCam = "ProcentCam";
    /// <summary>CAS plătit de angajator pentru condiții deosebite / speciale de muncă (Codul fiscal, art. 138 lit. b, c).</summary>
    public const string ProcentCasAngajatorDeosebite = "ProcentCasAngajatorDeosebite";
    public const string ProcentCasAngajatorSpeciale = "ProcentCasAngajatorSpeciale";
    /// <summary>parlun.ORELUCZI: orele pe zi ale normei întregi, când regimul de lucru nu o spune.</summary>
    public const string OreNormaZi = "OreNormaZi";

    // Deducerea personală (Codul fiscal, forma din 2023): procente din salariul minim, pentru venitul brut până la
    // salariul minim, după numărul persoanelor în întreținere.
    public const string DeducereProcent0Persoane = "DeducereProcent0Persoane";
    public const string DeducereProcent1Persoana = "DeducereProcent1Persoana";
    public const string DeducereProcent2Persoane = "DeducereProcent2Persoane";
    public const string DeducereProcent3Persoane = "DeducereProcent3Persoane";
    /// <summary>4 sau mai multe persoane în întreținere.</summary>
    public const string DeducereProcent4Persoane = "DeducereProcent4Persoane";
    /// <summary>Lățimea unei tranșe de venit peste salariul minim (lei).</summary>
    public const string DeducerePasVenit = "DeducerePasVenit";
    /// <summary>Cu câte puncte procentuale scade deducerea la fiecare tranșă.</summary>
    public const string DeducereScaderePeTransa = "DeducereScaderePeTransa";
    /// <summary>Peste salariul minim + această sumă nu se mai acordă deducere de bază.</summary>
    public const string DeducereVenitMaximPesteSalariuMinim = "DeducereVenitMaximPesteSalariuMinim";
    /// <summary>Deducerea suplimentară pentru tineri: procent din salariul minim, sub vârsta dată.</summary>
    public const string DeducereProcentTanar = "DeducereProcentTanar";
    public const string DeducereVarstaTanar = "DeducereVarstaTanar";
    /// <summary>Deducerea suplimentară pentru fiecare copil înscris la școală, sub vârsta dată (lei).</summary>
    public const string DeducereCopilScoala = "DeducereCopilScoala";
    public const string DeducereVarstaCopil = "DeducereVarstaCopil";

    // Suma neimpozabilă pentru salariul minim (2024): suma, plafonul venitului brut și dacă venitul se compară fără
    // norma de hrană (1 = da).
    public const string SumaNeimpozabilaSalariuMinim = "SumaNeimpozabilaSalariuMinim";
    public const string SumaNeimpozabilaPlafonVenit = "SumaNeimpozabilaPlafonVenit";
    public const string SumaNeimpozabilaFaraNormaHrana = "SumaNeimpozabilaFaraNormaHrana";

    // Vărsământul pentru persoanele cu handicap neîncadrate (Legea 448/2006, art. 78): procentul obligatoriu de angajați
    // cu handicap, pragul de la care există obligația (numărul mediu de angajați) și cât din salariul minim se plătește
    // pentru fiecare loc neocupat.
    public const string FondHandicapProcentAngajati = "FondHandicapProcentAngajati";
    public const string FondHandicapPragAngajati = "FondHandicapPragAngajati";
    public const string FondHandicapProcentSalariuMinim = "FondHandicapProcentSalariuMinim";

    // Valori legale care în programul vechi erau scrise în cod (auditul, I15). Un spital creat înainte de ele le primește
    // cu trimiterea parametrilor centrali; până atunci motorul folosește valoarea de azi (ConversieMotor.ParametruSau).
    /// <summary>Cât se plătesc orele din coloanele „150%”, „200%” și „300%” ale pontajului (% din tariful orar).</summary>
    public const string OreSuplimentareProcent150 = "OreSuplimentareProcent150";
    public const string OreSuplimentareProcent200 = "OreSuplimentareProcent200";
    public const string OreSuplimentareProcent300 = "OreSuplimentareProcent300";
    /// <summary>Plafonul lunar al bazei concediului medical, în salarii minime (baza totală: de 6 ori).</summary>
    public const string ConcediuMedicalPlafonSalariiMinime = "ConcediuMedicalPlafonSalariiMinime";
    // Sumele din OUG 63/2023 pentru personalul medical (în programul vechi „OG 42/2023”).
    public const string Oug63MediciPrimariSpecialisti1Garda = "Oug63MediciPrimariSpecialisti1Garda";
    public const string Oug63MediciPrimariSpecialisti2Garzi = "Oug63MediciPrimariSpecialisti2Garzi";
    public const string Oug63MediciRezidenti1Garda = "Oug63MediciRezidenti1Garda";
    public const string Oug63MediciRezidenti2Garzi = "Oug63MediciRezidenti2Garzi";
    public const string Oug63Biologi2Garzi = "Oug63Biologi2Garzi";
    public const string Oug63AsistentiTehnicieni = "Oug63AsistentiTehnicieni";
    public const string Oug63AltPersonalPeZiRepaus = "Oug63AltPersonalPeZiRepaus";
    public const string Oug63AltPersonalMaxim = "Oug63AltPersonalMaxim";
}

/// <summary>Cum se arată un parametru legal pe ecran: denumirea și unitatea („lei”, „%”, „ani” ...).</summary>
public sealed record DefinitieParametru(string Cod, string Denumire, string Unitate);

/// <summary>Parametrii legali pe grupe, în ordinea din ecran, cu denumirile pentru utilizatori.</summary>
public static class DefinitiiParametri
{
    public const string DaNu = "da/nu";

    public static readonly IReadOnlyList<(string Titlu, DefinitieParametru[] Parametri)> Grupe =
    [
        ("Salarii de referință", [
            new(CoduriParametri.SalariuMinim, "Salariul minim brut", "lei"),
            new(CoduriParametri.SalariuMinimStudiiSuperioare, "Salariul minim pentru studii superioare", "lei"),
            new(CoduriParametri.SalariuMediu, "Câștigul salarial mediu brut", "lei"),
        ]),
        ("Contribuții", [
            new(CoduriParametri.ProcentCas, "CAS (pensie), reținut de la angajat", "%"),
            new(CoduriParametri.ProcentCass, "CASS (sănătate), reținut de la angajat", "%"),
            new(CoduriParametri.ProcentSomaj, "Șomaj, reținut de la angajat", "%"),
            new(CoduriParametri.ProcentCam, "CAM, plătit de unitate", "%"),
            new(CoduriParametri.ProcentCasAngajatorDeosebite, "CAS plătit de unitate, condiții deosebite de muncă", "%"),
            new(CoduriParametri.ProcentCasAngajatorSpeciale, "CAS plătit de unitate, condiții speciale de muncă", "%"),
            new(CoduriParametri.ProcentImpozitTichete, "Impozitul pe tichete", "%"),
        ]),
        ("Program de lucru", [
            new(CoduriParametri.OreNormaZi, "Orele pe zi ale normei întregi", "ore"),
            new(CoduriParametri.ProcentSporNoapte, "Sporul pentru munca de noapte", "%"),
            new(CoduriParametri.OreSuplimentareProcent150, "Orele suplimentare din coloana „150%” se plătesc cu", "% din tariful orar"),
            new(CoduriParametri.OreSuplimentareProcent200, "Orele suplimentare din coloana „200%” se plătesc cu", "% din tariful orar"),
            new(CoduriParametri.OreSuplimentareProcent300, "Orele suplimentare din coloana „300%” se plătesc cu", "% din tariful orar"),
        ]),
        ("Concediile medicale", [
            new(CoduriParametri.ConcediuMedicalPlafonSalariiMinime, "Baza de calcul a unei luni, cel mult", "salarii minime"),
        ]),
        ("Deducerea personală", [
            new(CoduriParametri.DeducereProcent0Persoane, "Fără persoane în întreținere", "% din salariul minim"),
            new(CoduriParametri.DeducereProcent1Persoana, "O persoană în întreținere", "% din salariul minim"),
            new(CoduriParametri.DeducereProcent2Persoane, "Două persoane în întreținere", "% din salariul minim"),
            new(CoduriParametri.DeducereProcent3Persoane, "Trei persoane în întreținere", "% din salariul minim"),
            new(CoduriParametri.DeducereProcent4Persoane, "Patru sau mai multe persoane în întreținere", "% din salariul minim"),
            new(CoduriParametri.DeducerePasVenit, "Lățimea unei tranșe de venit peste salariul minim", "lei"),
            new(CoduriParametri.DeducereScaderePeTransa, "Cu cât scade deducerea la fiecare tranșă", "puncte procentuale"),
            new(CoduriParametri.DeducereVenitMaximPesteSalariuMinim, "Se acordă până la salariul minim plus", "lei"),
            new(CoduriParametri.DeducereProcentTanar, "Deducerea suplimentară pentru tineri", "% din salariul minim"),
            new(CoduriParametri.DeducereVarstaTanar, "Tineri: sub vârsta de", "ani"),
            new(CoduriParametri.DeducereCopilScoala, "Deducerea pentru fiecare copil înscris la școală", "lei"),
            new(CoduriParametri.DeducereVarstaCopil, "Copii: sub vârsta de", "ani"),
        ]),
        ("Suma neimpozabilă pentru salariul minim", [
            new(CoduriParametri.SumaNeimpozabilaSalariuMinim, "Suma neimpozabilă", "lei"),
            new(CoduriParametri.SumaNeimpozabilaPlafonVenit, "Se acordă până la venitul brut de", "lei"),
            new(CoduriParametri.SumaNeimpozabilaFaraNormaHrana, "Venitul se compară fără indemnizația de hrană", DaNu),
        ]),
        ("Persoanele cu handicap neîncadrate (Legea 448/2006, art. 78)", [
            new(CoduriParametri.FondHandicapProcentAngajati, "Angajați cu handicap obligatorii", "% din numărul mediu de angajați"),
            new(CoduriParametri.FondHandicapPragAngajati, "Obligația există de la un număr mediu de", "angajați"),
            new(CoduriParametri.FondHandicapProcentSalariuMinim, "Pentru fiecare loc neocupat se plătește", "% din salariul minim"),
        ]),
        ("Sumele din OUG 63/2023 (personalul medical)", [
            new(CoduriParametri.Oug63MediciPrimariSpecialisti1Garda, "Medici primari și specialiști, o gardă", "lei"),
            new(CoduriParametri.Oug63MediciPrimariSpecialisti2Garzi, "Medici primari și specialiști, două sau mai multe gărzi", "lei"),
            new(CoduriParametri.Oug63MediciRezidenti1Garda, "Medici rezidenți, o gardă", "lei"),
            new(CoduriParametri.Oug63MediciRezidenti2Garzi, "Medici rezidenți, două sau mai multe gărzi", "lei"),
            new(CoduriParametri.Oug63Biologi2Garzi, "Biologi, chimiști, biochimiști, două sau mai multe gărzi", "lei"),
            new(CoduriParametri.Oug63AsistentiTehnicieni, "Asistenți și tehnicieni", "lei"),
            new(CoduriParametri.Oug63AltPersonalPeZiRepaus, "Alt personal, pentru o zi de repaus lucrată", "lei"),
            new(CoduriParametri.Oug63AltPersonalMaxim, "Alt personal, cel mult pe lună", "lei"),
        ]),
    ];

    /// <summary>Denumirea unui parametru pentru utilizatori (codul, dacă nu e în listă).</summary>
    public static string Denumire(string cod) =>
        Grupe.SelectMany(g => g.Parametri).FirstOrDefault(p => p.Cod == cod)?.Denumire ?? cod;
}

/// <summary>Un parametru legal numeric cu perioadă de valabilitate (salariu minim, procente de contribuții …).</summary>
public class ParametruLegal : IPerioada
{
    public long Id { get; set; }
    public string Cod { get; set; } = "";
    public DateOnly ValabilDeLa { get; set; }
    public DateOnly? ValabilPanaLa { get; set; }
    public decimal Valoare { get; set; }
    /// <summary>
    /// Valoarea a fost adăugată de administratorul spitalului (legea s-a schimbat și actualizarea pentru toate
    /// spitalele nu a sosit încă), nu vine din șablonul național sau din import.
    /// </summary>
    public bool AdaugatDeSpital { get; set; }
}

/// <summary>
/// Procentul indemnizației de concediu medical după durata concediului, pentru un cod de indemnizație (ex. codul 01
/// din 1 august 2025: 55% până la 7 zile, 65% între 8 și 14 zile, 75% de la 15 zile). Când există o grilă valabilă
/// la data certificatului, ea are prioritate față de procentul din tranșele tipului de concediu.
/// </summary>
public class ProcentConcediuMedical : IPerioada
{
    public long Id { get; set; }
    public string CodIndemnizatie { get; set; } = "";
    public DateOnly ValabilDeLa { get; set; }
    public DateOnly? ValabilPanaLa { get; set; }
    /// <summary>Zilele calendaristice ale concediului, cu cele din certificatele anterioare (la continuare).</summary>
    public int ZileDeLa { get; set; }
    public int ZilePanaLa { get; set; }
    /// <summary>Procentul ca fracție (0,55 = 55%).</summary>
    public decimal Procent { get; set; }
}

/// <summary>O tranșă din grila de impozitare (grilaimp.dbf).</summary>
public class TransaImpozit : IPerioada
{
    public long Id { get; set; }
    public DateOnly ValabilDeLa { get; set; }
    public DateOnly? ValabilPanaLa { get; set; }
    public decimal VenitDeLa { get; set; }
    public decimal VenitPanaLa { get; set; }
    /// <summary>Procentul ca fracție (0,10 = 10%).</summary>
    public decimal Procent { get; set; }
}

/// <summary>O tranșă din grila sporului de vechime (sporvec.DBF), în ordinea din tabel.</summary>
public class TransaVechime
{
    public long Id { get; set; }
    public DateOnly ValabilDeLa { get; set; }
    public DateOnly? ValabilPanaLa { get; set; }
    public int Ordine { get; set; }
    public int AniDeLa { get; set; }
    public int AniPanaLa { get; set; }
    public decimal Procent { get; set; }
    /// <summary>PROC2009: procentul inclus în salariul de bază.</summary>
    public decimal ProcentInclusInSalariu { get; set; }
    public int GradatieId { get; set; }
    public int GradId { get; set; }
}

/// <summary>
/// O setare a spitalului, după numele ei (lista completă, cu explicații: <see cref="SetariSpital"/>), cu perioadă
/// de valabilitate. Valoarea e text în format fix: „1”/„0” pentru da/nu, numere cu punct zecimal, date
/// „aaaa-ll-zz”, liste separate prin virgulă.
/// </summary>
public class Setare
{
    public long Id { get; set; }
    public string Cod { get; set; } = "";
    public DateOnly ValabilDeLa { get; set; }
    public DateOnly? ValabilPanaLa { get; set; }
    public string Valoare { get; set; } = "";
}

/// <summary>
/// Setările programului vechi (setari.dbf), copiate la import doar ca referință: calculul nu le folosește (le
/// folosește pe cele din <see cref="Setare"/>). Unele vor fi utile la rapoarte și exporturi (etapa 4).
/// </summary>
public class SetareProgramVechi
{
    public long Id { get; set; }
    public int Numar { get; set; }
    public string Descriere { get; set; } = "";
    public decimal ValoareNumerica { get; set; }
    public string ValoareText { get; set; } = "";
}

/// <summary>O zi din calendar: lucrătoare sau nu (zile.dbf).</summary>
public class ZiCalendar
{
    public DateOnly Data { get; set; }
    public bool Lucratoare { get; set; }
}
