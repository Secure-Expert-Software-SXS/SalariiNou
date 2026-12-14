namespace Salarii.Calcul;

/// <summary>O perioadă a salariului tarifar (SalariiTarifare). Datele lipsă înseamnă „de la început” / „fără sfârșit”.</summary>
public sealed record SalariuTarifar(DateOnly? DeLa, DateOnly? PanaLa, decimal Valoare);

/// <summary>Tipul unui concediu (concedii_tip.TIP în programul vechi).</summary>
public enum TipConcediu
{
    /// <summary>Tip necunoscut sau lipsă: în calcul contează ca absență.</summary>
    Altul,
    Odihna,
    Evenimente,
    FaraPlata,
    ZiLiberCopilScoala,
}

/// <summary>Concediu din CONCANG (odihnă, evenimente, fără plată etc.).</summary>
public sealed record Concediu(DateOnly? DeLa, DateOnly? PanaLa, int NrZileLucratoare,
    TipConcediu Tip = TipConcediu.Odihna, bool? Platit = true);

/// <summary>Concediu medical (certificat) din CONCMANG.</summary>
public sealed record ConcediuMedical(DateOnly? DeLa, DateOnly? PanaLa, int NrZile, string CodIndemnizatie)
{
    /// <summary>ID_CMA: identificatorul rândului.</summary>
    public long IdCertificat { get; init; }
    /// <summary>concmang.ID: tipul concediului medical (concmed.ID, confcm.ID).</summary>
    public long TipId { get; init; }
    /// <summary>XDE_LA: începutul perioadei de plată a certificatului.</summary>
    public DateOnly? XDeLa { get; init; }
    /// <summary>Certificat inițial (nu continuare).</summary>
    public bool Initial { get; init; } = true;
    /// <summary>ZILE_INI: zilele din certificatele anterioare, la o continuare.</summary>
    public int ZileInitiale { get; init; }
    /// <summary>CUANT_INDE: indemnizația pe zi, calculată la introducerea certificatului.</summary>
    public decimal IndemnizatieZilnica { get; init; }
    /// <summary>MED_ZI_BC: media zilnică a bazei de calcul (folosită la codul 10).</summary>
    public decimal MedieZilnicaBaza { get; init; }
    /// <summary>MOTNURTZI1: motivul pentru care nu se reține prima zi (gol = se reține).</summary>
    public string MotivNeretinereZi1 { get; init; } = "";
    /// <summary>DATAS_SUME: prima zi plătită, salvată la calculul anterior.</summary>
    public DateOnly? DataStartSume { get; init; }
    /// <summary>
    /// Diferența de indemnizație pentru luna anterioară (ex. recalculată la continuare, cu alt procent), în lei: partea
    /// spitalului și partea din fondul de asigurări. Se plătește odată cu certificatul și se declară pe el în D112
    /// (D_20a, D_21a, cuprinse în D_20, D_21). Înlocuiește sumele generale de la „Alte sume” (auditul, I17).
    /// </summary>
    public decimal DiferentaUnitate { get; init; }
    public decimal DiferentaAsigurari { get; init; }
}

/// <summary>O gardă efectuată (Garzi_Ang).</summary>
public sealed record Garda(DateOnly Data, long IdGarda, decimal NrOre)
{
    /// <summary>VAL_SUPL: sumă suplimentară introdusă manual.</summary>
    public decimal ValoareSuplimentara { get; init; }
    /// <summary>NRLINIIO63: liniile de gardă pentru OUG 63/2023.</summary>
    public int NrLiniiOug63 { get; init; }
}

/// <summary>O perioadă cu date posibil lipsă (ex. toate concediile medicale ale mărcii, din orice lună).</summary>
public sealed record PerioadaDate(DateOnly? DeLa, DateOnly? PanaLa);

/// <summary>Rând din OreSpeciale (absențe, ore suplimentare, de noapte etc., pe o perioadă).</summary>
public sealed record OreSpecialePerioada(DateOnly? DeLa, DateOnly? PanaLa, decimal ZileAbsente, decimal ZileNelucrate)
{
    public decimal OreNoapte { get; init; }
    public decimal Ore150 { get; init; }
    public decimal Ore200 { get; init; }
    public decimal Ore300 { get; init; }
    public decimal OreDuble { get; init; }
    public decimal ZileRepaos { get; init; }
    public decimal OrePenalizare { get; init; }
}

public enum TipSporBaza
{
    /// <summary>Tip 4 în nomenclatorul de sporuri.</summary>
    IndemnizatieConducere = 4,
    /// <summary>Tip 6 în nomenclatorul de sporuri.</summary>
    SalariuMerit = 6,
}

/// <summary>Indemnizație de conducere sau salariu de merit acordat angajatului (spang + sporuri).</summary>
public sealed record SporBaza(TipSporBaza Tip, bool SumaFixa, decimal Procent, decimal Valoare, DateOnly? DeLa, DateOnly? PanaLa);

/// <summary>Un spor acordat angajatului (spang + sporuri), altul decât conducerea și meritul.</summary>
public sealed record SporAngajat
{
    /// <summary>ID-ul sporului din nomenclator (sporuri.ID = spang.ID).</summary>
    public required long SporId { get; init; }
    /// <summary>Tipul sporului (sporuri.TIP): 12 = CFP, ≥ 50 = sporuri care se plătesc și la concediu.</summary>
    public required int Tip { get; init; }
    /// <summary>Modul de calcul (sporuri.MODCALCUL): „Suma fixa”, „Procent…”, „…garzi…”.</summary>
    public required string ModCalcul { get; init; }
    public required decimal Procent { get; init; }
    /// <summary>Valoarea din spang (suma fixă acordată angajatului).</summary>
    public required decimal Valoare { get; init; }
    /// <summary>spang.NRORE: orele lucrate în condițiile sporului (folosit la sporul Covid, plătit pe ore).</summary>
    public decimal NrOre { get; init; }
    public DateOnly? DeLa { get; init; }
    public DateOnly? PanaLa { get; init; }
    /// <summary>sporuri.ABREVIERE (ex. „SpDoctorat”).</summary>
    public string Abreviere { get; init; } = "";
    /// <summary>sporuri.INTRASALBZ = 1: sporul e inclus în salariul de bază și nu se calculează aici.</summary>
    public bool IntraInSalariulDeBaza { get; init; }
    /// <summary>Sporuri_Config „SporAnulatBySporCovid”.</summary>
    public bool AnulatDeSporCovid { get; init; }

    public bool EsteSumaFixa => ModCalcul.Trim().Equals("suma fixa", StringComparison.OrdinalIgnoreCase);
    /// <summary>Ca <c>Occurs("Procent", ModCalcul)</c>: contează literele mari.</summary>
    public bool EsteProcent => ModCalcul.Contains("Procent", StringComparison.Ordinal);
    public bool EsteLaGarzi => ModCalcul.Contains("garzi", StringComparison.OrdinalIgnoreCase);
}

/// <summary>O primă din PrimeAng.</summary>
public sealed record Prima(DateOnly? Data, decimal Valoare);

/// <summary>O lună închisă din tabelul Istoric (pentru media concediului de odihnă).</summary>
public sealed record LunaIstoric(string Luna, decimal SalariuBaza, decimal ZileLucrate);

/// <summary>Tot ce trebuie pentru calculul unei mărci într-o lună.</summary>
public sealed record IntrareAngajat
{
    public required long Marca { get; init; }
    public required string TipContract { get; init; }
    /// <summary>„Salariu pe 8 ore”; dacă nu, indemnizația de conducere se dublează (ca în programul vechi).</summary>
    public required bool Salariu8Ore { get; init; }
    public required int VechimeAni { get; init; }
    public DateOnly? DataAngajare { get; init; }
    public DateOnly? DataIncetare { get; init; }
    /// <summary>Angajatul e activ (fp.Activ) – determinat la deschiderea lunii.</summary>
    public bool Activ { get; init; } = true;
    /// <summary>Ore pe zi ale regimului de lucru (OreRegLuc).</summary>
    public decimal OreRegimLucru { get; init; } = 8;

    /// <summary>Istoricul salariului tarifar, în ordinea din tabel.</summary>
    public required IReadOnlyList<SalariuTarifar> SalariiTarifare { get; init; }
    public IReadOnlyList<Concediu> Concedii { get; init; } = [];
    public IReadOnlyList<ConcediuMedical> ConcediiMedicale { get; init; } = [];
    /// <summary>
    /// Concediile medicale ale mărcii din afara filtrului lunii, așa cum sunt în tabel. Împreună cu
    /// <see cref="ConcediiMedicale"/> dau toate zilele de concediu medical, folosite la zilele pentru sporuri.
    /// </summary>
    public IReadOnlyList<PerioadaDate> AlteConcediiMedicale { get; init; } = [];
    /// <summary>
    /// Certificatele medicale cu LUNA = luna de calcul (de aici se calculează indemnizațiile). Pot diferi puțin de
    /// <see cref="ConcediiMedicale"/>, care are și filtrul pe perioada XDE_LA – XPANA_LA.
    /// </summary>
    public IReadOnlyList<ConcediuMedical> ConcediiMedicaleDePlata { get; init; } = [];
    /// <summary>Gărzile din luna de calcul.</summary>
    public IReadOnlyList<Garda> Garzi { get; init; } = [];
    /// <summary>Rândurile din OreSpeciale ale mărcii, în ordinea din tabel.</summary>
    public IReadOnlyList<OreSpecialePerioada> OreSpeciale { get; init; } = [];
    public IReadOnlyList<SporBaza> SporuriBaza { get; init; } = [];
    public IReadOnlyList<SporAngajat> Sporuri { get; init; } = [];
    public IReadOnlyList<Prima> Prime { get; init; } = [];
    /// <summary>Lunile din Istoric ale mărcii.</summary>
    public IReadOnlyList<LunaIstoric> Istoric { get; init; } = [];

    // Valori introduse manual pe fișă.
    public decimal ProcentSporSuplimentar { get; init; }
    public decimal SporSuplimentarFix { get; init; }
    public decimal CoPlatit { get; init; }
    public decimal Prima2 { get; init; }
    public decimal Premii { get; init; }
    public decimal Diferente { get; init; }
    /// <summary>Diferențe de concediu medical (DifCmSoc, DifCmAsig) introduse manual.</summary>
    public decimal DiferentaCMUnitate { get; init; }
    public decimal DiferentaCMAsigurari { get; init; }
    /// <summary>SumCmp1802 de pe fișă (intră în venitul brut).</summary>
    public decimal SumCmp1802 { get; init; }

    /// <summary>Fara_Bonuri: fără normă de hrană.</summary>
    public bool FaraBonuri { get; init; }
    /// <summary>lNormaHran: norma de hrană introdusă manual (<see cref="NormaHrana"/>).</summary>
    public bool NormaHranaManuala { get; init; }
    public decimal NormaHrana { get; init; }

    /// <summary>Categoria pentru OUG 63/2023 (deja rezolvată din fișă sau din funcție), ex. „PersonalSpecialitateMedical_Altul”.</summary>
    public string TipAngajatOug63 { get; init; } = "";
    /// <summary>Există o altă fișă cu același CNP, cu contract care nu e de gărzi (setarea 147).</summary>
    public bool AreAltContractInUnitate { get; init; }
    /// <summary>Funcția are bifa UMF (orele de penalizare se dublează la cei fără salariu pe 8 ore).</summary>
    public bool FunctieUmf { get; init; }

    // ---- Contribuții, deducere, impozit

    /// <summary>CNP-ul (din el se află vârsta, pentru deducerea tinerilor).</summary>
    public string Cnp { get; init; } = "";
    /// <summary>TipLocM: „PRINCIPAL” sau „SECUNDAR”; deducerea personală se dă doar la locul de muncă principal.</summary>
    public string TipLocMunca { get; init; } = "PRINCIPAL";
    /// <summary>Numărul persoanelor în întreținere (dedang cu PI bifat).</summary>
    public int PersoaneIntretinere { get; init; }
    /// <summary>CNP-urile persoanelor în întreținere înscrise la școală (dedang.SCOALA = 1).</summary>
    public IReadOnlyList<string> CnpCopiiScoala { get; init; } = [];
    /// <summary>Salariul de încadrare (SalIncadrare), comparat cu salariul minim.</summary>
    public decimal SalariuIncadrare { get; init; }
    /// <summary>Are dreptul la salariul minim pentru studii superioare (peste 1 an vechime și funcție cu studii superioare).</summary>
    public bool SalariuMinimStudiiSuperioare { get; init; }
    /// <summary>Pensionar (orice fel de pensie): nu e asigurat la șomaj.</summary>
    public bool Pensionar { get; init; }
    /// <summary>
    /// Pensionar pentru limită de vârstă: exceptat de la baza minimă de CAS/CASS la timp parțial (art. 146 alin. 5^7
    /// lit. d CF; D112 motivExc 4). Celelalte pensii nu scutesc.
    /// </summary>
    public bool PensionarLimitaVarsta { get; init; }
    /// <summary>Elev sau student sub 26 de ani, într-o formă de școlarizare: exceptat de la baza minimă (lit. a; motivExc 1).</summary>
    public bool ElevStudentSub26 { get; init; }
    /// <summary>Scutiri din gradul de handicap (de la baza minimă; D112 motivExc 3).</summary>
    public bool ScutitCas { get; init; }
    public bool ScutitCass { get; init; }
    public bool ScutitImpozit { get; init; }
    /// <summary>nCalcImp = 1: nu se calculează impozit.</summary>
    public bool FaraImpozit { get; init; }
    /// <summary>VBr_DepMin = 1: unitatea nu suportă diferența de CAS/CASS până la salariul minim.</summary>
    public bool VenitBrutDepasesteMinim { get; init; }
    public SindicatAngajat Sindicat { get; init; } = new(false, "0");
    /// <summary>ImpozitDif: diferență de impozit introdusă manual (contează la cumulul de funcții).</summary>
    public decimal ImpozitDiferenta { get; init; }
    /// <summary>ImpNhSupl: impozit suplimentar pe norma de hrană, introdus manual.</summary>
    public decimal ImpozitNormaHranaSuplimentar { get; init; }
    /// <summary>Tichete de masă: număr introdus manual (bm_manual) sau dreptul lunar (Drept_Bonuri).</summary>
    public bool BonuriManual { get; init; }
    public decimal NrBonuriManual { get; init; }
    public decimal DreptBonuri { get; init; }
    /// <summary>Certificatele medicale care ating luna de calcul (pentru bazele CAS și CASS).</summary>
    public IReadOnlyList<ConcediuMedicalLuna> ConcediiMedicaleSuprapuse { get; init; } = [];
    /// <summary>Reținerile valabile în luna de calcul.</summary>
    public IReadOnlyList<RetinereAngajat> Retineri { get; init; } = [];
    /// <summary>Sumele de pe celelalte contracte ale aceleiași persoane (null = fără cumul).</summary>
    public SumeContributiiCnp? ContributiiAlteContracte { get; init; }

    // ---- Verificări la calculul pentru toți angajații (FoxPro btnCalcul.Click ~5391)
    /// <summary>VECH_LUNI: lunile de vechime peste anii întregi (0 = angajatul a împlinit exact anii).</summary>
    public int VechimeLuni { get; init; }
    /// <summary>CALCSPVECH: salariul a fost deja mărit pentru noua tranșă de vechime.</summary>
    public bool SporVechimeRecalculat { get; init; }
    /// <summary>Funcție de conducere (Functii.Conducere = 1): se verifică gradul, nu gradația.</summary>
    public bool FunctieConducere { get; init; }
    public int GradId { get; init; }
    public int GradatieId { get; init; }

    // ---- Plata (FoxPro ~10187–10381)
    /// <summary>Spor21: diferențe de salariu net introduse manual (se adaugă la plată).</summary>
    public decimal DiferenteNet { get; init; }
    /// <summary>ImpBMSupl: impozit suplimentar pe tichete, introdus manual (intră în rețineri).</summary>
    public decimal ImpozitBonuriSuplimentar { get; init; }
    /// <summary>Angajatul are card de salariu (NrCard completat).</summary>
    public bool AreCard { get; init; }
    /// <summary>Suma pe card de pe fișă (păstrată doar dacă setarea 102 nu cere recalcularea ei).</summary>
    public decimal SumaCard { get; init; }
    /// <summary>Ajutoarele de deces acordate în luna de calcul (AjDeces).</summary>
    public decimal AjutorDeces { get; init; }
    /// <summary>Tipul bursei de medic rezident (null = fără bursă).</summary>
    public TipBursa? Bursa { get; init; }
    /// <summary>ValBursa_D: diferențe la bursă, introduse manual.</summary>
    public decimal DiferenteBursa { get; init; }
    /// <summary>Orele pe zi ale normei întregi pentru regimul de lucru (RegLuc.Norma, altfel parlun.OreLucZi sau 8).</summary>
    public decimal OreNormaZi { get; init; } = 8;
    /// <summary>RegLuc.SalIntDubl: la timp parțial, salariul de încadrare se aduce la norma întreagă.</summary>
    public bool SalariuIntregLaTimpPartial { get; init; } = true;

    /// <summary>
    /// Câmpurile numerice ale fișei, după numele din FoxPro (ex. SALT201803). Unele setări (78, 79, 80) dau baza
    /// de calcul ca nume de câmp; vezi <see cref="ExpresieBaza"/>.
    /// </summary>
    public IReadOnlyDictionary<string, decimal> CampuriFisa { get; init; } = new Dictionary<string, decimal>();
}
