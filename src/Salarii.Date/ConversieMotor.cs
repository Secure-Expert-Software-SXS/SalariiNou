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
    private readonly SetariLuna _setari;
    private readonly SetariLuna _setariCurente;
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
        _setari = new SetariLuna(date.Setari, luna);
        _setariCurente = SetariLuna.Curente(date.Setari);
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

    /// <summary>La cumulul de funcții contribuțiile se calculează pe CNP.</summary>
    public bool CumulPeCnp => _setari.DaNu(SetariSpital.CumulPeCnp);

    /// <summary>
    /// Declarația D112 a lunii: CUI-ul, denumirea și adresa (dacă lipsește din setări) vin din catalogul spitalelor, restul
    /// identificării și declarantul din „Datele spitalului pentru declarații”. Acestea (<see cref="SetariSpital.DoarPentruDeclaratii"/>)
    /// se iau cu valoarea de acum: D112 se depune după închiderea lunii, iar cine semnează, codul CAEN sau adresa sunt cele de la
    /// depunere; o lună închisă nu se mai poate modifica, deci o greșeală aici s-ar putea repara doar așa. Casa de sănătate a
    /// spitalului rămâne a lunii (e și casa asiguraților fără casă în fișă).
    /// </summary>
    public C.D112.DeclaratieD112 DeclaratieD112(string cui, string denumire, string adresaCatalog, C.D112.AngajatorD112 angajator,
        IReadOnlyList<C.D112.AsiguratD112> asigurati)
    {
        string T(string cod) => (SetariSpital.DoarPentruDeclaratii.Contains(cod) ? _setariCurente : _setari).Text(cod).Trim();
        string adresa = T(SetariSpital.AdresaSediu) is { Length: > 0 } a ? a : adresaCatalog.Trim();
        return new C.D112.DeclaratieD112
        {
            Luna = _luna,
            NumeDeclar = T(SetariSpital.DeclarantNume),
            PrenumeDeclar = T(SetariSpital.DeclarantPrenume),
            FunctieDeclar = T(SetariSpital.DeclarantFunctie),
            Identitate = new C.D112.IdentitateAngajator
            {
                Cif = cui.Trim(),
                Den = denumire.Trim(),
                Caen = T(SetariSpital.CodCaen),
                CasaAng = T(SetariSpital.CasaSanatateSpital),
                RgCom = T(SetariSpital.RegistrulComertului),
                AdrSoc = adresa,
                TelSoc = T(SetariSpital.Telefon),
                FaxSoc = T(SetariSpital.Fax),
                MailSoc = T(SetariSpital.Email),
                AdrFisc = T(SetariSpital.AdresaFiscala),
            },
            Angajator = angajator,
            Asigurati = asigurati,
        };
    }

    /// <summary>
    /// D100 a lunii, cu datele spitalului și ale declarantului luate ca la D112 (cu valoarea de acum: declarația se depune
    /// după închiderea lunii).
    /// </summary>
    public C.D100.DeclaratieD100 DeclaratieD100(string cui, string denumire, string adresaCatalog, IReadOnlyList<C.D100.ObligatieD100> obligatii)
    {
        string T(string cod) => (SetariSpital.DoarPentruDeclaratii.Contains(cod) ? _setariCurente : _setari).Text(cod).Trim();
        return new C.D100.DeclaratieD100
        {
            Luna = _luna,
            NumeDeclar = T(SetariSpital.DeclarantNume),
            PrenumeDeclar = T(SetariSpital.DeclarantPrenume),
            FunctieDeclar = T(SetariSpital.DeclarantFunctie),
            Cui = cui.Trim(),
            Den = denumire.Trim(),
            Adresa = T(SetariSpital.AdresaSediu) is { Length: > 0 } a ? a : adresaCatalog.Trim(),
            Telefon = T(SetariSpital.Telefon),
            Fax = T(SetariSpital.Fax),
            Obligatii = obligatii,
        };
    }

    /// <summary>Contractele active în luna de calcul (cu rând în valori_luna și bifa Activ).</summary>
    public IEnumerable<Contract> ContracteActive =>
        _d.Contracte.Where(c => ValoriLuna(c) is { Activ: true }).OrderBy(c => c.Marca);

    private bool ValabilLa(DateOnly deLa, DateOnly? panaLa) => deLa <= _luna && (panaLa is null || panaLa >= _luna);

    /// <summary>Salariul minim valabil într-o altă lună (null dacă baza nu are valoare pentru luna aceea).</summary>
    private decimal? SalariuMinimLa(DateOnly luna) => _d.ParametriLegali
        .Where(p => p.Cod == CoduriParametri.SalariuMinim && p.ValabilDeLa <= luna && (p.ValabilPanaLa is null || p.ValabilPanaLa >= luna))
        .OrderByDescending(p => p.ValabilDeLa)
        .Select(p => (decimal?)p.Valoare)
        .FirstOrDefault();

    private ValoriLunaContract? ValoriLuna(Contract c) => c.ValoriLuna.FirstOrDefault(v => v.Luna == _luna);

    private static IncadrareContract Incadrare(Contract c, DateOnly luna) =>
        c.Incadrari.LastOrDefault(i => i.ValabilDeLa <= luna) ?? c.Incadrari.First();

    /// <summary>
    /// Vărsământul lunii pentru persoanele cu handicap neîncadrate (Legea 448/2006, art. 78), din contractele lunii, sau
    /// null dacă baza nu are parametrii lui (procentul, pragul, partea din salariul minim, salariul minim).
    /// </summary>
    public C.RezultatFondHandicap? FondHandicap()
    {
        // Luna închisă: vărsământul socotit la închidere (auditul, D7), ca D100 să rămână cea din nota contabilă a lunii.
        if (_d.Luni.FirstOrDefault(x => x.Luna == _luna) is { Inchisa: true, FondHandicapLaInchidere: { } pastrat })
        {
            return System.Text.Json.JsonSerializer.Deserialize<C.RezultatFondHandicap>(pastrat);
        }
        if (!_parametri.TryGetValue(CoduriParametri.FondHandicapProcentAngajati, out var procent)
            || !_parametri.TryGetValue(CoduriParametri.FondHandicapPragAngajati, out var prag)
            || !_parametri.TryGetValue(CoduriParametri.FondHandicapProcentSalariuMinim, out var dinSalariuMinim)
            || !_parametri.TryGetValue(CoduriParametri.SalariuMinim, out var salariuMinim))
        {
            return null;
        }
        var sfarsit = _luna.AddMonths(1).AddDays(-1);
        var suspendari = _tipuriConcediu.Values.Where(t => t.Categorie == CategorieConcediu.FaraPlata).Select(t => t.Id).ToHashSet();
        var contracte = _d.Contracte
            .Where(c => (c.DataAngajare ?? DateOnly.MinValue) <= sfarsit && (c.DataIncetare ?? DateOnly.MaxValue) >= _luna && c.Incadrari.Count > 0)
            .Select(c =>
            {
                var persoana = _persoanaContract[c.Marca];
                return new C.ContractFondHandicap
                {
                    Marca = c.Marca,
                    PersoanaId = persoana.Id,
                    DataAngajare = c.DataAngajare,
                    DataIncetare = c.DataIncetare,
                    CuHandicap = DateFaraIstoric(c).InclusFondHandicap,
                    Norme = c.TipContract.Contains("GARZI", StringComparison.Ordinal)
                        ? [new C.NormaContract(DateOnly.MinValue, NormaGarzi(c))]
                        : c.Incadrari.Select(i => new C.NormaContract(i.ValabilDeLa, NormaFondHandicap(i))).ToList(),
                    Suspendari = c.Concedii
                        .Where(x => suspendari.Contains(x.TipConcediuId) && x.DeLa is { } de && x.PanaLa is { } pana && de <= pana)
                        .Select(x => new C.Perioada(x.DeLa!.Value, x.PanaLa!.Value)).ToList(),
                };
            });
        return C.CalculFondHandicap.Calculeaza(_luna, contracte, new CalendarSpital(_d.Calendar),
            new C.ParametriFondHandicap(procent, prag, dinSalariuMinim, salariuMinim));
    }

    /// <summary>
    /// Norma încadrării pentru numărul mediu de angajați: 1 la normă întreagă (și la programul redus pentru condiții de muncă,
    /// care e normă întreagă), altfel orele zilei împărțite la orele normei întregi (4 din 8 = 0,5).
    /// </summary>
    private decimal NormaFondHandicap(IncadrareContract inc)
    {
        if (inc.Salariu8Ore)
        {
            return 1;
        }
        var norma = RegimLucru(inc).OreNormaZi;
        return norma <= 0 ? 1 : Math.Clamp(inc.OreRegimLucru / norma, 0, 1);
    }

    /// <summary>
    /// Norma unui contract doar pentru gărzi: timpul lucrat efectiv (orele de gardă ale lunii) față de programul lunii la
    /// normă întreagă (zilele lucrătoare × orele normei), cel mult 1. Fără gărzi în lună nu se numără. Programul vechi îl
    /// număra mereu pe jumătate.
    /// </summary>
    private decimal NormaGarzi(Contract c)
    {
        var sfarsit = _luna.AddMonths(1).AddDays(-1);
        decimal ore = c.Garzi.Where(g => g.Data is { } d && d >= _luna && d <= sfarsit).Sum(g => g.NrOre);
        var calendar = new CalendarSpital(_d.Calendar);
        int zile = new C.Perioada(_luna, sfarsit).ZileLucratoare(calendar);
        decimal oreZi = RegimLucru(Incadrare(c, _luna)).OreNormaZi;
        return zile == 0 || oreZi <= 0 ? 0 : Math.Min(1, ore / (zile * oreZi));
    }

    /// <summary>Contractul cu rezultatul lui, pentru declarația D112 (numele, casa, condițiile, norma întreagă).</summary>
    public C.D112.ContractD112 ContractD112(Contract c, C.IntrareAngajat intrare, C.RezultatCalcul rezultat)
    {
        var persoana = _persoanaContract[c.Marca];
        var inc = Incadrare(c, _luna);
        return new C.D112.ContractD112(intrare, rezultat)
        {
            Nume = persoana.Nume,
            Prenume = persoana.Prenume,
            CasaSanatate = DateFaraIstoric(c).CasaSanatate,
            ConditiiMunca = inc.ConditiiMunca,
            OreNormaIntreaga = RegimLucru(inc).OreNormaZi,
            Certificate = c.CertificateMedicale.Where(x => x.LunaPlata == _luna).Select(x => CertificatD112(c, x)).ToList(),
        };
    }

    /// <summary>
    /// Datele certificatului pentru secțiunea D. Data_CMI e data de început a certificatului inițial, căutat după serie
    /// și număr la aceeași persoană; dacă nu e în program, data scrisă de mână (<see cref="CertificatMedical.DataInceputInitial"/>).
    /// </summary>
    private C.D112.CertificatD112 CertificatD112(Contract c, CertificatMedical x)
    {
        DateOnly? dataInitial = null;
        if (!string.IsNullOrWhiteSpace(x.SerieInitial) || !string.IsNullOrWhiteSpace(x.NumarInitial))
        {
            var ale = _contractePeCnp[_cnpContract[c.Marca]].SelectMany(k => k.CertificateMedicale).ToList();
            dataInitial = ale
                .Where(i => i.Seria.Trim() == x.SerieInitial.Trim() && i.Numar.Trim() == x.NumarInitial.Trim())
                .Select(i => i.DeLa)
                .FirstOrDefault(d => d is not null)
                // Certificatul inițial nu e în program: data scrisă de mână pe unul dintre certificatele în continuarea lui.
                ?? ale.Where(i => i.SerieInitial.Trim() == x.SerieInitial.Trim() && i.NumarInitial.Trim() == x.NumarInitial.Trim())
                    .Select(i => i.DataInceputInitial)
                    .FirstOrDefault(d => d is not null);
        }
        return new C.D112.CertificatD112
        {
            IdCertificat = IdCertificat(x),
            Seria = x.Seria.Trim(),
            Numar = x.Numar.Trim(),
            SerieInitial = x.SerieInitial.Trim(),
            NumarInitial = x.NumarInitial.Trim(),
            DataInceputInitial = dataInitial,
            DataAcordarii = x.DataCertificat,
            DeLa = x.DeLa,
            PanaLa = x.PanaLa,
            CnpCopil = x.CnpCopilCriptat is { } k ? _protectie.Decripteaza(k) : "",
            CodIndemnizatie = x.CodIndemnizatie.Trim(),
            ProgramNational = x.PrescrisPns,
            LocPrescriere = x.LocPrescriere,
            CodUrgenta = x.CodUrgenta.Trim(),
            CodBoalaContagioasa = x.CodBoalaContagioasa.Trim(),
            NrAvizMedicExpert = x.NrAvizMedicExpert.Trim(),
            CodDiagnostic = x.CodDiagnostic.Trim(),
            BazaCalcul = x.BazaCalcul,
            ZileBazaCalcul = x.ZileBazaCalcul,
            ProcentIndemnizatie = x.ProcentIndemnizatie,
        };
    }

    public C.IntrareAngajat Intrare(Contract c)
    {
        var v = ValoriLuna(c) ?? new ValoriLunaContract { Luna = _luna };
        var inc = Incadrare(c, _luna);
        var functie = inc.FunctieId is { } idf ? _functii.GetValueOrDefault(idf) : null;
        var fara = DateFaraIstoric(c);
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
            OreSpeciale = c.OreSpeciale.Select(o => new C.OreSpecialePerioada(o.DeLa, o.PanaLa, o.ZileAbsente, o.ZileNelucrate)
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
            FaraBonuri = fara.FaraBonuri,
            NormaHranaManuala = v.NormaHranaManuala,
            NormaHrana = v.NormaHrana,
            // FoxPro ~3935: „ConformFunctie” = categoria din nomenclatorul de funcții.
            TipAngajatOug63 = inc.TipAngajatOug63 == "ConformFunctie" ? functie?.TipAngajatOug63 ?? inc.TipAngajatOug63 : inc.TipAngajatOug63,
            AreAltContractInUnitate = _contractePeCnp[cnp].Any(x => x.Marca != c.Marca && x.TipContract != "GARZI"),
            FunctieUmf = functie?.Umf == true,
            CampuriFisa = CampuriFisa(c, inc),

            Cnp = cnp,
            TipLocMunca = fara.TipLocMunca,
            PersoaneIntretinere = fara.PersoaneIntretinere,
            CnpCopiiScoala = fara.CnpCopiiScoalaCriptate.Select(x => _protectie.Decripteaza(x)).ToList(),
            SalariuIncadrare = v.SalariuIncadrare,
            SalariuMinimStudiiSuperioare = SalariuMinimStudiiSuperioare(inc, v),
            Pensionar = fara.Pensionar,
            PensionarLimitaVarsta = fara.PensieLimitaVarsta,
            ElevStudentSub26 = fara.ElevStudent && Cnp.DataNasterii(cnp) is { } nastere && nastere.AddYears(26) > _luna,
            ScutitCas = fara.ScutitCas,
            ScutitCass = fara.ScutitCass,
            ScutitImpozit = fara.ScutitImpozit,
            FaraImpozit = fara.FaraImpozit,
            VenitBrutDepasesteMinim = fara.VenitBrutDepasesteMinim,
            Sindicat = new C.SindicatAngajat(fara.MembruSindicat, fara.FormulaSindicat, fara.PlafonSindicat),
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

    /// <summary>
    /// Identificatorul certificatului în motor (și în rezultatul păstrat): numărul din programul vechi la cele importate,
    /// iar la cele introduse în program numărul lor cu minus, ca un certificat nou să nu se confunde niciodată cu unul
    /// importat care are același număr vechi (auditul, D14 / DOC-8).
    /// </summary>
    public static long IdCertificat(CertificatMedical c) => c.IdVechi ?? -c.Id;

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

    /// <summary>
    /// Câmpurile fișei folosite ca bază de calcul în setări și în formulele gărzilor: valorile de referință ale
    /// contractului, plus salariul din martie 2018 al încadrării lunii.
    /// </summary>
    private static Dictionary<string, decimal> CampuriFisa(Contract c, IncadrareContract inc)
    {
        var campuri = c.ValoriReferinta.ToDictionary(x => x.Cod.ToUpperInvariant(), x => x.Valoare);
        campuri[C.ExpresieBaza.SalariuMartie2018] = inc.SalariuMartie2018;
        return campuri;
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

    /// <summary>Formula sindicatului contractului, cum o folosește calculul.</summary>
    public string FormulaSindicat(Contract c) => DateFaraIstoric(c).FormulaSindicat;

    /// <summary>
    /// Datele fără istoric ale contractului în luna de calcul: cele păstrate la închiderea ei, dacă luna e închisă, altfel
    /// cele de acum (auditul, C2).
    /// </summary>
    public DateContractLaInchidere DateFaraIstoric(Contract c) =>
        ValoriLuna(c)?.DateLaInchidere ?? DateDeAcum(c, _persoanaContract[c.Marca], _handicap, _sindicate, _setari);

    /// <summary>
    /// Datele fără istoric de acum, rezolvate pentru luna setărilor date; se păstrează la închiderea lunii.
    /// FoxPro ~9946: formula sindicatului (nomenclator pentru membri, altfel setările spitalului).
    /// </summary>
    public static DateContractLaInchidere DateDeAcum(Contract c, Persoana persoana, IReadOnlyDictionary<long, GradHandicap> handicap,
        IReadOnlyDictionary<long, Sindicat> sindicate, SetariLuna setari)
    {
        var grad = persoana.GradHandicapId is { } h ? handicap.GetValueOrDefault(h) : null;
        var sindicat = c.MembruSindicat && c.SindicatId is { } id ? sindicate.GetValueOrDefault(id) : null;
        return new DateContractLaInchidere
        {
            PersoaneIntretinere = persoana.PersoaneIntretinere.Count(p => p.InIntretinere),
            CnpCopiiScoalaCriptate = persoana.PersoaneIntretinere.Where(p => p.LaScoala).Select(p => p.CnpCriptat).ToList(),
            Pensionar = persoana.Pensionar,
            PensieLimitaVarsta = persoana.Pensionar && persoana.PensieLimitaVarsta,
            ElevStudent = persoana.ElevStudent,
            GradHandicapId = persoana.GradHandicapId,
            ScutitCas = grad?.ScutitCas == true,
            ScutitCass = grad?.ScutitCass == true,
            ScutitImpozit = grad?.ScutitImpozit == true,
            InclusFondHandicap = grad?.InclusFondHandicap == true,
            // Casa goală în fișă = casa spitalului (setarea „Casa de sănătate a spitalului”).
            CasaSanatate = string.IsNullOrWhiteSpace(c.CasaAsigurari) ? setari.Text(SetariSpital.CasaSanatateSpital).Trim() : c.CasaAsigurari.Trim(),
            TipLocMunca = c.TipLocMunca,
            MembruSindicat = c.MembruSindicat,
            SindicatId = c.MembruSindicat ? c.SindicatId : null,
            FormulaSindicat = sindicat?.Formula
                ?? setari.Text(c.MembruSindicat ? SetariSpital.FormulaSindicatMembri : SetariSpital.FormulaSindicatNemembri).ToUpperInvariant(),
            PlafonSindicat = sindicat?.Plafon ?? 0,
            SursaFinantare = c.SursaFinantare,
            FaraImpozit = c.FaraImpozit,
            VenitBrutDepasesteMinim = c.VenitBrutDepasesteMinim,
            FaraBonuri = c.FaraBonuri,
        };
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
        DiferentaUnitate = c.DiferentaLunaAnterioaraUnitate,
        DiferentaAsigurari = c.DiferentaLunaAnterioaraAsigurari,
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
        : throw new ParametruLegalLipsaException(cod, _luna);

    /// <summary>
    /// Un parametru legal adăugat după ce spitalele existau (auditul, I15: valori care erau scrise în cod). Până îl aduce
    /// trimiterea parametrilor centrali, se folosește valoarea de azi, aceeași pe care o folosea și programul vechi.
    /// </summary>
    private decimal ParametruSau(string cod, decimal valoareDeAzi) => _parametri.TryGetValue(cod, out var v) ? v : valoareDeAzi;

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
        OreSuplimentare = new C.ProcenteOreSuplimentare(
            ParametruSau(CoduriParametri.OreSuplimentareProcent150, 175),
            ParametruSau(CoduriParametri.OreSuplimentareProcent200, 200),
            ParametruSau(CoduriParametri.OreSuplimentareProcent300, 250)),
        SalariuMediu = Parametru(CoduriParametri.SalariuMediu),
        PlafonariSporuri = _d.PlafonariSporuri
            .Select(p => new C.PlafonareSpor(p.SporId, p.ValabilDeLa, p.ValabilPanaLa, p.SumaBruta)).ToList(),
        ConfigurareConcediiMedicale = _d.TranseConcediuMedical
            .Select(t => new C.TransaConcediuMedical(t.TipConcediuMedicalId, t.ZiDeLa, t.ZiPanaLa, t.TipZile, t.PlatitDe)).ToList(),
        TipuriConcediiMedicale = _d.TipuriConcediuMedical.ToDictionary(t => t.Id, t => new C.TipConcediuMedical(t.Bass, t.Faambp, t.ScutitNeplataPrimaZi)),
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
            NrSalariiMediiPlafonareCas = _setari.Numar(SetariSpital.NrSalariiMediiPlafonareCas),
            NrSalariiMediiPlafonareCass = _setari.Numar(SetariSpital.NrSalariiMediiPlafonareCass),
            DeducerePersonala = DeducereDinParametri.Regula(_parametri, _luna),
            DeduceriSalariuMinim = DeducereDinParametri.SalariuMinim(_parametri, _luna),
            SalariiMinimeUltimele6Luni = Enumerable.Range(1, 6).Reverse()
                .Select(i => SalariuMinimLa(_luna.AddMonths(-i)) ?? Parametru(CoduriParametri.SalariuMinim)).ToList(),
            ProcentCam = Parametru(CoduriParametri.ProcentCam),
            ProcentCasAngajatorDeosebite = Parametru(CoduriParametri.ProcentCasAngajatorDeosebite),
            ProcentCasAngajatorSpeciale = Parametru(CoduriParametri.ProcentCasAngajatorSpeciale),
        },
        Setari = SetariCalcul(),
    };

    /// <summary>Setările calculului, din setările spitalului (cu numele lor; vezi SetariSpital).</summary>
    private C.SetariCalcul SetariCalcul()
    {
        var s = _setari;
        string? baza(string cod) => s.Text(cod) is { Length: > 0 } t ? t : null;
        var doctoratDeLa = s.Data(SetariSpital.PlafonareDoctoratDeLa);
        var doctoratPanaLa = s.Data(SetariSpital.PlafonareDoctoratPanaLa);
        var doctorat = s.Numar(SetariSpital.PlafonareDoctoratValoare);
        return new C.SetariCalcul
        {
            SporNoapteSiLaCO = s.DaNu(SetariSpital.SporNoapteSiLaCO),
            OreSuplimentareLaSalariuBaza = s.DaNu(SetariSpital.OreSuplimentareLaSalariuBaza),
            BazaOreDuble = baza(SetariSpital.BazaOreDuble) is { } b1 ? new C.ExpresieBaza(b1) : null,
            BazaOreNoapte = baza(SetariSpital.BazaOreNoapte) is { } b2 ? new C.ExpresieBaza(b2) : null,
            BazaOreSuplimentare = baza(SetariSpital.BazaOreSuplimentare) is { } b3 ? new C.ExpresieBaza(b3) : null,
            ProcentOreDuble = s.Numar(SetariSpital.ProcentOreDuble),
            TipSporCovidZile = (int)s.Id(SetariSpital.TipSporCovidZile),
            TipSporCovidGarzi = (int)s.Id(SetariSpital.TipSporCovidGarzi),
            PlafonareDoctorat = doctoratDeLa is { } d && doctoratPanaLa is { } p && doctorat != 0 ? new C.PlafonareDoctorat(d, p, doctorat) : null,
            NeplataZi1DeLa = s.Data(SetariSpital.NeplataZi1DeLa),
            NeplataZi1PanaLa = s.Data(SetariSpital.NeplataZi1PanaLa),
            GarziNeplatite = s.ListaId(SetariSpital.GarziNeplatite),
            GarziNeplatiteSuntOrePenalizare = s.DaNu(SetariSpital.GarziNeplatiteSuntOrePenalizare),
            NormaHranaLunara = s.Numar(SetariSpital.NormaHranaLunara),
            NormaHranaInVenitBrut = s.DaNu(SetariSpital.NormaHranaInVenitBrut),
            NormaHranaInBazaCam = s.DaNu(SetariSpital.NormaHranaInBazaCam),
            Oug63OreLinieGarda = s.Numar(SetariSpital.Oug63OreLinieGarda),
            Oug63AsistentiProportional = s.DaNu(SetariSpital.Oug63AsistentiProportional),
            Oug63GarziDoarPersonalUnitate = s.DaNu(SetariSpital.Oug63GarziDoarPersonalUnitate),
            Oug63ZileCOSuntLucrate = s.DaNu(SetariSpital.Oug63ZileCOSuntLucrate),
            SumeOug63 = new C.SumeOug63
            {
                MediciPrimariSpecialisti1Garda = ParametruSau(CoduriParametri.Oug63MediciPrimariSpecialisti1Garda, 500),
                MediciPrimariSpecialisti2Garzi = ParametruSau(CoduriParametri.Oug63MediciPrimariSpecialisti2Garzi, 1000),
                MediciRezidenti1Garda = ParametruSau(CoduriParametri.Oug63MediciRezidenti1Garda, 250),
                MediciRezidenti2Garzi = ParametruSau(CoduriParametri.Oug63MediciRezidenti2Garzi, 500),
                Biologi2Garzi = ParametruSau(CoduriParametri.Oug63Biologi2Garzi, 500),
                AsistentiTehnicieni = ParametruSau(CoduriParametri.Oug63AsistentiTehnicieni, 500),
                AltPersonalPeZiRepaus = ParametruSau(CoduriParametri.Oug63AltPersonalPeZiRepaus, 100),
                AltPersonalMaxim = ParametruSau(CoduriParametri.Oug63AltPersonalMaxim, 300),
            },
            NormaHranaInContributii = s.DaNu(SetariSpital.NormaHranaInContributii),
            Prima2InBazaSomaj = s.DaNu(SetariSpital.Prima2InBazaSomaj),
            PlafonAnulareNormaHrana = s.Numar(SetariSpital.PlafonAnulareNormaHrana),
            CassPeTichete = s.DaNu(SetariSpital.CassPeTichete),
            ValoareTichet = s.Numar(SetariSpital.ValoareTichet),
            SindicatFaraPrima2 = !s.DaNu(SetariSpital.SindicatSiLaPrima2),
            SmsrDeductibil = s.DaNu(SetariSpital.SmsrDeductibil),
            IdRetinereSmsr = s.Id(SetariSpital.TipRetinereSmsr),
            SmsrAnuleazaSindicat = s.DaNu(SetariSpital.SmsrAnuleazaSindicat),
            FsmaprDeductibil = s.DaNu(SetariSpital.FsmaprDeductibil),
            IdRetinereFsmapr = s.Id(SetariSpital.TipRetinereFsmapr),
            FsmaprAnuleazaSindicat = s.DaNu(SetariSpital.FsmaprAnuleazaSindicat),
            IdRetinereAvans = s.Id(SetariSpital.TipRetinereAvans),
            SumaCardEgalaCuDePlata = s.DaNu(SetariSpital.SumaCardEgalaCuDePlata),
            AvertizareGradatieEronata = s.DaNu(SetariSpital.AvertizareGradatieEronata),
            ValoareBursaRezident = s.Numar(SetariSpital.ValoareBursaRezident),
            PlafonBursaRezident = s.Numar(SetariSpital.PlafonBursaRezident),
        };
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
