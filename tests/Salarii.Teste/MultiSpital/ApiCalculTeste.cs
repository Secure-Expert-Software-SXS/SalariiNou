using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Salarii.Calcul;
using Salarii.Catalog;
using Salarii.Date;
using Salarii.Servicii;

namespace Salarii.Teste.MultiSpital;

/// <summary>
/// Verificarea dinainte de calcul, calculul lunii și statul de plată prin API, pe spitale configurate doar din
/// șablon. CNP-urile și numerele de card sunt inventate.
/// </summary>
[Collection(ColectieMultiSpital.Nume)]
public sealed class ApiCalculTeste(MediuMultiSpital m) : TesteApi(m)
{
    private static readonly DateOnly Septembrie = new(2026, 9, 1);
    private const long Prima = 1; // din șablon
    private const string Card = "4000123412341234";

    private sealed record Nom(long Functie, long Loc, long Regim8, long Banca);

    private static readonly Dictionary<string, Nom> Nomenclatoare = [];

    private async Task<(HttpClient Client, Nom Nom)> Spital(string cod)
    {
        Mediu.SariDacaLipseste();
        string email = $"salarizare@{cod}.test.ro";
        await using (var scope = Mediu.Scope())
        {
            var spitale = scope.ServiceProvider.GetRequiredService<ServiciuSpitale>();
            var conturi = scope.ServiceProvider.GetRequiredService<UserManager<Utilizator>>();
            if (await conturi.FindByEmailAsync(email) is null)
            {
                var spital = spitale.Creeaza(new SpitalNou(cod, $"Spitalul {cod}"));
                spitale.AplicaSablonNational(spital, "test");
                await conturi.CreeazaContAsync(email, "Salarizare", Mediu.ParolaTest, Roluri.Salarizare, spital);
            }
        }
        var c = await Logat(email);
        if (!Nomenclatoare.TryGetValue(cod, out var nom))
        {
            const string n = "/api/spital/nomenclatoare";
            var toate = await Json(await c.GetAsync(n, Ct));
            nom = new Nom(
                (await Citeste<FunctieDto>(await c.PostAsJsonAsync($"{n}/functii", new FunctieDate("Infirmier", false, false), OptiuniJson, Ct))).Id,
                (await Citeste<LocMuncaDto>(await c.PostAsJsonAsync($"{n}/locuri-munca", new LocMuncaDate("Secția Interne"), OptiuniJson, Ct))).Id,
                toate.GetProperty("regimuriLucru").EnumerateArray().First(r => r.GetProperty("denumire").GetString()!.EndsWith("8 ore", StringComparison.Ordinal)).GetProperty("id").GetInt64(),
                (await Citeste<BancaDto>(await c.PostAsJsonAsync($"{n}/banci", new BancaDate("Banca de test"), OptiuniJson, Ct))).Id);
            Nomenclatoare[cod] = nom;
            await Citeste<StareLuni>(await c.PostAsJsonAsync("/api/spital/luna/pornire", new { luna = "2026-09-01" }, Ct));
            await CompleteazaDateDeclaratii(c);
        }
        return (c, nom);
    }

    private static async Task<long> Angajeaza(HttpClient c, Nom n, string cnp, string nume, decimal salariu, string? card = Card,
        decimal? martie2018 = null)
    {
        var fisa = await Citeste<FisaAngajat>(await c.PostAsJsonAsync("/api/spital/angajati", new DateAngajare
        {
            Persoana = new DatePersonale { Cnp = cnp, Nume = nume, Prenume = "Test" },
            DataAngajare = new(2026, 1, 15),
            Contract = new DateContract { ContBancar = card, BancaId = card is null ? null : n.Banca },
            Incadrare = new DateIncadrare { FunctieId = n.Functie, LocMuncaId = n.Loc, RegimLucruId = n.Regim8, SalariuTarifar = salariu, SalariuMartie2018 = martie2018 ?? salariu },
            Vechime = new VechimeDate(4, 0, 0, Septembrie),
        }, OptiuniJson, Ct));
        return fisa.Marca;
    }

    private async Task<SalariiDbContext> Baza(string cod)
    {
        var scope = Mediu.Scope();
        var spitale = scope.ServiceProvider.GetRequiredService<ServiciuSpitale>();
        return spitale.DeschideBaza(spitale.Gaseste(cod), "test");
    }

    /// <summary>
    /// Auditul, C6: la trecerea într-o tranșă nouă de vechime, gradația se pune cu butonul „Pune gradația nouă” (cu
    /// confirmare), de la 1 ale lunii, doar la cei aleși; salariul funcției la noua gradație doar dacă se cere separat.
    /// </summary>
    [Fact]
    public async Task Gradatia_noua_se_pune_doar_cu_confirmare_de_la_inceputul_lunii()
    {
        var (c, n) = await Spital("gradatii");
        long trece = await Angajeaza(c, n, "1880212400128", "TRECE", 6000);
        long ramane = await Angajeaza(c, n, "2870315400131", "RAMANE", 6000);
        Assert.Empty((await Citeste<GradatiiNoi>(await c.GetAsync("/api/spital/luna/gradatii", Ct))).Randuri);

        // TRECE a împlinit 5 ani (ca după închiderea lunii trecute): tranșa 5–10 ani are „Gradația 2”, el are „Gradația 1”.
        await using (var db = await Baza("gradatii"))
        {
            var contract = db.Contracte.Single(x => x.Marca == trece);
            contract.VechimeAni = 5;
            db.ValoriLuna.Single(x => x.ContractId == contract.Id && x.Luna == Septembrie).VechimeAni = 5;
            db.Functii.Single(f => f.Id == n.Functie).SalariuGradatie2 = 6500;
            db.SaveChanges();
        }
        var v = await Citeste<VerificareLuna>(await c.GetAsync("/api/spital/luna/verificare", Ct));
        var problema = Assert.Single(v.Probleme, p => p.Tip == CalculLuna.Tipuri.Gradatie);
        Assert.Equal(trece, problema.Marca);
        Assert.Contains("tranșa 5–10 ani", problema.Mesaj);
        Assert.Contains("Pune gradația nouă", problema.Mesaj);

        var propuse = await Citeste<GradatiiNoi>(await c.GetAsync("/api/spital/luna/gradatii", Ct));
        Assert.Equal(Septembrie, propuse.DeLa);
        var rand = Assert.Single(propuse.Randuri);
        Assert.Equal((trece, 5, "Gradația 1", "Gradația 2"), (rand.Marca, rand.AniVechime, rand.TreaptaActuala, rand.TreaptaNoua));

        // Nimic nu s-a schimbat singur; cine are deja gradația bună nu se poate alege.
        Assert.Contains("are deja gradația potrivită",
            string.Join(" ", (await Probleme(await c.PostAsJsonAsync("/api/spital/luna/gradatii", new CerereGradatiiNoi([ramane]), OptiuniJson, Ct)))["marci"]));

        var r = await Citeste<RezultatGradatiiNoi>(await c.PostAsJsonAsync("/api/spital/luna/gradatii",
            new CerereGradatiiNoi([trece], CuSalariulFunctiei: true), OptiuniJson, Ct));
        Assert.Equal((Septembrie, 1, 1), (r.DeLa, r.Modificati, r.SalariiSchimbate));
        Assert.Empty(r.FaraSalariu);
        Assert.Empty((await Citeste<GradatiiNoi>(await c.GetAsync("/api/spital/luna/gradatii", Ct))).Randuri);
        v = await Citeste<VerificareLuna>(await c.GetAsync("/api/spital/luna/verificare", Ct));
        Assert.DoesNotContain(v.Probleme, p => p.Tip == CalculLuna.Tipuri.Gradatie);

        await using (var db = await Baza("gradatii"))
        {
            var contract = db.Contracte.Include(x => x.Incadrari).Include(x => x.SalariiTarifare).Single(x => x.Marca == trece);
            var incadrari = contract.Incadrari.OrderBy(i => i.ValabilDeLa).ToList();
            Assert.Equal(2, incadrari.Count);
            Assert.Equal((new DateOnly(2026, 1, 15), new DateOnly(2026, 8, 31), 2), (incadrari[0].ValabilDeLa, incadrari[0].ValabilPanaLa!.Value, incadrari[0].GradatieId));
            Assert.Equal((Septembrie, 3), (incadrari[1].ValabilDeLa, incadrari[1].GradatieId));
            Assert.Equal(incadrari[0].GradId, incadrari[1].GradId);           // gradul nu se atinge la o funcție de execuție
            Assert.Equal(incadrari[0].SalariuMartie2018, incadrari[1].SalariuMartie2018);
            Assert.Equal(6500, contract.SalariiTarifare.Single(s => s.ValabilDeLa == Septembrie).Valoare);

            var celalalt = db.Contracte.Include(x => x.Incadrari).Include(x => x.SalariiTarifare).Single(x => x.Marca == ramane);
            Assert.Single(celalalt.Incadrari);
            Assert.Equal(6000, Assert.Single(celalalt.SalariiTarifare).Valoare);
        }
    }

    [Fact]
    public async Task Verificarea_calculul_si_statul_de_plata()
    {
        var (c, n) = await Spital("calcul");
        long bun = await Angajeaza(c, n, "1950601400101", "BUN", 6000);
        long faraCard = await Angajeaza(c, n, "1960712400126", "FARACARD", 6000, card: null);
        long subMinim = await Angajeaza(c, n, "2970823400136", "SUBMINIM", 3000);
        await Citeste<LunaAngajat>(await c.PostAsJsonAsync($"/api/spital/angajati/{bun}/prime", new PrimaDate(Prima, new(2026, 9, 20), 500), OptiuniJson, Ct));
        long[] ai = [bun, faraCard, subMinim];

        // Verificarea: problemele se văd înainte de calcul și nu se scrie nimic.
        var v = await Citeste<VerificareLuna>(await c.GetAsync("/api/spital/luna/verificare", Ct));
        Assert.Equal(Septembrie, v.Luna);
        Assert.Contains(v.Probleme, p => p.Marca == faraCard && p.Tip == ServiciuCalcul.TipFaraCont && !p.Grava && p.Nume == "FARACARD Test");
        var sub = Assert.Single(v.Probleme, p => p.Marca == subMinim && p.Tip == CalculLuna.Tipuri.SalariuSubMinim);
        Assert.Contains("(3000)", sub.Mesaj);
        Assert.DoesNotContain(v.Probleme, p => p.Marca == bun);
        Assert.Equal(0, v.ProblemeGrave);
        await using (var db = await Baza("calcul"))
        {
            Assert.False(await db.Rezultate.AnyAsync(r => db.Contracte.Any(x => x.Id == r.ContractId && ai.Contains(x.Marca)), Ct));
        }

        // Calculul păstrează rezultatele și problemele lunii.
        var calcul = await Citeste<CalculLunaDto>(await c.PostAsync("/api/spital/luna/calcul", null, Ct));
        Assert.Equal(Septembrie, calcul.Luna);
        Assert.True(calcul.Calculati >= 3);
        Assert.Equal(0, calcul.Necalculati);

        var stat = await Citeste<StatDePlata>(await c.GetAsync("/api/spital/luna/stat-de-plata", Ct));
        Assert.Equal(calcul.DataCalcul, stat.DataCalcul);
        var randuri = stat.Grupe.SelectMany(g => g.Randuri).ToList();
        var r = randuri.Single(x => x.Marca == bun);
        Assert.Equal(("BUN Test", "Infirmier", 6000m, 500m), (r.Nume, r.Functie, r.SalariuTarifar, r.Prime));
        // Din 2018 vechimea e în gradație (sporul separat e 0); restul venitului brut e norma de hrană din șablon.
        Assert.Equal((0m, 347m, 6000m + 500m + 347m), (r.SporVechime, r.AlteVenituri, r.VenitBrut));
        Assert.Equal(Card, (await Json(await c.GetAsync($"/api/spital/angajati/{bun}", Ct))).GetProperty("contract").GetProperty("contBancar").GetString());
        Assert.Equal(r.DePlata, r.Card);
        var fara = randuri.Single(x => x.Marca == faraCard);
        Assert.Equal((0m, fara.DePlata), (fara.Card, fara.RestPlata));
        Assert.Contains(stat.Probleme, p => p.Marca == faraCard && p.Tip == ServiciuCalcul.TipFaraCont);

        // Coloanele de venit adunate dau venitul brut; totalurile sunt sumele rândurilor.
        foreach (var x in randuri)
        {
            Assert.Equal(x.VenitBrut, x.SalariuBaza + x.SporVechime + x.Sporuri + x.OreSuplimentare + x.Garzi + x.IndemnizatieConcediu
                + x.ConcediiMedicale + x.Prime + x.AlteVenituri);
            Assert.Equal(x.DePlata, x.Card + x.RestPlata);
        }
        var interne = Assert.Single(stat.Grupe, g => g.LocMunca == "Secția Interne");
        Assert.Equal(interne.Randuri.Sum(x => x.VenitBrut), interne.Total.VenitBrut);
        Assert.Equal(randuri.Sum(x => x.VenitBrut), stat.Total.VenitBrut);
        Assert.Equal(randuri.Sum(x => x.DePlata), stat.Total.DePlata);
        Assert.Equal(calcul.TotalVenitBrut, stat.Total.VenitBrut);
        Assert.Equal(calcul.TotalDePlata, stat.Total.DePlata);

        // Un calcul nou înlocuiește rezultatele (o singură dată fiecare angajat) și ține cont de datele schimbate.
        await Citeste<LunaAngajat>(await c.PostAsJsonAsync($"/api/spital/angajati/{bun}/prime", new PrimaDate(Prima, new(2026, 9, 21), 300), OptiuniJson, Ct));
        var calcul2 = await Citeste<CalculLunaDto>(await c.PostAsync("/api/spital/luna/calcul", null, Ct));
        var stat2 = await Citeste<StatDePlata>(await c.GetAsync("/api/spital/luna/stat-de-plata?luna=2026-09-01", Ct));
        var randuri2 = stat2.Grupe.SelectMany(g => g.Randuri).ToList();
        Assert.Equal(randuri.Count, randuri2.Count);
        Assert.Equal(800, randuri2.Single(x => x.Marca == bun).Prime);
        Assert.Equal(calcul2.Calculati, randuri2.Count);

        await using (var db = await Baza("calcul"))
        {
            var jurnal = await db.Jurnal.Where(j => j.Tabel == "rezultate_luna").OrderByDescending(j => j.Id).FirstAsync(Ct);
            Assert.StartsWith("Calcul luna 09.2026:", jurnal.Operatie);
            Assert.Equal(randuri2.Count, await db.Rezultate.CountAsync(x => x.Luna == Septembrie, Ct));
        }
    }

    [Fact]
    public async Task Angajatul_fara_salariu_nu_se_calculeaza_dar_ceilalti_da()
    {
        var (c, n) = await Spital("calculgol");
        long fara = await Angajeaza(c, n, "1981104400148", "FARASALARIU", 6000);
        long bun = await Angajeaza(c, n, "2990315400150", "CUSALARIU", 6000);
        await using (var db = await Baza("calculgol"))
        {
            // Ca o fișă incompletă venită dintr-un import: nicio perioadă de salariu.
            var contract = await db.Contracte.Include(x => x.SalariiTarifare).SingleAsync(x => x.Marca == fara, Ct);
            db.RemoveRange(contract.SalariiTarifare);
            await db.SaveChangesAsync(Ct);
        }

        var v = await Citeste<VerificareLuna>(await c.GetAsync("/api/spital/luna/verificare", Ct));
        var p = Assert.Single(v.Probleme, x => x.Marca == fara && x.Grava);
        Assert.Contains($"Marca {fara} nu are salariu tarifar în 09.2026", p.Mesaj);
        Assert.Equal(1, v.ProblemeGrave);

        var calcul = await Citeste<CalculLunaDto>(await c.PostAsync("/api/spital/luna/calcul", null, Ct));
        Assert.Equal((1, 1), (calcul.Calculati, calcul.Necalculati));
        var stat = await Citeste<StatDePlata>(await c.GetAsync("/api/spital/luna/stat-de-plata", Ct));
        Assert.Equal([bun], stat.Grupe.SelectMany(g => g.Randuri).Select(x => x.Marca));
        Assert.Contains(stat.Probleme, x => x.Marca == fara && x.Grava);
    }

    [Fact]
    public async Task Garzile_se_calculeaza_la_salariul_din_martie_2018()
    {
        var (c, n) = await Spital("calculgarzi");
        // Salariul de acum 6000, cel din martie 2018 4224. Garda de 16 ore în zi lucrătoare (100%), cu baza din
        // șablon: 4224 / (22 zile × 8 ore) = 24 lei pe oră × 16 = 384 (la salariul de acum ar fi fost 545).
        long cu = await Angajeaza(c, n, "1870305400134", "MARTIE", 6000, martie2018: 4224);
        // Fără salariul din martie 2018: angajatul nu se calculează (garda ar ieși 0) și apare o problemă gravă, care spune ce
        // lipsește și oprește închiderea lunii (auditul, C3: luna se închidea, iar D112 rămânea blocată).
        long fara = await Angajeaza(c, n, "2870411400126", "FARAMARTIE", 6000, martie2018: 0);
        const long gardaZiLucratoare = 1; // din șablon
        foreach (long marca in new[] { cu, fara })
        {
            await Citeste<LunaAngajat>(await c.PostAsJsonAsync($"/api/spital/angajati/{marca}/garzi",
                new GardaDate(gardaZiLucratoare, new(2026, 9, 10), 16), OptiuniJson, Ct));
        }
        Assert.Equal(4224m, (await Citeste<FisaAngajat>(await c.GetAsync($"/api/spital/angajati/{cu}", Ct))).Incadrari.Single().SalariuMartie2018);

        var calcul = await Citeste<CalculLunaDto>(await c.PostAsync("/api/spital/luna/calcul", null, Ct));
        Assert.Equal(1, calcul.Necalculati);
        var stat = await Citeste<StatDePlata>(await c.GetAsync("/api/spital/luna/stat-de-plata", Ct));
        var randuri = stat.Grupe.SelectMany(g => g.Randuri).ToDictionary(r => r.Marca);
        Assert.Equal(384m, randuri[cu].Garzi);
        Assert.DoesNotContain(fara, randuri.Keys);
        var p = Assert.Single(stat.Probleme, x => x.Tip == CalculLuna.Tipuri.BazaLipsa);
        Assert.Equal(fara, p.Marca);
        Assert.True(p.Grava);
        Assert.Contains("salariul tarifar din martie 2018", p.Mesaj);
        var inchidere = await Citeste<VerificareInchidere>(await c.GetAsync("/api/spital/luna/inchidere", Ct));
        Assert.False(inchidere.SePoateInchide);
        Assert.Contains(inchidere.Probleme, m => m.StartsWith($"Marca {fara}:", StringComparison.Ordinal) && m.Contains("martie 2018"));
    }

    [Fact]
    public async Task Luna_inchisa_sau_nepornita_nu_se_calculeaza()
    {
        var (c, n) = await Spital("calculinchis");
        await Angajeaza(c, n, "1700405400070", "INCHIS", 6000);
        await Citeste<CalculLunaDto>(await c.PostAsync("/api/spital/luna/calcul", null, Ct));
        await using (var db = await Baza("calculinchis"))
        {
            var luna = await db.Luni.SingleAsync(x => x.Luna == Septembrie, Ct);
            luna.Inchisa = true;
            await db.SaveChangesAsync(Ct);
        }

        Assert.Contains("e închisă", await Detaliu(await c.PostAsync("/api/spital/luna/calcul?luna=2026-09-01", null, Ct)));
        Assert.Contains("10.2026 nu e pornită", await Detaliu(await c.PostAsync("/api/spital/luna/calcul", null, Ct)));
        Assert.Contains("nu e pornită", await Detaliu(await c.GetAsync("/api/spital/luna/verificare?luna=2026-11-01", Ct)));
        // Statul unei luni închise rămâne de citit.
        var stat = await Citeste<StatDePlata>(await c.GetAsync("/api/spital/luna/stat-de-plata?luna=2026-09-01", Ct));
        Assert.Single(stat.Grupe.SelectMany(g => g.Randuri));
    }

    /// <summary>
    /// Auditul, D11: fluturașul unei luni aduse din programul vechi (doar sumele din istoric.dbf, sub numele vechi, fără
    /// rezultatul complet al calculului) dădea „eroare de program”. Acum se face din sumele statului de plată, iar totalul de
    /// plată, care lipsește din istoric, e cardul plus restul de plată. Sumele sunt inventate.
    /// </summary>
    [Fact]
    public async Task Fluturasul_unei_luni_din_programul_vechi()
    {
        var (c, n) = await Spital("lunavechi");
        long marca = await Angajeaza(c, n, "1750810400094", "VECHI", 6000);
        var august = Septembrie.AddMonths(-1);
        await using (var db = await Baza("lunavechi"))
        {
            long contract = await db.Contracte.Where(x => x.Marca == marca).Select(x => x.Id).SingleAsync(Ct);
            // Brut 8.000 = 6.000 bază + 900 vechime + 300 noapte + 200 concediu medical + 100 prime + 500 altele (hrana).
            // Plată: 5.200 net − 520 impozit − 180 rețineri = 4.500 = 4.400 card + 100 numerar.
            var sume = new SortedDictionary<string, decimal>(StringComparer.Ordinal)
            {
                ["SALTARIFAR"] = 6000, ["SPORVEC"] = 900, ["SPVPROC"] = 15, ["SUMANOAPTE"] = 300, ["CMSOC"] = 200, ["PRIME"] = 100,
            };
            db.Rezultate.Add(new Salarii.Domeniu.RezultatLunaContract
            {
                ContractId = contract, Luna = august, SalariuBaza = 6000, ZileLucrate = 20, VenitBrut = 8000, Cas = 2000, Cass = 800,
                VenitNet = 5200, Impozit = 520, TotalRetineri = 180, SumaCard = 4400, RestPlata = 100,
                RezultatComplet = System.Text.Json.JsonSerializer.Serialize(new { Sursa = "istoric.dbf", Sume = sume }),
                VersiuneMotor = "program vechi (FoxPro)",
            });
            await db.SaveChangesAsync(Ct);
        }

        Assert.Contains(august, await Citeste<List<DateOnly>>(await c.GetAsync($"/api/spital/luna/fluturasi/luni?marca={marca}", Ct)));
        var f = Assert.Single(await Citeste<List<Salarii.Servicii.Documente.FluturasSalariu>>(
            await c.GetAsync($"/api/spital/luna/fluturasi/date?luna=2026-08-01&marca={marca}", Ct)));
        Assert.Equal(
            [("Salariul de bază", 6000m), ("Sporul de vechime", 900m), ("Ore suplimentare, de noapte și dublu", 300m), ("Concedii medicale", 200m),
             ("Prime, premii și diferențe", 100m), ("Alte sume", 500m)],
            f.Venituri.Select(x => (x.Denumire, x.Suma!.Value)));
        Assert.Equal((8000m, 6000m, 4500m, 4400m, 100m), (f.VenitBrut, f.SalariuIncadrare, f.DePlata, f.Card, f.Numerar));
        Assert.Equal([("CAS (pensie)", 2000m), ("CASS (sănătate)", 800m), ("Impozitul pe venit", 520m), ("Rețineri", 180m)],
            f.Retineri.Select(x => (x.Denumire, x.Suma!.Value)));
        var pdf = await c.GetAsync($"/api/spital/luna/fluturasi?luna=2026-08-01&marca={marca}", Ct);
        Assert.Equal(HttpStatusCode.OK, pdf.StatusCode);
        Assert.Equal("application/pdf", pdf.Content.Headers.ContentType?.MediaType);

        // Statul de plată al lunii are aceleași sume (înainte, totalul de plată era 0 și totul în „alte venituri”).
        var rand = Assert.Single((await Citeste<StatDePlata>(await c.GetAsync("/api/spital/luna/stat-de-plata?luna=2026-08-01", Ct)))
            .Grupe.SelectMany(g => g.Randuri));
        Assert.Equal((900m, 300m, 200m, 100m, 500m, 4500m), (rand.SporVechime, rand.OreSuplimentare, rand.ConcediiMedicale, rand.Prime,
            rand.AlteVenituri, rand.DePlata));
    }

    [Fact]
    public async Task Consultarea_vede_statul_dar_nu_calculeaza()
    {
        await Spital("calcul");
        await using (var scope = Mediu.Scope())
        {
            var spitale = scope.ServiceProvider.GetRequiredService<ServiciuSpitale>();
            var conturi = scope.ServiceProvider.GetRequiredService<UserManager<Utilizator>>();
            if (await conturi.FindByEmailAsync("consultare@calcul.test.ro") is null)
            {
                await conturi.CreeazaContAsync("consultare@calcul.test.ro", "Consultare", Mediu.ParolaTest, Roluri.Consultare, spitale.Gaseste("calcul"));
            }
        }
        var consultare = await Logat("consultare@calcul.test.ro");
        Assert.Equal(HttpStatusCode.OK, (await consultare.GetAsync("/api/spital/luna/verificare", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await consultare.GetAsync("/api/spital/luna/stat-de-plata", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await consultare.PostAsync("/api/spital/luna/calcul", null, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await consultare.GetAsync("/api/spital/luna/inchidere", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await consultare.PostAsync("/api/spital/luna/inchidere", null, Ct)).StatusCode);
    }
}
