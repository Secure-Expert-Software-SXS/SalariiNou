using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Salarii.Catalog;
using Salarii.Date;
using Salarii.Domeniu;
using Salarii.Servicii;

namespace Salarii.Teste.MultiSpital;

/// <summary>
/// Parametrii legali centrali: super-adminul adaugă o valoare pentru toate spitalele, vede pe fiecare spital ce se
/// schimbă și o trimite. Valoarea pusă de spital în luna deschisă se înlocuiește cu cea centrală, administratorul
/// spitalului vede ce s-a schimbat, iar luna calculată trebuie calculată din nou. Se sare fără baza de date.
/// </summary>
[Collection(ColectieMultiSpital.Nume)]
public sealed class ApiParametriCentraliTeste(MediuMultiSpital m) : TesteApi(m)
{
    private const string Cod = "centrali";

    private async Task<ServiciuSpitale> CreeazaSpital(AsyncServiceScope scope, string cod)
    {
        var spitale = scope.ServiceProvider.GetRequiredService<ServiciuSpitale>();
        var conturi = scope.ServiceProvider.GetRequiredService<UserManager<Utilizator>>();
        var spital = spitale.Creeaza(new SpitalNou(cod, $"Spitalul {cod}"));
        spitale.AplicaSablonNational(spital, "test");
        await conturi.CreeazaContAsync($"admin@{cod}.test.ro", "Administrator", Mediu.ParolaTest, Roluri.AdministratorSpital, spital);
        return spitale;
    }

    private static ParametruDto Parametru(ParametriLegaliDto p, string cod) => p.Grupe.SelectMany(g => g.Parametri).Single(x => x.Cod == cod);

    [Fact]
    public async Task Super_adminul_adauga_o_valoare_vede_ce_se_schimba_si_o_trimite_la_spitale()
    {
        Mediu.SariDacaLipseste();
        await using (var scope = Mediu.Scope())
        {
            await CreeazaSpital(scope, Cod);
        }
        var spital = await Logat($"admin@{Cod}.test.ro");
        await Citeste<StareLuni>(await spital.PostAsJsonAsync("/api/spital/luna/pornire", new { luna = "2026-09-01" }, Ct));
        // Spitalul a pus singur alt salariu minim din septembrie, apoi a calculat luna.
        await Citeste<ParametruDto>(await spital.PostAsJsonAsync($"/api/spital/parametri-legali/{CoduriParametri.SalariuMinim}",
            new { valoare = "5000", dinLuna = "2026-09-01" }, Ct));
        await Citeste<CalculLunaDto>(await spital.PostAsync("/api/spital/luna/calcul", null, Ct));
        var sablon = Parametru(await Citeste<ParametriLegaliDto>(await spital.GetAsync("/api/spital/parametri-legali", Ct)), CoduriParametri.SalariuMediu);

        var admin = await Logat(MediuMultiSpital.SuperAdmin);
        try
        {
            var p = await Citeste<ParametriCentraliDto>(await admin.GetAsync("/api/admin/parametri", Ct));
            var minim = p.Grupe.SelectMany(g => g.Parametri).Single(x => x.Cod == CoduriParametri.SalariuMinim);
            Assert.Equal(("Salariul minim brut", "lei"), (minim.Denumire, minim.Unitate));
            Assert.DoesNotContain(minim.Istoric, x => x.DinAdministrare);
            Assert.Equal(new DateOnly(2026, 1, 1), p.InceputSablon);

            // Greșeli: nu e număr, lună dinaintea șablonului, parametru necunoscut.
            var gresit = await Probleme(await admin.PostAsJsonAsync($"/api/admin/parametri/{CoduriParametri.SalariuMediu}",
                new { valoare = "mult", dinLuna = "2025-06-01" }, Ct));
            Assert.Equal(["valoare", "dinLuna"], gresit.Keys);
            Assert.Contains("din 01.2026 încolo", gresit["dinLuna"][0], StringComparison.Ordinal);
            Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/admin/parametri/Altceva",
                new { valoare = "1", dinLuna = "2027-01-01" }, Ct)).StatusCode);

            // Câștigul salarial mediu nou din 2099 (o lună pe care n-o folosește niciun alt test).
            var mediu = await Citeste<ParametruCentralDto>(await admin.PostAsJsonAsync($"/api/admin/parametri/{CoduriParametri.SalariuMediu}",
                new { valoare = "9.999", dinLuna = "2099-01-01" }, Ct));
            Assert.Equal(new PerioadaCentralaDto(new(2099, 1, 1), null, 9999m, true), mediu.Istoric[0]);

            // Un spital configurat acum primește direct valorile centrale.
            await using (var scope = Mediu.Scope())
            {
                var spitale = await CreeazaSpital(scope, "centralinou");
                await using var db = spitale.DeschideBaza(spitale.Gaseste("centralinou"), "test");
                Assert.True(await db.ParametriLegali.AnyAsync(x => x.Cod == CoduriParametri.SalariuMediu && x.Valoare == 9999m && !x.AdaugatDeSpital, Ct));
            }

            // Ce s-ar schimba: în spitalul nostru, salariul minim pus de el și câștigul mediu din 2099. Nu se scrie nimic.
            var verificare = await Citeste<TrimitereDto>(await admin.GetAsync("/api/admin/parametri/trimitere", Ct));
            Assert.Null(verificare.Data);
            var al = verificare.Spitale.Single(s => s.Cod == Cod);
            // Spitalul n-a închis nicio lună: toate lunile lui sunt deschise.
            Assert.Null(al.DinLuna);
            Assert.Null(al.Observatie);
            Assert.Equal(
                [
                    new SchimbareParametruDto("Salariul minim brut", new(2026, 9, 1), "5.000 lei", "4.325 lei"),
                    new SchimbareParametruDto("Câștigul salarial mediu brut", new(2099, 1, 1), ValoriParametri.Text(
                        ValoriParametri.Definitie(CoduriParametri.SalariuMediu)!, sablon.Istoric[0].Valoare), "9.999 lei"),
                ],
                al.Schimbari);
            Assert.Empty(verificare.Spitale.Single(s => s.Cod == "centralinou").Schimbari);
            Assert.Contains("Nu e configurat", verificare.Spitale.Single(s => s.Cod == "alfa").Observatie, StringComparison.Ordinal);
            Assert.Equal(5000m, Parametru(await Citeste<ParametriLegaliDto>(await spital.GetAsync("/api/spital/parametri-legali", Ct)),
                CoduriParametri.SalariuMinim).Valoare);

            // Trimiterea.
            var trimis = await Citeste<TrimitereDto>(await admin.PostAsync("/api/admin/parametri/trimitere", null, Ct));
            Assert.NotNull(trimis.Data);
            Assert.Equal(al.Schimbari, trimis.Spitale.Single(s => s.Cod == Cod).Schimbari);
            Assert.NotNull((await Citeste<ParametriCentraliDto>(await admin.GetAsync("/api/admin/parametri", Ct))).UltimaTrimitere);

            // În spital: valoarea centrală, nemarcată; ce s-a schimbat se vede; luna calculată trebuie calculată din nou.
            var dupa = await Citeste<ParametriLegaliDto>(await spital.GetAsync("/api/spital/parametri-legali", Ct));
            var minimSpital = Parametru(dupa, CoduriParametri.SalariuMinim);
            Assert.Equal(4325m, minimSpital.Valoare);
            Assert.DoesNotContain(minimSpital.Istoric, x => x.AdaugatDeSpital);
            Assert.Equal(new PerioadaParametruDto(new(2099, 1, 1), null, 9999m, false), Parametru(dupa, CoduriParametri.SalariuMediu).Istoric[0]);
            Assert.NotNull(dupa.UltimaActualizare);
            Assert.Equal(al.Schimbari, dupa.UltimaActualizare.Schimbari);
            var inchidere = await Json(await spital.GetAsync("/api/spital/luna/inchidere", Ct));
            Assert.Contains("după ultimul calcul", inchidere.GetRawText(), StringComparison.Ordinal);

            // A doua verificare: spitalul e la zi.
            verificare = await Citeste<TrimitereDto>(await admin.GetAsync("/api/admin/parametri/trimitere", Ct));
            Assert.Empty(verificare.Spitale.Single(s => s.Cod == Cod).Schimbari);

            // Doar super-adminul.
            Assert.Equal(HttpStatusCode.Forbidden, (await spital.GetAsync("/api/admin/parametri", Ct)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await spital.PostAsync("/api/admin/parametri/trimitere", null, Ct)).StatusCode);
        }
        finally
        {
            // Valorile centrale ale testului se scot și spitalele revin la șablon (ca celelalte teste să nu le vadă).
            await using (var scope = Mediu.Scope())
            {
                var catalog = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
                await catalog.ValoriParametriCentrale.ExecuteDeleteAsync(Ct);
            }
            await Citeste<TrimitereDto>(await admin.PostAsync("/api/admin/parametri/trimitere", null, Ct));
        }
        var revenit = Parametru(await Citeste<ParametriLegaliDto>(await spital.GetAsync("/api/spital/parametri-legali", Ct)), CoduriParametri.SalariuMediu);
        Assert.Equal(sablon.Istoric, revenit.Istoric);
    }
}
