namespace Salarii.Calcul;

/// <summary>
/// Calculul lunar al unei mărci, în ordinea din programul vechi (legacy/forms/fispers.scx.txt,
/// <c>creare_cursor</c> ~293 și <c>btnCalculPag.Click</c> ~8479). Comentariile „FoxPro ~N” trimit la linia din
/// fișierul vechi. Pașii sunt împărțiți pe fișiere: aici salariul de bază, în <c>CalculSalariu.Sporuri.cs</c>
/// sporurile, în <c>CalculSalariu.OreSiConcedii.cs</c> orele, concediile plătite din salariu și primele, în
/// <c>CalculSalariu.ConcediiMedicale.cs</c> concediile medicale, în <c>CalculSalariu.GarziSiBrut.cs</c> gărzile,
/// OUG 63, norma de hrană și venitul brut, în <c>CalculSalariu.Contributii.cs</c> contribuțiile și impozitul.
/// </summary>
public static partial class CalculSalariu
{
    public static RezultatCalcul Calculeaza(IntrareAngajat intrare, ParametriLuna parametri)
    {
        var s = new Stare(intrare, parametri);
        CalculeazaSalariuBaza(s);
        CalculeazaSporuri(s);
        CalculeazaSporSuplimentar(s);
        CalculeazaOreNoapte(s);
        CalculeazaOreSuplimentare(s);
        CalculeazaOreDuble(s);
        CalculeazaConcediuOdihna(s);
        CalculeazaEvenimente(s);
        CalculeazaZileLibereCopii(s);
        CalculeazaConcediiMedicale(s);
        CalculeazaPrime(s);
        CalculeazaGarzi(s);
        CorecteazaConcediuOdihnaDinIstoric(s);
        CalculeazaOug63(s);
        CalculeazaNormaHrana(s);
        CalculeazaConcediuMedicalCod10(s);
        CalculeazaVenitBrut(s);
        CalculeazaContributiiSiImpozit(s);
        CalculeazaPlata(s);
        return s.Rezultat();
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

    // ---------------------------------------------------------------- pașii 4–13: salariul de bază

    private static void CalculeazaSalariuBaza(Stare s)
    {
        var intrare = s.Intrare;
        var lunaCalcul = s.Luna;
        int zileLunaL = s.ZileLunaL;

        s.Concedii = VerificaSiCompleteazaConcedii(intrare, lunaCalcul, s.Calendar);
        s.ConcediiMedicale = VerificaConcediiMedicale(intrare);
        VerificaSuprapuneri(intrare.Marca, lunaCalcul, s.Concedii, s.ConcediiMedicale);

        s.Activ = EsteActiv(intrare, lunaCalcul);

        // FoxPro ~8697 creare_cursor: sub-periodele lunii.
        s.Perioade = CreeazaSubPerioade(intrare, lunaCalcul, s.Calendar);
        s.Neangajat = s.Perioade.Count == 0;
        if (s.Neangajat)
        {
            // FoxPro ~8702 și ~8743: un singur rând pe prima zi, salariu 0, ZileLuc = zilele lucrătoare ale lunii.
            s.Perioade.Add(new Lucru(new Perioada(lunaCalcul.DeLa, lunaCalcul.DeLa), 0m, 1, zileLunaL));
            s.Activ = false;
        }
        var perioade = s.Perioade;

        // FoxPro ~8753: salariul tarifar proporțional.
        s.SalariuTarifar = Rotunjire.LaLeu(perioade.Sum(p => p.SalariuTarifar / zileLunaL * p.ZileLuc));

        AdaugaOreSpeciale(intrare, s.Setari, lunaCalcul, perioade, zileLunaL);
        AdaugaZileConcediu(s.Concedii, lunaCalcul, perioade, s.Calendar);
        s.Cod10 = AdaugaZileConcediuMedical(s.ConcediiMedicale, lunaCalcul, perioade, s.Calendar);

        // FoxPro ~8903: zile lucrate.
        bool contractGarzi = intrare.TipContract.Trim() == "GARZI";
        foreach (var p in perioade)
        {
            p.ZileLucrate = contractGarzi ? 0 : p.ZileLuc - (p.ZileCO + p.ZileCE + p.ZileCoZLCS + p.ZileFaraPlata + p.ZileCm + p.Absente);
            // Programul vechi dădea doar un mesaj și calcula mai departe cu zile negative (salariu de bază negativ, scăzut din
            // celelalte drepturi); aici angajatul nu se calculează până nu se corectează pontajul sau concediile.
            if (p.ZileLucrate < 0)
            {
                throw new DateInvalideException(intrare.Marca,
                    $"zilele lucrate ies {p.ZileLucrate:0.##}: absențele, concediile și concediile medicale din {p.Perioada.DeLa:dd.MM}–{p.Perioada.PanaLa:dd.MM} "
                    + $"sunt mai multe decât cele {p.ZileLuc:0.##} zile lucrătoare. Corectați pontajul (zilele absente) sau concediile.");
            }
        }

        var sporuri = SporuriBazaInLuna(intrare.SporuriBaza, lunaCalcul);
        CalculeazaIndemnizatieConducere(intrare, perioade, sporuri, zileLunaL, s.Calendar);
        CalculeazaSalariuMerit(perioade, sporuri, zileLunaL, s.Calendar);

        // FoxPro ~9095: salariul de bază pe sub-perioade.
        foreach (var p in perioade)
        {
            decimal tarifarProp = p.SalariuTarifar / zileLunaL * p.ZileLuc;
            p.SalBazaRlz = Rotunjire.LaLeu(tarifarProp + p.IndCond + p.SalMerit);
            p.SalBaza = p.ZileLuc == 0
                ? 0
                : Rotunjire.LaLeu(tarifarProp / p.ZileLuc * p.ZileLucrate)
                  + Rotunjire.LaLeu(p.IndCond / p.ZileLuc * p.ZileLucrate)
                  + Rotunjire.LaLeu(p.SalMerit / p.ZileLuc * p.ZileLucrate);
        }

        // FoxPro ~9127: sporul de vechime.
        s.ProcentVechime = ProcentVechime(s.Parametri.GrilaVechime, intrare.VechimeAni);
        foreach (var p in perioade)
        {
            decimal baza = p.ZileLuc == 0 ? 0 : p.SalBazaRlz / p.ZileLuc * p.ZileLucrate;
            p.SporVechime = Rotunjire.LaLeu(baza * s.ProcentVechime / 100);
        }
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
    private static decimal SalariuTarifarFisa(IntrareAngajat a, Perioada luna, int nrSubPerioade, bool neangajat,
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

    private static bool EsteActiv(IntrareAngajat a, Perioada luna)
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

    private static List<Lucru> CreeazaSubPerioade(IntrareAngajat a, Perioada luna, ICalendarLucru calendar)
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

    private static List<Concediu> VerificaSiCompleteazaConcedii(IntrareAngajat a, Perioada luna, ICalendarLucru calendar)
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

    private static List<ConcediuMedical> VerificaConcediiMedicale(IntrareAngajat a)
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

    // ---------------------------------------------------------------- ore speciale și concedii pe sub-perioade

    private static void AdaugaOreSpeciale(IntrareAngajat a, SetariCalcul setari, Perioada luna, List<Lucru> perioade, int zileLunaL)
    {
        // FoxPro ~8767: pentru fiecare sub-perioadă, primul rând din OreSpeciale cuprins în ea.
        // Prima sub-perioadă începe la începutul lunii, ultima se termină la sfârșitul ei.
        // Un rând care trece peste o schimbare de salariu nu intră în nicio sub-perioadă; programul vechi îl pierdea în tăcere
        // (absențele, orele de noapte, suplimentare ...). Nu se știe în ce parte a lunii au fost, deci angajatul nu se
        // calculează până nu se împarte pontajul (auditul, I5).
        if (perioade.Count > 1)
        {
            foreach (var o in a.OreSpeciale)
            {
                if (o.DeLa is not { } oDeLa || o.PanaLa is not { } oPanaLa || oPanaLa < luna.DeLa || oDeLa > luna.PanaLa)
                {
                    continue;
                }
                var taiata = perioade.Skip(1).FirstOrDefault(p => oDeLa < p.Perioada.DeLa && oPanaLa >= p.Perioada.DeLa);
                if (taiata is not null)
                {
                    throw new DateInvalideException(a.Marca,
                        $"pontajul de pe {oDeLa:dd.MM}–{oPanaLa:dd.MM} cuprinde schimbarea de salariu din {taiata.Perioada.DeLa:dd.MM}; "
                        + $"împărțiți-l în două: până pe {taiata.Perioada.DeLa.AddDays(-1):dd.MM} și de pe {taiata.Perioada.DeLa:dd.MM}.");
                }
            }
        }
        for (int i = 0; i < perioade.Count; i++)
        {
            var deLa = i == 0 ? luna.DeLa : perioade[i].Perioada.DeLa;
            var panaLa = i == perioade.Count - 1 ? luna.PanaLa : perioade[i].Perioada.PanaLa;
            var p = perioade[i];
            // În FoxPro o dată goală e mai mică decât orice dată: DE_LA gol nu trece, PANA_LA gol trece.
            var os = a.OreSpeciale.FirstOrDefault(o =>
                (o.DeLa ?? DateOnly.MinValue) >= deLa && (o.PanaLa ?? DateOnly.MinValue) <= panaLa);
            if (os is not null)
            {
                p.Absente = os.ZileAbsente + Math.Min(os.ZileNelucrate, zileLunaL);
                p.Ore150 = os.Ore150;
                p.Ore200 = os.Ore200;
                p.Ore300 = os.Ore300;
                p.OreNoapte = os.OreNoapte;
                p.OreDuble = os.OreDuble;
                p.ZileRepaos = os.ZileRepaos;
                p.OrePen = os.OrePenalizare;
            }
            if (setari.GarziNeplatiteSuntOrePenalizare)
            {
                // FoxPro ~8792: orele gărzilor neplătite se scad din orele de penalizare (ca acolo).
                p.OrePen -= a.Garzi
                    .Where(g => g.Data >= deLa && g.Data <= panaLa && setari.GarziNeplatite.Contains(g.IdGarda))
                    .Sum(g => g.NrOre);
            }
        }
    }

    private static void AdaugaZileConcediu(List<Concediu> concedii, Perioada luna, List<Lucru> perioade, ICalendarLucru calendar)
    {
        // FoxPro ~8812: concediile care nu s-au terminat înainte de lună, tăiate la lună, pe tipuri.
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
                if (sub is null)
                {
                    continue;
                }
                switch (c.Tip)
                {
                    case TipConcediu.FaraPlata:
                        sub.ZileFaraPlata++;
                        break;
                    case TipConcediu.Odihna:
                        sub.ZileCO++;
                        // Platit gol (concediu fără rând în nomenclator) nu contează ca neplătit.
                        if (c.Platit == false)
                        {
                            sub.ZileCONeplatit++;
                        }
                        break;
                    case TipConcediu.Evenimente:
                        sub.ZileCE++;
                        break;
                    case TipConcediu.ZiLiberCopilScoala:
                        sub.ZileCoZLCS++;
                        break;
                    default:
                        sub.Absente++;
                        break;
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

    private static void CalculeazaIndemnizatieConducere(IntrareAngajat a, List<Lucru> perioade,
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

    /// <summary>Starea calculului unei mărci (în FoxPro: fp + cursorul cFisPers + variabile locale).</summary>
    private sealed class Stare
    {
        public Stare(IntrareAngajat intrare, ParametriLuna parametri)
        {
            Intrare = intrare;
            Parametri = parametri;
            Luna = Perioada.Luna(parametri.Luna);
            ZileLunaL = Luna.ZileLucratoare(parametri.Calendar);
            if (ZileLunaL == 0)
            {
                throw new InvalidOperationException($"Calendarul nu are nicio zi lucrătoare în {parametri.Luna:MM.yyyy}.");
            }
            ContractGarzi = intrare.TipContract.Contains("GARZI", StringComparison.Ordinal);
        }

        public IntrareAngajat Intrare { get; }
        public ParametriLuna Parametri { get; }
        public SetariCalcul Setari => Parametri.Setari;
        public ICalendarLucru Calendar => Parametri.Calendar;
        public Perioada Luna { get; }
        /// <summary>Zile lucrătoare în lună (ZileLunaL).</summary>
        public int ZileLunaL { get; }
        /// <summary><c>"GARZI" $ tipcontractm</c>: contractul conține „GARZI”.</summary>
        public bool ContractGarzi { get; }

        public List<Concediu> Concedii { get; set; } = [];
        public List<ConcediuMedical> ConcediiMedicale { get; set; } = [];
        /// <summary>Câmpurile fișei folosite ca bază de calcul pentru ore sau gărzi, dar fără valoare (0).</summary>
        public SortedSet<string> BazeLipsa { get; } = new(StringComparer.Ordinal);
        public bool Activ { get; set; }
        public bool Neangajat { get; set; }
        public bool Cod10 { get; set; }
        public List<Lucru> Perioade { get; set; } = [];
        public decimal SalariuTarifar { get; set; }
        public decimal ProcentVechime { get; set; }

        // Valori pe fișă (fp) care nu sunt simple sume ale sub-perioadelor.
        public decimal Spor2 { get; set; }
        public decimal SporCFP { get; set; }
        public decimal IndCO { get; set; }
        public decimal SporSuplimentar { get; set; }
        public decimal CoSpNoapte { get; set; }
        public decimal SumaNoapte { get; set; }
        public decimal Ore150 { get; set; }
        public decimal Ore200 { get; set; }
        public decimal Ore300 { get; set; }
        public decimal ValoareOre150 { get; set; }
        public decimal ValoareOre200 { get; set; }
        public decimal ValoareOre300 { get; set; }
        public decimal ValoareOreDuble { get; set; }
        public decimal ValoareZileLibereCopii { get; set; }
        public decimal Prime { get; set; }
        public bool IndCODinIstoric { get; set; }
        public decimal ZileSporuriIntregi { get; set; }
        public decimal SporuriIntregi { get; set; }
        public List<SporCalculat> SporuriCalculate { get; set; } = [];
        /// <summary>Primele din PrimeAng (fără Prima2); intră în venitul brut.</summary>
        public decimal PrimeAngajat { get; set; }
        public List<RandCM> RanduriCM { get; set; } = [];
        public SumeCM CM { get; set; } = new();
        public decimal Garzi { get; set; }
        public List<GardaCalculata> GarziCalculate { get; set; } = [];
        public decimal Oug63Garzi { get; set; }
        public decimal Oug63Asistenti { get; set; }
        public decimal Oug63ZileRepaus { get; set; }
        public decimal NormaHrana { get; set; }
        public decimal OrePenalizare { get; set; }
        public decimal SumaPenalizare { get; set; }
        public decimal VenitBrut1 { get; set; }
        public decimal VenitBrut { get; set; }
        public decimal BazaCam { get; set; }
        /// <summary>Orele gărzilor plătite (OreGardaAngajat), pentru salariul minim proporțional.</summary>
        public decimal OreGarda { get; set; }
        public RezultatContributii Contributii { get; set; } = new();
        public RezultatPlata Plata { get; set; } = new();

        public decimal ZileLucrate => Perioade.Sum(p => p.ZileLucrate);
        public decimal SalariuBazaRealizabil => Perioade.Sum(p => p.SalBazaRlz);
        public decimal SalariuBaza => Perioade.Sum(p => p.SalBaza);
        public int ZileCO => Perioade.Sum(p => p.ZileCO);
        public int ZileCE => Perioade.Sum(p => p.ZileCE);
        public int ZileCoZLCS => Perioade.Sum(p => p.ZileCoZLCS);

        public RezultatCalcul Rezultat() => new()
        {
            Marca = Intrare.Marca,
            Activ = Activ,
            Neangajat = Neangajat,
            ZileLucratoareLuna = ZileLunaL,
            SubPerioade = Perioade.Select(p => p.CaRezultat()).ToList(),
            SalariuTarifar = SalariuTarifar,
            SalariuTarifarFisa = SalariuTarifarFisa(Intrare, Luna, Perioade.Count, Neangajat, SalariuTarifar),
            ZileLucrate = Neangajat ? 0 : ZileLucrate, // FoxPro ~10300
            IndemnizatieConducere = Perioade.Sum(p => p.IndCond),
            SalariuMerit = Perioade.Sum(p => p.SalMerit),
            SalariuBazaRealizabil = SalariuBazaRealizabil,
            SalariuBaza = SalariuBaza,
            ProcentVechime = ProcentVechime,
            // Pe toată luna, cum intră în venitul brut; FoxPro (~9152) scria pe fișă doar ultima sub-perioadă, deci la o schimbare
            // de salariu în lună fișa nu se mai aduna cu brutul (auditul, I20).
            SporVechime = Perioade.Sum(p => p.SporVechime),
            AreConcediuMedicalCod10 = Cod10,

            ZileConcediuOdihna = ZileCO,
            ZileEvenimente = ZileCE,
            ZileLibereCopii = ZileCoZLCS,
            ZileFaraPlata = Perioade.Sum(p => p.ZileFaraPlata),
            ZileConcediuMedical = Perioade.Sum(p => p.ZileCm),
            Absente = Perioade.Sum(p => p.Absente),

            Spor2 = Spor2,
            SporCFP = SporCFP,
            SporSuplimentar = SporSuplimentar,
            OreNoapte = Perioade.Sum(p => p.OreNoapte),
            SumaNoapte = SumaNoapte,
            Ore150 = Ore150,
            Ore200 = Ore200,
            Ore300 = Ore300,
            ValoareOre150 = ValoareOre150,
            ValoareOre200 = ValoareOre200,
            ValoareOre300 = ValoareOre300,
            OreSuplimentare = Perioade.Sum(p => p.OreSuplimentare),
            SumaOreSuplimentare = Perioade.Sum(p => p.SumaOreSuplimentare),
            OreDuble = Perioade.Sum(p => p.OreDuble),
            ValoareOreDuble = ValoareOreDuble,
            ZileRepaos = Perioade.Sum(p => p.ZileRepaos),

            IndemnizatieCO = IndCO,
            IndemnizatieCODinIstoric = IndCODinIstoric,
            ValoareEvenimente = Perioade.Sum(p => p.ValCE),
            ValoareZileLibereCopii = ValoareZileLibereCopii,
            Prime = Prime,
            Premii = Intrare.Premii,
            Diferente = Intrare.Diferente,
            ZileSporuriIntregi = ZileSporuriIntregi,
            SporuriIntregi = SporuriIntregi,
            SporuriCalculate = SporuriCalculate,

            ConcediiMedicale = RanduriCM.Select(r => r.CaRezultat()).ToList(),
            ZileCMUnitate = CM.ZileUnitate,
            ZileCMAsigurari = CM.ZileAsigurari,
            ZileCMAccident = CM.ZileAccident,
            ZileCMPlatite = CM.ZilePlatite,
            CMUnitate = CM.Unitate,
            CMAsigurari = CM.Asigurari,
            CMAccident = CM.Accident,
            ZileCMCod10 = CM.ZileCod10,
            Garzi = Garzi,
            GarziCalculate = GarziCalculate,
            Oug63Garzi = Oug63Garzi,
            Oug63Asistenti = Oug63Asistenti,
            Oug63ZileRepaus = Oug63ZileRepaus,
            NormaHrana = NormaHrana,
            OrePenalizare = OrePenalizare,
            SumaPenalizare = SumaPenalizare,
            VenitBrut1 = VenitBrut1,
            VenitBrut = VenitBrut,
            BazaCam = BazaCam,
            Contributii = Contributii,
            Plata = Plata,
            ImpozitDiferenta = Intrare.ImpozitDiferenta,
            BazeLipsa = [.. BazeLipsa],
        };
    }

    /// <summary>Un rând din cursorul cFisPers: o sub-perioadă, cu valorile ei intermediare.</summary>
    private sealed class Lucru(Perioada perioada, decimal salariuTarifar, int zileCal, int zileLuc)
    {
        public Perioada Perioada { get; } = perioada;
        public decimal SalariuTarifar { get; } = salariuTarifar;
        public int ZileCal { get; } = zileCal;
        public int ZileLuc { get; } = zileLuc;

        public int ZileCO { get; set; }
        public int ZileCONeplatit { get; set; }
        public int ZileCE { get; set; }
        public int ZileCoZLCS { get; set; }
        public int ZileFaraPlata { get; set; }
        public int ZileCm { get; set; }
        public decimal Absente { get; set; }
        public decimal ZileLucrate { get; set; }
        public decimal Ore150 { get; set; }
        public decimal Ore200 { get; set; }
        public decimal Ore300 { get; set; }
        public decimal OreNoapte { get; set; }
        public decimal OreDuble { get; set; }
        public decimal ZileRepaos { get; set; }

        public decimal IndCond { get; set; }
        public decimal SalMerit { get; set; }
        public decimal SalBazaRlz { get; set; }
        public decimal SalBaza { get; set; }
        public decimal SporVechime { get; set; }

        public decimal Spor2 { get; set; }
        public decimal SporCFP { get; set; }
        public decimal IndCO { get; set; }
        public decimal ValCONeplatit { get; set; }
        public decimal ValCE { get; set; }
        public decimal SporSuplimentar { get; set; }
        public decimal SumaNoapte { get; set; }
        public decimal ValOre150 { get; set; }
        public decimal ValOre200 { get; set; }
        public decimal ValOre300 { get; set; }
        public decimal OreSuplimentare { get; set; }
        public decimal SumaOreSuplimentare { get; set; }
        public decimal ValDuble { get; set; }
        public decimal ValCoZLCS { get; set; }
        public decimal Garzi { get; set; }
        public decimal OrePen { get; set; }
        public decimal SumaPen { get; set; }
        public decimal VenitBrut1 { get; set; }
        public decimal VenitBrut { get; set; }

        public SubPerioada CaRezultat() => new()
        {
            Perioada = Perioada,
            SalariuTarifar = SalariuTarifar,
            ZileCalendaristice = ZileCal,
            ZileLucratoare = ZileLuc,
            ZileConcediuOdihna = ZileCO,
            ZileConcediuOdihnaNeplatit = ZileCONeplatit,
            ZileEvenimente = ZileCE,
            ZileLibereCopii = ZileCoZLCS,
            ZileFaraPlata = ZileFaraPlata,
            ZileConcediuMedical = ZileCm,
            Absente = Absente,
            ZileLucrate = ZileLucrate,
            IndemnizatieConducere = IndCond,
            SalariuMerit = SalMerit,
            SalariuBazaRealizabil = SalBazaRlz,
            SalariuBaza = SalBaza,
            SporVechime = SporVechime,
            Spor2 = Spor2,
            SporCFP = SporCFP,
            SporSuplimentar = SporSuplimentar,
            OreNoapte = OreNoapte,
            SumaNoapte = SumaNoapte,
            Ore150 = Ore150,
            Ore200 = Ore200,
            Ore300 = Ore300,
            ValoareOre150 = ValOre150,
            ValoareOre200 = ValOre200,
            ValoareOre300 = ValOre300,
            SumaOreSuplimentare = SumaOreSuplimentare,
            OreDuble = OreDuble,
            ValoareOreDuble = ValDuble,
            IndemnizatieCO = IndCO,
            ValoareCONeplatit = ValCONeplatit,
            ValoareEvenimente = ValCE,
            ValoareZileLibereCopii = ValCoZLCS,
            Garzi = Garzi,
            OrePenalizare = OrePen,
            SumaPenalizare = SumaPen,
            VenitBrut1 = VenitBrut1,
            VenitBrut = VenitBrut,
        };
    }
}
