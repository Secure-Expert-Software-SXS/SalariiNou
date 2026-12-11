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
            await a.GetByLabel("Prima lună lucrată în program").SelectOptionAsync(new SelectOptionValue { Label = "septembrie" });
            await a.GetByLabel("Anul").FillAsync("2026");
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

            // Prima lună: salarizarea calculează luna și o compară cu sumele plătite înainte, încărcate din Excel.
            a = await program.PaginaNouaAsync();
            await ContCuParolaTest(Cod, $"salarizare@{Cod}.test.ro", Salarii.Catalog.Roluri.Salarizare);
            await a.GotoAsync("/logare");
            await a.GetByLabel("E-mail").FillAsync($"salarizare@{Cod}.test.ro");
            await a.GetByLabel("Parola").FillAsync(Mediu.ParolaTest);
            await a.GetByRole(AriaRole.Button, new() { Name = "Intră în cont" }).ClickAsync();
            await a.GetByRole(AriaRole.Link, new() { Name = "Calculul lunii" }).ClickAsync();
            await a.GetByRole(AriaRole.Button, new() { Name = "Calculează luna", Exact = true }).ClickAsync();
            await Expect(a.GetByText("Luna a fost calculată pe")).ToBeVisibleAsync();
            await a.GetByRole(AriaRole.Link, new() { Name = "Comparare cu plata de dinainte" }).ClickAsync();
            await Expect(a.GetByText("Nu sunt încă sume de comparat pentru această lună.")).ToBeVisibleAsync();

            var modelSume = await a.RunAndWaitForDownloadAsync(() => a.GetByRole(AriaRole.Button, new() { Name = "Descarcă modelul Excel" }).ClickAsync());
            Assert.Equal("Sume_platite_2026_09.xlsx", modelSume.SuggestedFilename);
            var sume = await File.ReadAllBytesAsync(await modelSume.PathAsync(), Ct);
            byte[] CuSume(int rand, params (string, ClosedXML.Excel.XLCellValue)[] valori)
            {
                using var wb = new ClosedXML.Excel.XLWorkbook(new MemoryStream(sume));
                ExcelImportTest.Scrie(wb.Worksheet("Sume plătite"), rand, valori);
                using var flux = new MemoryStream();
                wb.SaveAs(flux);
                return flux.ToArray();
            }
            await a.GetByLabel("Fișierul completat").SetInputFilesAsync(Temporar(CuSume(2, ("CAS", -1))));
            await a.GetByRole(AriaRole.Button, new() { Name = "Încarcă sumele" }).ClickAsync();
            await Expect(a.GetByRole(AriaRole.Table, new() { Name = "Ce trebuie corectat în fișier" })).ToContainTextAsync("Suma nu poate fi negativă.");

            // Marca 101 cu un venit brut de 1.000 lei: diferența apare ca „De verificat”.
            await a.GetByLabel("Fișierul completat").SetInputFilesAsync(Temporar(CuSume(2, ("Venitul brut", 1000))));
            await a.GetByRole(AriaRole.Button, new() { Name = "Încarcă sumele" }).ClickAsync();
            await Expect(a.GetByText("Sumele plătite înainte au fost încărcate pentru un angajat.")).ToBeVisibleAsync();
            await Expect(a.Locator("dl")).ToContainTextAsync(new Regex(@"Angajați comparați\s*1.*De verificat\s*1"));
            var diferente = a.GetByRole(AriaRole.Table, new() { Name = "Diferențele pe angajați" });
            await Expect(diferente.GetByRole(AriaRole.Row).Filter(new() { HasText = "Venitul brut" })).ToContainTextAsync(new Regex(@"101.*POPESCU Ion.*1\.000.*6\.847.*De verificat"));
            await Expect(a.GetByText("Sunt în calculul nou, dar nu au sume de dinainte")).ToBeVisibleAsync();
            // La totaluri, doar sumele comparate (aici doar venitul brut).
            await Expect(a.GetByRole(AriaRole.Table, new() { Name = "Totaluri" }).GetByRole(AriaRole.Row)).ToHaveCountAsync(2);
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
