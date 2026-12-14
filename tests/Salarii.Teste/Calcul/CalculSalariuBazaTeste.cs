using Salarii.Calcul;

namespace Salarii.Teste.Calcul;

/// <summary>
/// Teste pe date construite de mână pentru septembrie 2026 (1 septembrie = marți; luni–vineri lucrătoare,
/// deci 22 de zile lucrătoare). Acoperă și situațiile care nu apar în datele reale ale lunii
/// (spor de vechime, indemnizație de conducere, merit, două salarii în aceeași lună).
/// </summary>
public class CalculSalariuBazaTeste
{
    private static readonly DateOnly Septembrie = new(2026, 9, 1);

    private sealed class CalendarLuniVineri : ICalendarLucru
    {
        public bool EsteZiLucratoare(DateOnly zi) => zi.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday);
    }

    private static readonly ICalendarLucru Calendar = new CalendarLuniVineri();

    // Grilă cu procente nenule (în datele reale procentele sunt 0 din 2017).
    private static readonly IReadOnlyList<TransaVechime> Grila =
    [
        new(0, 3, 0), new(3, 5, 5), new(5, 10, 10), new(10, 15, 15), new(15, 20, 20), new(20, 70, 25),
    ];

    private static DateOnly Zi(int zi) => new(2026, 9, zi);

    private static IntrareAngajat Angajat(decimal salariu = 3000, int vechime = 0) => new()
    {
        Marca = 1,
        TipContract = "CONTRACT DE MUNCA",
        Salariu8Ore = true,
        VechimeAni = vechime,
        SalariiTarifare = [new SalariuTarifar(new DateOnly(2024, 1, 1), null, salariu)],
    };

    private static RezultatCalcul Calculeaza(IntrareAngajat a) =>
        CalculSalariu.Calculeaza(a, new ParametriLuna { Luna = Septembrie, Calendar = Calendar, GrilaVechime = Grila, Fiscal = new ParametriFiscali { DeducerePersonala = LegeTest.Deducere } });

    [Theory]
    [InlineData("2.5", "3")]
    [InlineData("-2.5", "-3")]
    [InlineData("2.4999", "2")]
    [InlineData("2283.5", "2284")]
    public void Rotunjirea_la_leu_e_cu_jumatatea_in_sus(string valoare, string asteptat)
    {
        Assert.Equal(decimal.Parse(asteptat, System.Globalization.CultureInfo.InvariantCulture),
            Rotunjire.LaLeu(decimal.Parse(valoare, System.Globalization.CultureInfo.InvariantCulture)));
    }

    [Fact]
    public void Rotunjirea_nu_e_pacalita_de_resturile_impartirii()
    {
        // 4567 / 22 * 11 = 2283,5 exact; în decimal împărțirea lasă 2283,4999…9.
        Assert.Equal(2284m, Rotunjire.LaLeu(4567m / 22 * 11));
        Assert.Equal(100m, Rotunjire.LaLeu(100m / 3 * 3));
    }

    [Fact]
    public void Luna_intreaga_fara_absente()
    {
        var r = Calculeaza(Angajat());
        Assert.Equal(22, r.ZileLucratoareLuna);
        Assert.Equal(22m, r.ZileLucrate);
        Assert.Equal(3000m, r.SalariuTarifar);
        Assert.Equal(3000m, r.SalariuBazaRealizabil);
        Assert.Equal(3000m, r.SalariuBaza);
        Assert.Single(r.SubPerioade);
    }

    [Fact]
    public void Concediul_scade_zilele_lucrate_si_salariul_de_baza()
    {
        var a = Angajat(vechime: 4) with { Concedii = [new Concediu(Zi(7), Zi(8), 2)] };
        var r = Calculeaza(a);
        Assert.Equal(20m, r.ZileLucrate);
        Assert.Equal(3000m, r.SalariuBazaRealizabil);
        Assert.Equal(2727m, r.SalariuBaza);        // 3000 / 22 × 20 = 2727,27
        Assert.Equal(5m, r.ProcentVechime);
        Assert.Equal(136m, r.SporVechime);         // 3000 / 22 × 20 × 5% = 136,36
    }

    [Fact]
    public void Concediul_fara_data_de_sfarsit_o_primeste_din_numarul_de_zile_lucratoare()
    {
        // Vineri 4 + luni 7 + marți 8 = 3 zile lucrătoare.
        var a = Angajat() with { Concedii = [new Concediu(Zi(4), null, 3)] };
        Assert.Equal(19m, Calculeaza(a).ZileLucrate);
    }

    [Fact]
    public void Concediul_medical_cod_10_nu_scade_zile_celelalte_da()
    {
        var a = Angajat() with
        {
            ConcediiMedicale =
            [
                new ConcediuMedical(Zi(14), Zi(15), 2, "01"),
                new ConcediuMedical(Zi(21), Zi(25), 5, "10"),
            ],
        };
        var r = Calculeaza(a);
        Assert.Equal(20m, r.ZileLucrate);
        Assert.True(r.AreConcediuMedicalCod10);
    }

    [Fact]
    public void Absentele_din_ore_speciale_scad_zilele_lucrate()
    {
        var a = Angajat() with { OreSpeciale = [new OreSpecialePerioada(Zi(1), Zi(30), ZileAbsente: 1, ZileNelucrate: 2)] };
        Assert.Equal(19m, Calculeaza(a).ZileLucrate);
    }

    [Fact]
    public void Concediile_suprapuse_opresc_calculul()
    {
        var a = Angajat() with
        {
            Concedii = [new Concediu(Zi(7), Zi(9), 3)],
            ConcediiMedicale = [new ConcediuMedical(Zi(9), Zi(10), 2, "01")],
        };
        var e = Assert.Throws<DateInvalideException>(() => Calculeaza(a));
        Assert.Contains("09.09.2026", e.Message);
    }

    [Fact]
    public void Schimbarea_salariului_in_luna_face_doua_sub_perioade()
    {
        var a = Angajat(vechime: 7) with
        {
            SalariiTarifare =
            [
                new SalariuTarifar(new DateOnly(2026, 1, 1), Zi(14), 3000),
                new SalariuTarifar(Zi(15), null, 3300),
            ],
        };
        var r = Calculeaza(a);
        Assert.Equal(2, r.SubPerioade.Count);
        Assert.Equal([10, 12], r.SubPerioade.Select(s => s.ZileLucratoare));
        Assert.Equal(3164m, r.SalariuTarifar);      // 3000/22×10 + 3300/22×12 = 1363,64 + 1800
        Assert.Equal(3164m, r.SalariuTarifarFisa);   // cu două sub-perioade fișa păstrează valoarea proporțională
        Assert.Equal(3164m, r.SalariuBaza);
        Assert.Equal(10m, r.ProcentVechime);
        // Pe fișă, sporul pe toată luna (136 + 180), cum intră în venitul brut; programul vechi scria doar ultima
        // sub-perioadă (180), deci fișa nu se aduna cu brutul (auditul, I20).
        Assert.Equal([136m, 180m], r.SubPerioade.Select(s => s.SporVechime));
        Assert.Equal(316m, r.SporVechime);
    }

    [Fact]
    public void Angajarea_in_mijlocul_lunii()
    {
        var a = Angajat(3300) with
        {
            DataAngajare = Zi(15),
            SalariiTarifare = [new SalariuTarifar(Zi(15), null, 3300)],
        };
        var r = Calculeaza(a);
        Assert.Equal(12m, r.ZileLucrate);
        Assert.Equal(1800m, r.SalariuTarifar);
        Assert.Equal(1800m, r.SalariuBaza);
        Assert.Equal(3300m, r.SalariuTarifarFisa); // o singură sub-perioadă: fișa arată salariul întreg
    }

    [Fact]
    public void Contractul_de_garzi_nu_are_zile_lucrate_nici_salariu_de_baza()
    {
        var r = Calculeaza(Angajat() with { TipContract = "GARZI" });
        Assert.Equal(0m, r.ZileLucrate);
        Assert.Equal(0m, r.SalariuBaza);
        Assert.Equal(3000m, r.SalariuBazaRealizabil);
    }

    [Fact]
    public void Fara_salariu_in_luna_angajatul_e_neangajat()
    {
        var a = Angajat() with { SalariiTarifare = [new SalariuTarifar(new DateOnly(2020, 1, 1), new DateOnly(2025, 12, 31), 3000)] };
        var r = Calculeaza(a);
        Assert.True(r.Neangajat);
        Assert.False(r.Activ);
        Assert.Equal(0m, r.ZileLucrate);
        Assert.Equal(0m, r.SalariuBaza);
        Assert.Equal(0m, r.SalariuTarifarFisa);
    }

    [Theory]
    [InlineData(true, 600)]   // 3000 / 22 × 20% × 22
    [InlineData(false, 1200)] // fără „salariu pe 8 ore” baza pe zi se dublează
    public void Indemnizatia_de_conducere(bool salariu8Ore, int asteptat)
    {
        var a = Angajat() with
        {
            Salariu8Ore = salariu8Ore,
            SporuriBaza = [new SporBaza(TipSporBaza.IndemnizatieConducere, false, 20, 0, null, null)],
        };
        var r = Calculeaza(a);
        Assert.Equal(asteptat, r.IndemnizatieConducere);
        Assert.Equal(3000m + asteptat, r.SalariuBazaRealizabil);
        Assert.Equal(3000m + asteptat, r.SalariuBaza);
    }

    [Fact]
    public void Salariul_de_merit_pe_toata_luna()
    {
        var a = Angajat() with { SporuriBaza = [new SporBaza(TipSporBaza.SalariuMerit, false, 10, 0, null, null)] };
        Assert.Equal(300m, Calculeaza(a).SalariuMerit);
    }

    [Fact]
    public void Meritul_ia_procentul_din_ultima_zi_lucratoare_a_sub_perioadei()
    {
        // Meritul se termină marți 29; ultima zi lucrătoare (miercuri 30) nu are merit, deci procentul folosit e 0.
        // Așa face programul vechi (procentul rămâne de la ultimul Locate); de discutat cu un specialist.
        var a = Angajat() with { SporuriBaza = [new SporBaza(TipSporBaza.SalariuMerit, false, 10, 0, null, Zi(29))] };
        Assert.Equal(0m, Calculeaza(a).SalariuMerit);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(2, 0)]
    [InlineData(3, 5)]   // egal cu limita de sus a tranșei 0–3: se trece la tranșa următoare
    [InlineData(4, 5)]
    [InlineData(5, 10)]
    [InlineData(25, 25)]
    [InlineData(70, 0)]  // limita de sus a ultimei tranșe: nu mai există tranșă următoare
    [InlineData(71, 0)]
    public void Procentul_sporului_de_vechime(int ani, int procent)
    {
        Assert.Equal(procent, CalculSalariu.ProcentVechime(Grila, ani));
    }
}
