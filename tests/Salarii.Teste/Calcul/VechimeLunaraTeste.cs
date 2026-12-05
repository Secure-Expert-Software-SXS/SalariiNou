using Salarii.Calcul;

namespace Salarii.Teste.Calcul;

/// <summary>Creșterea vechimii la închiderea lunii (perlucr.vechime), pe cazuri socotite de mână.</summary>
public class VechimeLunaraTeste
{
    private static readonly DateOnly Septembrie = new(2026, 9, 1); // 30 de zile

    [Fact]
    public void Luna_intreaga_adauga_o_luna()
    {
        // 30 de zile lucrate într-o lună de 30 de zile: zilele trec în luni, zilele vechi rămân.
        Assert.Equal(new VechimeMunca(4, 1, 5, 0), VechimeLunara.DupaLuna(new(4, 0, 5, 0), Septembrie, new(2026, 1, 15), null, 0, 0, 8));
    }

    [Fact]
    public void Luna_a_douasprezecea_trece_in_ani()
    {
        Assert.Equal(new VechimeMunca(5, 0, 0, 0), VechimeLunara.DupaLuna(new(4, 11, 0, 0), Septembrie, null, null, 0, 0, 8));
    }

    [Fact]
    public void Zilele_fara_vechime_si_angajarea_in_luna_scad()
    {
        // Angajat pe 11.09: 10 zile dinainte nu se socotesc, plus 5 zile de concediu fără plată → 15 zile.
        Assert.Equal(new VechimeMunca(0, 0, 15, 0), VechimeLunara.DupaLuna(new(0, 0, 0, 0), Septembrie, new(2026, 9, 11), null, 5, 0, 8));
        // 20 de zile + 15 = 35 → o lună (30) și 5 zile.
        Assert.Equal(new VechimeMunca(0, 1, 5, 0), VechimeLunara.DupaLuna(new(0, 0, 20, 0), Septembrie, new(2026, 9, 11), null, 5, 0, 8));
    }

    [Fact]
    public void Incetarea_in_luna_scade_zilele_de_dupa()
    {
        // Încetare pe 20.09: zilele 21–30 (10) nu se socotesc; ziua încetării da.
        Assert.Equal(new VechimeMunca(2, 3, 20, 0), VechimeLunara.DupaLuna(new(2, 3, 0, 0), Septembrie, null, new(2026, 9, 20), 0, 0, 8));
        // Încetat înainte de lună: vechimea nu se schimbă.
        Assert.Equal(new VechimeMunca(2, 3, 0, 0), VechimeLunara.DupaLuna(new(2, 3, 0, 0), Septembrie, null, new(2026, 8, 31), 0, 0, 8));
    }

    [Fact]
    public void Orele_de_garda_fac_zile_la_regimul_de_lucru()
    {
        // 3 ore rămase + 21 de ore de gardă = 24 de ore, la 7 ore pe zi: 3 zile și 3 ore rămase.
        Assert.Equal(new VechimeMunca(1, 1, 3, 3), VechimeLunara.DupaLuna(new(1, 0, 0, 3), Septembrie, null, null, 0, 21, 7));
    }

    [Fact]
    public void Zilele_din_concedii_se_taie_la_marginile_lunii()
    {
        (DateOnly?, DateOnly?)[] concedii = [(new(2026, 8, 25), new(2026, 9, 3)), (new(2026, 9, 28), new(2026, 10, 10)), (null, new(2026, 9, 5))];
        // 1–3.09 (3 zile) și 28–30.09 (3 zile); cel fără dată de început nu se numără.
        Assert.Equal(6, VechimeLunara.ZileInConcedii(concedii, Septembrie));
    }
}
