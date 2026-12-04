namespace Salarii.Domeniu;

/// <summary>
/// Citește o setare a calculatorului de dezvoltare: variabila de mediu cu numele dat, altfel linia CHEIE=... din
/// .env.local (căutat în dosarul curent și în părinții lui). .env.local e ignorat de git: acolo stau calea datelor
/// și conexiunea la baza de date, cu parola.
/// </summary>
public static class ConfigurareLocala
{
    public static string? Valoare(string cheie)
    {
        var dinMediu = Environment.GetEnvironmentVariable(cheie);
        if (!string.IsNullOrWhiteSpace(dinMediu))
        {
            return dinMediu.Trim();
        }
        return DinFisierEnv(Directory.GetCurrentDirectory(), cheie);
    }

    /// <summary>Toate liniile CHEIE=valoare din primul .env.local găsit (pentru configurarea aplicației web).</summary>
    public static Dictionary<string, string?> ToateDinFisierEnv(string pornire)
    {
        var rezultat = new Dictionary<string, string?>(StringComparer.Ordinal);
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
                int egal = t.IndexOf('=');
                if (!t.StartsWith('#') && egal > 0)
                {
                    rezultat[t[..egal].Trim()] = t[(egal + 1)..].Trim().Trim('"');
                }
            }
            break;
        }
        return rezultat;
    }

    /// <summary>Caută .env.local începând din <paramref name="pornire"/> și urcând spre rădăcină.</summary>
    public static string? DinFisierEnv(string pornire, string cheie)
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
                if (egal > 0 && t[..egal].Trim() == cheie)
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
