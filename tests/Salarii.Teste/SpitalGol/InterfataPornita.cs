using System.Diagnostics;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using Salarii.Teste.MultiSpital;

namespace Salarii.Teste.SpitalGol;

/// <summary>
/// Programul pornit ca la un spital: API-ul pe o adresă reală, care servește și interfața construită din <c>web/</c>,
/// plus un browser (Edge, instalat pe Windows; altfel Chrome) fără fereastră. Interfața se reconstruiește dacă
/// sursele ei sunt mai noi decât construcția. Se sare fără bază de date, fără <c>npm install</c> în <c>web/</c> sau fără
/// browser.
/// </summary>
public sealed class InterfataPornita : IAsyncDisposable
{
    private WebApplicationFactory<Program>? _api;
    private IPlaywright? _playwright;

    public IBrowser Browser { get; private set; } = null!;
    public string Adresa { get; private set; } = "";

    /// <param name="setariInPlus">Setări ale serverului doar pentru un test (de exemplu dosarul copiilor de siguranță).</param>
    public static async Task<InterfataPornita> PornesteAsync(MediuMultiSpital mediu, IReadOnlyDictionary<string, string>? setariInPlus = null)
    {
        mediu.SariDacaLipseste();
        string web = Path.Combine(RadacinaProiect(), "web");
        Livrare.SkipUnless(Directory.Exists(Path.Combine(web, "node_modules")),
            "Interfața nu are pachetele instalate: rulați „npm install” în dosarul web.");
        ConstruiesteDacaE(web);

        // Un port liber, ca testul să nu se lovească de API-ul pornit pentru lucru.
        int port;
        using (var liber = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0))
        {
            liber.Start();
            port = ((System.Net.IPEndPoint)liber.LocalEndpoint).Port;
        }
        var p = new InterfataPornita { Adresa = $"http://localhost:{port}" };
        p._api = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            foreach (var (cheie, valoare) in mediu.Setari)
            {
                b.UseSetting(cheie, valoare);
            }
            foreach (var (cheie, valoare) in setariInPlus ?? new Dictionary<string, string>())
            {
                b.UseSetting(cheie, valoare);
            }
            b.UseSetting("INTERFATA_DIR", Path.Combine(web, "dist"));
            b.UseUrls(p.Adresa);
        });
        p._api.UseKestrel();
        p._api.StartServer();
        using (var http = new HttpClient())
        {
            var stare = await http.GetAsync($"{p.Adresa}/stare", TestContext.Current.CancellationToken);
            Assert.True(stare.IsSuccessStatusCode, $"API-ul nu răspunde la {p.Adresa}.");
            var pagina = await http.GetStringAsync($"{p.Adresa}/angajati", TestContext.Current.CancellationToken);
            Assert.Contains("<div id=\"root\">", pagina, StringComparison.Ordinal);
            // O adresă /api necunoscută nu primește pagina interfeței (fără logare: 401, ca orice cerere la API).
            var necunoscuta = await http.GetAsync($"{p.Adresa}/api/nu-exista", TestContext.Current.CancellationToken);
            Assert.Equal(System.Net.HttpStatusCode.Unauthorized, necunoscuta.StatusCode);
        }

        p._playwright = await Playwright.CreateAsync();
        foreach (var canal in new[] { "msedge", "chrome" })
        {
            try
            {
                p.Browser = await p._playwright.Chromium.LaunchAsync(new() { Channel = canal, Headless = true });
                return p;
            }
            catch (PlaywrightException)
            {
                // Încearcă următorul browser.
            }
        }
        await p.DisposeAsync();
        Livrare.Skip("Nu am găsit Microsoft Edge sau Google Chrome pe acest calculator.");
        return p;
    }

    /// <summary>O pagină nouă, cu sesiunea ei (ca un alt utilizator), la mărimea unui ecran de birou.</summary>
    public async Task<IPage> PaginaNouaAsync()
    {
        var context = await Browser.NewContextAsync(new() { BaseURL = Adresa, ViewportSize = new() { Width = 1366, Height = 850 }, Locale = "ro-RO" });
        // Când testele rulează toate odată, calculatorul e ocupat și primele pagini (programul abia pornit) se pot încărca
        // în peste 15 secunde; testul a picat așa, fără ca ceva să fie greșit. Cu 30 de secunde pentru o acțiune și 15
        // pentru un text așteptat pe ecran, o greșeală adevărată tot oprește testul.
        context.SetDefaultTimeout(30_000);
        Assertions.SetDefaultExpectTimeout(15_000);
        return await context.NewPageAsync();
    }

    public async ValueTask DisposeAsync()
    {
        if (Browser is not null)
        {
            await Browser.DisposeAsync();
        }
        _playwright?.Dispose();
        _api?.Dispose();
    }

    private static string RadacinaProiect()
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d is not null; d = d.Parent)
        {
            if (File.Exists(Path.Combine(d.FullName, "SalariiNou.slnx")))
            {
                return d.FullName;
            }
        }
        throw new InvalidOperationException("Nu găsesc rădăcina proiectului (SalariiNou.slnx).");
    }

    /// <summary>Construiește interfața (npm run build) dacă lipsește sau dacă un fișier sursă e mai nou.</summary>
    private static void ConstruiesteDacaE(string web)
    {
        var index = new FileInfo(Path.Combine(web, "dist", "index.html"));
        var surse = Directory.EnumerateFiles(Path.Combine(web, "src"), "*", SearchOption.AllDirectories)
            .Concat(new[] { "index.html", "package.json", "vite.config.ts" }.Select(f => Path.Combine(web, f)))
            .Where(File.Exists);
        if (index.Exists && surse.All(f => File.GetLastWriteTimeUtc(f) <= index.LastWriteTimeUtc))
        {
            return;
        }
        var psi = new ProcessStartInfo(OperatingSystem.IsWindows() ? "cmd.exe" : "npm")
        {
            WorkingDirectory = web,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        if (OperatingSystem.IsWindows())
        {
            psi.ArgumentList.Add("/c");
            psi.ArgumentList.Add("npm");
        }
        psi.ArgumentList.Add("run");
        psi.ArgumentList.Add("build");
        using var proces = Process.Start(psi)!;
        var iesire = proces.StandardOutput.ReadToEndAsync();
        var erori = proces.StandardError.ReadToEndAsync();
        proces.WaitForExit();
        Assert.True(proces.ExitCode == 0, $"Interfața nu s-a construit (npm run build):\n{iesire.Result}\n{erori.Result}");
    }
}
