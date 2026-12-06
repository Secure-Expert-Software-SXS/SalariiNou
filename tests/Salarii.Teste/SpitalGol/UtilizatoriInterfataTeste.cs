using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using Salarii.Catalog;
using Salarii.Teste.MultiSpital;
using static Microsoft.Playwright.Assertions;

namespace Salarii.Teste.SpitalGol;

/// <summary>
/// Conturile prin interfață: administratorul spitalului face un cont nou și vede parola provizorie; colegul intră cu
/// ea (în alt browser), e dus direct la „Parola mea”, își alege o parolă nouă și ajunge la pagina de start.
/// </summary>
[Collection(ColectieMultiSpital.Nume)]
public sealed class UtilizatoriInterfataTeste(MediuMultiSpital m) : TesteApi(m)
{
    private const string Cod = "conturiui";

    [Fact]
    public async Task Contul_nou_intra_cu_parola_provizorie_si_isi_alege_una_noua()
    {
        Mediu.SariDacaLipseste();
        await using (var scope = Mediu.Scope())
        {
            var spitale = scope.ServiceProvider.GetRequiredService<ServiciuSpitale>();
            var conturi = scope.ServiceProvider.GetRequiredService<UserManager<Utilizator>>();
            var spital = spitale.Creeaza(new SpitalNou(Cod, "Spitalul conturilor"));
            await conturi.CreeazaContAsync($"admin@{Cod}.test.ro", "Ana Administrator", Mediu.ParolaTest, Roluri.AdministratorSpital, spital);
        }

        await using var program = await InterfataPornita.PornesteAsync(Mediu);
        var admin = await program.PaginaNouaAsync();
        var coleg = await program.PaginaNouaAsync();
        try
        {
            // ---- Administratorul face contul.
            await Intra(admin, $"admin@{Cod}.test.ro", Mediu.ParolaTest);
            await admin.GetByRole(AriaRole.Link, new() { Name = "Utilizatori" }).ClickAsync();
            await admin.GetByRole(AriaRole.Button, new() { Name = "Adaugă un cont" }).ClickAsync();
            await admin.GetByLabel("E-mail").FillAsync($"maria@{Cod}.test.ro");
            await admin.GetByLabel("Numele și prenumele").FillAsync("Maria Salarizare");
            await admin.GetByLabel("Rolul").SelectOptionAsync(new SelectOptionValue { Label = "Salarizare" });
            await admin.GetByRole(AriaRole.Button, new() { Name = "Creează contul" }).ClickAsync();
            var mesaj = admin.GetByRole(AriaRole.Status).Filter(new() { HasText = "Parola provizorie pentru Maria Salarizare" });
            await Expect(mesaj).ToBeVisibleAsync();
            string provizorie = (await mesaj.Locator("p").First.InnerTextAsync()).Trim();
            Assert.Matches("^[a-z2-9]{4}(-[a-z2-9]{4}){3}$", provizorie);
            await Expect(admin.GetByRole(AriaRole.Row).Filter(new() { HasText = "Maria Salarizare" }))
                .ToContainTextAsync("nu și-a schimbat încă parola provizorie");

            // ---- Colegul intră cu parola provizorie: poate doar să și-o schimbe.
            await Intra(coleg, $"maria@{Cod}.test.ro", provizorie);
            await Expect(coleg).ToHaveURLAsync(new Regex("/parola$"));
            await Expect(coleg.GetByText("Ați intrat cu o parolă provizorie")).ToBeVisibleAsync();
            await coleg.GotoAsync("/angajati");
            await Expect(coleg).ToHaveURLAsync(new Regex("/parola$"));

            await coleg.GetByLabel("Parola provizorie").FillAsync(provizorie);
            await coleg.GetByLabel("Parola nouă", new() { Exact = true }).FillAsync("ceaiul de dimineata e bun");
            await coleg.GetByLabel("Parola nouă, încă o dată").FillAsync("ceaiul de dimineata e rau");
            await coleg.GetByRole(AriaRole.Button, new() { Name = "Schimbă parola" }).ClickAsync();
            await Expect(coleg.GetByText("Cele două parole noi nu sunt la fel.")).ToBeVisibleAsync();
            await coleg.GetByLabel("Parola nouă, încă o dată").FillAsync("ceaiul de dimineata e bun");
            await coleg.GetByRole(AriaRole.Button, new() { Name = "Schimbă parola" }).ClickAsync();

            // ---- Acum lucrează: pagina de start, cu meniul spitalului.
            await Expect(coleg).ToHaveURLAsync(new Regex("/$"));
            await Expect(coleg.GetByRole(AriaRole.Link, new() { Name = "Angajați" })).ToBeVisibleAsync();
            await admin.ReloadAsync();
            await Expect(admin.GetByRole(AriaRole.Row).Filter(new() { HasText = "Maria Salarizare" })).ToContainTextAsync("Activ");
            await Expect(admin.GetByRole(AriaRole.Row).Filter(new() { HasText = "Maria Salarizare" }))
                .Not.ToContainTextAsync("provizorie");
        }
        catch (Exception)
        {
            foreach (var (pagina, nume) in new[] { (admin, "admin"), (coleg, "coleg") })
            {
                string poza = Path.Combine(Path.GetTempPath(), $"salarii_conturi_{nume}.png");
                await pagina.ScreenshotAsync(new() { Path = poza, FullPage = true });
                TestContext.Current.TestOutputHelper?.WriteLine($"Ecranul ({nume}): {poza} ({pagina.Url})");
            }
            throw;
        }
    }

    private static async Task Intra(IPage p, string email, string parola)
    {
        await p.GotoAsync("/logare");
        await p.GetByLabel("E-mail").FillAsync(email);
        await p.GetByLabel("Parola").FillAsync(parola);
        await p.GetByRole(AriaRole.Button, new() { Name = "Intră în cont" }).ClickAsync();
        await Expect(p).Not.ToHaveURLAsync(new Regex("/logare$"));
    }
}
