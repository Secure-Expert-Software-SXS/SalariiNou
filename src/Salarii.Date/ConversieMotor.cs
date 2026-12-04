using System.Globalization;
using Salarii.Domeniu;
using C = Salarii.Calcul;

namespace Salarii.Date;

/// <summary>Calendarul de lucru din tabelul calendar: o zi lipsă e nelucrătoare (ca în programul vechi).</summary>
public sealed class CalendarSpital(IEnumerable<ZiCalendar> zile) : C.ICalendarLucru
{
    private readonly HashSet<DateOnly> _lucratoare = zile.Where(z => z.Lucratoare).Select(z => z.Data).ToHashSet();

    public bool EsteZiLucratoare(DateOnly zi) => _lucratoare.Contains(zi);
}

/// <summary>
/// Transformă datele spitalului (entitățile din baza de date) în intrările motorului de calcul pentru o lună:
/// <see cref="C.ParametriLuna"/> și câte un <see cref="C.IntrareAngajat"/> pe contract. Selecțiile sunt cele din
/// programul vechi (vezi comentariile cu numerele de linie FoxPro din Salarii.Import/ConversieCalcul.cs).
/// </summary>
public sealed class ConversieMotor
{
    private readonly DateSpital _d;
    private readonly ProtectieCnp _protectie;
    private readonly DateOnly _luna;
    private readonly Dictionary<long, Spor> _sporuri;
    private readonly Dictionary<long, Functie> _functii;
    private readonly List<Functie> _functiiOrdonate;
    private readonly Dictionary<long, TipConcediu> _tipuriConcediu;
    private readonly Dictionary<long, TipConcediuMedical> _tipuriCm;
    private readonly Dictionary<long, TipRetinere> _tipuriRetinere;
    private readonly Dictionary<long, RegimLucru> _regimuri;
    private readonly Dictionary<long, Sindicat> _sindicate;
    private readonly Dictionary<long, GradHandicap> _handicap;
    private readonly Dictionary<long, TipBursa> _burse;
    private readonly Dictionary<int, Setare> _setari;
    private readonly Dictionary<string, decimal> _parametri;
    private readonly Dictionary<long, string> _cnpContract = [];
    private readonly Dictionary<long, Persoana> _persoanaContract = [];
    private readonly ILookup<string, Contract> _contractePeCnp;

    public ConversieMotor(DateSpital date, DateOnly luna, ProtectieCnp protectie)
    {
        _d = date;
        _luna = luna;
        _protectie = protectie;
        _sporuri = date.Sporuri.ToDictionary(s => s.Id);
        _functii = date.Functii.ToDictionary(f => f.Id);
        _functiiOrdonate = date.Functii.OrderBy(f => f.Denumire, StringComparer.Ordinal).ToList();
        _tipuriConcediu = date.TipuriConcediu.ToDictionary(t => t.Id);
        _tipuriCm = date.TipuriConcediuMedical.ToDictionary(t => t.Id);
        _tipuriRetinere = date.TipuriRetinere.ToDictionary(t => t.Id);
        _regimuri = date.RegimuriLucru.ToDictionary(t => t.Id);
        _sindicate = date.Sindicate.ToDictionary(t => t.Id);
        _handicap = date.GradeHandicap.ToDictionary(t => t.Id);
        _burse = date.TipuriBursa.ToDictionary(t => t.Id);
        _setari = date.Setari.Where(s => ValabilLa(s.ValabilDeLa, s.ValabilPanaLa))
            .GroupBy(s => s.Numar).ToDictionary(g => g.Key, g => g.OrderByDescending(s => s.ValabilDeLa).First());
        _parametri = date.ParametriLegali.Where(p => ValabilLa(p.ValabilDeLa, p.ValabilPanaLa))
            .GroupBy(p => p.Cod).ToDictionary(g => g.Key, g => g.OrderByDescending(p => p.ValabilDeLa).First().Valoare);
        foreach (var p in date.Persoane)
        {
            string cnp = protectie.Decripteaza(p.CnpCriptat);
            foreach (var c in p.Contracte)
            {
                _cnpContract[c.Marca] = cnp;
                _persoanaContract[c.Marca] = p;
            }
        }
        _contractePeCnp = date.Contracte.ToLookup(c => _cnpContract[c.Marca]);
        Parametri = CreeazaParametri();
    }

    public C.ParametriLuna Parametri { get; }

    /// <summary>Setarea 91 = 1: la cumulul de funcții contribuțiile se calculează pe CNP.</summary>
    public bool CumulPeCnp => SetareNumar(91) == 1;

    /// <summary>Contractele active în luna de calcul (cu rând în valori_luna și bifa Activ).</summary>
    public IEnumerable<Contract> ContracteActive =>
        _d.Contracte.Where(c => ValoriLuna(c) is { Activ: true }).OrderBy(c => c.Marca);

    private bool ValabilLa(DateOnly deLa, DateOnly? panaLa) => deLa <= _luna && (panaLa is null || panaLa >= _luna);

    private ValoriLunaContract? ValoriLuna(Contract c) => c.ValoriLuna.FirstOrDefault(v => v.Luna == _luna);

    private static IncadrareContract Incadrare(Contract c, DateOnly luna) =>
        c.Incadrari.LastOrDefault(i => i.ValabilDeLa <= luna) ?? c.Incadrari.First();

    public C.IntrareAngajat Intrare(Contract c)
    {
        var v = ValoriLuna(c) ?? new ValoriLunaContract { Luna = _luna };
        var inc = Incadrare(c, _luna);
        var functie = inc.FunctieId is { } idf ? _functii.GetValueOrDefault(idf) : null;
        var persoana = _persoanaContract[c.Marca];
        var handicap = persoana.GradHandicapId is { } h ? _handicap.GetValueOrDefault(h) : null;
        var regim = RegimLucru(inc);
        var cm = c.CertificateMedicale;
        string cnp = _cnpContract[c.Marca];
        return new C.IntrareAngajat
        {
            Marca = c.Marca,
            TipContract = c.TipContract,
            Salariu8Ore = inc.Salariu8Ore,
            VechimeAni = v.VechimeAni,
            DataAngajare = c.DataAngajare,
            DataIncetare = c.DataIncetare,
            OreRegimLucru = inc.OreRegimLucru,
            SalariiTarifare = c.SalariiTarifare.Select(s => new C.SalariuTarifar(s.ValabilDeLa, s.ValabilPanaLa, s.Valoare)).ToList(),
            Concedii = c.Concedii.Select(Concediu).ToList(),
            ConcediiMedicale = cm.Where(InLuna).Select(ConcediuMedical).ToList(),
            ConcediiMedicaleDePlata = cm.Where(x => x.LunaPlata == _luna).Select(ConcediuMedical).ToList(),
            Garzi = c.Garzi
                .Where(g => g.Data is { } d && d.Year == _luna.Year && d.Month == _luna.Month)
                .Select(g => new C.Garda(g.Data!.Value, g.TipGardaId, g.NrOre)
                {
                    ValoareSuplimentara = g.ValoareSuplimentara,
                    NrLiniiOug63 = g.NrLiniiOug63,
                })
                .ToList(),
            AlteConcediiMedicale = cm.Where(x => !InLuna(x)).Select(x => new C.PerioadaDate(x.DeLa, x.PanaLa)).ToList(),
            OreSpeciale = c.OreSpeciale.Select(o => new C.OreSpecialePerioada(o.DeLa, o.PanaLa, o.OreAbsente, o.ZileNelucrate)
            {
                OreNoapte = o.OreNoapte,
                Ore150 = o.Ore150,
                Ore200 = o.Ore200,
                Ore300 = o.Ore300,
                OreDuble = o.OreDuble,
                ZileRepaos = o.ZileRepaos,
                OrePenalizare = o.OrePenalizare,
            }).ToList(),
            SporuriBaza = SporuriBaza(c),
            Sporuri = Sporuri(c),
            Prime = c.Prime.Select(p => new C.Prima(p.Data, p.Valoare)).ToList(),
            Istoric = c.Rezultate.Where(x => x.Luna < _luna)
                .Select(x => new C.LunaIstoric($"{x.Luna:yyyyMM}", x.SalariuBaza, x.ZileLucrate)).ToList(),
            ProcentSporSuplimentar = v.ProcentSporSuplimentar,
            SporSuplimentarFix = v.SporSuplimentarFix,
            CoPlatit = v.CoPlatit,
            Prima2 = v.Prima2,
            Premii = v.Premii,
            Diferente = v.Diferente,
            DiferentaCMUnitate = v.DiferentaCMUnitate,
            DiferentaCMAsigurari = v.DiferentaCMAsigurari,
            SumCmp1802 = v.SumCmp1802,
            FaraBonuri = c.FaraBonuri,
            NormaHranaManuala = v.NormaHranaManuala,
            NormaHrana = v.NormaHrana,
            // FoxPro ~3935: „ConformFunctie” = categoria din nomenclatorul de funcții.
            TipAngajatOug63 = inc.TipAngajatOug63 == "ConformFunctie" ? functie?.TipAngajatOug63 ?? inc.TipAngajatOug63 : inc.TipAngajatOug63,
            AreAltContractInUnitate = _contractePeCnp[cnp].Any(x => x.Marca != c.Marca && x.TipContract != "GARZI"),
            FunctieUmf = functie?.Umf == true,
            CampuriFisa = c.ValoriReferinta.ToDictionary(x => x.Cod.ToUpperInvariant(), x => x.Valoare),

            Cnp = cnp,
            TipLocMunca = c.TipLocMunca,
            PersoaneIntretinere = persoana.PersoaneIntretinere.Count(p => p.InIntretinere),
            CnpCopiiScoala = persoana.PersoaneIntretinere.Where(p => p.LaScoala).Select(p => _protectie.Decripteaza(p.CnpCriptat)).ToList(),
            SalariuIncadrare = v.SalariuIncadrare,
            SalariuMinimStudiiSuperioare = SalariuMinimStudiiSuperioare(inc, v),
            Pensionar = persoana.Pensionar,
            ScutitCas = handicap?.ScutitCas == true,
            ScutitCass = handicap?.ScutitCass == true,
            ScutitImpozit = handicap?.ScutitImpozit == true,
            FaraImpozit = c.FaraImpozit,
            VenitBrutDepasesteMinim = c.VenitBrutDepasesteMinim,
            Sindicat = Sindicat(c),
            ImpozitDiferenta = v.ImpozitDiferenta,
            ImpozitNormaHranaSuplimentar = v.ImpozitNormaHranaSuplimentar,
            BonuriManual = v.BonuriManual,
            NrBonuriManual = v.NrBonuriManual,
            DreptBonuri = v.DreptBonuri,
            ConcediiMedicaleSuprapuse = cm.Where(AtingeLuna).Select(x => new C.ConcediuMedicalLuna(IdCertificat(x), LunaText(x), x.PanaLa)
            {
                CodIndemnizatieTip = x.TipConcediuMedicalId is { } t && _tipuriCm.TryGetValue(t, out var tip) ? tip.CodIndemnizatie : "",
                SumaAngajator = x.SumaAngajator,
                SumaBuget = x.SumaBuget,
                SumaFaambp = x.SumaFaambp,
            }).ToList(),
            Retineri = c.Retineri.Where(RetinereInLuna).Select(r =>
            {
                var nom = r.TipRetinereId is { } t ? _tipuriRetinere.GetValueOrDefault(t) : null;
                return new C.RetinereAngajat(r.TipRetinereId ?? 0, r.Valoare, r.Comision1, r.Comision2)
                {
                    ModCalcul = nom?.ModCalcul ?? "",
                    Procent = nom?.Procent ?? 0,
                    Avans = nom?.Avans == true,
                    AvansConcediu = nom?.AvansConcediu == true,
                    Tip = nom?.Tip ?? "",
                };
            }).ToList(),

            VechimeLuni = v.VechimeLuni,
            SporVechimeRecalculat = v.SporVechimeRecalculat,
            FunctieConducere = functie?.Conducere == true,
            GradId = inc.GradId,
            GradatieId = inc.GradatieId,

            DiferenteNet = v.DiferenteNet,
            ImpozitBonuriSuplimentar = v.ImpozitBonuriSuplimentar,
            AreCard = !string.IsNullOrWhiteSpace(c.NrCard),
            SumaCard = v.SumaCard,
            AjutorDeces = c.AjutoareDeces
                .Where(a => a.Data is { } x && x.Year == _luna.Year && x.Month == _luna.Month)
                .Sum(a => a.Valoare),
            Bursa = c.TipBursaId is { } b && _burse.TryGetValue(b, out var bursa) && bursa.Cod != ""
                ? new C.TipBursa(bursa.SeAcorda, bursa.ValoriPrestabilite, bursa.Valoare, bursa.Plafon)
                : null,
            DiferenteBursa = v.DiferenteBursa,
            OreNormaZi = regim.OreNormaZi,
            SalariuIntregLaTimpPartial = regim.SalariuIntreg,
        };
    }

    // ---------------------------------------------------------------- reguli din programul vechi

    private static long IdCertificat(CertificatMedical c) => c.IdVechi ?? c.Id;

    private static string LunaText(CertificatMedical c) => c.LunaPlata is { } l ? $"{l:yyyyMM}" : "";

    /// <summary>FoxPro ~10290: norma zilnică din regimul de lucru (altfel parlun.OreLucZi, altfel 8 ore).</summary>
    private (decimal OreNormaZi, bool SalariuIntreg) RegimLucru(IncadrareContract inc)
    {
        decimal oreZi = _parametri.TryGetValue(CoduriParametri.OreNormaZi, out var o) && o >= 1 && o <= 12 ? o : 8;
        var regim = inc.RegimLucruId is { } id ? _regimuri.GetValueOrDefault(id) : null;
        return regim is not null && regim.Norma >= 0 && regim.Norma <= 24
            ? (regim.Norma, regim.SalariuIntregLaTimpPartial)
            : (oreZi, true);
    }

    /// <summary>FoxPro GetSalMinVechimeAngajat: peste 1 an vechime și prima funcție (după nume) care începe cu textul.</summary>
    private bool SalariuMinimStudiiSuperioare(IncadrareContract inc, ValoriLunaContract v)
    {
        if (v.VechimeAni < 1)
        {
            return false;
        }
        var functie = _functiiOrdonate.FirstOrDefault(x => x.Denumire.StartsWith(inc.DenumireFunctie, StringComparison.Ordinal));
        return functie?.NivelStudii is 1 or 2 or 6;
    }

    /// <summary>FoxPro ~9946: formula sindicatului (nomenclator pentru membri, altfel setările 51 / 52).</summary>
    private C.SindicatAngajat Sindicat(Contract c)
    {
        string Setare(int id) => _setari.TryGetValue(id, out var s) ? s.ValoareText.Trim().ToUpperInvariant() : "0";
        if (!c.MembruSindicat)
        {
            return new C.SindicatAngajat(false, Setare(52));
        }
        return c.SindicatId is { } id && _sindicate.TryGetValue(id, out var sindicat)
            ? new C.SindicatAngajat(true, sindicat.Formula, sindicat.Plafon)
            : new C.SindicatAngajat(true, Setare(51));
    }

    /// <summary>Certificatul atinge luna: luna de calcul între luna de început și cea de sfârșit (o dată goală e „mică”).</summary>
    private bool AtingeLuna(CertificatMedical c)
    {
        string l = $"{_luna:yyyyMM}";
        string deLa = c.DeLa is { } d ? $"{d:yyyyMM}" : "";
        string panaLa = c.PanaLa is { } p ? $"{p:yyyyMM}" : "";
        return string.CompareOrdinal(l, deLa) >= 0 && string.CompareOrdinal(l, panaLa) <= 0;
    }

    /// <summary>Filtrul lcFiltru_cm: plătit în luna de calcul și luna cuprinsă în perioada de plată.</summary>
    private bool InLuna(CertificatMedical c)
    {
        if (c.LunaPlata != _luna)
        {
            return false;
        }
        int curenta = _luna.Year * 100 + _luna.Month;
        int de = c.PlataDeLa is { } d ? d.Year * 100 + d.Month : 0;
        return c.PlataPanaLa is { } p ? curenta >= de && curenta <= p.Year * 100 + p.Month : de <= curenta;
    }

    /// <summary>FoxPro data2nr: o dată goală înseamnă luna de calcul.</summary>
    private bool RetinereInLuna(RetinereContract r)
    {
        int Nr(DateOnly? d) => d is { } x ? x.Year * 100 + x.Month : _luna.Year * 100 + _luna.Month;
        int l = _luna.Year * 100 + _luna.Month;
        return l >= Nr(r.DeLa) && l <= Nr(r.PanaLa);
    }

    private C.Concediu Concediu(ConcediuContract c)
    {
        var nomenclator = _tipuriConcediu.GetValueOrDefault(c.TipConcediuId);
        var tip = nomenclator?.Categorie switch
        {
            CategorieConcediu.Odihna => C.TipConcediu.Odihna,
            CategorieConcediu.Evenimente => C.TipConcediu.Evenimente,
            CategorieConcediu.FaraPlata => C.TipConcediu.FaraPlata,
            CategorieConcediu.ZiLiberCopilScoala => C.TipConcediu.ZiLiberCopilScoala,
            _ => C.TipConcediu.Altul,
        };
        return new C.Concediu(c.DeLa, c.PanaLa, c.NrZileLucratoare, tip, nomenclator?.Platit);
    }

    private static C.ConcediuMedical ConcediuMedical(CertificatMedical c) => new(c.DeLa, c.PanaLa, c.NrZile, c.CodIndemnizatie)
    {
        IdCertificat = IdCertificat(c),
        TipId = c.TipConcediuMedicalId ?? 0,
        XDeLa = c.PlataDeLa,
        Initial = c.Initial,
        ZileInitiale = c.ZileInitiale,
        IndemnizatieZilnica = c.IndemnizatieZilnica,
        MedieZilnicaBaza = c.MedieZilnicaBaza,
        MotivNeretinereZi1 = c.MotivNeretinereZi1,
        DataStartSume = c.DataStartSume,
    };

    /// <summary>FoxPro ~8942: indemnizația de conducere (tip 4) și salariul de merit (tip 6).</summary>
    private List<C.SporBaza> SporuriBaza(Contract c) => c.Sporuri
        .Select(s => (Acordat: s, Spor: _sporuri[s.SporId]))
        .Where(x => x.Spor.Tip is 4 or 6)
        .Select(x => new C.SporBaza((C.TipSporBaza)x.Spor.Tip, x.Spor.ModCalcul == "Suma fixa", x.Spor.Procent,
            x.Acordat.Valoare, x.Acordat.ValabilDeLa, x.Acordat.ValabilPanaLa))
        .ToList();

    private List<C.SporAngajat> Sporuri(Contract c) => c.Sporuri
        .Select(s => (Acordat: s, Spor: _sporuri[s.SporId]))
        .Where(x => x.Spor.Tip is not (4 or 6))
        .Select(x => new C.SporAngajat
        {
            SporId = x.Spor.Id,
            Tip = x.Spor.Tip,
            ModCalcul = x.Spor.ModCalcul,
            Procent = x.Spor.Procent,
            Valoare = x.Acordat.Valoare,
            NrOre = x.Acordat.NrOre,
            DeLa = x.Acordat.ValabilDeLa,
            PanaLa = x.Acordat.ValabilPanaLa,
            Abreviere = x.Spor.Abreviere,
            IntraInSalariulDeBaza = x.Spor.IntraInSalariulDeBaza,
            AnulatDeSporCovid = x.Spor.AnulatDeSporCovid,
        })
        .ToList();

    // ---------------------------------------------------------------- parametrii lunii

    private decimal Parametru(string cod) => _parametri.TryGetValue(cod, out var v)
        ? v
        : throw new InvalidOperationException($"Lipsește parametrul legal „{cod}” pentru {_luna:MM.yyyy}.");

    private C.ParametriLuna CreeazaParametri() => new()
    {
        Luna = _luna,
        Calendar = new CalendarSpital(_d.Calendar),
        GrilaVechime = _d.GrilaVechime.Where(v => ValabilLa(v.ValabilDeLa, v.ValabilPanaLa)).OrderBy(v => v.Ordine)
            .Select(v => new C.TransaVechime(v.AniDeLa, v.AniPanaLa, v.Procent)
            {
                ProcentInclusInSalariu = v.ProcentInclusInSalariu,
                GradatieId = v.GradatieId,
                GradId = v.GradId,
            }).ToList(),
        ProcentSporNoapte = Parametru(CoduriParametri.ProcentSporNoapte),
        SalariuMediu = Parametru(CoduriParametri.SalariuMediu),
        PlafonariSporuri = _d.PlafonariSporuri
            .Select(p => new C.PlafonareSpor(p.SporId, p.ValabilDeLa, p.ValabilPanaLa, p.SumaBruta)).ToList(),
        ConfigurareConcediiMedicale = _d.TranseConcediuMedical
            .Select(t => new C.TransaConcediuMedical(t.TipConcediuMedicalId, t.ZiDeLa, t.ZiPanaLa, t.TipZile, t.PlatitDe)).ToList(),
        TipuriConcediiMedicale = _d.TipuriConcediuMedical.ToDictionary(t => t.Id, t => new C.TipConcediuMedical(t.Bass, t.Faambp)),
        TipuriGarda = _d.TipuriGarda.ToDictionary(t => t.Id, t => new C.TipGarda(t.Procent, new C.ExpresieBaza(t.FormulaBaza), t.OreBaza)),
        OreLunareGarda = _d.OreLunareGarda.Select(o => new C.OreLunareGarda(o.OrePeZi, o.OreLuna)).ToList(),
        Fiscal = new C.ParametriFiscali
        {
            SalariuMinim = Parametru(CoduriParametri.SalariuMinim),
            SalariuMinimStudiiSuperioare = _parametri.TryGetValue(CoduriParametri.SalariuMinimStudiiSuperioare, out var sm)
                ? sm
                : Parametru(CoduriParametri.SalariuMinim),
            ProcentSomaj = Parametru(CoduriParametri.ProcentSomaj),
            ProcentCas = Parametru(CoduriParametri.ProcentCas),
            ProcentCass = Parametru(CoduriParametri.ProcentCass),
            ProcentImpozitTichete = Parametru(CoduriParametri.ProcentImpozitTichete),
            GrilaImpozit = _d.GrilaImpozit.Where(g => ValabilLa(g.ValabilDeLa, g.ValabilPanaLa))
                .Select(g => new C.TransaImpozit(g.VenitDeLa, g.VenitPanaLa, g.Procent)).ToList(),
            NrSalariiMediiPlafonareCas = Math.Max(SetareNumar(124), 0),
            NrSalariiMediiPlafonareCass = Math.Max(SetareNumar(125), 0),
            DeducerePersonala = _luna >= new DateOnly(2023, 1, 1) ? new C.RegulaDeducerePersonala() : null,
        },
        Setari = new C.SetariCalcul
        {
            SporNoapteSiLaCO = SetareNumar(63) == 1,
            OreSuplimentareLaSalariuBaza = SetareNumar(64) == 1,
            BazaOreDuble = SetareExpresie(78),
            BazaOreNoapte = SetareExpresie(79),
            BazaOreSuplimentare = SetareExpresie(80),
            ProcentOreDuble = Val(SetareText(128)),
            TipSporCovidZile = (int)SetareNumar(136),
            TipSporCovidGarzi = (int)SetareNumar(137),
            PlafonareDoctorat = PlafonareDoctorat(),
            NeplataZi1DeLa = DataSetare(156),
            NeplataZi1PanaLa = DataSetare(157),
            GarziNeplatite = ValoareSetare(100) is string ids
                ? ids.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Select(x => (long)Val(x)).ToHashSet()
                : [],
            GarziNeplatiteSuntOrePenalizare = SetareNumar(101) == 1,
            NormaHranaLunara = Val(SetareText(127)),
            NormaHranaInVenitBrut = SetareNumar(131) == 1,
            NormaHranaInBazaCam = SetareNumar(133) == 1,
            Oug63OreLinieGarda = SetareNumar(144) is > 0 and var ore ? ore : 18,
            Oug63AsistentiProportional = SetareNumar(146) == 1,
            Oug63GarziDoarPersonalUnitate = SetareNumar(147) == 1,
            Oug63ZileCOSuntLucrate = ValoareSetare(148) is not decimal v148 || v148 is not (0 or 1) || v148 == 1,
            NormaHranaInContributii = SetareNumar(132) == 1,
            Prima2InBazaSomaj = SetareNumar(67) == 1,
            PlafonAnulareNormaHrana = ValoareSetare(149) is decimal v149 and not 0 ? v149 : 8000,
            CassPeTichete = SetareNumar(152) == 1,
            ValoareTichet = Val(SetareText(77)),
            SindicatFaraPrima2 = SetareNumar(66) != 1,
            SmsrDeductibil = SetareNumar(87) == 1,
            IdRetinereSmsr = (long)SetareNumar(3),
            SmsrAnuleazaSindicat = SetareNumar(86) == 1,
            FsmaprDeductibil = SetareNumar(92) == 1,
            IdRetinereFsmapr = (long)SetareNumar(12),
            FsmaprAnuleazaSindicat = SetareNumar(93) == 1,
            IdRetinereAvans = (long)SetareNumar(81),
            SumaCardEgalaCuDePlata = SetareNumar(102) == 1,
            AvertizareGradatieEronata = !_setari.ContainsKey(84) || SetareNumar(84) == 1,
            ValoareBursaRezident = SetareNumar(103),
            PlafonBursaRezident = SetareNumar(104),
        },
    };

    /// <summary>Get_Setare_Id: valoarea numerică dacă nu e 0, altfel textul; ambele goale = 0.</summary>
    private object ValoareSetare(int numar)
    {
        if (!_setari.TryGetValue(numar, out var s))
        {
            return 0m;
        }
        if (s.ValoareNumerica != 0)
        {
            return s.ValoareNumerica;
        }
        return string.IsNullOrWhiteSpace(s.ValoareText) ? 0m : s.ValoareText;
    }

    private decimal SetareNumar(int numar) => ValoareSetare(numar) is decimal d ? d : 0;

    private string SetareText(int numar) => ValoareSetare(numar) switch
    {
        decimal d => d.ToString(CultureInfo.InvariantCulture),
        var t => ((string)t).Trim(),
    };

    private C.ExpresieBaza? SetareExpresie(int numar) =>
        ValoareSetare(numar) is string t ? new C.ExpresieBaza(t.Trim()) : null;

    private DateOnly? DataSetare(int numar) =>
        DateOnly.TryParseExact(SetareText(numar), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;

    private C.PlafonareDoctorat? PlafonareDoctorat()
    {
        var deLa = DataSetare(153);
        var panaLa = DataSetare(154);
        decimal valoare = Math.Max(Val(SetareText(155)), 0);
        return deLa is { } d && panaLa is { } p && valoare != 0 ? new C.PlafonareDoctorat(d, p, valoare) : null;
    }

    /// <summary>Ca <c>Val()</c> din FoxPro: numărul de la începutul textului (punct zecimal), altfel 0.</summary>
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
}
