namespace Salarii.Calcul;

/// <summary>O tranșă din grila sporului de vechime (sporvec), în ordinea din tabel.</summary>
public sealed record TransaVechime(int AniDeLa, int AniPanaLa, decimal Procent);

/// <summary>Plafonarea unui spor (Plafonari + Plafonari_Cataloage): suma maximă pe perioada dată.</summary>
public sealed record PlafonareSpor(long SporId, DateOnly? DeLa, DateOnly? PanaLa, decimal SumaBruta);

/// <summary>Plafonarea sporului de doctorat (setările 153–155).</summary>
public sealed record PlafonareDoctorat(DateOnly DeLa, DateOnly PanaLa, decimal Valoare);

/// <summary>
/// Baza de calcul dată de o setare ca nume de câmp (setările 78, 79, 80; în FoxPro evaluate cu macro <c>&amp;</c>).
/// Se acceptă doar un nume de câmp al fișei, nu cod.
/// </summary>
public sealed record ExpresieBaza(string NumeCamp)
{
    public override string ToString() => NumeCamp;
}

/// <summary>Setările programului vechi folosite în calcul, deja interpretate.</summary>
public sealed record SetariCalcul
{
    /// <summary>Setarea 63: sporul de noapte (spor suplimentar) se calculează și la concediul de odihnă.</summary>
    public bool SporNoapteSiLaCO { get; init; }
    /// <summary>Setarea 64 = 1: orele suplimentare au ca bază salariul de bază realizabil.</summary>
    public bool OreSuplimentareLaSalariuBaza { get; init; }
    /// <summary>Setarea 78: baza orelor duble (null = salariul de bază realizabil).</summary>
    public ExpresieBaza? BazaOreDuble { get; init; }
    /// <summary>Setarea 79: baza orelor de noapte (null = salariul de bază realizabil).</summary>
    public ExpresieBaza? BazaOreNoapte { get; init; }
    /// <summary>Setarea 80: baza orelor suplimentare (null = setarea 64).</summary>
    public ExpresieBaza? BazaOreSuplimentare { get; init; }
    /// <summary>Setarea 128: procentul orelor duble (0 înseamnă 100).</summary>
    public decimal ProcentOreDuble { get; init; } = 100;
    /// <summary>Setările 136, 137: tipurile sporului Covid (zile lucrate, gărzi).</summary>
    public int TipSporCovidZile { get; init; }
    public int TipSporCovidGarzi { get; init; }
    /// <summary>Setările 153–155; null dacă plafonarea nu e configurată.</summary>
    public PlafonareDoctorat? PlafonareDoctorat { get; init; }
    /// <summary>
    /// Zilele libere pentru copii (școala online): procentul din salariul de bază și plafonul, ca procent din
    /// salariul mediu brut. În programul vechi: proprietăți opționale ale lunii, implicit 75 și 75.
    /// </summary>
    public decimal ProcentZileLibereCopii { get; init; } = 75;
    public decimal ProcentPlafonZileLibereCopii { get; init; } = 75;
}

/// <summary>Ce e comun tuturor angajaților într-o lună de calcul.</summary>
public sealed record ParametriLuna
{
    /// <summary>Prima zi a lunii de calcul.</summary>
    public required DateOnly Luna { get; init; }
    public required ICalendarLucru Calendar { get; init; }
    public IReadOnlyList<TransaVechime> GrilaVechime { get; init; } = [];
    /// <summary>parlun.SPORNOAPTE (%).</summary>
    public decimal ProcentSporNoapte { get; init; }
    /// <summary>parlun.SALMED: salariul mediu brut pe economie.</summary>
    public decimal SalariuMediu { get; init; }
    public SetariCalcul Setari { get; init; } = new();
    public IReadOnlyList<PlafonareSpor> PlafonariSporuri { get; init; } = [];

    /// <summary>
    /// Sporurile permanente dintr-o lună din istoric (în programul vechi: din State_Plata.dbf al lunii, aflat în
    /// dosarul de istoric, setarea 138). Fără dosar, programul vechi folosea 0; la fel și aici, când e null.
    /// Parametri: marca, anul, luna.
    /// </summary>
    public Func<long, int, int, decimal>? SporuriPermanenteIstoric { get; init; }
}
