using System.Diagnostics;
using System.Text;
using System.Xml.Linq;

namespace Salarii.Teste;

/// <summary>
/// Verificarea unui fișier de declarație cu DUKIntegrator, programul ANAF (validatorul oficial, cu toate regulile, nu doar
/// schema). Programul nu e în proiect: se descarcă de pe anaf.ro în <c>Documente ANAF/DUKIntegrator/dist</c> (lângă
/// proiect), cu validatoarele declarațiilor copiate în <c>dist/lib</c>, sau se dă dosarul <c>dist</c> în
/// <c>DUKINTEGRATOR_DIR</c>. Fără el testele se sar. Detalii: <c>docs/06-declaratii.md</c>.
/// </summary>
public static class DukIntegrator
{
    private static readonly Lazy<string?> Dosar = new(() =>
    {
        if (Environment.GetEnvironmentVariable("DUKINTEGRATOR_DIR") is { Length: > 0 } dir)
        {
            return File.Exists(Path.Combine(dir, "DUKIntegrator.jar")) ? dir : null;
        }
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d is not null; d = d.Parent)
        {
            var dist = Path.Combine(d.FullName, "Documente ANAF", "DUKIntegrator", "dist");
            if (File.Exists(Path.Combine(dist, "DUKIntegrator.jar")))
            {
                return dist;
            }
        }
        return null;
    });

    /// <summary>Dacă programul ANAF e pe calculator (testele mari îl folosesc doar atunci, fără să se sară).</summary>
    public static bool Disponibil => Dosar.Value is not null;

    /// <summary>
    /// Erorile găsite de DUKIntegrator (fiecare cu rândul care spune unde e, ex. „E: asigurat (4) … / eroare regula: V88 …”);
    /// listă goală dacă fișierul e bun. Atenționările („A:”) nu opresc depunerea și se întorc doar cu <paramref name="siAtentionari"/>.
    /// La D112, opțiunea 0 = angajatori obișnuiți (și spitalele publice).
    /// </summary>
    public static IReadOnlyList<string> Verifica(string tipDeclaratie, XDocument fisier, bool siAtentionari = false)
    {
        var dist = Dosar.Value;
        Livrare.SkipWhen(dist is null, "DUKIntegrator (programul ANAF) nu e pe acest calculator.");
        var lucru = Directory.CreateTempSubdirectory("salarii_duk_");
        try
        {
            var xml = Path.Combine(lucru.FullName, $"{tipDeclaratie}.xml");
            var rezultat = Path.Combine(lucru.FullName, "rezultat.txt");
            fisier.Save(xml);
            // Java din kitul ANAF (1.6), dacă e; altfel cel instalat.
            var javaKit = Path.Combine(dist!, "jre6", "bin", "java.exe");
            var start = new ProcessStartInfo(File.Exists(javaKit) ? javaKit : "java")
            {
                WorkingDirectory = dist,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            foreach (var a in new[] { "-jar", Path.Combine(dist!, "DUKIntegrator.jar"), "-v", tipDeclaratie, xml, rezultat, "0" })
            {
                start.ArgumentList.Add(a);
            }
            using var proces = Process.Start(start)!;
            var iesire = proces.StandardOutput.ReadToEndAsync();
            var erori = proces.StandardError.ReadToEndAsync();
            Assert.True(proces.WaitForExit(TimeSpan.FromMinutes(3)), "DUKIntegrator nu s-a oprit în 3 minute.");
            Assert.True(File.Exists(rezultat), $"DUKIntegrator n-a scris rezultatul: {iesire.Result} {erori.Result}");

            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            var randuri = File.ReadAllLines(rezultat, Encoding.GetEncoding(1250));
            if (randuri is ["ok", ..])
            {
                return [];
            }
            // Fiecare greșeală: un rând „E: …” (sau „A: …”, atenționare) cu locul, apoi rândul cu regula.
            var gasite = new List<string>();
            for (int i = 0; i < randuri.Length; i++)
            {
                if (randuri[i].StartsWith("E:", StringComparison.Ordinal) || (siAtentionari && randuri[i].StartsWith("A:", StringComparison.Ordinal)))
                {
                    gasite.Add($"{randuri[i].Trim()} / {(i + 1 < randuri.Length ? randuri[i + 1].Trim() : "")}");
                }
            }
            Assert.True(gasite.Count > 0 || siAtentionari, $"Rezultat DUKIntegrator necunoscut: {string.Join(" | ", randuri.Take(5))}");
            return gasite;
        }
        finally
        {
            lucru.Delete(recursive: true);
        }
    }
}
