using System.IO.Compression;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using Salarii.Catalog;
using Salarii.Teste.MultiSpital;
using static Microsoft.Playwright.Assertions;

namespace Salarii.Teste.SpitalGol;

/// <summary>
/// Încetarea contractului prin interfață, din fișa spitalului: super-adminul îl dezactivează, îi exportă datele (arhiva ZIP)
/// și, după 30 de zile, le șterge definitiv tastând codul spitalului. Se sare fără baza de date sau fără browser.
/// </summary>
[Collection(ColectieMultiSpital.Nume)]
public sealed class IncetareContractInterfataTeste(MediuMultiSpital m) : TesteApi(m)
{
    private const string Cod = "incetareui";

    [Fact]
    public async Task Super_adminul_dezactiveaza_exporta_si_sterge_datele_unui_spital()
    {
        Mediu.SariDacaLipseste();
        await using (var scope = Mediu.Scope())
        {
            var spitale = scope.ServiceProvider.GetRequiredService<ServiciuSpitale>();
            spitale.AplicaSablonNational(spitale.Creeaza(new SpitalNou(Cod, "Spitalul care închide")), "test");
        }

        await using var program = await InterfataPornita.PornesteAsync(Mediu);
        var a = await program.PaginaNouaAsync();
        try
        {
            await a.GotoAsync("/logare");
            await a.GetByLabel("E-mail").FillAsync(MediuMultiSpital.SuperAdmin);
            await a.GetByLabel("Parola").FillAsync(Mediu.ParolaTest);
            await a.GetByRole(AriaRole.Button, new() { Name = "Intră în cont" }).ClickAsync();
            await a.GetByRole(AriaRole.Link, new() { Name = "Spitalul care închide" }).ClickAsync();
            var sectiune = a.GetByRole(AriaRole.Region, new() { Name = "Încetarea contractului" });
            await Expect(sectiune).ToBeVisibleAsync();

            // Dezactivarea, cu confirmare.
            await sectiune.GetByRole(AriaRole.Button, new() { Name = "Dezactivează spitalul" }).ClickAsync();
            await a.GetByRole(AriaRole.Button, new() { Name = "Dezactivează", Exact = true }).ClickAsync();
            await Expect(sectiune.GetByText(new Regex(@"^Dezactivat pe"))).ToBeVisibleAsync();
            await Expect(sectiune.GetByText("Se poate abia după ce exportați datele")).ToBeVisibleAsync();

            // Exportul: arhiva ZIP se descarcă.
            var descarcare = await a.RunAndWaitForDownloadAsync(() =>
                sectiune.GetByRole(AriaRole.Button, new() { Name = "Exportă toate datele" }).ClickAsync(), new() { Timeout = 120_000 });
            Assert.Matches($"^Export_{Cod}_\\d{{4}}_\\d{{2}}_\\d{{2}}\\.zip$", descarcare.SuggestedFilename);
            using (var zip = ZipFile.OpenRead(await descarcare.PathAsync()))
            {
                Assert.Contains(zip.Entries, e => e.FullName == "CITESTE-MA.txt");
            }
            await Expect(sectiune.GetByText(new Regex(@"Datele se pot șterge din"))).ToBeVisibleAsync();

            // Au trecut 30 de zile.
            await using (var scope = Mediu.Scope())
            {
                var catalog = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
                var rand = await catalog.Spitale.SingleAsync(x => x.Cod == Cod, Ct);
                rand.DataDezactivare = rand.DataDezactivare!.Value.AddDays(-31);
                rand.DataExport = rand.DataExport!.Value.AddDays(-31);
                await catalog.SaveChangesAsync(Ct);
            }
            await a.ReloadAsync();

            // Ștergerea: butonul merge doar cu codul tastat exact, apoi încă o confirmare.
            var sterge = sectiune.GetByRole(AriaRole.Button, new() { Name = "Șterge definitiv datele" });
            await Expect(sterge).ToBeDisabledAsync();
            await sectiune.GetByLabel($"Scrieți codul spitalului ({Cod}) ca să confirmați").FillAsync(Cod);
            await sterge.ClickAsync();
            await a.GetByRole(AriaRole.Button, new() { Name = "Șterge definitiv", Exact = true }).ClickAsync();
            await Expect(a.GetByText(new Regex(@"^Datele spitalului au fost șterse definitiv pe"))).ToBeVisibleAsync(new() { Timeout = 60_000 });
            await Expect(sectiune).Not.ToBeVisibleAsync();
            Assert.False(await Mediu.BazaExista(Mediu.NumeBaza(Cod)));

            await a.GetByRole(AriaRole.Navigation).GetByRole(AriaRole.Link, new() { Name = "Spitale" }).ClickAsync();
            await Expect(a.GetByRole(AriaRole.Row).Filter(new() { HasText = "Spitalul care închide" })).ToContainTextAsync("Date șterse");
        }
        catch (Exception)
        {
            string poza = Path.Combine(Path.GetTempPath(), "salarii_incetare_interfata.png");
            await a.ScreenshotAsync(new() { Path = poza, FullPage = true });
            TestContext.Current.TestOutputHelper?.WriteLine($"Ecranul: {poza} ({a.Url})");
            throw;
        }
    }
}
