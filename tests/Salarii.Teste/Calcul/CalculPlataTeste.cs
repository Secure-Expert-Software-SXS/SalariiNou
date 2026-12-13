using Salarii.Calcul;

namespace Salarii.Teste.Calcul;

/// <summary>
/// Rețineri, suma de plată, suma pe card, salariul de încadrare, avertismente, ajutor de deces și bursa rezidenților,
/// pe exemple construite de mână. Septembrie 2026, 22 de zile lucrătoare; salariul minim 4.000 lei, CAS 25%, CASS 10%,
/// impozit 10%. Un salariu de 5.000 lei dă venit net 3.250, deducere 400, impozit 285, net 2.965.
/// </summary>
public class CalculPlataTeste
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
        AreCard = true,
    };

    private static ParametriLuna Parametri(SetariCalcul? setari = null) => new()
    {
        Luna = Septembrie,
        Calendar = new CalendarLuniVineri(),
        Setari = setari ?? new SetariCalcul { NormaHranaInVenitBrut = true, IdRetinereAvans = 14 },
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

    private static RezultatCalcul Calculeaza(IntrareAngajat a, ParametriLuna? p = null) =>
        CalculSalariu.Calculeaza(a, p ?? Parametri());

    private static RetinereAngajat SumaFixa(long id, decimal valoare, string tip = "ALTE") =>
        new(id, valoare, 0, 0) { ModCalcul = "Suma Fixa", Tip = tip };

    // ---------------------------------------------------------------- de plată și card

    [Fact]
    public void Fara_retineri_tot_netul_merge_pe_card()
    {
        var p = Calculeaza(Angajat()).Plata;

        Assert.Equal(0m, p.TotalRetineri);
        Assert.Equal(2965m, p.DePlata);
        Assert.Equal(2965m, p.SumaCard);
        Assert.Equal(0m, p.RestPlata);
    }

    [Fact]
    public void Fara_card_restul_se_plateste_in_numerar()
    {
        var p = Calculeaza(Angajat() with { AreCard = false }).Plata;

        Assert.Equal(0m, p.SumaCard);
        Assert.Equal(2965m, p.RestPlata);
    }

    [Fact]
    public void Suma_pe_card_introdusa_manual_se_pastreaza_doar_fara_setarea_102()
    {
        var setari = new SetariCalcul { NormaHranaInVenitBrut = true, SumaCardEgalaCuDePlata = false };
        var manual = Calculeaza(Angajat() with { SumaCard = 1000 }, Parametri(setari)).Plata;
        var recalculat = Calculeaza(Angajat() with { SumaCard = 1000 }).Plata;

        Assert.Equal(1000m, manual.SumaCard);
        Assert.Equal(1965m, manual.RestPlata);
        Assert.Equal(2965m, recalculat.SumaCard);
    }

    [Fact]
    public void Retinerile_avansul_si_sindicatul_scad_din_suma_de_plata()
    {
        var a = Angajat() with
        {
            Sindicat = new SindicatAngajat(true, "VenitBrut1 * 1 / 100"),
            Retineri =
            [
                SumaFixa(6, 100, "CHIRII"),
                SumaFixa(5, 300, "POPRIRI"),
                SumaFixa(14, 500) with { Avans = true },
            ],
        };
        var r = Calculeaza(a);
        var p = r.Plata;

        Assert.Equal(280m, r.Contributii.Impozit);     // sindicatul membrului scade din baza de impozit
        Assert.Equal(500m, p.Avans);
        Assert.Equal(50m, p.Sindicat);
        Assert.Equal(100m + 300m + 500m + 50m, p.TotalRetineri);
        Assert.Equal(100m, p.Chirii);
        Assert.Equal(300m, p.Popriri);
        Assert.Equal(0m, p.AlteRetineri);
        Assert.Equal(3250m - 280m - 950m, p.DePlata);
    }

    [Fact]
    public void Diferentele_de_net_se_adauga_la_plata()
    {
        var p = Calculeaza(Angajat() with { DiferenteNet = 100 }).Plata;

        Assert.Equal(3065m, p.DePlata);
    }

    [Fact]
    public void Norma_de_hrana_in_afara_brutului_se_plateste_separat_iar_impozitul_ei_se_retine()
    {
        var setari = new SetariCalcul { NormaHranaLunara = 400, NormaHranaInVenitBrut = false };
        var r = Calculeaza(Angajat(), Parametri(setari));

        // Deducerea se ia după venitul cu normă (5.400 lei → 6% din 4.000 = 240), iar impozitul pe salariu e
        // impozitul pe (baza + normă) minus impozitul pe normă: 341 − 40 = 301.
        Assert.Equal(240m, r.Contributii.DeducerePersonala);
        Assert.Equal(301m, r.Contributii.Impozit);
        Assert.Equal(40m, r.Contributii.ImpozitNormaHranaTotal);
        Assert.Equal(40m, r.Plata.TotalRetineri);
        Assert.Equal(3250m - 301m - 40m + 400m, r.Plata.DePlata);
    }

    [Fact]
    public void Fara_salariu_net_nu_se_retine_nimic()
    {
        // Angajat din octombrie: nu are venit în septembrie; avansul (singura reținere păstrată) se anulează și el.
        var a = Angajat() with
        {
            DataAngajare = new DateOnly(2026, 10, 1),
            Retineri = [SumaFixa(14, 500) with { Avans = true }, SumaFixa(6, 100, "CHIRII")],
        };
        var p = Calculeaza(a).Plata;

        Assert.Equal(0m, p.Avans);
        Assert.Equal(0m, p.TotalRetineri);
        Assert.All(p.Retineri, x => Assert.Equal(0m, x.Valoare));
        Assert.Equal(0m, p.DePlata);
    }

    // ---------------------------------------------------------------- salariul de încadrare, avertismente

    [Theory]
    [InlineData(true, 5000)]     // 4 ore din 8: salariul se aduce la norma întreagă
    [InlineData(false, 2500)]
    public void Salariul_de_incadrare_la_timp_partial(bool salariuIntreg, decimal asteptat)
    {
        var a = Angajat(2500) with { OreRegimLucru = 4, OreNormaZi = 8, SalariuIntregLaTimpPartial = salariuIntreg };

        Assert.Equal(asteptat, Calculeaza(a).Plata.SalariuIncadrare);
    }

    [Fact]
    public void Salariul_sub_minimul_pe_economie_da_un_avertisment()
    {
        Assert.Single(Calculeaza(Angajat(3000)).Plata.Avertismente);
        Assert.Empty(Calculeaza(Angajat(5000)).Plata.Avertismente);
    }

    [Fact]
    public void Contractul_doar_pentru_garzi_nu_are_avertismentul_de_salariu_minim()
    {
        // La gărzi „salariul” e baza gărzilor (salariul din martie 2018), nu un salariu lunar.
        Assert.Empty(Calculeaza(Angajat(3000) with { TipContract = "GARZI" }).Plata.Avertismente);
    }

    // ---------------------------------------------------------------- deces, bursă

    [Fact]
    public void Ajutorul_de_deces_face_fisa_activa()
    {
        var r = Calculeaza(Angajat() with { DataAngajare = new DateOnly(2026, 10, 1), AjutorDeces = 1000 });

        Assert.Equal(1000m, r.Plata.AjutorDeces);
        Assert.True(r.Activ);
    }

    [Theory]
    [InlineData(5000, true, 670)]    // sub plafon: valoarea din setarea 103
    [InlineData(8000, true, 0)]      // venit brut peste plafonul din setarea 104
    [InlineData(5000, false, 0)]     // tipul de bursă nu se acordă
    public void Bursa_medicului_rezident(decimal salariu, bool seAcorda, decimal asteptat)
    {
        var setari = new SetariCalcul { NormaHranaInVenitBrut = true, ValoareBursaRezident = 670, PlafonBursaRezident = 7100 };
        var a = Angajat(salariu) with { Bursa = new TipBursa(seAcorda, ValoriPrestabilite: true, -1, -1), DiferenteBursa = 30 };
        var p = Calculeaza(a, Parametri(setari)).Plata;

        Assert.Equal(asteptat, p.BursaCalculata);
        Assert.Equal(asteptat + 30, p.Bursa);
    }
}
