using System.IO.Compression;
using Salarii.Import.Dbf;

namespace Salarii.Import;

/// <summary>De unde se citesc tabelele programului vechi: un dosar sau o arhivă ZIP.</summary>
public interface ISursaDbf
{
    /// <summary>Tabelul de la calea dată (relativă la dosarul programului, ex. „Data/Model/fispers.dbf”), cu memo-urile
    /// din fișierul .fpt alăturat; null dacă lipsește. Literele mari/mici din nume nu contează (în FoxPro variază).</summary>
    DbfTabel? Citeste(string caleRelativa);

    /// <summary>Mesajul pentru un tabel obligatoriu care lipsește.</summary>
    string Lipseste(string caleRelativa);
}

/// <summary>Dosarul programului vechi (cel cu Inchlun.dbf și dosarul Data), pe disc.</summary>
public sealed class DosarDbf(string dataDir) : ISursaDbf
{
    public DbfTabel? Citeste(string caleRelativa)
    {
        var director = dataDir;
        var bucati = caleRelativa.Split('/');
        for (int i = 0; i < bucati.Length; i++)
        {
            bool ultima = i == bucati.Length - 1;
            var gasit = (ultima ? Directory.EnumerateFiles(director) : Directory.EnumerateDirectories(director))
                .FirstOrDefault(p => string.Equals(Path.GetFileName(p), bucati[i], StringComparison.OrdinalIgnoreCase));
            if (gasit is null)
            {
                return null;
            }
            director = gasit;
        }
        return DbfTabel.Citeste(director);
    }

    public string Lipseste(string caleRelativa) => $"Nu găsesc {caleRelativa} în {dataDir}.";
}

/// <summary>Arhiva greșită: nu e ZIP, e stricată sau nu are dosarul programului vechi. Mesajul e pentru utilizator.</summary>
public sealed class ArhivaInvalidaException(string mesaj) : Exception(mesaj);

/// <summary>
/// Arhiva ZIP cu dosarul programului vechi, citită direct, fără să se scrie pe disc. Dosarul se găsește după
/// Data/Model/fispers.dbf (oriunde în arhivă; dacă sunt mai multe copii, de ex. și istoricul, se ia cea mai de sus).
/// Se citesc doar tabelele cerute, fiecare cu o limită de mărime, ca o arhivă greșită să nu umple memoria.
/// </summary>
public sealed class ArhivaDbf : ISursaDbf, IDisposable
{
    /// <summary>Cel mai mare tabel acceptat (despachetat).</summary>
    public const long MarimeMaximaFisier = 1L << 30;

    /// <summary>Cel mult atâtea fișiere în arhivă.</summary>
    public const int NumarMaximIntrari = 50_000;

    private const string Reper = "data/model/fispers.dbf";
    private readonly ZipArchive _arhiva;
    private readonly Dictionary<string, ZipArchiveEntry> _fisiere;

    private ArhivaDbf(ZipArchive arhiva, Dictionary<string, ZipArchiveEntry> fisiere)
    {
        _arhiva = arhiva;
        _fisiere = fisiere;
    }

    /// <param name="zip">Arhiva (un flux care se poate parcurge înainte și înapoi); rămâne deschisă.</param>
    public static ArhivaDbf Deschide(Stream zip)
    {
        ZipArchive arhiva;
        try
        {
            arhiva = new ZipArchive(zip, ZipArchiveMode.Read, leaveOpen: true);
        }
        catch (InvalidDataException)
        {
            throw new ArhivaInvalidaException("Fișierul ales nu e o arhivă ZIP sau e stricat. Strângeți din nou dosarul programului vechi într-o arhivă ZIP.");
        }

        // Dosarul programului vechi are câteva sute de fișiere (cu istoricul lunilor, câteva mii); o arhivă cu sute de mii
        // de intrări nu e a lui și doar ar ține serverul ocupat (auditul, M-10).
        if (arhiva.Entries.Count > NumarMaximIntrari)
        {
            arhiva.Dispose();
            throw new ArhivaInvalidaException($"Arhiva are prea multe fișiere ({arhiva.Entries.Count}) pentru dosarul programului vechi. " +
                "Strângeți în arhivă doar dosarul programului.");
        }
        var intrari = arhiva.Entries.Where(e => e.Name.Length > 0).Select(e => (Cale: Normalizeaza(e.FullName), Intrare: e)).ToList();
        var radacina = intrari.Select(e => e.Cale).Where(c => c.EndsWith(Reper, StringComparison.Ordinal))
            .Select(c => c[..^Reper.Length])
            .Where(r => r.Length == 0 || r.EndsWith('/'))
            .OrderBy(r => r.Count(ch => ch == '/')).ThenBy(r => r.Length)
            .FirstOrDefault();
        if (radacina is null)
        {
            arhiva.Dispose();
            throw new ArhivaInvalidaException("În arhivă nu e dosarul de date al programului vechi (lipsește Data/Model/fispers.dbf). " +
                "Strângeți în arhivă tot dosarul programului: cel care conține fișierul Inchlun.dbf și dosarul Data.");
        }
        var fisiere = new Dictionary<string, ZipArchiveEntry>(StringComparer.Ordinal);
        foreach (var (cale, intrare) in intrari.Where(e => e.Cale.StartsWith(radacina, StringComparison.Ordinal)))
        {
            fisiere.TryAdd(cale[radacina.Length..], intrare);
        }
        return new ArhivaDbf(arhiva, fisiere);
    }

    public DbfTabel? Citeste(string caleRelativa)
    {
        string cale = Normalizeaza(caleRelativa);
        if (!_fisiere.TryGetValue(cale, out var dbf))
        {
            return null;
        }
        byte[]? memo = _fisiere.TryGetValue(Path.ChangeExtension(cale, ".fpt"), out var fpt) ? Octeti(fpt) : null;
        return DbfTabel.Citeste(Octeti(dbf), Path.GetFileNameWithoutExtension(dbf.Name), memo);
    }

    public string Lipseste(string caleRelativa) =>
        $"În arhivă lipsește fișierul {caleRelativa} al programului vechi. Strângeți în arhivă tot dosarul programului, nu doar o parte din el.";

    public void Dispose() => _arhiva.Dispose();

    private static string Normalizeaza(string cale) => cale.Replace('\\', '/').ToLowerInvariant();

    private static byte[] Octeti(ZipArchiveEntry e)
    {
        if (e.Length > MarimeMaximaFisier)
        {
            throw new ArhivaInvalidaException($"Fișierul {e.FullName} din arhivă e prea mare ({e.Length / (1 << 20)} MB) pentru un tabel al programului vechi.");
        }
        try
        {
            using var s = e.Open();
            var octeti = new byte[e.Length];
            s.ReadExactly(octeti);
            // Arhiva spune o mărime și conține mai mult: e stricată sau făcută să păcălească.
            if (s.ReadByte() != -1)
            {
                throw new ArhivaInvalidaException($"Fișierul {e.FullName} din arhivă e stricat.");
            }
            return octeti;
        }
        catch (Exception ex) when (ex is InvalidDataException or EndOfStreamException or NotSupportedException)
        {
            throw new ArhivaInvalidaException($"Fișierul {e.FullName} din arhivă nu se poate citi (arhiva e stricată sau are parolă).");
        }
    }
}
