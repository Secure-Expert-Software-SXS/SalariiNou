using Salarii.Calcul;
using Salarii.Teste.Calcul;

namespace Salarii.Teste.Audit;

/// <summary>
/// A doua serie de teste ale auditului independent (docs/20-audit.md): cazuri găsite la compararea pas cu pas a motorului
/// cu programul vechi. Ca la <see cref="AuditCazuriLimitaTeste"/>, fiecare test afirmă ce ar trebui să iasă; un test care
/// pică e o constatare din raport. Septembrie 2026: 22 de zile lucrătoare.
/// </summary>
public class AuditCalculTeste(ITestOutputHelper iesire)
{
    private sealed class CalendarLuniVineri : ICalendarLucru
    {
        public bool EsteZiLucratoare(DateOnly zi) => zi.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday);
    }

    private static DateOnly Zi(int zi) => new(2026, 9, zi);

    private static IntrareAngajat Angajat(decimal salariu = 6600) => new()
    {
        Marca = 1,
        TipContract = "CONTRACT DE MUNCA",
        Salariu8Ore = true,
        VechimeAni = 0,
        Cnp = "1800101000000",
        SalariiTarifare = [new SalariuTarifar(new DateOnly(2024, 1, 1), null, salariu)],
        SalariuIncadrare = salariu,
        AreCard = true,
    };

    private static ParametriLuna Parametri(SetariCalcul? setari = null) => new()
    {
        Luna = new DateOnly(2026, 9, 1),
        Calendar = new CalendarLuniVineri(),
        SalariuMediu = 9192,
        ProcentSporNoapte = 25,
        Setari = setari ?? new SetariCalcul(),
        Fiscal = new ParametriFiscali
        {
            SalariuMinim = 4325,
            SalariuMinimStudiiSuperioare = 4325,
            ProcentCas = 25,
            ProcentCass = 10,
            ProcentCam = 2.25m,
            GrilaImpozit = [new TransaImpozit(0, 999_999_999, 0.10m)],
            DeducerePersonala = LegeTest.Deducere,
            DeduceriSalariuMinim = LegeTest.SumaNeimpozabila(new DateOnly(2026, 9, 1)),
        },
    };

    private static readonly SetariCalcul NoapteLaMartie2018 = new() { BazaOreNoapte = new ExpresieBaza("SalT201803") };

    /// <summary>
    /// Angajat din 15 septembrie (12 zile lucrătoare din 22), 40 de ore de noapte, baza orelor = salariul din martie 2018
    /// (2.200 lei pe lună). Tariful orar e 2.200 / 22 / 8 = 12,5 lei; sporul de 25% pe 40 de ore = 125 lei.
    /// </summary>
    [Fact(Skip = "Audit I4: de reparat (docs/22-plan-reparatii-audit.md)")]
    public void Orele_de_noapte_ale_celui_angajat_la_mijlocul_lunii_se_platesc_la_tariful_lunii_intregi()
    {
        var a = Angajat(2200) with
        {
            DataAngajare = Zi(15),
            SalariiTarifare = [new SalariuTarifar(Zi(15), null, 2200)],
            OreSpeciale = [new OreSpecialePerioada(Zi(15), Zi(30), 0, 0) { OreNoapte = 40 }],
            CampuriFisa = new Dictionary<string, decimal> { ["SALT201803"] = 2200 },
        };
        var r = CalculSalariu.Calculeaza(a, Parametri(NoapteLaMartie2018));
        iesire.WriteLine($"angajat din 15: zile lucrate {r.ZileLucrate}, ore de noapte plătite {r.SumaNoapte}");
        Assert.Equal(125m, r.SumaNoapte);
    }

    /// <summary>Șef de secție cu indemnizație de conducere în sumă fixă, 500 lei pe lună: trebuie să o primească.</summary>
    [Fact(Skip = "Audit I9: așteaptă răspunsul specialistului (docs/10, întrebarea 61); până atunci, suma fixă nu se primește la salvare")]
    public void Indemnizatia_de_conducere_in_suma_fixa_se_plateste()
    {
        var a = Angajat() with { SporuriBaza = [new SporBaza(TipSporBaza.IndemnizatieConducere, SumaFixa: true, Procent: 0, Valoare: 500, null, null)] };
        var r = CalculSalariu.Calculeaza(a, Parametri());
        iesire.WriteLine($"conducere sumă fixă 500: indemnizație {r.IndemnizatieConducere}, salariu de bază {r.SalariuBaza}, brut {r.VenitBrut}");
        Assert.Equal(500m, r.IndemnizatieConducere);
    }

    /// <summary>
    /// O sumă fixă de pe fișă (300 lei) intră în venitul brut o singură dată, și când salariul se schimbă pe 15 ale lunii.
    /// </summary>
    [Fact]
    public void Suma_fixa_de_pe_fisa_intra_o_singura_data_cand_salariul_se_schimba_in_luna()
    {
        var doua = Angajat() with
        {
            SalariiTarifare = [new SalariuTarifar(new DateOnly(2024, 1, 1), Zi(14), 6600), new SalariuTarifar(Zi(15), null, 6600)],
        };
        var fara = CalculSalariu.Calculeaza(doua, Parametri());
        var cu = CalculSalariu.Calculeaza(doua with { SumCmp1802 = 300 }, Parametri());
        iesire.WriteLine($"brut fără sumă {fara.VenitBrut}, cu 300 lei {cu.VenitBrut}, diferență {cu.VenitBrut - fara.VenitBrut}");
        Assert.Equal(300m, cu.VenitBrut - fara.VenitBrut);
    }

    /// <summary>
    /// Pontaj introdus pe toată luna (3 zile absente, 40 de ore de noapte); apoi salariul se schimbă din 15. Zilele
    /// absente și orele de noapte nu au voie să dispară în tăcere. Programul nu știe în care parte a lunii au fost
    /// (salariul diferă), deci angajatul nu se calculează și mesajul spune cum se împarte pontajul (hotărât cu Andrei,
    /// docs/22-plan-reparatii-audit.md). Împărțit, pontajul dă 19 zile lucrate și orele de noapte plătite.
    /// </summary>
    [Fact]
    public void Pontajul_pe_toata_luna_nu_se_pierde_cand_salariul_se_schimba_in_luna()
    {
        var a = Angajat() with
        {
            SalariiTarifare = [new SalariuTarifar(new DateOnly(2024, 1, 1), Zi(14), 6600), new SalariuTarifar(Zi(15), null, 7000)],
            OreSpeciale = [new OreSpecialePerioada(Zi(1), Zi(30), ZileAbsente: 3, ZileNelucrate: 0) { OreNoapte = 40 }],
            CampuriFisa = new Dictionary<string, decimal> { ["SALT201803"] = 2200 },
        };
        var eroare = Assert.Throws<DateInvalideException>(() => CalculSalariu.Calculeaza(a, Parametri(NoapteLaMartie2018)));
        iesire.WriteLine(eroare.Message);
        Assert.Contains("cuprinde schimbarea de salariu din 15.", eroare.Message);
        Assert.Contains("până pe 14.", eroare.Message);

        var impartit = a with
        {
            OreSpeciale =
            [
                new OreSpecialePerioada(Zi(1), Zi(14), ZileAbsente: 1, ZileNelucrate: 0) { OreNoapte = 20 },
                new OreSpecialePerioada(Zi(15), Zi(30), ZileAbsente: 2, ZileNelucrate: 0) { OreNoapte = 20 },
            ],
        };
        var r = CalculSalariu.Calculeaza(impartit, Parametri(NoapteLaMartie2018));
        Assert.Equal(19m, r.ZileLucrate);
        Assert.True(r.SumaNoapte > 0, "Orele de noapte au dispărut.");
    }

    /// <summary>30 de zile absente într-o lună cu 22 de zile lucrătoare: programul trebuie să refuze, nu să scadă din alte drepturi.</summary>
    [Fact]
    public void Mai_multe_absente_decat_zilele_lunii_nu_dau_zile_lucrate_negative()
    {
        var a = Angajat() with { OreSpeciale = [new OreSpecialePerioada(Zi(1), Zi(30), ZileAbsente: 30, ZileNelucrate: 0)] };
        RezultatCalcul? r = null;
        var eroare = Record.Exception(() => r = CalculSalariu.Calculeaza(a, Parametri()));
        iesire.WriteLine(eroare is null ? $"30 de absențe: zile lucrate {r!.ZileLucrate}, salariu de bază {r.SalariuBaza}, brut {r.VenitBrut}" : $"refuzat: {eroare.Message}");
        Assert.True(eroare is not null || r!.ZileLucrate >= 0, $"Zile lucrate {r?.ZileLucrate}, salariu de bază {r?.SalariuBaza}.");
    }

    /// <summary>„Diferență de impozit” de 50 lei scrisă la „Alte sume” (ecranul spune „se adaugă la impozitul calculat”).</summary>
    [Fact]
    public void Diferenta_de_impozit_scrisa_de_mana_se_adauga_la_impozit()
    {
        var fara = CalculSalariu.Calculeaza(Angajat(), Parametri());
        var cu = CalculSalariu.Calculeaza(Angajat() with { ImpozitDiferenta = 50 }, Parametri());
        iesire.WriteLine($"impozit fără diferență {fara.Contributii.Impozit}, cu diferență de 50 lei {cu.Contributii.Impozit}");
        Assert.Equal(fara.Contributii.Impozit + 50, cu.Contributii.Impozit);
    }

    /// <summary>
    /// Aceeași diferență de 50 lei pe primul din două contracte ale aceleiași persoane: impozitul total crește tot cu 50 de
    /// lei (o singură dată), iar al doilea contract nu o mai adună.
    /// </summary>
    [Fact]
    public void Diferenta_de_impozit_la_cumul_pe_CNP_intra_o_singura_data()
    {
        IntrareAngajat Contract(long marca, string loc, decimal diferenta) => Angajat() with
        {
            Marca = marca, TipLocMunca = loc, Cnp = "1800101400016", ImpozitDiferenta = diferenta,
        };
        decimal Total(decimal diferenta) => CalculLuna.Calculeaza(
            [Contract(1, "PRINCIPAL", diferenta), Contract(2, "SECUNDAR", 0)], Parametri(), cumulPeCnp: true)
            .Rezultate.Sum(r => r.Contributii.Impozit);
        iesire.WriteLine($"impozit total pe două contracte: fără diferență {Total(0)}, cu 50 lei {Total(50)}");
        Assert.Equal(Total(0) + 50, Total(50));
    }

    /// <summary>La contractul doar pentru gărzi, orele de noapte nu se plătesc (pe fișă apar 0), deci nici în venitul brut nu au ce căuta.</summary>
    [Fact]
    public void La_contractul_de_garzi_orele_care_apar_zero_nu_intra_in_venitul_brut()
    {
        var a = Angajat(2200) with
        {
            TipContract = "GARZI",
            OreSpeciale = [new OreSpecialePerioada(Zi(1), Zi(30), 0, 0) { OreNoapte = 10 }],
            CampuriFisa = new Dictionary<string, decimal> { ["SALT201803"] = 2200 },
        };
        var r = CalculSalariu.Calculeaza(a, Parametri(NoapteLaMartie2018));
        iesire.WriteLine($"contract de gărzi cu 10 ore de noapte: pe fișă {r.SumaNoapte}, venit brut {r.VenitBrut}");
        Assert.Equal(0m, r.SumaNoapte);
        Assert.Equal(0m, r.VenitBrut);
    }
}
