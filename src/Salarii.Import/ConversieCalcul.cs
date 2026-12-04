using System.Globalization;
using System.Reflection;
using Salarii.Calcul;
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
    private static readonly PropertyInfo[] CampuriNumerice = typeof(Fispers).GetProperties()
        .Where(p => p.PropertyType == typeof(decimal) || p.PropertyType == typeof(int) || p.PropertyType == typeof(long))
        .ToArray();

    private readonly DateLegacy _date;
    private readonly ILookup<long, SalariiTarifare> _salarii;
    private readonly ILookup<long, Concang> _concedii;
    private readonly ILookup<long, Concmang> _cm;
    private readonly ILookup<long, OreSpeciale> _oreSpeciale;
    private readonly ILookup<long, Spang> _spang;
    private readonly ILookup<long, PrimeAng> _prime;
    private readonly ILookup<long, Istoric> _istoric;
    private readonly ILookup<long, GarziAng> _garzi;
    private readonly ILookup<decimal, Fispers> _fisePeCnp;
    private readonly Dictionary<string, Functii> _functii = [];
    private readonly Dictionary<long, Sporuri> _sporuri = [];
    private readonly Dictionary<long, Concedii> _nomenclatorConcedii = [];
    private readonly Dictionary<int, ConcediiTip> _tipuriConcedii = [];
    private readonly HashSet<long> _sporuriAnulateDeCovid;

    public ConversieCalcul(DateLegacy date)
    {
        _date = date;
        _salarii = date.SalariiTarifare.ToLookup(s => s.MARCA);
        _concedii = date.Concang.ToLookup(c => c.MARCA);
        _cm = date.Concmang.ToLookup(c => c.MARCA);
        _oreSpeciale = date.OreSpeciale.ToLookup(o => o.MARCA);
        _spang = date.Spang.ToLookup(s => s.MARCA);
        _prime = date.PrimeAng.ToLookup(p => p.MARCA);
        _istoric = date.Istoric.ToLookup(i => i.MARCA);
        _garzi = date.GarziAng.ToLookup(g => g.MARCA);
        _fisePeCnp = date.Fispers.ToLookup(f => f.CNP);
        foreach (var f in date.Functii)
        {
            _functii.TryAdd(f.DENUMIRE.Trim(), f);
        }
        foreach (var s in date.Sporuri)
        {
            _sporuri.TryAdd(s.ID, s);
        }
        foreach (var c in date.Concedii)
        {
            _nomenclatorConcedii.TryAdd(c.ID, c);
        }
        foreach (var t in date.ConcediiTip)
        {
            _tipuriConcedii.TryAdd(t.IID, t);
        }
        _sporuriAnulateDeCovid = date.SporuriConfig
            .Where(c => c.UNIQUEID.Trim() == "SporAnulatBySporCovid" && c.NVALOARE == 1)
            .Select(c => (long)c.SPORID)
            .ToHashSet();
        Parametri = CreeazaParametri(date);
    }

    /// <summary>Parametrii lunii curente din copie (calendar, grilă, parlun, setări, plafonări).</summary>
    public ParametriLuna Parametri { get; }

    public IntrareAngajat Intrare(Fispers f)
    {
        var luna = _date.LunaCurenta;
        var cm = _cm[f.MARCA].ToList();
        _functii.TryGetValue(f.FUNCANG.Trim(), out var functie);
        return new IntrareAngajat
        {
            Marca = f.MARCA,
            TipContract = f.TIPCONTRAC,
            Salariu8Ore = f.SAL_8_ORE,
            VechimeAni = (int)f.VECH_ANI,
            DataAngajare = f.DATACONTRA,
            DataIncetare = f.DATAINCETA,
            OreRegimLucru = f.OREREGLUC,
            SalariiTarifare = _salarii[f.MARCA].Select(s => new SalariuTarifar(s.DE_LA, s.PANA_LA, s.SALTARIFAR)).ToList(),
            Concedii = _concedii[f.MARCA].Select(Concediu).ToList(),
            ConcediiMedicale = cm.Where(c => ConcediuMedicalInLuna(c, luna)).Select(ConcediuMedical).ToList(),
            ConcediiMedicaleDePlata = cm.Where(c => c.LUNA.Trim() == $"{luna:yyyyMM}").Select(ConcediuMedical).ToList(),
            Garzi = _garzi[f.MARCA]
                .Where(g => g.DATA is { } d && d.Year == luna.Year && d.Month == luna.Month)
                .Select(g => new Garda(g.DATA!.Value, g.ID_GARDA, g.NR_ORE)
                {
                    ValoareSuplimentara = g.VAL_SUPL,
                    NrLiniiOug63 = g.NRLINIIO63,
                })
                .ToList(),
            AlteConcediiMedicale = cm
                .Where(c => !ConcediuMedicalInLuna(c, luna))
                .Select(c => new PerioadaDate(c.DE_LA, c.PANA_LA))
                .ToList(),
            OreSpeciale = _oreSpeciale[f.MARCA]
                .Select(o => new OreSpecialePerioada(o.DE_LA, o.PANA_LA, o.OREABS, o.Z_NELUCR)
                {
                    OreNoapte = o.ORENOAPTE,
                    Ore150 = o.ORES150,
                    Ore200 = o.ORES200,
                    Ore300 = o.ORES300,
                    OreDuble = o.OREDUBLE,
                    ZileRepaos = o.ZILEREPAOS,
                    OrePenalizare = o.OREPEN,
                })
                .ToList(),
            SporuriBaza = SporuriBaza(f.MARCA),
            Sporuri = Sporuri(f.MARCA),
            Prime = _prime[f.MARCA].Select(p => new Prima(p.DATA, p.VALOARE)).ToList(),
            Istoric = _istoric[f.MARCA].Select(i => new LunaIstoric(i.LUNA, i.SALBAZA, i.ORELUCRATE)).ToList(),
            ProcentSporSuplimentar = f.SP_15_PROC,
            SporSuplimentarFix = f.SP_15_VAL1,
            CoPlatit = f.CO_PLATIT,
            Prima2 = f.PRIMA2,
            Premii = f.PREMII,
            Diferente = f.DIFERENTE,
            DiferentaCMUnitate = f.DIFCMSOC,
            DiferentaCMAsigurari = f.DIFCMASIG,
            SumCmp1802 = f.SUMCMP1802,
            FaraBonuri = f.FARA_BONUR,
            NormaHranaManuala = f.LNORMAHRAN,
            NormaHrana = f.NORMAHRANA,
            // FoxPro ~3935: „ConformFunctie” = categoria din nomenclatorul de funcții.
            TipAngajatOug63 = f.TIPANG_O63.Trim() == "ConformFunctie"
                ? (functie?.TIPANG_O63 ?? f.TIPANG_O63).Trim()
                : f.TIPANG_O63.Trim(),
            AreAltContractInUnitate = _fisePeCnp[f.CNP].Any(x => x.MARCA != f.MARCA && x.TIPCONTRAC.Trim() != "GARZI"),
            FunctieUmf = functie?.UMF == 1,
            CampuriFisa = CampuriNumerice.ToDictionary(p => p.Name, p => Convert.ToDecimal(p.GetValue(f), CultureInfo.InvariantCulture)),
        };
    }

    private Concediu Concediu(Concang c)
    {
        // FoxPro ~8822: concang LEFT JOIN concedii LEFT JOIN concedii_tip.
        _nomenclatorConcedii.TryGetValue(c.ID, out var nomenclator);
        var tip = TipConcediu.Altul;
        if (nomenclator is not null && _tipuriConcedii.TryGetValue(nomenclator.TIP, out var t))
        {
            tip = t.TIP.Trim().ToLowerInvariant() switch
            {
                "odihna" => TipConcediu.Odihna,
                "evenimente" => TipConcediu.Evenimente,
                "faraplata" => TipConcediu.FaraPlata,
                "zilibercopilsc" => TipConcediu.ZiLiberCopilScoala,
                _ => TipConcediu.Altul,
            };
        }
        return new Concediu(c.DE_LA, c.PANA_LA, (int)c.NRZILELUC, tip, nomenclator?.PLATIT);
    }

    private static ConcediuMedical ConcediuMedical(Concmang c) => new(c.DE_LA, c.PANA_LA, c.INRZILE, c.COD_INDEMN)
    {
        IdCertificat = c.ID_CMA,
        TipId = c.ID,
        XDeLa = c.XDE_LA,
        Initial = c.INITIAL,
        ZileInitiale = c.ZILE_INI,
        IndemnizatieZilnica = c.CUANT_INDE,
        MedieZilnicaBaza = c.MED_ZI_BC,
        MotivNeretinereZi1 = c.MOTNURTZI1,
        DataStartSume = c.DATAS_SUME,
    };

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

    private List<SporAngajat> Sporuri(long marca)
    {
        // FoxPro ~3215: spang LEFT JOIN sporuri; un spor fără rând în nomenclator are tipul gol și nu trece filtrul.
        var rezultat = new List<SporAngajat>();
        foreach (var s in _spang[marca])
        {
            if (!_sporuri.TryGetValue(s.ID, out var spor) || spor.TIP is 4 or 6)
            {
                continue;
            }
            rezultat.Add(new SporAngajat
            {
                SporId = spor.ID,
                Tip = (int)spor.TIP,
                ModCalcul = spor.MODCALCUL,
                Procent = spor.PROCENT,
                Valoare = s.VALOARE,
                NrOre = s.NRORE,
                DeLa = s.DE_LA_DATA,
                PanaLa = s.PANA_LA_DA,
                Abreviere = spor.ABREVIERE,
                IntraInSalariulDeBaza = spor.INTRASALBZ == 1,
                AnulatDeSporCovid = _sporuriAnulateDeCovid.Contains(spor.ID),
            });
        }
        return rezultat;
    }

    // ---------------------------------------------------------------- parametrii lunii

    private static ParametriLuna CreeazaParametri(DateLegacy date)
    {
        var parlun = date.Parlun.LastOrDefault()
            ?? throw new InvalidOperationException("parlun.dbf nu are niciun rând: lipsesc parametrii lunii.");
        var plafonari = date.Plafonari.ToDictionary(p => p.IID);
        return new ParametriLuna
        {
            Luna = date.LunaCurenta,
            Calendar = new CalendarLegacy(date.Zile),
            GrilaVechime = date.Sporvec.Select(v => new TransaVechime((int)v.DE_LA, (int)v.PANA_LA, v.PROCENT)).ToList(),
            ProcentSporNoapte = parlun.SPORNOAPTE,
            SalariuMediu = parlun.SALMED,
            // Plafonari_Cataloage LEFT JOIN Plafonari, cu condiții pe Plafonari: practic doar legăturile valide.
            PlafonariSporuri = date.PlafonariCataloage
                .Where(c => plafonari.ContainsKey(c.PLAFONID))
                .Select(c => (Legatura: c, Plafon: plafonari[c.PLAFONID]))
                .Select(x => new PlafonareSpor(x.Legatura.CATALOGID, x.Plafon.DATASTART, x.Plafon.DATAEND, x.Plafon.SUMABRUTA))
                .ToList(),
            ConfigurareConcediiMedicale = date.ConfCM
                .Select(c => new TransaConcediuMedical(c.ID, (int)c.DE_LA, (int)c.PANA_LA, c.TIP_ZILE, c.PLATIT_DE))
                .ToList(),
            TipuriConcediiMedicale = date.ConcMed
                .GroupBy(c => c.ID)
                .ToDictionary(g => g.Key, g => new TipConcediuMedical(g.First().BASS, g.First().FAAMBP)),
            TipuriGarda = date.Garzi
                .GroupBy(g => g.ID)
                .ToDictionary(g => g.Key, g => new TipGarda(g.First().PROCENT, new ExpresieBaza(g.First().FORMULA.Trim()), g.First().OREBAZAUID)),
            OreLunareGarda = date.GarziOre.Select(o => new OreLunareGarda(o.NR_ORE, o.VALOARE)).ToList(),
            Setari = new SetariCalcul
            {
                SporNoapteSiLaCO = SetareNumar(date, 63) == 1,
                OreSuplimentareLaSalariuBaza = SetareNumar(date, 64) == 1,
                BazaOreDuble = SetareExpresie(date, 78),
                BazaOreNoapte = SetareExpresie(date, 79),
                BazaOreSuplimentare = SetareExpresie(date, 80),
                ProcentOreDuble = Val(SetareText(date, 128)),
                TipSporCovidZile = (int)SetareNumar(date, 136),
                TipSporCovidGarzi = (int)SetareNumar(date, 137),
                PlafonareDoctorat = PlafonareDoctorat(date),
                NeplataZi1DeLa = DataSetare(date, 156),
                NeplataZi1PanaLa = DataSetare(date, 157),
                GarziNeplatite = ValoareSetare(date, 100) is string ids
                    ? ids.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                        .Select(x => (long)Val(x)).ToHashSet()
                    : [],
                GarziNeplatiteSuntOrePenalizare = SetareNumar(date, 101) == 1,
                NormaHranaLunara = Val(SetareText(date, 127)),
                NormaHranaInVenitBrut = SetareNumar(date, 131) == 1,
                NormaHranaInBazaCam = SetareNumar(date, 133) == 1,
                Oug63OreLinieGarda = SetareNumar(date, 144) is > 0 and var ore ? ore : 18,
                Oug63AsistentiProportional = SetareNumar(date, 146) == 1,
                Oug63GarziDoarPersonalUnitate = SetareNumar(date, 147) == 1,
                Oug63ZileCOSuntLucrate = ValoareSetare(date, 148) is not decimal v148 || v148 is not (0 or 1) || v148 == 1,
            },
        };
    }

    /// <summary>
    /// Get_Setare_Id: valoarea numerică dacă nu e 0, altfel textul; ambele goale = 0.
    /// Întoarce un <c>decimal</c> sau un <c>string</c>, ca <c>Vartype()</c> în FoxPro.
    /// </summary>
    private static object ValoareSetare(DateLegacy date, int id)
    {
        var s = date.Setare(id);
        if (s is null)
        {
            return 0m;
        }
        if (s.VAL_N != 0)
        {
            return s.VAL_N;
        }
        return string.IsNullOrWhiteSpace(s.VAL_C) ? 0m : s.VAL_C;
    }

    /// <summary>Valoarea numerică a setării; dacă setarea e text, 0 (ca <c>Iif(Vartype(x) = "N", x, 0)</c>).</summary>
    private static decimal SetareNumar(DateLegacy date, int id) => ValoareSetare(date, id) is decimal d ? d : 0;

    /// <summary>Setarea ca text, ca <c>Alltrim(Transform(x))</c>.</summary>
    private static string SetareText(DateLegacy date, int id) => ValoareSetare(date, id) switch
    {
        decimal d => d.ToString(CultureInfo.InvariantCulture),
        var t => ((string)t).Trim(),
    };

    /// <summary>Setările 78–80: dacă sunt text, numele câmpului folosit ca bază de calcul.</summary>
    private static ExpresieBaza? SetareExpresie(DateLegacy date, int id) =>
        ValoareSetare(date, id) is string t ? new ExpresieBaza(t.Trim()) : null;

    /// <summary>Ca <c>Val()</c> din FoxPro: citește numărul de la începutul textului (punct zecimal), altfel 0.</summary>
    public static decimal Val(string text)
    {
        text = text.TrimStart();
        int i = 0;
        if (i < text.Length && text[i] is '+' or '-')
        {
            i++;
        }
        while (i < text.Length && char.IsAsciiDigit(text[i]))
        {
            i++;
        }
        if (i < text.Length && text[i] == '.')
        {
            i++;
            while (i < text.Length && char.IsAsciiDigit(text[i]))
            {
                i++;
            }
        }
        return decimal.TryParse(text[..i], NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : 0;
    }

    private static DateOnly? DataSetare(DateLegacy date, int id) =>
        DateOnly.TryParseExact(SetareText(date, id), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;

    /// <summary>Setările 153 (de la), 154 (până la, text aaaa-ll-zz) și 155 (valoarea maximă).</summary>
    private static PlafonareDoctorat? PlafonareDoctorat(DateLegacy date)
    {
        static DateOnly? Data(string t) =>
            DateOnly.TryParseExact(t, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;

        var deLa = Data(SetareText(date, 153));
        var panaLa = Data(SetareText(date, 154));
        decimal valoare = Math.Max(Val(SetareText(date, 155)), 0);
        return deLa is { } d && panaLa is { } p && valoare != 0 ? new PlafonareDoctorat(d, p, valoare) : null;
    }
}
