namespace Salarii.Calcul;

// Intrările și parametrii pentru contribuții, deducerea personală și impozit (FoxPro ~9633–10183).

/// <summary>
/// Un certificat medical al mărcii care atinge luna de calcul (luna de început ≤ luna de calcul ≤ luna de sfârșit),
/// cu sumele salvate. Pentru certificatele plătite în luna de calcul, motorul folosește sumele calculate acum.
/// </summary>
public sealed record ConcediuMedicalLuna(long IdCertificat, string Luna, DateOnly? PanaLa)
{
    /// <summary>Codul de indemnizație din nomenclatorul tipului de concediu (concmed.COD_INDEMN).</summary>
    public string CodIndemnizatieTip { get; init; } = "";
    public decimal SumaAngajator { get; init; }
    public decimal SumaBuget { get; init; }
    public decimal SumaFaambp { get; init; }
}

/// <summary>O reținere din retang valabilă în luna de calcul, cu datele din nomenclatorul de rețineri.</summary>
public sealed record RetinereAngajat(long Id, decimal Val1, decimal Comision1, decimal Comision2)
{
    /// <summary>Din nomenclator: reținerea e avans (Avans) sau avans de concediu de odihnă (AvansCO).</summary>
    public bool Avans { get; init; }
    public bool AvansConcediu { get; init; }
    /// <summary>Tipul din nomenclator (CHIRII, POPRIRI, COMISION CEC, ALTE …), pentru defalcarea reținerilor.</summary>
    public string Tip { get; init; } = "";
    /// <summary>Modul de calcul din nomenclator (gol dacă reținerea nu e în nomenclator).</summary>
    public string ModCalcul { get; init; } = "";
    /// <summary>Procentul din nomenclator, ca fracție (0,01 = 1%).</summary>
    public decimal Procent { get; init; }
}

/// <summary>O reținere cu valoarea ei din luna de calcul (în FoxPro scrisă înapoi în retang.Valoare).</summary>
public sealed record RetinereCalculata(long Id, decimal Valoare);

/// <summary>Cotizația de sindicat a angajatului: formula vine din nomenclatorul de sindicate sau din setările 51/52.</summary>
public sealed record SindicatAngajat(bool Membru, string Formula, decimal Plafon = 0);

/// <summary>
/// Bazele și contribuțiile deja calculate pe celelalte contracte ale aceleiași persoane (același CNP, marcă mai mică),
/// la cumulul de funcții (setarea 91). Contribuțiile se calculează pe totalul persoanei, apoi se scade ce s-a
/// reținut deja, ca suma pe CNP să nu aibă diferențe de rotunjire.
/// </summary>
public sealed record SumeContributiiCnp
{
    public decimal BazaSomaj { get; init; }
    public decimal Somaj { get; init; }
    public decimal BazaCas { get; init; }
    public decimal BazaCasCm { get; init; }
    public decimal Cas { get; init; }
    public decimal CasSalariu { get; init; }
    public decimal CasCm { get; init; }
    public decimal CasUnitate { get; init; }
    public decimal BazaCass { get; init; }
    public decimal Cass { get; init; }
    public decimal CassUnitate { get; init; }
    public decimal BazaImpozit { get; init; }
    public decimal NormaHrana { get; init; }
    /// <summary>Impozitul fără diferențele introduse manual (Impozit − ImpozitDif).</summary>
    public decimal Impozit { get; init; }
    public decimal ImpozitNormaHrana { get; init; }

    public static SumeContributiiCnp operator +(SumeContributiiCnp a, SumeContributiiCnp b) => new()
    {
        BazaSomaj = a.BazaSomaj + b.BazaSomaj,
        Somaj = a.Somaj + b.Somaj,
        BazaCas = a.BazaCas + b.BazaCas,
        BazaCasCm = a.BazaCasCm + b.BazaCasCm,
        Cas = a.Cas + b.Cas,
        CasSalariu = a.CasSalariu + b.CasSalariu,
        CasCm = a.CasCm + b.CasCm,
        CasUnitate = a.CasUnitate + b.CasUnitate,
        BazaCass = a.BazaCass + b.BazaCass,
        Cass = a.Cass + b.Cass,
        CassUnitate = a.CassUnitate + b.CassUnitate,
        BazaImpozit = a.BazaImpozit + b.BazaImpozit,
        NormaHrana = a.NormaHrana + b.NormaHrana,
        Impozit = a.Impozit + b.Impozit,
        ImpozitNormaHrana = a.ImpozitNormaHrana + b.ImpozitNormaHrana,
    };
}

/// <summary>Tipul de bursă al unui medic rezident (BurseRezidenti_TipBurse).</summary>
public sealed record TipBursa(bool SeAcorda, bool ValoriPrestabilite, decimal Valoare, decimal Plafon);

/// <summary>O tranșă din grila de impozitare (grilaimp); procentul e fracție (0,10 = 10%).</summary>
public sealed record TransaImpozit(decimal DeLa, decimal PanaLa, decimal Procent);

/// <summary>
/// Deducerea personală din Codul fiscal (forma din 1 ianuarie 2023): procent din salariul minim, după venitul brut și
/// numărul persoanelor în întreținere; procentul scade cu <see cref="ScaderePeTransa"/> puncte la fiecare
/// <see cref="PasVenit"/> lei peste salariul minim, până la salariul minim + <see cref="VenitMaximPesteSalariuMinim"/>.
/// Plus deducerile suplimentare: tineri și copii la școală. Valorile sunt parametri legali ai lunii (în date, cu
/// perioadă de valabilitate), nu se scriu în cod.
/// </summary>
public sealed record RegulaDeducerePersonala
{
    /// <summary>Procentul pentru venit până la salariul minim, cu 0, 1, 2, 3, 4 sau mai multe persoane în întreținere.</summary>
    public required IReadOnlyList<decimal> ProcenteLaSalariuMinim { get; init; }
    public required decimal PasVenit { get; init; }
    public required decimal ScaderePeTransa { get; init; }
    public required decimal VenitMaximPesteSalariuMinim { get; init; }
    public required decimal ProcentTanar { get; init; }
    public required int VarstaTanar { get; init; }
    public required decimal DeducereCopilScoala { get; init; }
    public required int VarstaCopil { get; init; }
}

/// <summary>
/// Suma neimpozabilă pentru salariații plătiți cu salariul minim (în 2024: 200 lei, din iulie 300 lei), dacă venitul
/// brut nu depășește plafonul. Scade din bazele de CAS, CASS, șomaj și impozit. Valorile sunt parametri legali.
/// </summary>
public sealed record DeducereSalariuMinim(DateOnly DeLa, DateOnly PanaLa, decimal Suma, decimal PlafonVenitBrut)
{
    /// <summary>Venitul comparat cu plafonul nu conține norma de hrană (din iulie 2024).</summary>
    public bool VenitFaraNormaHrana { get; init; }
}

/// <summary>
/// Ce concedii medicale intră în baza CASS (din 2024). Până la data schimbării intră toate, mai puțin codurile
/// excluse; de la data schimbării intră doar codurile incluse. În programul vechi listele sunt scrise în cod
/// (setarea 150 nu e folosită).
/// </summary>
public sealed record RegulaCassConcediiMedicale
{
    public DateOnly AplicabilDeLa { get; init; } = new(2024, 1, 1);
    public DateOnly DataSchimbare { get; init; } = new(2024, 4, 12);
    public IReadOnlySet<string> CoduriExcluseInainte { get; init; } = new HashSet<string> { "02", "03", "04", "11" };
    public IReadOnlySet<string> CoduriIncluseDupa { get; init; } = new HashSet<string> { "01", "07", "10" };
}

/// <summary>
/// Un cod de indemnizație de concediu medical a cărui indemnizație nu are impozit (scade din baza impozitului), începând
/// cu luna <paramref name="DeLa"/>. Lunile dinainte rămân cu impozit, ca recalcularea lor să dea același rezultat.
/// </summary>
public sealed record ConcediuMedicalFaraImpozit(string Cod, DateOnly DeLa);

/// <summary>Parametrii legali ai lunii pentru contribuții și impozit.</summary>
public sealed record ParametriFiscali
{
    /// <summary>parlun.SALMIN.</summary>
    public decimal SalariuMinim { get; init; }
    /// <summary>ParametriLunari „SalariuMinimEconomie_StudiiSup” (0 = același cu salariul minim).</summary>
    public decimal SalariuMinimStudiiSuperioare { get; init; }
    /// <summary>parlun.SOMAJSAL, PENSSAL, CASSSAL (%).</summary>
    public decimal ProcentSomaj { get; init; }
    public decimal ProcentCas { get; init; }
    public decimal ProcentCass { get; init; }
    /// <summary>parlun.IMP_BM (%): impozitul pe tichete și pe norma de hrană.</summary>
    public decimal ProcentImpozitTichete { get; init; } = 10;
    public IReadOnlyList<TransaImpozit> GrilaImpozit { get; init; } = [];
    /// <summary>Setările 124, 125: plafonarea bazei CAS / CASS la N salarii medii (0 = fără plafon).</summary>
    public decimal NrSalariiMediiPlafonareCas { get; init; }
    public decimal NrSalariiMediiPlafonareCass { get; init; }
    /// <summary>Null = luna nu are parametrii deducerii (ex. înainte de 2023, când regulile erau altele).</summary>
    public RegulaDeducerePersonala? DeducerePersonala { get; init; }
    public IReadOnlyList<DeducereSalariuMinim> DeduceriSalariuMinim { get; init; } = [];
    public RegulaCassConcediiMedicale CassConcediiMedicale { get; init; } = new();
    /// <summary>
    /// Indemnizațiile de concediu medical fără impozit. Ca în programul vechi, doar maternitatea (08). Art. 62 lit. c) CF
    /// pare să scutească și îngrijirea copilului bolnav (09, 91), riscul maternal (15) și, poate, codul 17: se adaugă cu
    /// data de la care se aplică după răspunsul specialistului (auditul, I1; docs/10, întrebarea 53).
    /// </summary>
    public IReadOnlyList<ConcediuMedicalFaraImpozit> ConcediiMedicaleFaraImpozit { get; init; } =
        [new ConcediuMedicalFaraImpozit("08", DateOnly.MinValue)];

    /// <summary>Indemnizația cu acest cod nu are impozit în luna dată.</summary>
    public bool FaraImpozit(string codIndemnizatie, DateOnly luna) =>
        ConcediiMedicaleFaraImpozit.Any(x => x.Cod == codIndemnizatie.Trim() && luna >= x.DeLa);
    /// <summary>
    /// Salariul minim din fiecare din cele 6 luni dinaintea lunii de calcul (cea mai veche prima). D112 verifică cu ele
    /// suma veniturilor din ultimele 6 luni a certificatelor medicale (D_17 ≤ 12 × suma lor). Gol = salariul lunii.
    /// </summary>
    public IReadOnlyList<decimal> SalariiMinimeUltimele6Luni { get; init; } = [];
    /// <summary>Contribuția asiguratorie pentru muncă (CAM), plătită de unitate, în procente (2,25%).</summary>
    public decimal ProcentCam { get; init; }
    /// <summary>CAS plătit de unitate pentru condiții deosebite (4%) și speciale (8%) de muncă (Codul fiscal, art. 138).</summary>
    public decimal ProcentCasAngajatorDeosebite { get; init; }
    public decimal ProcentCasAngajatorSpeciale { get; init; }
}
