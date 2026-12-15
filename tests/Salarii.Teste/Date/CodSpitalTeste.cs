using Salarii.Date;

namespace Salarii.Teste.Date;

public class CodSpitalTeste
{
    [Theory]
    [InlineData("sm_pitesti", true)]
    [InlineData("a1", true)]
    [InlineData("a", false)]
    [InlineData("1abc", false)]
    [InlineData("Spital", false)]
    [InlineData("spital-mare", false)]
    // Refacerea din copie folosește bazele „<baza>_refacere”, iar proba lunară le șterge (auditul, R16).
    [InlineData("pitesti_refacere", false)]
    [InlineData("pitesti_refacere_vechi", false)]
    [InlineData("refacere_pitesti", true)]
    public void Codul_spitalului(string cod, bool valid) => Assert.Equal(valid, CodSpital.EsteValid(cod));
}
