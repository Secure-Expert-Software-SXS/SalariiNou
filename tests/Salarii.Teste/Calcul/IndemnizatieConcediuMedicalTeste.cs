using Salarii.Calcul;

namespace Salarii.Teste.Calcul;

/// <summary>Baza de calcul, procentul și indemnizația pe zi a unui certificat medical, cu valori socotite de mână.</summary>
public sealed class IndemnizatieConcediuMedicalTeste
{
    private static readonly DateOnly Octombrie = new(2026, 10, 1);
    private const decimal SalariuMinim = 4050;

    private static LunaBazaConcediuMedical L(int luniInainte, decimal zileLucratoare, decimal zileLucrate, decimal venit) =>
        new(Octombrie.AddMonths(-luniInainte), zileLucratoare, zileLucrate, venit);

    [Fact]
    public void Sase_luni_intregi_dau_veniturile_lor_si_zilele_lor()
    {
        var istoric = Enumerable.Range(1, 6).Select(i => L(i, 21, 21, 6000)).ToList();
        var b = IndemnizatieConcediuMedical.Baza(istoric, Octombrie, 6, SalariuMinim);
        Assert.Equal(new BazaConcediuMedical(36000, 126, 6), b);
        // 36000 / 126 = 285,714… → 285,71; × 75% = 214,2825 → 214,28.
        Assert.Equal((285.71m, 214.28m), IndemnizatieConcediuMedical.PeZi(b.Baza, b.Zile, 0.75m));
    }

    [Fact]
    public void Zilele_lipsa_se_completeaza_proportional_dintr_o_luna_mai_veche()
    {
        // În ultimele 6 luni sunt 120 de zile lucrătoare, dar luna trecută are doar 10 zile lucrate (restul fără plată):
        // după cele 6 luni (110 zile) mai trebuie 10 zile, luate din luna a 7-a: 10 / 20 × 3000 = 1500.
        var istoric = new List<LunaBazaConcediuMedical> { L(1, 20, 10, 2000) };
        istoric.AddRange(Enumerable.Range(2, 5).Select(i => L(i, 20, 20, 4000)));
        istoric.Add(L(7, 20, 20, 3000));
        var b = IndemnizatieConcediuMedical.Baza(istoric, Octombrie, 6, SalariuMinim);
        Assert.Equal(new BazaConcediuMedical(2000 + 5 * 4000 + 1500, 120, 6), b);
    }

    [Fact]
    public void Angajatul_nou_are_baza_doar_din_lunile_lui()
    {
        // Angajat de două luni: 20 + 22 de zile lucrătoare; în prima lună a lucrat 10 zile.
        var istoric = new[] { L(1, 22, 22, 5000), L(2, 20, 10, 2500) };
        var b = IndemnizatieConcediuMedical.Baza(istoric, Octombrie, 6, SalariuMinim);
        Assert.Equal(new BazaConcediuMedical(7500, 32, 2), b);
    }

    [Fact]
    public void Fara_istoric_baza_e_zero()
    {
        Assert.Equal(new BazaConcediuMedical(0, 0, 0), IndemnizatieConcediuMedical.Baza([], Octombrie, 6, SalariuMinim));
        // Lunile de după începutul certificatului nu intră.
        Assert.Equal(new BazaConcediuMedical(0, 0, 0), IndemnizatieConcediuMedical.Baza([L(0, 21, 21, 6000), L(-1, 21, 21, 6000)], Octombrie, 6, SalariuMinim));
        Assert.Equal((0m, 0m), IndemnizatieConcediuMedical.PeZi(0, 0, 0.75m));
    }

    [Fact]
    public void Venitul_unei_luni_se_plafoneaza_la_12_salarii_minime()
    {
        // 12 × 4050 = 48600 pe lună; la jumătate de lună lucrată, plafonul e pe jumătate (24300).
        Assert.Equal(48600, IndemnizatieConcediuMedical.Baza([L(1, 21, 21, 60000)], Octombrie, 6, SalariuMinim).Baza);
        Assert.Equal(24300, IndemnizatieConcediuMedical.Baza([L(1, 20, 10, 60000)], Octombrie, 6, SalariuMinim).Baza);
    }

    [Fact]
    public void Procentul_vine_din_grila_dupa_durata_sau_din_transa_tipului()
    {
        TransaProcentConcediuMedical[] boalaObisnuita = [new(0, 4, 0.75m), new(5, 9999, 0.75m)];
        GrilaProcentConcediuMedical[] grila =
        [
            new(new(2025, 8, 1), null, 1, 7, 0.55m), new(new(2025, 8, 1), null, 8, 14, 0.65m), new(new(2025, 8, 1), null, 15, 9999, 0.75m),
        ];
        var data = new DateOnly(2026, 10, 5);
        Assert.Equal(0.55m, IndemnizatieConcediuMedical.Procent(boalaObisnuita, grila, data, 0, 5));
        Assert.Equal(0.65m, IndemnizatieConcediuMedical.Procent(boalaObisnuita, grila, data, 0, 10));
        Assert.Equal(0.75m, IndemnizatieConcediuMedical.Procent(boalaObisnuita, grila, data, 0, 20));
        // Continuare: 5 zile anterioare + 5 zile acum = 10 zile.
        Assert.Equal(0.65m, IndemnizatieConcediuMedical.Procent(boalaObisnuita, grila, data, 5, 5));
        // Certificat de dinainte de august 2025: procentul tipului.
        Assert.Equal(0.75m, IndemnizatieConcediuMedical.Procent(boalaObisnuita, grila, new DateOnly(2025, 7, 30), 0, 5));

        // Boala profesională: 100% primele 30 de zile, apoi 80% (după zilele anterioare).
        TransaProcentConcediuMedical[] boalaProfesionala = [new(0, 30, 1.00m), new(31, 9999, 0.80m)];
        Assert.Equal(1.00m, IndemnizatieConcediuMedical.Procent(boalaProfesionala, [], data, 0, 10));
        Assert.Equal(0.80m, IndemnizatieConcediuMedical.Procent(boalaProfesionala, [], data, 40, 10));
    }
}
