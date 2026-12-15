namespace Salarii.Servicii;

// Ce trimite și ce primește ecranul pentru datele lunii: pontajul (orele speciale), concediile, concediile medicale,
// gărzile, reținerile și primele unui angajat.

/// <param name="LunaDeLucru">Luna în care se introduc datele acum.</param>
/// <param name="Pornita">Luna de lucru e pornită (are rândurile angajaților); altfel trebuie pornită întâi.</param>
public sealed record StareLuni(DateOnly LunaDeLucru, bool Pornita, DateOnly? UltimaLunaInchisa, bool PoatePorniPrimaLuna);

/// <summary>
/// Orele speciale ale unei luni. Fără perioadă = toată luna; dacă salariul se schimbă în timpul lunii, orele se
/// introduc separat pentru fiecare parte a lunii (vezi <see cref="LunaAngajat.PerioadePontaj"/>).
/// </summary>
public sealed record OreSpecialeDate(DateOnly Luna, DateOnly? DeLa = null, DateOnly? PanaLa = null,
    decimal OreNoapte = 0, decimal Ore150 = 0, decimal Ore200 = 0, decimal Ore300 = 0, decimal OreDuble = 0,
    decimal ZileAbsente = 0, decimal ZileAbsenteNemotivate = 0, decimal ZileNelucrate = 0, decimal OrePenalizare = 0,
    decimal ZileRepaos = 0);

public sealed record OreSpecialeDto(long Id, DateOnly? DeLa, DateOnly? PanaLa,
    decimal OreNoapte, decimal Ore150, decimal Ore200, decimal Ore300, decimal OreDuble,
    decimal ZileAbsente, decimal ZileAbsenteNemotivate, decimal ZileNelucrate, decimal OrePenalizare, decimal ZileRepaos, bool Modificabil);

/// <param name="MarcaInlocuitor">Cine îl înlocuiește în concediu (opțional).</param>
public sealed record ConcediuDate(long TipConcediuId, DateOnly DeLa, DateOnly PanaLa, bool DinAnulTrecut = false, long? MarcaInlocuitor = null);

public sealed record ConcediuDto(long Id, long TipConcediuId, string Tip, DateOnly? DeLa, DateOnly? PanaLa, int ZileLucratoare,
    bool DinAnulTrecut, long? MarcaInlocuitor, bool Modificabil);

/// <summary>
/// Un certificat de concediu medical. Cuprinde zile dintr-o singură lună calendaristică (pentru luna următoare se
/// introduce certificatul în continuare) și se plătește în luna lui.
/// </summary>
public sealed class ConcediuMedicalDate
{
    public long TipConcediuMedicalId { get; init; }
    public string Seria { get; init; } = "";
    public string Numar { get; init; } = "";
    /// <summary>Data eliberării; goală = prima zi a concediului.</summary>
    public DateOnly? DataCertificat { get; init; }
    public DateOnly DeLa { get; init; }
    public DateOnly PanaLa { get; init; }
    /// <summary>
    /// Certificat în continuarea altuia (care se termină în ziua dinainte). Gol = automat, ca în programul vechi: în
    /// continuare dacă există un astfel de certificat cu același cod de diagnostic.
    /// </summary>
    public bool? Continuare { get; init; }
    /// <summary>
    /// Certificatul inițial, când certificatul e în continuarea unuia care nu e în program (dat înainte de trecerea pe acest
    /// program sau la alt angajator): seria, numărul și prima lui zi. Se folosesc doar cu <see cref="Continuare"/> = da și
    /// numai dacă în program nu există un certificat care să se termine în ziua dinainte.
    /// </summary>
    public string? SeriaInitial { get; init; }
    public string? NumarInitial { get; init; }
    public DateOnly? DataInceputInitial { get; init; }
    public string? CodDiagnostic { get; init; }
    /// <summary>Codul de urgență medico-chirurgicală (cerut la urgențe).</summary>
    public string? CodUrgenta { get; init; }
    /// <summary>Codul bolii infectocontagioase din grupa A (cerut la aceste boli).</summary>
    public string? CodBoalaContagioasa { get; init; }
    /// <summary>CNP-ul copilului (cerut la îngrijirea copilului bolnav).</summary>
    public string? CnpCopil { get; init; }
    /// <summary>
    /// Baza de calcul și zilele ei, scrise de mână (de exemplu din adeverința angajatorului anterior). Goale = se
    /// calculează din veniturile ultimelor luni. La un certificat în continuare baza e cea a certificatului inițial.
    /// </summary>
    public decimal? BazaCalcul { get; init; }
    public int? ZileBazaCalcul { get; init; }
    public MotivPlataPrimaZi MotivPlataPrimaZi { get; init; }
    public LocPrescriere LocPrescriere { get; init; }
    public bool Ambulatoriu { get; init; }
    public bool Spitalizare { get; init; }
    public string? SectieSpital { get; init; }
    public bool ProgramNationalSanatate { get; init; }
    public string? NrAvizMedicExpert { get; init; }
    public string? NumeMedic { get; init; }
    public bool ItmDsp { get; init; }
    public bool Urgenta { get; init; }
    /// <summary>
    /// Diferența de indemnizație pentru luna anterioară, plătită cu acest certificat (ex. procentul crescut la continuare):
    /// partea spitalului și partea din FNUASS, în lei întregi. D112 o declară pe certificat (D_20a, D_21a).
    /// </summary>
    public decimal DiferentaUnitate { get; init; }
    public decimal DiferentaAsigurari { get; init; }
}

/// <summary>Ce rezultă din datele unui certificat, înainte de salvare (și după): baza, procentul, indemnizația pe zi.</summary>
/// <param name="ZileAnterioare">Zilele certificatelor anterioare (la continuare).</param>
/// <param name="BazaDinIstoric">Baza s-a calculat din veniturile din program (nu a fost scrisă de mână).</param>
/// <param name="LuniIstoric">Câte din lunile cerute pentru bază au venituri în program.</param>
/// <param name="Procent">Procentul indemnizației (75 = 75%).</param>
/// <param name="Observatii">Ce e bine de verificat (ex. bază din mai puțin de 6 luni).</param>
public sealed record CalculConcediuMedical(bool Continuare, string SeriaInitial, string NumarInitial, int ZileAnterioare,
    int ZileCalendaristice, int ZileLucratoare, decimal BazaCalcul, int ZileBazaCalcul, bool BazaDinIstoric, int LuniIstoric,
    int LuniCerute, decimal MedieZilnica, decimal Procent, decimal IndemnizatieZilnica, List<string> Observatii);

/// <param name="ZileUnitate">Zilele și sumele pe plătitori, scrise la calculul lunii (0 până atunci).</param>
/// <param name="ContinuareDinAfara">În continuarea unui certificat care nu e în program (seria, numărul și prima zi a
/// celui inițial sunt scrise de mână).</param>
public sealed record ConcediuMedicalDto(long Id, long? TipConcediuMedicalId, string Tip, string CodIndemnizatie, string Seria,
    string Numar, DateOnly? DataCertificat, DateOnly? DeLa, DateOnly? PanaLa, bool Continuare, string SeriaInitial, string NumarInitial,
    int ZileAnterioare, int ZileCalendaristice, int ZileLucratoare, decimal BazaCalcul, int ZileBazaCalcul, decimal MedieZilnica,
    decimal Procent, decimal IndemnizatieZilnica, string CodDiagnostic, string CodUrgenta, string CodBoalaContagioasa, string CnpCopil,
    MotivPlataPrimaZi MotivPlataPrimaZi, LocPrescriere LocPrescriere, bool Ambulatoriu, bool Spitalizare, string SectieSpital,
    bool ProgramNationalSanatate, string NrAvizMedicExpert, string NumeMedic, bool ItmDsp, bool Urgenta,
    int ZileUnitate, decimal SumaUnitate, int ZileBuget, decimal SumaBuget, int ZileFaambp, decimal SumaFaambp, bool Modificabil,
    bool ContinuareDinAfara = false, DateOnly? DataInceputInitial = null, decimal DiferentaUnitate = 0, decimal DiferentaAsigurari = 0,
    bool BazaScrisaDeMana = false);

public sealed record GardaDate(long TipGardaId, DateOnly Data, decimal NrOre, decimal ValoareSuplimentara = 0, int NrLiniiOug63 = 0);

public sealed record GardaDto(long Id, long TipGardaId, string Tip, DateOnly? Data, decimal NrOre, decimal ValoareSuplimentara,
    int NrLiniiOug63, bool Modificabil);

/// <param name="Valoare">Suma lunară (la rețineri cu sumă fixă); la cele în procente procentul e în nomenclator.</param>
/// <param name="DeLa">Gol = luna de lucru.</param>
/// <param name="PanaLa">Gol = până se încheie.</param>
public sealed record RetinereDate(long TipRetinereId, decimal Valoare = 0, DateOnly? DeLa = null, DateOnly? PanaLa = null,
    decimal Comision = 0, string? Act = null, string? Destinatar = null);

public sealed record RetinereDto(long Id, long? TipRetinereId, string Tip, ModCalculRetinere ModCalcul, decimal Valoare,
    DateOnly? DeLa, DateOnly? PanaLa, decimal Comision, string Act, string Destinatar, bool Modificabil);

public sealed record PrimaDate(long TipPrimaId, DateOnly Data, decimal Valoare);

public sealed record PrimaDto(long Id, long? TipPrimaId, string Tip, DateOnly? Data, decimal Valoare, bool Modificabil);

public sealed record PerioadaDto(DateOnly DeLa, DateOnly PanaLa);

/// <summary>Tot ce s-a introdus pentru un angajat într-o lună.</summary>
/// <param name="Modificabila">Luna e deschisă (nu e închisă și a fost pornită).</param>
/// <param name="PerioadePontaj">Părțile lunii pentru pontaj: una, sau mai multe dacă salariul se schimbă în lună.</param>
public sealed record LunaAngajat(long Marca, string Nume, DateOnly Luna, bool Modificabila, List<PerioadaDto> PerioadePontaj,
    List<OreSpecialeDto> OreSpeciale, List<ConcediuDto> Concedii, List<ConcediuMedicalDto> ConcediiMedicale, List<GardaDto> Garzi,
    List<RetinereDto> Retineri, List<PrimaDto> Prime, SumeLunaDto? Sume);
