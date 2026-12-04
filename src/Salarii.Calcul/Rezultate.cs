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
}

/// <summary>O gardă cu valoarea ei (în FoxPro scrisă înapoi în Garzi_Ang: Val_Calc, Valoare).</summary>
public sealed record GardaCalculata(DateOnly Data, long IdGarda, decimal NrOre, decimal ValoareCalculata, decimal Valoare);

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
    /// Norma de hrană. ATENȚIE: programul vechi o anulează mai târziu dacă salariul net depășește plafonul din
    /// setarea 149; asta ține de pasul contribuțiilor și nu e încă aplicat aici.
    /// </summary>
    public decimal NormaHrana { get; init; }
    public decimal OrePenalizare { get; init; }             // OrePen
    public decimal SumaPenalizare { get; init; }            // SumaPen
    public decimal VenitBrut1 { get; init; }
    public decimal VenitBrut { get; init; }
    public decimal BazaCam { get; init; }

    /// <summary>Pentru concediul medical cu codul 10: zilele și valoarea sporurilor întregi (parCm_Cod10).</summary>
    public decimal ZileSporuriIntregi { get; init; }
    public decimal SporuriIntregi { get; init; }
}
