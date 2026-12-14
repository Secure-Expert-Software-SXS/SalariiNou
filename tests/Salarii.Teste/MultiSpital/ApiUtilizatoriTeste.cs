using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Salarii.Catalog;

namespace Salarii.Teste.MultiSpital;

/// <summary>
/// Conturile spitalului, administrate de administratorul spitalului: cont nou cu parolă provizorie (care trebuie
/// schimbată înainte de lucru), rol, blocare, parolă uitată. Celelalte roluri nu au acces; administratorul nu se poate
/// schimba sau bloca singur și nu ajunge la conturile altui spital.
/// </summary>
[Collection(ColectieMultiSpital.Nume)]
public sealed partial class ApiUtilizatoriTeste(MediuMultiSpital m) : TesteApi(m)
{
    private const string U = "/api/spital/utilizatori";

    [GeneratedRegex("^[a-z2-9]{4}(-[a-z2-9]{4}){3}$")]
    private static partial Regex FormaParola();

    private async Task<(HttpClient Admin, HttpClient Salarizare)> Spital(string cod)
    {
        Mediu.SariDacaLipseste();
        await using (var scope = Mediu.Scope())
        {
            var spitale = scope.ServiceProvider.GetRequiredService<ServiciuSpitale>();
            var conturi = scope.ServiceProvider.GetRequiredService<UserManager<Utilizator>>();
            var spital = spitale.Creeaza(new SpitalNou(cod, $"Spitalul {cod}"));
            await conturi.CreeazaContAsync($"admin@{cod}.test.ro", "Administrator", Mediu.ParolaTest, Roluri.AdministratorSpital, spital);
            await conturi.CreeazaContAsync($"salarizare@{cod}.test.ro", "Salarizare", Mediu.ParolaTest, Roluri.Salarizare, spital);
        }
        return (await Logat($"admin@{cod}.test.ro"), await Logat($"salarizare@{cod}.test.ro"));
    }

    // Aici sesiunile se verifică la fiecare cerere (în program, la cel mult un minut), ca testul să nu aștepte.
    protected override void Configureaza(IWebHostBuilder b) =>
        b.ConfigureTestServices(s => s.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.Zero));

    private async Task<HttpResponseMessage> Logare(string email, string parola) =>
        await Api.CreateClient().PostAsJsonAsync("/api/autentificare/logare", new { email, parola }, Ct);

    [Fact]
    public async Task Contul_nou_primeste_o_parola_provizorie_pe_care_o_schimba_inainte_de_lucru()
    {
        var (admin, salarizare) = await Spital("conturi");

        // Doar administratorul spitalului vede conturile.
        Assert.Equal(HttpStatusCode.Forbidden, (await salarizare.GetAsync(U, Ct)).StatusCode);
        var lista = await Citeste<List<ContSpitalDto>>(await admin.GetAsync(U, Ct));
        Assert.Equal(["Administrator", "Salarizare"], lista.Select(c => c.NumeComplet));
        Assert.True(lista.Single(c => c.NumeComplet == "Administrator").EsteEu);

        // Greșelile se arată pe câmpuri.
        var p = await Probleme(await admin.PostAsJsonAsync(U, new ContNouDate("nu-e-email", " ", "SuperAdmin"), Ct));
        Assert.Equal(["email", "numeComplet", "rol"], p.Keys.Order());
        p = await Probleme(await admin.PostAsJsonAsync(U, new ContNouDate("salarizare@conturi.test.ro", "Altcineva", Roluri.Contabilitate), Ct));
        Assert.Contains("Există deja un cont", Assert.Single(p["email"]), StringComparison.Ordinal);

        // Contul nou: parola provizorie se arată o dată.
        var nou = await Citeste<ContCuParolaDto>(await admin.PostAsJsonAsync(U,
            new ContNouDate(" contabil@conturi.test.ro ", "Ana Contabil", Roluri.Contabilitate), Ct));
        Assert.Matches(FormaParola(), nou.ParolaProvizorie);
        Assert.Equal(("contabil@conturi.test.ro", Roluri.Contabilitate, ServiciuConturiSpital.Activ, true),
            (nou.Cont.Email, nou.Cont.Rol, nou.Cont.Stare, nou.Cont.AccesProvizoriu));

        // Cu parola provizorie se intră, dar nu se poate lucra până la o parolă nouă.
        var contabil = await Logat("contabil@conturi.test.ro", nou.ParolaProvizorie);
        Assert.True((await Json(await contabil.GetAsync("/api/eu", Ct))).GetProperty("accesProvizoriu").GetBoolean());
        Assert.Equal(HttpStatusCode.Forbidden, (await contabil.GetAsync("/api/spital/rezumat", Ct)).StatusCode);

        const string schimba = "/api/autentificare/parola";
        p = await Probleme(await contabil.PostAsJsonAsync(schimba, new { parolaVeche = "gresita-gresita", parolaNoua = "o-parola-buna-2026" }, Ct));
        Assert.Equal("Parola de acum nu e corectă.", Assert.Single(p["parolaVeche"]));
        p = await Probleme(await contabil.PostAsJsonAsync(schimba, new { parolaVeche = nou.ParolaProvizorie, parolaNoua = "scurta" }, Ct));
        Assert.Contains("cel puțin 12 caractere", Assert.Single(p["parolaNoua"]), StringComparison.Ordinal);
        p = await Probleme(await contabil.PostAsJsonAsync(schimba, new { parolaVeche = nou.ParolaProvizorie, parolaNoua = nou.ParolaProvizorie }, Ct));
        Assert.Contains("alta decât cea de acum", Assert.Single(p["parolaNoua"]), StringComparison.Ordinal);

        Assert.Equal(HttpStatusCode.NoContent, (await contabil.PostAsJsonAsync(schimba,
            new { parolaVeche = nou.ParolaProvizorie, parolaNoua = "o-parola-buna-2026" }, Ct)).StatusCode);
        // Aceeași sesiune poate lucra acum; parola provizorie nu mai merge.
        Assert.False((await Json(await contabil.GetAsync("/api/eu", Ct))).GetProperty("accesProvizoriu").GetBoolean());
        Assert.Equal(HttpStatusCode.OK, (await contabil.GetAsync("/api/spital/rezumat", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Logare("contabil@conturi.test.ro", nou.ParolaProvizorie)).StatusCode);
        await Logat("contabil@conturi.test.ro", "o-parola-buna-2026");
    }

    [Fact]
    public async Task Administratorul_schimba_rolul_blocheaza_si_da_parola_noua_dar_nu_siesi()
    {
        var (admin, _) = await Spital("conturirol");
        var lista = await Citeste<List<ContSpitalDto>>(await admin.GetAsync(U, Ct));
        var eu = lista.Single(c => c.EsteEu);
        var sal = lista.Single(c => !c.EsteEu);

        // Rolul: salarizarea devine consultare și nu mai poate modifica date.
        var modificat = await Citeste<ContSpitalDto>(await admin.PutAsJsonAsync($"{U}/{sal.Id}", new ContDate("Maria Salarizare", Roluri.Consultare), Ct));
        Assert.Equal(("Maria Salarizare", Roluri.Consultare), (modificat.NumeComplet, modificat.Rol));
        var consultare = await Logat("salarizare@conturirol.test.ro");
        Assert.Equal(HttpStatusCode.Forbidden, (await consultare.PostAsJsonAsync("/api/spital/luna/pornire", new { luna = "2026-09-01" }, Ct)).StatusCode);

        // Propriul cont nu se schimbă și nu se blochează de aici.
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync($"{U}/{eu.Id}", new ContDate("Eu", Roluri.Consultare), Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync($"{U}/{eu.Id}/blocare", null, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync($"{U}/{eu.Id}/parola-noua", null, Ct)).StatusCode);

        // Blocat: nu mai intră, cu mesaj clar; deblocat: intră din nou.
        Assert.Equal(ServiciuConturiSpital.Blocat, (await Citeste<ContSpitalDto>(await admin.PostAsync($"{U}/{sal.Id}/blocare", null, Ct))).Stare);
        var r = await Logare("salarizare@conturirol.test.ro", Mediu.ParolaTest);
        Assert.Equal(HttpStatusCode.Forbidden, r.StatusCode);
        Assert.Equal("Contul a fost blocat de administratorul spitalului.", await Detaliu(r));
        Assert.Equal(ServiciuConturiSpital.Activ, (await Citeste<ContSpitalDto>(await admin.PostAsync($"{U}/{sal.Id}/deblocare", null, Ct))).Stare);
        await Logat("salarizare@conturirol.test.ro");

        // Parola uitată: o parolă provizorie nouă; cea veche nu mai merge.
        var parola = await Citeste<ContCuParolaDto>(await admin.PostAsync($"{U}/{sal.Id}/parola-noua", null, Ct));
        Assert.True(parola.Cont.AccesProvizoriu);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Logare("salarizare@conturirol.test.ro", Mediu.ParolaTest)).StatusCode);
        await Logat("salarizare@conturirol.test.ro", parola.ParolaProvizorie);

        // Conturile altui spital nu se văd și nu se pot schimba.
        var alfa = await Citeste<List<ContSpitalDto>>(await (await Spital("conturialtul")).Admin.GetAsync(U, Ct));
        var strain = alfa.Single(c => !c.EsteEu);
        Assert.DoesNotContain(await Citeste<List<ContSpitalDto>>(await admin.GetAsync(U, Ct)), c => c.Id == strain.Id);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync($"{U}/{strain.Id}/blocare", null, Ct)).StatusCode);
    }

    /// <summary>
    /// Auditul, S2: o sesiune deschisă nu supraviețuiește blocării contului, schimbării rolului sau parolei noi; cererea
    /// următoare primește 401 (interfața duce la logare). Sesiunea administratorului rămâne.
    /// </summary>
    [Fact]
    public async Task Sesiunile_deschise_se_inchid_la_blocare_rol_nou_si_parola_noua()
    {
        var (admin, sal) = await Spital("sesiuni");
        var id = (await Citeste<List<ContSpitalDto>>(await admin.GetAsync(U, Ct))).Single(c => !c.EsteEu).Id;
        const string Rezumat = "/api/spital/rezumat";
        Assert.Equal(HttpStatusCode.OK, (await sal.GetAsync(Rezumat, Ct)).StatusCode);

        Assert.True((await admin.PostAsync($"{U}/{id}/blocare", null, Ct)).IsSuccessStatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await sal.GetAsync(Rezumat, Ct)).StatusCode);
        Assert.True((await admin.PostAsync($"{U}/{id}/deblocare", null, Ct)).IsSuccessStatusCode);

        sal = await Logat("salarizare@sesiuni.test.ro");
        Assert.True((await admin.PutAsJsonAsync($"{U}/{id}", new ContDate("Salarizare", Roluri.Consultare), Ct)).IsSuccessStatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await sal.GetAsync(Rezumat, Ct)).StatusCode);

        sal = await Logat("salarizare@sesiuni.test.ro");
        Assert.Equal(HttpStatusCode.OK, (await sal.GetAsync(Rezumat, Ct)).StatusCode);
        Assert.True((await admin.PostAsync($"{U}/{id}/parola-noua", null, Ct)).IsSuccessStatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await sal.GetAsync(Rezumat, Ct)).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync(Rezumat, Ct)).StatusCode);
    }

    [Fact]
    public void Parola_provizorie_e_lunga_si_usor_de_dictat()
    {
        var parole = Enumerable.Range(0, 200).Select(_ => ServiciuConturiSpital.ParolaProvizorie()).ToList();
        Assert.All(parole, p => Assert.Matches(FormaParola(), p));
        Assert.Equal(parole.Count, parole.Distinct().Count());
    }
}
