using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Npgsql;

namespace Salarii.Teste.MultiSpital;

/// <summary>
/// Butonul „Migrare Postgre” (super-admin): arată unde se copiază; o copiere care ar înlocui chiar bazele de acum
/// (serverul de rezervă e același server, sub alt nume) se refuză și se trece în jurnal. Copierea reușită e în
/// <see cref="CopiereServerTeste"/>.
/// </summary>
[Collection(ColectieMultiSpital.Nume)]
public class ApiMigrarePostgresTeste(MediuMultiSpital mediu) : TesteApi(mediu)
{
    protected override void Configureaza(IWebHostBuilder b) =>
        b.UseSetting("DB_CONEXIUNE_POSTGRES",
            new NpgsqlConnectionStringBuilder(Mediu.Setari["DB_CONEXIUNE"]) { Host = "127.0.0.1" }.ConnectionString);

    [Fact]
    public async Task Migrarea_peste_bazele_de_acum_se_refuza()
    {
        var salarizare = await Logat(MediuMultiSpital.UtilizatorAlfa);
        Assert.Equal(HttpStatusCode.Forbidden, (await salarizare.GetAsync("/api/admin/migrare-postgres", Ct)).StatusCode);

        var admin = await Logat(MediuMultiSpital.SuperAdmin);
        var stare = await admin.GetFromJsonAsync<JsonElement>("/api/admin/migrare-postgres", Ct);
        Assert.True(stare.GetProperty("configurata").GetBoolean());
        Assert.Contains("127.0.0.1", stare.GetProperty("server").GetString());
        Assert.DoesNotContain("parola", stare.GetRawText(), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("chiar serverul de acum", stare.GetProperty("problema").GetString());
        Assert.Empty(stare.GetProperty("baze").EnumerateArray());

        var r = await admin.PostAsync("/api/admin/migrare-postgres", null, Ct);
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Contains("chiar serverul de acum", await r.Content.ReadAsStringAsync(Ct));

        stare = await admin.GetFromJsonAsync<JsonElement>("/api/admin/migrare-postgres", Ct);
        Assert.False(stare.GetProperty("ultima").GetProperty("reusita").GetBoolean());
    }
}

/// <summary>Fără serverul de rezervă în setări, ecranul spune ce lipsește, iar butonul nu face nimic.</summary>
[Collection(ColectieMultiSpital.Nume)]
public class ApiMigrarePostgresFaraSetareTeste(MediuMultiSpital mediu) : TesteApi(mediu)
{
    protected override void Configureaza(IWebHostBuilder b) => b.UseSetting("DB_CONEXIUNE_POSTGRES", "");

    [Fact]
    public async Task Fara_setare_se_spune_ce_lipseste()
    {
        var admin = await Logat(MediuMultiSpital.SuperAdmin);
        var stare = await admin.GetFromJsonAsync<JsonElement>("/api/admin/migrare-postgres", Ct);
        Assert.False(stare.GetProperty("configurata").GetBoolean());
        Assert.Contains("DB_CONEXIUNE_POSTGRES", stare.GetProperty("problema").GetString());
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync("/api/admin/migrare-postgres", null, Ct)).StatusCode);
    }
}
