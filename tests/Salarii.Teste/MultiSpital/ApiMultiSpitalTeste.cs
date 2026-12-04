using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Salarii.Catalog;

namespace Salarii.Teste.MultiSpital;

/// <summary>
/// API-ul pornit în memorie, pe mediul de test cu două spitale. Verifică logarea, rolurile și, mai ales, că fiecare
/// utilizator vede doar datele spitalului său.
/// </summary>
[Collection(ColectieMultiSpital.Nume)]
public sealed class ApiMultiSpitalTeste(MediuMultiSpital mediu) : IDisposable
{
    private WebApplicationFactory<Program>? _api;

    private WebApplicationFactory<Program> Api => _api ??= new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
    {
        foreach (var (cheie, valoare) in mediu.Setari)
        {
            b.UseSetting(cheie, valoare);
        }
    });

    public void Dispose() => _api?.Dispose();

    private async Task<HttpClient> Logat(string email, string? parola = null)
    {
        mediu.SariDacaLipseste();
        var client = Api.CreateClient();
        var r = await client.PostAsJsonAsync("/api/autentificare/logare", new { email, parola = parola ?? mediu.ParolaTest }, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NoContent, r.StatusCode);
        return client;
    }

    private static async Task<JsonElement> Json(HttpResponseMessage r)
    {
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        return await r.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
    }

    /// <summary>Mesajul de eroare din răspuns (câmpul „detail”).</summary>
    private static async Task<string> Detaliu(HttpResponseMessage r) =>
        (await r.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken)).GetProperty("detail").GetString() ?? "";

    [Fact]
    public async Task Fara_logare_nu_se_vede_nimic()
    {
        mediu.SariDacaLipseste();
        var client = Api.CreateClient();
        var ct = TestContext.Current.CancellationToken;
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/stare", ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/eu", ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/spital/rezumat", ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/admin/spitale", ct)).StatusCode);
    }

    [Fact]
    public async Task Parola_gresita_e_refuzata()
    {
        mediu.SariDacaLipseste();
        var client = Api.CreateClient();
        var ct = TestContext.Current.CancellationToken;
        var r = await client.PostAsJsonAsync("/api/autentificare/logare", new { email = MediuMultiSpital.UtilizatorBeta, parola = "gresita-dar-lunga" }, ct);
        Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode);
        r = await client.PostAsJsonAsync("/api/autentificare/logare", new { email = "nu-exista@test.ro", parola = "orice-parola-lunga" }, ct);
        Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode);
    }

    [Fact]
    public async Task Fiecare_utilizator_vede_doar_spitalul_lui()
    {
        var ct = TestContext.Current.CancellationToken;
        var alfa = await Logat(MediuMultiSpital.UtilizatorAlfa);
        var beta = await Logat(MediuMultiSpital.UtilizatorBeta);

        var rAlfa = await Json(await alfa.GetAsync("/api/spital/rezumat", ct));
        Assert.Equal("alfa", rAlfa.GetProperty("spital").GetProperty("cod").GetString());
        Assert.Equal(2, rAlfa.GetProperty("persoane").GetInt32());

        var rBeta = await Json(await beta.GetAsync("/api/spital/rezumat", ct));
        Assert.Equal("beta", rBeta.GetProperty("spital").GetProperty("cod").GetString());
        Assert.Equal(1, rBeta.GetProperty("persoane").GetInt32());

        var eu = await Json(await alfa.GetAsync("/api/eu", ct));
        Assert.Equal(MediuMultiSpital.UtilizatorAlfa, eu.GetProperty("email").GetString());
        Assert.Equal(["Salarizare"], eu.GetProperty("roluri").EnumerateArray().Select(x => x.GetString()));

        // Un utilizator de spital nu are acces la administrare.
        Assert.Equal(HttpStatusCode.Forbidden, (await alfa.GetAsync("/api/admin/spitale", ct)).StatusCode);
        var r = await alfa.PostAsJsonAsync("/api/admin/spitale", new { cod = "intrus", nume = "Intrus" }, ct);
        Assert.Equal(HttpStatusCode.Forbidden, r.StatusCode);

        // După ieșire, sesiunea nu mai e valabilă.
        Assert.Equal(HttpStatusCode.NoContent, (await alfa.PostAsync("/api/autentificare/iesire", null, ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await alfa.GetAsync("/api/spital/rezumat", ct)).StatusCode);
    }

    [Fact]
    public async Task Super_adminul_administreaza_spitalele_dar_nu_lucreaza_in_ele()
    {
        var ct = TestContext.Current.CancellationToken;
        var admin = await Logat(MediuMultiSpital.SuperAdmin);
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.GetAsync("/api/spital/rezumat", ct)).StatusCode);

        var lista = await Json(await admin.GetAsync("/api/admin/spitale", ct));
        var coduri = lista.EnumerateArray().Select(s => s.GetProperty("cod").GetString()).ToList();
        Assert.Contains("alfa", coduri);
        Assert.Contains("beta", coduri);

        // Spital nou din API: baza lui apare, cu cheia lui; al doilea cu același cod e refuzat cu un mesaj clar.
        var r = await admin.PostAsJsonAsync("/api/admin/spitale", new { cod = "gama", nume = "Spitalul gama", cui = "123" }, ct);
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        Assert.True(await mediu.BazaExista(mediu.NumeBaza("gama")));
        Assert.True(File.Exists(Path.Combine(mediu.DirChei, "gama.cheie")));
        r = await admin.PostAsJsonAsync("/api/admin/spitale", new { cod = "gama", nume = "Alt gama" }, ct);
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Contains("există deja", await Detaliu(r), StringComparison.OrdinalIgnoreCase);

        // Configurarea din șablon: o dată da, a doua oară nu.
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsync("/api/admin/spitale/gama/sablon", null, ct)).StatusCode);
        r = await admin.PostAsync("/api/admin/spitale/gama/sablon", null, ct);
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Contains("are deja configurarea", await Detaliu(r));

        // Cont nou în spital: parola scurtă e refuzată; cu o parolă bună contul merge și vede doar spitalul gama.
        r = await admin.PostAsJsonAsync("/api/admin/spitale/gama/utilizatori",
            new { email = "contabil@gama.test.ro", numeComplet = "Contabil gama", parola = "scurta", rol = "Contabilitate" }, ct);
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Contains("cel puțin 12 caractere", await Detaliu(r));
        r = await admin.PostAsJsonAsync("/api/admin/spitale/gama/utilizatori",
            new { email = "contabil@gama.test.ro", numeComplet = "Contabil gama", parola = mediu.ParolaTest, rol = "SuperAdmin" }, ct);
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        r = await admin.PostAsJsonAsync("/api/admin/spitale/gama/utilizatori",
            new { email = "contabil@gama.test.ro", numeComplet = "Contabil gama", parola = mediu.ParolaTest, rol = "Contabilitate" }, ct);
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);

        var gama = await Logat("contabil@gama.test.ro");
        var rezumat = await Json(await gama.GetAsync("/api/spital/rezumat", ct));
        Assert.Equal("gama", rezumat.GetProperty("spital").GetProperty("cod").GetString());
        Assert.Equal(0, rezumat.GetProperty("persoane").GetInt32());

        // Jurnalul catalogului arată cine a creat spitalul.
        await using var scope = mediu.Scope();
        var catalog = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
        Assert.Contains(catalog.Jurnal, j => j.Tabel == "spitale" && j.Utilizator == MediuMultiSpital.SuperAdmin);
    }

    [Fact]
    public async Task Dupa_cinci_parole_gresite_contul_se_blocheaza()
    {
        var ct = TestContext.Current.CancellationToken;
        var admin = await Logat(MediuMultiSpital.SuperAdmin);
        var r = await admin.PostAsJsonAsync("/api/admin/spitale/beta/utilizatori",
            new { email = "blocat@beta.test.ro", numeComplet = "Cont blocat", parola = mediu.ParolaTest, rol = "Consultare" }, ct);
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);

        var client = Api.CreateClient();
        for (int i = 0; i < ServiciiCatalog.IncercariGresitePanaLaBlocare; i++)
        {
            r = await client.PostAsJsonAsync("/api/autentificare/logare", new { email = "blocat@beta.test.ro", parola = $"gresita-numarul-{i}" }, ct);
            Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode);
        }
        // Acum nici parola corectă nu mai merge, până trece timpul de blocare.
        r = await client.PostAsJsonAsync("/api/autentificare/logare", new { email = "blocat@beta.test.ro", parola = mediu.ParolaTest }, ct);
        Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode);
        Assert.Contains("blocat temporar", await Detaliu(r));
    }

    [Fact]
    public async Task Un_spital_dezactivat_nu_mai_are_acces()
    {
        var ct = TestContext.Current.CancellationToken;
        var admin = await Logat(MediuMultiSpital.SuperAdmin);
        Assert.Equal(HttpStatusCode.Created, (await admin.PostAsJsonAsync("/api/admin/spitale", new { cod = "delta", nume = "Spitalul delta" }, ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await admin.PostAsJsonAsync("/api/admin/spitale/delta/utilizatori",
            new { email = "salarizare@delta.test.ro", numeComplet = "Salarizare delta", parola = mediu.ParolaTest, rol = "Salarizare" }, ct)).StatusCode);
        var delta = await Logat("salarizare@delta.test.ro");
        Assert.Equal(HttpStatusCode.OK, (await delta.GetAsync("/api/spital/rezumat", ct)).StatusCode);

        await using (var scope = mediu.Scope())
        {
            scope.ServiceProvider.GetRequiredService<ServiciuSpitale>().Dezactiveaza("delta");
        }

        // Sesiunea deschisă pierde accesul imediat, iar o logare nouă e refuzată.
        Assert.Equal(HttpStatusCode.Forbidden, (await delta.GetAsync("/api/spital/rezumat", ct)).StatusCode);
        var r = await Api.CreateClient().PostAsJsonAsync("/api/autentificare/logare", new { email = "salarizare@delta.test.ro", parola = mediu.ParolaTest }, ct);
        Assert.Equal(HttpStatusCode.Forbidden, r.StatusCode);
    }
}
