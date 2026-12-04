using Salarii.Calcul;
using Salarii.Calcul.SalariuBaza;
using Salarii.Import.Tabele;

namespace Salarii.Import;

/// <summary>Calendarul de lucru din zile.dbf (funcția zilucratoare1 din programul vechi).</summary>
public sealed class CalendarLegacy : ICalendarLucru
{
    private readonly Dictionary<(int An, int Luna), Zile> _luni = [];

    public CalendarLegacy(IEnumerable<Zile> zile)
    {
        foreach (var z in zile)
        {
            // Locate ia prima lună găsită, deci primul rând câștigă.
            _luni.TryAdd(((int)z.ANUL, (int)z.LUNA), z);
        }
    }

    /// <summary>O lună lipsă din calendar are toate zilele nelucrătoare (ca un Locate eșuat în FoxPro).</summary>
    public bool EsteZiLucratoare(DateOnly zi) =>
        _luni.TryGetValue((zi.Year, zi.Month), out var luna) && luna.EsteLucratoare(zi.Day);
}

/// <summary>
/// Transformă tabelele programului vechi în intrările motorului de calcul, aplicând aceleași selecții
/// ca FoxPro (filtrul pe lună la concediile medicale, legătura spang–sporuri etc.).
/// </summary>
public sealed class ConversieCalcul
{
    private readonly DateLegacy _date;
    private readonly ILookup<long, SalariiTarifare> _salarii;
    private readonly ILookup<long, Concang> _concedii;
    private readonly ILookup<long, Concmang> _cm;
    private readonly ILookup<long, OreSpeciale> _oreSpeciale;
    private readonly ILookup<long, Spang> _spang;
    private readonly Dictionary<long, Sporuri> _sporuri;

    public ConversieCalcul(DateLegacy date)
    {
        _date = date;
        _salarii = date.SalariiTarifare.ToLookup(s => s.MARCA);
        _concedii = date.Concang.ToLookup(c => c.MARCA);
        _cm = date.Concmang.ToLookup(c => c.MARCA);
        _oreSpeciale = date.OreSpeciale.ToLookup(o => o.MARCA);
        _spang = date.Spang.ToLookup(s => s.MARCA);
        _sporuri = [];
        foreach (var s in date.Sporuri)
        {
            _sporuri.TryAdd(s.ID, s);
        }
        Calendar = new CalendarLegacy(date.Zile);
        GrilaVechime = date.Sporvec
            .Select(v => new TransaVechime((int)v.DE_LA, (int)v.PANA_LA, v.PROCENT))
            .ToList();
    }

    public ICalendarLucru Calendar { get; }
    public IReadOnlyList<TransaVechime> GrilaVechime { get; }

    public IntrareSalariuBaza IntrareSalariuBaza(Fispers f)
    {
        var luna = _date.LunaCurenta;
        return new IntrareSalariuBaza
        {
            Marca = f.MARCA,
            TipContract = f.TIPCONTRAC,
            Salariu8Ore = f.SAL_8_ORE,
            VechimeAni = (int)f.VECH_ANI,
            DataAngajare = f.DATACONTRA,
            DataIncetare = f.DATAINCETA,
            SalariiTarifare = _salarii[f.MARCA].Select(s => new SalariuTarifar(s.DE_LA, s.PANA_LA, s.SALTARIFAR)).ToList(),
            Concedii = _concedii[f.MARCA].Select(c => new Concediu(c.DE_LA, c.PANA_LA, (int)c.NRZILELUC)).ToList(),
            ConcediiMedicale = _cm[f.MARCA]
                .Where(c => ConcediuMedicalInLuna(c, luna))
                .Select(c => new ConcediuMedical(c.DE_LA, c.PANA_LA, c.INRZILE, c.COD_INDEMN))
                .ToList(),
            OreSpeciale = _oreSpeciale[f.MARCA]
                .Select(o => new OreSpecialePerioada(o.DE_LA, o.PANA_LA, o.OREABS, o.Z_NELUCR))
                .ToList(),
            SporuriBaza = SporuriBaza(f.MARCA),
        };
    }

    /// <summary>
    /// Filtrul de pe CONCMANG din FoxPro (fispers.scx, procedura filtre, lcFiltru_cm): LUNA = luna de calcul
    /// și luna de calcul cuprinsă în perioada XDE_LA – XPANA_LA.
    /// </summary>
    private static bool ConcediuMedicalInLuna(Concmang c, DateOnly luna)
    {
        int curenta = luna.Year * 100 + luna.Month;
        if (c.LUNA.Trim() != $"{luna:yyyyMM}")
        {
            return false;
        }
        int de = c.XDE_LA is { } d ? d.Year * 100 + d.Month : 0;
        return c.XPANA_LA is { } p
            ? curenta >= de && curenta <= p.Year * 100 + p.Month
            : de <= curenta;
    }

    private List<SporBaza> SporuriBaza(long marca)
    {
        // FoxPro ~8942: spang INNER JOIN sporuri pe ID, doar tipurile 4 (conducere) și 6 (merit).
        var rezultat = new List<SporBaza>();
        foreach (var s in _spang[marca])
        {
            if (!_sporuri.TryGetValue(s.ID, out var spor) || spor.TIP is not (4 or 6))
            {
                continue;
            }
            rezultat.Add(new SporBaza(
                (TipSporBaza)(int)spor.TIP,
                spor.MODCALCUL.Trim() == "Suma fixa",
                spor.PROCENT,
                s.VALOARE,
                s.DE_LA_DATA,
                s.PANA_LA_DA));
        }
        return rezultat;
    }
}
