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
    /// <summary>parlun.ORELUCZI: orele pe zi ale normei întregi, când regimul de lucru nu o spune.</summary>
    public const string OreNormaZi = "OreNormaZi";
}

/// <summary>Un parametru legal numeric cu perioadă de valabilitate (salariu minim, procente de contribuții …).</summary>
public class ParametruLegal
{
    public long Id { get; set; }
    public string Cod { get; set; } = "";
    public DateOnly ValabilDeLa { get; set; }
    public DateOnly? ValabilPanaLa { get; set; }
    public decimal Valoare { get; set; }
}

/// <summary>
/// Procentul indemnizației de concediu medical după durata concediului, pentru un cod de indemnizație (ex. codul 01
/// din 1 august 2025: 55% până la 7 zile, 65% între 8 și 14 zile, 75% de la 15 zile). Când există o grilă valabilă
/// la data certificatului, ea are prioritate față de procentul din tranșele tipului de concediu.
/// </summary>
public class ProcentConcediuMedical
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
public class TransaImpozit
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
