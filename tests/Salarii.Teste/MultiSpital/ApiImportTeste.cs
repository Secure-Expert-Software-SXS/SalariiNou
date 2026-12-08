using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Salarii.Catalog;
using System.Text.Json;
using Salarii.Domeniu;
using Salarii.Import;
using Salarii.Servicii.PrimaLuna;

namespace Salarii.Teste.MultiSpital;

/// <summary>
/// Importul din programul vechi din ecranul de administrare: arhiva ZIP a copiei pseudonimizate se verifică (fără să se
/// scrie ceva), apoi se importă într-un spital gol. Se sare fără baza de date sau fără copia de date.
/// </summary>
[Collection(ColectieMultiSpital.Nume)]
public sealed class ApiImportTeste(MediuMultiSpital m) : TesteApi(m)
{
    private const string Adresa = "/api/admin/spitale/importvechi/import";

    /// <summary>Trimite arhiva de la <paramref name="cale"/> ca „application/zip” și o închide după răspuns.</summary>
    private static async Task<HttpResponseMessage> Trimite(HttpClient c, string adresa, string cale)
    {
        using var continut = new StreamContent(File.OpenRead(cale));
        continut.Headers.ContentType = new MediaTypeHeaderValue("application/zip");
        return await c.PostAsync(adresa, continut, Ct);
    }

    [Fact]
    public async Task Arhiva_se_verifica_apoi_se_importa_intr_un_spital_gol()
    {
        Mediu.SariDacaLipseste();
        string zip = ArhivaCopie.SauSari();
        var admin = await Logat(MediuMultiSpital.SuperAdmin);
        var pus = await Citeste<SpitalPusInFunctiuneDto>(await admin.PostAsJsonAsync("/api/admin/spitale", new SpitalNouDate("importvechi",
            "Spitalul importului", "34567892", "", DinSablon: false, new AdministratorNouDate("admin@importvechi.test.ro", "Admin import")), Ct));

        // Altceva decât o arhivă ZIP: mesaj clar, nimic scris.
        Assert.Contains("Trimiteți arhiva ZIP", await Detaliu(await admin.PostAsJsonAsync($"{Adresa}/verificare", new { }, Ct)), StringComparison.Ordinal);
        var gresita = new ByteArrayContent("nu e zip"u8.ToArray());
        gresita.Headers.ContentType = new MediaTypeHeaderValue("application/zip");
        Assert.Contains("nu e o arhivă ZIP", await Detaliu(await admin.PostAsync($"{Adresa}/verificare", gresita, Ct)), StringComparison.Ordinal);

        // Arhiva altei unități (alt CUI valid în programul vechi): importul se oprește.
        string alta = ArhivaCopie.Construieste(CaleDate.Gaseste()!, (rel, b) =>
            string.Equals(rel, "Data/Model/date_soc.dbf", StringComparison.OrdinalIgnoreCase) ? ArhivaCopie.SchimbaCamp(b, "CODFISCAL", "45678918") : b);
        try
        {
            var v = await Citeste<VerificareImportDto>(await Trimite(admin, $"{Adresa}/verificare", alta));
            Assert.Contains(v.Opresc, o => o.Contains("(CUI 45678918), nu a spitalului „Spitalul importului” (CUI 34567892)", StringComparison.Ordinal));
            var r = await Trimite(admin, Adresa, alta);
            Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        }
        finally
        {
            File.Delete(alta);
        }

        // Arhiva potrivită: ce se găsește, fără nimic care să oprească importul; baza rămâne goală până la import.
        var verificare = await Citeste<VerificareImportDto>(await Trimite(admin, $"{Adresa}/verificare", zip));
        Assert.Empty(verificare.Opresc);
        Assert.True(verificare.Angajati > 0);
        Assert.Contains(verificare.Gasite, g => g.Ce == "persoane" && g.Cate >= verificare.Angajati);
        Assert.False((await Citeste<StareSpitalDto>(await admin.GetAsync("/api/admin/spitale/importvechi", Ct))).Configurat);

        // Importul: spitalul are acum angajații și configurarea din programul vechi.
        var rezultat = await Citeste<RezultatImportDto>(await Trimite(admin, Adresa, zip));
        Assert.Equal((true, verificare.Angajati), (rezultat.Spital.Configurat, rezultat.Spital.Angajati));
        Assert.Equal(verificare.Angajati, rezultat.Import.Angajati);
        // Luna de lucru e luna curentă a programului vechi; cele de dinainte sunt închise (acolo nu erau marcate).
        Assert.Equal((verificare.LunaCurenta, verificare.LunaCurenta.AddMonths(-1)),
            (rezultat.Spital.LunaDeLucru, rezultat.Spital.UltimaLunaInchisa));

        // Prima lună de verificare: sumele plătite cu programul vechi au venit odată cu datele; după calcul, fiecare
        // diferență față de ele e una dintre greșelile cunoscute ale programului vechi (ca la testele golden).
        Assert.Contains(rezultat.Import.Gasite, g => g.Ce == "sume_platite_anterior" && g.Cate > 0);
        var spital = await PrimaIntrare("admin@importvechi.test.ro", pus.Administrator.ParolaProvizorie);
        var inainte = await Citeste<ComparareLunaDto>(await spital.GetAsync("/api/spital/luna/comparare", Ct));
        Assert.Equal((SumePlatiteAnterior.SursaProgramVechi, true, 0), (inainte.Sursa, inainte.PrimaLuna, inainte.Comparati));
        Assert.Null(inainte.DataCalcul);
        await Citeste<JsonElement>(await spital.PostAsync("/api/spital/luna/calcul", null, Ct));
        var comparare = await Citeste<ComparareLunaDto>(await spital.GetAsync("/api/spital/luna/comparare", Ct));
        var iesire = TestContext.Current.TestOutputHelper!;
        iesire.WriteLine($"Comparați {comparare.Comparati}: la fel {comparare.Identici}, explicați {comparare.Explicati}, " +
                         $"de verificat {comparare.Neexplicati}; doar înainte {comparare.DoarInainte.Count}, doar acum {comparare.DoarAcum.Count}.");
        foreach (var g in comparare.Diferente.GroupBy(d => (d.Suma, d.Explicatie is null ? "de verificat" : d.Explicatie[..30])))
        {
            iesire.WriteLine($"  {g.Key.Suma} ({g.Key.Item2}): {g.Count()}");
        }
        Assert.True(comparare.Comparati > 0);
        Assert.Equal(0, comparare.Neexplicati);
        Assert.All(comparare.Diferente, d => Assert.NotNull(d.Explicatie));

        // A doua oară nu: spitalul nu mai e gol.
        var v2 = await Citeste<VerificareImportDto>(await Trimite(admin, $"{Adresa}/verificare", zip));
        Assert.Contains(v2.Opresc, o => o.Contains("are deja date", StringComparison.Ordinal));
        var r2 = await Trimite(admin, Adresa, zip);
        Assert.Equal(HttpStatusCode.BadRequest, r2.StatusCode);
        Assert.Contains("are deja date", await Detaliu(r2), StringComparison.Ordinal);

        // Doar super-adminul importă.
        var administratorSpital = await Logat("salarizare@alfa.test.ro");
        Assert.Equal(HttpStatusCode.Forbidden, (await Trimite(administratorSpital, $"{Adresa}/verificare", zip)).StatusCode);
    }
}
