using System.IO.Compression;
using System.Net;
using System.Net.Http.Json;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Salarii.Catalog;
using Salarii.Servicii;

namespace Salarii.Teste.MultiSpital;

/// <summary>
/// Încetarea contractului cu un spital (pasul 6 al administrării): dezactivarea (se poate anula), exportul complet al
/// datelor (arhiva ZIP cu CNP-urile în clar, angajații în Excel și statele de plată) și ștergerea definitivă, permisă
/// doar după export și la 30 de zile după dezactivare. Persoană inventată. Se sare fără baza de date.
/// </summary>
[Collection(ColectieMultiSpital.Nume)]
public sealed class ApiIncetareContractTeste(MediuMultiSpital m) : TesteApi(m)
{
    private const string Cod = "incetare";
    private const string Cnp = "1950601400101";
    private const string Spitale = "/api/admin/spitale";

    private async Task<HttpClient> SpitalCuOLunaCalculata()
    {
        string email = $"salarizare@{Cod}.test.ro";
        await using (var scope = Mediu.Scope())
        {
            var spitale = scope.ServiceProvider.GetRequiredService<ServiciuSpitale>();
            var conturi = scope.ServiceProvider.GetRequiredService<UserManager<Utilizator>>();
            var spital = spitale.Creeaza(new SpitalNou(Cod, "Spitalul care pleacă"));
            spitale.AplicaSablonNational(spital, "test");
            await conturi.CreeazaContAsync(email, "Salarizare", Mediu.ParolaTest, Roluri.Salarizare, spital);
        }
        var c = await Logat(email);
        const string n = "/api/spital/nomenclatoare";
        var toate = await Json(await c.GetAsync(n, Ct));
        long functie = (await Citeste<FunctieDto>(await c.PostAsJsonAsync($"{n}/functii", new FunctieDate("Infirmier", false, false), OptiuniJson, Ct))).Id;
        long loc = (await Citeste<LocMuncaDto>(await c.PostAsJsonAsync($"{n}/locuri-munca", new LocMuncaDate("Secția Interne"), OptiuniJson, Ct))).Id;
        long regim = toate.GetProperty("regimuriLucru").EnumerateArray()
            .First(r => r.GetProperty("denumire").GetString()!.EndsWith("8 ore", StringComparison.Ordinal)).GetProperty("id").GetInt64();
        await Citeste<StareLuni>(await c.PostAsJsonAsync("/api/spital/luna/pornire", new { luna = "2026-09-01" }, Ct));
        await CompleteazaDateDeclaratii(c);
        await Citeste<FisaAngajat>(await c.PostAsJsonAsync("/api/spital/angajati", new DateAngajare
        {
            Persoana = new DatePersonale { Cnp = Cnp, Nume = "PLECAT", Prenume = "Test" },
            DataAngajare = new(2026, 1, 15),
            Contract = new DateContract(),
            Incadrare = new DateIncadrare { FunctieId = functie, LocMuncaId = loc, RegimLucruId = regim, SalariuTarifar = 6000 },
            Vechime = new VechimeDate(4, 0, 0, new(2026, 9, 1)),
        }, OptiuniJson, Ct));
        await Citeste<CalculLunaDto>(await c.PostAsync("/api/spital/luna/calcul", null, Ct));
        return c;
    }

    private static async Task<StareSpitalDto> Stare(HttpClient admin) => await Citeste<StareSpitalDto>(await admin.GetAsync($"{Spitale}/{Cod}", Ct));

    private static async Task<ZipArchive> Export(HttpClient admin)
    {
        var r = await admin.GetAsync($"{Spitale}/{Cod}/export", Ct);
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Equal("application/zip", r.Content.Headers.ContentType?.MediaType);
        Assert.StartsWith($"Export_{Cod}_", r.Content.Headers.ContentDisposition?.FileName ?? r.Content.Headers.ContentDisposition?.FileNameStar, StringComparison.Ordinal);
        var zip = new ZipArchive(new MemoryStream(await r.Content.ReadAsByteArrayAsync(Ct)), ZipArchiveMode.Read);
        // Ecranul confirmă primirea arhivei întregi; abia atunci exportul se notează.
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsync($"{Spitale}/{Cod}/export/primit", null, Ct)).StatusCode);
        return zip;
    }

    private static string Text(ZipArchive zip, string cale)
    {
        using var s = new StreamReader(zip.GetEntry(cale)!.Open());
        return s.ReadToEnd();
    }

    [Fact]
    public async Task Spitalul_se_dezactiveaza_i_se_exporta_datele_si_dupa_30_de_zile_se_sterge()
    {
        Mediu.SariDacaLipseste();
        var spital = await SpitalCuOLunaCalculata();
        var admin = await Logat(MediuMultiSpital.SuperAdmin);

        // Ștergerea nu se poate cât spitalul e activ.
        Assert.Contains("Dezactivați întâi", await Detaliu(await admin.PostAsJsonAsync($"{Spitale}/{Cod}/stergere", new { cod = Cod }, Ct)),
            StringComparison.Ordinal);

        // Exportul (și cât e activ): datele complete cu CNP-ul în clar, angajații în Excel, statul de plată al lunii.
        using (var zip = await Export(admin))
        {
            var nume = zip.Entries.Select(e => e.FullName).ToList();
            Assert.Contains("CITESTE-MA.txt", nume);
            Assert.Contains($"{ExportSpital.DosarState}/2026-09 Stat de plata.pdf", nume);
            Assert.Contains($"{ExportSpital.DosarState}/2026-09 Stat de plata.xlsx", nume);
            Assert.Contains($"{ExportSpital.DosarDate}/jurnal_audit.csv", nume);
            string persoane = Text(zip, $"{ExportSpital.DosarDate}/persoane.csv");
            string antet = persoane.Split("\r\n")[0];
            Assert.Contains("cnp", antet.Split(','));
            Assert.DoesNotContain("amprenta", antet, StringComparison.Ordinal);
            Assert.DoesNotContain("criptat", antet, StringComparison.Ordinal);
            Assert.Contains(Cnp, persoane, StringComparison.Ordinal);
            Assert.Contains("PLECAT", persoane, StringComparison.Ordinal);
            Assert.Contains("Spitalul care pleacă", Text(zip, "CITESTE-MA.txt"), StringComparison.Ordinal);
            using var ms = new MemoryStream();
            zip.GetEntry(ExportSpital.FisierAngajati)!.Open().CopyTo(ms);
            using var wb = new XLWorkbook(ms);
            var ws = wb.Worksheet("Angajați");
            Assert.Equal(("CNP", Cnp, "PLECAT"), (ws.Cell(1, 4).GetString(), ws.Cell(2, 4).GetString(), ws.Cell(2, 2).GetString()));
        }
        var s = await Stare(admin);
        Assert.NotNull(s.DataExport);
        Assert.Null(s.StergereDe);

        // Dezactivarea: contul spitalului nu mai lucrează; se poate anula.
        s = await Citeste<StareSpitalDto>(await admin.PostAsync($"{Spitale}/{Cod}/dezactivare", null, Ct));
        Assert.False(s.Activ);
        Assert.NotEqual(HttpStatusCode.OK, (await spital.GetAsync("/api/spital/rezumat", Ct)).StatusCode);
        // Exportul de dinainte de dezactivare nu ajunge pentru ștergere.
        Assert.Null(s.StergereDe);
        Assert.Contains("Exportați întâi", await Detaliu(await admin.PostAsJsonAsync($"{Spitale}/{Cod}/stergere", new { cod = Cod }, Ct)),
            StringComparison.Ordinal);
        s = await Citeste<StareSpitalDto>(await admin.PostAsync($"{Spitale}/{Cod}/reactivare", null, Ct));
        Assert.True(s.Activ);
        Assert.Null(s.DataDezactivare);
        Assert.Equal(HttpStatusCode.OK, (await (await Logat($"salarizare@{Cod}.test.ro")).GetAsync("/api/spital/rezumat", Ct)).StatusCode);
        s = await Citeste<StareSpitalDto>(await admin.PostAsync($"{Spitale}/{Cod}/dezactivare", null, Ct));

        // Exportul după dezactivare: ștergerea se poate peste 30 de zile.
        (await Export(admin)).Dispose();
        s = await Stare(admin);
        Assert.Equal(s.DataDezactivare!.Value.AddDays(ServiciuAdministrare.ZileInainteDeStergere), s.StergereDe);
        Assert.False(s.PoateFiSters);
        Assert.Contains("se pot șterge din", await Detaliu(await admin.PostAsJsonAsync($"{Spitale}/{Cod}/stergere", new { cod = Cod }, Ct)),
            StringComparison.Ordinal);

        // Au trecut 30 de zile (mutăm dezactivarea și exportul în urmă).
        await using (var scope = Mediu.Scope())
        {
            var catalog = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
            var rand = await catalog.Spitale.SingleAsync(x => x.Cod == Cod, Ct);
            rand.DataDezactivare = rand.DataDezactivare!.Value.AddDays(-31);
            rand.DataExport = rand.DataExport!.Value.AddDays(-31);
            await catalog.SaveChangesAsync(Ct);
        }
        Assert.True((await Stare(admin)).PoateFiSters);
        var gresit = await Probleme(await admin.PostAsJsonAsync($"{Spitale}/{Cod}/stergere", new { cod = "altceva" }, Ct));
        Assert.Contains("cod", gresit.Keys);
        Assert.True(await Mediu.BazaExista(Mediu.NumeBaza(Cod)));

        s = await Citeste<StareSpitalDto>(await admin.PostAsJsonAsync($"{Spitale}/{Cod}/stergere", new { cod = Cod }, Ct));
        Assert.NotNull(s.DataStergere);
        Assert.False(await Mediu.BazaExista(Mediu.NumeBaza(Cod)));
        Assert.False(File.Exists(Path.Combine(Mediu.DirChei, $"{Cod}.cheie")));
        await using (var scope = Mediu.Scope())
        {
            Assert.Null(await scope.ServiceProvider.GetRequiredService<UserManager<Utilizator>>().FindByEmailAsync($"salarizare@{Cod}.test.ro"));
        }

        // Rândul rămâne în listă, ca evidență; nimic nu se mai face cu el, iar codul nu se refolosește.
        Assert.Contains(await Citeste<List<StareSpitalDto>>(await admin.GetAsync(Spitale, Ct)), x => x.Cod == Cod && x.DataStergere != null);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync($"{Spitale}/{Cod}/export", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync($"{Spitale}/{Cod}/reactivare", null, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync($"{Spitale}/{Cod}/utilizatori",
            new { email = "nou@incetare.test.ro", numeComplet = "Nou", rol = Roluri.Salarizare }, Ct)).StatusCode);
        await using (var scope = Mediu.Scope())
        {
            Assert.Throws<Salarii.Domeniu.CerereInvalidaException>(() =>
                scope.ServiceProvider.GetRequiredService<ServiciuSpitale>().Creeaza(new SpitalNou(Cod, "Alt spital")));
        }
    }
}
