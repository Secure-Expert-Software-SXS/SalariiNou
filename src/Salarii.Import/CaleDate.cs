namespace Salarii.Import;

/// <summary>
/// Găsește dosarul cu copia pseudonimizată a datelor: variabila de mediu DATA_DIR,
/// altfel linia DATA_DIR=... din .env.local (căutat în dosarul curent și în părinții lui).
/// </summary>
public static class CaleDate
{
    public static string? Gaseste()
    {
        var dinMediu = Environment.GetEnvironmentVariable("DATA_DIR");
        if (!string.IsNullOrWhiteSpace(dinMediu))
        {
            return dinMediu.Trim();
        }
        return DinFisierEnv(Directory.GetCurrentDirectory());
    }

    /// <summary>Caută .env.local începând din <paramref name="pornire"/> și urcând spre rădăcină.</summary>
    public static string? DinFisierEnv(string pornire)
    {
        for (var dir = new DirectoryInfo(pornire); dir is not null; dir = dir.Parent)
        {
            var env = Path.Combine(dir.FullName, ".env.local");
            if (!File.Exists(env))
            {
                continue;
            }
            foreach (var linie in File.ReadLines(env))
            {
                var t = linie.Trim();
                if (t.StartsWith('#'))
                {
                    continue;
                }
                int egal = t.IndexOf('=');
                if (egal > 0 && t[..egal].Trim() == "DATA_DIR")
                {
                    var valoare = t[(egal + 1)..].Trim().Trim('"');
                    return valoare.Length > 0 ? valoare : null;
                }
            }
            return null;
        }
        return null;
    }
}
