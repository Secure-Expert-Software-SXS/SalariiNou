using PdfSharp.Fonts;
using Salarii.Domeniu;

namespace Salarii.Servicii.Documente;

/// <summary>
/// Fontul documentelor PDF, luat de pe calculatorul pe care rulează programul (nu e inclus în program): Arial pe Windows,
/// Liberation Sans sau DejaVu Sans pe Linux (pachetele fonts-liberation, fonts-dejavu). Toate au diacriticele românești
/// (ș, ț cu virgulă). Un alt dosar se poate da în variabila FONTURI_PDF_DIR. Fontul se include în fiecare PDF, deci
/// documentul arată la fel pe orice calculator.
/// </summary>
public sealed class FonturiPdf : IFontResolver
{
    /// <summary>Numele familiei folosit în documente.</summary>
    public const string Familie = "Salarii";

    private static readonly (string Normal, string Aldin)[] Candidati =
    [
        ("arial.ttf", "arialbd.ttf"),
        ("LiberationSans-Regular.ttf", "LiberationSans-Bold.ttf"),
        ("DejaVuSans.ttf", "DejaVuSans-Bold.ttf"),
    ];

    private static readonly Lock Blocare = new();
    private static bool _instalat;

    private readonly string _normal;
    private readonly string _aldin;

    private FonturiPdf(string normal, string aldin) => (_normal, _aldin) = (normal, aldin);

    /// <summary>Pregătește fonturile o singură dată pentru tot programul (PDFsharp le ține global).</summary>
    public static void Instaleaza()
    {
        lock (Blocare)
        {
            if (_instalat)
            {
                return;
            }
            var (normal, aldin) = Gaseste() ?? throw new CerereInvalidaException(
                "Pe calculatorul unde rulează programul nu e instalat niciun font pentru documentele PDF (Arial, Liberation Sans "
                + "sau DejaVu Sans). Anunțați administratorul programului.");
            GlobalFontSettings.FontResolver = new FonturiPdf(normal, aldin);
            _instalat = true;
        }
    }

    private static (string, string)? Gaseste()
    {
        var dosare = new List<string>();
        if (Environment.GetEnvironmentVariable("FONTURI_PDF_DIR") is { Length: > 0 } dir)
        {
            dosare.Add(dir);
        }
        dosare.Add(Environment.GetFolderPath(Environment.SpecialFolder.Fonts));
        dosare.AddRange(["/usr/share/fonts", "/usr/local/share/fonts"]);

        foreach (var (normal, aldin) in Candidati)
        {
            foreach (var d in dosare.Where(d => d.Length > 0 && Directory.Exists(d)))
            {
                string? n = Cauta(d, normal);
                string? b = n is null ? null : Cauta(d, aldin);
                if (n is not null && b is not null)
                {
                    return (n, b);
                }
            }
        }
        return null;
    }

    private static string? Cauta(string dosar, string fisier)
    {
        string direct = Path.Combine(dosar, fisier);
        if (File.Exists(direct))
        {
            return direct;
        }
        try
        {
            // Pe Linux fonturile stau în subdosare (truetype/liberation, truetype/dejavu ...); numele pot avea altă capitalizare.
            return Directory.EnumerateFiles(dosar, "*.ttf", new EnumerationOptions { RecurseSubdirectories = true, MatchCasing = MatchCasing.CaseInsensitive, IgnoreInaccessible = true })
                .FirstOrDefault(f => string.Equals(Path.GetFileName(f), fisier, StringComparison.OrdinalIgnoreCase));
        }
        catch (IOException)
        {
            return null;
        }
    }

    public FontResolverInfo? ResolveTypeface(string familyName, bool bold, bool italic) =>
        // Orice familie cerută (și cea implicită a MigraDoc) se desenează cu fontul găsit; înclinatul se simulează.
        new(bold ? "aldin" : "normal", false, italic);

    public byte[]? GetFont(string faceName) => File.ReadAllBytes(faceName == "aldin" ? _aldin : _normal);
}
