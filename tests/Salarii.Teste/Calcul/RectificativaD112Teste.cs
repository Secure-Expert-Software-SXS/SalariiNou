using Salarii.Calcul.D112;

namespace Salarii.Teste.Calcul;

/// <summary>D112 rectificativă: ce s-a schimbat față de declarația de dinainte și CNP-ul / numele anterioare.</summary>
public class RectificativaD112Teste
{
    private static AsiguratD112 Asigurat(long marca, string cnp, string nume, int asigSO = 1) => new()
    {
        CnpAsig = cnp,
        NumeAsig = nume,
        PrenAsig = "Test",
        DataAng = new DateOnly(2026, 1, 15),
        CasaSn = "IS",
        AsigSO = asigSO,
        Marci = [marca],
    };

    [Fact]
    public void Persoana_se_recunoaste_dupa_marca_iar_CNP_ul_si_numele_vechi_se_trec_drept_anterioare()
    {
        var inainte = new[] { Asigurat(1, "1780312400213", "POPESCU"), Asigurat(2, "2850519400221", "IONESCU"), Asigurat(3, "1821107400247", "GEORGESCU") }
            .Select(RectificativaD112.Declarat).ToList();
        var acum = new[]
        {
            Asigurat(1, "1780312400231", "POPESCU"),
            Asigurat(2, "2850519400221", "IONESCU-POP"),
            Asigurat(4, "2900707400258", "DUMITRESCU"),
        };

        var cu = RectificativaD112.CuDateAnterioare(acum, inainte);
        Assert.Equal(("1780312400213", ""), (cu[0].CnpAnt, cu[0].NumeAnt));
        Assert.Equal(("", "IONESCU", ""), (cu[1].CnpAnt, cu[1].NumeAnt, cu[1].PrenAnt));
        Assert.Equal(("", ""), (cu[2].CnpAnt, cu[2].NumeAnt));

        Assert.Equal(
            [(1L, FelSchimbareD112.CnpCorectat), (2, FelSchimbareD112.NumeCorectat), (3, FelSchimbareD112.Scos), (4, FelSchimbareD112.Adaugat)],
            RectificativaD112.Schimbari(acum, inainte).Select(s => (s.Marca, s.Fel)));
    }

    [Fact]
    public void Amprenta_nu_tine_de_CNP_si_nume_dar_tine_de_restul_datelor()
    {
        var a = Asigurat(1, "1780312400213", "POPESCU");
        Assert.Equal(RectificativaD112.Amprenta(a), RectificativaD112.Amprenta(a with { CnpAsig = "1780312400231", NumeAsig = "ALTUL", CnpAnt = "1780312400213" }));
        Assert.NotEqual(RectificativaD112.Amprenta(a), RectificativaD112.Amprenta(a with { AsigSO = 2 }));

        var inainte = new[] { RectificativaD112.Declarat(a) };
        Assert.Empty(RectificativaD112.Schimbari([a], inainte));
        Assert.Equal([FelSchimbareD112.DateSchimbate], RectificativaD112.Schimbari([a with { CasaSn = "B" }], inainte).Select(s => s.Fel));
    }
}
