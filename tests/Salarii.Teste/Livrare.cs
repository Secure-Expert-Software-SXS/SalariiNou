namespace Salarii.Teste;

/// <summary>
/// Sărirea unui test când lipsește ceva de pe calculator (baza de date, copia de date, DUKIntegrator, browserul ...).
/// La livrare (<c>SALARII_LIVRARE=1</c>, pus de <c>tools/pachet.ps1</c>) nu se sare nimic: testul pică, cu motivul, ca un
/// pachet să nu plece la spital cu testul „spital gol” sărit în tăcere (auditul, T4).
/// </summary>
public static class Livrare
{
    public static bool Activa => Environment.GetEnvironmentVariable("SALARII_LIVRARE") == "1";

    public static void SkipWhen(bool conditie, string motiv)
    {
        if (conditie)
        {
            Skip(motiv);
        }
    }

    public static void SkipUnless(bool conditie, string motiv) => SkipWhen(!conditie, motiv);

    public static void Skip(string motiv)
    {
        if (Activa)
        {
            Assert.Fail($"La livrare testele nu se sar: {motiv}");
        }
        Assert.Skip(motiv);
    }
}
