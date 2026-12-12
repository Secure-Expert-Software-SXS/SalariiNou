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
public sealed class ApiMultiSpitalTeste(MediuMultiSpital m) : TesteApi(m)
{
    [Fact]
    public async Task Fara_logare_nu_se_vede_nimic()
    {
        Mediu.SariDacaLipseste();
        var client = Api.CreateClient();
        var ct = TestContext.Current.CancellationToken;
        // Starea e deschisă oricui (scripturile de instalare și actualizare o citesc): spune versiunea, fără alte date.
        var stare = await client.GetAsync("/stare", ct);
        Assert.Equal(HttpStatusCode.OK, stare.StatusCode);
        Assert.Equal("""{"stare":"ok","versiune":"dezvoltare"}""", await stare.Content.ReadAsStringAsync(ct));
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/eu", ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/spital/rezumat", ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/admin/spitale", ct)).StatusCode);
    }

    [Fact]
    public async Task Parola_gresita_e_refuzata()
    {
        Mediu.SariDacaLipseste();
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

        var coduri = (await Json(await admin.GetAsync("/api/admin/spitale", ct))).EnumerateArray().Select(s => s.GetProperty("cod").GetString()).ToList();
        Assert.Contains("alfa", coduri);
        Assert.Contains("beta", coduri);

        // Spital nou: toate datele se verifică înainte să se creeze ceva.
        var p = await Probleme(await admin.PostAsJsonAsync("/api/admin/spitale", new SpitalNouDate("Gama!", " ", "RO12345675", null, true,
            new AdministratorNouDate("nu-e-email", "")), ct));
        Assert.Equal(["administrator.email", "administrator.numeComplet", "cod", "cui", "nume"], p.Keys.Order());
        Assert.Contains("cifra de control", Assert.Single(p["cui"]), StringComparison.Ordinal);
        Assert.False(await Mediu.BazaExista(Mediu.NumeBaza("gama")));

        // Pus în funcțiune: baza și cheia lui, configurarea din șablon, administratorul cu parolă provizorie.
        var pus = await Citeste<SpitalPusInFunctiuneDto>(await admin.PostAsJsonAsync("/api/admin/spitale",
            new SpitalNouDate("gama", " Spitalul gama ", "RO 4567891 8", "Str. Gama 3", true, new AdministratorNouDate("admin@gama.test.ro", "Ana Gama")), ct));
        Assert.Equal(("gama", "Spitalul gama", "45678918", true, 0, 1, null as DateOnly?),
            (pus.Spital.Cod, pus.Spital.Nume, pus.Spital.Cui, pus.Spital.Configurat, pus.Spital.Angajati, pus.Spital.Conturi, pus.Spital.LunaDeLucru));
        Assert.Equal((Roluri.AdministratorSpital, true), (pus.Administrator.Cont.Rol, pus.Administrator.Cont.AccesProvizoriu));
        Assert.True(await Mediu.BazaExista(Mediu.NumeBaza("gama")));
        Assert.True(File.Exists(Path.Combine(Mediu.DirChei, "gama.cheie")));

        // Același cod, același CUI sau același e-mail: refuzate.
        p = await Probleme(await admin.PostAsJsonAsync("/api/admin/spitale", new SpitalNouDate("gama", "Alt gama", "45678918", "", true,
            new AdministratorNouDate("admin@gama.test.ro", "Alt admin")), ct));
        Assert.Contains("Există deja un spital cu codul", Assert.Single(p["cod"]), StringComparison.Ordinal);
        Assert.Equal("Spitalul „Spitalul gama” are deja acest CUI.", Assert.Single(p["cui"]));
        Assert.Equal("Există deja un cont cu acest e-mail.", Assert.Single(p["administrator.email"]));

        // Configurat deja: șablonul nu se mai aplică a doua oară.
        var r = await admin.PostAsync("/api/admin/spitale/gama/sablon", null, ct);
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Contains("are deja configurarea", await Detaliu(r));

        // Administratorul spitalului intră, își alege parola și vede doar spitalul gama.
        var gama = await PrimaIntrare("admin@gama.test.ro", pus.Administrator.ParolaProvizorie);
        var rezumat = await Json(await gama.GetAsync("/api/spital/rezumat", ct));
        Assert.Equal("gama", rezumat.GetProperty("spital").GetProperty("cod").GetString());
        Assert.Equal(0, rezumat.GetProperty("persoane").GetInt32());
        Assert.Equal(HttpStatusCode.Forbidden, (await gama.GetAsync("/api/admin/spitale", ct)).StatusCode);

        // Datele spitalului se corectează din fișa lui; CUI-ul greșit e refuzat.
        p = await Probleme(await admin.PutAsJsonAsync("/api/admin/spitale/gama", new SpitalDate("Spitalul gama", "123", ""), ct));
        Assert.Contains("cifra de control", Assert.Single(p["cui"]), StringComparison.Ordinal);
        var modificat = await Citeste<StareSpitalDto>(await admin.PutAsJsonAsync("/api/admin/spitale/gama",
            new SpitalDate("Spitalul Județean gama", "RO45678918", "Str. Gama 5"), ct));
        Assert.Equal(("Spitalul Județean gama", "45678918", "Str. Gama 5"), (modificat.Nume, modificat.Cui, modificat.Adresa));

        // Conturile spitalului, din fișa lui: cont nou cu parolă provizorie, parolă nouă, blocare.
        const string U = "/api/admin/spitale/gama/utilizatori";
        p = await Probleme(await admin.PostAsJsonAsync(U, new ContNouDate("contabil@gama.test.ro", "Contabil gama", Roluri.SuperAdmin), ct));
        Assert.Equal("Alegeți rolul.", Assert.Single(p["rol"]));
        var contabil = await Citeste<ContCuParolaDto>(await admin.PostAsJsonAsync(U, new ContNouDate("contabil@gama.test.ro", "Contabil gama", Roluri.Contabilitate), ct));
        var lista = await Citeste<List<ContSpitalDto>>(await admin.GetAsync(U, ct));
        Assert.Equal(["Ana Gama", "Contabil gama"], lista.Select(c => c.NumeComplet));
        Assert.DoesNotContain(lista, c => c.EsteEu);
        var nou = await Citeste<ContCuParolaDto>(await admin.PostAsync($"{U}/{pus.Administrator.Cont.Id}/parola-noua", null, ct));
        Assert.NotEqual(nou.ParolaProvizorie, pus.Administrator.ParolaProvizorie);
        Assert.Equal(ServiciuConturiSpital.Blocat,
            (await Citeste<ContSpitalDto>(await admin.PostAsync($"{U}/{contabil.Cont.Id}/blocare", null, ct))).Stare);
        // Un cont al altui spital nu se atinge prin adresa spitalului gama.
        var alfa = (await Citeste<List<ContSpitalDto>>(await admin.GetAsync("/api/admin/spitale/alfa/utilizatori", ct))).First();
        r = await admin.PostAsync($"{U}/{alfa.Id}/blocare", null, ct);
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);

        // Lista arată spitalul nou, cu starea lui.
        var gamaInLista = (await Citeste<List<StareSpitalDto>>(await admin.GetAsync("/api/admin/spitale", ct))).Single(s => s.Cod == "gama");
        Assert.Equal((true, 2, null as string), (gamaInLista.Configurat, gamaInLista.Conturi, gamaInLista.ProblemaBaza));

        // Jurnalul catalogului arată cine a creat spitalul.
        await using var scope = Mediu.Scope();
        var catalog = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
        Assert.Contains(catalog.Jurnal, j => j.Tabel == "spitale" && j.Utilizator == MediuMultiSpital.SuperAdmin);
    }

    [Fact]
    public async Task Starea_copiilor_o_vad_super_adminul_si_administratorul_spitalului()
    {
        var ct = TestContext.Current.CancellationToken;
        await ContCuParolaTest("alfa", "copii-admin@alfa.test.ro", Roluri.AdministratorSpital);
        await ContCuParolaTest("alfa", "copii-salarizare@alfa.test.ro", Roluri.Salarizare);

        // În teste copiile nu sunt făcute de program (fără COPII_DIR): starea spune asta, fără avertismente.
        var stare = await Json(await (await Logat(MediuMultiSpital.SuperAdmin)).GetAsync("/api/admin/copii", ct));
        Assert.False(stare.GetProperty("configurat").GetBoolean());
        Assert.Equal(0, stare.GetProperty("avertismente").GetArrayLength());
        Assert.Equal(HttpStatusCode.OK, (await (await Logat("copii-admin@alfa.test.ro")).GetAsync("/api/spital/copii", ct)).StatusCode);

        var salarizare = await Logat("copii-salarizare@alfa.test.ro");
        Assert.Equal(HttpStatusCode.Forbidden, (await salarizare.GetAsync("/api/spital/copii", ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await salarizare.GetAsync("/api/admin/copii", ct)).StatusCode);
    }

    [Fact]
    public async Task Dupa_cinci_parole_gresite_contul_se_blocheaza()
    {
        var ct = TestContext.Current.CancellationToken;
        await ContCuParolaTest("beta", "blocat@beta.test.ro", Roluri.Consultare);
        HttpResponseMessage r;

        var client = Api.CreateClient();
        for (int i = 0; i < ServiciiCatalog.IncercariGresitePanaLaBlocare; i++)
        {
            r = await client.PostAsJsonAsync("/api/autentificare/logare", new { email = "blocat@beta.test.ro", parola = $"gresita-numarul-{i}" }, ct);
            Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode);
        }
        // Acum nici parola corectă nu mai merge, până trece timpul de blocare.
        r = await client.PostAsJsonAsync("/api/autentificare/logare", new { email = "blocat@beta.test.ro", parola = Mediu.ParolaTest }, ct);
        Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode);
        Assert.Contains("blocat temporar", await Detaliu(r));
    }

    [Fact]
    public async Task Un_spital_dezactivat_nu_mai_are_acces()
    {
        var ct = TestContext.Current.CancellationToken;
        var admin = await Logat(MediuMultiSpital.SuperAdmin);
        Assert.Equal(HttpStatusCode.Created, (await admin.PostAsJsonAsync("/api/admin/spitale", new SpitalNouDate("delta", "Spitalul delta", "56789121", "",
            false, new AdministratorNouDate("admin@delta.test.ro", "Admin delta")), ct)).StatusCode);
        await ContCuParolaTest("delta", "salarizare@delta.test.ro", Roluri.Salarizare);
        var delta = await Logat("salarizare@delta.test.ro");
        Assert.Equal(HttpStatusCode.OK, (await delta.GetAsync("/api/spital/rezumat", ct)).StatusCode);

        await using (var scope = Mediu.Scope())
        {
            scope.ServiceProvider.GetRequiredService<ServiciuSpitale>().Dezactiveaza("delta");
        }

        // Sesiunea deschisă pierde accesul imediat, iar o logare nouă e refuzată.
        Assert.Equal(HttpStatusCode.Forbidden, (await delta.GetAsync("/api/spital/rezumat", ct)).StatusCode);
        var r = await Api.CreateClient().PostAsJsonAsync("/api/autentificare/logare", new { email = "salarizare@delta.test.ro", parola = Mediu.ParolaTest }, ct);
        Assert.Equal(HttpStatusCode.Forbidden, r.StatusCode);
    }
}
