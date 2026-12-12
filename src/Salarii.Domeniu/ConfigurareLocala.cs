namespace Salarii.Domeniu;

/// <summary>
/// Citește o setare: variabila de mediu cu numele dat, altfel linia CHEIE=... din fișierul de setări. Fișierul e, în
/// ordine: cel din variabila <c>SALARII_SETARI</c>; <c>.env.local</c>, căutat în dosarul curent și în părinții lui (pe
/// calculatorul de dezvoltare, ignorat de git); <c>%ProgramData%\Salarii\setari.env</c> (la instalarea pe serverul unui
/// spital, scris de scriptul de instalare). Acolo stau conexiunea la baza de date, cu parola, și dosarul cheilor CNP.
/// </summary>
public static class ConfigurareLocala
{
    /// <summary>Variabila de mediu cu calea fișierului de setări (are întâietate față de celelalte fișiere).</summary>
    public const string VariabilaFisier = "SALARII_SETARI";

    /// <summary>Fișierul de setări al unei instalări pe server.</summary>
    public static string FisierServer =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Salarii", "setari.env");

    public static string? Valoare(string cheie)
    {
        var dinMediu = Environment.GetEnvironmentVariable(cheie);
        if (!string.IsNullOrWhiteSpace(dinMediu))
        {
            return dinMediu.Trim();
        }
        return DinFisierEnv(Directory.GetCurrentDirectory(), cheie);
    }

    /// <summary>
    /// Toate liniile CHEIE=valoare din fișierul de setări (pentru configurarea aplicației web). Un „__” din cheie devine
    /// „:”, ca la variabilele de mediu (ex. <c>Kestrel__Endpoints__Https__Url</c>).
    /// </summary>
    public static Dictionary<string, string?> ToateDinFisierEnv(string pornire) =>
        Fisier(pornire) is { } fisier ? Toate(fisier) : new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

    /// <summary>Toate setările dintr-un fișier de setări dat, cu „__” din chei făcut „:”.</summary>
    public static Dictionary<string, string?> Toate(string fisier)
    {
        var rezultat = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        foreach (var (cheie, valoare) in Linii(fisier))
        {
            rezultat[cheie.Replace("__", ":", StringComparison.Ordinal)] = valoare;
        }
        return rezultat;
    }

    /// <summary>O setare din fișierul de setări (vezi <see cref="Fisier"/>); null dacă lipsește sau e goală.</summary>
    public static string? DinFisierEnv(string pornire, string cheie)
    {
        if (Fisier(pornire) is not { } fisier)
        {
            return null;
        }
        foreach (var (c, valoare) in Linii(fisier))
        {
            if (c == cheie)
            {
                return valoare.Length > 0 ? valoare : null;
            }
        }
        return null;
    }

    /// <summary>Fișierul de setări folosit, pornind din dosarul <paramref name="pornire"/>; null dacă nu există niciunul.</summary>
    public static string? Fisier(string pornire) =>
        Fisier(pornire, Environment.GetEnvironmentVariable(VariabilaFisier), FisierServer);

    /// <summary>
    /// Alegerea fișierului de setări, cu valoarea variabilei <see cref="VariabilaFisier"/> și fișierul serverului date
    /// (pentru teste). O cale din variabilă care nu există nu trimite la alt fișier: lipsa se vede.
    /// </summary>
    public static string? Fisier(string pornire, string? dinVariabila, string fisierServer)
    {
        if (!string.IsNullOrWhiteSpace(dinVariabila))
        {
            return File.Exists(dinVariabila.Trim()) ? dinVariabila.Trim() : null;
        }
        for (var dir = new DirectoryInfo(pornire); dir is not null; dir = dir.Parent)
        {
            var env = Path.Combine(dir.FullName, ".env.local");
            if (File.Exists(env))
            {
                return env;
            }
        }
        return File.Exists(fisierServer) ? fisierServer : null;
    }

    private static IEnumerable<(string Cheie, string Valoare)> Linii(string fisier)
    {
        foreach (var linie in File.ReadLines(fisier))
        {
            var t = linie.Trim();
            int egal = t.IndexOf('=');
            if (!t.StartsWith('#') && egal > 0)
            {
                yield return (t[..egal].Trim(), t[(egal + 1)..].Trim().Trim('"'));
            }
        }
    }
}
