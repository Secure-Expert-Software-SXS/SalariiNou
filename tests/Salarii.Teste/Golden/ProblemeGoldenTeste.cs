using Salarii.Calcul;

namespace Salarii.Teste.Golden;

/// <summary>
/// Problemele semnalate la calculul pentru toți angajații (septembrie 2026). Programul vechi nu păstrează lista lui,
/// deci se pot verifica doar consecințele: cu setarea 85 el corecta singur gradațiile, așa că în fișele salvate nu
/// mai poate exista nicio gradație greșită.
/// </summary>
public class ProblemeGoldenTeste(ITestOutputHelper iesire)
{
    [Fact]
    public void Lista_de_probleme_a_lunii()
    {
        var probleme = Golden.CalculeazaLunaSauSari().Probleme;
        foreach (var g in probleme.GroupBy(p => p.Tip))
        {
            iesire.WriteLine($"{g.Key}: {g.Count()}");
        }

        Assert.DoesNotContain(probleme, p => p.Tip == CalculLuna.Tipuri.Gradatie);
        Assert.DoesNotContain(probleme, p => p.Tip == CalculLuna.Tipuri.Necalculat);
        Assert.DoesNotContain(probleme, p => p.Tip == CalculLuna.Tipuri.RestPlataNegativ);
    }
}
