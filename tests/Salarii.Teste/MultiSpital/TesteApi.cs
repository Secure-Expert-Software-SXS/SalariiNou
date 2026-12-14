using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Salarii.Catalog;

namespace Salarii.Teste.MultiSpital;

/// <summary>Baza testelor de API: API-ul pornit în memorie pe mediul de test, logarea și citirea răspunsurilor.</summary>
public abstract class TesteApi(MediuMultiSpital mediu) : IDisposable
{
    protected MediuMultiSpital Mediu => mediu;

    private WebApplicationFactory<Program>? _api;

    protected WebApplicationFactory<Program> Api => _api ??= new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
    {
        foreach (var (cheie, valoare) in mediu.Setari)
        {
            b.UseSetting(cheie, valoare);
        }
        Configureaza(b);
    });

    /// <summary>Schimbări ale API-ului doar pentru testele unei clase.</summary>
    protected virtual void Configureaza(Microsoft.AspNetCore.Hosting.IWebHostBuilder b)
    {
    }

    /// <summary>Ca în API: alegerile din liste circulă ca text.</summary>
    protected static readonly JsonSerializerOptions OptiuniJson = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    public void Dispose()
    {
        _api?.Dispose();
        GC.SuppressFinalize(this);
    }

    protected static CancellationToken Ct => TestContext.Current.CancellationToken;

    protected async Task<HttpClient> Logat(string email, string? parola = null)
    {
        mediu.SariDacaLipseste();
        var client = Api.CreateClient();
        var r = await client.PostAsJsonAsync("/api/autentificare/logare", new { email, parola = parola ?? mediu.ParolaTest }, Ct);
        Assert.Equal(HttpStatusCode.NoContent, r.StatusCode);
        return client;
    }

    /// <summary>
    /// Prima intrare cu parola provizorie: parola se schimbă cu cea de test, iar sesiunea poate lucra (ca la
    /// <see cref="Logat"/>).
    /// </summary>
    protected async Task<HttpClient> PrimaIntrare(string email, string parolaProvizorie)
    {
        var c = await Logat(email, parolaProvizorie);
        var r = await c.PostAsJsonAsync("/api/autentificare/parola", new { parolaVeche = parolaProvizorie, parolaNoua = mediu.ParolaTest }, Ct);
        Assert.Equal(HttpStatusCode.NoContent, r.StatusCode);
        return c;
    }

    /// <summary>Un cont de spital cu parola de test, făcut direct (pentru testele care nu sunt despre conturi).</summary>
    protected async Task ContCuParolaTest(string codSpital, string email, string rol)
    {
        await using var scope = mediu.Scope();
        var spital = scope.ServiceProvider.GetRequiredService<ServiciuSpitale>().Gaseste(codSpital);
        await scope.ServiceProvider.GetRequiredService<UserManager<Utilizator>>().CreeazaContAsync(email, email, mediu.ParolaTest, rol, spital);
    }

    protected static async Task<JsonElement> Json(HttpResponseMessage r)
    {
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        return await r.Content.ReadFromJsonAsync<JsonElement>(Ct);
    }

    /// <summary>Răspunsul unei cereri reușite (200 sau 201), citit ca <typeparamref name="T"/>.</summary>
    protected static async Task<T> Citeste<T>(HttpResponseMessage r)
    {
        Assert.True(r.IsSuccessStatusCode, $"{(int)r.StatusCode}: {await r.Content.ReadAsStringAsync(Ct)}");
        return (await r.Content.ReadFromJsonAsync<T>(OptiuniJson, Ct))!;
    }

    /// <summary>
    /// Datele spitalului pentru declarații, cât cere D112 la asigurați: casa de sănătate a spitalului (cea a angajaților
    /// fără altă casă în fișă). Fără ea, greșelile D112 opresc închiderea lunii.
    /// </summary>
    protected static async Task CompleteazaDateDeclaratii(HttpClient c) =>
        await Citeste<JsonElement>(await c.PutAsJsonAsync($"/api/spital/setari/{Salarii.Domeniu.SetariSpital.CasaSanatateSpital}",
            new { valoare = "IS" }, Ct));

    /// <summary>Mesajul de eroare din răspuns (câmpul „detail”).</summary>
    protected static async Task<string> Detaliu(HttpResponseMessage r) =>
        (await r.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("detail").GetString() ?? "";

    /// <summary>Problemele pe câmpuri dintr-un răspuns 400 de validare (câmp → mesaje).</summary>
    protected static async Task<Dictionary<string, string[]>> Probleme(HttpResponseMessage r)
    {
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        var json = await r.Content.ReadFromJsonAsync<JsonElement>(Ct);
        return json.GetProperty("errors").Deserialize<Dictionary<string, string[]>>()!;
    }
}
