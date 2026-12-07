using Salarii.Domeniu;

namespace Salarii.Calcul.D112;

public static partial class CalculD112
{
    /// <summary>
    /// Partea angajatorului, din totalurile asiguraților (structura ANAF 07/2026; formula fiecărui câmp e citată).
    /// Sumele de plată se rotunjesc pe totalul spitalului, nu pe fiecare om (CAM, CAS pe condiții de muncă).
    /// </summary>
    public static AngajatorD112 Angajator(IReadOnlyList<AsiguratD112> asigurati, ParametriLuna p)
    {
        var f = p.Fiscal;
        var cuA = asigurati.Where(x => x.A is not null).Select(x => x.A!).ToList();
        var cuB = asigurati.Where(x => x.B is not null).Select(x => x.B!).ToList();
        var b2 = cuB.Where(b => b.B2 is not null).Select(b => b.B2!).ToList();
        var b3 = cuB.Where(b => b.B3 is not null).Select(b => b.B3!).ToList();

        // C3: accidentele de muncă (incapacitate temporară). „C3_total = asigurat(B3_9 + B3_10)”, „C3_suma = asigurat(B3_9)”.
        var accident = new RandAccident
        {
            Cazuri = b3.Sum(x => x.CazuriAccident),
            Zile = b3.Sum(x => x.B3_8),
            SumaTotala = b3.Sum(x => x.B3_9 + x.B3_10),
            SumaBas = b3.Sum(x => x.B3_9),
        };
        AngajatorC3? c3 = accident.Cazuri + accident.SumaTotala > 0 ? new AngajatorC3 { Rd1 = accident } : null;

        // C1: veniturile pe condiții de muncă. „C1_11 = A_13 + B2_5 + A_13S + B2_5S”, „C1_21 = B2_6 + B2_6S”,
        // „C1_31 = B2_7 + B2_7S”; baza CAS a indemnizațiilor (B3_7 + B3_7S) merge la condițiile în care sunt zilele
        // de concediu (B3_1 normale, B3_2 deosebite, B3_3 speciale). La cumul în condiții diferite: speciale, apoi
        // deosebite (ca zilele din B2).
        var (cm1, cm2, cm3) = (CategorieConditiiMunca.Normale, CategorieConditiiMunca.Deosebite, CategorieConditiiMunca.Speciale);
        CategorieConditiiMunca CategorieCm(SectiuneB3 x) => x.B3_3 > 0 ? cm3 : x.B3_2 > 0 ? cm2 : cm1;
        decimal BazaCm(CategorieConditiiMunca cat) => b3.Where(x => CategorieCm(x) == cat).Sum(x => x.B3_7 + x.B3_7S);
        decimal NetaxabilCm(CategorieConditiiMunca cat) => b3.Where(x => CategorieCm(x) == cat).Sum(x => x.B3_7S);
        decimal c111 = cuA.Sum(a => a.A_13 + a.A_13S) + b2.Sum(x => x.B2_5 + x.B2_5S);
        decimal c121 = b2.Sum(x => x.B2_6 + x.B2_6S), c131 = b2.Sum(x => x.B2_7 + x.B2_7S);
        decimal c112 = BazaCm(cm1), c122 = BazaCm(cm2), c132 = BazaCm(cm3);
        // CAS-ul angajatorului: „A_datorat(481) = Round(CacasD × (B2_6 + B3_7))”, „A_datorat(482) = Round(CacasS ×
        // (B2_7 + B3_7))”; „C1_T3 = ROUND[(C1_21 + C1_22 − B2_6S − B3_7S) × CacasD% + (C1_31 + C1_32 − B2_7S − B3_7S) × CacasS%]”.
        decimal bazaDeosebite = c121 + c122 - b2.Sum(x => x.B2_6S) - NetaxabilCm(cm2);
        decimal bazaSpeciale = c131 + c132 - b2.Sum(x => x.B2_7S) - NetaxabilCm(cm3);
        decimal casDeosebite = bazaDeosebite * f.ProcentCasAngajatorDeosebite / 100;
        decimal casSpeciale = bazaSpeciale * f.ProcentCasAngajatorSpeciale / 100;
        AngajatorC1? c1 = c111 + c112 + c121 + c122 + c131 + c132 == 0 ? null : new AngajatorC1
        {
            C1_11 = c111,
            C1_12 = c112,
            C1_21 = c121,
            C1_22 = c122,
            C1_31 = c131,
            C1_32 = c132,
            C1_T3 = Rotunjire.LaLeu(casDeosebite + casSpeciale),
            C1_7 = c3?.C3_suma ?? 0,
        };

        // C4: „C4_baza = asigurat(A_5 + B4_14 + C_29) − C5_baza”, „C4_ct = Round(C4_baza × pCAM)”.
        decimal bazaCam = cuA.Sum(a => a.A_5) + cuB.Sum(b => b.B4.B4_14);
        var c4 = new AngajatorC4 { C4_baza = bazaCam, C4_ct = Rotunjire.LaLeu(bazaCam * f.ProcentCam / 100) };

        // F1: impozitul sediului principal = impozitul reținut tuturor (Timp_E3 = asigurat(E3_15)).
        decimal impozit = asigurati.Sum(x => x.E3.Sum(e => e.E3_15));
        AngajatorF1? f1 = impozit > 0 ? new AngajatorF1 { F1_suma = impozit } : null;

        // A: obligațiile de plată.
        var datorat = new Dictionary<string, decimal>
        {
            // „A_datorat(602) = F1_suma + F2_suma”; deductibil = F1_suma_ded, scutit = F1_suma_scut (0 la spital).
            ["602"] = f1?.F1_suma ?? 0,
            // „A_datorat(412) = (A_14 + B4_8) + B4_20 + C_11 + C_26”.
            ["412"] = cuA.Sum(a => a.A_14) + cuB.Sum(b => b.B4.B4_8 + b.B4.B4_20),
            ["481"] = Rotunjire.LaLeu(casDeosebite),
            ["482"] = Rotunjire.LaLeu(casSpeciale),
            // „A_datorat(432) = A_12 + B4_6 + C_9”.
            ["432"] = cuA.Sum(a => a.A_12) + cuB.Sum(b => b.B4.B4_6),
            // „A_datorat(480) = C4_ct”.
            ["480"] = c4.C4_ct,
            // „A_datorat(458) = A_14D + B4_8D”, „A_datorat(459) = A_12D + B4_6D”: diferența până la salariul minim.
            ["458"] = cuA.Sum(a => a.A_14D) + cuB.Sum(b => b.B4.B4_8D),
            ["459"] = cuA.Sum(a => a.A_12D) + cuB.Sum(b => b.B4.B4_6D),
        };
        var obligatii = NomenclatoareAnaf.ObligatiiPlata
            .Where(o => datorat.GetValueOrDefault(o.Cod) > 0)
            .Select(o => new ObligatieD112 { A_codOblig = o.Cod, A_codBugetar = o.CodBugetar, A_datorat = datorat[o.Cod] })
            .ToList();
        if (obligatii.Count == 0)
        {
            // Secțiunea A are cel puțin un rând.
            var imp = NomenclatoareAnaf.ObligatiiPlata[0];
            obligatii.Add(new ObligatieD112 { A_codOblig = imp.Cod, A_codBugetar = imp.CodBugetar, A_datorat = 0 });
        }

        return new AngajatorD112
        {
            A = obligatii,
            TotalPlata_A = obligatii.Sum(o => o.A_plata),
            DatCAM = f.ProcentCam > 0 ? 1 : 0,
            B = new AngajatorB
            {
                // „baza_AJS = true dacă asigSO = 1 și A_2 = 0” (B1_2 = 0): pensionarii au asigSO = 2.
                B_cnp = asigurati.Count(x => x.AsigSO == 1),
                B_sanatate = asigurati.Count(x => x.AsigCI == 1),
                // „pentru A_14 > 0, B4_8 > 0, B4_20 > 0”.
                B_pensie = asigurati.Count(x => (x.A?.A_14 ?? 0) > 0 || (x.B?.B4.B4_8 ?? 0) + (x.B?.B4.B4_20 ?? 0) > 0),
                B_sal = asigurati.Count(x => x.A is not null || x.B is not null),
                // „B_brutSalarii = (C3_13 − C3_14) + A_11 + B4_5”, pentru asigCI = 1.
                B_brutSalarii = accident.SumaTotala - accident.SumaBas
                    + asigurati.Where(x => x.AsigCI == 1).Sum(x => (x.A?.A_11 ?? 0) + (x.B?.B4.B4_5 ?? 0)),
            },
            C1 = c1,
            C2 = SectiuneC2(asigurati.SelectMany(x => x.D).ToList()),
            C3 = c3,
            C4 = c4,
            F1 = f1,
        };
    }

    /// <summary>
    /// Indemnizațiile de concediu medical pe tipuri, din secțiunea D a asiguraților. Codurile rândului 1 („01, 02, 03,
    /// 04, 05, 51, 06, 12, 13, 14, 16”) și ale celorlalte rânduri sunt cele din structura ANAF.
    /// </summary>
    private static AngajatorC2? SectiuneC2(List<SectiuneD> d)
    {
        if (d.Count == 0)
        {
            return null;
        }
        RandConcediu Rand(Func<SectiuneD, bool> conditie)
        {
            var r = d.Where(conditie).ToList();
            return new RandConcediu
            {
                Cazuri = r.Count,
                Zile = r.Sum(x => x.D_16),
                ZileAngajator = r.Sum(x => x.D_14),
                ZileFnuass = r.Sum(x => x.D_15),
                SumaAngajator = r.Sum(x => x.D_20),
                SumaFnuass = r.Sum(x => x.D_21),
            };
        }
        bool Cod(SectiuneD x, params string[] coduri) => coduri.Contains(x.D_9);
        // Rândul 1.1: „(D_9 = 05 și D_12 = 35 și (D_5 ≤ 02.11.2020 sau D_5 ≥ 24.10.2023)) sau (D_9 = 51 și D_5 ≥ 30.10.2020)”.
        bool Izolare(SectiuneD x) =>
            (x.D_9 == "05" && x.D_12.Trim() == "35" && x.D_5 is { } a && (a <= new DateOnly(2020, 11, 2) || a >= new DateOnly(2023, 10, 24)))
            || (x.D_9 == "51" && x.D_5 is { } b && b >= new DateOnly(2020, 10, 30));
        return new AngajatorC2
        {
            Rd1 = Rand(x => Cod(x, "01", "02", "03", "04", "05", "51", "06", "12", "13", "14", "16")),
            Rd1_1 = Rand(Izolare),
            Rd1_2 = Rand(x => x.D_28 == 55),
            Rd1_3 = Rand(x => x.D_28 == 65),
            Rd1_4 = Rand(x => x.D_28 == 75),
            C2_155 = d.Sum(x => x.D_20a),
            C2_156 = d.Sum(x => x.D_21a),
            Rd2 = Rand(x => Cod(x, "07", "10")),
            Rd2_2 = Rand(x => Cod(x, "07")),
            Rd3 = Rand(x => Cod(x, "08")),
            Rd4 = Rand(x => Cod(x, "09", "91", "92")),
            Rd4_1 = Rand(x => Cod(x, "17")),
            Rd5 = Rand(x => Cod(x, "15")),
        };
    }
}
