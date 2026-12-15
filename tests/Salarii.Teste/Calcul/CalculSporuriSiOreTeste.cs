using Salarii.Calcul;

namespace Salarii.Teste.Calcul;

/// <summary>
/// Sporuri, ore, concedii plătite din salariu și prime, pe exemple construite de mână. Septembrie 2026,
/// luni–vineri lucrătoare: 22 de zile. Salariul de 2.200 lei dă 100 lei pe zi și 12,5 lei pe oră (8 ore).
/// </summary>
public class CalculSporuriSiOreTeste
{
    private static readonly DateOnly Septembrie = new(2026, 9, 1);

    private sealed class CalendarLuniVineri : ICalendarLucru
    {
        public bool EsteZiLucratoare(DateOnly zi) => zi.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday);
    }

    private static DateOnly Zi(int zi) => new(2026, 9, zi);

    private static IntrareAngajat Angajat() => new()
    {
        Marca = 1,
        TipContract = "CONTRACT DE MUNCA",
        Salariu8Ore = true,
        VechimeAni = 0,
        SalariiTarifare = [new SalariuTarifar(new DateOnly(2024, 1, 1), null, 2200)],
    };

    private static ParametriLuna Parametri(SetariCalcul? setari = null) => new()
    {
        Luna = Septembrie,
        Calendar = new CalendarLuniVineri(),
        Fiscal = new ParametriFiscali { DeducerePersonala = LegeTest.Deducere },
        ProcentSporNoapte = 25,
        Setari = setari ?? new SetariCalcul { TipSporCovidZile = 26, TipSporCovidGarzi = 27 },
    };

    private static SporAngajat Spor(int tip, string mod, decimal procent = 0, decimal valoare = 0, long id = 100) => new()
    {
        SporId = id,
        Tip = tip,
        ModCalcul = mod,
        Procent = procent,
        Valoare = valoare,
        DeLa = new DateOnly(2025, 1, 1),
        PanaLa = new DateOnly(2099, 12, 31),
    };

    private static readonly Concediu DouaZileCO = new(Zi(7), Zi(8), 2, TipConcediu.Odihna, true);

    [Fact]
    public void Spor_suma_fixa_peste_50_se_plateste_si_in_concediul_de_odihna()
    {
        var a = Angajat() with { Sporuri = [Spor(81, "Suma fixa", valoare: 440)], Concedii = [DouaZileCO] };
        var r = CalculSalariu.Calculeaza(a, Parametri());

        Assert.Equal(20m, r.ZileLucrate);
        Assert.Equal(400m, r.Spor2);            // 440 / 22 × 20 zile lucrate
        Assert.Equal(240m, r.IndemnizatieCO);   // 2 × 100 salariu + 2 × 20 spor
    }

    [Fact]
    public void Spor_procentual_sub_50_se_plateste_doar_pe_zilele_lucrate()
    {
        var a = Angajat() with { Sporuri = [Spor(30, "Procent Salar", procent: 10)], Concedii = [DouaZileCO] };
        var r = CalculSalariu.Calculeaza(a, Parametri());

        Assert.Equal(200m, r.Spor2);            // 10% din 100 lei × 20 zile
        Assert.Equal(200m, r.IndemnizatieCO);   // fără parte de spor
    }

    [Fact]
    public void Spor_CFP_tip_12_se_calculeaza_separat_si_intra_in_concediu()
    {
        var a = Angajat() with { Sporuri = [Spor(12, "Procent Salar", procent: 10)], Concedii = [DouaZileCO] };
        var r = CalculSalariu.Calculeaza(a, Parametri());

        Assert.Equal(200m, r.SporCFP);
        Assert.Equal(0m, r.Spor2);
        Assert.Equal(220m, r.IndemnizatieCO);
    }

    [Fact]
    public void Sporul_Covid_se_plateste_pe_ore_si_anuleaza_sporul_echivalent()
    {
        var covid = Spor(26, "Procent Salar", procent: 75, id: 32) with { NrOre = 16 };
        var conditii = Spor(30, "Procent Salar", procent: 10, id: 12) with { AnulatDeSporCovid = true };
        var r = CalculSalariu.Calculeaza(Angajat() with { Sporuri = [covid, conditii] }, Parametri());

        // Covid: 12,5 lei/oră × 75% × 16 ore = 150. Condiții: 10 lei/zi × 22 = 220.
        // Sporul anulat pentru orele Covid: 1,25 lei/oră × 16 = 20.
        Assert.Equal(150m + 220m - 20m, r.Spor2);
    }

    [Fact]
    public void Sporul_peste_plafon_se_reduce_la_plafon()
    {
        var p = Parametri() with
        {
            PlafonariSporuri = [new PlafonareSpor(15, new DateOnly(2025, 7, 1), new DateOnly(2026, 12, 31), 300)],
        };
        var r = CalculSalariu.Calculeaza(Angajat() with { Sporuri = [Spor(81, "Suma fixa", valoare: 1000, id: 15)] }, p);

        Assert.Equal(300m, r.Spor2);
    }

    [Fact]
    public void Plafonarea_fara_data_de_sfarsit_nu_se_aplica()
    {
        var p = Parametri() with { PlafonariSporuri = [new PlafonareSpor(15, new DateOnly(2025, 7, 1), null, 300)] };
        var r = CalculSalariu.Calculeaza(Angajat() with { Sporuri = [Spor(81, "Suma fixa", valoare: 1000, id: 15)] }, p);

        Assert.Equal(1000m, r.Spor2);
    }

    [Fact]
    public void Sporul_de_doctorat_se_plafoneaza_pe_perioada_din_setari()
    {
        var doctorat = Spor(83, "Suma fixa", valoare: 880) with { Abreviere = "SpDoctorat" };
        var setari = new SetariCalcul { PlafonareDoctorat = new PlafonareDoctorat(new DateOnly(2026, 2, 24), new DateOnly(2026, 12, 31), 500) };

        var r = CalculSalariu.Calculeaza(Angajat() with { Sporuri = [doctorat] }, Parametri(setari));
        Assert.Equal(500m, r.Spor2);

        // Plafonarea începe pe 15: 1–14 cu 880 (10 zile), 15–30 cu 440 (12 zile).
        setari = new SetariCalcul { PlafonareDoctorat = new PlafonareDoctorat(Zi(15), new DateOnly(2026, 12, 31), 440) };
        r = CalculSalariu.Calculeaza(Angajat() with { Sporuri = [doctorat] }, Parametri(setari));
        Assert.Equal(400m + 240m, r.Spor2);
    }

    [Fact]
    public void Contractul_de_garzi_nu_primeste_sporuri_si_ore()
    {
        var a = Angajat() with
        {
            TipContract = "GARZI",
            Sporuri = [Spor(81, "Suma fixa", valoare: 440)],
            OreSpeciale = [new OreSpecialePerioada(Zi(1), Zi(30), 0, 0) { OreNoapte = 10, Ore150 = 4, OreDuble = 8 }],
        };
        var r = CalculSalariu.Calculeaza(a, Parametri());

        Assert.Equal(0m, r.Spor2);
        Assert.Equal(0m, r.SumaNoapte);
        Assert.Equal(0m, r.ValoareOre150);
        Assert.Equal(0m, r.ValoareOreDuble);
    }

    [Fact]
    public void Ore_de_noapte_suplimentare_si_duble()
    {
        var a = Angajat() with
        {
            OreSpeciale = [new OreSpecialePerioada(Zi(1), Zi(30), 0, 0) { OreNoapte = 10, Ore150 = 4, Ore200 = 1, OreDuble = 8 }],
        };
        var r = CalculSalariu.Calculeaza(a, Parametri());

        Assert.Equal(10m, r.OreNoapte);
        Assert.Equal(31m, r.SumaNoapte);          // 12,5 × 25% × 10 = 31,25
        Assert.Equal(88m, r.ValoareOre150);       // 12,5 × 4 × 1,75 = 87,5
        Assert.Equal(25m, r.ValoareOre200);       // 12,5 × 1 × 2
        Assert.Equal(113m, r.SumaOreSuplimentare);
        Assert.Equal(5m, r.OreSuplimentare);
        Assert.Equal(100m, r.ValoareOreDuble);    // 12,5 × 8, procent 100
    }

    /// <summary>
    /// Plata orelor suplimentare vine din parametrii legali, nu din cod (auditul, I15): cu 150% la coloana „150%”,
    /// 12,5 × 4 × 1,5 = 75 de lei în loc de 88.
    /// </summary>
    [Fact]
    public void Procentul_orelor_suplimentare_vine_din_parametri()
    {
        var a = Angajat() with
        {
            OreSpeciale = [new OreSpecialePerioada(Zi(1), Zi(30), 0, 0) { Ore150 = 4, Ore200 = 1 }],
        };
        var r = CalculSalariu.Calculeaza(a, Parametri() with { OreSuplimentare = new ProcenteOreSuplimentare(150, 300, 250) });

        Assert.Equal(75m, r.ValoareOre150);
        Assert.Equal(38m, r.ValoareOre200);       // 12,5 × 1 × 3 = 37,5
    }

    [Fact]
    public void Orele_duble_pot_avea_alta_baza_si_alt_procent()
    {
        var a = Angajat() with
        {
            OreSpeciale = [new OreSpecialePerioada(Zi(1), Zi(30), 0, 0) { OreDuble = 8 }],
            CampuriFisa = new Dictionary<string, decimal> { ["SALT201803"] = 4400 },
        };
        var setari = new SetariCalcul { BazaOreDuble = new ExpresieBaza("SalT201803"), ProcentOreDuble = 150 };
        var r = CalculSalariu.Calculeaza(a, Parametri(setari));

        Assert.Equal(300m, r.ValoareOreDuble);    // 4400 / 22 / 8 × 8 = 200, × 150%

        var necunoscut = new SetariCalcul { BazaOreDuble = new ExpresieBaza("CampInexistent") };
        Assert.Throws<NotSupportedException>(() => CalculSalariu.Calculeaza(a, Parametri(necunoscut)));
    }

    [Fact]
    public void Concediul_de_odihna_neplatit_nu_intra_in_indemnizatie()
    {
        var a = Angajat() with { Concedii = [DouaZileCO with { Platit = false }] };
        var r = CalculSalariu.Calculeaza(a, Parametri());

        Assert.Equal(2, r.ZileConcediuOdihna);
        Assert.Equal(0m, r.IndemnizatieCO);
        Assert.Equal(200m, r.SubPerioade[0].ValoareCONeplatit);
    }

    [Fact]
    public void Concediul_de_odihna_se_plateste_cu_media_din_istoric_daca_e_mai_mare()
    {
        var a = Angajat() with
        {
            Concedii = [DouaZileCO],
            Istoric =
            [
                new LunaIstoric("202609", 99999, 22), // luna de calcul: nu se ia în medie
                new LunaIstoric("202608", 3300, 22),
                new LunaIstoric("202607", 3300, 22),
                new LunaIstoric("202606", 3300, 22),
                new LunaIstoric("202605", 0, 22),     // a patra lună: nu se ia
            ],
        };
        var r = CalculSalariu.Calculeaza(a, Parametri());

        Assert.True(r.IndemnizatieCODinIstoric);
        Assert.Equal(300m, r.IndemnizatieCO);     // 150 lei pe zi × 2 (în loc de 100 × 2)
    }

    [Fact]
    public void Media_din_istoric_mai_mica_nu_schimba_concediul()
    {
        var a = Angajat() with { Concedii = [DouaZileCO], Istoric = [new LunaIstoric("202608", 1100, 22)] };
        var r = CalculSalariu.Calculeaza(a, Parametri());

        Assert.False(r.IndemnizatieCODinIstoric);
        Assert.Equal(200m, r.IndemnizatieCO);
    }

    [Fact]
    public void Concediul_pentru_evenimente_si_zilele_libere_pentru_copii()
    {
        var a = Angajat() with
        {
            Concedii =
            [
                new Concediu(Zi(7), Zi(7), 1, TipConcediu.Evenimente),
                new Concediu(Zi(14), Zi(18), 5, TipConcediu.ZiLiberCopilScoala),
            ],
        };
        var r = CalculSalariu.Calculeaza(a, Parametri());
        Assert.Equal(100m, r.ValoareEvenimente);
        Assert.Equal(375m, r.ValoareZileLibereCopii);   // 100 × 5 × 75%
        Assert.Equal(16m, r.ZileLucrate);

        r = CalculSalariu.Calculeaza(a, Parametri() with { SalariuMediu = 400 });
        Assert.Equal(300m, r.ValoareZileLibereCopii);   // plafon: 75% din 400
    }

    [Fact]
    public void Concediul_de_tip_necunoscut_e_absenta()
    {
        var a = Angajat() with { Concedii = [new Concediu(Zi(7), Zi(8), 2, TipConcediu.Altul)] };
        var r = CalculSalariu.Calculeaza(a, Parametri());

        Assert.Equal(2m, r.Absente);
        Assert.Equal(20m, r.ZileLucrate);
    }

    [Fact]
    public void Primele_din_luna_de_calcul_plus_prima_de_pe_fisa()
    {
        var a = Angajat() with
        {
            Prime = [new Prima(Zi(10), 500), new Prima(new DateOnly(2026, 8, 10), 1000), new Prima(null, 70)],
            Prima2 = 50,
        };
        Assert.Equal(550m, CalculSalariu.Calculeaza(a, Parametri()).Prime);
    }

    [Fact]
    public void Sporul_suplimentar_si_partea_lui_din_concediu()
    {
        var a = Angajat() with { ProcentSporSuplimentar = 10, SporSuplimentarFix = 5, Concedii = [DouaZileCO] };

        var r = CalculSalariu.Calculeaza(a, Parametri());
        Assert.Equal(205m, r.SporSuplimentar);   // 10% din salariul de bază 2000, plus 5
        Assert.Equal(200m, r.IndemnizatieCO);

        r = CalculSalariu.Calculeaza(a, Parametri(new SetariCalcul { SporNoapteSiLaCO = true }));
        Assert.Equal(205m, r.SporSuplimentar);   // 10% din 2200 × 20/22, plus 5
        Assert.Equal(220m, r.IndemnizatieCO);    // plus 10% din cele 2 zile de concediu
    }
}
