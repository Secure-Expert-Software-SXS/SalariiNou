using Salarii.Calcul;
using Salarii.Calcul.D112;

namespace Salarii.Teste.Calcul;

/// <summary>
/// D112 pentru asigurați, pe reguli din structura ANAF (07/2026): cine intră în secțiunea A și ce cifre are, cine merge
/// în secțiunea B și de ce. Septembrie 2026 (22 de zile lucrătoare, luni–vineri), salariul minim 4.000 lei, CAS 25%,
/// CASS 10%.
/// </summary>
public class CalculD112Teste
{
    private sealed class CalendarLuniVineri : ICalendarLucru
    {
        public bool EsteZiLucratoare(DateOnly zi) => zi.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday);
    }

    private static readonly ParametriLuna P = new()
    {
        Luna = new DateOnly(2026, 9, 1),
        Calendar = new CalendarLuniVineri(),
        GrilaVechime = [new TransaVechime(0, 50, 0) { ProcentInclusInSalariu = 0, GradatieId = 1, GradId = 11 }],
        Setari = new SetariCalcul { NormaHranaInVenitBrut = true },
        Fiscal = new ParametriFiscali
        {
            SalariuMinim = 4000,
            SalariuMinimStudiiSuperioare = 4000,
            ProcentCas = 25,
            ProcentCass = 10,
            GrilaImpozit = [new TransaImpozit(0, 999_999_999, 0.10m)],
            DeducerePersonala = LegeTest.Deducere,
        },
    };

    private static ContractD112 Contract(long marca, string cnp = "1850315400010", decimal salariu = 5000, bool pensionar = false,
        bool normaIntreaga = true, decimal orePeZi = 8, DateOnly? angajare = null, int conditii = 0)
    {
        var intrare = new IntrareAngajat
        {
            Marca = marca,
            Cnp = cnp,
            TipContract = "CONTRACT DE MUNCA",
            Salariu8Ore = normaIntreaga,
            OreRegimLucru = orePeZi,
            VechimeAni = 10,
            GradatieId = 1,
            DataAngajare = angajare ?? new DateOnly(2016, 1, 1),
            SalariiTarifare = [new SalariuTarifar(angajare ?? new DateOnly(2016, 1, 1), null, salariu)],
            SalariuIncadrare = salariu,
            Pensionar = pensionar,
            AreCard = true,
        };
        return new ContractD112(intrare, CalculSalariu.Calculeaza(intrare, P))
        {
            Nume = "POPESCU",
            Prenume = "Ion",
            CasaSanatate = "IS",
            ConditiiMunca = conditii,
        };
    }

    [Fact]
    public void Un_salariat_cu_norma_intreaga_toata_luna_e_in_sectiunea_A()
    {
        var c = Contract(1);
        var a = Assert.Single(CalculD112.Asigurati([c], P));
        var x = Assert.IsType<SectiuneA>(a.A);
        var k = c.Rezultat.Contributii;

        Assert.Equal(("IS", 1, 1, 0), (a.CasaSn, a.AsigCI, a.AsigSO, a.AsigScu));
        Assert.Equal((1, "N", 8, 0), (x.A_1, x.A_3, x.A_4, x.A_2));
        // 22 de zile lucrătoare × 8 ore, nimic suspendat.
        Assert.Equal((176, 0, 22), (x.A_6, x.A_7, x.A_8));
        Assert.Equal(5000, x.A_sal1);
        Assert.Equal((k.BazaCas, k.Cas, k.BazaCass, k.Cass), (x.A_13, x.A_14, x.A_11, x.A_12));
        Assert.Equal(Rotunjire.LaLeu(x.A_13 * 0.25m), x.A_14);
        Assert.Equal(Rotunjire.LaLeu(x.A_11 * 0.10m), x.A_12);
        // Peste salariul minim: nimic suportat de spital, nicio sumă netaxabilă.
        Assert.Equal((0m, 0m, 0m, 0m, 0m), (x.A_13P, x.A_11P, x.A_14D, x.A_12D, x.A_13S));
        Assert.Empty(VerificareD112.Verifica(a, P));
    }

    [Fact]
    public void Pensionarul_nu_e_asigurat_la_somaj()
    {
        var a = Assert.Single(CalculD112.Asigurati([Contract(1, pensionar: true)], P));
        Assert.Equal(2, a.AsigSO);
        Assert.Equal((1, 0m), (a.A!.A_2, a.A.A_9));
    }

    [Fact]
    public void La_timp_partial_A_3_are_orele_pe_zi_si_A_4_norma_intreaga()
    {
        var a = Assert.Single(CalculD112.Asigurati([Contract(1, normaIntreaga: false, orePeZi: 4)], P));
        Assert.Equal(("P4", 8, 88, 0), (a.A!.A_3, a.A.A_4, a.A.A_6, a.A.A_7));
        Assert.Empty(VerificareD112.Verifica(a, P));
    }

    [Fact]
    public void Orele_dinainte_de_angajare_nu_sunt_ore_suspendate()
    {
        // Angajat marți, 15 septembrie: 12 zile lucrătoare până la sfârșitul lunii.
        var a = Assert.Single(CalculD112.Asigurati([Contract(1, angajare: new DateOnly(2026, 9, 15))], P));
        Assert.Equal(new DateOnly(2026, 9, 15), a.DataAng);
        Assert.Equal((96, 0, 12), (a.A!.A_6, a.A.A_7, a.A.A_8));
    }

    [Fact]
    public void Doua_contracte_ale_aceleiasi_persoane_sunt_un_singur_asigurat_in_sectiunea_B()
    {
        var c1 = Contract(1);
        var c2 = Contract(2, salariu: 3000, normaIntreaga: false, orePeZi: 4);
        var a = Assert.Single(CalculD112.Asigurati([c2, c1], P));
        Assert.Equal([1L, 2L], a.Marci);
        Assert.Null(a.A);
        Assert.Equal([MotivSectiuneB.MaiMulteContracte], a.MotiveB);

        // B1: câte un rând pe contract, cu orele lui.
        var b = Assert.IsType<SectiuneB>(a.B);
        Assert.Equal([1L, 2L], b.B1.Select(r => r.Marca));
        Assert.Equal((1, "N", 8, 176, 0, 22), (b.B1[0].B1_1, b.B1[0].B1_3, b.B1[0].B1_4, b.B1[0].B1_6, b.B1[0].B1_7, b.B1[0].B1_15));
        Assert.Equal(("P4", 8, 88, 22), (b.B1[1].B1_3, b.B1[1].B1_4, b.B1[1].B1_6, b.B1[1].B1_15));
        Assert.Equal((5000m, 3000m), (b.B1[0].B1_sal1, b.B1[1].B1_sal1));

        // B2 și B4: aceleași 22 de zile nu se numără de două ori; bazele și contribuțiile se adună.
        var b2 = Assert.IsType<SectiuneB2>(b.B2);
        Assert.Equal((22, 0, 0, (int?)null), (b2.B2_2, b2.B2_3, b2.B2_4, b2.B2_1));
        var k = new[] { c1, c2 }.Select(c => c.Rezultat.Contributii).ToList();
        Assert.Equal(k.Sum(x => x.BazaCas), b2.B2_5);
        Assert.Null(b.B3);
        Assert.Equal((22, b2.B2_5, k.Sum(x => x.Cas), k.Sum(x => x.BazaCass), k.Sum(x => x.Cass)),
            (b.B4.B4_1, b.B4.B4_7, b.B4.B4_8, b.B4.B4_5, b.B4.B4_6));
        Assert.Equal(Rotunjire.LaLeu(b.B4.B4_7 * 0.25m), b.B4.B4_8);
        Assert.Equal(b.B1.Sum(r => r.B1_5), b.B4.B4_14);
        Assert.Empty(VerificareD112.Verifica(a, P));
    }

    [Fact]
    public void Conditiile_deosebite_se_declara_in_sectiunea_B()
    {
        var c = Contract(1, conditii: 19);
        var a = Assert.Single(CalculD112.Asigurati([c], P));
        Assert.Null(a.A);
        Assert.Equal([MotivSectiuneB.ConditiiDeosebiteSauSpeciale], a.MotiveB);

        // Zilele și baza CAS merg la condiții deosebite, cu indicativul 19.
        var b2 = Assert.IsType<SectiuneB2>(a.B!.B2);
        Assert.Equal((19, 0, 22, 0), (b2.B2_1, b2.B2_2, b2.B2_3, b2.B2_4));
        Assert.Equal((0m, c.Rezultat.Contributii.BazaCas, 0m), (b2.B2_5, b2.B2_6, b2.B2_7));
        Assert.Empty(VerificareD112.Verifica(a, P));
    }

    [Fact]
    public void Verificarea_ANAF_in_sectiunea_B()
    {
        var a = Assert.Single(CalculD112.Asigurati([Contract(1), Contract(2)], P));
        var b = a.B!;
        var gresit = a with
        {
            B = b with
            {
                B1 = [b.B1[0] with { B1_1 = 26 }, b.B1[1] with { B1_15 = 23 }],
                B4 = b.B4 with { B4_8 = b.B4.B4_8 + 1 },
            },
        };
        var greseli = VerificareD112.Verifica(gresit, P).ToList();
        Assert.Contains(greseli, g => g.StartsWith("Marca 1: tipul de asigurat 26", StringComparison.Ordinal));
        Assert.Contains(greseli, g => g.StartsWith("Marca 2: zilele lucrate (23)", StringComparison.Ordinal));
        Assert.Contains(greseli, g => g.Contains("(B4_8)", StringComparison.Ordinal));
    }

    [Fact]
    public void Persoane_diferite_sunt_asigurati_diferiti_in_ordinea_marcilor()
    {
        var asigurati = CalculD112.Asigurati([Contract(5, cnp: "2900101400049"), Contract(3)], P);
        Assert.Equal([3L, 5L], asigurati.Select(a => a.Marci[0]));
    }

    [Fact]
    public void Verificarea_ANAF_prinde_cifrele_care_nu_se_potrivesc()
    {
        var a = Assert.Single(CalculD112.Asigurati([Contract(1)], P));
        var gresit = a with { CasaSn = "", A = a.A! with { A_14 = a.A.A_14 + 1, A_6 = 200 } };
        var greseli = VerificareD112.Verifica(gresit, P).ToList();
        Assert.Contains(greseli, g => g.Contains("casa de sănătate", StringComparison.Ordinal));
        Assert.Contains(greseli, g => g.Contains("CAS (", StringComparison.Ordinal));
        Assert.Contains(greseli, g => g.Contains("depășesc programul lunii", StringComparison.Ordinal));
        Assert.All(greseli, g => Assert.StartsWith("Marca 1:", g, StringComparison.Ordinal));
    }
}
