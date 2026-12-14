using Salarii.Calcul;

namespace Salarii.Teste.Calcul;

/// <summary>
/// Contribuții (CAS, CASS), deducerea personală, sindicatul, impozitul și anularea normei de hrană, pe exemple
/// construite de mână. Septembrie 2026, 22 de zile lucrătoare; salariul minim e 4.000 lei, CAS 25%, CASS 10%,
/// impozit 10%, fără șomaj.
/// </summary>
public class CalculContributiiTeste
{
    private static readonly DateOnly Septembrie = new(2026, 9, 1);

    private sealed class CalendarLuniVineri : ICalendarLucru
    {
        public bool EsteZiLucratoare(DateOnly zi) => zi.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday);
    }

    private static IntrareAngajat Angajat(decimal salariu = 5000) => new()
    {
        Marca = 1,
        TipContract = "CONTRACT DE MUNCA",
        Salariu8Ore = true,
        VechimeAni = 0,
        SalariiTarifare = [new SalariuTarifar(new DateOnly(2024, 1, 1), null, salariu)],
        SalariuIncadrare = salariu,
    };

    private static ParametriFiscali Fiscal() => new()
    {
        SalariuMinim = 4000,
        SalariuMinimStudiiSuperioare = 4000,
        ProcentSomaj = 0,
        ProcentCas = 25,
        ProcentCass = 10,
        GrilaImpozit = [new TransaImpozit(0, 999_999_999, 0.10m)],
        DeducerePersonala = LegeTest.Deducere,
    };

    private static ParametriLuna Parametri(SetariCalcul? setari = null, ParametriFiscali? fiscal = null,
        DateOnly? luna = null) => new()
    {
        Luna = luna ?? Septembrie,
        Calendar = new CalendarLuniVineri(),
        Setari = setari ?? new SetariCalcul(),
        Fiscal = fiscal ?? Fiscal(),
    };

    private static RezultatContributii Calculeaza(IntrareAngajat a, ParametriLuna? p = null) =>
        CalculSalariu.Calculeaza(a, p ?? Parametri()).Contributii;

    // ---------------------------------------------------------------- CAS, CASS, impozit

    [Fact]
    public void Salariu_obisnuit_CAS_CASS_deducere_si_impozit()
    {
        var c = Calculeaza(Angajat(5000));

        Assert.Equal(5000m, c.BazaCas);
        Assert.Equal(1250m, c.Cas);
        Assert.Equal(1250m, c.CasSalariu);
        Assert.Equal(5000m, c.BazaCass);
        Assert.Equal(500m, c.Cass);
        Assert.Equal(3250m, c.VenitNet);
        // 5.000 lei = salariul minim + 1.000: tranșa a 20-a, 20% − 20 × 0,5 = 10% din 4.000.
        Assert.Equal(400m, c.DeducerePersonala);
        Assert.Equal(2850m, c.BazaImpozit);
        Assert.Equal(285m, c.Impozit);
        Assert.Equal(2965m, c.SalariuNetReal);
        Assert.Equal(0m, c.BazaCasUnitate);
        Assert.Equal(0m, c.CasUnitate);
    }

    [Fact]
    public void Sub_salariul_minim_unitatea_plateste_diferenta_de_CAS_si_CASS()
    {
        var c = Calculeaza(Angajat(2000));

        Assert.Equal(500m, c.CasSalariu);
        Assert.Equal(2000m, c.BazaCasUnitate);
        Assert.Equal(1000m - 500m, c.CasUnitate);
        Assert.Equal(1, c.CasSubSalariuMinim);
        Assert.Equal(200m, c.Cass);
        Assert.Equal(2000m, c.BazaCassUnitate);
        Assert.Equal(400m - 200m, c.CassUnitate);
    }

    [Fact]
    public void Cumul_de_functii_contributia_se_calculeaza_pe_totalul_persoanei()
    {
        // Singur, 3.001 lei ar da CAS 750 (750,25 rotunjit). Pe CNP: 6.002 × 25% = 1.500,5 → 1.501, minus 750 deja reținut.
        var alt = new SumeContributiiCnp { BazaCas = 3001, CasSalariu = 750 };
        var c = Calculeaza(Angajat(3001) with { ContributiiAlteContracte = alt });

        Assert.Equal(751m, c.Cas);
    }

    // ---------------------------------------------------------------- deducerea personală

    [Theory]
    [InlineData(4000, 0, 800)]      // până la salariul minim: 20%
    [InlineData(4000, 4, 1800)]     // 4 persoane în întreținere: 45%
    [InlineData(4000, 7, 1800)]     // peste 4 persoane: tot 45%
    [InlineData(4050, 0, 780)]      // prima tranșă: 19,5%
    [InlineData(5300, 1, 480)]      // SM+1.251 – SM+1.300, o persoană: 12% (programul vechi avea greșit 0,12%)
    [InlineData(5800, 1, 280)]      // SM+1.751 – SM+1.800, o persoană: 7% (programul vechi avea greșit 0,07%)
    [InlineData(6000, 0, 0)]        // ultima tranșă, fără persoane: 0%
    [InlineData(6001, 4, 0)]        // peste salariul minim + 2.000: fără deducere
    public void Deducerea_personala_dupa_venit_si_persoane_in_intretinere(decimal salariu, int persoane, decimal deducere)
    {
        var c = Calculeaza(Angajat(salariu) with { PersoaneIntretinere = persoane });

        Assert.Equal(deducere, c.DeducerePersonalaBaza);
    }

    [Fact]
    public void Deducere_suplimentara_pentru_tineri_si_copii_la_scoala()
    {
        // Născut în ianuarie 2005: 21 de ani. Copil născut în martie 2010: 16 ani.
        var c = Calculeaza(Angajat(5000) with { Cnp = "5050101000000", CnpCopiiScoala = ["6100301000000"] });

        Assert.Equal(400m, c.DeducerePersonalaBaza);
        Assert.Equal(600m, c.DeducerePersonalaTanar);
        Assert.Equal(100m, c.DeducerePersonalaCopii);
        Assert.Equal(1100m, c.DeducerePersonala);
    }

    [Fact]
    public void Contract_secundar_nu_are_deducere()
    {
        var c = Calculeaza(Angajat(4000) with { TipLocMunca = "SECUNDAR" });

        Assert.Equal(0m, c.DeducerePersonala);
    }

    [Theory]
    [InlineData("1900515000000", 2026, 5, 35)]   // în luna nașterii e socotit încă cu vârsta anterioară
    [InlineData("1900515000000", 2026, 6, 36)]
    [InlineData("2851231000000", 2026, 9, 40)]
    [InlineData("5100301000000", 2026, 9, 16)]   // secolul 2000
    public void Varsta_din_CNP(string cnp, int an, int luna, int ani) =>
        Assert.Equal(ani, CalculSalariu.AniDinCnp(cnp, new DateOnly(an, luna, 1)));

    // ---------------------------------------------------------------- sindicat și rețineri deductibile

    [Fact]
    public void Cotizatia_de_sindicat_a_membrului_scade_din_baza_de_impozit()
    {
        var c = Calculeaza(Angajat(5000) with { Sindicat = new SindicatAngajat(true, "VenitBrut1 * 1 / 100") });

        Assert.Equal(50m, c.Sindicat);
        Assert.Equal(50m, c.AlteDeduceri);
        Assert.Equal(3250m - 400m - 50m, c.BazaImpozit);
        Assert.Equal(280m, c.Impozit);
    }

    [Fact]
    public void In_afara_functiei_de_baza_cotizatia_de_sindicat_nu_scade_din_impozit()
    {
        // Codul fiscal, art. 78 alin. (2) lit. b): la celelalte contracte baza e venitul brut minus contribuțiile.
        var c = Calculeaza(Angajat(5000) with
        {
            TipLocMunca = "SECUNDAR",
            Sindicat = new SindicatAngajat(true, "VenitBrut1 * 1 / 100"),
        });

        Assert.Equal(50m, c.Sindicat);         // se reține în continuare din salariu
        Assert.Equal(0m, c.AlteDeduceri);
        Assert.Equal(3250m, c.BazaImpozit);
        Assert.Equal(325m, c.Impozit);
    }

    [Fact]
    public void Nemembrul_plateste_din_salariul_de_baza_al_lunii_dar_nu_scade_din_impozit()
    {
        var c = Calculeaza(Angajat(5000) with { Sindicat = new SindicatAngajat(false, "SalBazaZl * 0.8 / 100") });

        Assert.Equal(40m, c.Sindicat);
        Assert.Equal(2850m, c.BazaImpozit);
    }

    [Fact]
    public void Cotizatia_se_plafoneaza_si_se_rotunjeste_la_leu()
    {
        var plafonata = Calculeaza(Angajat(5000) with { Sindicat = new SindicatAngajat(true, "VenitBrut1 * 1 / 100", Plafon: 30) });
        var subJumatate = Calculeaza(Angajat(5000) with { Sindicat = new SindicatAngajat(true, "VenitBrut1 * 0.005 / 100") });

        Assert.Equal(30m, plafonata.Sindicat);
        Assert.Equal(0m, subJumatate.Sindicat);   // 0,25 lei se rotunjește la 0, ca în programul vechi
    }

    [Fact]
    public void Retinerea_SMSR_e_deductibila_si_anuleaza_sindicatul()
    {
        var setari = new SetariCalcul { SmsrDeductibil = true, IdRetinereSmsr = 3, SmsrAnuleazaSindicat = true };
        var a = Angajat(5000) with
        {
            Sindicat = new SindicatAngajat(true, "VenitBrut1 * 1 / 100"),
            Retineri = [new RetinereAngajat(3, 30, 0, 0)],
        };
        var c = Calculeaza(a, Parametri(setari));

        Assert.Equal(0m, c.Sindicat);
        Assert.Equal(30m, c.RetinereSmsr);
        Assert.Equal(3250m - 400m - 30m, c.BazaImpozit);
    }

    [Fact]
    public void Retinere_procent_din_venitul_brut()
    {
        var a = Angajat(5000) with
        {
            Retineri = [new RetinereAngajat(12, 0, 0, 0) { ModCalcul = "Procent Venit Brut 1", Procent = 0.01m }],
        };
        var c = Calculeaza(a);

        Assert.Equal(50m, Assert.Single(c.Retineri).Valoare);
    }

    // ---------------------------------------------------------------- norma de hrană

    [Fact]
    public void Norma_de_hrana_se_anuleaza_cand_salariul_net_depaseste_plafonul()
    {
        var setari = new SetariCalcul { NormaHranaLunara = 400, NormaHranaInVenitBrut = true, PlafonAnulareNormaHrana = 3000 };
        var r = CalculSalariu.Calculeaza(Angajat(5000), Parametri(setari));

        Assert.True(r.Contributii.NormaHranaAnulata);
        Assert.Equal(0m, r.NormaHrana);
        Assert.Equal(5000m, r.VenitBrut);
        Assert.Equal(1250m, r.Contributii.Cas);
        Assert.Equal(0m, r.Contributii.ImpozitNormaHrana);
    }

    [Fact]
    public void Norma_de_hrana_ramane_sub_plafon()
    {
        var setari = new SetariCalcul { NormaHranaLunara = 400, NormaHranaInVenitBrut = true, PlafonAnulareNormaHrana = 8000 };
        var r = CalculSalariu.Calculeaza(Angajat(5000), Parametri(setari));

        Assert.False(r.Contributii.NormaHranaAnulata);
        Assert.Equal(400m, r.NormaHrana);
        Assert.Equal(5400m, r.VenitBrut);
        Assert.Equal(1350m, r.Contributii.Cas);
        Assert.Equal(40m, r.Contributii.ImpozitNormaHrana);
    }

    // ---------------------------------------------------------------- 2024: suma neimpozabilă la salariul minim

    [Fact]
    public void In_2024_salariul_minim_are_200_lei_scutiti_de_contributii_si_impozit()
    {
        var martie2024 = new DateOnly(2024, 3, 1);
        var fiscal = Fiscal() with { SalariuMinim = 3700, SalariuMinimStudiiSuperioare = 3700, DeduceriSalariuMinim = LegeTest.SumaNeimpozabila(martie2024) };
        var c = Calculeaza(Angajat(3700), Parametri(fiscal: fiscal, luna: martie2024));

        Assert.Equal(200m, c.DeducereSalariuMinim);
        Assert.Equal(3500m, c.BazaCas);
        Assert.Equal(875m, c.Cas);
        Assert.Equal(350m, c.Cass);
    }

    // ---------------------------------------------------------------- 2026: 200 de lei din iulie (OUG 89/2025)

    private static ParametriLuna Septembrie2026CuSumaNetaxabila() => Parametri(fiscal: Fiscal() with
    {
        SalariuMinim = 4325,
        SalariuMinimStudiiSuperioare = 4325,
        DeduceriSalariuMinim = LegeTest.SumaNeimpozabila(Septembrie),
    });

    [Fact]
    public void In_septembrie_2026_salariul_minim_cu_norma_intreaga_are_200_lei_netaxabili()
    {
        var c = Calculeaza(Angajat(4325) with { TipLocMunca = "PRINCIPAL" }, Septembrie2026CuSumaNetaxabila());

        Assert.Equal(200m, c.DeducereSalariuMinim);
        Assert.Equal(4125m, c.BazaCas);
        Assert.Equal(1031m, c.Cas);       // 25% din 4.125 = 1.031,25
        Assert.Equal(413m, c.Cass);       // 10% din 4.125 = 412,5
        // Baza minimă e salariul minim minus suma netaxabilă (4.125): spitalul nu mai are nimic de plătit în plus.
        Assert.Equal((0m, 0m), (c.BazaCasUnitate, c.CasUnitate));
        Assert.Equal((0m, 0m), (c.BazaCassUnitate, c.CassUnitate));
    }

    [Fact]
    public void Baza_minima_scade_cu_suma_netaxabila_si_pentru_cine_nu_primeste_suma()
    {
        // Salariul de 2.000 lei nu e egal cu salariul minim, deci fără sumă netaxabilă; baza minimă de CAS e totuși
        // 4.325 − 200 = 4.125 lei (OUG 156/2024 art. LXVI alin. 5, cu suma din 2026).
        var c = Calculeaza(Angajat(2000), Septembrie2026CuSumaNetaxabila());

        Assert.Equal(0m, c.DeducereSalariuMinim);
        Assert.Equal(2000m, c.BazaCas);
        Assert.Equal(2125m, c.BazaCasUnitate);
        Assert.Equal(1031m - 500m, c.CasUnitate);
    }

    [Fact]
    public void Suma_netaxabila_dupa_lege_in_2025_si_2026()
    {
        decimal[] Suma(int an, int luna) => LegeTest.SumaNeimpozabila(new DateOnly(an, luna, 1))
            .Select(d => d.Suma).Concat(LegeTest.SumaNeimpozabila(new DateOnly(an, luna, 1)).Select(d => d.PlafonVenitBrut)).ToArray();
        Assert.Equal([300m, 4300m], Suma(2025, 1));
        Assert.Equal([300m, 4300m], Suma(2026, 6));
        Assert.Equal([200m, 4600m], Suma(2026, 7));
        Assert.Equal([200m, 4600m], Suma(2026, 12));
    }

    // ---------------------------------------------------------------- formule

    [Theory]
    [InlineData("SalBazaZl * 0.8 / 100", 70.4)]
    [InlineData("(VenitBrut1 - Prima2) * 1 / 100", 80)]
    [InlineData("fp.VenitBrut1 + m.Prima2", 10000)]
    [InlineData("2 + 3 * 4", 14)]
    [InlineData("(2 + 3) * 4", 20)]
    [InlineData("", 0)]
    public void Formula_simpla(string formula, double asteptat)
    {
        var campuri = new Dictionary<string, decimal> { ["SALBAZAZL"] = 8800, ["VENITBRUT1"] = 9000, ["PRIMA2"] = 1000 };

        Assert.Equal((decimal)asteptat, FormulaSimpla.Evalueaza(formula, c => campuri[c]));
    }

    [Theory]
    [InlineData("VenitBrut1 * 1 %")]
    [InlineData("Sys(2003)")]
    [InlineData("(VenitBrut1")]
    public void Formula_simpla_refuza_orice_altceva_decat_aritmetica(string formula) =>
        Assert.Throws<NotSupportedException>(() => FormulaSimpla.Evalueaza(formula, _ => 1));

    /// <summary>
    /// Auditul, S1: o „formulă de sindicat” cu 200.000 de paranteze, trimisă de un cont de salarizare, oprea programul
    /// pentru toate spitalele (prea multe apeluri unul în altul). Acum e refuzată cu un mesaj, la salvare și la calcul.
    /// </summary>
    [Fact]
    public void Formula_bomba_e_refuzata_cu_mesaj_fara_sa_opreasca_programul()
    {
        string bomba = new string('(', 200_000) + "1" + new string(')', 200_000);
        Assert.Contains("cel mult 300", CalculSalariu.VerificaFormulaSindicat(bomba));
        Assert.Contains("cel mult 300", CalculSalariu.VerificaFormulaSindicat(new string('-', 200_000) + "1"));

        string adanca = new string('(', 25) + "VenitBrut1" + new string(')', 25);
        Assert.Contains("mai mult de 20 de paranteze", CalculSalariu.VerificaFormulaSindicat(adanca));
        Assert.Null(CalculSalariu.VerificaFormulaSindicat(new string('(', 10) + "VenitBrut1 * 1 / 100" + new string(')', 10)));
        Assert.Contains("nu e un număr", CalculSalariu.VerificaFormulaSindicat("VenitBrut1 * 1.2.3"));
        Assert.Contains("nu e un număr", CalculSalariu.VerificaFormulaSindicat(new string('9', 40)));
    }
}
