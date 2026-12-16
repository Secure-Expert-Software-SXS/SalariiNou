using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Salarii.Catalog;
using Salarii.Domeniu;

namespace Salarii.Teste.MultiSpital;

/// <summary>
/// Comanda „parola” din consola de administrare (<see cref="ServiciiCatalog.PuneParolaAsync"/>): un super-admin blocat,
/// care și-a uitat parola, primește una nouă, aleasă de el, și poate intra din nou; cea veche nu mai merge.
/// </summary>
[Collection(ColectieMultiSpital.Nume)]
public sealed class ParolaDinConsolaTeste(MediuMultiSpital m) : TesteApi(m)
{
    [Fact]
    public async Task Parola_noua_deblocheaza_contul_si_inlocuieste_parola_veche()
    {
        Mediu.SariDacaLipseste();
        string email = $"parola-{Guid.NewGuid():N}@test.ro";
        string noua = "parola-noua-" + Guid.NewGuid().ToString("N")[..8];
        await using (var scope = Mediu.Scope())
        {
            var conturi = scope.ServiceProvider.GetRequiredService<UserManager<Utilizator>>();
            var u = await conturi.CreeazaContAsync(email, "Super Admin Uituc", Mediu.ParolaTest, Roluri.SuperAdmin, null);
            await conturi.SetLockoutEndDateAsync(u, DateTimeOffset.MaxValue); // blocat de administrator

            // O parolă prea scurtă nu schimbă nimic: contul rămâne cu parola veche și blocat.
            var scurta = await Assert.ThrowsAsync<CerereInvalidaException>(() => conturi.PuneParolaAsync(email, "scurta"));
            Assert.Contains("cel puțin", scurta.Message, StringComparison.Ordinal);
            u = (await conturi.FindByEmailAsync(email))!;
            Assert.True(await conturi.CheckPasswordAsync(u, Mediu.ParolaTest));
            Assert.True(await conturi.IsLockedOutAsync(u));

            var necunoscut = await Assert.ThrowsAsync<CerereInvalidaException>(() => conturi.PuneParolaAsync("nimeni@test.ro", noua));
            Assert.Contains("Nu există niciun cont", necunoscut.Message, StringComparison.Ordinal);

            Assert.True(await conturi.PuneParolaAsync($"  {email} ", noua)); // era blocat
            u = (await conturi.FindByEmailAsync(email))!;
            Assert.False(await conturi.IsLockedOutAsync(u));
            Assert.False(u.AccesProvizoriu);
            Assert.False(await conturi.CheckPasswordAsync(u, Mediu.ParolaTest));
            Assert.False(await conturi.PuneParolaAsync(email, noua)); // a doua oară nu mai era blocat
        }

        // Intră cu parola nouă, direct la administrare (nu i se cere să-și aleagă alta); cu cea veche, nu.
        var c = await Logat(email, noua);
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/api/admin/spitale", Ct)).StatusCode);
        var veche = await Api.CreateClient().PostAsJsonAsync("/api/autentificare/logare", new { email, parola = Mediu.ParolaTest }, Ct);
        Assert.False(veche.IsSuccessStatusCode);
    }
}
