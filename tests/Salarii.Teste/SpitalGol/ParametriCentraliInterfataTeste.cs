using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using Salarii.Catalog;
using Salarii.Domeniu;
using Salarii.Servicii;
using Salarii.Teste.MultiSpital;
using static Microsoft.Playwright.Assertions;

namespace Salarii.Teste.SpitalGol;

/// <summary>
/// Parametrii legali centrali prin interfață: super-adminul adaugă o valoare nouă, verifică ce se schimbă în spitale și o
/// trimite; administratorul spitalului vede apoi ce s-a schimbat la Setări, Parametri legali. Se sare fără baza de date
/// sau fără browser.
/// </summary>
[Collection(ColectieMultiSpital.Nume)]
public sealed class ParametriCentraliInterfataTeste(MediuMultiSpital m) : TesteApi(m)
{
    private const string Cod = "centraliui";

    [Fact]
    public async Task Super_adminul_trimite_o_valoare_noua_iar_spitalul_vede_ce_s_a_schimbat()
    {
        Mediu.SariDacaLipseste();
        await using (var scope = Mediu.Scope())
        {
            var spitale = scope.ServiceProvider.GetRequiredService<ServiciuSpitale>();
            var conturi = scope.ServiceProvider.GetRequiredService<UserManager<Utilizator>>();
            var spital = spitale.Creeaza(new SpitalNou(Cod, "Spitalul parametrilor"));
            spitale.AplicaSablonNational(spital, "test");
            await conturi.CreeazaContAsync($"admin@{Cod}.test.ro", "Ana Administrator", Mediu.ParolaTest, Roluri.AdministratorSpital, spital);
        }
        // Spitalul a pus singur alt salariu minim din septembrie.
        var api = await Logat($"admin@{Cod}.test.ro");
        await Citeste<StareLuni>(await api.PostAsJsonAsync("/api/spital/luna/pornire", new { luna = "2026-09-01" }, Ct));
        await Citeste<ParametruDto>(await api.PostAsJsonAsync($"/api/spital/parametri-legali/{CoduriParametri.SalariuMinim}",
            new { valoare = "5000", dinLuna = "2026-09-01" }, Ct));

        await using var program = await InterfataPornita.PornesteAsync(Mediu);
        var a = await program.PaginaNouaAsync();
        var s = await program.PaginaNouaAsync();
        try
        {
            await Intra(a, MediuMultiSpital.SuperAdmin);
            await a.GetByRole(AriaRole.Link, new() { Name = "Parametri legali" }).ClickAsync();
            await Expect(a.GetByRole(AriaRole.Heading, new() { Name = "Parametri legali", Exact = true })).ToBeVisibleAsync();

            // Valoare nouă: câștigul salarial mediu din ianuarie 2028.
            await a.GetByRole(AriaRole.Button, new() { Name = "Valoare nouă: Câștigul salarial mediu brut" }).ClickAsync();
            await a.GetByLabel("Valoarea nouă (lei)").FillAsync("9.999");
            await a.GetByLabel("Se aplică din luna").SelectOptionAsync(new SelectOptionValue { Label = "ianuarie 2028" });
            await a.GetByRole(AriaRole.Button, new() { Name = "Salvează" }).ClickAsync();
            await Expect(a.GetByRole(AriaRole.Row).Filter(new() { HasText = "Câștigul salarial mediu brut" }))
                .ToContainTextAsync("Din 01.01.2028: 9.999 lei, adăugată aici");

            // Ce se schimbă în spitalul nostru, apoi trimiterea.
            await a.GetByRole(AriaRole.Button, new() { Name = "Verifică ce se schimbă în spitale" }).ClickAsync();
            var tabel = a.GetByRole(AriaRole.Table, new() { Name = "Ce se schimbă: Spitalul parametrilor" });
            await Expect(tabel).ToBeVisibleAsync(new() { Timeout = 60_000 });
            await Expect(tabel.GetByRole(AriaRole.Row).Filter(new() { HasText = "Salariul minim brut" }))
                .ToContainTextAsync(new Regex(@"septembrie 2026\s*5\.000 lei\s*4\.325 lei"));
            await Expect(tabel.GetByRole(AriaRole.Row).Filter(new() { HasText = "Câștigul salarial mediu brut" })).ToContainTextAsync("9.999 lei");
            await a.GetByRole(AriaRole.Button, new() { Name = "Trimite la toate spitalele" }).ClickAsync();
            await a.GetByRole(AriaRole.Button, new() { Name = "Trimite", Exact = true }).ClickAsync();
            await Expect(a.GetByText(new Regex(@"^Valorile au ajuns la"))).ToBeVisibleAsync(new() { Timeout = 60_000 });
            await Expect(a.GetByText(new Regex(@"^Trimiși ultima dată pe"))).ToBeVisibleAsync();

            // În spital: mesajul cu ce s-a schimbat și valoarea centrală.
            await Intra(s, $"admin@{Cod}.test.ro");
            await s.GotoAsync("/setari?grupa=parametri-legali");
            await Expect(s.GetByText(new Regex(@"^Parametrii legali au fost actualizați pe"))).ToBeVisibleAsync();
            var schimbari = s.GetByRole(AriaRole.Table, new() { Name = "Ce s-a schimbat la ultima actualizare" });
            await Expect(schimbari.GetByRole(AriaRole.Row).Filter(new() { HasText = "Salariul minim brut" })).ToContainTextAsync("5.000 lei");
            await Expect(s.GetByRole(AriaRole.Row).Filter(new() { HasText = "Salariul minim brut" }).Last).ToContainTextAsync("4.325 lei");
        }
        catch (Exception)
        {
            foreach (var (pagina, nume) in new[] { (a, "admin"), (s, "spital") })
            {
                string poza = Path.Combine(Path.GetTempPath(), $"salarii_parametri_{nume}.png");
                await pagina.ScreenshotAsync(new() { Path = poza, FullPage = true });
                TestContext.Current.TestOutputHelper?.WriteLine($"Ecranul ({nume}): {poza} ({pagina.Url})");
            }
            throw;
        }
        finally
        {
            // Valorile centrale ale testului se scot și spitalele revin la șablon (ca celelalte teste să nu le vadă).
            await using var scope = Mediu.Scope();
            await scope.ServiceProvider.GetRequiredService<CatalogDbContext>().ValoriParametriCentrale.ExecuteDeleteAsync(Ct);
            scope.ServiceProvider.GetRequiredService<ServiciuParametriCentrali>().Trimite("test");
        }
    }

    private async Task Intra(IPage p, string email)
    {
        await p.GotoAsync("/logare");
        await p.GetByLabel("E-mail").FillAsync(email);
        await p.GetByLabel("Parola").FillAsync(Mediu.ParolaTest);
        await p.GetByRole(AriaRole.Button, new() { Name = "Intră în cont" }).ClickAsync();
        await Expect(p).Not.ToHaveURLAsync(new Regex("/logare$"));
    }
}
