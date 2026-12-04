using Salarii.Domeniu;

namespace Salarii.Import;

/// <summary>
/// Găsește dosarul cu copia pseudonimizată a datelor: variabila de mediu DATA_DIR,
/// altfel linia DATA_DIR=... din .env.local (căutat în dosarul curent și în părinții lui).
/// </summary>
public static class CaleDate
{
    public static string? Gaseste() => ConfigurareLocala.Valoare("DATA_DIR");

    /// <summary>Caută .env.local începând din <paramref name="pornire"/> și urcând spre rădăcină.</summary>
    public static string? DinFisierEnv(string pornire) => ConfigurareLocala.DinFisierEnv(pornire, "DATA_DIR");
}
