namespace Salarii.Servicii;

// Ce trimite și ce primește ecranul pentru datele lunii: pontajul (orele speciale), concediile, gărzile, reținerile
// și primele unui angajat.

/// <param name="LunaDeLucru">Luna în care se introduc datele acum.</param>
/// <param name="Pornita">Luna de lucru e pornită (are rândurile angajaților); altfel trebuie pornită întâi.</param>
public sealed record StareLuni(DateOnly LunaDeLucru, bool Pornita, DateOnly? UltimaLunaInchisa, bool PoatePorniPrimaLuna);

/// <summary>
/// Orele speciale ale unei luni. Fără perioadă = toată luna; dacă salariul se schimbă în timpul lunii, orele se
/// introduc separat pentru fiecare parte a lunii (vezi <see cref="LunaAngajat.PerioadePontaj"/>).
/// </summary>
public sealed record OreSpecialeDate(DateOnly Luna, DateOnly? DeLa = null, DateOnly? PanaLa = null,
    decimal OreNoapte = 0, decimal Ore150 = 0, decimal Ore200 = 0, decimal Ore300 = 0, decimal OreDuble = 0,
    decimal OreAbsente = 0, decimal ZileAbsenteNemotivate = 0, decimal ZileNelucrate = 0, decimal OrePenalizare = 0,
    decimal ZileRepaos = 0);

public sealed record OreSpecialeDto(long Id, DateOnly? DeLa, DateOnly? PanaLa,
    decimal OreNoapte, decimal Ore150, decimal Ore200, decimal Ore300, decimal OreDuble,
    decimal OreAbsente, decimal ZileAbsenteNemotivate, decimal ZileNelucrate, decimal OrePenalizare, decimal ZileRepaos, bool Modificabil);

/// <param name="MarcaInlocuitor">Cine îl înlocuiește în concediu (opțional).</param>
public sealed record ConcediuDate(long TipConcediuId, DateOnly DeLa, DateOnly PanaLa, bool DinAnulTrecut = false, long? MarcaInlocuitor = null);

public sealed record ConcediuDto(long Id, long TipConcediuId, string Tip, DateOnly? DeLa, DateOnly? PanaLa, int ZileLucratoare,
    bool DinAnulTrecut, long? MarcaInlocuitor, bool Modificabil);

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
    List<OreSpecialeDto> OreSpeciale, List<ConcediuDto> Concedii, List<GardaDto> Garzi, List<RetinereDto> Retineri, List<PrimaDto> Prime);
