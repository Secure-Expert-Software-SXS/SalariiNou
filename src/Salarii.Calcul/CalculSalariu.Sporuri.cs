namespace Salarii.Calcul;

/// <summary>
/// Pasul 14: sporurile angajatului, altele decât conducerea și meritul.
/// Sursa: fispers.scx.txt, <c>sporuriangajat_calcul</c> (~3167), și proced.prg.txt,
/// <c>GetZileLucrateAngajatPerioada</c> (~4174) și <c>GetZileConcediuAngajatPerioada</c> (~4314).
/// </summary>
public static partial class CalculSalariu
{
    /// <summary>Un rând din cursorul crsSporuriAngajat.</summary>
    private sealed class RandSpor(SporAngajat spor, DateOnly? deLa, DateOnly? panaLa, decimal valoare)
    {
        public SporAngajat Spor { get; } = spor;
        public DateOnly? DeLa { get; set; } = deLa;
        public DateOnly? PanaLa { get; set; } = panaLa;
        public decimal Valoare { get; set; } = valoare;
        /// <summary>Rândurile adăugate la plafonarea doctoratului nu se mai plafonează o dată.</summary>
        public bool Initial { get; init; } = true;
        public decimal Plafon { get; set; }
        public bool Covid { get; set; }

        // Valori scrise în cursor (Gather) la fiecare sub-perioadă.
        public decimal ValoareOra { get; set; }
        public decimal ValLc { get; set; }
        public decimal ValoareSpor { get; set; }
        public decimal NrZileSpor { get; set; }

        public Perioada Perioada => new(DeLa!.Value, PanaLa!.Value);
    }

    private static void CalculeazaSporuri(Stare s)
    {
        var a = s.Intrare;
        var set = s.Setari;
        decimal oreReg = a.OreRegimLucru;
        var randuri = SporuriInLuna(s);

        // FoxPro ~3417: bucla pe sub-perioade, apoi pe sporuri.
        decimal nSuma08 = 0; // în FoxPro nu se resetează când ZileLuc = 0
        foreach (var p in s.Perioade)
        {
            decimal nSuma00 = 0;
            if (p.ZileLuc != 0)
            {
                nSuma00 = p.SalBazaRlz / p.ZileLuc;
                nSuma08 = nSuma00;
            }
            foreach (var r in randuri)
            {
                if (r.DeLa > p.Perioada.PanaLa || r.PanaLa < p.Perioada.DeLa)
                {
                    continue;
                }
                var perioada = new Perioada(DataExtensii.Max(r.DeLa!.Value, p.Perioada.DeLa),
                    DataExtensii.Min(r.PanaLa!.Value, p.Perioada.PanaLa));
                decimal zile = s.Activ ? perioada.ZileLucratoare(s.Calendar) : 0;
                var spor = r.Spor;
                if (spor.EsteLaGarzi && !r.Covid)
                {
                    // FoxPro ~3436: sporul se calculează din gărzile efectuate, cu formula din nomenclatorul de gărzi.
                    throw new NotSupportedException(
                        $"Marca {a.Marca}: sporul cu numărul {spor.SporId} din programul vechi se socotea din gărzile făcute, " +
                        "iar programul nou nu socotește sporurile așa. Scoateți sporul din fișa angajatului (Sporuri) și treceți " +
                        "suma la gărzi sau ca spor în sumă fixă; dacă nu știți cum, anunțați echipa de suport.");
                }

                decimal valoare = r.Valoare, nSuma01, nSuma09;
                if (spor.EsteSumaFixa)
                {
                    if (r.Plafon != 0 && valoare > r.Plafon)
                    {
                        valoare = r.Plafon;
                    }
                    nSuma01 = nSuma09 = spor.Tip == set.TipSporCovidGarzi ? valoare : valoare / s.ZileLunaL;
                }
                else
                {
                    nSuma01 = nSuma00 * spor.Procent / 100;
                    nSuma09 = nSuma08 * spor.Procent / 100;
                    if (r.Covid)
                    {
                        // Sporul Covid se plătește pe orele din spang.NrOre.
                        zile = spor.NrOre;
                        nSuma01 = oreReg == 0 ? 0 : nSuma01 / oreReg;
                        nSuma09 = oreReg == 0 ? 0 : nSuma09 / oreReg;
                    }
                    valoare = Rotunjire.LaLeu(nSuma01 * zile);
                    if (r.Plafon != 0 && valoare > r.Plafon)
                    {
                        valoare = r.Plafon;
                        nSuma01 = zile == 0 ? 0 : valoare / zile;
                    }
                }

                if (!r.Covid)
                {
                    // Zilele lucrate efectiv în perioadă: fără concedii de orice fel și concedii medicale.
                    zile = Math.Max(ZileLucrateAngajat(s, perioada), 0);
                }
                decimal valoareZi = nSuma01;
                r.ValoareOra = oreReg != 0 ? valoareZi / (r.Covid ? 1 : oreReg) : 0;

                int zileCO = ZileConcediuAngajat(s, TipConcediu.Odihna, true, perioada);
                int zileCONeplatit = ZileConcediuAngajat(s, TipConcediu.Odihna, false, perioada);
                int zileCE = ZileConcediuAngajat(s, TipConcediu.Evenimente, null, perioada);

                // Tipurile ≥ 50 se plătesc și în zilele de concediu de odihnă și pentru evenimente.
                if (spor.Tip >= 50)
                {
                    AdaugaSporLaConcedii(p, nSuma09, zileCO, zileCONeplatit, zileCE);
                }
                if (spor.Tip == 12 && !s.ContractGarzi)
                {
                    p.SporCFP += Rotunjire.LaLeu(nSuma01 * p.ZileLucrate);
                    AdaugaSporLaConcedii(p, nSuma09, zileCO, zileCONeplatit, zileCE);
                }
                else
                {
                    p.Spor2 += Rotunjire.LaLeu(nSuma01 * Math.Max(zile, 0));
                }

                // Valoarea sporului în spang.Val_lc și pentru concediul medical cu cod 10.
                decimal valSpor = spor.Tip == set.TipSporCovidGarzi ? Rotunjire.LaLeu(valoare) : Rotunjire.LaLeu(valoareZi * zile);
                if (!s.ContractGarzi)
                {
                    r.ValLc += valSpor;
                    r.NrZileSpor = zile;
                    r.ValoareSpor = valSpor;
                }
                else
                {
                    r.ValLc = 0;
                }
                if (r.Covid)
                {
                    // FoxPro ~3524: expresia citește câmpul vechi NrZileSpor, deci rezultatul e 1 (sau 0 fără ore).
                    r.NrZileSpor = spor.NrOre > 0 && oreReg != 0 ? 1 : 0;
                }
            }
        }

        AnuleazaSporuriEchivalenteCuCovid(s, randuri);

        s.ZileSporuriIntregi = randuri.Sum(r => r.NrZileSpor);
        s.SporuriIntregi = randuri.Sum(r => r.ValoareSpor);
        s.SporuriCalculate = randuri.GroupBy(r => r.Spor.SporId)
            .Select(g => new SporCalculat(g.Key, g.Sum(r => r.ValLc))).Where(x => x.Valoare != 0).ToList();

        // FoxPro ~3590: pe fișă; la contractele de gărzi totul e 0.
        if (!s.ContractGarzi)
        {
            s.IndCO = s.Perioade.Sum(p => p.IndCO);
            s.SporCFP = s.Perioade.Sum(p => p.SporCFP);
            s.Spor2 = s.Perioade.Sum(p => p.Spor2);
        }
    }

    private static void AdaugaSporLaConcedii(Lucru p, decimal peZi, int zileCO, int zileCONeplatit, int zileCE)
    {
        p.IndCO += Rotunjire.LaLeu(peZi * zileCO);
        p.ValCONeplatit += Rotunjire.LaLeu(peZi * zileCONeplatit);
        p.ValCE += Rotunjire.LaLeu(peZi * zileCE);
    }

    /// <summary>
    /// FoxPro ~3532: dacă sporul Covid (pe oră) e mai mare decât sporurile pe care le înlocuiește
    /// (Sporuri_Config „SporAnulatBySporCovid”), acestea se scad pentru orele Covid; altfel sporul Covid
    /// nu se trece în spang (dar rămâne în Spor2, ca în programul vechi).
    /// </summary>
    private static void AnuleazaSporuriEchivalenteCuCovid(Stare s, List<RandSpor> randuri)
    {
        decimal oreCovid = randuri.Where(r => r.Covid).Sum(r => r.Spor.NrOre);
        decimal valoareCovid = randuri.Where(r => r.Covid).Sum(r => r.ValoareOra);
        decimal valoareAnulare = randuri.Where(r => r.Spor.AnulatDeSporCovid).Sum(r => r.ValoareOra);
        if (valoareCovid <= valoareAnulare)
        {
            foreach (var r in randuri.Where(r => r.Covid))
            {
                r.ValLc = 0;
                r.ValoareSpor = 0;
            }
            return;
        }
        foreach (var r in randuri.Where(r => r.Spor.AnulatDeSporCovid))
        {
            decimal anulez = Rotunjire.LaLeu(r.ValoareOra * oreCovid);
            r.ValLc -= anulez;
            r.ValoareSpor = r.ValLc;
            decimal ramas = anulez;
            foreach (var p in s.Perioade)
            {
                if (ramas > 0)
                {
                    decimal bucata = Math.Min(p.Spor2, ramas);
                    // Ca în programul vechi: se scade toată suma pe fiecare sub-perioadă, nu doar bucata.
                    p.Spor2 -= anulez;
                    ramas -= bucata;
                }
            }
        }
    }

    /// <summary>
    /// Sporurile din luna de calcul (crsSporuriAngajat): selecția, plafonarea doctoratului, plafonările pe spor
    /// și tăierea la lună (FoxPro ~3215–3395).
    /// </summary>
    private static List<RandSpor> SporuriInLuna(Stare s)
    {
        var luna = s.Luna;
        var set = s.Setari;
        int curenta = AnLuna(luna.DeLa);
        var randuri = new List<RandSpor>();
        foreach (var sp in s.Intrare.Sporuri)
        {
            if (sp.IntraInSalariulDeBaza || sp.Tip is 4 or 6)
            {
                continue;
            }
            // Filtrul pe lună se face pe an+lună; datele lipsă înseamnă „din luna curentă”.
            if (curenta < AnLuna(sp.DeLa ?? luna.DeLa) || curenta > AnLuna(sp.PanaLa ?? luna.PanaLa))
            {
                continue;
            }
            // Un spor fără dată de început sau de sfârșit (acordat „de la angajare” / „fără sfârșit”) acoperă luna.
            randuri.Add(new RandSpor(sp, sp.DeLa ?? luna.DeLa, sp.PanaLa ?? luna.PanaLa, sp.Valoare)
            {
                Covid = sp.Tip == set.TipSporCovidZile || sp.Tip == set.TipSporCovidGarzi,
            });
        }

        if (set.PlafonareDoctorat is { } pd && pd.Valoare > 0
            && curenta >= AnLuna(pd.DeLa) && curenta <= AnLuna(pd.PanaLa))
        {
            PlafoneazaDoctorat(randuri, pd, luna);
        }

        foreach (var r in randuri)
        {
            r.Plafon = PlafonSpor(s.Parametri.PlafonariSporuri, r.Spor.SporId, curenta);
            // DE_LA gol = începutul lunii. PANA_LA gol: în FoxPro Min(gol, sfârșit) dă gol și sporul nu se mai
            // calculează; aici înseamnă „fără sfârșit” (în date nu există astfel de rânduri).
            r.DeLa = DataExtensii.Max(r.DeLa ?? luna.DeLa, luna.DeLa);
            r.PanaLa = DataExtensii.Min(r.PanaLa ?? luna.PanaLa, luna.PanaLa);
            if (r.Spor.EsteProcent)
            {
                r.Valoare = 0;
            }
        }
        return randuri;
    }

    /// <summary>
    /// Plafonarea sporului de doctorat pe perioada din setările 153–155 (FoxPro ~3260). Rândul se împarte
    /// în bucăți, exact ca în programul vechi (inclusiv limitele „−1” de acolo).
    /// </summary>
    private static void PlafoneazaDoctorat(List<RandSpor> randuri, PlafonareDoctorat pd, Perioada luna)
    {
        var initiale = randuri.Where(r => r.Initial && r.Spor.Abreviere.Trim() == "SpDoctorat").ToList();
        foreach (var r in initiale)
        {
            var deLa = DataExtensii.Max(luna.DeLa, r.DeLa ?? luna.DeLa);
            var panaLa = DataExtensii.Min(luna.PanaLa, r.PanaLa ?? luna.PanaLa);
            decimal valoare = r.Valoare;
            decimal plafonat = Math.Min(valoare, pd.Valoare);
            bool startInauntru = pd.DeLa >= deLa.AddDays(1) && pd.DeLa <= panaLa.AddDays(-1);
            bool sfarsitInauntru = pd.PanaLa >= deLa.AddDays(1) && pd.PanaLa <= panaLa.AddDays(-1);
            if (startInauntru && sfarsitInauntru)
            {
                r.PanaLa = pd.DeLa.AddDays(-1);
                randuri.Add(new RandSpor(r.Spor, pd.DeLa, pd.PanaLa.AddDays(-1), plafonat) { Initial = false, Covid = r.Covid });
                randuri.Add(new RandSpor(r.Spor, pd.PanaLa, panaLa, valoare) { Initial = false, Covid = r.Covid });
            }
            else if (pd.DeLa >= deLa.AddDays(1) && pd.DeLa <= panaLa.AddDays(1))
            {
                r.PanaLa = pd.DeLa.AddDays(-1);
                randuri.Add(new RandSpor(r.Spor, pd.DeLa, panaLa, plafonat) { Initial = false, Covid = r.Covid });
            }
            else if (pd.PanaLa >= deLa.AddDays(1) && pd.PanaLa <= panaLa.AddDays(1))
            {
                r.PanaLa = pd.PanaLa.AddDays(-1);
                r.Valoare = plafonat;
                randuri.Add(new RandSpor(r.Spor, pd.PanaLa, panaLa, valoare) { Initial = false, Covid = r.Covid });
            }
            else
            {
                r.Valoare = plafonat;
            }
        }
    }

    /// <summary>
    /// Cea mai mică sumă plafonată a sporului valabilă în lună (FoxPro ~3335); 0 = fără plafon. Comparația e pe
    /// an+lună; o plafonare fără dată de sfârșit nu se aplică (ca în FoxPro, unde data goală pică testul).
    /// </summary>
    private static decimal PlafonSpor(IReadOnlyList<PlafonareSpor> plafonari, long sporId, int curenta)
    {
        var valabile = plafonari
            .Where(p => p.SporId == sporId && p.SumaBruta != 0 && p.PanaLa is not null
                        && curenta >= AnLuna(p.DeLa) && curenta <= AnLuna(p.PanaLa))
            .Select(p => p.SumaBruta)
            .ToList();
        return valabile.Count == 0 ? 0 : valabile.Min();
    }

    /// <summary>Perioada de angajare tăiată la lună (FoxPro: DataContractM / DataIncetare din FisPers).</summary>
    private static Perioada PerioadaAngajare(Stare s) => new(
        DataExtensii.Max(s.Intrare.DataAngajare ?? s.Luna.DeLa, s.Luna.DeLa),
        DataExtensii.Min(s.Intrare.DataIncetare ?? s.Luna.PanaLa, s.Luna.PanaLa));

    /// <summary>
    /// GetZileLucrateAngajatPerioada: zilele lucrătoare din perioadă în care angajatul are contract și nu e în
    /// niciun concediu (de orice tip) și niciun concediu medical (inclusiv codul 10), din toate lunile.
    /// Rândurile fără dată de sfârșit nu se iau în calcul; cele fără dată de început acoperă tot până la sfârșit.
    /// </summary>
    private static int ZileLucrateAngajat(Stare s, Perioada perioada)
    {
        var angajare = PerioadaAngajare(s);
        var concedii = s.Concedii
            .Where(c => c.PanaLa is { } pl && pl >= perioada.DeLa && (c.DeLa ?? DateOnly.MinValue) <= perioada.PanaLa)
            .Select(c => (DeLa: c.DeLa ?? DateOnly.MinValue, PanaLa: c.PanaLa!.Value))
            .Concat(s.ConcediiMedicale.Select(c => new PerioadaDate(c.DeLa, c.PanaLa))
                .Concat(s.Intrare.AlteConcediiMedicale)
                .Where(c => c.PanaLa is { } pl && pl >= perioada.DeLa && (c.DeLa ?? DateOnly.MinValue) <= perioada.PanaLa)
                .Select(c => (DeLa: c.DeLa ?? DateOnly.MinValue, PanaLa: c.PanaLa!.Value)))
            .ToList();
        int zile = 0;
        foreach (var zi in perioada.Zile())
        {
            if (s.Calendar.EsteZiLucratoare(zi) && angajare.Contine(zi)
                && !concedii.Any(c => zi >= c.DeLa && zi <= c.PanaLa))
            {
                zile++;
            }
        }
        return zile;
    }

    /// <summary>
    /// GetZileConcediuAngajatPerioada: zilele lucrătoare din perioadă, în contract, acoperite de un concediu de
    /// tipul dat. <paramref name="platit"/>: true = doar plătite, false = doar neplătite, null = oricare.
    /// </summary>
    private static int ZileConcediuAngajat(Stare s, TipConcediu tip, bool? platit, Perioada perioada)
    {
        var angajare = PerioadaAngajare(s);
        var concedii = s.Concedii
            .Where(c => c.Tip == tip && (platit is null || c.Platit == platit)
                        && c.PanaLa is { } pl && pl >= perioada.DeLa && (c.DeLa ?? DateOnly.MinValue) <= perioada.PanaLa)
            .ToList();
        if (concedii.Count == 0)
        {
            return 0;
        }
        int zile = 0;
        foreach (var zi in perioada.Zile())
        {
            if (s.Calendar.EsteZiLucratoare(zi) && angajare.Contine(zi)
                && concedii.Any(c => zi >= (c.DeLa ?? DateOnly.MinValue) && zi <= c.PanaLa!.Value))
            {
                zile++;
            }
        }
        return zile;
    }
}
