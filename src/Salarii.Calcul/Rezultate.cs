namespace Salarii.Calcul;

/// <summary>
/// O sub-perioadă a lunii în care salariul tarifar e constant (în programul vechi: un rând din cursorul cFisPers).
/// „Zile” sunt zile lucrătoare (în FoxPro câmpurile se numesc OreLucrate, OreCO etc., dar numără zile).
/// ATENȚIE: unele sume de pe sub-perioade nu se anulează la contractele de gărzi, deși cele de pe fișă da
/// (ca în programul vechi); contează la venitul brut, care adună sub-perioadele.
/// </summary>
public sealed record SubPerioada
{
    public required Perioada Perioada { get; init; }
    public required decimal SalariuTarifar { get; init; }
    public required int ZileCalendaristice { get; init; }
    /// <summary>Zile lucrătoare în sub-perioadă (ZileLuc).</summary>
    public required int ZileLucratoare { get; init; }

    /// <summary>Zile de concediu de odihnă (OreCO), inclusiv cele neplătite.</summary>
    public int ZileConcediuOdihna { get; init; }
    public int ZileConcediuOdihnaNeplatit { get; init; }
    /// <summary>Zile de concediu pentru evenimente (Ore_CE).</summary>
    public int ZileEvenimente { get; init; }
    /// <summary>Zile libere pentru copii – școala online (Ore_CoZLCS).</summary>
    public int ZileLibereCopii { get; init; }
    /// <summary>Zile de concediu fără plată / suspendare (Ore_CMFP).</summary>
    public int ZileFaraPlata { get; init; }
    /// <summary>Zile lucrătoare de concediu medical, fără codul 10 (OreCM).</summary>
    public int ZileConcediuMedical { get; init; }
    /// <summary>Absențe (OreAbs): din OreSpeciale (OreAbs + Z_Nelucr) și concediile de alt tip.</summary>
    public decimal Absente { get; init; }
    /// <summary>Zile efectiv lucrate (OreLucrate în programul vechi).</summary>
    public decimal ZileLucrate { get; init; }

    public decimal IndemnizatieConducere { get; init; }
    public decimal SalariuMerit { get; init; }
    /// <summary>Salariul de bază pentru toată sub-perioada, fără scăderea absențelor (SalBazaRlz).</summary>
    public decimal SalariuBazaRealizabil { get; init; }
    /// <summary>Salariul de bază pentru zilele lucrate (SalBaza).</summary>
    public decimal SalariuBaza { get; init; }
    public decimal SporVechime { get; init; }

    public decimal Spor2 { get; init; }
    public decimal SporCFP { get; init; }
    public decimal SporSuplimentar { get; init; }
    public decimal OreNoapte { get; init; }
    public decimal SumaNoapte { get; init; }
    public decimal Ore150 { get; init; }
    public decimal Ore200 { get; init; }
    public decimal Ore300 { get; init; }
    public decimal ValoareOre150 { get; init; }
    public decimal ValoareOre200 { get; init; }
    public decimal ValoareOre300 { get; init; }
    public decimal SumaOreSuplimentare { get; init; }
    public decimal OreDuble { get; init; }
    public decimal ValoareOreDuble { get; init; }
    /// <summary>Indemnizația de concediu de odihnă a sub-perioadei (IndCO).</summary>
    public decimal IndemnizatieCO { get; init; }
    public decimal ValoareCONeplatit { get; init; }
    public decimal ValoareEvenimente { get; init; }
    public decimal ValoareZileLibereCopii { get; init; }
    public decimal Garzi { get; init; }
    public decimal OrePenalizare { get; init; }
    public decimal SumaPenalizare { get; init; }
    public decimal VenitBrut1 { get; init; }
    public decimal VenitBrut { get; init; }
}

/// <summary>Rezultatul unui certificat medical în luna de calcul (în FoxPro scris înapoi în CONCMANG).</summary>
public sealed record RezultatConcediuMedical
{
    public long IdCertificat { get; init; }
    public long TipId { get; init; }
    public string CodIndemnizatie { get; init; } = "";
    /// <summary>Prima zi plătită (DATAS_SUME).</summary>
    public DateOnly DataStartSume { get; init; }
    /// <summary>Zilele certificatului dinaintea lunii (Zile_Ant).</summary>
    public int ZileAnterioare { get; init; }
    /// <summary>Zile lucrătoare plătite din asigurări (Zile_A) și de unitate (Zile_S).</summary>
    public int ZileAsigurari { get; init; }
    public int ZileUnitate { get; init; }
    public decimal ValoareAsigurari { get; init; }
    public decimal ValoareUnitate { get; init; }
    public int ZileLc => ZileAsigurari + ZileUnitate;
    public int ZileIndemnizatieAngajator { get; init; }
    public decimal SumaIndemnizatieAngajator { get; init; }
    public int ZileIndemnizatieBuget { get; init; }
    public decimal SumaIndemnizatieBuget { get; init; }
    public int ZileIndemnizatieFaambp { get; init; }
    public decimal SumaIndemnizatieFaambp { get; init; }
    /// <summary>Diferența pentru luna anterioară scrisă pe certificat, cuprinsă în sumele de mai sus (D_20a, D_21a).</summary>
    public decimal DiferentaUnitate { get; init; }
    public decimal DiferentaAsigurari { get; init; }
}

/// <summary>O gardă cu valoarea ei (în FoxPro scrisă înapoi în Garzi_Ang: Val_Calc, Valoare).</summary>
public sealed record GardaCalculata(DateOnly Data, long IdGarda, decimal NrOre, decimal ValoareCalculata, decimal Valoare);

/// <summary>Contribuțiile, deducerea și impozitul (numele câmpurilor din fispers în comentarii).</summary>
public sealed record RezultatContributii
{
    /// <summary>Suma neimpozabilă pentru salariul minim (DeducereSuplimentara_SalariuMinimEconomie).</summary>
    public decimal DeducereSalariuMinim { get; init; }
    public decimal BazaSomaj { get; init; }                 // BazaSom
    public decimal Somaj { get; init; }                     // Suma1
    public decimal SomajNormaHrana { get; init; }           // SomajNh
    /// <summary>Baza CAS din salariu, fără concediile medicale (BazaCas, BazaCasNp).</summary>
    public decimal BazaCas { get; init; }
    /// <summary>Baza CAS pe concediile medicale plătite în lună, adunată pe certificate (BazaCasCm).</summary>
    public decimal BazaCasCm { get; init; }
    /// <summary>Baza CAS pe concediile medicale din calculul pe total, folosită la cumulul pe CNP (BazaCasCmN).</summary>
    public decimal BazaCasCmInitiala { get; init; }
    public decimal Cas { get; init; }                       // Suma5
    public decimal CasSalariu { get; init; }                // CasAng_Sal
    /// <summary>CAS pe concediile medicale, rotunjit pe fiecare certificat (CasAng_Cm).</summary>
    public decimal CasCm { get; init; }
    /// <summary>CAS pe concediile medicale din calculul pe total, folosit la cumulul pe CNP (CasAngCmNp).</summary>
    public decimal CasCmInitial { get; init; }
    public decimal BazaCasUnitate { get; init; }            // BazaCasUn
    public decimal CasUnitate { get; init; }                // CasUnit
    public int CasSubSalariuMinim { get; init; }            // CassSbSMin (sic)
    /// <summary>Venitul e sub salariul minim, dar persoana e exceptată de la baza minimă (D112: asigExc = 1, cu motivul).</summary>
    public bool ExceptatBazaMinima { get; init; }
    public decimal CasNormaHrana { get; init; }             // CasNh
    public decimal BazaCassFaraPlafon { get; init; }        // BazaCassNp
    public decimal BazaCass { get; init; }
    /// <summary>CASS reținut (Suma7), inclusiv cel pe tichete.</summary>
    public decimal Cass { get; init; }
    public decimal CassTichete { get; init; }
    public decimal BazaCassUnitate { get; init; }           // BazaCassUn
    public decimal CassUnitate { get; init; }               // CassUnit
    public int CassSubSalariuMinim { get; init; }           // CasSbSMin (sic)
    public decimal CassNormaHrana { get; init; }            // CassNh
    public decimal VenitNet { get; init; }
    public decimal DeducerePersonalaBaza { get; init; }
    public decimal DeducerePersonalaTanar { get; init; }
    public decimal DeducerePersonalaCopii { get; init; }
    public decimal DeducerePersonala { get; init; }         // DedPers
    /// <summary>Indemnizațiile de maternitate (cod 08), scăzute din baza de impozit.</summary>
    public decimal ReducereMaternitate { get; init; }
    public decimal Sindicat { get; init; }                  // r_Sindic
    public decimal RetinereSmsr { get; init; }
    public decimal RetinereFsmapr { get; init; }
    /// <summary>Ce s-a scăzut din baza impozitului în afară de deducerea personală (sindicat, SMSR, FSMAPR); doar la funcția de bază.</summary>
    public decimal AlteDeduceri { get; init; }
    public decimal BazaImpozit { get; init; }               // BazaImp
    /// <summary>Baza de impozit rotunjită, înainte de a fi pusă pe 0 la cei scutiți (_baza_impozitare).</summary>
    public decimal BazaImpozitInainteDeScutire { get; init; }
    public decimal Impozit { get; init; }
    /// <summary>Venit net − impozit (SalNetReal, cum rămâne la finalul calculului).</summary>
    public decimal SalariuNetReal { get; init; }
    public decimal NrBonuri { get; init; }
    public decimal ValoareBonuri { get; init; }             // ValBonuri
    public decimal ImpozitBonuri { get; init; }             // ImpBonuri
    public decimal ImpozitNormaHrana { get; init; }         // ImpNormaHr
    public decimal ImpozitNormaHranaTotal { get; init; }    // ImpNhTot
    /// <summary>Norma de hrană a fost anulată (salariul net a depășit plafonul din setarea 149).</summary>
    public bool NormaHranaAnulata { get; init; }
    public IReadOnlyList<RetinereCalculata> Retineri { get; init; } = [];
}

/// <summary>Rezultatul calculului unei mărci într-o lună; numele din FoxPro sunt în comentarii.</summary>
public sealed record RezultatCalcul
{
    public required long Marca { get; init; }
    /// <summary>Angajatul are contract în lună (câmpul Activ).</summary>
    public required bool Activ { get; init; }
    /// <summary>Nu există nicio perioadă de salariu tarifar în lună (lnNeangajat în programul vechi).</summary>
    public required bool Neangajat { get; init; }
    /// <summary>Zile lucrătoare în lună (ZileLucrat / ZileLunaL).</summary>
    public required int ZileLucratoareLuna { get; init; }
    public required IReadOnlyList<SubPerioada> SubPerioade { get; init; }

    // ---- Salariul de bază (pașii 4–13)

    /// <summary>Salariul tarifar proporțional cu perioadele lunii; e valoarea folosită în restul calculului.</summary>
    public required decimal SalariuTarifar { get; init; }
    /// <summary>Salariul tarifar scris pe fișă la final (de obicei salariul întreg; vezi CalculSalariu).</summary>
    public required decimal SalariuTarifarFisa { get; init; }
    public required decimal ZileLucrate { get; init; }
    public required decimal IndemnizatieConducere { get; init; }
    public required decimal SalariuMerit { get; init; }
    public required decimal SalariuBazaRealizabil { get; init; }
    public required decimal SalariuBaza { get; init; }
    public required decimal ProcentVechime { get; init; }
    /// <summary>
    /// Sporul de vechime trecut pe fișă. ATENȚIE: ca în programul vechi, e valoarea ULTIMEI sub-perioade,
    /// nu suma lor (fp.SporVec = m.SporVec după bucla pe cFisPers).
    /// </summary>
    public required decimal SporVechime { get; init; }
    /// <summary>Angajatul are un concediu medical cu codul 10 (reducerea timpului de lucru cu 1/4).</summary>
    public required bool AreConcediuMedicalCod10 { get; init; }

    // ---- Zile (sume pe sub-perioade)

    public int ZileConcediuOdihna { get; init; }          // OreCO
    public int ZileEvenimente { get; init; }              // Ore_CE
    public int ZileLibereCopii { get; init; }             // Ore_CoZLCS
    public int ZileFaraPlata { get; init; }               // Ore_CMFP
    public int ZileConcediuMedical { get; init; }         // OreCM
    public decimal Absente { get; init; }                 // OreAbs

    // ---- Sporuri și ore (pașii 14–17)

    /// <summary>Sporurile (Spor2); pe fișă și AlteSp are aceeași valoare.</summary>
    public decimal Spor2 { get; init; }
    public decimal SporCFP { get; init; }
    /// <summary>Spor suplimentar (Sp_15_Val).</summary>
    public decimal SporSuplimentar { get; init; }
    public decimal OreNoapte { get; init; }
    public decimal SumaNoapte { get; init; }
    public decimal Ore150 { get; init; }
    public decimal Ore200 { get; init; }
    public decimal Ore300 { get; init; }
    public decimal ValoareOre150 { get; init; }
    public decimal ValoareOre200 { get; init; }
    public decimal ValoareOre300 { get; init; }
    /// <summary>Totalul orelor suplimentare (Ores100).</summary>
    public decimal OreSuplimentare { get; init; }
    public decimal SumaOreSuplimentare { get; init; }       // SumOreSup
    public decimal OreDuble { get; init; }
    public decimal ValoareOreDuble { get; init; }           // ValDuble
    public decimal ZileRepaos { get; init; }

    // ---- Concedii plătite din salariu, prime (pașii 18–20)

    /// <summary>Indemnizația de concediu de odihnă (IndCO), după eventuala corecție cu media din istoric.</summary>
    public decimal IndemnizatieCO { get; init; }
    /// <summary>Concediul de odihnă a fost recalculat cu media ultimelor 3 luni din istoric.</summary>
    public bool IndemnizatieCODinIstoric { get; init; }
    public decimal ValoareEvenimente { get; init; }         // Val_CE
    public decimal ValoareZileLibereCopii { get; init; }    // Val_CoZLCS
    public decimal Prime { get; init; }
    public decimal Premii { get; init; }
    public decimal Diferente { get; init; }

    // ---- Concedii medicale, gărzi, OUG 63, normă de hrană, venit brut

    public IReadOnlyList<RezultatConcediuMedical> ConcediiMedicale { get; init; } = [];
    public int ZileCMUnitate { get; init; }                 // OreCMSoc
    public int ZileCMAsigurari { get; init; }               // OreCmAsig
    public int ZileCMAccident { get; init; }                // ZileCmAcc
    /// <summary>Zilele de concediu medical plătite (OreCM de pe fișă).</summary>
    public int ZileCMPlatite { get; init; }
    public decimal CMUnitate { get; init; }                 // CmSoc (cu DifCmSoc)
    public decimal CMAsigurari { get; init; }               // CmAsig (cu DifCmAsig)
    public decimal CMAccident { get; init; }                // CmAcc
    public int ZileCMCod10 { get; init; }                   // ZiCm_Cod10
    public decimal Garzi { get; init; }
    public IReadOnlyList<GardaCalculata> GarziCalculate { get; init; } = [];
    public decimal Oug63Garzi { get; init; }                // IndGd_O63
    public decimal Oug63Asistenti { get; init; }            // IndAs_O63
    public decimal Oug63ZileRepaus { get; init; }           // IndZl_O63
    /// <summary>
    /// Norma de hrană, după eventuala anulare (salariul net peste plafonul din setarea 149); la anulare se scade
    /// și din venitul brut și din baza CAM.
    /// </summary>
    public decimal NormaHrana { get; init; }
    public decimal OrePenalizare { get; init; }             // OrePen
    public decimal SumaPenalizare { get; init; }            // SumaPen
    public decimal VenitBrut1 { get; init; }
    public decimal VenitBrut { get; init; }
    public decimal BazaCam { get; init; }

    public RezultatContributii Contributii { get; init; } = new();

    /// <summary>Reținerile lunii, restul de plată și suma pe card.</summary>
    public RezultatPlata Plata { get; init; } = new();
    /// <summary>
    /// Câmpurile fișei cerute ca bază de calcul (ex. salariul din martie 2018 pentru gărzi), dar fără valoare: sumele
    /// calculate pe ele au ieșit 0.
    /// </summary>
    public IReadOnlyList<string> BazeLipsa { get; init; } = [];

    /// <summary>Sumele acestui contract, de adunat la următoarele contracte ale aceleiași persoane (cumul de funcții).</summary>
    public SumeContributiiCnp PentruCumul() => new()
    {
        BazaSomaj = Contributii.BazaSomaj,
        Somaj = Contributii.Somaj,
        BazaCas = Contributii.BazaCas,
        // Ca în FoxPro: la cumul intră valorile din calculul pe total (BazaCasCmN, CasAngCmNp).
        BazaCasCm = Contributii.BazaCasCmInitiala,
        Cas = Contributii.Cas,
        CasSalariu = Contributii.CasSalariu,
        CasCm = Contributii.CasCmInitial,
        CasUnitate = Contributii.CasUnitate,
        BazaCass = Contributii.BazaCass,
        Cass = Contributii.Cass,
        CassUnitate = Contributii.CassUnitate,
        BazaImpozit = Contributii.BazaImpozit,
        NormaHrana = NormaHrana,
        Impozit = Contributii.Impozit - ImpozitDiferenta,
        ImpozitNormaHrana = Contributii.ImpozitNormaHrana,
    };

    /// <summary>Diferența de impozit introdusă manual (ImpozitDif), copiată din intrare.</summary>
    public decimal ImpozitDiferenta { get; init; }

    /// <summary>Pentru concediul medical cu codul 10: zilele și valoarea sporurilor întregi (parCm_Cod10).</summary>
    public decimal ZileSporuriIntregi { get; init; }
    public decimal SporuriIntregi { get; init; }

    /// <summary>
    /// Valoarea fiecărui spor pentru zilele lucrate (spang.Val_lc), pentru recapitulație și nota contabilă. Partea plătită
    /// în zilele de concediu e în indemnizația de concediu; suma lor poate diferi cu câțiva lei de <see cref="Spor2"/>
    /// + <see cref="SporCFP"/>, rotunjite pe sub-perioade.
    /// </summary>
    public IReadOnlyList<SporCalculat> SporuriCalculate { get; init; } = [];
}

/// <summary>Un spor din nomenclator și valoarea lui în lună (spang.Val_lc).</summary>
public sealed record SporCalculat(long SporId, decimal Valoare);

/// <summary>Reținerile, restul de plată și ce se mai stabilește la sfârșitul calculului (FoxPro ~10187–10381).</summary>
public sealed record RezultatPlata
{
    /// <summary>Valoarea fiecărei rețineri în luna de calcul (retang.Valoare); 0 dacă salariul net e ≤ 0.</summary>
    public IReadOnlyList<RetinereCalculata> Retineri { get; init; } = [];
    public decimal Avans { get; init; }
    /// <summary>Avansul de concediu de odihnă (AvansCO).</summary>
    public decimal AvansConcediuOdihna { get; init; }
    /// <summary>Cotizația de sindicat finală (R_Sindic): 0 dacă salariul net e ≤ 0.</summary>
    public decimal Sindicat { get; init; }
    /// <summary>
    /// Totalul reținerilor (Retineri): reținerile, avansurile, sindicatul, impozitul pe tichete și pe norma de hrană.
    /// </summary>
    public decimal TotalRetineri { get; init; }
    public decimal Chirii { get; init; }
    public decimal Garantii { get; init; }
    public decimal Popriri { get; init; }
    public decimal ComisionCec { get; init; }
    public decimal AlteRetineri { get; init; }
    /// <summary>Suma de plată (DePlata) = venit net − impozit − rețineri + diferențe de net (+ norma de hrană).</summary>
    public decimal DePlata { get; init; }
    public decimal SumaCard { get; init; }
    /// <summary>Restul de plată în numerar (RestPlata) = de plată − suma pe card.</summary>
    public decimal RestPlata { get; init; }
    /// <summary>Salariul de încadrare la norma întreagă (SalIncadrare).</summary>
    public decimal SalariuIncadrare { get; init; }
    /// <summary>Ajutorul de deces acordat în lună (Deces).</summary>
    public decimal AjutorDeces { get; init; }
    /// <summary>Bursa medicului rezident calculată pentru lună (ValBursa_C); la plată se adaugă diferențele (ValBursa_D).</summary>
    public decimal BursaCalculata { get; init; }
    /// <summary>Bursa de plată (ValBursa) = bursa calculată + diferențele introduse manual.</summary>
    public decimal Bursa { get; init; }
    /// <summary>Probleme de semnalat utilizatorului (în FoxPro: mesaj sau lista crsProbleme).</summary>
    public IReadOnlyList<string> Avertismente { get; init; } = [];
}
