using Salarii.Date;
using Salarii.Domeniu;

namespace Salarii.Teste.Date;

/// <summary>
/// Auditul, U6: un parametru legal fără valoare în lună dă un mesaj pentru contabil (ce lipsește, pentru ce lună, unde se
/// completează), nu „a apărut o problemă în program”.
/// </summary>
public sealed class ParametruLipsaTeste
{
    [Fact]
    public void Mesajul_spune_ce_lipseste_si_unde_se_completeaza()
    {
        // Deducerea personală are o parte din grilă, dar nu și pasul de venit.
        var p = new Dictionary<string, decimal>
        {
            [CoduriParametri.DeducereProcent0Persoane] = 20,
            [CoduriParametri.DeducereProcent1Persoana] = 25,
            [CoduriParametri.DeducereProcent2Persoane] = 30,
            [CoduriParametri.DeducereProcent3Persoane] = 35,
            [CoduriParametri.DeducereProcent4Persoane] = 45,
        };
        var e = Assert.Throws<ParametruLegalLipsaException>(() => DeducereDinParametri.Regula(p, new DateOnly(2026, 10, 1)));
        string denumire = DefinitiiParametri.Denumire(CoduriParametri.DeducerePasVenit);
        Assert.NotEqual(CoduriParametri.DeducerePasVenit, denumire);
        Assert.Contains($"„{denumire}” pentru luna 10.2026", e.Message);
        Assert.Contains("Setări, Parametri legali", e.Message);
        // Rămâne o InvalidOperationException, ca D112 de la calculul lunii s-o arate ca problemă.
        Assert.IsAssignableFrom<InvalidOperationException>(e);
    }
}
