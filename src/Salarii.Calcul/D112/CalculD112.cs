namespace Salarii.Calcul.D112;

/// <summary>
/// Cifrele declarației D112 pentru asigurați, după structura ANAF valabilă din 07/2026 (regulile de verificare sunt
/// citate la fiecare câmp). Pornește de la rezultatele calculului lunii; nu recalculează salariile.
/// Deocamdată: antetul asiguratului și secțiunea A; secțiunile B, D și E urmează.
/// </summary>
public static class CalculD112
{
    /// <summary>Asigurații lunii, unul pe CNP, în ordinea primei mărci.</summary>
    public static IReadOnlyList<AsiguratD112> Asigurati(IEnumerable<ContractD112> contracte, ParametriLuna p) =>
        contracte
            .Where(c => c.Rezultat.Activ)
            .GroupBy(c => c.Intrare.Cnp)
            .Select(g => Asigurat(g.OrderBy(c => EstePrincipal(c) ? 0 : 1).ThenBy(c => c.Intrare.Marca).ToList(), p))
            .OrderBy(a => a.Marci.Min())
            .ToList();

    private static bool EstePrincipal(ContractD112 c) =>
        c.Intrare.TipLocMunca.Trim().StartsWith('P');

    private static AsiguratD112 Asigurat(List<ContractD112> contracte, ParametriLuna p)
    {
        var primul = contracte[0];
        DateOnly sfarsitLuna = p.Luna.AddMonths(1).AddDays(-1);
        bool pensionar = contracte.Any(c => c.Intrare.Pensionar);
        // asigExc = 1: persoana e exceptată de la CAS/CASS la nivelul salariului minim; la un spital, motivul 5
        // (venituri din mai multe contracte care împreună ating salariul minim, art. 146 alin. 5^7 lit. e).
        int asigExc = contracte.Any(c => c.Intrare.VenitBrutDepasesteMinim) ? 1 : 0;

        var motiveB = new List<MotivSectiuneB>();
        if (contracte.Count > 1)
        {
            motiveB.Add(MotivSectiuneB.MaiMulteContracte);
        }
        // „Secțiunea A nu poate exista concomitent cu secțiunile B și D” (D = certificatele de concediu medical).
        if (contracte.Any(c => AreConcediuMedical(c.Rezultat)))
        {
            motiveB.Add(MotivSectiuneB.ConcediuMedical);
        }
        // Condițiile deosebite sau speciale se declară pe zile în B2 (secțiunea A nu are unde să le arate).
        if (contracte.Any(c => c.ConditiiMunca != 0))
        {
            motiveB.Add(MotivSectiuneB.ConditiiDeosebiteSauSpeciale);
        }

        var ore = contracte.Select(c => Ore(c, p)).ToList();
        bool suspendat = contracte.All(c => FaraActivitate(c.Rezultat));
        if (suspendat)
        {
            motiveB.Add(MotivSectiuneB.SuspendatToataLuna);
        }
        // Șomaj: nu sunt asigurați pensionarii și cei cu contractul suspendat toată luna (ca în programul vechi). Cine are
        // venit fără ore lucrate (ex. doar diferențe pentru lunile trecute) rămâne asigurat; programul vechi îi punea
        // o oră lucrată inventată ca să treacă verificarea, aici nu.
        int asigSO = pensionar || suspendat ? 2 : 1;

        // Data ieșirii: doar când toate contractele s-au încheiat până la sfârșitul lunii.
        var sfarsituri = contracte.Select(c => c.Intrare.DataIncetare).ToList();
        DateOnly? dataSf = sfarsituri.All(d => d is not null && d <= sfarsitLuna) ? sfarsituri.Max() : null;

        return new AsiguratD112
        {
            CnpAsig = primul.Intrare.Cnp,
            NumeAsig = primul.Nume.Trim(),
            PrenAsig = primul.Prenume.Trim(),
            DataAng = contracte.Min(c => c.Intrare.DataAngajare) ?? p.Luna,
            DataSf = dataSf,
            CasaSn = primul.CasaSanatate,
            AsigSO = asigSO,
            AsigScu = contracte.Any(c => c.Intrare.ScutitImpozit || c.Intrare.FaraImpozit) ? 1 : 0,
            AsigExc = asigExc,
            MotivExc = asigExc == 1 ? 5 : 0,
            Marci = contracte.Select(c => c.Intrare.Marca).ToList(),
            MotiveB = motiveB,
            A = motiveB.Count == 0 ? SectiuneA(primul, ore[0], pensionar, asigSO, p) : null,
        };
    }

    private static bool FaraActivitate(RezultatCalcul r) =>
        r.VenitBrut == 0 && r.ZileLucrate + r.ZileConcediuOdihna + r.ZileEvenimente + r.ZileLibereCopii == 0
        && !AreConcediuMedical(r);

    private static bool AreConcediuMedical(RezultatCalcul r) =>
        r.ConcediiMedicale.Count > 0 || r.ZileCMUnitate + r.ZileCMAsigurari + r.ZileCMAccident > 0;

    /// <summary>Zilele și orele unui contract (A_6, A_7, A_8 sau B1_6, B1_7, B1_15).</summary>
    private readonly record struct OreContract(int Zile, int Lucrate, int Suspendate);

    /// <summary>
    /// Zilele lucrate sunt zilele plătite din salariu (muncă, concediu de odihnă, evenimente, zile libere pentru
    /// copii) plus gărzile, în zile de program, cel mult zilele lucrătoare ale lunii (A_8 ≤ NZL). Orele lucrate sunt
    /// zilele cu orele de program plus orele de gardă, cel mult zilele lucrate × orele pe zi. Orele suspendate sunt
    /// orele de program din perioada contractului care nu au fost lucrate (A_6 + A_7 ≤ NZL × ore pe zi).
    /// </summary>
    private static OreContract Ore(ContractD112 c, ParametriLuna p)
    {
        var r = c.Rezultat;
        decimal orePeZi = c.Intrare.OreRegimLucru;
        decimal oreGarda = r.GarziCalculate.Sum(g => g.NrOre);
        decimal zilePlatite = r.ZileLucrate + r.ZileConcediuOdihna + r.ZileEvenimente + r.ZileLibereCopii;
        int zileGarda = orePeZi != 0 ? (int)Rotunjire.LaLeu(oreGarda / orePeZi) : oreGarda > 0 ? 1 : 0;
        int nzl = ZileLucratoare(p, p.Luna, p.Luna.AddMonths(1).AddDays(-1));
        int zile = (int)Math.Min(nzl, zilePlatite + zileGarda);
        int lucrate = (int)Math.Min(Rotunjire.LaLeu(zilePlatite * orePeZi + oreGarda), zile * orePeZi);

        var deLa = c.Intrare.DataAngajare is { } a && a > p.Luna ? a : p.Luna;
        var panaLa = c.Intrare.DataIncetare is { } i && i < p.Luna.AddMonths(1).AddDays(-1) ? i : p.Luna.AddMonths(1).AddDays(-1);
        int orePosibile = (int)(ZileLucratoare(p, deLa, panaLa) * orePeZi);
        return new OreContract(zile, lucrate, Math.Max(0, orePosibile - lucrate));
    }

    private static int ZileLucratoare(ParametriLuna p, DateOnly deLa, DateOnly panaLa)
    {
        int n = 0;
        for (var zi = deLa; zi <= panaLa; zi = zi.AddDays(1))
        {
            if (p.Calendar.EsteZiLucratoare(zi))
            {
                n++;
            }
        }
        return n;
    }

    private static SectiuneA SectiuneA(ContractD112 c, OreContract ore, bool pensionar, int asigSO, ParametriLuna p)
    {
        var r = c.Rezultat;
        var k = r.Contributii;
        var f = p.Fiscal;
        bool normaIntreaga = c.Intrare.Salariu8Ore;
        int orePeZi = (int)Rotunjire.LaLeu(c.Intrare.OreRegimLucru);
        decimal a13 = k.BazaCas + k.BazaCasCm;
        decimal a11 = k.BazaCass;
        decimal sumaNetaxabila = k.DeducereSalariuMinim;

        // P1a / P3a: baza minimă (salariul minim pe zilele lucrate), doar când e mai mare decât baza. Se ia din calculul
        // salariului, unde spitalul a suportat diferența (cei exceptați, asigExc = 1, nu au diferență).
        decimal a13P = k.BazaCasUnitate > 0 ? a13 + k.BazaCasUnitate : 0;
        decimal a11P = k.BazaCassUnitate > 0 ? a11 + k.BazaCassUnitate : 0;
        decimal a14P = Rotunjire.LaLeu(a13P * f.ProcentCas / 100);
        decimal a12P = Rotunjire.LaLeu(a11P * f.ProcentCass / 100);

        return new SectiuneA
        {
            A_1 = sumaNetaxabila > 0 ? 51 : 1,
            // Salariul de bază lunar din contract (pentru luna întreagă, nu doar zilele lucrate).
            A_sal1 = r.SalariuBazaRealizabil,
            A_2 = pensionar ? 1 : 0,
            A_3 = normaIntreaga ? "N" : $"P{orePeZi}",
            A_4 = normaIntreaga ? orePeZi : (int)c.OreNormaIntreaga,
            A_5 = r.BazaCam,
            A_6 = ore.Lucrate,
            A_7 = ore.Suspendate,
            A_8 = ore.Zile,
            // baza_AJS: asigurat la șomaj și nepensionar.
            A_9 = asigSO == 1 && !pensionar ? k.BazaSomaj : 0,
            A_11 = a11,
            A_12 = k.Cass,
            A_13 = a13,
            A_14 = k.Cas,
            A_13P = a13P,
            A_14P = a14P,
            A_11P = a11P,
            A_12P = a12P,
            A_14D = a14P > 0 ? a14P - k.Cas : 0,
            A_12D = a12P > 0 ? a12P - k.Cass : 0,
            A_13S = sumaNetaxabila,
            A_13C = sumaNetaxabila > 0 ? a13 + sumaNetaxabila : 0,
        };
    }
}
