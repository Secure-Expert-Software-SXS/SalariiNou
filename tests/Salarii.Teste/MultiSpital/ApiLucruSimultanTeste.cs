using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Salarii.Catalog;
using Salarii.Domeniu;
using Salarii.Servicii;

namespace Salarii.Teste.MultiSpital;

/// <summary>
/// Doi oameni care lucrează în același timp (auditul, R1–R5): o fișă salvată peste datele altcuiva, aceeași salvare trimisă
/// de două ori, două închideri deodată, un calcul în timpul unei salvări. CNP-urile și numerele de card sunt inventate.
/// </summary>
[Collection(ColectieMultiSpital.Nume)]
public sealed class ApiLucruSimultanTeste(MediuMultiSpital m) : TesteApi(m)
{
    private static readonly DateOnly Septembrie = new(2026, 9, 1);
    private const string Card = "4000123412347777";

    private sealed record Nom(long Functie, long Loc, long Regim8, long Banca, long Sindicat);

    private async Task<(HttpClient A, HttpClient B, Nom Nom)> Spital(string cod)
    {
        Mediu.SariDacaLipseste();
        string ana = $"ana@{cod}.test.ro", maria = $"maria@{cod}.test.ro";
        await using (var scope = Mediu.Scope())
        {
            var spitale = scope.ServiceProvider.GetRequiredService<ServiciuSpitale>();
            var conturi = scope.ServiceProvider.GetRequiredService<UserManager<Utilizator>>();
            var spital = spitale.Creeaza(new SpitalNou(cod, $"Spitalul {cod}"));
            spitale.AplicaSablonNational(spital, "test");
            await conturi.CreeazaContAsync(ana, "Ana", Mediu.ParolaTest, Roluri.Salarizare, spital);
            await conturi.CreeazaContAsync(maria, "Maria", Mediu.ParolaTest, Roluri.Salarizare, spital);
        }
        var a = await Logat(ana);
        var b = await Logat(maria);
        const string n = "/api/spital/nomenclatoare";
        var toate = await Json(await a.GetAsync(n, Ct));
        var nom = new Nom(
            (await Citeste<FunctieDto>(await a.PostAsJsonAsync($"{n}/functii", new FunctieDate("Infirmier", false, false), OptiuniJson, Ct))).Id,
            (await Citeste<LocMuncaDto>(await a.PostAsJsonAsync($"{n}/locuri-munca", new LocMuncaDate("Secția Interne"), OptiuniJson, Ct))).Id,
            toate.GetProperty("regimuriLucru").EnumerateArray().First(r => r.GetProperty("denumire").GetString()!.EndsWith("8 ore", StringComparison.Ordinal)).GetProperty("id").GetInt64(),
            (await Citeste<BancaDto>(await a.PostAsJsonAsync($"{n}/banci", new BancaDate("Banca de test"), OptiuniJson, Ct))).Id,
            (await Citeste<SindicatDto>(await a.PostAsJsonAsync($"{n}/sindicate", new SindicatDate("Sindicatul de test", "VenitBrut1 * 1 / 100"), OptiuniJson, Ct))).Id);
        await Citeste<StareLuni>(await a.PostAsJsonAsync("/api/spital/luna/pornire", new { luna = "2026-09-01" }, Ct));
        await CompleteazaDateDeclaratii(a);
        return (a, b, nom);
    }

    private static async Task<long> Angajeaza(HttpClient c, Nom n, string cnp, string nume) =>
        (await Citeste<FisaAngajat>(await c.PostAsJsonAsync("/api/spital/angajati", new DateAngajare
        {
            Persoana = new DatePersonale { Cnp = cnp, Nume = nume, Prenume = "Test" },
            DataAngajare = new(2026, 1, 15),
            Contract = new DateContract { ContBancar = Card, BancaId = n.Banca },
            Incadrare = new DateIncadrare { FunctieId = n.Functie, LocMuncaId = n.Loc, RegimLucruId = n.Regim8, SalariuTarifar = 6000, SalariuMartie2018 = 6000 },
            Vechime = new VechimeDate(3, 0, 0, Septembrie),
        }, OptiuniJson, Ct))).Marca;

    private static DateContract Contract(ContractDto c, Nom n, string cont, long? sindicat) => new()
    {
        NrContract = c.NrContract,
        Fel = c.Fel,
        LocDeMuncaPrincipal = c.LocDeMuncaPrincipal,
        BancaId = n.Banca,
        ContBancar = cont,
        SindicatId = sindicat,
        Versiune = c.Versiune,
    };

    private static async Task<string> Conflict(HttpResponseMessage r)
    {
        Assert.Equal(HttpStatusCode.Conflict, r.StatusCode);
        using var doc = System.Text.Json.JsonDocument.Parse(await r.Content.ReadAsStringAsync(Ct));
        return doc.RootElement.GetProperty("detail").GetString()!;
    }

    [Fact]
    public async Task Fisa_salvata_peste_modificarea_altcuiva_se_opreste_cu_mesaj()
    {
        var (a, b, n) = await Spital("simultan_fisa");
        long marca = await Angajeaza(a, n, "1770305400121", "POPESCU");

        // Ana și Maria deschid fișa în același timp.
        var fisaAna = await Citeste<FisaAngajat>(await a.GetAsync($"/api/spital/angajati/{marca}", Ct));
        var fisaMaria = await Citeste<FisaAngajat>(await b.GetAsync($"/api/spital/angajati/{marca}", Ct));
        Assert.NotEqual(0u, fisaAna.Contract.Versiune);

        // Ana schimbă contul bancar; Maria, cu fișa veche, doar sindicatul: formularul ei ar trimite și contul vechi.
        const string contNou = "4000123412348888";
        await Citeste<FisaAngajat>(await a.PutAsJsonAsync($"/api/spital/angajati/{marca}/contract",
            Contract(fisaAna.Contract, n, contNou, null), OptiuniJson, Ct));
        string mesaj = await Conflict(await b.PutAsJsonAsync($"/api/spital/angajati/{marca}/contract",
            Contract(fisaMaria.Contract, n, Card, n.Sindicat), OptiuniJson, Ct));
        Assert.Contains("modificate între timp de ana@simultan_fisa.test.ro", mesaj);
        Assert.Contains("Reîncărcați fișa", mesaj);

        var dupa = await Citeste<FisaAngajat>(await b.GetAsync($"/api/spital/angajati/{marca}", Ct));
        Assert.Equal((contNou, (long?)null), (dupa.Contract.ContBancar, dupa.Contract.SindicatId));

        // Reîncărcată, fișa Mariei se salvează.
        var salvata = await Citeste<FisaAngajat>(await b.PutAsJsonAsync($"/api/spital/angajati/{marca}/contract",
            Contract(dupa.Contract, n, contNou, n.Sindicat), OptiuniJson, Ct));
        Assert.Equal((contNou, (long?)n.Sindicat), (salvata.Contract.ContBancar, salvata.Contract.SindicatId));
        Assert.NotEqual(dupa.Contract.Versiune, salvata.Contract.Versiune);

        // La fel datele personale.
        var p = dupa.Persoana;
        DatePersonale Personale(string telefon, uint versiune) =>
            new() { Cnp = p.Cnp, Nume = p.Nume, Prenume = p.Prenume, Telefon = telefon, Versiune = versiune };
        await Citeste<PersoanaDto>(await a.PutAsJsonAsync($"/api/spital/persoane/{p.Id}", Personale("0711111111", p.Versiune), OptiuniJson, Ct));
        Assert.Contains("Datele personale au fost modificate între timp",
            await Conflict(await b.PutAsJsonAsync($"/api/spital/persoane/{p.Id}", Personale("0722222222", p.Versiune), OptiuniJson, Ct)));
    }

    [Fact]
    public async Task Aceeasi_salvare_trimisa_de_doua_ori_deodata_lasa_un_singur_rand()
    {
        var (a, b, n) = await Spital("simultan_dublu");
        long marca = await Angajeaza(a, n, "2860415400137", "IONESCU");
        var toate = await Json(await a.GetAsync("/api/spital/nomenclatoare", Ct));
        long odihna = toate.GetProperty("tipuriConcediu").EnumerateArray()
            .First(x => x.GetProperty("denumire").GetString()!.StartsWith("Concediu de odihn", StringComparison.Ordinal)).GetProperty("id").GetInt64();
        long garda = toate.GetProperty("tipuriGarda").EnumerateArray().First().GetProperty("id").GetInt64();

        // De mai multe ori, ca cele două cereri să se prindă una pe alta măcar o dată.
        for (int i = 0; i < 4; i++)
        {
            var zi = new DateOnly(2026, 9, 7 + i * 7); // lunea
            var cereri = new[] { a, b }.Select(c => c.PostAsJsonAsync($"/api/spital/angajati/{marca}/concedii",
                new ConcediuDate(odihna, zi, zi.AddDays(1)), OptiuniJson, Ct)).ToList();
            cereri.AddRange(new[] { a, b }.Select(c => c.PostAsJsonAsync($"/api/spital/angajati/{marca}/garzi",
                new GardaDate(garda, zi.AddDays(2), 16), OptiuniJson, Ct)));
            foreach (var r in await Task.WhenAll(cereri))
            {
                // Una se salvează; cealaltă e refuzată cu mesaj (suprapunere sau „între timp”), niciodată cu eroare de program.
                Assert.True(r.StatusCode is HttpStatusCode.OK or HttpStatusCode.BadRequest or HttpStatusCode.Conflict, $"{r.StatusCode}");
            }
        }

        var luna = await Citeste<LunaAngajat>(await a.GetAsync($"/api/spital/angajati/{marca}/luna?luna=2026-09-01", Ct));
        Assert.Equal(4, luna.Concedii.Count);
        Assert.Equal(4, luna.Garzi.Count);
        Assert.All(luna.Garzi, g => Assert.Equal(16, g.NrOre));
    }

    [Fact]
    public async Task Doua_inchideri_deodata_cresc_vechimea_o_singura_data()
    {
        var (a, b, n) = await Spital("simultan_inchidere");
        long marca = await Angajeaza(a, n, "1981025400148", "GEORGESCU");
        await Citeste<CalculLunaDto>(await a.PostAsync("/api/spital/luna/calcul", null, Ct));

        var raspunsuri = await Task.WhenAll(a.PostAsync("/api/spital/luna/inchidere", null, Ct), b.PostAsync("/api/spital/luna/inchidere", null, Ct));
        Assert.Single(raspunsuri, r => r.StatusCode == HttpStatusCode.OK);
        // A doua a așteptat și a găsit luna de lucru următoare, necalculată.
        var refuzata = Assert.Single(raspunsuri, r => r.StatusCode != HttpStatusCode.OK);
        Assert.Equal(HttpStatusCode.BadRequest, refuzata.StatusCode);
        Assert.Contains(await MesajeLuna(refuzata), x => x.Contains("10.2026 nu a fost calculată"));

        var fisa = await Citeste<FisaAngajat>(await a.GetAsync($"/api/spital/angajati/{marca}", Ct));
        Assert.Equal(new VechimeDate(3, 1, 0, new(2026, 10, 1)), fisa.Vechime);
    }

    [Fact]
    public async Task O_salvare_facuta_in_timpul_calculului_nu_scapa_neobservata()
    {
        var (a, b, n) = await Spital("simultan_calcul");
        var marci = new List<long>();
        foreach (var (cnp, nume) in new[] { ("1770305400121", "UNU"), ("2860415400137", "DOI"), ("1981025400148", "TREI") })
        {
            marci.Add(await Angajeaza(a, n, cnp, nume));
        }

        for (int premiu = 100; premiu <= 500; premiu += 100)
        {
            var calcul = a.PostAsync("/api/spital/luna/calcul", null, Ct);
            var salvare = b.PutAsJsonAsync($"/api/spital/angajati/{marci[0]}/sume-luna",
                new SumeLunaDate(Septembrie, premiu, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, false, 0), OptiuniJson, Ct);
            await Citeste<CalculLunaDto>(await calcul);
            await Citeste<SumeLunaDto>(await salvare);

            // Ori calculul a văzut premiul, ori închiderea spune că datele s-au schimbat după calcul. Niciodată amândouă greșit.
            var v = await Citeste<VerificareInchidere>(await a.GetAsync("/api/spital/luna/inchidere", Ct));
            bool schimbat = v.Probleme.Any(p => p.StartsWith("Datele s-au schimbat după ultimul calcul", StringComparison.Ordinal));
            var stat = await Citeste<StatDePlata>(await a.GetAsync("/api/spital/luna/stat-de-plata", Ct));
            decimal prime = stat.Grupe.SelectMany(g => g.Randuri).Single(r => r.Marca == marci[0]).Prime;
            Assert.True(schimbat || prime == premiu, $"premiul {premiu}: în stat {prime}, fără mesajul „datele s-au schimbat”");
        }
    }

    private static async Task<string[]> MesajeLuna(HttpResponseMessage r) => (await Probleme(r))["luna"];
}
