using Salarii.Calcul;

namespace Salarii.Teste.Calcul;

/// <summary>
/// Vărsământul pentru persoanele cu handicap neîncadrate (Legea 448/2006, art. 78; Ordinul ANPDPD 1001/2022), cu sume
/// socotite de mână. Septembrie 2026 are 30 de zile și începe marți; august 2026 începe sâmbătă.
/// </summary>
public class FondHandicapTeste
{
    private static readonly DateOnly Septembrie = new(2026, 9, 1);
    private static readonly ParametriFondHandicap Lege = new(ProcentAngajati: 4, PragAngajati: 50, ProcentSalariuMinim: 100, SalariuMinim: 4325);

    private sealed class CalendarLuniVineri : ICalendarLucru
    {
        public bool EsteZiLucratoare(DateOnly zi) => zi.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday);
    }

    private static ContractFondHandicap Contract(long marca, bool cuHandicap = false, decimal norma = 1, DateOnly? angajare = null,
        DateOnly? incetare = null, params Perioada[] suspendari) => new()
    {
        Marca = marca,
        PersoanaId = marca,
        DataAngajare = angajare ?? new DateOnly(2020, 1, 1),
        DataIncetare = incetare,
        CuHandicap = cuHandicap,
        Norme = [new NormaContract(new DateOnly(2020, 1, 1), norma)],
        Suspendari = suspendari,
    };

    private static RezultatFondHandicap Calculeaza(DateOnly luna, IEnumerable<ContractFondHandicap> contracte) =>
        CalculFondHandicap.Calculeaza(luna, contracte, new CalendarLuniVineri(), Lege);

    [Fact]
    public void Locurile_neocupate_au_doua_zecimale_si_se_platesc_cu_salariul_minim()
    {
        // 60 de angajați toată luna, unul cu handicap: 60 × 4% = 2,40 locuri; 2,40 − 1 = 1,40 × 4.325 = 6.055 lei.
        var r = Calculeaza(Septembrie, Enumerable.Range(1, 60).Select(i => Contract(i, cuHandicap: i == 1)));

        Assert.Equal(30, r.ZileLuna);
        Assert.Equal(60m, r.NumarMediuAngajati);
        Assert.Equal(1m, r.NumarMediuCuHandicap);
        Assert.False(r.SubPrag);
        Assert.Equal(2.40m, r.LocuriObligatorii);
        Assert.Equal(1.40m, r.LocuriNeocupate);
        Assert.Equal(6055m, r.Suma);
        Assert.All(r.Randuri, x => Assert.Equal(1m, x.Echivalent));
    }

    [Fact]
    public void Procentul_nu_se_rotunjeste_la_loc_intreg()
    {
        // 262 de angajați toată luna și unul 14 zile: (262 × 30 + 14) / 30 = 262,4667 → 262,47; × 4% = 10,4988 → 10,50
        // locuri (programul vechi rotunjea la 10). 10,50 × 4.325 = 45.412,50 → 45.413 lei.
        var contracte = Enumerable.Range(1, 262).Select(i => Contract(i))
            .Append(Contract(999, incetare: new DateOnly(2026, 9, 14)));
        var r = Calculeaza(Septembrie, contracte);

        Assert.Equal(262.47m, r.NumarMediuAngajati);
        Assert.Equal(10.50m, r.LocuriObligatorii);
        Assert.Equal(45413m, r.Suma);
    }

    [Fact]
    public void Sub_50_de_angajati_nu_exista_obligatia()
    {
        // 48 cu normă întreagă și 3 cu jumătate de normă: 51 de persoane, dar numărul mediu e 48 + 1,5 = 49,50, sub prag.
        var contracte = Enumerable.Range(1, 48).Select(i => Contract(i))
            .Concat([Contract(100, norma: 0.5m), Contract(101, norma: 0.5m), Contract(102, norma: 0.5m)]);
        var r = Calculeaza(Septembrie, contracte);

        Assert.Equal(49.50m, r.NumarMediuAngajati);
        Assert.True(r.SubPrag);
        Assert.Equal(0m, r.LocuriObligatorii);
        Assert.Equal(0m, r.Suma);
    }

    [Fact]
    public void Cei_cu_fractiune_de_norma_se_numara_proportional()
    {
        var r = Calculeaza(Septembrie, [Contract(1), Contract(2, norma: 0.5m), Contract(3, norma: 0.75m)]);

        var dupaMarca = r.Randuri.ToDictionary(x => x.Marca);
        Assert.Equal(30m, dupaMarca[1].ZileNorma);
        Assert.Equal(15m, dupaMarca[2].ZileNorma);
        Assert.Equal(22.5m, dupaMarca[3].ZileNorma);
        Assert.Equal(2.25m, r.NumarMediuAngajati);
    }

    [Fact]
    public void In_zilele_libere_se_ia_ziua_lucratoare_dinainte()
    {
        var r = Calculeaza(Septembrie,
        [
            // Ultima zi vineri 11: nu se numără sâmbătă 12 și duminică 13 (contractul nu mai există) → 11 zile.
            Contract(1, incetare: new DateOnly(2026, 9, 11)),
            // Angajat sâmbătă 5: sâmbăta și duminica iau vinerea 4, când nu era angajat → de luni 7: 24 de zile.
            Contract(2, angajare: new DateOnly(2026, 9, 5)),
            // Fără plată luni 14 – vineri 18: și weekendul de după (19, 20) ia vinerea 18, deci 30 − 7 = 23 de zile.
            Contract(3, suspendari: new Perioada(new DateOnly(2026, 9, 14), new DateOnly(2026, 9, 18))),
            // Ultima zi sâmbătă 12 (zi liberă): „cu excepția celor al căror contract a încetat în acea zi” → 11 zile.
            Contract(4, incetare: new DateOnly(2026, 9, 12)),
            // Angajat luni 7 și plecat miercuri 30: 24 de zile (ziua angajării și ultima zi se numără).
            Contract(5, angajare: new DateOnly(2026, 9, 7), incetare: new DateOnly(2026, 9, 30)),
        ]);

        var zile = r.Randuri.ToDictionary(x => x.Marca, x => x.Zile);
        Assert.Equal(11, zile[1]);
        Assert.Equal(24, zile[2]);
        Assert.Equal(23, zile[3]);
        Assert.Equal(11, zile[4]);
        Assert.Equal(24, zile[5]);
    }

    [Fact]
    public void Luna_care_incepe_intr_o_zi_libera_se_uita_la_ziua_lucratoare_din_luna_dinainte()
    {
        // August 2026 începe sâmbătă: 1 și 2 iau vineri 31 iulie. Cine era în concediu fără plată pe 31 iulie nu se numără
        // nici pe 1 și 2 august (29 de zile din 31); cine a fost angajat sâmbătă 1 august se numără de luni 3 (29 de zile).
        var august = new DateOnly(2026, 8, 1);
        var r = Calculeaza(august,
        [
            Contract(1, suspendari: new Perioada(new DateOnly(2026, 7, 20), new DateOnly(2026, 7, 31))),
            Contract(2, angajare: august),
            Contract(3),
        ]);

        var zile = r.Randuri.ToDictionary(x => x.Marca, x => x.Zile);
        Assert.Equal(31, r.ZileLuna);
        Assert.Equal(29, zile[1]);
        Assert.Equal(29, zile[2]);
        Assert.Equal(31, zile[3]);
    }

    [Fact]
    public void Suspendat_toata_luna_nu_se_numara()
    {
        var r = Calculeaza(Septembrie, [Contract(1), Contract(2, suspendari: new Perioada(new DateOnly(2026, 8, 1), new DateOnly(2027, 1, 31)))]);

        Assert.Equal([1L], r.Randuri.Select(x => x.Marca));
        Assert.Equal(1m, r.NumarMediuAngajati);
    }

    [Fact]
    public void Cu_destui_angajati_cu_handicap_nu_se_plateste_nimic()
    {
        // 100 de angajați, 5 cu handicap: 4 locuri obligatorii, toate ocupate (nu iese o sumă negativă).
        var r = Calculeaza(Septembrie, Enumerable.Range(1, 100).Select(i => Contract(i, cuHandicap: i <= 5)));

        Assert.Equal(4m, r.LocuriObligatorii);
        Assert.Equal(5m, r.NumarMediuCuHandicap);
        Assert.Equal(0m, r.LocuriNeocupate);
        Assert.Equal(0m, r.Suma);
    }
}
