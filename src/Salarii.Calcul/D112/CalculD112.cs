namespace Salarii.Calcul.D112;

/// <summary>
/// Cifrele declarației D112 pentru asigurați, după structura ANAF valabilă din 07/2026 (regulile de verificare sunt
/// citate la fiecare câmp). Pornește de la rezultatele calculului lunii; nu recalculează salariile.
/// Asigurații (antetul și secțiunile A, B, D, E) sunt aici; angajatorul, din totalurile lor, în <c>CalculD112.Angajator.cs</c>.
/// </summary>
public static partial class CalculD112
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
        // asigExc = 1: persoana e exceptată de la CAS/CASS la nivelul salariului minim (art. 146 alin. 5^7 CF), cu motivul:
        // 5 venituri din mai multe contracte care împreună ating salariul minim (bifa din fișă), altfel 1 elev sau student
        // sub 26 de ani, 3 persoană cu handicap, 4 pensionar pentru limită de vârstă (exceptați de calcul, sub salariul minim).
        int asigExc = 0, motivExc = 0;
        if (contracte.Any(c => c.Intrare.VenitBrutDepasesteMinim))
        {
            (asigExc, motivExc) = (1, 5);
        }
        else if (contracte.FirstOrDefault(c => c.Rezultat.Contributii.ExceptatBazaMinima) is { } exceptat)
        {
            var i = exceptat.Intrare;
            (asigExc, motivExc) = (1, i.ElevStudentSub26 ? 1 : i.ScutitCas || i.ScutitCass ? 3 : i.PensionarLimitaVarsta ? 4 : 0);
        }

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
        // asigExc = 2 (neexceptat): ANAF îl cere la timp parțial când venitul e sub salariul minim, adică spitalul a plătit
        // diferența până la baza minimă sau contractul a fost suspendat toată luna (regula S9c3.1, verificată cu DUKIntegrator).
        // Peste salariul minim rămâne 0 („nu e cazul”), altfel ANAF cere baza minimă (B2_5P).
        if (asigExc == 0 && contracte.Any(c => !c.Intrare.Salariu8Ore)
            && (suspendat || contracte.Any(c => c.Rezultat.Contributii.BazaCasUnitate > 0 || c.Rezultat.Contributii.BazaCassUnitate > 0)))
        {
            asigExc = 2;
        }

        // Data ieșirii: doar când toate contractele s-au încheiat până la sfârșitul lunii.
        var sfarsituri = contracte.Select(c => c.Intrare.DataIncetare).ToList();
        DateOnly? dataSf = sfarsituri.All(d => d is not null && d <= sfarsitLuna) ? sfarsituri.Max() : null;

        var b = motiveB.Count > 0 ? SectiuneB(contracte, ore, pensionar, asigSO, p) : null;
        var a = motiveB.Count == 0 ? SectiuneA(primul, ore[0], pensionar, asigSO, p) : null;
        var e3 = SectiuneE3(contracte, a, b, p);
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
            MotivExc = motivExc,
            Marci = contracte.Select(c => c.Intrare.Marca).ToList(),
            MotiveB = motiveB,
            A = a,
            B = b,
            D = b is null ? [] : SectiuneD(contracte),
            E3 = e3,
            E1 = SectiuneE1(e3),
            E2 = SectiuneE2(e3),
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
            A_3 = TipContract(c),
            A_4 = OreNorma(c),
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

    /// <summary>„N” = normă întreagă, „P1”–„P7” = timp parțial (orele pe zi).</summary>
    private static string TipContract(ContractD112 c) =>
        c.Intrare.Salariu8Ore ? "N" : $"P{(int)Rotunjire.LaLeu(c.Intrare.OreRegimLucru)}";

    /// <summary>Orele pe zi ale normei întregi a locului de muncă (6, 7 sau 8).</summary>
    private static int OreNorma(ContractD112 c) =>
        c.Intrare.Salariu8Ore ? (int)Rotunjire.LaLeu(c.Intrare.OreRegimLucru) : (int)c.OreNormaIntreaga;

    private static Salarii.Domeniu.CategorieConditiiMunca Categorie(ContractD112 c) =>
        Salarii.Domeniu.NomenclatoareAnaf.Conditii(c.ConditiiMunca)?.Categorie ?? Salarii.Domeniu.CategorieConditiiMunca.Normale;

    /// <summary>
    /// Concediile pentru accident de muncă și boală profesională (codurile 02, 03, 04): se plătesc din FAAMBP, cu primele
    /// 3 zile de angajator (Legea 346/2002), și se declară separat de indemnizațiile de sănătate (OUG 158/2005).
    /// </summary>
    private static bool EsteAccidentDeMunca(RezultatConcediuMedical cm) => CalculSalariu.EsteAccidentDeMunca(cm.CodIndemnizatie);

    private static SectiuneB SectiuneB(List<ContractD112> contracte, List<OreContract> ore, bool pensionar, int asigSO, ParametriLuna p)
    {
        var f = p.Fiscal;
        int nzl = ZileLucratoare(p, p.Luna, p.Luna.AddMonths(1).AddDays(-1));
        var b1 = contracte.Zip(ore).Select(x => new SectiuneB1
        {
            Marca = x.First.Intrare.Marca,
            B1_1 = x.First.Rezultat.Contributii.DeducereSalariuMinim > 0 ? 51 : 1,
            B1_sal1 = x.First.Rezultat.SalariuBazaRealizabil,
            B1_sal2 = x.First.Rezultat.VenitBrut,
            B1_2 = pensionar ? 1 : 0,
            B1_3 = TipContract(x.First),
            B1_4 = OreNorma(x.First),
            B1_5 = x.First.Rezultat.BazaCam,
            B1_6 = x.Second.Lucrate,
            B1_7 = x.Second.Suspendate,
            B1_10 = asigSO == 1 && !pensionar ? x.First.Rezultat.Contributii.BazaSomaj : 0,
            B1_15 = x.Second.Zile,
        }).ToList();

        // B2: zilele lucrate și bazele CAS din salariu, pe condițiile de muncă ale fiecărui contract. Zilele sunt ale
        // persoanei (B4_1 = B2_2 + B2_3 + B2_4 ≤ zilele lucrătoare ale lunii): la cumul, aceleași zile nu se numără de
        // două ori; zilele în condiții speciale au întâietate, apoi cele deosebite.
        var cu = contracte.Zip(ore).ToList();
        int Zile(Salarii.Domeniu.CategorieConditiiMunca cat) =>
            cu.Where(x => Categorie(x.First) == cat).Select(x => x.Second.Zile).DefaultIfEmpty(0).Max();
        decimal Suma(Salarii.Domeniu.CategorieConditiiMunca cat, Func<RezultatContributii, decimal> v) =>
            contracte.Where(c => Categorie(c) == cat).Sum(c => v(c.Rezultat.Contributii));
        // Baza minimă (art. 146 alin. 5^6): baza CAS plus diferența suportată de spital, când există.
        static decimal BazaMinimaCas(RezultatContributii k) => k.BazaCasUnitate > 0 ? k.BazaCas + k.BazaCasUnitate : 0;
        static decimal BazaMinimaCass(RezultatContributii k) => k.BazaCassUnitate > 0 ? k.BazaCass + k.BazaCassUnitate : 0;

        var (normale, deosebite, speciale) = (Salarii.Domeniu.CategorieConditiiMunca.Normale,
            Salarii.Domeniu.CategorieConditiiMunca.Deosebite, Salarii.Domeniu.CategorieConditiiMunca.Speciale);
        int zileSpeciale = Math.Min(Zile(speciale), nzl);
        int zileDeosebite = Math.Min(Zile(deosebite), nzl - zileSpeciale);
        int zileNormale = Math.Min(Zile(normale), nzl - zileSpeciale - zileDeosebite);
        decimal b25 = Suma(normale, k => k.BazaCas), b26 = Suma(deosebite, k => k.BazaCas), b27 = Suma(speciale, k => k.BazaCas);
        decimal s5 = Suma(normale, k => k.DeducereSalariuMinim), s6 = Suma(deosebite, k => k.DeducereSalariuMinim),
            s7 = Suma(speciale, k => k.DeducereSalariuMinim);
        SectiuneB2? b2 = zileNormale + zileDeosebite + zileSpeciale + b25 + b26 + b27 == 0 ? null : new SectiuneB2
        {
            B2_1 = contracte.Select(c => c.ConditiiMunca).FirstOrDefault(cod => cod != 0) is var cod and not 0 ? cod : null,
            B2_2 = zileNormale,
            B2_3 = zileDeosebite,
            B2_4 = zileSpeciale,
            B2_5 = b25,
            B2_6 = b26,
            B2_7 = b27,
            B2_5P = Suma(normale, BazaMinimaCas),
            B2_6P = Suma(deosebite, BazaMinimaCas),
            B2_7P = Suma(speciale, BazaMinimaCas),
            B2_5S = s5,
            B2_5C = s5 > 0 ? b25 + s5 : 0,
            B2_6S = s6,
            B2_6C = s6 > 0 ? b26 + s6 : 0,
            B2_7S = s7,
            B2_7C = s7 > 0 ? b27 + s7 : 0,
        };

        // B3: concediile medicale, din certificatele plătite în lună.
        SectiuneB3? b3 = null;
        if (contracte.Any(c => AreConcediuMedical(c.Rezultat)))
        {
            var certificate = contracte.SelectMany(c => c.Rezultat.ConcediiMedicale.Select(cm => (Contract: c, Cm: cm))).ToList();
            var sanatate = certificate.Where(x => !EsteAccidentDeMunca(x.Cm)).ToList();
            var accident = certificate.Where(x => EsteAccidentDeMunca(x.Cm)).ToList();
            // B3_1–B3_3 = zilele de indemnizație pe condiții de muncă, de sănătate (plătite) și de accident de muncă (ANAF V88:
            // B3_1 + B3_2 + B3_3 = B3_6 + B3_8). Prima zi neplătită nu intră nicăieri: B3_6 = zilele plătite din D (D_16).
            int ZileSanatate(Salarii.Domeniu.CategorieConditiiMunca cat) => sanatate.Where(x => Categorie(x.Contract) == cat)
                .Sum(x => x.Cm.ZileIndemnizatieAngajator + x.Cm.ZileIndemnizatieBuget)
                + contracte.Where(c => Categorie(c) == cat).Sum(c => c.Rezultat.ZileCMAccident);
            decimal b312 = sanatate.Sum(x => x.Cm.SumaIndemnizatieAngajator);
            decimal b313 = sanatate.Sum(x => x.Cm.SumaIndemnizatieBuget);
            decimal b39 = certificate.Sum(x => x.Cm.SumaIndemnizatieFaambp);
            decimal b310 = accident.Sum(x => x.Cm.SumaIndemnizatieAngajator);
            b3 = new SectiuneB3
            {
                B3_1 = ZileSanatate(normale),
                B3_2 = ZileSanatate(deosebite),
                B3_3 = ZileSanatate(speciale),
                B3_4 = certificate.Sum(x => x.Cm.ZileIndemnizatieFaambp),
                B3_6 = sanatate.Sum(x => x.Cm.ZileIndemnizatieAngajator + x.Cm.ZileIndemnizatieBuget),
                B3_7 = b312 + b313,
                // „Din care, diferența de indemnizație ... aferentă lunii anterioare”: suma D_20a + D_21a.
                B3_7D = sanatate.Sum(x => x.Cm.DiferentaUnitate + x.Cm.DiferentaAsigurari),
                B3_8 = contracte.Sum(c => c.Rezultat.ZileCMAccident),
                B3_9 = b39,
                CazuriAccident = accident.Select(x => x.Cm.IdCertificat).Distinct().Count(),
                B3_10 = b310,
                B3_11 = b39 + b310,
                B3_12 = b312,
                B3_13 = b313,
            };
        }

        // B4: totalurile persoanei.
        decimal b47 = b25 + b26 + b27 + (b3?.B3_7 ?? 0);
        decimal b48 = contracte.Sum(c => c.Rezultat.Contributii.Cas);
        decimal b45 = contracte.Sum(c => c.Rezultat.Contributii.BazaCass);
        decimal b46 = contracte.Sum(c => c.Rezultat.Contributii.Cass);
        decimal b47P = (b2?.B2_5P ?? 0) + (b2?.B2_6P ?? 0) + (b2?.B2_7P ?? 0);
        decimal b48P = Rotunjire.LaLeu(b47P * f.ProcentCas / 100);
        decimal b45P = contracte.Sum(c => BazaMinimaCass(c.Rezultat.Contributii));
        decimal b46P = Rotunjire.LaLeu(b45P * f.ProcentCass / 100);
        decimal b47S = s5 + s6 + s7 + (b3?.B3_7S ?? 0);
        var b4 = new SectiuneB4
        {
            B4_1 = zileNormale + zileDeosebite + zileSpeciale,
            B4_3 = b1.Sum(x => x.B1_10),
            B4_5 = b45,
            B4_6 = b46,
            B4_7 = b47,
            B4_8 = b48,
            B4_7P = b47P,
            B4_8P = b48P,
            B4_5P = b45P,
            B4_6P = b46P,
            B4_7S = b47S,
            B4_7C = b47S > 0 ? b47 + b47S : 0,
            // ANAF: „Dacă B4_8P > 0 atunci B4_8D = B4_8P − B4_8 − B4_20” și la fel pentru CASS. La CAS, B4_8 cuprinde și CAS-ul
            // pe concediile medicale, iar B4_8P doar zilele lucrate, deci cu un concediu medical în lună formula dă mai puțin
            // decât plătește spitalul, uneori chiar sub 0. Se declară CAS-ul plătit de spital, din calcul: diferența până la
            // baza minimă pe zilele lucrate, fără concediul medical (art. 146 alin. 5^6 CF: zilele în care contractul a fost
            // activ; nota ANAF din 14.08.2026 cere și zilele de concediu medical: întrebare deschisă, docs/09-d112.md).
            // DUKIntegrator primește această cifră (auditul, D1). Fără concediu medical cele două se potrivesc.
            B4_8D = b48P > 0 ? Math.Max(contracte.Sum(c => c.Rezultat.Contributii.CasUnitate), 0) : 0,
            B4_6D = b46P > 0 ? b46P - b46 : 0,
            B4_14 = b1.Sum(x => x.B1_5),
        };
        return new SectiuneB { B1 = b1, B2 = b2, B3 = b3, B4 = b4 };
    }

    /// <summary>
    /// Secțiunea D: un rând pentru fiecare certificat de boală plătit în lună (fără accidentele de muncă și bolile
    /// profesionale, decontate de casa de pensii). Același certificat pe două contracte ale persoanei e un singur rând:
    /// zilele o dată, sumele și bazele adunate.
    /// </summary>
    private static List<SectiuneD> SectiuneD(List<ContractD112> contracte) =>
        contracte
            .SelectMany(c => c.Rezultat.ConcediiMedicale
                .Where(cm => !EsteAccidentDeMunca(cm))
                .Select(cm => (Rez: cm, Cert: c.Certificate.FirstOrDefault(x => x.IdCertificat == cm.IdCertificat))))
            .Where(x => x.Cert is not null)
            .GroupBy(x => (x.Cert!.Seria.Trim(), x.Cert.Numar.Trim()))
            .Select(g => RandD(g.Select(x => (x.Rez, x.Cert!)).ToList()))
            .OrderBy(d => d.D_6).ThenBy(d => d.D_1, StringComparer.Ordinal).ThenBy(d => d.D_2, StringComparer.Ordinal)
            .ToList();

    private static SectiuneD RandD(List<(RezultatConcediuMedical Rez, CertificatD112 Cert)> parti)
    {
        var c = parti[0].Cert;
        string cod = c.CodIndemnizatie.Trim();
        // Zilele plătite. Prima zi neplătită (OUG 91/2025) nu intră nici la angajator, nici la FNUASS: angajatorul
        // plătește zilele 2–6, iar FNUASS de a doua zi după ele (sau din a 2-a zi, când plătește tot). Zilele de
        // prestații (D_14a, D_15a) sunt aceleași: structura ANAF le limitează la 5 la angajator, cât plătește el.
        int zileAngajator = parti.Max(x => x.Rez.ZileIndemnizatieAngajator);
        int zileFnuass = parti.Max(x => x.Rez.ZileIndemnizatieBuget);
        decimal baza = parti.Sum(x => x.Cert.BazaCalcul);
        int zileBaza = parti.Max(x => x.Cert.ZileBazaCalcul);
        return new SectiuneD
        {
            Data_CMI = c.DataInceputInitial,
            D_1 = c.Seria.Trim(),
            D_2 = c.Numar.Trim(),
            D_3 = c.SerieInitial.Trim(),
            D_4 = c.NumarInitial.Trim(),
            D_5 = c.DataAcordarii,
            D_6 = c.DeLa,
            D_7 = c.PanaLa,
            D_8 = cod is "09" or "91" or "92" ? c.CnpCopil.Trim() : "",
            D_8a = cod == "17" ? c.CnpCopil.Trim() : "",
            D_9 = cod,
            D_9a = c.ProgramNational ? 1 : 0,
            // Calculul a început plata cu a doua zi a certificatului: indemnizația s-a diminuat cu o zi.
            D_9b = parti.Any(x => c.DeLa is { } d && x.Rez.DataStartSume > d) ? 1 : 0,
            D_10 = c.LocPrescriere,
            D_11 = c.CodUrgenta.Trim(),
            D_12 = c.CodBoalaContagioasa.Trim(),
            D_13 = c.NrAvizMedicExpert.Trim(),
            D_14a = zileAngajator,
            D_14 = zileAngajator,
            D_15a = zileFnuass,
            D_15 = zileFnuass,
            D_16a = zileAngajator + zileFnuass,
            D_16 = zileAngajator + zileFnuass,
            D_17 = baza,
            D_18 = zileBaza,
            D_19 = zileBaza > 0 ? Math.Round(baza / zileBaza, 2, MidpointRounding.AwayFromZero) : 0,
            // D_20, D_21 cuprind și diferența pentru luna anterioară de pe certificat (D_20a, D_21a): „D_20(07) = indemniz.(07)
            // + D_20a(07)”.
            D_20 = parti.Sum(x => x.Rez.SumaIndemnizatieAngajator),
            D_20a = parti.Sum(x => x.Rez.DiferentaUnitate),
            D_21 = parti.Sum(x => x.Rez.SumaIndemnizatieBuget),
            D_21a = parti.Sum(x => x.Rez.DiferentaAsigurari),
            D_23 = cod == "15" ? "RM" : c.CodDiagnostic.Trim(),
            D_28 = cod == "01" && c.ProcentIndemnizatie is 55 or 65 or 75 ? c.ProcentIndemnizatie : null,
        };
    }

    /// <summary>Contractele de la funcția de bază (locul de muncă principal) au E3_3 = 1, celelalte 2.</summary>
    private static int FunctieE3(ContractD112 c) => EstePrincipal(c) ? 1 : 2;

    /// <summary>
    /// Secțiunea E3: câte un rând pentru fiecare fel de venit al persoanei (tip de asigurat, funcție de bază sau nu),
    /// cu sumele contractelor adunate. Totul e venit al lunii declarației (E3_4 = „P”), ca în programul vechi.
    /// </summary>
    private static List<SectiuneE3> SectiuneE3(List<ContractD112> contracte, SectiuneA? a, SectiuneB? b, ParametriLuna p)
    {
        string sectiune = a is not null ? "A" : "B";
        int TipAsigurat(ContractD112 c) => a?.A_1 ?? b!.B1.FirstOrDefault(r => r.Marca == c.Intrare.Marca)?.B1_1 ?? 1;
        return contracte
            .Select(c => (Cheie: (Tip: TipAsigurat(c), Functie: FunctieE3(c)), Rand: RandE3(c, p.Fiscal)))
            .GroupBy(x => x.Cheie)
            .OrderBy(g => g.Key.Functie).ThenBy(g => g.Key.Tip)
            .Select(g =>
            {
                var r = g.Select(x => x.Rand).ToList();
                decimal Suma(Func<SectiuneE3, decimal> camp) => r.Sum(camp);
                return new SectiuneE3
                {
                    E3_1 = sectiune,
                    E3_2 = g.Key.Tip,
                    E3_3 = g.Key.Functie,
                    E3_8 = Suma(x => x.E3_8),
                    E3_61 = Suma(x => x.E3_61),
                    E3_60 = Suma(x => x.E3_60),
                    E3_10 = Suma(x => x.E3_10),
                    E3_9 = Suma(x => x.E3_9),
                    E3_23 = Suma(x => x.E3_23),
                    E3_24 = Suma(x => x.E3_24),
                    E3_11 = g.Key.Functie == 1 ? r.Max(x => x.E3_11) : 0,
                    E3_12 = Suma(x => x.E3_12),
                    E3_121 = Suma(x => x.E3_121),
                    E3_122 = Suma(x => x.E3_122),
                    E3_1221 = Suma(x => x.E3_1221),
                    E3_1222 = Suma(x => x.E3_1222),
                    E3_13 = Suma(x => x.E3_13),
                    E3_14 = Suma(x => x.E3_14),
                    E3_15 = Suma(x => x.E3_15),
                    E3_16 = Suma(x => x.E3_16),
                };
            })
            .ToList();
    }

    /// <summary>Venitul și impozitul unui contract, cu tipul și funcția completate la grupare.</summary>
    private static SectiuneE3 RandE3(ContractD112 c, ParametriFiscali fisc)
    {
        var r = c.Rezultat;
        var k = r.Contributii;
        bool scutit = c.Intrare.ScutitImpozit || c.Intrare.FaraImpozit;
        decimal tichete = Rotunjire.LaLeu(k.ValoareBonuri);
        decimal contributii = k.Somaj + k.Cas + k.Cass;
        decimal impozit = k.Impozit + k.ImpozitBonuri + c.Intrare.ImpozitBonuriSuplimentar + k.ImpozitNormaHranaTotal;
        decimal brut = r.VenitBrut + tichete;
        // Persoana scutită: baza impozitului ar fi fost baza dinainte de scutire, fără suma netaxabilă.
        decimal venitScutit = scutit ? Math.Max(k.BazaImpozitInainteDeScutire - k.DeducereSalariuMinim, 0) : 0;
        return new SectiuneE3
        {
            E3_1 = "",
            E3_2 = 0,
            E3_3 = 0,
            E3_8 = brut,
            E3_61 = r.Prime + r.Premii,
            E3_60 = tichete,
            E3_10 = tichete,
            E3_9 = contributii,
            E3_23 = venitScutit,
            E3_24 = Rotunjire.LaLeu(venitScutit * (fisc.GrilaImpozit.FirstOrDefault(t => venitScutit >= t.DeLa && venitScutit <= t.PanaLa)?.Procent ?? 0)),
            E3_11 = c.Intrare.PersoaneIntretinere,
            E3_12 = k.DeducerePersonala,
            E3_121 = k.DeducerePersonala - k.DeducerePersonalaTanar - k.DeducerePersonalaCopii,
            E3_122 = k.DeducerePersonalaTanar + k.DeducerePersonalaCopii,
            E3_1221 = k.DeducerePersonalaTanar,
            E3_1222 = k.DeducerePersonalaCopii,
            E3_13 = k.AlteDeduceri,
            // Baza impozitului pe salariu e fără norma de hrană și fără tichete, care au impozitul lor; în D112 intră toate.
            E3_14 = scutit ? 0 : k.BazaImpozit + r.NormaHrana + tichete,
            E3_15 = impozit,
            E3_16 = Math.Max(brut - contributii - impozit, 0),
        };
    }

    private static SectiuneE1? SectiuneE1(List<SectiuneE3> e3)
    {
        var r = e3.Where(x => x.E3_3 == 1).ToList();
        return r.Count == 0 ? null : new SectiuneE1
        {
            E1_1 = r.Sum(x => x.E3_8),
            E1_2 = r.Sum(x => x.E3_9),
            E1_3 = r.Max(x => x.E3_11),
            E1_4 = r.Sum(x => x.E3_12),
            E1_41 = r.Sum(x => x.E3_121),
            E1_42 = r.Sum(x => x.E3_122),
            E1_421 = r.Sum(x => x.E3_1221),
            E1_422 = r.Sum(x => x.E3_1222),
            E1_5 = r.Sum(x => x.E3_13),
            E1_6 = r.Sum(x => x.E3_14),
            E1_7 = r.Sum(x => x.E3_15),
        };
    }

    private static SectiuneE2? SectiuneE2(List<SectiuneE3> e3)
    {
        var r = e3.Where(x => x.E3_3 == 2).ToList();
        return r.Count == 0 ? null : new SectiuneE2
        {
            E2_1 = r.Sum(x => x.E3_8),
            E2_2 = r.Sum(x => x.E3_9),
            E2_3 = r.Sum(x => x.E3_14),
            E2_4 = r.Sum(x => x.E3_15),
        };
    }
}
