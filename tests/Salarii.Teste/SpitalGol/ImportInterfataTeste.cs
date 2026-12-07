using System.Text.RegularExpressions;
using Microsoft.Playwright;
using Salarii.Teste.MultiSpital;
using static Microsoft.Playwright.Assertions;

namespace Salarii.Teste.SpitalGol;

/// <summary>
/// Importul din programul vechi prin interfață: super-adminul pune în funcțiune un spital „cu datele din programul vechi”,
/// încarcă în fișa lui arhiva ZIP a copiei pseudonimizate, vede ce se importă și importă. Se sare fără baza de date, fără
/// copia de date sau fără browser.
/// </summary>
[Collection(ColectieMultiSpital.Nume)]
public sealed class ImportInterfataTeste(MediuMultiSpital m) : TesteApi(m)
{
    private const string Cod = "importui";

    [Fact]
    public async Task Super_adminul_importa_arhiva_programului_vechi()
    {
        Mediu.SariDacaLipseste();
        string zip = ArhivaCopie.SauSari();
        await using var program = await InterfataPornita.PornesteAsync(Mediu);
        var a = await program.PaginaNouaAsync();
        try
        {
            await a.GotoAsync("/logare");
            await a.GetByLabel("E-mail").FillAsync(MediuMultiSpital.SuperAdmin);
            await a.GetByLabel("Parola").FillAsync(Mediu.ParolaTest);
            await a.GetByRole(AriaRole.Button, new() { Name = "Intră în cont" }).ClickAsync();
            await a.GetByRole(AriaRole.Link, new() { Name = "Spital nou" }).ClickAsync();

            await a.GetByLabel("Numele spitalului").FillAsync("Spitalul cu import");
            await a.GetByLabel("Codul spitalului în program").FillAsync(Cod);
            await a.GetByLabel("Codul fiscal (CUI)").FillAsync("98765438");
            await a.GetByRole(AriaRole.Button, new() { Name = "Continuă" }).ClickAsync();
            await a.GetByLabel("Cu datele din programul vechi").CheckAsync();
            await a.GetByRole(AriaRole.Button, new() { Name = "Continuă" }).ClickAsync();
            await a.GetByLabel("E-mail").FillAsync($"admin@{Cod}.test.ro");
            await a.GetByLabel("Numele și prenumele").FillAsync("Admin import");
            await a.GetByRole(AriaRole.Button, new() { Name = "Continuă" }).ClickAsync();
            await a.GetByRole(AriaRole.Button, new() { Name = "Pune spitalul în funcțiune" }).ClickAsync();
            await a.GetByRole(AriaRole.Button, new() { Name = "Am notat-o" }).ClickAsync();

            // Fișa spitalului gol: importul, cu verificarea întâi.
            await Expect(a.GetByText("Neconfigurat: așteaptă importul sau șablonul")).ToBeVisibleAsync();
            await a.GetByLabel("Arhiva ZIP cu dosarul programului vechi").SetInputFilesAsync(zip);
            await a.GetByRole(AriaRole.Button, new() { Name = "Verifică arhiva" }).ClickAsync();
            var tabel = a.GetByRole(AriaRole.Table, new() { Name = "Ce se importă" });
            await Expect(tabel).ToBeVisibleAsync(new() { Timeout = 120_000 });
            await Expect(tabel.GetByRole(AriaRole.Row).Filter(new() { HasText = "Contracte de muncă" })).ToBeVisibleAsync();
            await Expect(a.GetByText("Importul nu se poate face")).Not.ToBeVisibleAsync();

            await a.GetByRole(AriaRole.Button, new() { Name = "Importă datele" }).ClickAsync();
            await Expect(a.GetByText("În lucru", new() { Exact = true })).ToBeVisibleAsync(new() { Timeout = 180_000 });
            await Expect(a.GetByRole(AriaRole.Heading, new() { Name = "Importul din programul vechi" })).Not.ToBeVisibleAsync();
            await Expect(a.GetByText(new Regex(@"Datele au fost importate: [\d.]+ angajați"))).ToBeVisibleAsync();
        }
        catch (Exception)
        {
            string poza = Path.Combine(Path.GetTempPath(), "salarii_import_interfata.png");
            await a.ScreenshotAsync(new() { Path = poza, FullPage = true });
            TestContext.Current.TestOutputHelper?.WriteLine($"Ecranul de la greșeală: {poza} ({a.Url})");
            throw;
        }
    }
}
