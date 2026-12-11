using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Salarii.Catalog;
using Salarii.Import;

namespace Salarii.Teste.MultiSpital;

/// <summary>
/// Cât durează operațiile grele pe un spital mare: copia de date (DATA_DIR), cu fiecare angajat de 4 ori (cât un spital de
/// ~1.200 de angajați), se importă într-un spital de test, apoi se cronometrează prin API, ca la un utilizator, calculul lunii, documentele, declarația D112, listele și închiderea.
/// Durează câteva minute, deci rulează doar la cerere (MASURARE_VITEZA=1); timpii se scriu în dosarul temporar
/// (salarii_viteza.txt), fără date ale angajaților.
/// </summary>
[Collection(ColectieMultiSpital.Nume)]
public sealed class VitezaTeste(MediuMultiSpital m) : TesteApi(m)
{
    [Fact]
    public async Task Operatiile_lunii_pe_un_spital_mare()
    {
        Assert.SkipUnless(Environment.GetEnvironmentVariable("MASURARE_VITEZA") == "1", "Măsurarea vitezei rulează doar cu MASURARE_VITEZA=1.");
        Mediu.SariDacaLipseste();
        const int Ori = 4;
        var timpi = new List<(string Ce, double Secunde, HttpStatusCode Stare, long Octeti)>();
        var admin = await Logat(MediuMultiSpital.SuperAdmin);
        var pus = await Citeste<SpitalPusInFunctiuneDto>(await admin.PostAsJsonAsync("/api/admin/spitale", new SpitalNouDate("viteza",
            "Spitalul vitezei", "67890120", "", DinSablon: false, new AdministratorNouDate("admin@viteza.test.ro", "Admin viteză")), Ct));

        async Task<HttpResponseMessage> Masoara(string ce, Func<Task<HttpResponseMessage>> cerere)
        {
            var ceas = Stopwatch.StartNew();
            var r = await cerere();
            var octeti = (await r.Content.ReadAsByteArrayAsync(Ct)).LongLength;
            timpi.Add((ce, ceas.Elapsed.TotalSeconds, r.StatusCode, octeti));
            return r;
        }

        // Copia are mai puțini angajați decât un spital mare: fiecare angajat apare de 4 ori, cu altă marcă și alt CNP
        // (aceleași sume, aceleași concedii), și se scrie în spital ca la importul din programul vechi.
        var ceasImport = Stopwatch.StartNew();
        var legacy = Inmulteste(Golden.Golden.DateSauSari().Date, Ori);
        await using (var scope = Mediu.Scope())
        {
            var spitale = scope.ServiceProvider.GetRequiredService<ServiciuSpitale>();
            var spital = spitale.Gaseste("viteza");
            var date = ImportEntitati.Importa(legacy, spitale.ProtectieCnp(spital), out var raport);
            using var db = spitale.DeschideBaza(spital, "test");
            ServiciuImportVechi.Scrie(db, date, legacy.LunaCurenta, raport, "test");
        }
        timpi.Add(($"Importul din programul vechi (de {Ori} ori copia)", ceasImport.Elapsed.TotalSeconds, HttpStatusCode.OK, 0));
        var c = await PrimaIntrare("admin@viteza.test.ro", pus.Administrator.ParolaProvizorie);

        Task<HttpResponseMessage> Get(string ce, string adresa) => Masoara(ce, () => c.GetAsync(adresa, Ct));
        var lista = await Get("Lista angajaților", "/api/spital/angajati");
        var angajati = (await lista.Content.ReadFromJsonAsync<JsonElement>(Ct)).EnumerateArray().ToList();
        long marca = angajati[angajati.Count / 2].GetProperty("marca").GetInt64();
        await Get("Fișa unui angajat", $"/api/spital/angajati/{marca}");
        await Get("Luna unui angajat", $"/api/spital/angajati/{marca}/luna");
        await Get("Pontajul tuturor", "/api/spital/luna/pontaj");
        await Get("Verificarea dinainte de calcul", "/api/spital/luna/verificare");
        Assert.Equal(HttpStatusCode.OK, (await Masoara("Calculul lunii", () => c.PostAsync("/api/spital/luna/calcul", null, Ct))).StatusCode);
        await Masoara("Al doilea calcul", () => c.PostAsync("/api/spital/luna/calcul", null, Ct));
        await Get("Statul de plată (ecran)", "/api/spital/luna/stat-de-plata");
        await Get("Statul de plată PDF", "/api/spital/luna/stat-de-plata/pdf");
        await Get("Statul de plată Excel", "/api/spital/luna/stat-de-plata/excel");
        await Get("Fluturașii tuturor (PDF)", "/api/spital/luna/fluturasi");
        await Get("Fluturașul unui angajat", $"/api/spital/luna/fluturasi?marca={marca}");
        await Get("Recapitulația (ecran)", "/api/spital/luna/recapitulatie");
        await Get("Recapitulația PDF", "/api/spital/luna/recapitulatie/pdf");
        await Get("Nota contabilă", "/api/spital/luna/nota-contabila");
        await Get("D112 (rezumat și verificare)", "/api/spital/declaratii/d112");
        await Get("D112 (fișierul XML)", "/api/spital/declaratii/d112/fisier");
        await Get("Plata pe card", "/api/spital/plata-card");
        await Get("Compararea cu programul vechi", "/api/spital/luna/comparare");
        foreach (var t in (await (await c.GetAsync("/api/spital/liste", Ct)).Content.ReadFromJsonAsync<JsonElement>(Ct)).EnumerateArray())
        {
            string cod = t.GetProperty("cod").GetString()!;
            await Get($"Lista „{cod}” (ecran)", $"/api/spital/luna/liste/{cod}");
            await Get($"Lista „{cod}” PDF", $"/api/spital/luna/liste/{cod}/pdf");
        }
        await Get("Jurnalul modificărilor", "/api/spital/jurnal");
        await Get("Verificarea închiderii", "/api/spital/luna/inchidere");
        await Masoara("Închiderea lunii", () => c.PostAsync("/api/spital/luna/inchidere", null, Ct));

        var text = new StringBuilder($"Spital cu {angajati.Count} angajați activi; {Environment.ProcessorCount} procesoare.{Environment.NewLine}");
        foreach (var (ce, secunde, stare, octeti) in timpi)
        {
            text.AppendLine($"{secunde,8:0.00} s  {(int)stare,3}  {octeti / 1024,7} KB  {ce}");
        }
        text.AppendLine($"{timpi.Sum(t => t.Secunde),8:0.00} s  în total");
        TestContext.Current.TestOutputHelper!.WriteLine(text.ToString());
        await File.WriteAllTextAsync(Path.Combine(Path.GetTempPath(), "salarii_viteza.txt"), text.ToString(), Ct);
    }

    /// <summary>
    /// Copia cu fiecare angajat de <paramref name="ori"/> ori: în toate tabelele cu marcă, rândurile se repetă cu marca
    /// mutată cu 100.000, iar CNP-ul angajatului (fișa, istoricul) primește alt număr de ordine, cu cifra de control corectă.
    /// </summary>
    private static DateLegacy Inmulteste(DateLegacy d, int ori)
    {
        var clona = typeof(object).GetMethod("MemberwiseClone", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        var folosite = d.Fispers.Select(f => f.CNP).ToHashSet();
        var cnpNou = new Dictionary<(decimal, int), decimal>();
        decimal Cnp(decimal vechi, int k)
        {
            if (vechi == 0)
            {
                return 0;
            }
            if (cnpNou.TryGetValue((vechi, k), out var gasit))
            {
                return gasit;
            }
            string c = vechi.ToString("0000000000000", System.Globalization.CultureInfo.InvariantCulture);
            for (int ordine = 0; ; ordine++)
            {
                string baza = c[..9] + ((int.Parse(c[9..12], System.Globalization.CultureInfo.InvariantCulture) + 97 * k + ordine) % 1000).ToString("000", System.Globalization.CultureInfo.InvariantCulture);
                int suma = baza.Select((x, i) => (x - '0') * ("279146358279"[i] - '0')).Sum() % 11;
                var nou = decimal.Parse(baza + (suma == 10 ? 1 : suma), System.Globalization.CultureInfo.InvariantCulture);
                if (folosite.Add(nou))
                {
                    return cnpNou[(vechi, k)] = nou;
                }
            }
        }
        var rezultat = d;
        foreach (var prop in typeof(DateLegacy).GetProperties())
        {
            var tip = prop.PropertyType.IsGenericType ? prop.PropertyType.GetGenericArguments()[0] : null;
            var marca = tip?.GetProperty("MARCA");
            if (marca?.PropertyType != typeof(long) || prop.GetValue(d) is not System.Collections.IEnumerable randuri)
            {
                continue;
            }
            var cnp = tip!.Name is nameof(Salarii.Import.Tabele.Fispers) or nameof(Salarii.Import.Tabele.Istoric) ? tip.GetProperty("CNP") : null;
            var lista = (System.Collections.IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(tip))!;
            foreach (var r in randuri)
            {
                lista.Add(r);
            }
            int n = lista.Count;
            for (int k = 1; k < ori; k++)
            {
                for (int i = 0; i < n; i++)
                {
                    var copie = clona.Invoke(lista[i], null)!;
                    marca.SetValue(copie, (long)marca.GetValue(copie)! + 100_000L * k);
                    cnp?.SetValue(copie, Cnp((decimal)cnp.GetValue(copie)!, k));
                    lista.Add(copie);
                }
            }
            var copieDate = clona.Invoke(rezultat, null)!;
            prop.SetValue(copieDate, lista);
            rezultat = (DateLegacy)copieDate;
        }
        return rezultat;
    }
}
