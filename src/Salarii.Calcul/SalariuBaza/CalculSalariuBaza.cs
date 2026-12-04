namespace Salarii.Calcul.SalariuBaza;

/// <summary>
/// Primii pași din calculul lunar: sub-perioade, zile lucrate, indemnizația de conducere, salariul de merit,
/// salariul de bază și sporul de vechime.
/// Sursa: legacy/forms/fispers.scx.txt, <c>creare_cursor</c> (~293) și <c>btnCalculPag.Click</c> (~8542–9153).
/// Comentariile „FoxPro ~N” trimit la linia din fișierul vechi.
/// </summary>
public static class CalculSalariuBaza
{
    public static RezultatSalariuBaza Calculeaza(IntrareSalariuBaza intrare, DateOnly luna, ICalendarLucru calendar,
        IReadOnlyList<TransaVechime> grilaVechime)
    {
        var lunaCalcul = Perioada.Luna(luna);
        int zileLunaL = lunaCalcul.ZileLucratoare(calendar);
        if (zileLunaL == 0)
        {
            throw new InvalidOperationException($"Calendarul nu are nicio zi lucrătoare în {luna:MM.yyyy}.");
        }

        var concedii = VerificaSiCompleteazaConcedii(intrare, lunaCalcul, calendar);
        var concediiMedicale = VerificaConcediiMedicale(intrare);
        VerificaSuprapuneri(intrare.Marca, lunaCalcul, concedii, concediiMedicale);

        bool activ = EsteActiv(intrare, lunaCalcul);

        // FoxPro ~8697 creare_cursor: sub-periodele lunii.
        var perioade = CreeazaSubPerioade(intrare, lunaCalcul, calendar);
        bool neangajat = perioade.Count == 0;
        if (neangajat)
        {
            // FoxPro ~8702 și ~8743: un singur rând pe prima zi, salariu 0, ZileLuc = zilele lucrătoare ale lunii.
            perioade.Add(new Lucru(new Perioada(lunaCalcul.DeLa, lunaCalcul.DeLa), 0m, 1, zileLunaL));
            activ = false;
        }

        // FoxPro ~8753: salariul tarifar proporțional.
        decimal salariuTarifar = Rotunjire.LaLeu(perioade.Sum(p => p.SalariuTarifar / zileLunaL * p.ZileLuc));

        AdaugaAbsenteDinOreSpeciale(intrare, lunaCalcul, perioade, zileLunaL);
        AdaugaZileConcediu(concedii, lunaCalcul, perioade, calendar);
        bool cod10 = AdaugaZileConcediuMedical(concediiMedicale, lunaCalcul, perioade, calendar);

        // FoxPro ~8903: zile lucrate.
        bool contractGarzi = intrare.TipContract.Trim() == "GARZI";
        foreach (var p in perioade)
        {
            p.ZileLucrate = contractGarzi ? 0 : p.ZileLuc - (p.ZileConcediu + p.ZileCm + p.Absente);
        }
        decimal zileLucrate = perioade.Sum(p => p.ZileLucrate);

        var sporuri = SporuriBazaInLuna(intrare.SporuriBaza, lunaCalcul);
        CalculeazaIndemnizatieConducere(intrare, perioade, sporuri, zileLunaL, calendar);
        CalculeazaSalariuMerit(perioade, sporuri, zileLunaL, calendar);

        // FoxPro ~9095: salariul de bază pe sub-perioade.
        foreach (var p in perioade)
        {
            decimal tarifarProp = p.SalariuTarifar / zileLunaL * p.ZileLuc;
            p.SalariuBazaRealizabil = Rotunjire.LaLeu(tarifarProp + p.IndCond + p.SalMerit);
            p.SalariuBaza = p.ZileLuc == 0
                ? 0
                : Rotunjire.LaLeu(tarifarProp / p.ZileLuc * p.ZileLucrate)
                  + Rotunjire.LaLeu(p.IndCond / p.ZileLuc * p.ZileLucrate)
                  + Rotunjire.LaLeu(p.SalMerit / p.ZileLuc * p.ZileLucrate);
        }

        // FoxPro ~9127: sporul de vechime.
        decimal procentVechime = ProcentVechime(grilaVechime, intrare.VechimeAni);
        foreach (var p in perioade)
        {
            decimal baza = p.ZileLuc == 0 ? 0 : p.SalariuBazaRealizabil / p.ZileLuc * p.ZileLucrate;
            p.SporVechime = Rotunjire.LaLeu(baza * procentVechime / 100);
        }

        return new RezultatSalariuBaza
        {
            Marca = intrare.Marca,
            Activ = activ,
            Neangajat = neangajat,
            ZileLucratoareLuna = zileLunaL,
            SubPerioade = perioade.Select(p => p.CaRezultat()).ToList(),
            SalariuTarifar = salariuTarifar,
            SalariuTarifarFisa = SalariuTarifarFisa(intrare, lunaCalcul, perioade.Count, neangajat, salariuTarifar),
            ZileLucrate = neangajat ? 0 : zileLucrate, // FoxPro ~10300
            IndemnizatieConducere = perioade.Sum(p => p.IndCond),
            SalariuMerit = perioade.Sum(p => p.SalMerit),
            SalariuBazaRealizabil = perioade.Sum(p => p.SalariuBazaRealizabil),
            SalariuBaza = perioade.Sum(p => p.SalariuBaza),
            ProcentVechime = procentVechime,
            SporVechime = perioade[^1].SporVechime, // ca în FoxPro ~9152: ultima sub-perioadă, nu suma
            AreConcediuMedicalCod10 = cod10,
        };
    }

    /// <summary>
    /// Procentul sporului de vechime: prima tranșă (în ordinea din tabel) cu AniDeLa ≤ ani ≤ AniPanaLa;
    /// dacă anii sunt exact limita de sus, se ia tranșa următoare din tabel (FoxPro ~9130: Locate + Skip).
    /// Fără tranșă găsită, procentul e 0.
    /// </summary>
    public static decimal ProcentVechime(IReadOnlyList<TransaVechime> grila, int ani)
    {
        for (int i = 0; i < grila.Count; i++)
        {
            if (ani >= grila[i].AniDeLa && ani <= grila[i].AniPanaLa)
            {
                if (ani == grila[i].AniPanaLa)
                {
                    return i + 1 < grila.Count ? grila[i + 1].Procent : 0m;
                }
                return grila[i].Procent;
            }
        }
        return 0m;
    }

    /// <summary>
    /// Salariul tarifar scris pe fișă la sfârșitul calculului (FoxPro ~10272–10301). Calculul folosește valoarea
    /// proporțională, dar fișa afișează:
    /// <list type="bullet">
    /// <item>cu o singură sub-perioadă: ultimul salariu tarifar din tabel (ordinea din fișier) început până la
    /// sfârșitul lunii, adică salariul întreg;</item>
    /// <item>neangajat în lună: salariul în vigoare la începutul lunii (0 dacă nu există).</item>
    /// </list>
    /// </summary>
    private static decimal SalariuTarifarFisa(IntrareSalariuBaza a, Perioada luna, int nrSubPerioade, bool neangajat,
        decimal proportional)
    {
        decimal rezultat = proportional;
        if (nrSubPerioade < 2)
        {
            // O dată goală e mai mică decât orice dată, deci DE_LA gol trece de condiție.
            var ultim = a.SalariiTarifare.LastOrDefault(s => (s.DeLa ?? DateOnly.MinValue) <= luna.PanaLa);
            if (ultim is not null)
            {
                rezultat = ultim.Valoare;
            }
        }
        if (neangajat)
        {
            var ordonate = a.SalariiTarifare
                .Select((s, i) => (s, i))
                .OrderBy(x => x.s.DeLa ?? DateOnly.MinValue).ThenBy(x => x.i)
                .Select(x => x.s)
                .ToList();
            rezultat = 0;
            for (int i = 0; i < ordonate.Count; i++)
            {
                var s = ordonate[i];
                // Doar ultimului rând (după DE_LA) i se completează PANA_LA gol cu sfârșitul lunii.
                var panaLa = s.PanaLa ?? (i == ordonate.Count - 1 ? luna.PanaLa : (DateOnly?)null);
                if ((s.DeLa ?? DateOnly.MinValue) <= luna.DeLa && panaLa is { } p && luna.DeLa <= p)
                {
                    rezultat = s.Valoare;
                    break;
                }
            }
        }
        return rezultat;
    }

    // ---------------------------------------------------------------- activ și sub-perioade

    private static bool EsteActiv(IntrareSalariuBaza a, Perioada luna)
    {
        // FoxPro ~8677
        var angajare = a.DataAngajare ?? luna.DeLa;
        var incetare = a.DataIncetare ?? luna.PanaLa;
        if (luna.Contine(angajare) || luna.Contine(incetare))
        {
            return true;
        }
        return !(angajare > luna.PanaLa || incetare < luna.DeLa);
    }

    private static List<Lucru> CreeazaSubPerioade(IntrareSalariuBaza a, Perioada luna, ICalendarLucru calendar)
    {
        // Ordonare după DE_LA (datele goale primele), stabil față de ordinea din tabel.
        var randuri = a.SalariiTarifare
            .Select((s, i) => (s, i))
            .OrderBy(x => x.s.DeLa ?? DateOnly.MinValue).ThenBy(x => x.i)
            .Select(x => x.s)
            .ToList();

        var perioade = new List<(DateOnly DeLa, DateOnly PanaLa, decimal Salariu)>();
        foreach (var s in randuri)
        {
            if (s.DeLa is { } d && d > luna.PanaLa)
            {
                continue;
            }
            var deLa = s.DeLa ?? luna.DeLa;
            var panaLa = s.PanaLa ?? luna.PanaLa;
            if (panaLa < luna.DeLa)
            {
                continue;
            }
            perioade.Add((deLa, panaLa, s.Valoare));
        }
        if (perioade.Count == 0)
        {
            return [];
        }

        // Doar primul rând e tăiat la începutul lunii și doar ultimul la sfârșitul ei (ca în FoxPro ~327–333).
        perioade[0] = perioade[0] with { DeLa = DataExtensii.Max(perioade[0].DeLa, luna.DeLa) };
        perioade[^1] = perioade[^1] with { PanaLa = DataExtensii.Min(perioade[^1].PanaLa, luna.PanaLa) };

        var angajare = a.DataAngajare ?? luna.DeLa.AddDays(-1);
        var incetare = a.DataIncetare ?? luna.PanaLa.AddDays(1);
        var rezultat = new List<Lucru>();
        foreach (var (deLa, panaLa, salariu) in perioade)
        {
            if (incetare < deLa || angajare > panaLa)
            {
                continue;
            }
            var p = new Perioada(DataExtensii.Max(deLa, angajare), DataExtensii.Min(panaLa, incetare));
            int zileCal = Math.Max(p.PanaLa.DayNumber - p.DeLa.DayNumber + 1, 0);
            rezultat.Add(new Lucru(p, salariu, zileCal, p.ZileLucratoare(calendar)));
        }
        return rezultat;
    }

    // ---------------------------------------------------------------- verificări concedii

    private static int AnLuna(DateOnly? d) => d is { } x ? x.Year * 100 + x.Month : 0;

    /// <summary>Filtrul lunii pe concedii (FoxPro ~477, lcFiltru_p).</summary>
    private static bool ConcediuInFiltruLuna(DateOnly? deLa, DateOnly? panaLa, Perioada luna)
    {
        int curenta = AnLuna(luna.DeLa);
        return panaLa is null
            ? AnLuna(deLa) <= curenta
            : curenta >= AnLuna(deLa) && curenta <= AnLuna(panaLa);
    }

    private static List<Concediu> VerificaSiCompleteazaConcedii(IntrareSalariuBaza a, Perioada luna, ICalendarLucru calendar)
    {
        // FoxPro ~8564: concediile din filtrul lunii trebuie să aibă dată de început; cele fără dată de
        // sfârșit o primesc din numărul de zile lucrătoare.
        var rezultat = new List<Concediu>(a.Concedii.Count);
        foreach (var c in a.Concedii)
        {
            if (!ConcediuInFiltruLuna(c.DeLa, c.PanaLa, luna))
            {
                rezultat.Add(c);
                continue;
            }
            if (c.DeLa is not { } deLa)
            {
                throw new DateInvalideException(a.Marca, "concediu fără dată de început.");
            }
            if (c.PanaLa is null && c.NrZileLucratoare <= 0)
            {
                throw new DateInvalideException(a.Marca, "concediu fără perioadă sau cu număr de zile invalid.");
            }
            if (c.PanaLa is null)
            {
                int zileCalendaristice = 0, lucratoare = 0;
                for (var zi = deLa; lucratoare < c.NrZileLucratoare; zi = zi.AddDays(1))
                {
                    zileCalendaristice++;
                    if (calendar.EsteZiLucratoare(zi))
                    {
                        lucratoare++;
                    }
                    if (zileCalendaristice > 3660)
                    {
                        throw new DateInvalideException(a.Marca, "nu pot stabili sfârșitul concediului (calendar fără zile lucrătoare).");
                    }
                }
                rezultat.Add(c with { PanaLa = deLa.AddDays(zileCalendaristice - 1) });
                continue;
            }
            rezultat.Add(c);
        }
        return rezultat;
    }

    private static List<ConcediuMedical> VerificaConcediiMedicale(IntrareSalariuBaza a)
    {
        // FoxPro ~8616
        var rezultat = new List<ConcediuMedical>(a.ConcediiMedicale.Count);
        foreach (var cm in a.ConcediiMedicale)
        {
            if (cm.DeLa is not { } deLa)
            {
                throw new DateInvalideException(a.Marca, "concediu medical fără dată de început.");
            }
            var panaLa = cm.PanaLa;
            if (panaLa is null && cm.NrZile != 0)
            {
                panaLa = deLa.AddDays(cm.NrZile - 1);
            }
            if (panaLa is { } p && p < deLa)
            {
                throw new DateInvalideException(a.Marca, "data de început a concediului medical e după data de sfârșit.");
            }
            rezultat.Add(cm with { PanaLa = panaLa });
        }
        return rezultat;
    }

    private static void VerificaSuprapuneri(long marca, Perioada luna, List<Concediu> concedii, List<ConcediuMedical> cm)
    {
        // FoxPro ~8653: în nicio zi a lunii nu pot fi două concedii (de orice fel).
        foreach (var zi in luna.Zile())
        {
            int n = concedii.Count(c => ConcediuInFiltruLuna(c.DeLa, c.PanaLa, luna) && Acopera(c.DeLa, c.PanaLa, zi))
                  + cm.Count(c => Acopera(c.DeLa, c.PanaLa, zi));
            if (n > 1)
            {
                throw new DateInvalideException(marca, $"în data de {zi:dd.MM.yyyy} există mai multe concedii / concedii medicale.");
            }
        }
    }

    private static bool Acopera(DateOnly? deLa, DateOnly? panaLa, DateOnly zi) =>
        deLa is { } d && panaLa is { } p && zi >= d && zi <= p;

    // ---------------------------------------------------------------- absențe și concedii pe sub-perioade

    private static void AdaugaAbsenteDinOreSpeciale(IntrareSalariuBaza a, Perioada luna, List<Lucru> perioade, int zileLunaL)
    {
        // FoxPro ~8767: pentru fiecare sub-perioadă, primul rând din OreSpeciale cuprins în ea.
        // Prima sub-perioadă începe la începutul lunii, ultima se termină la sfârșitul ei.
        for (int i = 0; i < perioade.Count; i++)
        {
            var deLa = i == 0 ? luna.DeLa : perioade[i].Perioada.DeLa;
            var panaLa = i == perioade.Count - 1 ? luna.PanaLa : perioade[i].Perioada.PanaLa;
            // În FoxPro o dată goală e mai mică decât orice dată: DE_LA gol nu trece, PANA_LA gol trece.
            var os = a.OreSpeciale.FirstOrDefault(o =>
                (o.DeLa ?? DateOnly.MinValue) >= deLa && (o.PanaLa ?? DateOnly.MinValue) <= panaLa);
            if (os is null)
            {
                continue;
            }
            perioade[i].Absente = os.OreAbsente + Math.Min(os.ZileNelucrate, zileLunaL);
        }
    }

    private static void AdaugaZileConcediu(List<Concediu> concedii, Perioada luna, List<Lucru> perioade, ICalendarLucru calendar)
    {
        // FoxPro ~8812: concediile care nu s-au terminat înainte de lună, tăiate la lună.
        foreach (var c in concedii)
        {
            if (c.PanaLa is not { } panaLa || panaLa < luna.DeLa || c.DeLa is not { } deLa)
            {
                continue;
            }
            var p = new Perioada(DataExtensii.Max(deLa, luna.DeLa), DataExtensii.Min(panaLa, luna.PanaLa));
            foreach (var zi in p.Zile().Where(calendar.EsteZiLucratoare))
            {
                var sub = perioade.FirstOrDefault(s => s.Perioada.Contine(zi));
                if (sub is not null)
                {
                    sub.ZileConcediu++;
                }
            }
        }
    }

    private static bool AdaugaZileConcediuMedical(List<ConcediuMedical> cms, Perioada luna, List<Lucru> perioade, ICalendarLucru calendar)
    {
        // FoxPro ~8855
        bool cod10 = false;
        foreach (var cm in cms)
        {
            if (cm.PanaLa is not { } panaLa || panaLa < luna.DeLa || cm.DeLa is not { } deLa)
            {
                continue;
            }
            if (cm.CodIndemnizatie.Trim() == "10")
            {
                cod10 = true;
                continue;
            }
            var p = new Perioada(DataExtensii.Max(deLa, luna.DeLa), DataExtensii.Min(panaLa, luna.PanaLa));
            foreach (var zi in p.Zile().Where(calendar.EsteZiLucratoare))
            {
                var sub = perioade.FirstOrDefault(s => s.Perioada.Contine(zi));
                if (sub is not null)
                {
                    sub.ZileCm++;
                }
            }
        }
        return cod10;
    }

    // ---------------------------------------------------------------- indemnizație de conducere și merit

    private sealed record SporInLuna(SporBaza Spor, Perioada Perioada);

    private static List<SporInLuna> SporuriBazaInLuna(IReadOnlyList<SporBaza> sporuri, Perioada luna)
    {
        // FoxPro ~8954: se elimină sporurile din afara lunii, restul se taie la lună.
        var rezultat = new List<SporInLuna>();
        foreach (var s in sporuri)
        {
            if ((s.PanaLa ?? luna.PanaLa) < luna.DeLa || (s.DeLa ?? luna.DeLa) > luna.PanaLa)
            {
                continue;
            }
            var deLa = s.DeLa is { } d && d >= luna.DeLa ? d : luna.DeLa;
            var panaLa = s.PanaLa is { } p && p <= luna.PanaLa ? p : luna.PanaLa;
            rezultat.Add(new SporInLuna(s, new Perioada(deLa, panaLa)));
        }
        return rezultat;
    }

    private static void CalculeazaIndemnizatieConducere(IntrareSalariuBaza a, List<Lucru> perioade,
        List<SporInLuna> sporuri, int zileLunaL, ICalendarLucru calendar)
    {
        // FoxPro ~8979. Nu se aplică pe contractele de gărzi.
        if (a.TipContract.Contains("GARZI", StringComparison.Ordinal))
        {
            return;
        }
        foreach (var p in perioade)
        {
            decimal peZi = (a.Salariu8Ore ? 1 : 2) * p.SalariuTarifar / zileLunaL;
            decimal total = 0;
            foreach (var s in sporuri.Where(s => s.Spor.Tip == TipSporBaza.IndemnizatieConducere))
            {
                if (s.Perioada.PanaLa < p.Perioada.DeLa || s.Perioada.DeLa > p.Perioada.PanaLa)
                {
                    continue;
                }
                var comun = new Perioada(DataExtensii.Max(s.Perioada.DeLa, p.Perioada.DeLa),
                    DataExtensii.Min(s.Perioada.PanaLa, p.Perioada.PanaLa));
                // Și la „Suma fixa” programul vechi adună procentul (valoarea fixă intră doar în spang.Val_lc).
                total += peZi * s.Spor.Procent / 100 * comun.ZileLucratoare(calendar);
            }
            p.IndCond = Rotunjire.LaLeu(total);
        }
    }

    private static void CalculeazaSalariuMerit(List<Lucru> perioade, List<SporInLuna> sporuri, int zileLunaL,
        ICalendarLucru calendar)
    {
        // FoxPro ~9037
        var merite = sporuri.Where(s => s.Spor.Tip == TipSporBaza.SalariuMerit).ToList();
        decimal valoriFixe = merite.Sum(s => s.Spor.Valoare);
        foreach (var p in perioade)
        {
            decimal baza = p.SalariuTarifar / zileLunaL * p.ZileLuc + p.IndCond;
            int zileCuMerit = 0;
            // Procentul folosit e al sporului găsit în ULTIMA zi lucrătoare a sub-perioadei (după ultimul Locate);
            // dacă în ziua aceea nu e merit, procentul e 0.
            decimal procent = 0;
            foreach (var zi in p.Perioada.Zile().Where(calendar.EsteZiLucratoare))
            {
                var gasit = merite.FirstOrDefault(m => m.Perioada.Contine(zi));
                procent = gasit?.Spor.Procent ?? 0;
                if (gasit is not null)
                {
                    zileCuMerit++;
                }
            }
            decimal proportional = p.ZileLuc == 0 ? 0 : baza * procent / 100 / p.ZileLuc * zileCuMerit;
            // Valorile fixe de merit se adaugă pe fiecare sub-perioadă (ca în programul vechi).
            p.SalMerit = Rotunjire.LaLeu(proportional + valoriFixe);
        }
    }

    // ---------------------------------------------------------------- stare de lucru

    private sealed class Lucru(Perioada perioada, decimal salariuTarifar, int zileCal, int zileLuc)
    {
        public Perioada Perioada { get; } = perioada;
        public decimal SalariuTarifar { get; } = salariuTarifar;
        public int ZileCal { get; } = zileCal;
        public int ZileLuc { get; } = zileLuc;
        public int ZileConcediu { get; set; }
        public int ZileCm { get; set; }
        public decimal Absente { get; set; }
        public decimal ZileLucrate { get; set; }
        public decimal IndCond { get; set; }
        public decimal SalMerit { get; set; }
        public decimal SalariuBazaRealizabil { get; set; }
        public decimal SalariuBaza { get; set; }
        public decimal SporVechime { get; set; }

        public SubPerioada CaRezultat() => new()
        {
            Perioada = Perioada,
            SalariuTarifar = SalariuTarifar,
            ZileCalendaristice = ZileCal,
            ZileLucratoare = ZileLuc,
            ZileConcediu = ZileConcediu,
            ZileConcediuMedical = ZileCm,
            Absente = Absente,
            ZileLucrate = ZileLucrate,
            IndemnizatieConducere = IndCond,
            SalariuMerit = SalMerit,
            SalariuBazaRealizabil = SalariuBazaRealizabil,
            SalariuBaza = SalariuBaza,
            SporVechime = SporVechime,
        };
    }
}
