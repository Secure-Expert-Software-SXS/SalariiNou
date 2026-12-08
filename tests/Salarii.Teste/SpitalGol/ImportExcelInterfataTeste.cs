using System.Text.RegularExpressions;
using Microsoft.Playwright;
using Salarii.Teste.MultiSpital;
using static Microsoft.Playwright.Assertions;

namespace Salarii.Teste.SpitalGol;

/// <summary>
/// Importul angajaților din Excel prin interfață: super-adminul pune în funcțiune un spital din șablon, descarcă modelul din
/// fișa lui, trimite întâi un fișier cu o greșeală (o vede la rândul și coloana ei), apoi fișierul corect, și importă.
/// Persoane inventate. Se sare fără baza de date sau fără browser.
/// </summary>
[Collection(ColectieMultiSpital.Nume)]
public sealed class ImportExcelInterfataTeste(MediuMultiSpital m) : TesteApi(m)
{
    private const string Cod = "excelui";

    [Fact]
    public async Task Super_adminul_importa_angajatii_din_Excel()
    {
        Mediu.SariDacaLipseste();
        await using var program = await InterfataPornita.PornesteAsync(Mediu);
        var a = await program.PaginaNouaAsync();
        var fisiere = new List<string>();
        string Temporar(byte[] continut)
        {
            string cale = Path.Combine(Path.GetTempPath(), $"salarii_test_excel_{Guid.NewGuid():N}.xlsx");
            File.WriteAllBytes(cale, continut);
            fisiere.Add(cale);
            return cale;
        }
        try
        {
            await a.GotoAsync("/logare");
            await a.GetByLabel("E-mail").FillAsync(MediuMultiSpital.SuperAdmin);
            await a.GetByLabel("Parola").FillAsync(Mediu.ParolaTest);
            await a.GetByRole(AriaRole.Button, new() { Name = "Intră în cont" }).ClickAsync();
            await a.GetByRole(AriaRole.Link, new() { Name = "Spital nou" }).ClickAsync();

            await a.GetByLabel("Numele spitalului").FillAsync("Spitalul cu Excel");
            await a.GetByLabel("Codul spitalului în program").FillAsync(Cod);
            await a.GetByLabel("Codul fiscal (CUI)").FillAsync("13579134");
            await a.GetByRole(AriaRole.Button, new() { Name = "Continuă" }).ClickAsync();
            await a.GetByLabel("Din șablonul național").CheckAsync();
            await a.GetByRole(AriaRole.Button, new() { Name = "Continuă" }).ClickAsync();
            await a.GetByLabel("E-mail").FillAsync($"admin@{Cod}.test.ro");
            await a.GetByLabel("Numele și prenumele").FillAsync("Admin Excel");
            await a.GetByRole(AriaRole.Button, new() { Name = "Continuă" }).ClickAsync();
            await a.GetByRole(AriaRole.Button, new() { Name = "Pune spitalul în funcțiune" }).ClickAsync();
            await a.GetByRole(AriaRole.Button, new() { Name = "Am notat-o" }).ClickAsync();

            // Fișa spitalului configurat și fără angajați: modelul se descarcă de aici.
            await Expect(a.GetByRole(AriaRole.Heading, new() { Name = "Angajații din Excel" })).ToBeVisibleAsync();
            var descarcare = await a.RunAndWaitForDownloadAsync(() =>
                a.GetByRole(AriaRole.Button, new() { Name = "Descarcă modelul Excel" }).ClickAsync());
            Assert.Equal($"Model_import_angajati_{Cod}.xlsx", descarcare.SuggestedFilename);
            string cale = await descarcare.PathAsync();
            var model = await File.ReadAllBytesAsync(cale, Ct);

            // Un fișier cu o greșeală: se vede la foaia, rândul și coloana ei, iar importul nu se oferă.
            await a.GetByLabel("Prima lună lucrată în program").FillAsync("2026-09");
            var gresit = Temporar(ExcelImportTest.Completeaza(model, spor: null, wb =>
                ExcelImportTest.Scrie(wb.Worksheet("Angajați"), 3, (Salarii.Servicii.ImportExcel.ModelExcel.Angajati.Cnp, "2850519400222"))));
            await a.GetByLabel("Fișierul Excel completat").SetInputFilesAsync(gresit);
            await a.GetByRole(AriaRole.Button, new() { Name = "Verifică fișierul" }).ClickAsync();
            var greseli = a.GetByRole(AriaRole.Table, new() { Name = "Ce trebuie corectat în fișier" });
            await Expect(greseli).ToBeVisibleAsync(new() { Timeout = 60_000 });
            await Expect(greseli.GetByRole(AriaRole.Row).Filter(new() { HasText = "cifra de control" })).ToContainTextAsync(new Regex(@"Angajați\s*3\s*CNP"));
            await Expect(a.GetByRole(AriaRole.Button, new() { Name = "Importă angajații" })).Not.ToBeVisibleAsync();

            // Fișierul corect: nicio greșeală, apoi importul.
            await a.GetByLabel("Fișierul Excel completat").SetInputFilesAsync(Temporar(ExcelImportTest.Completeaza(model, spor: null)));
            await a.GetByRole(AriaRole.Button, new() { Name = "Verifică fișierul" }).ClickAsync();
            var gasite = a.GetByRole(AriaRole.Table, new() { Name = "Ce se importă" });
            await Expect(gasite).ToBeVisibleAsync(new() { Timeout = 60_000 });
            await Expect(gasite.GetByRole(AriaRole.Row).Filter(new() { HasText = "Contracte de muncă" })).ToContainTextAsync("3");
            await Expect(greseli).Not.ToBeVisibleAsync();
            await a.GetByRole(AriaRole.Button, new() { Name = "Importă angajații" }).ClickAsync();
            await Expect(a.GetByText("Angajații au fost importați: 2 persoane, luna de lucru septembrie 2026.")).ToBeVisibleAsync(new() { Timeout = 60_000 });
            await Expect(a.GetByText("În lucru", new() { Exact = true })).ToBeVisibleAsync();
            await Expect(a.GetByRole(AriaRole.Heading, new() { Name = "Angajații din Excel" })).Not.ToBeVisibleAsync();
        }
        catch (Exception)
        {
            string poza = Path.Combine(Path.GetTempPath(), "salarii_import_excel_interfata.png");
            await a.ScreenshotAsync(new() { Path = poza, FullPage = true });
            TestContext.Current.TestOutputHelper?.WriteLine($"Ecranul de la greșeală: {poza} ({a.Url})");
            throw;
        }
        finally
        {
            foreach (var f in fisiere)
            {
                File.Delete(f);
            }
        }
    }
}
