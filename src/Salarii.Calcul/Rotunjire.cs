namespace Salarii.Calcul;

/// <summary>Rotunjirile din programul vechi.</summary>
public static class Rotunjire
{
    /// <summary>
    /// Rotunjire la leu întreg, cu jumătatea în sus (departe de zero), ca <c>Round(x, 0)</c> din FoxPro.
    /// <para>
    /// Înainte de rotunjirea la leu se rotunjește la 9 zecimale: împărțirile (ex. 100 / 3 * 3) lasă resturi
    /// de ordinul 10⁻²⁶ care ar putea muta o valoare exactă de x,5 sub jumătate. FoxPro lucrează cu ~15 cifre
    /// semnificative, deci la sumele de salarii are aceeași precizie de ~10⁻¹⁰; rotunjirea intermediară
    /// nu schimbă nimic altceva.
    /// </para>
    /// </summary>
    public static decimal LaLeu(decimal valoare) =>
        Math.Round(Math.Round(valoare, 9, MidpointRounding.AwayFromZero), 0, MidpointRounding.AwayFromZero);
}
