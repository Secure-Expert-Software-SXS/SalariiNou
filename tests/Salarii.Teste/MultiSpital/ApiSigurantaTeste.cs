using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Salarii.Catalog;

namespace Salarii.Teste.MultiSpital;

/// <summary>
/// Siguranța din auditul S5, S8, S9: jurnalul accesului (logări, descărcări), ce află cine nu știe parola, parola provizorie
/// care expiră, antetele paginilor și cererile venite de pe alt site.
/// </summary>
[Collection(ColectieMultiSpital.Nume)]
public sealed class ApiSigurantaTeste(MediuMultiSpital m) : TesteApi(m)
{
    /// <summary>Antetul cu care un test își alege adresa calculatorului (în memorie cererile nu au adresă, deci nici limită).</summary>
    private const string AntetAdresa = "X-Test-Adresa";

    protected override void Configureaza(Microsoft.AspNetCore.Hosting.IWebHostBuilder b) =>
        b.ConfigureServices(s => s.AddSingleton<Microsoft.AspNetCore.Hosting.IStartupFilter, AdresaDinAntet>());

    private sealed class AdresaDinAntet : Microsoft.AspNetCore.Hosting.IStartupFilter
    {
        public Action<Microsoft.AspNetCore.Builder.IApplicationBuilder> Configure(Action<Microsoft.AspNetCore.Builder.IApplicationBuilder> next) => app =>
        {
            Microsoft.AspNetCore.Builder.UseExtensions.Use(app, async (Microsoft.AspNetCore.Http.HttpContext ctx, Func<Task> urm) =>
            {
                if (ctx.Request.Headers.TryGetValue(AntetAdresa, out var a))
                {
                    ctx.Connection.RemoteIpAddress = IPAddress.Parse(a.ToString());
                }
                await urm();
            });
            next(app);
        };
    }

    private async Task<long> SpitalCuConturi(string cod)
    {
        Mediu.SariDacaLipseste();
        await using var scope = Mediu.Scope();
        var spitale = scope.ServiceProvider.GetRequiredService<ServiciuSpitale>();
        var conturi = scope.ServiceProvider.GetRequiredService<UserManager<Utilizator>>();
        var spital = spitale.Creeaza(new SpitalNou(cod, $"Spitalul {cod}"));
        spitale.AplicaSablonNational(spital, "test");
        await conturi.CreeazaContAsync($"admin@{cod}.test.ro", "Admin", Mediu.ParolaTest, Roluri.AdministratorSpital, spital);
        await conturi.CreeazaContAsync($"salarizare@{cod}.test.ro", "Salarizare", Mediu.ParolaTest, Roluri.Salarizare, spital);
        return spital.Id;
    }

    private async Task<List<IntrareAcces>> Jurnal(long spital)
    {
        await using var scope = Mediu.Scope();
        var catalog = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
        return await catalog.JurnalAcces.AsNoTracking().Where(x => x.SpitalId == spital).OrderBy(x => x.Id).ToListAsync(Ct);
    }

    [Fact]
    public async Task Logarile_si_descarcarile_intra_in_jurnalul_accesului()
    {
        const string cod = "acces";
        long id = await SpitalCuConturi(cod);
        var client = Api.CreateClient();
        var r = await client.PostAsJsonAsync("/api/autentificare/logare", new { email = $"salarizare@{cod}.test.ro", parola = "gresita-de-tot" }, Ct);
        Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode);
        var salarizare = await Logat($"salarizare@{cod}.test.ro");
        r = await salarizare.GetAsync("/api/spital/luna/comparare/model", Ct);
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        // O citire obișnuită (nomenclatoarele) nu intră în jurnal.
        Assert.Equal(HttpStatusCode.OK, (await salarizare.GetAsync("/api/spital/nomenclatoare", Ct)).StatusCode);

        var jurnal = await Jurnal(id);
        Assert.Contains(jurnal, x => x.Actiune == JurnalAcces.LogareNereusita && x.Detalii == "parolă greșită" && x.Utilizator == $"salarizare@{cod}.test.ro");
        Assert.Contains(jurnal, x => x.Actiune == JurnalAcces.Logare && x.Utilizator == $"salarizare@{cod}.test.ro");
        Assert.DoesNotContain(jurnal, x => x.Detalii.Contains("omenclatoare", StringComparison.Ordinal));
        Assert.Contains(jurnal, x => x.Actiune == JurnalAcces.Descarcare && x.Detalii.EndsWith(".xlsx", StringComparison.Ordinal));

        // Lista o vede doar administratorul spitalului.
        Assert.Equal(HttpStatusCode.Forbidden, (await salarizare.GetAsync("/api/spital/jurnal-acces", Ct)).StatusCode);
        var admin = await Logat($"admin@{cod}.test.ro");
        var lista = await Citeste<List<IntrareAccesDto>>(await admin.GetAsync("/api/spital/jurnal-acces", Ct));
        Assert.Contains(lista, x => x.Actiune == JurnalAcces.Descarcare);
        Assert.All(lista, x => Assert.Equal(cod, x.Spital));
        await salarizare.PostAsync("/api/autentificare/iesire", null, Ct);
        Assert.Contains(await Jurnal(id), x => x.Actiune == JurnalAcces.Iesire);
    }

    [Fact]
    public async Task Cine_nu_stie_parola_nu_afla_nimic_despre_cont()
    {
        const string cod = "acces_blocat";
        await SpitalCuConturi(cod);
        var admin = await Logat($"admin@{cod}.test.ro");
        var conturi = await Citeste<List<ContSpitalDto>>(await admin.GetAsync("/api/spital/utilizatori", Ct));
        string idSalarizare = conturi.Single(x => x.Email == $"salarizare@{cod}.test.ro").Id;
        await Citeste<ContSpitalDto>(await admin.PostAsync($"/api/spital/utilizatori/{idSalarizare}/blocare", null, Ct));

        var client = Api.CreateClient();
        // Cu parola greșită: același mesaj ca la un e-mail fără cont.
        var r = await client.PostAsJsonAsync("/api/autentificare/logare", new { email = $"salarizare@{cod}.test.ro", parola = "gresita-de-tot" }, Ct);
        Assert.Equal((HttpStatusCode.Unauthorized, "E-mail sau parolă greșită."), (r.StatusCode, await Detaliu(r)));
        r = await client.PostAsJsonAsync("/api/autentificare/logare", new { email = $"nimeni@{cod}.test.ro", parola = "gresita-de-tot" }, Ct);
        Assert.Equal((HttpStatusCode.Unauthorized, "E-mail sau parolă greșită."), (r.StatusCode, await Detaliu(r)));
        // Cu parola bună: motivul adevărat.
        r = await client.PostAsJsonAsync("/api/autentificare/logare", new { email = $"salarizare@{cod}.test.ro", parola = Mediu.ParolaTest }, Ct);
        Assert.Equal((HttpStatusCode.Forbidden, "Contul a fost blocat de administratorul spitalului."), (r.StatusCode, await Detaliu(r)));
    }

    [Fact]
    public async Task Parola_provizorie_expira_dupa_7_zile()
    {
        const string cod = "acces_provizoriu";
        await SpitalCuConturi(cod);
        var admin = await Logat($"admin@{cod}.test.ro");
        var nou = await Citeste<ContCuParolaDto>(await admin.PostAsJsonAsync("/api/spital/utilizatori",
            new ContNouDate($"nou@{cod}.test.ro", "Coleg nou", Roluri.Consultare), OptiuniJson, Ct));

        await using (var scope = Mediu.Scope())
        {
            var catalog = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
            var u = await catalog.Users.SingleAsync(x => x.Email == $"nou@{cod}.test.ro", Ct);
            Assert.NotNull(u.ParolaProvizorieDeLa);
            await catalog.Users.Where(x => x.Id == u.Id).ExecuteUpdateAsync(x => x.SetProperty(y => y.ParolaProvizorieDeLa, DateTimeOffset.UtcNow.AddDays(-8)), Ct);
        }
        var r = await Api.CreateClient().PostAsJsonAsync("/api/autentificare/logare", new { email = $"nou@{cod}.test.ro", parola = nou.ParolaProvizorie }, Ct);
        Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode);
        Assert.Contains("Parola provizorie a expirat", await Detaliu(r));

        // Administratorul dă o parolă nouă: merge din nou.
        var parolaNoua = await Citeste<ContCuParolaDto>(await admin.PostAsync($"/api/spital/utilizatori/{nou.Cont.Id}/parola-noua", null, Ct));
        await PrimaIntrare($"nou@{cod}.test.ro", parolaNoua.ParolaProvizorie);
    }

    [Fact]
    public async Task Paginile_au_antetele_de_siguranta_si_cererile_de_pe_alt_site_sunt_refuzate()
    {
        const string cod = "acces_antete";
        await SpitalCuConturi(cod);
        var c = await Logat($"salarizare@{cod}.test.ro");
        var r = await c.GetAsync("/api/eu", Ct);
        Assert.Equal("DENY", r.Headers.GetValues("X-Frame-Options").Single());
        Assert.Equal("nosniff", r.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Contains("frame-ancestors 'none'", r.Headers.GetValues("Content-Security-Policy").Single());
        Assert.True(r.Headers.CacheControl?.NoStore);
        Assert.False(r.Headers.Contains("Server"));

        // O cerere care schimbă date, trimisă de pe alt site din browserul celui logat.
        var cerere = new HttpRequestMessage(HttpMethod.Post, "/api/spital/luna/calcul");
        cerere.Headers.Add("Sec-Fetch-Site", "cross-site");
        Assert.Equal(HttpStatusCode.Forbidden, (await c.SendAsync(cerere, Ct)).StatusCode);
        cerere = new HttpRequestMessage(HttpMethod.Post, "/api/spital/luna/calcul");
        cerere.Headers.Add("Origin", "https://alt-site.example");
        Assert.Equal(HttpStatusCode.Forbidden, (await c.SendAsync(cerere, Ct)).StatusCode);
        // Din pagina programului, aceeași cerere trece de verificare (aici: luna nepornită, deci 400 cu mesaj).
        cerere = new HttpRequestMessage(HttpMethod.Post, "/api/spital/luna/calcul");
        cerere.Headers.Add("Sec-Fetch-Site", "same-origin");
        Assert.Equal(HttpStatusCode.BadRequest, (await c.SendAsync(cerere, Ct)).StatusCode);
    }

    [Fact]
    public async Task Prea_multe_logari_de_la_acelasi_calculator_se_opresc_un_minut()
    {
        Mediu.SariDacaLipseste();
        var client = Api.CreateClient();
        client.DefaultRequestHeaders.Add(AntetAdresa, "10.20.30.40");
        for (int i = 0; i < 10; i++)
        {
            var r = await client.PostAsJsonAsync("/api/autentificare/logare", new { email = $"ghicit{i}@limita.test.ro", parola = "orice" }, Ct);
            Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode);
        }
        var oprit = await client.PostAsJsonAsync("/api/autentificare/logare", new { email = "ghicit@limita.test.ro", parola = "orice" }, Ct);
        Assert.Equal(HttpStatusCode.TooManyRequests, oprit.StatusCode);
        Assert.Contains("Așteptați un minut", await oprit.Content.ReadAsStringAsync(Ct));

        // Alt calculator nu e oprit.
        var altul = Api.CreateClient();
        altul.DefaultRequestHeaders.Add(AntetAdresa, "10.20.30.41");
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await altul.PostAsJsonAsync("/api/autentificare/logare", new { email = "ghicit@limita.test.ro", parola = "orice" }, Ct)).StatusCode);
    }

    [Fact]
    public async Task O_angajare_fara_incadrare_primeste_mesaj_nu_eroare_de_program()
    {
        const string cod = "acces_cerere";
        await SpitalCuConturi(cod);
        var c = await Logat($"salarizare@{cod}.test.ro");
        var r = await c.PostAsync("/api/spital/angajati",
            new StringContent("""{"incadrare": null, "contract": null}""", System.Text.Encoding.UTF8, "application/json"), Ct);
        var probleme = await Probleme(r);
        Assert.Contains("Lipsește încadrarea", string.Join(" ", probleme["incadrare"]));
        Assert.Contains("contract", probleme.Keys);
    }
}
