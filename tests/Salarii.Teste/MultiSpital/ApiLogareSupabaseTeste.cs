using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Salarii.Api;
using Salarii.Catalog;

namespace Salarii.Teste.MultiSpital;

/// <summary>
/// Intrarea cu un cont din Supabase („Authentication”), în locul Supabase un răspuns simulat: parola bună la Supabase deschide
/// sesiunea contului din program cu același e-mail (rolul și spitalul lui); fără cont în program sau cu e-mailul neconfirmat se
/// spune de ce nu; parola programului merge ca înainte, fără Supabase; o parolă provizorie nefolosită nu mai rămâne valabilă.
/// </summary>
[Collection(ColectieMultiSpital.Nume)]
public sealed class ApiLogareSupabaseTeste(MediuMultiSpital m) : TesteApi(m)
{
    private const string ParolaSupabase = "parola-supabase-buna";
    private readonly SupabaseSimulat _supabase = new();

    protected override void Configureaza(IWebHostBuilder b)
    {
        b.UseSetting("SUPABASE_URL", "https://proiect-test.supabase.co");
        b.UseSetting("SUPABASE_CHEIE_PUBLICA", "sb_publishable_test");
        b.ConfigureTestServices(s => s.AddHttpClient<LogareSupabase>().ConfigurePrimaryHttpMessageHandler(() => _supabase));
    }

    private async Task<(HttpClient Client, HttpResponseMessage Raspuns)> Logare(string email, string parola)
    {
        Mediu.SariDacaLipseste();
        var c = Api.CreateClient();
        return (c, await c.PostAsJsonAsync("/api/autentificare/logare", new { email, parola }, Ct));
    }

    [Fact]
    public async Task Parola_de_la_Supabase_deschide_contul_din_program()
    {
        var (c, r) = await Logare(MediuMultiSpital.UtilizatorAlfa.ToUpperInvariant(), ParolaSupabase);
        Assert.Equal(HttpStatusCode.NoContent, r.StatusCode);
        var eu = await c.GetFromJsonAsync<JsonElement>("/api/eu", Ct);
        Assert.Equal(MediuMultiSpital.UtilizatorAlfa, eu.GetProperty("email").GetString());
        Assert.Equal("sb_publishable_test", _supabase.UltimaCheie);
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/api/spital/rezumat", Ct)).StatusCode);
    }

    [Fact]
    public async Task Parola_programului_merge_fara_Supabase()
    {
        int inainte = _supabase.Cereri;
        var (_, r) = await Logare(MediuMultiSpital.UtilizatorBeta, Mediu.ParolaTest);
        Assert.Equal(HttpStatusCode.NoContent, r.StatusCode);
        Assert.Equal(inainte, _supabase.Cereri);
    }

    [Fact]
    public async Task Fara_cont_in_program_sau_cu_parola_gresita_nu_se_intra()
    {
        var (_, faraCont) = await Logare("nou-in-supabase@test.ro", ParolaSupabase);
        Assert.Equal(HttpStatusCode.Forbidden, faraCont.StatusCode);
        Assert.Contains("nu are încă acces", await faraCont.Content.ReadAsStringAsync(Ct));

        var (_, gresita) = await Logare(MediuMultiSpital.UtilizatorAlfa, "alta-parola-gresita");
        Assert.Equal(HttpStatusCode.Unauthorized, gresita.StatusCode);
        Assert.Contains("E-mail sau parolă greșită", await gresita.Content.ReadAsStringAsync(Ct));

        var (_, neconfirmat) = await Logare(MediuMultiSpital.UtilizatorAlfa, SupabaseSimulat.Neconfirmat);
        Assert.Equal(HttpStatusCode.Unauthorized, neconfirmat.StatusCode);
        Assert.Contains("confirmați adresa de e-mail", await neconfirmat.Content.ReadAsStringAsync(Ct));
    }

    [Fact]
    public async Task Parola_provizorie_nefolosita_nu_mai_ramane_valabila()
    {
        Mediu.SariDacaLipseste();
        string email = $"provizoriu-{Guid.NewGuid():N}@alfa.test.ro";
        await using (var scope = Mediu.Scope())
        {
            var conturi = scope.ServiceProvider.GetRequiredService<UserManager<Utilizator>>();
            var spitale = scope.ServiceProvider.GetRequiredService<ServiciuSpitale>();
            var u = await conturi.CreeazaContAsync(email, "Cont Provizoriu", Mediu.ParolaTest, Roluri.Consultare, spitale.Gaseste("alfa"));
            u.AccesProvizoriu = true;
            u.ParolaProvizorieDeLa = DateTimeOffset.UtcNow;
            await conturi.UpdateAsync(u);
        }

        var (c, r) = await Logare(email, ParolaSupabase);
        Assert.Equal(HttpStatusCode.NoContent, r.StatusCode);
        Assert.False((await c.GetFromJsonAsync<JsonElement>("/api/eu", Ct)).GetProperty("accesProvizoriu").GetBoolean());

        // Parola provizorie (aici, cea de test) nu mai deschide contul; Supabase îl deschide în continuare.
        var (_, cuProvizorie) = await Logare(email, Mediu.ParolaTest);
        Assert.Equal(HttpStatusCode.Unauthorized, cuProvizorie.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await Logare(email, ParolaSupabase)).Raspuns.StatusCode);
    }

    /// <summary>Supabase simulat: „parola-supabase-buna” e bună pentru orice e-mail, „neconfirmat” are e-mailul neconfirmat.</summary>
    private sealed class SupabaseSimulat : HttpMessageHandler
    {
        public const string Neconfirmat = "neconfirmat";
        public int Cereri;
        public string? UltimaCheie;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage cerere, CancellationToken ct)
        {
            Interlocked.Increment(ref Cereri);
            Assert.Equal("https://proiect-test.supabase.co/auth/v1/token?grant_type=password", cerere.RequestUri!.ToString());
            UltimaCheie = cerere.Headers.GetValues("apikey").Single();
            var corp = await cerere.Content!.ReadFromJsonAsync<JsonElement>(ct);
            string email = corp.GetProperty("email").GetString()!.ToLowerInvariant();
            string parola = corp.GetProperty("password").GetString()!;
            return parola switch
            {
                ParolaSupabase => Json(HttpStatusCode.OK, new { access_token = "token", user = new { email } }),
                Neconfirmat => Json(HttpStatusCode.BadRequest, new { error_code = "email_not_confirmed" }),
                _ => Json(HttpStatusCode.BadRequest, new { error_code = "invalid_credentials" }),
            };
        }

        private static HttpResponseMessage Json(HttpStatusCode cod, object corp) =>
            new(cod) { Content = new StringContent(JsonSerializer.Serialize(corp), Encoding.UTF8, "application/json") };
    }
}
