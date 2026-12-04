namespace Salarii.Calcul.SalariuBaza;

/// <summary>
/// O sub-perioadă a lunii în care salariul tarifar e constant (în programul vechi: un rând din cursorul cFisPers).
/// „Zile” sunt zile lucrătoare (în FoxPro câmpurile se numesc OreLucrate, OreCO etc., dar numără zile).
/// </summary>
public sealed record SubPerioada
{
    public required Perioada Perioada { get; init; }
    public required decimal SalariuTarifar { get; init; }
    public required int ZileCalendaristice { get; init; }
    /// <summary>Zile lucrătoare în sub-perioadă (ZileLuc).</summary>
    public required int ZileLucratoare { get; init; }
    /// <summary>Zile lucrătoare de concediu (odihnă, evenimente, fără plată etc.).</summary>
    public int ZileConcediu { get; init; }
    /// <summary>Zile lucrătoare de concediu medical (fără codul 10).</summary>
    public int ZileConcediuMedical { get; init; }
    /// <summary>Absențe din OreSpeciale (OreAbs + Z_Nelucr).</summary>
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
}

public sealed record RezultatSalariuBaza
{
    public required long Marca { get; init; }
    /// <summary>Angajatul are contract în lună (câmpul Activ).</summary>
    public required bool Activ { get; init; }
    /// <summary>Nu există nicio perioadă de salariu tarifar în lună (lnNeangajat în programul vechi).</summary>
    public required bool Neangajat { get; init; }
    /// <summary>Zile lucrătoare în lună (ZileLucrat / ZileLunaL).</summary>
    public required int ZileLucratoareLuna { get; init; }
    public required IReadOnlyList<SubPerioada> SubPerioade { get; init; }

    /// <summary>Salariul tarifar proporțional cu perioadele lunii; e valoarea folosită în restul calculului.</summary>
    public required decimal SalariuTarifar { get; init; }
    /// <summary>Salariul tarifar scris pe fișă la final (de obicei salariul întreg; vezi CalculSalariuBaza).</summary>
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
}
