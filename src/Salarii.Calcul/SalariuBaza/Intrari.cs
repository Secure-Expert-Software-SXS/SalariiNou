namespace Salarii.Calcul.SalariuBaza;

/// <summary>O perioadă a salariului tarifar (SalariiTarifare). Datele lipsă înseamnă „de la început” / „fără sfârșit”.</summary>
public sealed record SalariuTarifar(DateOnly? DeLa, DateOnly? PanaLa, decimal Valoare);

/// <summary>
/// Concediu sau absență din CONCANG (odihnă, evenimente, fără plată etc.). Pentru zilele lucrate
/// tipul nu contează: orice zi lucrătoare de concediu scade o zi lucrată.
/// </summary>
public sealed record Concediu(DateOnly? DeLa, DateOnly? PanaLa, int NrZileLucratoare);

/// <summary>Concediu medical din CONCMANG, deja filtrat pe luna de calcul.</summary>
public sealed record ConcediuMedical(DateOnly? DeLa, DateOnly? PanaLa, int NrZile, string CodIndemnizatie);

/// <summary>Rând din OreSpeciale (absențe, ore suplimentare etc. pe o perioadă).</summary>
public sealed record OreSpecialePerioada(DateOnly? DeLa, DateOnly? PanaLa, decimal OreAbsente, decimal ZileNelucrate);

public enum TipSporBaza
{
    /// <summary>Tip 4 în nomenclatorul de sporuri.</summary>
    IndemnizatieConducere = 4,
    /// <summary>Tip 6 în nomenclatorul de sporuri.</summary>
    SalariuMerit = 6,
}

/// <summary>Indemnizație de conducere sau salariu de merit acordat angajatului (spang + sporuri).</summary>
public sealed record SporBaza(TipSporBaza Tip, bool SumaFixa, decimal Procent, decimal Valoare, DateOnly? DeLa, DateOnly? PanaLa);

/// <summary>O tranșă din grila sporului de vechime (sporvec), în ordinea din tabel.</summary>
public sealed record TransaVechime(int AniDeLa, int AniPanaLa, decimal Procent);

/// <summary>Tot ce trebuie pentru salariul de bază și sporul de vechime al unei mărci, într-o lună.</summary>
public sealed record IntrareSalariuBaza
{
    public required long Marca { get; init; }
    public required string TipContract { get; init; }
    /// <summary>„Salariu pe 8 ore”; dacă nu, indemnizația de conducere se dublează (ca în programul vechi).</summary>
    public required bool Salariu8Ore { get; init; }
    public required int VechimeAni { get; init; }
    public DateOnly? DataAngajare { get; init; }
    public DateOnly? DataIncetare { get; init; }

    /// <summary>Istoricul salariului tarifar, în ordinea din tabel.</summary>
    public required IReadOnlyList<SalariuTarifar> SalariiTarifare { get; init; }
    public IReadOnlyList<Concediu> Concedii { get; init; } = [];
    public IReadOnlyList<ConcediuMedical> ConcediiMedicale { get; init; } = [];
    /// <summary>Rândurile din OreSpeciale ale mărcii, în ordinea din tabel.</summary>
    public IReadOnlyList<OreSpecialePerioada> OreSpeciale { get; init; } = [];
    public IReadOnlyList<SporBaza> SporuriBaza { get; init; } = [];
}
