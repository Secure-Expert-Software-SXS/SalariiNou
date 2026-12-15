using Salarii.Calcul;

namespace Salarii.Teste.Calcul;

/// <summary>
/// Calculul pentru toți angajații: ordinea mărcilor, cumulul pe CNP, angajații cu date greșite și verificările
/// (gradație, spor de vechime, rest de plată negativ). Septembrie 2026, salariul minim 4.000 lei, CAS 25%, CASS 10%.
/// </summary>
public class CalculLunaTeste
{
    private sealed class CalendarLuniVineri : ICalendarLucru
    {
        public bool EsteZiLucratoare(DateOnly zi) => zi.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday);
    }

    // Grila de vechime ca în copia de date: tranșele 0–3, 3–5, 5–10 ani, cu gradațiile 1, 2, 3.
    private static readonly TransaVechime[] Grila =
    [
        new(0, 3, 0) { ProcentInclusInSalariu = 0, GradatieId = 1, GradId = 11 },
        new(3, 5, 0) { ProcentInclusInSalariu = 5, GradatieId = 2, GradId = 12 },
        new(5, 10, 0) { ProcentInclusInSalariu = 10, GradatieId = 3, GradId = 13 },
    ];

    private static ParametriLuna Parametri() => new()
    {
        Luna = new DateOnly(2026, 9, 1),
        Calendar = new CalendarLuniVineri(),
        GrilaVechime = Grila,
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

    private static IntrareAngajat Angajat(long marca, decimal salariu = 5000, string cnp = "") => new()
    {
        Marca = marca,
        Cnp = cnp,
        TipContract = "CONTRACT DE MUNCA",
        Salariu8Ore = true,
        VechimeAni = 1,
        VechimeLuni = 6,
        GradatieId = 1,
        SalariiTarifare = [new SalariuTarifar(new DateOnly(2024, 1, 1), null, salariu)],
        SalariuIncadrare = salariu,
        AreCard = true,
    };

    [Fact]
    public void Angajatii_se_calculeaza_in_ordinea_marcilor()
    {
        var luna = CalculLuna.Calculeaza([Angajat(3), Angajat(1), Angajat(2)], Parametri(), cumulPeCnp: false);

        Assert.Equal([1L, 2L, 3L], luna.Rezultate.Select(r => r.Marca));
        Assert.Empty(luna.Probleme);
    }

    [Fact]
    public void La_cumul_contractul_urmator_vede_contributiile_celui_anterior()
    {
        // Singur, fiecare contract de 3.001 lei ar avea CAS 750 (750,25). Pe CNP: 1.501 în total, deci al doilea 751.
        const string Cnp = "1900101000000";
        var luna = CalculLuna.Calculeaza([Angajat(2, 3001, Cnp), Angajat(1, 3001, Cnp)], Parametri(), cumulPeCnp: true);

        Assert.Equal(750m, luna.Rezultate[0].Contributii.Cas);
        Assert.Equal(751m, luna.Rezultate[1].Contributii.Cas);
    }

    /// <summary>
    /// Trei contracte pe același CNP (auditul, T2): fiecare vede contribuțiile tuturor celor de dinainte, iar totalul e
    /// CAS-ul sumei rotunjit o dată. 3 × 3.001 lei: 750,25 → 750; 1.500,50 → 1.501 (deci 751); 2.250,75 → 2.251 (deci 750).
    /// Un alt CNP calculat între ele nu schimbă nimic.
    /// </summary>
    [Fact]
    public void La_cumul_cu_trei_contracte_al_treilea_vede_ambele_contracte_anterioare()
    {
        const string Cnp = "1900101000000";
        var luna = CalculLuna.Calculeaza(
            [Angajat(3, 3001, Cnp), Angajat(1, 3001, Cnp), Angajat(2, 3001, "2900101000000"), Angajat(4, 3001, Cnp)],
            Parametri(), cumulPeCnp: true);
        var acelasiCnp = luna.Rezultate.Where(r => r.Marca != 2).ToList();

        Assert.Equal([750m, 751m, 750m], acelasiCnp.Select(r => r.Contributii.Cas));
        Assert.Equal(Rotunjire.LaLeu(3 * 3001 * 25m / 100), acelasiCnp.Sum(r => r.Contributii.Cas));
        Assert.Equal(Rotunjire.LaLeu(3 * 3001 * 10m / 100), acelasiCnp.Sum(r => r.Contributii.Cass));
        Assert.Equal(750m, luna.Rezultate.Single(r => r.Marca == 2).Contributii.Cas);
    }

    [Fact]
    public void Fara_setarea_91_contractele_se_calculeaza_separat()
    {
        const string Cnp = "1900101000000";
        var luna = CalculLuna.Calculeaza([Angajat(1, 3001, Cnp), Angajat(2, 3001, Cnp)], Parametri(), cumulPeCnp: false);

        Assert.All(luna.Rezultate, r => Assert.Equal(750m, r.Contributii.Cas));
    }

    [Fact]
    public void Un_angajat_cu_date_gresite_nu_opreste_calculul_celorlalti()
    {
        var gresit = Angajat(2) with
        {
            ConcediiMedicale = [new ConcediuMedical(null, null, 0, "01") { IdCertificat = 1 }],
            ConcediiMedicaleDePlata = [new ConcediuMedical(null, null, 0, "01") { IdCertificat = 1 }],
        };
        var luna = CalculLuna.Calculeaza([Angajat(1), gresit, Angajat(3)], Parametri(), cumulPeCnp: false);

        Assert.Equal([1L, 3L], luna.Rezultate.Select(r => r.Marca));
        var p = Assert.Single(luna.Probleme);
        Assert.Equal(2, p.Marca);
        Assert.Equal(CalculLuna.Tipuri.Necalculat, p.Tip);
    }

    [Fact]
    public void Gradatia_care_nu_corespunde_vechimii_se_semnaleaza()
    {
        var executie = Angajat(1) with { VechimeAni = 4, GradatieId = 1 };            // 3–5 ani: gradația 2
        var conducere = Angajat(2) with { VechimeAni = 6, FunctieConducere = true, GradId = 13, GradatieId = 0 };
        var p = CalculLuna.Calculeaza([executie, conducere], Parametri(), cumulPeCnp: false).Probleme;

        var gradatie = Assert.Single(p);
        Assert.Equal(1, gradatie.Marca);
        Assert.Equal(CalculLuna.Tipuri.Gradatie, gradatie.Tip);
        Assert.Contains("Pentru 4 ani vechime (tranșa 3–5 ani), gradația din încadrare", gradatie.Mesaj);
    }

    [Fact]
    public void Trecerea_intr_o_noua_transa_de_vechime_se_semnaleaza()
    {
        var a = Angajat(1) with { VechimeAni = 5, VechimeLuni = 0, GradatieId = 3 };
        var dejaMarit = a with { Marca = 2, SporVechimeRecalculat = true };
        var p = CalculLuna.Calculeaza([a, dejaMarit], Parametri(), cumulPeCnp: false).Probleme;

        var spor = Assert.Single(p);
        Assert.Equal(1, spor.Marca);
        Assert.Equal(CalculLuna.Tipuri.SporVechime, spor.Tip);
        Assert.Contains("de la 5% la 10%", spor.Mesaj);
    }

    [Fact]
    public void Restul_de_plata_negativ_se_semnaleaza()
    {
        // Rețineri mai mari decât netul (2.965 lei).
        var a = Angajat(1) with { Retineri = [new RetinereAngajat(6, 3000, 0, 0) { ModCalcul = "Suma Fixa" }] };
        var luna = CalculLuna.Calculeaza([a], Parametri(), cumulPeCnp: false);

        Assert.Equal(-35m, luna.Rezultate[0].Plata.SumaCard);
        Assert.Equal(CalculLuna.Tipuri.RestPlataNegativ, Assert.Single(luna.Probleme).Tip);
    }

    [Fact]
    public void Salariul_sub_minim_apare_in_lista_de_probleme()
    {
        var p = CalculLuna.Calculeaza([Angajat(1, 3000)], Parametri(), cumulPeCnp: false).Probleme;

        Assert.Equal(CalculLuna.Tipuri.SalariuSubMinim, Assert.Single(p).Tip);
    }
}
