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
    private readonly ILookup<long, Dedang> _dedang;
    private readonly ILookup<long, Retang> _retang;
    private readonly Dictionary<long, Retineri> _retineri = [];
    private readonly Dictionary<long, ConcMed> _tipuriCm = [];
    private readonly List<Functii> _functiiOrdonate;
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
        _dedang = date.Dedang.ToLookup(d => d.MARCA);
        _retang = date.Retang.ToLookup(r => r.MARCA);
        foreach (var r in date.Retineri)
        {
            _retineri.TryAdd(r.ID, r);
        }
        foreach (var c in date.ConcMed)
        {
            _tipuriCm.TryAdd(c.ID, c);
        }
        _functiiOrdonate = date.Functii.OrderBy(f => f.DENUMIRE.TrimEnd(), StringComparer.Ordinal).ToList();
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

    /// <summary>Setarea 91 = 1: la cumulul de funcții contribuțiile se calculează pe CNP.</summary>
    public bool CumulPeCnp => SetareNumar(_date, 91) == 1;

    public IntrareAngajat Intrare(Fispers f)
    {
        var luna = _date.LunaCurenta;
        var cm = _cm[f.MARCA].ToList();
        _functii.TryGetValue(f.FUNCANG.Trim(), out var functie);
        var regim = RegimLucru(f);
        var handicap = f.HANDICAPID != 0 ? _date.HandicapGrade.FirstOrDefault(h => h.IID == f.HANDICAPID) : null;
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

            Cnp = TextCnp(f.CNP),
            TipLocMunca = f.TIPLOCM,
            PersoaneIntretinere = _dedang[f.MARCA].Count(d => d.PI),
            CnpCopiiScoala = _dedang[f.MARCA].Where(d => d.SCOALA == 1).Select(d => TextCnp(d.CNP)).ToList(),
            SalariuIncadrare = f.SALINCADRA,
            SalariuMinimStudiiSuperioare = SalariuMinimStudiiSuperioare(f),
            Pensionar = f.PENSIONAR,
            PensionarLimitaVarsta = f.PENSIONAR,
            ScutitCas = handicap?.SCUTITCAS == true,
            ScutitCass = handicap?.SCUTITCASS == true,
            ScutitImpozit = handicap?.SCUTIT_IMP == true,
            FaraImpozit = f.NCALCIMP == 1,
            VenitBrutDepasesteMinim = f.VBR_DEPMIN == 1,
            Sindicat = Sindicat(f),
            ImpozitDiferenta = f.IMPOZITDIF,
            ImpozitNormaHranaSuplimentar = f.IMPNHSUPL,
            BonuriManual = f.BM_MANUAL,
            NrBonuriManual = f.NRBONURI,
            DreptBonuri = f.DREPT_BONU,
            ConcediiMedicaleSuprapuse = cm.Where(c => AtingeLuna(c, luna)).Select(c => new ConcediuMedicalLuna(c.ID_CMA, c.LUNA, c.PANA_LA)
            {
                CodIndemnizatieTip = _tipuriCm.TryGetValue(c.ID, out var tip) ? tip.COD_INDEMN : "",
                SumaAngajator = c.SUMA_IND_A,
                SumaBuget = c.SUMA_IND_B,
                SumaFaambp = c.SUMA_IND_F,
            }).ToList(),
            Retineri = _retang[f.MARCA].Where(r => RetinereInLuna(r, luna)).Select(r =>
            {
                _retineri.TryGetValue(r.ID, out var nom);
                return new RetinereAngajat(r.ID, r.VAL1, r.COMISION1, r.COMISION2)
                {
                    ModCalcul = nom?.MOD_CALCUL ?? "",
                    Procent = nom?.PROCENT ?? 0,
                    Avans = nom?.AVANS == true,
                    AvansConcediu = nom?.AVANSCO == true,
                    Tip = nom?.TIP ?? "",
                };
            }).ToList(),

            VechimeLuni = (int)f.VECH_LUNI,
            SporVechimeRecalculat = f.CALCSPVECH,
            // FoxPro ~5483: Locate For Alltrim(Denumire) == Alltrim(fp.FuncAng).
            FunctieConducere = functie?.CONDUCERE == 1,
            GradId = f.GRADID,
            GradatieId = f.GRADATIEID,

            DiferenteNet = f.SPOR21,
            ImpozitBonuriSuplimentar = f.IMPBMSUPL,
            AreCard = !string.IsNullOrWhiteSpace(f.NRCARD),
            SumaCard = f.SUMACARD,
            AjutorDeces = _date.AjDeces
                .Where(d => d.MARCA == f.MARCA && d.DATA is { } x && x.Year == luna.Year && x.Month == luna.Month)
                .Sum(d => d.VALOARE),
            Bursa = Bursa(f),
            DiferenteBursa = f.VALBURSA_D,
            OreNormaZi = regim.OreNormaZi,
            SalariuIntregLaTimpPartial = regim.SalariuIntreg,
        };
    }

    /// <summary>FoxPro ~10290: norma zilnică din regimul de lucru (altfel parlun.OreLucZi, altfel 8 ore).</summary>
    private (decimal OreNormaZi, bool SalariuIntreg) RegimLucru(Fispers f)
    {
        decimal oreZi = _date.Parlun.LastOrDefault()?.ORELUCZI is { } o && o >= 1 && o <= 12 ? o : 8;
        var regim = _date.RegLuc.FirstOrDefault(r => r.ID == f.IDREGLUC);
        return regim is not null && regim.NORMA >= 0 && regim.NORMA <= 24
            ? (regim.NORMA, regim.SALINTDUBL)
            : (oreZi, true);
    }

    /// <summary>FoxPro <c>calcul_bursa_rezident</c>: tipul de bursă (doar dacă are UniqueId completat).</summary>
    private TipBursa? Bursa(Fispers f)
    {
        if (f.TIPBURSAID == 0)
        {
            return null;
        }
        var tip = _date.BurseTip.FirstOrDefault(b => b.IID == f.TIPBURSAID);
        return tip is null || string.IsNullOrWhiteSpace(tip.UNIQUEID)
            ? null
            : new TipBursa(tip.ACORDBURSA, tip.VALPRESTAB, tip.VALBURSA, tip.PLAFBURSA);
    }

    private static string TextCnp(decimal cnp) => cnp.ToString("0", CultureInfo.InvariantCulture);

    /// <summary>
    /// FoxPro <c>GetSalMinVechimeAngajat</c> (proced.prg ~3545): peste 1 an vechime și funcția are nivelul de studii
    /// 1, 2 sau 6. Funcția se caută cu <c>Seek</c>, care găsește prima denumire (în ordine) ce începe cu textul căutat.
    /// </summary>
    private bool SalariuMinimStudiiSuperioare(Fispers f)
    {
        if (f.VECH_ANI < 1)
        {
            return false;
        }
        string cautat = f.FUNCANG.Trim();
        var functie = _functiiOrdonate.FirstOrDefault(x => x.DENUMIRE.StartsWith(cautat, StringComparison.Ordinal));
        return functie?.NIVSTID_M5 is 1 or 2 or 6;
    }

    /// <summary>FoxPro ~9946: formula sindicatului (nomenclator pentru membri, altfel setările 51 / 52).</summary>
    private SindicatAngajat Sindicat(Fispers f)
    {
        string Setare(int id) => _date.Setare(id) is { } s ? s.VAL_C.Trim().ToUpperInvariant() : "0";
        if (!f.MSINDICAT)
        {
            return new SindicatAngajat(false, Setare(52));
        }
        var sindicat = _date.Sindicate.FirstOrDefault(s => s.ID_SINDICA == f.ID_SINDICA);
        return sindicat is not null
            ? new SindicatAngajat(true, sindicat.FORMULA.Trim(), sindicat.SPLAFONARE)
            : new SindicatAngajat(true, Setare(51));
    }

    /// <summary>
    /// Certificatul atinge luna (FoxPro ~9733, ~4087): luna de calcul între luna de început și luna de sfârșit,
    /// comparate ca text aaaall (o dată goală devine spații, deci mai mică decât orice lună).
    /// </summary>
    private static bool AtingeLuna(Concmang c, DateOnly luna)
    {
        string l = $"{luna:yyyyMM}";
        string deLa = c.DE_LA is { } d ? $"{d:yyyyMM}" : "";
        string panaLa = c.PANA_LA is { } p ? $"{p:yyyyMM}" : "";
        return string.CompareOrdinal(l, deLa) >= 0 && string.CompareOrdinal(l, panaLa) <= 0;
    }

    /// <summary>FoxPro <c>data2nr</c>: anul și luna ca număr; o dată goală înseamnă luna de calcul.</summary>
    private static bool RetinereInLuna(Retang r, DateOnly luna)
    {
        int Nr(DateOnly? d) => d is { } x ? x.Year * 100 + x.Month : luna.Year * 100 + luna.Month;
        int l = luna.Year * 100 + luna.Month;
        return l >= Nr(r.DE_LA) && l <= Nr(r.PANA_LA);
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
            GrilaVechime = date.Sporvec.Select(v => new TransaVechime((int)v.DE_LA, (int)v.PANA_LA, v.PROCENT)
            {
                ProcentInclusInSalariu = v.PROC2009,
                GradatieId = v.GRADATIEID,
                GradId = v.GRADID,
            }).ToList(),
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
                .ToDictionary(g => g.Key, g => new TipConcediuMedical(g.First().BASS, g.First().FAAMBP,
                    CoduriScutiteNeplataPrimaZi(date).Contains(g.First().COD_INDEMN.Trim()))),
            TipuriGarda = date.Garzi
                .GroupBy(g => g.ID)
                .ToDictionary(g => g.Key, g => new TipGarda(g.First().PROCENT, new ExpresieBaza(g.First().FORMULA.Trim()), g.First().OREBAZAUID)),
            OreLunareGarda = date.GarziOre.Select(o => new OreLunareGarda(o.NR_ORE, o.VALOARE)).ToList(),
            Fiscal = new ParametriFiscali
            {
                SalariuMinim = parlun.SALMIN,
                SalariuMinimStudiiSuperioare = date.ParametriLunari
                    .FirstOrDefault(p => p.UNIQUEID.Trim() == "SalariuMinimEconomie_StudiiSup") is { } sm
                    ? Val(sm.VALOARE)
                    : parlun.SALMIN,
                ProcentSomaj = parlun.SOMAJSAL,
                ProcentCas = parlun.PENSSAL,
                ProcentCass = parlun.CASSSAL,
                ProcentImpozitTichete = parlun.IMP_BM,
                GrilaImpozit = date.Grilaimp.Select(g => new TransaImpozit(g.DE_LA, g.PANA_LA, g.PROCENT)).ToList(),
                NrSalariiMediiPlafonareCas = Math.Max(SetareNumar(date, 124), 0),
                NrSalariiMediiPlafonareCass = Math.Max(SetareNumar(date, 125), 0),
                // Deducerea nu e în tabelele programului vechi (era scrisă în cod): valorile legii vin din șablon.
                DeducerePersonala = Salarii.Date.DeducereDinParametri.Regula(ParametriDeducere(date.LunaCurenta), date.LunaCurenta),
                DeduceriSalariuMinim = Salarii.Date.DeducereDinParametri.SalariuMinim(ParametriDeducere(date.LunaCurenta), date.LunaCurenta),
                // Programul vechi ține doar salariul minim al lunii (parlun), ca importul în baza spitalului.
                SalariiMinimeUltimele6Luni = Enumerable.Repeat(parlun.SALMIN, 6).ToList(),
                // CAM-ul unității e în PR_CAMUNIT (CAMMUNCA era „camera de muncă”, o contribuție desființată). CAS-ul
                // angajatorului pe condiții nu era în tabele: valorile legii vin din șablon, ca la import.
                ProcentCam = parlun.PR_CAMUNIT,
                ProcentCasAngajatorDeosebite = ParametruSablon(Salarii.Domeniu.CoduriParametri.ProcentCasAngajatorDeosebite, date.LunaCurenta),
                ProcentCasAngajatorSpeciale = ParametruSablon(Salarii.Domeniu.CoduriParametri.ProcentCasAngajatorSpeciale, date.LunaCurenta),
            },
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
                NormaHranaInContributii = SetareNumar(date, 132) == 1,
                Prima2InBazaSomaj = SetareNumar(date, 67) == 1,
                PlafonAnulareNormaHrana = ValoareSetare(date, 149) is decimal v149 and not 0 ? v149 : 8000,
                CassPeTichete = SetareNumar(date, 152) == 1,
                ValoareTichet = Val(SetareText(date, 77)),
                SindicatFaraPrima2 = SetareNumar(date, 66) != 1,
                SmsrDeductibil = SetareNumar(date, 87) == 1,
                IdRetinereSmsr = (long)SetareNumar(date, 3),
                SmsrAnuleazaSindicat = SetareNumar(date, 86) == 1,
                FsmaprDeductibil = SetareNumar(date, 92) == 1,
                IdRetinereFsmapr = (long)SetareNumar(date, 12),
                FsmaprAnuleazaSindicat = SetareNumar(date, 93) == 1,
                IdRetinereAvans = (long)SetareNumar(date, 81),
                SumaCardEgalaCuDePlata = SetareNumar(date, 102) == 1,
                AvertizareGradatieEronata = date.Setare(84) is null || SetareNumar(date, 84) == 1,
                ValoareBursaRezident = SetareNumar(date, 103),
                PlafonBursaRezident = SetareNumar(date, 104),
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
    /// <summary>Parametrii legali ai deducerii (și ai sumei neimpozabile) din șablonul național, valabili în lună.</summary>
    private static Dictionary<string, decimal> ParametriDeducere(DateOnly luna) =>
        Salarii.Date.DeducereDinParametri.ValabiliLa(Salarii.Date.SablonNational.Incarca().ParametriLegali.Where(ImportEntitati.EsteParametruDeducere), luna);

    private static decimal ParametruSablon(string cod, DateOnly luna) =>
        Salarii.Date.DeducereDinParametri.ValabiliLa(Salarii.Date.SablonNational.Incarca().ParametriLegali.Where(p => p.Cod == cod), luna)[cod];

    /// <summary>
    /// Codurile de indemnizație exceptate de la neplata primei zile: setarea 158 (listă cu virgule), iar dacă e goală,
    /// lista din lege (<see cref="Salarii.Domeniu.TipConcediuMedical.CoduriScutiteNeplataPrimaZi"/>).
    /// </summary>
    internal static IReadOnlySet<string> CoduriScutiteNeplataPrimaZi(DateLegacy date)
    {
        var lista = SetareText(date, 158).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(c => c != "0").ToHashSet();
        return lista.Count > 0 ? lista : Salarii.Domeniu.TipConcediuMedical.CoduriScutiteNeplataPrimaZi.ToHashSet();
    }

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
