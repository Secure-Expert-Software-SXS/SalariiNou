using System.Xml.Linq;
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
        bool normaIntreaga = true, decimal orePeZi = 8, DateOnly? angajare = null, int conditii = 0, ParametriLuna? p = null)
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
        return new ContractD112(intrare, CalculSalariu.Calculeaza(intrare, p ?? P))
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
        // Peste salariul minim: excepția de la baza minimă „nu e cazul” (asigExc = 0; cu 2, ANAF ar cere baza minimă).
        Assert.Equal(0, a.AsigExc);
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

    // ---------------------------------------------------------------- secțiunea D (certificatele medicale)

    private const long Boala = 2, IngrijireCopil = 3, Accident = 9;

    /// <summary>
    /// Ca P, cu prima zi neplătită (OUG 91/2025) și tipurile de concediu medical: la boală angajatorul plătește primele
    /// 5 zile lucrătoare plătite, apoi FNUASS; îngrijirea copilului o plătește doar FNUASS; accidentul de muncă, FAAMBP.
    /// </summary>
    private static readonly ParametriLuna PCm = P with
    {
        Setari = P.Setari with { NeplataZi1DeLa = new DateOnly(2026, 2, 1), NeplataZi1PanaLa = new DateOnly(2027, 12, 31) },
        Fiscal = P.Fiscal with { SalariiMinimeUltimele6Luni = [4050, 4050, 4050, 4050, 4325, 4325] },
        ConfigurareConcediiMedicale =
        [
            new TransaConcediuMedical(Boala, 0, 4, "Lucratoare", "Societate"),
            new TransaConcediuMedical(Boala, 5, 9999, "Lucratoare", "Asigurari"),
            new TransaConcediuMedical(IngrijireCopil, 0, 9999, "Lucratoare", "Asigurari"),
            new TransaConcediuMedical(Accident, 0, 2, "Lucratoare", "Societate"),
            new TransaConcediuMedical(Accident, 3, 9999, "Lucratoare", "Asigurari"),
        ],
        TipuriConcediiMedicale = new Dictionary<long, TipConcediuMedical>
        {
            [Boala] = new(Bass: true, Faambp: false),
            [IngrijireCopil] = new(Bass: true, Faambp: false),
            [Accident] = new(Bass: false, Faambp: true),
        },
    };

    private static DateOnly Zi(int zi) => new(2026, 9, zi);

    /// <summary>Un certificat cu datele lui de pe hârtie; 100 lei pe zi, baza 18.000 lei pe 125 de zile.</summary>
    private static (ConcediuMedical Cm, CertificatD112 Cert) Certificat(long id, int deLa, int panaLa, string cod, long tip = Boala,
        string motivPrimaZi = "", int loc = 1, string cnpCopil = "")
    {
        var cm = new ConcediuMedical(Zi(deLa), Zi(panaLa), panaLa - deLa + 1, cod)
        {
            IdCertificat = id,
            TipId = tip,
            XDeLa = Zi(deLa),
            IndemnizatieZilnica = 100,
            MotivNeretinereZi1 = motivPrimaZi,
        };
        var cert = new CertificatD112
        {
            IdCertificat = id,
            Seria = "CCMAX",
            Numar = $"{1000 + id}",
            DataAcordarii = Zi(deLa),
            DeLa = Zi(deLa),
            PanaLa = Zi(panaLa),
            CodIndemnizatie = cod,
            LocPrescriere = loc,
            CnpCopil = cnpCopil,
            CodDiagnostic = "123",
            BazaCalcul = 18000,
            ZileBazaCalcul = 125,
            ProcentIndemnizatie = cod == "01" ? 75 : 0,
        };
        return (cm, cert);
    }

    private static ContractD112 ContractCuCertificate(params (ConcediuMedical Cm, CertificatD112 Cert)[] certificate) =>
        ContractCuCertificate(PCm, certificate);

    private static ContractD112 ContractCuCertificate(ParametriLuna p, params (ConcediuMedical Cm, CertificatD112 Cert)[] certificate)
    {
        var intrare = new IntrareAngajat
        {
            Marca = 1,
            Cnp = "1850315400010",
            TipContract = "CONTRACT DE MUNCA",
            Salariu8Ore = true,
            OreRegimLucru = 8,
            VechimeAni = 10,
            GradatieId = 1,
            DataAngajare = new DateOnly(2016, 1, 1),
            SalariiTarifare = [new SalariuTarifar(new DateOnly(2016, 1, 1), null, 5000)],
            SalariuIncadrare = 5000,
            AreCard = true,
            ConcediiMedicale = [.. certificate.Select(c => c.Cm)],
            ConcediiMedicaleDePlata = [.. certificate.Select(c => c.Cm)],
        };
        return new ContractD112(intrare, CalculSalariu.Calculeaza(intrare, p))
        {
            Nume = "POPESCU",
            Prenume = "Ion",
            CasaSanatate = "IS",
            Certificate = [.. certificate.Select(c => c.Cert)],
        };
    }

    [Fact]
    public void Certificatul_de_boala_cu_prima_zi_neplatita_in_sectiunea_D()
    {
        // Joi 10 – miercuri 16 septembrie: 5 zile lucrătoare. Joi nu se plătește (D_9b = 1); vineri 11, luni 14,
        // marți 15 și miercuri 16 sunt primele zile plătite, toate ale angajatorului: 4 × 100 lei.
        var a = Assert.Single(CalculD112.Asigurati([ContractCuCertificate(Certificat(1, 10, 16, "01"))], PCm));
        Assert.Null(a.A);
        var d = Assert.Single(a.D);
        Assert.Equal(("CCMAX", "1001", "01", 1, 1), (d.D_1, d.D_2, d.D_9, d.D_9b, d.D_10));
        Assert.Equal((4, 4, 0, 0, 4, 4), (d.D_14a, d.D_14, d.D_15a, d.D_15, d.D_16a, d.D_16));
        Assert.Equal((400m, 0m), (d.D_20, d.D_21));
        // Baza: 18.000 lei pe 125 de zile = 144 lei pe zi; procentul 75% se declară doar la codul 01.
        Assert.Equal((18000m, 125, 144.00m, (int?)75), (d.D_17, d.D_18, d.D_19, d.D_28));
        Assert.Equal(("123", "", ""), (d.D_23, d.D_8, d.D_3));
        // Aceleași sume ca în B3; ziua neplătită nu intră în zilele de concediu medical (ANAF: B3_6 = D_16, verificat cu
        // DUKIntegrator), nici în zilele pe condiții de muncă (V88: B3_1 + B3_2 + B3_3 = B3_6 + B3_8).
        Assert.Equal((d.D_20, d.D_21), (a.B!.B3!.B3_12, a.B.B3.B3_13));
        Assert.Equal((4, 4), (a.B.B3.B3_6, a.B.B3.B3_1));
        Assert.Empty(VerificareD112.Verifica(a, PCm));
    }

    [Fact]
    public void Ingrijirea_copilului_internat_se_plateste_din_prima_zi_din_FNUASS()
    {
        // Spitalizarea (D_10 = 2) e o excepție de la diminuare: se plătesc toate cele 5 zile, doar din FNUASS.
        var a = Assert.Single(CalculD112.Asigurati(
            [ContractCuCertificate(Certificat(1, 10, 16, "09", IngrijireCopil, motivPrimaZi: "S", loc: 2, cnpCopil: "5200101400015"))], PCm));
        var d = Assert.Single(a.D);
        Assert.Equal((0, "5200101400015", "", (int?)null), (d.D_9b, d.D_8, d.D_8a, d.D_28));
        Assert.Equal((0, 5, 5), (d.D_14, d.D_15, d.D_16));
        Assert.Equal((0m, 500m), (d.D_20, d.D_21));
        Assert.Empty(VerificareD112.Verifica(a, PCm));
    }

    [Fact]
    public void Accidentul_de_munca_nu_se_declara_in_sectiunea_D()
    {
        var a = Assert.Single(CalculD112.Asigurati(
            [ContractCuCertificate(Certificat(1, 1, 4, "01"), Certificat(2, 10, 16, "02", Accident))], PCm));
        Assert.Equal(["1001"], a.D.Select(d => d.D_2));
        Assert.True(a.B!.B3!.B3_8 > 0);
    }

    [Fact]
    public void Verificarea_ANAF_in_sectiunea_D()
    {
        var a = Assert.Single(CalculD112.Asigurati(
            [ContractCuCertificate(Certificat(1, 1, 4, "01"), Certificat(2, 10, 16, "09", IngrijireCopil, cnpCopil: "5200101400015"))], PCm));
        var gresit = a with
        {
            D =
            [
                a.D[0] with { D_9 = "08", D_14a = 6, D_19 = 1, D_3 = "CCMAX", D_4 = "999" },
                a.D[1] with { D_8 = "", D_20 = 10, D_6 = new DateOnly(2026, 8, 31) },
            ],
        };
        var greseli = VerificareD112.Verifica(gresit, PCm).ToList();
        void Are(string text) => Assert.Contains(greseli, g => g.Contains(text, StringComparison.Ordinal));
        Are("CCMAX 1001: prima zi nu se scade (codul 08)");
        Are("cel mult 5 zile (D_14a = 6)");
        Are("(D_19)");
        Are("(Data_CMI)");
        Are("CNP-ul corect al copilului (D_8)");
        Are("doar din FNUASS, nu de angajator (D_20)");
        Are("în luna declarației (D_6, D_7)");
        Are("(B3_12, B3_13)");
        Assert.All(greseli, g => Assert.StartsWith("Marca 1:", g, StringComparison.Ordinal));
    }

    // ---------------------------------------------------------------- secțiunea E (impozitul)

    [Fact]
    public void Impozitul_unui_salariat_cu_un_contract_in_E3_si_E1()
    {
        var c = Contract(1);
        var a = Assert.Single(CalculD112.Asigurati([c], P));
        var k = c.Rezultat.Contributii;
        var e = Assert.Single(a.E3);

        Assert.Equal(("A", 1, 1, "P"), (e.E3_1, e.E3_2, e.E3_3, e.E3_4));
        Assert.Equal(c.Rezultat.VenitBrut, e.E3_8);
        Assert.Equal(k.Somaj + k.Cas + k.Cass, e.E3_9);
        Assert.Equal((k.DeducerePersonala, k.DeducerePersonala, 0m), (e.E3_12, e.E3_121, e.E3_122));
        // Baza impozitului pe salariu e fără norma de hrană (impozitată separat); în D112 intră amândouă.
        Assert.Equal(k.BazaImpozit + c.Rezultat.NormaHrana, e.E3_14);
        Assert.Equal(k.Impozit + k.ImpozitNormaHranaTotal, e.E3_15);
        Assert.Equal(e.E3_8 - e.E3_9 - e.E3_15, e.E3_16);
        Assert.Equal((0m, 0m), (e.E3_23, e.E3_24));

        var e1 = Assert.IsType<SectiuneE1>(a.E1);
        Assert.Equal((e.E3_8, e.E3_9, e.E3_12, e.E3_14, e.E3_15), (e1.E1_1, e1.E1_2, e1.E1_4, e1.E1_6, e1.E1_7));
        Assert.Null(a.E2);
        Assert.Empty(VerificareD112.Verifica(a, P));
    }

    [Fact]
    public void Contractul_din_afara_functiei_de_baza_are_rand_E3_si_E2_fara_deduceri()
    {
        var principal = Contract(1);
        var secundar = Contract(2, salariu: 3000, normaIntreaga: false, orePeZi: 4);
        secundar = secundar with { Intrare = secundar.Intrare with { TipLocMunca = "SECUNDAR" } };
        secundar = secundar with { Rezultat = CalculSalariu.Calculeaza(secundar.Intrare, P) };
        var a = Assert.Single(CalculD112.Asigurati([principal, secundar], P));

        Assert.Equal([1, 2], a.E3.Select(e => e.E3_3));
        Assert.All(a.E3, e => Assert.Equal("B", e.E3_1));
        var e2 = a.E3[1];
        Assert.Equal((0m, 0, 0m), (e2.E3_12, e2.E3_11, e2.E3_13));
        Assert.Equal(secundar.Rezultat.Contributii.BazaImpozit + secundar.Rezultat.NormaHrana, e2.E3_14);
        Assert.Equal((e2.E3_8, e2.E3_14, e2.E3_15), (a.E2!.E2_1, a.E2.E2_3, a.E2.E2_4));
        Assert.Equal(a.E3[0].E3_8, a.E1!.E1_1);
        Assert.Empty(VerificareD112.Verifica(a, P));
    }

    [Fact]
    public void Persoana_cu_handicap_are_venitul_si_impozitul_scutite_in_E3_23_si_E3_24()
    {
        var c = Contract(1);
        var intrare = c.Intrare with { ScutitImpozit = true };
        c = c with { Intrare = intrare, Rezultat = CalculSalariu.Calculeaza(intrare, P) };
        var e = Assert.Single(Assert.Single(CalculD112.Asigurati([c], P)).E3);

        Assert.Equal((0m, 0m), (e.E3_14, e.E3_15));
        Assert.Equal(c.Rezultat.Contributii.BazaImpozitInainteDeScutire, e.E3_23);
        Assert.Equal(Rotunjire.LaLeu(e.E3_23 * 0.10m), e.E3_24);
        Assert.True(e.E3_24 > 0);
    }

    [Fact]
    public void Verificarea_ANAF_in_sectiunea_E()
    {
        var a = Assert.Single(CalculD112.Asigurati([Contract(1)], P));
        var e = a.E3[0];
        var gresit = a with
        {
            E3 = [e with { E3_2 = 51, E3_15 = e.E3_14 + 1 }, e with { E3_3 = 2, E3_12 = 100, E3_121 = 100 }],
            E1 = a.E1! with { E1_7 = 0 },
        };
        var greseli = VerificareD112.Verifica(gresit, P).ToList();
        void Are(string text) => Assert.Contains(greseli, g => g.Contains(text, StringComparison.Ordinal));
        Are("(E3_2)");
        Are("(E3_15)");
        Are("(E3_11–E3_13)");
        Are("(E1)");
        Are("(E1, E2)");
        Assert.All(greseli, g => Assert.StartsWith("Marca 1:", g, StringComparison.Ordinal));
    }

    // ---------------------------------------------------------------- partea angajatorului

    /// <summary>Ca P, cu CAM 2,25% și CAS-ul angajatorului 4% (condiții deosebite) și 8% (speciale).</summary>
    private static readonly ParametriLuna PAng = P with
    {
        Fiscal = P.Fiscal with { ProcentCam = 2.25m, ProcentCasAngajatorDeosebite = 4, ProcentCasAngajatorSpeciale = 8 },
    };

    [Fact]
    public void Obligatiile_de_plata_ale_spitalului_sunt_totalurile_asiguratilor()
    {
        // Trei salariați cu 5.000 lei, unul în condiții deosebite: CAS 3 × 1.250, CASS 3 × 500, CAS-ul spitalului
        // pentru condiții deosebite 4% × 5.000 = 200, CAM 2,25% × 15.000 = 337,5 → 338 (rotunjit o dată, pe total).
        var contracte = new[] { Contract(1), Contract(2, cnp: "2850315400011"), Contract(3, cnp: "1900101400012", conditii: 19) };
        var asigurati = CalculD112.Asigurati(contracte, PAng);
        var ang = CalculD112.Angajator(asigurati, PAng);
        decimal impozit = contracte.Sum(c => c.Rezultat.Contributii.Impozit + c.Rezultat.Contributii.ImpozitNormaHranaTotal);

        Assert.Equal(["602", "412", "481", "432", "480"], ang.A.Select(o => o.A_codOblig));
        Assert.Equal([impozit, 3750m, 200m, 1500m, 338m], ang.A.Select(o => o.A_datorat));
        Assert.All(ang.A, o => Assert.Equal(o.A_datorat, o.A_plata));
        Assert.Equal(impozit + 3750 + 200 + 1500 + 338, ang.TotalPlata_A);
        Assert.Equal((15000m, 338m, 1), (ang.C4.C4_baza, ang.C4.C4_ct, ang.DatCAM));

        var c1 = Assert.IsType<AngajatorC1>(ang.C1);
        Assert.Equal((10000m, 5000m, 0m, 0m), (c1.C1_11, c1.C1_21, c1.C1_31, c1.C1_T2));
        Assert.Equal((15000m, 200m), (c1.C1_T1, c1.C1_T3));
        Assert.Equal((impozit, impozit), (ang.F1!.F1_suma, ang.F1.F1_deplata));
        Assert.Equal((3, 3, 3, 3, 15000m), (ang.B.B_cnp, ang.B.B_sanatate, ang.B.B_pensie, ang.B.B_sal, ang.B.B_brutSalarii));
        Assert.Null(ang.C2);
        Assert.Null(ang.C3);
        Assert.Empty(VerificareD112.VerificaAngajator(ang, asigurati, PAng));
    }

    [Fact]
    public void Pensionarul_nu_se_numara_la_somaj_dar_e_salariat()
    {
        var asigurati = CalculD112.Asigurati([Contract(1), Contract(2, cnp: "2850315400011", pensionar: true)], PAng);
        var ang = CalculD112.Angajator(asigurati, PAng);
        Assert.Equal((1, 2, 2), (ang.B.B_cnp, ang.B.B_sal, ang.B.B_pensie));
        Assert.Empty(VerificareD112.VerificaAngajator(ang, asigurati, PAng));
    }

    [Fact]
    public void Concediile_medicale_ale_lunii_in_C2_pe_randuri()
    {
        // Boală 01 la 75% (4 zile ale angajatorului, 400 lei) și îngrijirea copilului internat (5 zile din FNUASS, 500 lei).
        var pCm = PCm with { Fiscal = PAng.Fiscal with { SalariiMinimeUltimele6Luni = PCm.Fiscal.SalariiMinimeUltimele6Luni } };
        var boala = ContractCuCertificate(Certificat(1, 10, 16, "01"));
        var copil = ContractCuCertificate(Certificat(2, 10, 16, "09", IngrijireCopil, motivPrimaZi: "S", loc: 2, cnpCopil: "5200101400015"));
        copil = copil with { Intrare = copil.Intrare with { Marca = 2, Cnp = "2850315400011" } };
        var asigurati = CalculD112.Asigurati([boala, copil], pCm);
        var ang = CalculD112.Angajator(asigurati, pCm);

        var c2 = Assert.IsType<AngajatorC2>(ang.C2);
        Assert.Equal(new RandConcediu { Cazuri = 1, Zile = 4, ZileAngajator = 4, SumaAngajator = 400 }, c2.Rd1);
        Assert.Equal(c2.Rd1, c2.Rd1_4);
        Assert.Equal((0, 0), (c2.Rd1_2.Cazuri, c2.Rd1_3.Cazuri));
        Assert.Equal(new RandConcediu { Cazuri = 1, Zile = 5, ZileFnuass = 5, SumaFnuass = 500 }, c2.Rd4);
        Assert.Equal((500m, 500m, 500m), (c2.C2_T6, c2.C2_10, c2.C2_140));
        // Baza CAS a indemnizațiilor (900 lei) e în condiții normale.
        Assert.Equal(900m, ang.C1!.C1_12);
        Assert.Empty(VerificareD112.VerificaAngajator(ang, asigurati, pCm));
    }

    [Fact]
    public void Accidentul_de_munca_in_C3_si_in_fondul_de_salarii()
    {
        var pCm = PCm with { Fiscal = PAng.Fiscal with { SalariiMinimeUltimele6Luni = PCm.Fiscal.SalariiMinimeUltimele6Luni } };
        var asigurati = CalculD112.Asigurati([ContractCuCertificate(Certificat(1, 10, 16, "02", Accident))], pCm);
        var ang = CalculD112.Angajator(asigurati, pCm);
        var b3 = asigurati[0].B!.B3!;

        var c3 = Assert.IsType<AngajatorC3>(ang.C3);
        Assert.Equal(new RandAccident { Cazuri = 1, Zile = b3.B3_8, SumaTotala = b3.B3_9 + b3.B3_10, SumaBas = b3.B3_9 }, c3.Rd1);
        Assert.True(c3.C3_suma > 0);
        Assert.Equal(c3.C3_suma, ang.C1!.C1_7);
        // Fondul de salarii are și partea plătită de spital din indemnizația de accident (C3_13 − C3_14).
        Assert.Equal(asigurati[0].B!.B4.B4_5 + b3.B3_10, ang.B.B_brutSalarii);
        Assert.Null(ang.C2);
        Assert.Empty(VerificareD112.VerificaAngajator(ang, asigurati, pCm));
    }

    [Fact]
    public void CAS_si_CASS_platite_de_spital_pana_la_salariul_minim_au_obligatiile_458_si_459()
    {
        // Timp parțial 4 ore cu 2.000 lei: baza minimă e salariul minim (4.000), spitalul plătește diferența.
        var asigurati = CalculD112.Asigurati([Contract(1, salariu: 2000, normaIntreaga: false, orePeZi: 4)], PAng);
        var a = asigurati[0].A!;
        Assert.True(a.A_14D > 0);
        // Sub salariul minim, la timp parțial, ANAF cere „neexceptat” (asigExc = 2, regula S9c3.1 din DUKIntegrator).
        Assert.Equal((2, 0), (asigurati[0].AsigExc, asigurati[0].MotivExc));
        var ang = CalculD112.Angajator(asigurati, PAng);
        Assert.Equal((a.A_14D, a.A_12D), (ang.A.Single(o => o.A_codOblig == "458").A_datorat, ang.A.Single(o => o.A_codOblig == "459").A_datorat));
        Assert.Equal(a.A_14, ang.A.Single(o => o.A_codOblig == "412").A_datorat);
        Assert.Empty(VerificareD112.VerificaAngajator(ang, asigurati, PAng));
    }

    [Fact]
    public void Verificarea_ANAF_la_angajator()
    {
        var asigurati = CalculD112.Asigurati([Contract(1), Contract(2, cnp: "2850315400011", conditii: 19)], PAng);
        var ang = CalculD112.Angajator(asigurati, PAng);
        var gresit = ang with
        {
            A = [.. ang.A.Select(o => o.A_codOblig == "412" ? o with { A_datorat = o.A_datorat - 1 } : o),
                 new ObligatieD112 { A_codOblig = "999", A_codBugetar = "5503XXXXXX", A_datorat = 5 }],
            B = ang.B with { B_cnp = 5, B_brutSalarii = 1 },
            C1 = ang.C1! with { C1_T3 = ang.C1.C1_T3 + 10 },
            C4 = ang.C4 with { C4_ct = ang.C4.C4_ct + 1 },
            F1 = ang.F1! with { F1_suma = 1 },
        };
        var greseli = VerificareD112.VerificaAngajator(gresit, asigurati, PAng).ToList();
        void Are(string text) => Assert.Contains(greseli, g => g.Contains(text, StringComparison.Ordinal));
        Are("obligația 412 (CAS datorată de asigurați) trebuie să fie 2500, e 2499 (A_datorat)");
        Are("obligația 999 nu e o obligație");
        Are("(B_cnp)");
        Are("(B_brutSalarii)");
        Are("(C1_T3)");
        Are("(C4_ct)");
        Are("(F1_suma)");
        Are("(totalPlata_A)");
        Assert.All(greseli, g => Assert.StartsWith("Spitalul:", g, StringComparison.Ordinal));
    }

    // ---------------------------------------------------------------- fișierul XML

    private static DeclaratieD112 Declaratie(IReadOnlyList<AsiguratD112> asigurati, ParametriLuna p) => new()
    {
        Luna = p.Luna,
        NumeDeclar = "IONESCU",
        PrenumeDeclar = "MARIA",
        FunctieDeclar = "MANAGER",
        Identitate = new IdentitateAngajator { Cif = "4221306", Den = "SPITALUL DE TEST", Caen = "8610", CasaAng = "IS" },
        Angajator = CalculD112.Angajator(asigurati, p),
        Asigurati = asigurati,
    };

    [Fact]
    public void Fisierul_XML_are_toate_sectiunile_si_trece_schema_ANAF()
    {
        var pCm = PCm with { Fiscal = PAng.Fiscal with { SalariiMinimeUltimele6Luni = PCm.Fiscal.SalariiMinimeUltimele6Luni } };
        var boala = ContractCuCertificate(Certificat(1, 10, 16, "01"));
        var deosebite = Contract(2, cnp: "2850315400011", conditii: 19);
        var asigurati = CalculD112.Asigurati([boala, deosebite], pCm);
        var doc = FisierD112.Scrie(Declaratie(asigurati, pCm));

        XNamespace ns = FisierD112.SpatiuNume;
        var radacina = doc.Root!;
        Assert.Equal(ns + "declaratieUnica", radacina.Name);
        Assert.Equal(("9", "2026", "0"), (radacina.Attribute("luna_r")!.Value, radacina.Attribute("an_r")!.Value, radacina.Attribute("d_rec")!.Value));
        var asig = radacina.Elements(ns + "asigurat").ToList();
        Assert.Equal(["1", "2"], asig.Select(a => a.Attribute("idAsig")!.Value));
        // Ordinea din schemă: B1, B2, B3, B4, D, apoi E1–E3; datele cu zi.lună.an, sumele în lei întregi, D_19 cu 2 zecimale.
        Assert.Equal(["asiguratB1", "asiguratB2", "asiguratB3", "asiguratB4", "asiguratD", "asiguratE1", "asiguratE3"],
            asig[0].Elements().Select(e => e.Name.LocalName));
        var d = asig[0].Element(ns + "asiguratD")!;
        Assert.Equal(("10.09.2026", "144.00", "400"), (d.Attribute("D_6")!.Value, d.Attribute("D_19")!.Value, d.Attribute("D_20")!.Value));
        Assert.Equal(["angajatorA", "angajatorA", "angajatorA", "angajatorA", "angajatorA", "angajatorB", "angajatorC1", "angajatorC2", "angajatorC4", "angajatorF1"],
            radacina.Element(ns + "angajator")!.Elements().Select(e => e.Name.LocalName));

        // Singurele probleme sunt la câmpurile unde schema publicată contrazice structura ANAF.
        var probleme = FisierD112.VerificaSchema(doc, asigurati);
        Assert.All(probleme, p => Assert.True(p.AbatereSchema, p.ToString()));
        Assert.Contains(probleme, p => p is { Marca: 2, Element: "asiguratB2", Camp: "B2_1", Valoare: "19" });
    }

    [Fact]
    public void Fisierul_trece_de_DUKIntegrator_programul_ANAF()
    {
        // Un certificat de boală cu prima zi neplătită (B3_6 = D_16, V88), condiții deosebite și un timp parțial sub
        // salariul minim (asigExc = 2, S9c3.1): regulile pe care schema nu le prinde, doar programul ANAF.
        // Programul ANAF are legea lunii: salariul minim din septembrie 2026 (4.325 lei) și suma netaxabilă din el.
        var pCm = PCm with
        {
            Fiscal = PAng.Fiscal with
            {
                SalariuMinim = 4325,
                SalariuMinimStudiiSuperioare = 4325,
                DeduceriSalariuMinim = LegeTest.SumaNeimpozabila(PCm.Luna),
                SalariiMinimeUltimele6Luni = PCm.Fiscal.SalariiMinimeUltimele6Luni,
            },
        };
        var boala = ContractCuCertificate(pCm, Certificat(1, 10, 16, "01"));
        var deosebite = Contract(2, cnp: "2850315400012", conditii: 19, p: pCm);
        var partial = Contract(3, cnp: "1900101400012", salariu: 2000, normaIntreaga: false, orePeZi: 4, p: pCm);
        var asigurati = CalculD112.Asigurati([boala, deosebite, partial], pCm);
        Assert.Equal(2, asigurati[2].AsigExc);

        var erori = DukIntegrator.Verifica("D112", FisierD112.Scrie(Declaratie(asigurati, pCm)));
        Assert.True(erori.Count == 0, string.Join("\n", erori));
    }

    /// <summary>
    /// Auditul, C4: la timp parțial sub salariul minim, cei exceptați prin lege (art. 146 alin. 5^7 CF) nu au baza minimă
    /// plătită de spital și se declară „exceptat” (asigExc 1) cu motivul lor: 4 pensionar pentru limită de vârstă, 1 elev sau
    /// student sub 26 de ani, 3 persoană cu handicap. Alt fel de pensie nu scutește (neexceptat, 2).
    /// </summary>
    [Fact]
    public void Exceptatii_de_la_baza_minima_se_declara_cu_motivul_lor()
    {
        // Legea lunii, ca programul ANAF (salariul minim din septembrie 2026 și suma netaxabilă din el).
        var p = PCm with
        {
            Fiscal = PAng.Fiscal with
            {
                SalariuMinim = 4325,
                SalariuMinimStudiiSuperioare = 4325,
                DeduceriSalariuMinim = LegeTest.SumaNeimpozabila(PCm.Luna),
                SalariiMinimeUltimele6Luni = PCm.Fiscal.SalariiMinimeUltimele6Luni,
            },
        };
        ContractD112 Partial(long marca, string cnp, Func<IntrareAngajat, IntrareAngajat> cum)
        {
            var c = Contract(marca, cnp: cnp, salariu: 2000, normaIntreaga: false, orePeZi: 4, p: p);
            var intrare = cum(c.Intrare);
            return c with { Intrare = intrare, Rezultat = CalculSalariu.Calculeaza(intrare, p) };
        }
        var limita = Partial(1, "1500101400017", i => i with { Pensionar = true, PensionarLimitaVarsta = true });
        var altaPensie = Partial(2, "1550101400018", i => i with { Pensionar = true });
        var student = Partial(3, "5050101400013", i => i with { ElevStudentSub26 = true });
        var handicap = Partial(4, "2800101400018", i => i with { ScutitCas = true, ScutitCass = true });
        var asigurati = CalculD112.Asigurati([limita, altaPensie, student, handicap], p);

        Assert.Equal((0m, 0m), (limita.Rezultat.Contributii.CasUnitate, limita.Rezultat.Contributii.CassUnitate));
        Assert.True(altaPensie.Rezultat.Contributii.CasUnitate > 0);
        Assert.Equal([(1, 4), (2, 0), (1, 1), (1, 3)], asigurati.Select(a => (a.AsigExc, a.MotivExc)));
        // Pensionarii (oricare) nu sunt asigurați la șomaj.
        Assert.Equal([2, 2, 1, 1], asigurati.Select(a => a.AsigSO));

        var erori = DukIntegrator.Verifica("D112", FisierD112.Scrie(Declaratie(asigurati, p)));
        Assert.True(erori.Count == 0, string.Join("\n", erori));
    }

    /// <summary>
    /// Auditul, D1: timp parțial (4 ore, 2.000 lei) sub salariul minim, cu 12 zile lucrate și un certificat de 10 zile
    /// lucrătoare (1.000 lei, cu prima zi plătită). Baza minimă e pe zilele lucrate: 4.125 × 12 / 22 = 2.250; spitalul plătește CAS pe diferența
    /// față de baza din salariu (1.091): 563 − 273 = 290 lei. D112 declară aceeași sumă în B4_8D și în obligația 458; formula
    /// ANAF (B4_8P − B4_8 = 563 − 523) ar fi dat 40, fiindcă B4_8 cuprinde și CAS-ul pe concediul medical.
    /// </summary>
    [Fact]
    public void CAS_ul_platit_de_spital_la_timp_partial_cu_concediu_medical_e_cel_din_calcul()
    {
        var p = PCm with
        {
            Fiscal = PAng.Fiscal with
            {
                SalariuMinim = 4325,
                SalariuMinimStudiiSuperioare = 4325,
                DeduceriSalariuMinim = LegeTest.SumaNeimpozabila(PCm.Luna),
                SalariiMinimeUltimele6Luni = PCm.Fiscal.SalariiMinimeUltimele6Luni,
            },
        };
        // Certificat dat de spital (fără limita de 10 zile a medicului de familie), cu prima zi plătită: 14–25 sept.
        var c = ContractCuCertificate(p, Certificat(1, 14, 25, "01", loc: 2, motivPrimaZi: "S"));
        var intrare = c.Intrare with
        {
            Salariu8Ore = false,
            OreRegimLucru = 4,
            SalariiTarifare = [new SalariuTarifar(new DateOnly(2016, 1, 1), null, 2000)],
            SalariuIncadrare = 2000,
        };
        c = c with { Intrare = intrare, Rezultat = CalculSalariu.Calculeaza(intrare, p) };
        var k = c.Rezultat.Contributii;
        Assert.Equal((1091m, 1000m, 273m, 250m), (k.BazaCas, k.BazaCasCm, k.CasSalariu, k.CasCm));
        Assert.Equal(290m, k.CasUnitate);

        var asigurati = CalculD112.Asigurati([c], p);
        var b4 = asigurati[0].B!.B4!;
        Assert.Equal((2250m, 563m, 523m), (b4.B4_7P, b4.B4_8P, b4.B4_8));
        Assert.Equal(290m, b4.B4_8D);
        Assert.Empty(VerificareD112.Verifica(asigurati[0], p));
        var ang = CalculD112.Angajator(asigurati, p);
        Assert.Equal(290m, ang.A.Single(o => o.A_codOblig == "458").A_datorat);
        Assert.Empty(VerificareD112.VerificaAngajator(ang, asigurati, p));

        var erori = DukIntegrator.Verifica("D112", FisierD112.Scrie(Declaratie(asigurati, p)));
        Assert.True(erori.Count == 0, string.Join("\n", erori));
    }

    /// <summary>
    /// Auditul, L3: certificatul pentru îngrijirea copilului cu afecțiuni grave (cod 91, plătit din FNUASS, cu CNP-ul
    /// copilului) trece de verificarea D112 și de DUKIntegrator, deși schema publicată primește doar codurile 01–15.
    /// </summary>
    [Fact]
    public void Certificatul_cu_codul_91_se_declara_si_nu_opreste_inchiderea()
    {
        var p = PCm with
        {
            Fiscal = PAng.Fiscal with
            {
                SalariuMinim = 4325,
                SalariuMinimStudiiSuperioare = 4325,
                DeduceriSalariuMinim = LegeTest.SumaNeimpozabila(PCm.Luna),
                SalariiMinimeUltimele6Luni = PCm.Fiscal.SalariiMinimeUltimele6Luni,
            },
        };
        var c = ContractCuCertificate(p, Certificat(1, 10, 16, "91", IngrijireCopil, motivPrimaZi: "S", loc: 2, cnpCopil: "5200101400015"));
        var asigurati = CalculD112.Asigurati([c], p);
        Assert.Equal("91", Assert.Single(asigurati[0].D).D_9);
        var greseli = VerificareD112.Verifica(asigurati[0], p).ToList();
        Assert.True(greseli.Count == 0, string.Join("\n", greseli));

        var fisier = FisierD112.Scrie(Declaratie(asigurati, p));
        Assert.All(FisierD112.VerificaSchema(fisier, asigurati), x => Assert.True(x.AbatereSchema, x.ToString()));
        var erori = DukIntegrator.Verifica("D112", fisier);
        Assert.True(erori.Count == 0, string.Join("\n", erori));
    }

    /// <summary>
    /// Auditul, I17: diferența de indemnizație pentru luna trecută se scrie pe certificatul plătit în lună (aici o continuare
    /// a unui certificat din august: 300 lei de la spital, 200 lei din FNUASS). Se plătește cu el, are CAS ca indemnizația și
    /// se declară cum cere ANAF din 07/2026: D_20 = indemnizația lunii + D_20a, la fel D_21, iar B3_7D = D_20a + D_21a.
    /// </summary>
    [Fact]
    public void Diferenta_pentru_luna_anterioara_se_declara_pe_certificat()
    {
        var p = PCm with
        {
            Fiscal = PAng.Fiscal with
            {
                SalariuMinim = 4325,
                SalariuMinimStudiiSuperioare = 4325,
                DeduceriSalariuMinim = LegeTest.SumaNeimpozabila(PCm.Luna),
                SalariiMinimeUltimele6Luni = PCm.Fiscal.SalariiMinimeUltimele6Luni,
            },
        };
        var (cm, cert) = Certificat(1, 1, 4, "01");
        cm = cm with { Initial = false, ZileInitiale = 5 };
        cert = cert with { DataInceputInitial = new DateOnly(2026, 8, 27), ProcentIndemnizatie = 75 };
        var fara = ContractCuCertificate(p, (cm, cert));
        var cu = ContractCuCertificate(p, (cm with { DiferentaUnitate = 300, DiferentaAsigurari = 200 }, cert));

        var (rf, rc) = (Assert.Single(fara.Rezultat.ConcediiMedicale), Assert.Single(cu.Rezultat.ConcediiMedicale));
        Assert.Equal((rf.SumaIndemnizatieAngajator + 300, rf.SumaIndemnizatieBuget + 200), (rc.SumaIndemnizatieAngajator, rc.SumaIndemnizatieBuget));
        Assert.Equal(fara.Rezultat.CMUnitate + 300, cu.Rezultat.CMUnitate);
        Assert.Equal(fara.Rezultat.CMAsigurari + 200, cu.Rezultat.CMAsigurari);
        Assert.Equal(fara.Rezultat.Contributii.CasCm + 125, cu.Rezultat.Contributii.CasCm);

        var a = Assert.Single(CalculD112.Asigurati([cu], p));
        var d = Assert.Single(a.D);
        Assert.Equal((rc.SumaIndemnizatieAngajator, 300m, rc.SumaIndemnizatieBuget, 200m), (d.D_20, d.D_20a, d.D_21, d.D_21a));
        Assert.Equal((d.D_20, d.D_21, 500m), (a.B!.B3!.B3_12, a.B.B3.B3_13, a.B.B3.B3_7D));
        var greseli = VerificareD112.Verifica(a, p).ToList();
        Assert.True(greseli.Count == 0, string.Join("\n", greseli));

        var erori = DukIntegrator.Verifica("D112", FisierD112.Scrie(Declaratie([a], p)));
        Assert.True(erori.Count == 0, string.Join("\n", erori));
    }

    [Theory]
    [InlineData("4221306", true)]
    [InlineData("12345674", true)]
    [InlineData("12345678", false)]
    [InlineData("RO4221306", false)]
    [InlineData("0221306", false)]
    [InlineData("", false)]
    public void CUI_ul_se_verifica_cu_cifra_de_control(string cui, bool corect) =>
        Assert.Equal(corect, VerificareD112.EsteCuiValid(cui));

    [Fact]
    public void Datele_spitalului_care_lipsesc_se_spun_o_data_cu_campul_lor()
    {
        var asigurati = CalculD112.Asigurati([Contract(1)], PAng);
        Assert.Empty(VerificareD112.ProblemeIdentitate(Declaratie(asigurati, PAng)));

        // CUI cu cifra de control greșită, CAEN care nu e în lista ANAF, fără casă și fără numele declarantului. Schema le
        // găsește și ea (casaAng lipsă, caen în afara listei), dar fiecare câmp apare o singură dată.
        var d = Declaratie(asigurati, PAng) with
        {
            NumeDeclar = "",
            Identitate = new IdentitateAngajator { Cif = "12345678", Den = "SPITALUL DE TEST", Caen = "9999", CasaAng = "" },
        };
        Assert.Equal(["(cif)", "(caen)", "(casaAng)", "(nume_declar)"],
            VerificareD112.ProblemeIdentitate(d).Select(m => System.Text.RegularExpressions.Regex.Match(m, @"\([a-zA-Z_]+\)").Value));
    }

    [Fact]
    public void Schema_ANAF_arata_marca_si_campul_gresit()
    {
        var asigurati = CalculD112.Asigurati([Contract(1), Contract(7, cnp: "2850315400011")], PAng);
        asigurati = [asigurati[0], asigurati[1] with { CasaSn = "XX" }];
        var probleme = FisierD112.VerificaSchema(FisierD112.Scrie(Declaratie(asigurati, PAng)), asigurati);
        var p = Assert.Single(probleme, x => !x.AbatereSchema);
        Assert.Equal((7L, "asigurat", "casaSn", "XX"), (p.Marca, p.Element, p.Camp, p.Valoare));
        Assert.Equal("Marca 7: valoarea „XX” din câmpul casaSn (asigurat) nu e primită de ANAF.", p.ToString());
    }

    [Fact]
    public void Problemele_D112_ale_lunii_au_marca_si_tipul_lor()
    {
        var bun = Contract(1);
        var faraCasa = Contract(2, cnp: "2850315400011") with { CasaSanatate = "" };
        var probleme = VerificareD112.ProblemeLuna([bun, faraCasa], PAng);
        Assert.NotEmpty(probleme);
        Assert.All(probleme, p => Assert.Equal((2L, VerificareD112.TipProbleme), (p.Marca, p.Tip)));
        // Fără „Marca 2:” la început (lista are coloană pentru marcă), cu literă mare.
        Assert.Contains(probleme, p => p.Mesaj.StartsWith("Casa de sănătate lipsește sau nu e din lista ANAF; completați-o", StringComparison.Ordinal));
        Assert.Empty(VerificareD112.ProblemeLuna([bun], PAng));
    }
}
