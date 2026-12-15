using System.IO.Compression;
using System.Text;
using Salarii.Import;

namespace Salarii.Teste.MultiSpital;

/// <summary>
/// Arhiva ZIP a copiei pseudonimizate (DATA_DIR), cum ar trimite-o un spital: dosarul programului într-un dosar al
/// arhivei, cu tabelele din rădăcină și din Data/Model. Se face în dosarul temporar și se șterge la sfârșitul testelor.
/// </summary>
internal static class ArhivaCopie
{
    private static readonly Lazy<string?> Implicita = new(() => CaleDate.Gaseste() is { } d && Directory.Exists(d) ? Construieste(d) : null);

    static ArhivaCopie() => AppDomain.CurrentDomain.ProcessExit += (_, _) => Sterge();

    /// <summary>Șterge arhiva copiei (la sfârșitul testelor pe mai multe spitale și, de siguranță, la ieșire).</summary>
    public static void Sterge()
    {
        if (Implicita.IsValueCreated && Implicita.Value is { } c && File.Exists(c))
        {
            File.Delete(c);
        }
    }

    public static string SauSari()
    {
        Livrare.SkipWhen(Implicita.Value is null, "Copia de date (DATA_DIR) nu e disponibilă pe acest calculator.");
        return Implicita.Value!;
    }

    /// <summary>O arhivă nouă a copiei (de șters de cel care o cere), cu un fișier schimbat.</summary>
    public static string Construieste(string dataDir, Func<string, byte[], byte[]>? schimba = null)
    {
        string cale = Path.Combine(Path.GetTempPath(), $"salarii_test_arhiva_{Guid.NewGuid():N}.zip");
        using var z = ZipFile.Open(cale, ZipArchiveMode.Create);
        var fisiere = Directory.EnumerateFiles(dataDir).Concat(Directory.EnumerateFiles(Path.Combine(dataDir, "Data", "Model")));
        foreach (var f in fisiere)
        {
            string rel = Path.GetRelativePath(dataDir, f).Replace('\\', '/');
            var continut = File.ReadAllBytes(f);
            continut = schimba?.Invoke(rel, continut) ?? continut;
            using var s = z.CreateEntry($"Salarii/{rel}", CompressionLevel.Fastest).Open();
            s.Write(continut);
        }
        return cale;
    }

    /// <summary>Scrie <paramref name="valoare"/> în coloana de text dată, la primul rând al unui DBF.</summary>
    public static byte[] SchimbaCamp(byte[] dbf, string coloana, string valoare)
    {
        var b = (byte[])dbf.Clone();
        int antet = BitConverter.ToUInt16(b, 8), pozitie = 1;
        for (int p = 32; b[p] != 0x0D; p += 32)
        {
            string nume = Encoding.ASCII.GetString(b, p, 11).TrimEnd('\0').Trim();
            int lungime = b[p + 16];
            if (string.Equals(nume, coloana, StringComparison.OrdinalIgnoreCase))
            {
                Encoding.ASCII.GetBytes(valoare.PadRight(lungime)).CopyTo(b, antet + pozitie);
                return b;
            }
            pozitie += lungime;
        }
        throw new ArgumentException($"Tabelul nu are coloana {coloana}.");
    }
}
