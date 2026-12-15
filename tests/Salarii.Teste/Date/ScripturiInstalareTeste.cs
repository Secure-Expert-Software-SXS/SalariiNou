using System.Diagnostics;
using System.Text;

namespace Salarii.Teste.Date;

/// <summary>
/// Scripturile pentru serverul spitalului (tools/instalare și tools/pachet.ps1) nu se pot rula aici (cer administrator),
/// dar trebuie măcar să fie citite corect de PowerShell 5.1, cel din Windows Server: salvate cu BOM (altfel diacriticele
/// se strică), fără greșeli de sintaxă și fără ghilimele românești „ ” nescăpate într-un text cu variabile ("..."):
/// PowerShell le ia drept ghilimele obișnuite și taie textul în două (un mesaj pe jumătate sau o comandă care nu merge).
/// </summary>
public sealed class ScripturiInstalareTeste
{
    private static IEnumerable<string> Scripturi()
    {
        var radacina = new DirectoryInfo(AppContext.BaseDirectory);
        while (radacina is not null && !File.Exists(Path.Combine(radacina.FullName, "SalariiNou.slnx")))
        {
            radacina = radacina.Parent;
        }
        Assert.NotNull(radacina);
        var tools = Path.Combine(radacina.FullName, "tools");
        return Directory.GetFiles(Path.Combine(tools, "instalare"), "*.ps1").Append(Path.Combine(tools, "pachet.ps1")).Order();
    }

    [Fact]
    public void Scripturile_au_BOM()
    {
        foreach (var s in Scripturi())
        {
            var inceput = File.ReadAllBytes(s).Take(3).ToArray();
            Assert.True(inceput.SequenceEqual(new byte[] { 0xEF, 0xBB, 0xBF }), $"{Path.GetFileName(s)} nu e salvat cu BOM.");
        }
    }

    // Un bloc de script ca verificare a certificatului ({ $true }) dă „There is no Runspace available” în PowerShell 5.1:
    // verificarea de la sfârșit ar spune mereu că programul nu răspunde. Scripturile folosesc PregatesteVerificarea.
    [Fact]
    public void Verificarea_certificatului_nu_e_un_bloc_de_script()
    {
        foreach (var s in Scripturi())
        {
            var text = File.ReadAllText(s);
            Assert.False(System.Text.RegularExpressions.Regex.IsMatch(text, @"ServerCertificateValidationCallback\s*=\s*\{"),
                $"{Path.GetFileName(s)} pune verificarea certificatului ca bloc de script.");
        }
    }

    [Fact]
    public async Task PowerShell_citeste_scripturile_fara_greseli_si_fara_texte_taiate()
    {
        var powershell = Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe");
        Livrare.SkipUnless(OperatingSystem.IsWindows() && File.Exists(powershell), "Fără Windows PowerShell pe acest calculator.");

        // Pentru fiecare script: greșelile de sintaxă și textele care încep sau se termină cu „ sau ” (semn că au fost tăiate);
        // la sfârșit, câte scripturi a citit (ca testul să nu treacă fără să fi verificat ceva).
        const string verificare = """
            [Console]::OutputEncoding = [Text.Encoding]::UTF8
            $n = 0
            foreach ($f in $args) {
                $t = $null; $e = $null
                [void][Management.Automation.Language.Parser]::ParseFile($f, [ref]$t, [ref]$e)
                foreach ($g in $e) { "$(Split-Path $f -Leaf):$($g.Extent.StartLineNumber): $($g.Message)" }
                $ghilimele = [string][char]0x201E + [char]0x201D
                foreach ($x in $t | Where-Object { $_.Kind -eq 'StringExpandable' -or $_.Kind -eq 'Generic' }) {
                    $text = $x.Text
                    if ($text.Length -gt 0 -and ($ghilimele.Contains($text[0]) -or $ghilimele.Contains($text[$text.Length - 1]))) {
                        "$(Split-Path $f -Leaf):$($x.Extent.StartLineNumber): text tăiat de ghilimele: $text"
                    }
                }
                $n++
            }
            "verificate: $n"
            """;
        var scripturi = Scripturi().ToList();
        var fisier = Path.Combine(Directory.CreateTempSubdirectory("salarii_scripturi_").FullName, "verificare.ps1");
        File.WriteAllText(fisier, verificare, new UTF8Encoding(true));
        try
        {
            var info = new ProcessStartInfo(powershell)
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                UseShellExecute = false,
            };
            foreach (var a in new[] { "-NoProfile", "-NonInteractive", "-ExecutionPolicy", "Bypass", "-File", fisier }.Concat(scripturi))
            {
                info.ArgumentList.Add(a);
            }
            using var proces = Process.Start(info)!;
            var erori = proces.StandardError.ReadToEndAsync(TestContext.Current.CancellationToken);
            var iesire = await proces.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken);
            await proces.WaitForExitAsync(TestContext.Current.CancellationToken);

            Assert.True(proces.ExitCode == 0, $"PowerShell a ieșit cu {proces.ExitCode}: {await erori}");
            Assert.Equal($"verificate: {scripturi.Count}", iesire.Trim());
        }
        finally
        {
            Directory.Delete(Path.GetDirectoryName(fisier)!, recursive: true);
        }
    }
}
