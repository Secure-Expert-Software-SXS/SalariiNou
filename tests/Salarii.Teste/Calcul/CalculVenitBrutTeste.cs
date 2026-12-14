using Salarii.Calcul;

namespace Salarii.Teste.Calcul;

/// <summary>
/// Concedii medicale, gărzi, OUG 63/2023, normă de hrană, penalizări și venit brut, pe exemple construite de mână.
/// Septembrie 2026, luni–vineri lucrătoare: 22 de zile. Salariul de 2.200 lei dă 100 lei pe zi și 12,5 lei pe oră.
/// </summary>
public class CalculVenitBrutTeste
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

    // Ca în CONFCM: tipul 2 (boală obișnuită) – zilele 0–4 ale certificatului (calendaristice) le plătește unitatea,
    // de la a 6-a zi plătesc asigurările. Tipul 9 e același, dar e accident de muncă (FAAMBP).
    private const long BoalaObisnuita = 2;
    private const long AccidentMunca = 9;

    private static ParametriLuna Parametri(SetariCalcul? setari = null) => new()
    {
        Luna = Septembrie,
        Calendar = new CalendarLuniVineri(),
        Fiscal = new ParametriFiscali { DeducerePersonala = LegeTest.Deducere },
        ProcentSporNoapte = 25,
        Setari = setari ?? new SetariCalcul { TipSporCovidZile = 26, TipSporCovidGarzi = 27 },
        ConfigurareConcediiMedicale =
        [
            new TransaConcediuMedical(BoalaObisnuita, 0, 4, "Calendaristice", "Societate"),
            new TransaConcediuMedical(BoalaObisnuita, 5, 9999, "Calendaristice", "Asigurari"),
            new TransaConcediuMedical(AccidentMunca, 0, 4, "Calendaristice", "Societate"),
            new TransaConcediuMedical(AccidentMunca, 5, 9999, "Calendaristice", "Asigurari"),
        ],
        TipuriConcediiMedicale = new Dictionary<long, TipConcediuMedical>
        {
            [BoalaObisnuita] = new(Bass: true, Faambp: false),
            [AccidentMunca] = new(Bass: false, Faambp: true),
        },
        TipuriGarda = new Dictionary<long, TipGarda>
        {
            [1] = new(125, new ExpresieBaza("SalTarifar"), "OreRegLuc"),
            [2] = new(150, new ExpresieBaza("SalTarifar"), "NrMediuOreLucratoare"),
        },
        OreLunareGarda = [new OreLunareGarda(8, 168)],
    };

    private static SetariCalcul Setari(Func<SetariCalcul, SetariCalcul> modifica) =>
        modifica(new SetariCalcul { TipSporCovidZile = 26, TipSporCovidGarzi = 27 });

    /// <summary>Certificat de joi 10 până miercuri 16 septembrie, 80 lei pe zi.</summary>
    private static ConcediuMedical Certificat(long tip = BoalaObisnuita, string cod = "01") =>
        new(Zi(10), Zi(16), 7, cod)
        {
            IdCertificat = 1,
            TipId = tip,
            XDeLa = Zi(10),
            IndemnizatieZilnica = 80,
        };

    private static IntrareAngajat CuCertificat(ConcediuMedical c) =>
        Angajat() with { ConcediiMedicale = [c], ConcediiMedicaleDePlata = [c] };

    // ---------------------------------------------------------------- concedii medicale

    [Fact]
    public void Concediul_medical_se_imparte_intre_unitate_si_asigurari_dupa_transe()
    {
        var r = CalculSalariu.Calculeaza(CuCertificat(Certificat()), Parametri());

        // Ziua 0 = joi 10, 1 = vineri, 2–3 = weekend (numărate, neplătite), 4 = luni 14: unitatea (3 zile lucrătoare).
        // Ziua 5 = marți 15, 6 = miercuri 16: asigurările (2 zile).
        Assert.Equal(3, r.ZileCMUnitate);
        Assert.Equal(2, r.ZileCMAsigurari);
        Assert.Equal(5, r.ZileCMPlatite);
        Assert.Equal(240m, r.CMUnitate);
        Assert.Equal(160m, r.CMAsigurari);
        Assert.Equal(17m, r.ZileLucrate);

        var cm = Assert.Single(r.ConcediiMedicale);
        Assert.Equal(Zi(10), cm.DataStartSume);
        Assert.Equal(5, cm.ZileLc);
        Assert.Equal(3, cm.ZileIndemnizatieAngajator);
        Assert.Equal(2, cm.ZileIndemnizatieBuget);     // BASS: plătit din bugetul asigurărilor
        Assert.Equal(160m, cm.SumaIndemnizatieBuget);
    }

    [Fact]
    public void Concediul_medical_intra_in_venitul_brut_dar_doar_partea_unitatii_in_baza_CAM()
    {
        var r = CalculSalariu.Calculeaza(CuCertificat(Certificat()), Parametri());

        Assert.Equal(1700m, r.VenitBrut1);              // 17 zile lucrate × 100
        Assert.Equal(1700m + 240m + 160m, r.VenitBrut);
        Assert.Equal(1700m + 240m, r.BazaCam);
    }

    [Fact]
    public void In_perioada_din_setarile_156_157_prima_zi_a_certificatului_initial_nu_se_plateste()
    {
        var setari = Setari(s => s with { NeplataZi1DeLa = new DateOnly(2026, 1, 1), NeplataZi1PanaLa = new DateOnly(2026, 12, 31) });
        var r = CalculSalariu.Calculeaza(CuCertificat(Certificat()), Parametri(setari));

        // Se plătește de vineri 11: ziua 0 = vineri, 3 = luni, 4 = marți (unitatea), 5 = miercuri (asigurările).
        Assert.Equal(Zi(11), Assert.Single(r.ConcediiMedicale).DataStartSume);
        Assert.Equal(3, r.ZileCMUnitate);
        Assert.Equal(1, r.ZileCMAsigurari);
        Assert.Equal(240m, r.CMUnitate);
        Assert.Equal(80m, r.CMAsigurari);
    }

    [Fact]
    public void Prima_zi_se_plateste_daca_exista_motiv_de_neretinere()
    {
        var setari = Setari(s => s with { NeplataZi1DeLa = new DateOnly(2026, 1, 1), NeplataZi1PanaLa = new DateOnly(2026, 12, 31) });
        var r = CalculSalariu.Calculeaza(CuCertificat(Certificat() with { MotivNeretinereZi1 = "1" }), Parametri(setari));

        Assert.Equal(Zi(10), Assert.Single(r.ConcediiMedicale).DataStartSume);
        Assert.Equal(5, r.ZileCMPlatite);
    }

    [Fact]
    public void Tipul_exceptat_de_lege_isi_plateste_prima_zi_si_fara_motiv_ales()
    {
        var setari = Setari(s => s with { NeplataZi1DeLa = new DateOnly(2026, 1, 1), NeplataZi1PanaLa = new DateOnly(2026, 12, 31) });
        var p = Parametri(setari);
        p = p with
        {
            TipuriConcediiMedicale = new Dictionary<long, TipConcediuMedical>(p.TipuriConcediiMedicale)
            {
                [BoalaObisnuita] = new(Bass: true, Faambp: false, ScutitNeplataPrimaZi: true),
            },
        };
        var r = CalculSalariu.Calculeaza(CuCertificat(Certificat()), p);

        Assert.Equal(Zi(10), Assert.Single(r.ConcediiMedicale).DataStartSume);
        Assert.Equal(5, r.ZileCMPlatite); // zilele lucrătoare dintre joi 10 și miercuri 16
    }

    [Fact]
    public void Certificatul_in_continuare_numara_si_zilele_certificatului_initial()
    {
        var continuare = Certificat() with { Initial = false, ZileInitiale = 5 };
        var r = CalculSalariu.Calculeaza(CuCertificat(continuare), Parametri());

        // Cu 5 zile anterioare, toate zilele sunt de la a 6-a încolo: le plătesc asigurările.
        Assert.Equal(0, r.ZileCMUnitate);
        Assert.Equal(5, r.ZileCMAsigurari);
        Assert.Equal(5, Assert.Single(r.ConcediiMedicale).ZileAnterioare);
    }

    [Fact]
    public void Accidentul_de_munca_se_trece_separat_de_asigurari()
    {
        var r = CalculSalariu.Calculeaza(CuCertificat(Certificat(AccidentMunca)), Parametri());

        Assert.Equal(0, r.ZileCMAsigurari);
        Assert.Equal(0m, r.CMAsigurari);
        Assert.Equal(2, r.ZileCMAccident);
        Assert.Equal(160m, r.CMAccident);
        Assert.Equal(5, r.ZileCMPlatite);
    }

    [Fact]
    public void Diferentele_de_concediu_medical_se_adauga_la_sume()
    {
        var a = CuCertificat(Certificat()) with { DiferentaCMUnitate = 15, DiferentaCMAsigurari = -10 };
        var r = CalculSalariu.Calculeaza(a, Parametri());

        Assert.Equal(255m, r.CMUnitate);
        Assert.Equal(150m, r.CMAsigurari);
    }

    [Fact]
    public void Concediul_medical_cod_10_plateste_trei_sferturi_din_salariu_si_un_sfert_indemnizatie()
    {
        // Reducerea timpului de lucru cu 1/4: luni 14 – vineri 18 (5 zile lucrătoare), media zilnică 100 lei.
        var c = new ConcediuMedical(Zi(14), Zi(18), 5, "10")
        {
            IdCertificat = 1,
            TipId = BoalaObisnuita,
            XDeLa = Zi(14),
            IndemnizatieZilnica = 0,
            MedieZilnicaBaza = 100,
        };
        var r = CalculSalariu.Calculeaza(CuCertificat(c), Parametri());

        Assert.True(r.AreConcediuMedicalCod10);
        Assert.Equal(22m, r.ZileLucrate);                 // zilele cu cod 10 rămân lucrate
        Assert.Equal(1700m + 375m, r.SalariuBaza);        // 17 zile întregi + 5 zile × 75 lei
        Assert.Equal(125m, r.CMAsigurari);                // 5 zile × 25 lei
        Assert.Equal(5, r.ZileCMCod10);
        Assert.Equal(2200m, r.VenitBrut);
    }

    /// <summary>
    /// Auditul, I12: un certificat cu codul 10 în aceeași lună cu unul obișnuit nu șterge partea de la buget a celuilalt
    /// (160 lei, ca fără codul 10); la buget intră amândouă: 160 + 125 = 285 lei.
    /// </summary>
    [Fact]
    public void Certificatul_cod_10_nu_sterge_suma_de_la_buget_a_celorlalte_certificate()
    {
        var obisnuit = Certificat();
        var cod10 = new ConcediuMedical(Zi(21), Zi(25), 5, "10")
        {
            IdCertificat = 2,
            TipId = BoalaObisnuita,
            XDeLa = Zi(21),
            MedieZilnicaBaza = 100,
        };
        var r = CalculSalariu.Calculeaza(Angajat() with { ConcediiMedicale = [obisnuit, cod10], ConcediiMedicaleDePlata = [obisnuit, cod10] }, Parametri());

        Assert.True(r.AreConcediuMedicalCod10);
        Assert.Equal(240m, r.CMUnitate);
        Assert.Equal(160m + 125m, r.CMAsigurari);
    }

    // ---------------------------------------------------------------- gărzi

    private static Garda Garda(int zi, long tip = 1, decimal ore = 12) => new(Zi(zi), tip, ore);

    [Fact]
    public void Garda_se_plateste_cu_procentul_din_salariul_orar()
    {
        var a = Angajat() with { Garzi = [Garda(10) with { ValoareSuplimentara = 10 }] };
        var r = CalculSalariu.Calculeaza(a, Parametri());

        // 2200 / (8 ore × 22 zile) = 12,5 lei/oră × 12 ore × 125% = 187,5 → 188, plus 10 lei suplimentar.
        var g = Assert.Single(r.GarziCalculate);
        Assert.Equal(188m, g.ValoareCalculata);
        Assert.Equal(198m, r.Garzi);
        Assert.Equal(2200m + 198m, r.VenitBrut1);
    }

    [Fact]
    public void Garda_cu_numar_mediu_de_ore_foloseste_tabelul_de_ore_lunare()
    {
        var r = CalculSalariu.Calculeaza(Angajat() with { Garzi = [Garda(10, tip: 2)] }, Parametri());

        // 2200 / 168 ore × 12 × 150% = 235,71 → 236.
        Assert.Equal(236m, r.Garzi);
    }

    [Fact]
    public void Garda_neplatita_cu_ore_de_penalizare_nu_se_plateste_si_acopera_orele_datorate()
    {
        var setari = Setari(s => s with { GarziNeplatite = new HashSet<long> { 1 }, GarziNeplatiteSuntOrePenalizare = true });
        var a = Angajat() with
        {
            Garzi = [Garda(10, ore: 6)],
            OreSpeciale = [new OreSpecialePerioada(Septembrie, Zi(30), 0, 0) { OrePenalizare = 8 }],
        };
        var r = CalculSalariu.Calculeaza(a, Parametri(setari));

        Assert.Equal(0m, r.Garzi);
        Assert.Equal(0m, Assert.Single(r.GarziCalculate).Valoare);
        Assert.Equal(2m, r.OrePenalizare);              // 8 ore datorate − 6 ore de gardă neplătită
        Assert.Equal(25m, r.SumaPenalizare);            // 2 ore × 12,5 lei
        Assert.Equal(2175m, r.VenitBrut1);
    }

    [Fact]
    public void Garzile_se_calculeaza_cu_salariul_perioadei_in_care_cad()
    {
        var a = Angajat() with
        {
            SalariiTarifare =
            [
                new SalariuTarifar(new DateOnly(2024, 1, 1), Zi(15), 2200),
                new SalariuTarifar(Zi(16), null, 4400),
            ],
            Garzi = [Garda(10), Garda(20)],
        };
        var r = CalculSalariu.Calculeaza(a, Parametri());

        // 12,5 × 12 × 125% = 187,5 → 188; 25 × 12 × 125% = 375.
        Assert.Equal(188m + 375m, r.Garzi);
        Assert.Equal(new[] { 188m, 375m }, r.GarziCalculate.Select(g => g.Valoare));
        // Corectat față de programul vechi (care număra de două ori garda din a doua perioadă în venitul brut):
        // fiecare perioadă are gărzile ei, iar venitul brut le conține o singură dată.
        Assert.Equal(188m, r.SubPerioade[0].Garzi);
        Assert.Equal(375m, r.SubPerioade[1].Garzi);
        Assert.Equal(r.SubPerioade.Sum(p => p.SalariuBaza) + 188m + 375m, r.VenitBrut1);
    }

    [Fact]
    public void Garzile_nu_se_platesc_daca_angajatul_e_toata_luna_fara_plata()
    {
        var a = Angajat() with
        {
            Garzi = [Garda(10)],
            Concedii = [new Concediu(Septembrie, Zi(30), 22, TipConcediu.FaraPlata, false)],
        };
        var r = CalculSalariu.Calculeaza(a, Parametri());

        Assert.Equal(0m, r.Garzi);
    }

    // ---------------------------------------------------------------- OUG 63/2023

    private const string MediciPrimari = "PersonalSpecialitateMedical_MediciPrimariSpecialisti";
    private const string Asistenti = "PersonalSpecialitateMedical_AsistentiTehnicieni";

    [Theory]
    [InlineData(MediciPrimari, 1, 500)]
    [InlineData(MediciPrimari, 2, 1000)]
    [InlineData("PersonalSpecialitateMedical_MediciRezidenti", 1, 250)]
    [InlineData("PersonalSpecialitateMedical_MediciRezidenti", 3, 500)]
    [InlineData("PersonalSpecialitateMedical_BiologiChimistiBiochimisti", 1, 0)]
    [InlineData("PersonalSpecialitateMedical_BiologiChimistiBiochimisti", 2, 500)]
    [InlineData(Asistenti, 2, 0)]
    public void OUG_63_sume_pentru_garzi_dupa_categorie_si_numarul_de_linii(string categorie, int linii, decimal suma)
    {
        var a = Angajat() with
        {
            TipAngajatOug63 = categorie,
            Garzi = Enumerable.Range(0, linii).Select(i => Garda(7 + i) with { NrLiniiOug63 = 1 }).ToList(),
        };
        var r = CalculSalariu.Calculeaza(a, Parametri());

        Assert.Equal(suma, r.Oug63Garzi);
    }

    [Fact]
    public void OUG_63_medicii_primari_fara_alt_contract_nu_primesc_suma_de_garzi_cand_setarea_147_cere_asta()
    {
        var setari = Setari(s => s with { Oug63GarziDoarPersonalUnitate = true });
        var a = Angajat() with { TipAngajatOug63 = MediciPrimari, Garzi = [Garda(7) with { NrLiniiOug63 = 2 }] };

        Assert.Equal(0m, CalculSalariu.Calculeaza(a, Parametri(setari)).Oug63Garzi);
        Assert.Equal(1000m, CalculSalariu.Calculeaza(a with { AreAltContractInUnitate = true }, Parametri(setari)).Oug63Garzi);
    }

    [Fact]
    public void OUG_63_asistentii_primesc_500_proportional_cu_zilele_lucrate_si_concediul_de_odihna()
    {
        var setari = Setari(s => s with { Oug63AsistentiProportional = true });
        var a = Angajat() with
        {
            TipAngajatOug63 = Asistenti,
            Concedii =
            [
                new Concediu(Zi(7), Zi(8), 2, TipConcediu.Odihna, true),
                new Concediu(Zi(21), Zi(23), 3, TipConcediu.FaraPlata, false),
            ],
        };
        var r = CalculSalariu.Calculeaza(a, Parametri(setari));

        // 17 zile lucrate + 2 zile CO = 19 din 22 → 500 × 19 / 22 = 431,82 → 432.
        Assert.Equal(432m, r.Oug63Asistenti);
        Assert.Equal(500m, CalculSalariu.Calculeaza(a, Parametri()).Oug63Asistenti);
    }

    [Theory]
    [InlineData(Asistenti, 2, 200)]
    [InlineData("PersonalSpecialitateMedical_Altul", 5, 300)]
    [InlineData(MediciPrimari, 2, 0)]
    public void OUG_63_zilele_de_repaus_lucrate_se_platesc_cu_100_lei_cel_mult_300(string categorie, int zile, decimal suma)
    {
        var a = Angajat() with
        {
            TipAngajatOug63 = categorie,
            OreSpeciale = [new OreSpecialePerioada(Septembrie, Zi(30), 0, 0) { ZileRepaos = zile }],
        };
        var r = CalculSalariu.Calculeaza(a, Parametri());

        Assert.Equal(suma, r.Oug63ZileRepaus);
    }

    [Fact]
    public void OUG_63_sumele_intra_in_venitul_brut()
    {
        var a = Angajat() with
        {
            TipAngajatOug63 = Asistenti,
            OreSpeciale = [new OreSpecialePerioada(Septembrie, Zi(30), 0, 0) { ZileRepaos = 1 }],
        };
        var r = CalculSalariu.Calculeaza(a, Parametri());

        Assert.Equal(2200m + 500m + 100m, r.VenitBrut1);
    }

    // ---------------------------------------------------------------- normă de hrană

    private static SetariCalcul SetariHrana(bool inVenitBrut = true, bool inBazaCam = false) =>
        Setari(s => s with { NormaHranaLunara = 440, NormaHranaInVenitBrut = inVenitBrut, NormaHranaInBazaCam = inBazaCam });

    [Fact]
    public void Norma_de_hrana_se_da_proportional_cu_zilele_lucrate()
    {
        var a = Angajat() with { Concedii = [new Concediu(Zi(7), Zi(8), 2, TipConcediu.Odihna, true)] };
        var r = CalculSalariu.Calculeaza(a, Parametri(SetariHrana()));

        Assert.Equal(400m, r.NormaHrana);               // 440 × 20 / 22
        Assert.Equal(2200m + 400m, r.VenitBrut1);       // setarea 131: intră în venitul brut
        Assert.Equal(2200m, r.BazaCam);                 // setarea 133 nu e pusă
    }

    [Fact]
    public void Norma_de_hrana_poate_intra_si_in_baza_CAM()
    {
        var r = CalculSalariu.Calculeaza(Angajat(), Parametri(SetariHrana(inVenitBrut: false, inBazaCam: true)));

        Assert.Equal(440m, r.NormaHrana);
        Assert.Equal(2200m, r.VenitBrut1);
        Assert.Equal(2640m, r.BazaCam);
    }

    [Fact]
    public void Norma_de_hrana_manuala_sau_fara_bonuri()
    {
        var manual = CalculSalariu.Calculeaza(Angajat() with { NormaHranaManuala = true, NormaHrana = 123 }, Parametri(SetariHrana()));
        var faraBonuri = CalculSalariu.Calculeaza(
            Angajat() with { FaraBonuri = true, NormaHranaManuala = true, NormaHrana = 123 }, Parametri(SetariHrana()));

        Assert.Equal(123m, manual.NormaHrana);
        Assert.Equal(0m, faraBonuri.NormaHrana);
    }

    // ---------------------------------------------------------------- penalizări și venit brut

    [Fact]
    public void Penalizarea_se_calculeaza_pe_ora_din_venitul_fara_ore_suplimentare()
    {
        var a = Angajat() with
        {
            OreSpeciale = [new OreSpecialePerioada(Septembrie, Zi(30), 0, 0) { OrePenalizare = 8 }],
        };
        var r = CalculSalariu.Calculeaza(a, Parametri());

        Assert.Equal(8m, r.OrePenalizare);
        Assert.Equal(100m, r.SumaPenalizare);           // 2200 / 22 zile / 8 ore × 8 ore
        Assert.Equal(2100m, r.VenitBrut1);
        Assert.Equal(2100m, r.VenitBrut);
    }

    [Fact]
    public void La_functiile_UMF_fara_8_ore_ora_de_penalizare_se_raporteaza_la_dublul_regimului()
    {
        var a = Angajat() with
        {
            FunctieUmf = true,
            Salariu8Ore = false,
            OreSpeciale = [new OreSpecialePerioada(Septembrie, Zi(30), 0, 0) { OrePenalizare = 8 }],
        };
        var r = CalculSalariu.Calculeaza(a, Parametri());

        Assert.Equal(50m, r.SumaPenalizare);
    }

    [Fact]
    public void Venitul_brut_aduna_toate_veniturile_lunii()
    {
        var a = Angajat() with { Premii = 300, Diferente = 50, SumCmp1802 = 7 };
        var r = CalculSalariu.Calculeaza(a, Parametri());

        Assert.Equal(2200m + 300m + 50m + 7m, r.VenitBrut1);
        Assert.Equal(r.VenitBrut1, r.VenitBrut);
        Assert.Equal(r.VenitBrut1, r.BazaCam);
    }
}
