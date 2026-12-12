using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using Salarii.Catalog;
using Salarii.Servicii.Exersare;
using Salarii.Teste.MultiSpital;
using static Microsoft.Playwright.Assertions;

namespace Salarii.Teste.SpitalGol;

/// <summary>
/// Repetiția testului cu un om de la salarizare (docs/18-test-cu-utilizator.md): cele 14 sarcini din fișa celui care
/// testează, făcute în browser pe spitalul de exersare, cum le-ar face un om: din meniu, cu căutarea, cu butoanele de pe
/// ecran (fără adrese scrise de mână). După fiecare sarcină rămâne o poză a ecranului în dosarul temporar
/// (salarii_repetitie), ca să se vadă ce vede omul. Aceleași date ca <see cref="SpitalExersareTeste"/>.
/// </summary>
[Collection(ColectieMultiSpital.Nume)]
public sealed class RepetitieTestInterfataTeste(MediuMultiSpital m) : TesteApi(m)
{
    private const string Cod = "repetitie";
    private const string Email = "salarizare@repetitie.test.ro";
    private static readonly string Poze = Path.Combine(Path.GetTempPath(), "salarii_repetitie");

    [Fact]
    public async Task Cele_14_sarcini_din_ghid_prin_ecrane()
    {
        Mediu.SariDacaLipseste();
        await using var program = await InterfataPornita.PornesteAsync(Mediu);
        await using (var scope = Mediu.Scope())
        {
            var spitale = scope.ServiceProvider.GetRequiredService<ServiciuSpitale>();
            var spital = spitale.Creeaza(new SpitalNou(Cod, "Spitalul de exersare", "11223342", "Str. Exersării nr. 1, Iași"));
            spitale.AplicaSablonNational(spital, "test");
            using var db = spitale.DeschideBaza(spital, "test");
            SpitalExersare.Completeaza(db, spitale.ProtectieCnp(spital));
        }
        var admin = await Logat(MediuMultiSpital.SuperAdmin);
        var cont = await Citeste<ContCuParolaDto>(await admin.PostAsJsonAsync($"/api/admin/spitale/{Cod}/utilizatori",
            new ContNouDate(Email, "Ana Exersare", Roluri.Salarizare), Ct));
        if (Directory.Exists(Poze))
        {
            Directory.Delete(Poze, recursive: true);
        }
        Directory.CreateDirectory(Poze);

        var p = await program.PaginaNouaAsync();
        try
        {
            await Sarcini(p, cont.ParolaProvizorie);
        }
        catch (Exception)
        {
            await Poza(p, "99-greseala");
            TestContext.Current.TestOutputHelper?.WriteLine($"Ecranul de la greșeală: {Path.Combine(Poze, "99-greseala.png")} ({p.Url})");
            throw;
        }
    }

    private async Task Sarcini(IPage p, string provizorie)
    {
        // 1. Intrarea cu parola provizorie și parola nouă.
        await p.GotoAsync("/");
        await p.GetByLabel("E-mail").FillAsync(Email);
        await p.GetByLabel("Parola").FillAsync(provizorie);
        await p.GetByRole(AriaRole.Button, new() { Name = "Intră în cont" }).ClickAsync();
        await Expect(p).ToHaveURLAsync(new Regex("/parola$"));
        await Poza(p, "01-parola-noua");
        await p.GetByLabel("Parola provizorie").FillAsync(provizorie);
        await p.GetByLabel("Parola nouă", new() { Exact = true }).FillAsync(Mediu.ParolaTest);
        await p.GetByLabel("Parola nouă, încă o dată").FillAsync(Mediu.ParolaTest);
        await p.GetByRole(AriaRole.Button, new() { Name = "Schimbă parola" }).ClickAsync();
        await Expect(p).ToHaveURLAsync(new Regex("/$"));
        await Expect(p.GetByText("Noiembrie 2026").First).ToBeVisibleAsync();
        await p.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await Poza(p, "01b-pagina-de-start");

        // 2. Fișa VLAD Maria, din lista angajaților, cu căutarea.
        await Meniu(p, "Angajați");
        await p.GetByLabel("Caută angajat").FillAsync("vlad");
        await p.GetByRole(AriaRole.Link, new() { Name = "VLAD Maria" }).ClickAsync();
        await Expect(p.GetByText("Secția Medicină internă").First).ToBeVisibleAsync();
        await Expect(p.GetByText("Asistent medical").First).ToBeVisibleAsync();
        await Poza(p, "02-fisa-vlad");

        // 3. Angajarea NEAGU Teodora, pas cu pas.
        await Meniu(p, "Angajați");
        await p.GetByRole(AriaRole.Link, new() { Name = "Angajează" }).ClickAsync();
        var continua = p.GetByRole(AriaRole.Button, new() { Name = "Continuă" });
        await p.GetByLabel("CNP").FillAsync(SpitalExersare.Ghid.CnpAngajatNou);
        await continua.ClickAsync();
        await Expect(p.GetByRole(AriaRole.Heading, new() { Name = "Date personale" })).ToBeVisibleAsync();
        await p.Locator("#persoana-nume").FillAsync("NEAGU");
        await p.Locator("#persoana-prenume").FillAsync("Teodora");
        await Poza(p, "03a-angajare-date-personale");
        await continua.ClickAsync();
        await Expect(p.GetByRole(AriaRole.Heading, new() { Name = "Contract" })).ToBeVisibleAsync();
        await p.GetByLabel("Data angajării").FillAsync("16.11.2026");
        await p.GetByLabel("Banca", new() { Exact = true }).SelectOptionAsync(new SelectOptionValue { Label = "Banca Transilvania" });
        await p.GetByLabel("Cont (IBAN) sau card").FillAsync("RO48 BTRL 0022 1000 0065 4321");
        await p.GetByLabel("Sindicat", new() { Exact = true }).SelectOptionAsync(new SelectOptionValue { Label = "Sindicatul spitalului" });
        await Poza(p, "03b-angajare-contract");
        await continua.ClickAsync();
        await Expect(p.GetByRole(AriaRole.Heading, new() { Name = "Încadrare și salariu" })).ToBeVisibleAsync();
        await p.GetByLabel("Funcția", new() { Exact = true }).SelectOptionAsync(new SelectOptionValue { Label = "Asistent medical" });
        await p.GetByLabel("Locul de muncă").SelectOptionAsync(new SelectOptionValue { Label = "Secția ATI" });
        await p.GetByLabel("Programul de lucru").SelectOptionAsync(new SelectOptionValue { Label = "Normă întreagă, 8 ore" });
        await p.GetByLabel("Salariul de încadrare (lei)").FillAsync("6.150");
        await Poza(p, "03c-angajare-incadrare");
        await continua.ClickAsync();
        await Expect(p.GetByRole(AriaRole.Heading, new() { Name = "Vechime" })).ToBeVisibleAsync();
        await p.GetByLabel("Ani").FillAsync("3");
        await p.GetByLabel("Luni").FillAsync("2");
        await p.GetByLabel("Zile").FillAsync("0");
        await Poza(p, "03d-angajare-vechime");
        await continua.ClickAsync();
        await Expect(p.GetByRole(AriaRole.Heading, new() { Name = "Sporuri" })).ToBeVisibleAsync();
        await p.GetByRole(AriaRole.Button, new() { Name = "Adaugă un spor" }).ClickAsync();
        await p.GetByLabel("Sporul", new() { Exact = true }).SelectOptionAsync(new SelectOptionValue { Label = "Spor pentru condiții deosebit de periculoase (ATI)" });
        await Poza(p, "03e-angajare-sporuri");
        await continua.ClickAsync();
        await Expect(p.GetByRole(AriaRole.Heading, new() { Name = "Confirmare" })).ToBeVisibleAsync();
        await Poza(p, "03f-angajare-confirmare");
        await p.GetByRole(AriaRole.Button, new() { Name = "Angajează" }).ClickAsync();
        await Expect(p).ToHaveURLAsync(new Regex(@"/angajati/\d+$"));
        await Poza(p, "03g-angajare-fisa");

        // 4–7. În luna de lucru: concediul, certificatul, gărzile, reținerea.
        await InLuna(p, "STAN", "Concedii", "Adaugă un concediu", "Adaugă concediul", "04-concediu-stan", async () =>
        {
            await p.GetByLabel("Tipul concediului").SelectOptionAsync(new SelectOptionValue { Label = "Concediu de odihnă" });
            await p.GetByLabel("De la").FillAsync("09.11.2026");
            await p.GetByLabel("Până la (inclusiv)").FillAsync("13.11.2026");
        });
        await InLuna(p, "CONSTANTIN", "Concedii medicale", "Adaugă un certificat medical", "Adaugă certificatul", "05-certificat-constantin", async () =>
        {
            await p.GetByLabel("Codul de indemnizație").SelectOptionAsync(new SelectOptionValue { Label = "01 – Boală obișnuită" });
            await p.GetByLabel("Seria").FillAsync("CCMAI");
            await p.GetByLabel("Numărul").FillAsync("4100871");
            await p.GetByLabel("De la").FillAsync("17.11.2026");
            await p.GetByLabel("Până la (inclusiv)").FillAsync("20.11.2026");
            await p.GetByLabel("Codul de diagnostic").FillAsync("M54");
            await p.GetByLabel("Cine l-a eliberat").SelectOptionAsync(new SelectOptionValue { Label = "Medicul de familie" });
            await p.GetByLabel("Scriu baza de calcul de mână (din adeverință)").CheckAsync();
            await p.GetByLabel("Baza de calcul (lei)").FillAsync("27.300");
            await p.GetByLabel("Zilele bazei de calcul").FillAsync("125");
            // Pe un ecran de laptop datele certificatului se văd întregi, lângă calculul indemnizației.
            var deLa = await p.GetByLabel("De la").BoundingBoxAsync();
            Assert.True(deLa is { Width: >= 140 }, $"Câmpul „De la” are doar {deLa?.Width} pixeli.");
            // Media zilnică se vede înainte de salvare: 27.300 / 125 = 218,40 lei.
            await Expect(p.GetByRole(AriaRole.Complementary, new() { Name = "Calculul indemnizației" })).ToContainTextAsync("218,40 lei");
        });
        await InLuna(p, "IONESCU", "Gărzi", "Adaugă o gardă", "Adaugă garda", "06-garzi-ionescu", async () =>
        {
            await p.GetByLabel("Ziua").FillAsync("07.11.2026");
            await p.GetByLabel("Tipul gărzii").SelectOptionAsync(new SelectOptionValue { Label = "Gardă în zi nelucrătoare" });
            await p.GetByLabel("Ore", new() { Exact = true }).FillAsync("24");
        });
        // A doua gardă: formularul rămâne deschis pentru garda următoare.
        await p.GetByLabel("Ziua").FillAsync("12.11.2026");
        await p.GetByLabel("Tipul gărzii").SelectOptionAsync(new SelectOptionValue { Label = "Gardă în zi lucrătoare" });
        await p.GetByLabel("Ore", new() { Exact = true }).FillAsync("16");
        await p.GetByRole(AriaRole.Button, new() { Name = "Adaugă garda" }).ClickAsync();
        await Expect(p.GetByRole(AriaRole.Cell, new() { Name = "12.11.2026" })).ToBeVisibleAsync();
        await Poza(p, "06b-garzi-ionescu-doua");
        await InLuna(p, "MARIN", "Rețineri", "Adaugă o reținere", "Adaugă reținerea", "07-retinere-marin", async () =>
        {
            await p.GetByLabel("Tipul reținerii").SelectOptionAsync(new SelectOptionValue { Label = "Rată CAR" });
            await p.GetByLabel("Suma lunară (lei)").FillAsync("350");
        });

        // 8. Încetarea contractului lui BRATU Gheorghe.
        await Meniu(p, "Angajați");
        await p.GetByLabel("Caută angajat").FillAsync("bratu");
        await p.GetByRole(AriaRole.Link, new() { Name = "BRATU Gheorghe" }).ClickAsync();
        await p.GetByRole(AriaRole.Button, new() { Name = "Încetează contractul" }).ClickAsync();
        await p.GetByLabel("Ultima zi lucrată").FillAsync("30.11.2026");
        await Poza(p, "08a-incetare-bratu");
        await p.GetByRole(AriaRole.Button, new() { Name = "Încetează contractul" }).Last.ClickAsync();
        await Expect(p.GetByText("Plecat la 30.11.2026")).ToBeVisibleAsync();
        await Poza(p, "08b-incetare-bratu-gata");

        // 9. Verificarea lunii: problema gravă a lui RADU, repararea din fișă.
        await Meniu(p, "Calculul lunii");
        var randRadu = p.GetByRole(AriaRole.Row).Filter(new() { HasText = "RADU" });
        await Expect(randRadu).ToContainTextAsync("martie 2018");
        await Poza(p, "09a-verificare-probleme");
        await randRadu.GetByRole(AriaRole.Link, new() { Name = "Fișa" }).ClickAsync();
        await Poza(p, "09b-fisa-radu");
        // „Fișa” din lista de probleme deschide fișa direct la încadrare, unde se repară.
        await Expect(p.GetByRole(AriaRole.Tab, new() { Name = "Încadrare și salariu" })).ToHaveAttributeAsync("aria-selected", "true");
        await p.GetByRole(AriaRole.Button, new() { Name = "Schimbă încadrarea sau salariul" }).ClickAsync();
        // Salariul de acum se vede scris ca în restul programului, cu punct la mii.
        await Expect(p.GetByLabel("Salariul de încadrare (lei)")).ToHaveValueAsync("13.050");
        await p.GetByLabel("Salariul din martie 2018 (lei)").FillAsync("9.870");
        await Poza(p, "09c-schimbare-incadrare-radu");
        await p.GetByRole(AriaRole.Button, new() { Name = "Salvează schimbarea" }).ClickAsync();
        await Expect(p.GetByText("9.870 lei").First).ToBeVisibleAsync();
        await Meniu(p, "Calculul lunii");
        await Expect(p.GetByText("Toți se pot calcula", new() { Exact = false })).ToBeVisibleAsync(new() { Timeout = 60_000 });
        await Poza(p, "09d-verificare-fara-probleme-grave");

        // 10. Calculul, statul de plată, fluturașul lui STAN.
        await p.GetByRole(AriaRole.Button, new() { Name = "Calculează luna", Exact = true }).ClickAsync();
        await Expect(p.GetByText("Luna a fost calculată pe")).ToBeVisibleAsync(new() { Timeout = 60_000 });
        await Poza(p, "10a-calculat");
        await Meniu(p, "Stat de plată");
        await Expect(p.GetByRole(AriaRole.Cell, new() { Name = "Secția Chirurgie generală", Exact = true })).ToBeVisibleAsync();
        await Poza(p, "10b-stat-de-plata");
        await Meniu(p, "Angajați");
        await p.GetByLabel("Caută angajat").FillAsync("stan");
        await p.GetByRole(AriaRole.Link, new() { Name = "STAN Ioana" }).ClickAsync();
        await p.GetByRole(AriaRole.Tab, new() { Name = "Fluturași" }).ClickAsync();
        await Expect(p.GetByText("Concediu de odihnă").First).ToBeVisibleAsync();
        await Poza(p, "10c-fluturas-stan");

        // 11. Foaia de prezență a Chirurgiei și centralizatorul reținerilor, în PDF.
        await Meniu(p, "Liste lunare");
        await p.GetByLabel("Lista", new() { Exact = true }).SelectOptionAsync(new SelectOptionValue { Label = "Foaia colectivă de prezență" });
        await p.GetByLabel("Locul de muncă").SelectOptionAsync(new SelectOptionValue { Label = "Secția Chirurgie generală" });
        await Expect(p.GetByRole(AriaRole.Table, new() { Name = "Foaia colectivă de prezență" })).ToContainTextAsync("STAN Ioana");
        await Poza(p, "11a-foaia-de-prezenta");
        var foaie = await p.RunAndWaitForDownloadAsync(() => p.GetByRole(AriaRole.Button, new() { Name = "Lista în PDF" }).ClickAsync());
        Assert.EndsWith(".pdf", foaie.SuggestedFilename, StringComparison.Ordinal);
        await p.GetByLabel("Lista", new() { Exact = true }).SelectOptionAsync(new SelectOptionValue { Label = "Centralizatorul reținerilor" });
        await p.GetByLabel("Locul de muncă").SelectOptionAsync(new SelectOptionValue { Label = "Toate" });
        await Expect(p.GetByRole(AriaRole.Table, new() { Name = "Centralizatorul reținerilor" })).ToBeVisibleAsync();
        await Poza(p, "11b-centralizator-retineri");
        await p.RunAndWaitForDownloadAsync(() => p.GetByRole(AriaRole.Button, new() { Name = "Lista în PDF" }).ClickAsync());

        // 12. Plata pe card: lista pentru Banca Transilvania.
        await Meniu(p, "Plata pe card");
        await Expect(p.GetByRole(AriaRole.Row).Filter(new() { HasText = "Banca Transilvania" }).First).ToBeVisibleAsync();
        await Poza(p, "12-plata-pe-card");
        var lista = await p.RunAndWaitForDownloadAsync(() =>
            p.GetByRole(AriaRole.Button, new() { Name = "Descarcă lista Excel pentru Banca Transilvania" }).ClickAsync());
        Assert.EndsWith(".xlsx", lista.SuggestedFilename, StringComparison.Ordinal);

        // 13. Declarația D112.
        await Meniu(p, "Declarația D112");
        await Expect(p.GetByText("Declarația e completă și a trecut verificările ANAF.")).ToBeVisibleAsync(new() { Timeout = 60_000 });
        await Poza(p, "13-d112");
        var d112 = await p.RunAndWaitForDownloadAsync(() => p.GetByRole(AriaRole.Link, new() { Name = "Descarcă fișierul D112" }).ClickAsync());
        Assert.Equal("D112_11223342_2026_11.xml", d112.SuggestedFilename);

        // 14. Închiderea lunii.
        await Meniu(p, "Închiderea lunii");
        await Poza(p, "14a-inchidere");
        await p.GetByRole(AriaRole.Button, new() { Name = "Închide luna noiembrie 2026" }).ClickAsync();
        await Poza(p, "14b-inchidere-confirmare");
        await p.GetByRole(AriaRole.Alertdialog).GetByRole(AriaRole.Button, new() { Name = "Închide luna" }).ClickAsync();
        await Expect(p.GetByText("Luna noiembrie 2026 a fost închisă.").First).ToBeVisibleAsync();
        await Poza(p, "14c-inchisa");
    }

    private static async Task Meniu(IPage p, string ecran)
    {
        await p.GetByRole(AriaRole.Navigation).GetByRole(AriaRole.Link, new() { Name = ecran, Exact = true }).First.ClickAsync();
        await p.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    /// <summary>Luna de lucru, din meniu: angajatul căutat după nume, fila lui, formularul; după salvare rămâne o poză.</summary>
    private static async Task InLuna(IPage p, string nume, string fila, string deschide, string salveaza, string poza, Func<Task> completeaza)
    {
        await Meniu(p, "Luna de lucru");
        var cauta = p.GetByRole(AriaRole.Navigation, new() { Name = "Angajații din lună" }).GetByLabel("Caută angajat");
        await cauta.FillAsync(nume);
        await cauta.PressAsync("Enter");
        await Expect(p.GetByRole(AriaRole.Region).Filter(new() { HasText = nume }).First).ToBeVisibleAsync();
        await p.GetByRole(AriaRole.Tab, new() { NameRegex = new Regex($@"^{Regex.Escape(fila)}( \(\d+\))?$") }).ClickAsync();
        await p.GetByRole(AriaRole.Button, new() { Name = deschide }).ClickAsync();
        await completeaza();
        await Poza(p, poza + "-formular");
        await p.GetByRole(AriaRole.Button, new() { Name = salveaza }).ClickAsync();
        await p.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await Poza(p, poza);
    }

    private static async Task Poza(IPage p, string nume) =>
        await p.ScreenshotAsync(new() { Path = Path.Combine(Poze, nume + ".png"), FullPage = true });
}
