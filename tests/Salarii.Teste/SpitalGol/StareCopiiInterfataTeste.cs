using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using Salarii.Catalog;
using Salarii.Catalog.Copii;
using Salarii.Domeniu;
using Salarii.Teste.MultiSpital;
using static Microsoft.Playwright.Assertions;

namespace Salarii.Teste.SpitalGol;

/// <summary>
/// Starea copiilor de siguranță pe ecrane: cu ultima copie bună de acum două zile și o probă de refacere nereușită,
/// super-adminul vede ultima copie și ce nu e în ordine pe pagina de administrare, administratorul spitalului vede
/// avertismentul pe pagina de start, iar cei de la salarizare nu îl văd. Poze în dosarul temporar
/// (salarii_copii_administrare.png, salarii_copii_spital.png). Se sare fără bază de date sau fără browser.
/// </summary>
[Collection(ColectieMultiSpital.Nume)]
public sealed class StareCopiiInterfataTeste(MediuMultiSpital m) : TesteApi(m)
{
    [Fact]
    public async Task Copiile_care_nu_sunt_in_ordine_se_vad_pe_paginile_de_start()
    {
        Mediu.SariDacaLipseste();
        var dosar = Directory.CreateTempSubdirectory("salarii_test_copii_ui_").FullName;
        await using (var scope = Mediu.Scope())
        {
            // Jurnalul catalogului de test are și copiile făcute de alte teste: doar evenimentele de aici contează.
            var catalog = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
            await catalog.JurnalCopii.ExecuteDeleteAsync(Ct);
            var acum = DateTimeOffset.UtcNow;
            catalog.JurnalCopii.AddRange(
                new EvenimentCopie { Data = acum.AddHours(-50), Fel = FelCopie.Copie, Reusita = true, Fisier = "salarii-copie-test.copie", Octeti = 2_400_000, Versiune = "test" },
                new EvenimentCopie { Data = acum.AddHours(-49), Fel = FelCopie.Proba, Reusita = false, Mesaj = "Copia e deteriorată.", Versiune = "test" });
            await catalog.SaveChangesAsync(Ct);
        }
        await ContCuParolaTest("alfa", "copii-ui-admin@alfa.test.ro", Roluri.AdministratorSpital);
        await ContCuParolaTest("alfa", "copii-ui-salarizare@alfa.test.ro", Roluri.Salarizare);
        try
        {
            await using var program = await InterfataPornita.PornesteAsync(Mediu, new Dictionary<string, string> { ["COPII_DIR"] = dosar });

            var a = await Intra(program, MediuMultiSpital.SuperAdmin);
            var sectiune = a.GetByRole(AriaRole.Region, new() { Name = "Copiile de siguranță" });
            await Expect(sectiune).ToContainTextAsync("2,3 MB");
            await Expect(sectiune.GetByRole(AriaRole.Alert)).ToContainTextAsync("Copiile de siguranță nu sunt în ordine");
            await Expect(sectiune.GetByRole(AriaRole.Alert)).ToContainTextAsync("Copia de noapte nu s-a mai făcut de atunci.");
            await Expect(sectiune.GetByRole(AriaRole.Alert)).ToContainTextAsync("nu a reușit: copia nu s-a putut reface. Motivul: Copia e deteriorată.");
            await a.ScreenshotAsync(new() { Path = Path.Combine(Path.GetTempPath(), "salarii_copii_administrare.png"), FullPage = true });

            var s = await Intra(program, "copii-ui-admin@alfa.test.ro");
            await Expect(s.GetByRole(AriaRole.Alert)).ToContainTextAsync("Anunțați persoana care se ocupă de serverul programului.");
            await s.ScreenshotAsync(new() { Path = Path.Combine(Path.GetTempPath(), "salarii_copii_spital.png"), FullPage = true });

            var z = await Intra(program, "copii-ui-salarizare@alfa.test.ro");
            await Expect(z.GetByRole(AriaRole.Heading, new() { Level = 1 })).ToBeVisibleAsync();
            await Expect(z.GetByText("Copiile de siguranță nu sunt în ordine")).Not.ToBeVisibleAsync();
        }
        finally
        {
            await using var scope = Mediu.Scope();
            await scope.ServiceProvider.GetRequiredService<CatalogDbContext>().JurnalCopii.ExecuteDeleteAsync(Ct);
            Directory.Delete(dosar, recursive: true);
        }
    }

    private async Task<IPage> Intra(InterfataPornita program, string email)
    {
        var p = await program.PaginaNouaAsync();
        await p.GotoAsync("/logare");
        await p.GetByLabel("E-mail").FillAsync(email);
        await p.GetByLabel("Parola").FillAsync(Mediu.ParolaTest);
        await p.GetByRole(AriaRole.Button, new() { Name = "Intră în cont" }).ClickAsync();
        await Expect(p.GetByRole(AriaRole.Heading, new() { Level = 1 })).ToBeVisibleAsync();
        return p;
    }
}
