using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Salarii.Catalog;
using Salarii.Date;
using Salarii.Domeniu;
using Salarii.Servicii;
using Salarii.Servicii.Contabilitate;

namespace Salarii.Teste.MultiSpital;

/// <summary>
/// Închiderea lunii prin API: ce o oprește (o lună cu probleme nu se închide niciodată), vechimea după închidere și luna
/// următoare. CNP-urile și numerele de card sunt inventate.
/// </summary>
[Collection(ColectieMultiSpital.Nume)]
public sealed class ApiInchidereTeste(MediuMultiSpital m) : TesteApi(m)
{
    private static readonly DateOnly Septembrie = new(2026, 9, 1);
    private static readonly DateOnly Octombrie = new(2026, 10, 1);
    private const string Card = "4000123412347777";

    private sealed record Nom(long Functie, long Loc, long Regim8, long Banca);

    private async Task<(HttpClient Client, Nom Nom)> Spital(string cod)
    {
        Mediu.SariDacaLipseste();
        string email = $"salarizare@{cod}.test.ro";
        await using (var scope = Mediu.Scope())
        {
            var spitale = scope.ServiceProvider.GetRequiredService<ServiciuSpitale>();
            var conturi = scope.ServiceProvider.GetRequiredService<UserManager<Utilizator>>();
            var spital = spitale.Creeaza(new SpitalNou(cod, $"Spitalul {cod}"));
            spitale.AplicaSablonNational(spital, "test");
            await conturi.CreeazaContAsync(email, "Salarizare", Mediu.ParolaTest, Roluri.Salarizare, spital);
        }
        var c = await Logat(email);
        const string n = "/api/spital/nomenclatoare";
        var toate = await Json(await c.GetAsync(n, Ct));
        var nom = new Nom(
            (await Citeste<FunctieDto>(await c.PostAsJsonAsync($"{n}/functii", new FunctieDate("Infirmier", false, false), OptiuniJson, Ct))).Id,
            (await Citeste<LocMuncaDto>(await c.PostAsJsonAsync($"{n}/locuri-munca", new LocMuncaDate("Secția Interne"), OptiuniJson, Ct))).Id,
            toate.GetProperty("regimuriLucru").EnumerateArray().First(r => r.GetProperty("denumire").GetString()!.EndsWith("8 ore", StringComparison.Ordinal)).GetProperty("id").GetInt64(),
            (await Citeste<BancaDto>(await c.PostAsJsonAsync($"{n}/banci", new BancaDate("Banca de test"), OptiuniJson, Ct))).Id);
        await Citeste<StareLuni>(await c.PostAsJsonAsync("/api/spital/luna/pornire", new { luna = "2026-09-01" }, Ct));
        await CompleteazaDateDeclaratii(c);
        return (c, nom);
    }

    private static async Task<long> Angajeaza(HttpClient c, Nom n, string cnp, string nume, VechimeDate vechime, DateOnly? angajare = null,
        decimal salariu = 6000) =>
        (await Citeste<FisaAngajat>(await c.PostAsJsonAsync("/api/spital/angajati", new DateAngajare
        {
            Persoana = new DatePersonale { Cnp = cnp, Nume = nume, Prenume = "Test" },
            DataAngajare = angajare ?? new(2026, 1, 15),
            Contract = new DateContract { ContBancar = Card, BancaId = n.Banca },
            Incadrare = new DateIncadrare { FunctieId = n.Functie, LocMuncaId = n.Loc, RegimLucruId = n.Regim8, SalariuTarifar = salariu, SalariuMartie2018 = salariu },
            Vechime = vechime,
        }, OptiuniJson, Ct))).Marca;

    private async Task<SalariiDbContext> Baza(string cod)
    {
        var scope = Mediu.Scope();
        var spitale = scope.ServiceProvider.GetRequiredService<ServiciuSpitale>();
        return spitale.DeschideBaza(spitale.Gaseste(cod), "test");
    }

    private static async Task<string[]> MesajeLuna(HttpResponseMessage r)
    {
        var p = await Probleme(r);
        return p["luna"];
    }

    [Fact]
    public async Task Inchiderea_actualizeaza_vechimea_si_deschide_luna_urmatoare()
    {
        var (c, n) = await Spital("inchidere");
        var toate = await Json(await c.GetAsync("/api/spital/nomenclatoare", Ct));
        long faraPlata = toate.GetProperty("tipuriConcediu").EnumerateArray().Single(x => x.GetProperty("denumire").GetString() == "Concediu fără plată").GetProperty("id").GetInt64();
        long garda = toate.GetProperty("tipuriGarda").EnumerateArray().First().GetProperty("id").GetInt64();

        long x = await Angajeaza(c, n, "1760203400317", "INTREG", new VechimeDate(4, 11, 20, Septembrie));
        long y = await Angajeaza(c, n, "2870312400328", "SUSPENDAT", new VechimeDate(2, 0, 0, Septembrie));
        long z = await Angajeaza(c, n, "1980415400330", "NOU", new VechimeDate(0, 0, 0, new(2026, 9, 11)), angajare: new(2026, 9, 11));
        await Citeste<LunaAngajat>(await c.PostAsJsonAsync($"/api/spital/angajati/{y}/concedii", new ConcediuDate(faraPlata, new(2026, 9, 7), new(2026, 9, 11)), OptiuniJson, Ct));
        await Citeste<LunaAngajat>(await c.PostAsJsonAsync($"/api/spital/angajati/{y}/garzi", new GardaDate(garda, new(2026, 9, 17), 10), OptiuniJson, Ct));
        // Sporul suplimentar trece în luna următoare; premiile țin doar de septembrie.
        await Citeste<LunaAngajat>(await c.PutAsJsonAsync($"/api/spital/angajati/{x}/sume-luna",
            new SumeLunaDate(Septembrie, 100, 0, 0, 5, 30, 0, 0, 0, 0, 0, 0, false, 0), OptiuniJson, Ct));

        // Necalculată: nu se închide.
        var v = await Citeste<VerificareInchidere>(await c.GetAsync("/api/spital/luna/inchidere", Ct));
        Assert.Equal((Septembrie, Octombrie, false), (v.Luna, v.LunaUrmatoare, v.SePoateInchide));
        Assert.Contains("nu a fost calculată", Assert.Single(v.Probleme));
        Assert.Contains(await MesajeLuna(await c.PostAsync("/api/spital/luna/inchidere", null, Ct)), m => m.Contains("nu se poate închide cât are probleme"));

        // Calculată, apoi schimbată: se cere un calcul nou.
        await Citeste<CalculLunaDto>(await c.PostAsync("/api/spital/luna/calcul", null, Ct));
        v = await Citeste<VerificareInchidere>(await c.GetAsync("/api/spital/luna/inchidere", Ct));
        Assert.True(v.SePoateInchide);
        Assert.Empty(v.Probleme);
        await Citeste<LunaAngajat>(await c.PostAsJsonAsync($"/api/spital/angajati/{x}/prime", new PrimaDate(1, new(2026, 9, 20), 100), OptiuniJson, Ct));
        v = await Citeste<VerificareInchidere>(await c.GetAsync("/api/spital/luna/inchidere", Ct));
        Assert.Contains("Datele s-au schimbat după ultimul calcul (o modificare", Assert.Single(v.Probleme));
        Assert.False(v.SePoateInchide);

        await Citeste<CalculLunaDto>(await c.PostAsync("/api/spital/luna/calcul", null, Ct));
        var inchidere = await Citeste<InchidereLunaDto>(await c.PostAsync("/api/spital/luna/inchidere", null, Ct));
        Assert.Equal((Septembrie, Octombrie, 3), (inchidere.LunaInchisa, inchidere.LunaNoua, inchidere.Contracte));
        Assert.Equal((Octombrie, true, (DateOnly?)Septembrie), (inchidere.Stare.LunaDeLucru, inchidere.Stare.Pornita, inchidere.Stare.UltimaLunaInchisa));

        // Vechimea după septembrie (30 de zile):
        // INTREG: 4 ani 11 luni 20 zile + 30 zile = 50 zile → o lună și 20 de zile → 12 luni → 5 ani 0 luni 20 zile.
        // SUSPENDAT: 30 − 5 zile fără plată = 25 de zile; 10 ore de gardă la 8 ore pe zi = 1 zi și 2 ore → 26 zile, 2 ore.
        // NOU: angajat pe 11.09, deci 10 zile dinainte nu se socotesc → 20 de zile.
        async Task<VechimeDate> Vechime(long marca) => (await Citeste<FisaAngajat>(await c.GetAsync($"/api/spital/angajati/{marca}", Ct))).Vechime;
        Assert.Equal(new VechimeDate(5, 0, 20, Octombrie), await Vechime(x));
        Assert.Equal(new VechimeDate(2, 0, 26, Octombrie), await Vechime(y));
        Assert.Equal(new VechimeDate(0, 0, 20, Octombrie), await Vechime(z));
        await using (var db = await Baza("inchidere"))
        {
            Assert.Equal(2m, (await db.Contracte.SingleAsync(k => k.Marca == y, Ct)).VechimeOre);
            var oct = await db.ValoriLuna.Where(r => r.Luna == Octombrie).Join(db.Contracte, r => r.ContractId, k => k.Id, (r, k) => new { k.Marca, r.VechimeAni, r.VechimeLuni, r.Activ })
                .ToDictionaryAsync(r => r.Marca, Ct);
            Assert.Equal((5, 0, true), (oct[x].VechimeAni, oct[x].VechimeLuni, oct[x].Activ));
            Assert.Equal(3, oct.Count);
            var sep = await db.Luni.SingleAsync(l => l.Luna == Septembrie, Ct);
            Assert.True(sep.Inchisa);
            Assert.NotNull(sep.DataInchiderii);
            var jurnal = await db.Jurnal.OrderByDescending(j => j.Id).FirstAsync(Ct);
            Assert.Equal("Închidere luna 09.2026: vechimea actualizată la 3 contracte, deschisă luna 10.2026", jurnal.Operatie);
        }

        // Septembrie nu se mai modifică și nu se mai calculează, dar statul se citește.
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsJsonAsync($"/api/spital/angajati/{x}/prime", new PrimaDate(1, new(2026, 9, 21), 100), OptiuniJson, Ct)).StatusCode);
        Assert.Contains("e închisă", await Detaliu(await c.PostAsync("/api/spital/luna/calcul?luna=2026-09-01", null, Ct)));
        var stat = await Citeste<StatDePlata>(await c.GetAsync("/api/spital/luna/stat-de-plata?luna=2026-09-01", Ct));
        Assert.Equal(3, stat.Grupe.SelectMany(g => g.Randuri).Count());

        var sumeOctombrie = (await Citeste<LunaAngajat>(await c.GetAsync($"/api/spital/angajati/{x}/luna", Ct))).Sume!;
        Assert.Equal((0m, 5m, 30m), (sumeOctombrie.Premii, sumeOctombrie.ProcentSporSuplimentar, sumeOctombrie.SporSuplimentarFix));
        // INTREG are în octombrie 5 ani și 0 luni: intră în tranșa 5–10 ani (gradația 2).
        var vechime = (await Citeste<ListaLunaraDto>(await c.GetAsync("/api/spital/luna/liste/vechime", Ct))).Lista;
        var trecere = Assert.Single(Assert.Single(vechime.Grupe).Randuri).Valori.Select(v => ((System.Text.Json.JsonElement)v!).ToString()).ToList();
        Assert.Equal([x.ToString(System.Globalization.CultureInfo.InvariantCulture), "5 ani", "Gradația 1", "Gradația 2"], [trecere[0], trecere[4], trecere[5], trecere[6]]);

        // Octombrie e luna de lucru: se introduc date și se calculează; închiderea ei cere întâi calculul.
        await Citeste<LunaAngajat>(await c.PostAsJsonAsync($"/api/spital/angajati/{x}/prime", new PrimaDate(1, new(2026, 10, 20), 100), OptiuniJson, Ct));
        Assert.Contains("nu a fost calculată", Assert.Single((await Citeste<VerificareInchidere>(await c.GetAsync("/api/spital/luna/inchidere", Ct))).Probleme));
        var calcul = await Citeste<CalculLunaDto>(await c.PostAsync("/api/spital/luna/calcul", null, Ct));
        Assert.Equal((Octombrie, 3, 0), (calcul.Luna, calcul.Calculati, calcul.Necalculati));
    }

    /// <summary>
    /// Auditul, C2: D112 a unei luni închise se face din datele lunii. O modificare obișnuită în fișă după închidere (copilul
    /// scos din întreținere, pensionar, altă casă de sănătate, altă sursă de finanțare) nu mai schimbă declarația și nici nu
    /// o mai blochează; luna de lucru folosește datele noi.
    /// </summary>
    [Fact]
    public async Task Dupa_inchidere_o_modificare_in_fisa_nu_schimba_D112_lunii_inchise()
    {
        var (c, n) = await Spital("inchidere_c2");
        var fisa = await Citeste<FisaAngajat>(await c.PostAsJsonAsync("/api/spital/angajati", new DateAngajare
        {
            Persoana = new DatePersonale
            {
                Cnp = "1880712400134", Nume = "PARINTE", Prenume = "Test",
                PersoaneIntretinere = [new("PARINTE", "Copil", "5150312400121", RudaIntretinere.Copil)],
            },
            DataAngajare = new(2026, 1, 15),
            Contract = new DateContract { ContBancar = Card, BancaId = n.Banca, SursaFinantare = "CAS" },
            Incadrare = new DateIncadrare { FunctieId = n.Functie, LocMuncaId = n.Loc, RegimLucruId = n.Regim8, SalariuTarifar = 4500, SalariuMartie2018 = 4500 },
            Vechime = new VechimeDate(4, 0, 0, Septembrie),
        }, OptiuniJson, Ct));
        await Citeste<CalculLunaDto>(await c.PostAsync("/api/spital/luna/calcul", null, Ct));
        var inainte = await Citeste<D112Dto>(await c.GetAsync("/api/spital/declaratii/d112?luna=2026-09-01", Ct));
        // Datele spitalului pentru declarații nu sunt completate în acest test; altfel declarația e fără greșeli.
        Assert.Empty(inainte.Probleme.Where(x => x.Tip != Salarii.Calcul.D112.VerificareD112.TipIdentitate).Select(x => x.Mesaj));
        string recapInainte = await (await c.GetAsync("/api/spital/luna/recapitulatie?luna=2026-09-01", Ct)).Content.ReadAsStringAsync(Ct);
        await Citeste<InchidereLunaDto>(await c.PostAsync("/api/spital/luna/inchidere", null, Ct));

        // În octombrie: copilul nu mai e în întreținere, omul a devenit pensionar, are altă casă și altă sursă de finanțare.
        var p = fisa.Persoana;
        await Citeste<JsonElement>(await c.PutAsJsonAsync($"/api/spital/persoane/{p.Id}", new DatePersonale
        {
            Cnp = p.Cnp, Nume = p.Nume, Prenume = p.Prenume, Pensionar = true,
            PersoaneIntretinere = [new("PARINTE", "Copil", "5150312400121", RudaIntretinere.Copil, InIntretinere: false)],
        }, OptiuniJson, Ct));
        await Citeste<JsonElement>(await c.PutAsJsonAsync($"/api/spital/angajati/{fisa.Marca}/contract", new DateContract
        {
            ContBancar = Card, BancaId = n.Banca, SursaFinantare = "VENITURI PROPRII", CasaAsigurari = "_B",
        }, OptiuniJson, Ct));

        var dupa = await Citeste<D112Dto>(await c.GetAsync("/api/spital/declaratii/d112?luna=2026-09-01", Ct));
        Assert.Empty(dupa.Probleme.Where(x => x.Tip != Salarii.Calcul.D112.VerificareD112.TipIdentitate).Select(x => x.Mesaj));
        Assert.Equal(inainte.TotalPlata, dupa.TotalPlata);
        Assert.Equal(inainte.Obligatii.Select(o => (o.Cod, o.Datorat)), dupa.Obligatii.Select(o => (o.Cod, o.Datorat)));
        Assert.Equal(recapInainte, await (await c.GetAsync("/api/spital/luna/recapitulatie?luna=2026-09-01", Ct)).Content.ReadAsStringAsync(Ct));

        await using (var db = await Baza("inchidere_c2"))
        {
            var contract = db.Contracte.Single(x => x.Marca == fisa.Marca);
            var pastrate = db.ValoriLuna.Single(v => v.ContractId == contract.Id && v.Luna == Septembrie).DateLaInchidere;
            Assert.NotNull(pastrate);
            Assert.Equal((1, false, "CAS"), (pastrate.PersoaneIntretinere, pastrate.Pensionar, pastrate.SursaFinantare));
            Assert.Null(db.ValoriLuna.Single(v => v.ContractId == contract.Id && v.Luna == Octombrie).DateLaInchidere);
        }

        // Luna de lucru ia datele de acum: fără deducerea pentru copil, deci impozitul crește.
        var octombrie = await Citeste<CalculLunaDto>(await c.PostAsync("/api/spital/luna/calcul", null, Ct));
        Assert.Equal(1, octombrie.Calculati);
        var d112Octombrie = await Citeste<D112Dto>(await c.GetAsync("/api/spital/declaratii/d112?luna=2026-10-01", Ct));
        Assert.True(Impozit(d112Octombrie) > Impozit(inainte), $"{Impozit(d112Octombrie)} față de {Impozit(inainte)}");

        static decimal Impozit(D112Dto d) => d.Obligatii.Where(o => o.Cod == "602").Sum(o => o.Datorat);
    }

    /// <summary>
    /// Auditul, D7 și D12: nota contabilă și D100 ale unei luni închise rămân cele de la închidere. Un rând al notei schimbat
    /// după închidere contează din luna de lucru; vărsământul pentru persoanele cu handicap e cel socotit la închidere.
    /// </summary>
    [Fact]
    public async Task Dupa_inchidere_nota_si_D100_lunii_inchise_raman_cele_de_la_inchidere()
    {
        const string cod = "inchidere_d12";
        var (c, n) = await Spital(cod);
        await Angajeaza(c, n, "1770305400121", "CONTABIL", new VechimeDate(4, 0, 0, Septembrie));
        await Citeste<CalculLunaDto>(await c.PostAsync("/api/spital/luna/calcul", null, Ct));
        const string salariiDeBaza = "Personal – salarii de bază";
        static LinieNota Linie(NotaContabilaDto d) => d.Nota.Total.Linii.Single(l => l.Explicatie == salariiDeBaza);
        var inainte = await Citeste<NotaContabilaDto>(await c.GetAsync("/api/spital/luna/nota-contabila?luna=2026-09-01", Ct));
        Assert.Null(inainte.RanduriDeLaInchidere);
        Assert.Equal("641.00.00", Linie(inainte).ContDebit);
        var d100Inainte = await Citeste<D100Dto>(await c.GetAsync("/api/spital/declaratii/d100?luna=2026-09-01", Ct));
        await Citeste<InchidereLunaDto>(await c.PostAsync("/api/spital/luna/inchidere", null, Ct));

        // În octombrie contabilul trece salariile de bază pe alt cont.
        var def = await Citeste<DefinitieNotaDto>(await c.GetAsync("/api/spital/nota-contabila/randuri", Ct));
        var rand = def.Randuri.Single(r => r.Explicatie == salariiDeBaza);
        await Citeste<RandNotaDto>(await c.PutAsJsonAsync($"/api/spital/nota-contabila/randuri/{rand.Id}",
            new RandNotaDate(rand.Explicatie, "641.01", rand.ContCredit, rand.ArticolBugetar, rand.Sume), OptiuniJson, Ct));

        // Septembrie, închisă, are nota de la închidere: același cont, aceleași sume.
        var dupa = await Citeste<NotaContabilaDto>(await c.GetAsync("/api/spital/luna/nota-contabila?luna=2026-09-01", Ct));
        Assert.NotNull(dupa.RanduriDeLaInchidere);
        Assert.Equal(inainte.Nota.Total.Linii, dupa.Nota.Total.Linii);
        // Octombrie, luna de lucru, are rândul nou.
        await Citeste<CalculLunaDto>(await c.PostAsync("/api/spital/luna/calcul", null, Ct));
        var octombrie = await Citeste<NotaContabilaDto>(await c.GetAsync("/api/spital/luna/nota-contabila?luna=2026-10-01", Ct));
        Assert.Null(octombrie.RanduriDeLaInchidere);
        Assert.Equal("641.01", Linie(octombrie).ContDebit);

        // Vărsământul păstrat la închidere e cel din D100 de atunci (un singur angajat: sub prag, 0 lei). Ca să se vadă că
        // D100 a lunii închise îl folosește pe el, nu îl reface, suma păstrată se schimbă aici direct în bază.
        await using (var db = await Baza(cod))
        {
            var luna = db.Luni.Single(l => l.Luna == Septembrie);
            Assert.NotNull(luna.RanduriNotaLaInchidere);
            var fond = System.Text.Json.Nodes.JsonNode.Parse(luna.FondHandicapLaInchidere!)!;
            Assert.Equal(d100Inainte.Fond!.Suma, fond["Suma"]!.GetValue<decimal>());
            fond["Suma"] = 4325m;
            luna.FondHandicapLaInchidere = fond.ToJsonString();
            await db.SaveChangesAsync(Ct);
        }
        var d100 = await Citeste<D100Dto>(await c.GetAsync("/api/spital/declaratii/d100?luna=2026-09-01", Ct));
        Assert.Equal(4325m, d100.Fond!.Suma);
    }

    [Fact]
    public async Task Cu_probleme_luna_nu_se_inchide()
    {
        var (c, n) = await Spital("inchidereprob");
        long fara = await Angajeaza(c, n, "2790520400341", "FARASALARIU", new VechimeDate(1, 0, 0, Septembrie));
        long mic = await Angajeaza(c, n, "1810625400356", "SUBMINIM", new VechimeDate(1, 0, 0, Septembrie), salariu: 1000);
        long bun = await Angajeaza(c, n, "1920714400364", "BUN", new VechimeDate(1, 0, 0, Septembrie));
        await using (var db = await Baza("inchidereprob"))
        {
            var contract = await db.Contracte.Include(k => k.SalariiTarifare).SingleAsync(k => k.Marca == fara, Ct);
            db.RemoveRange(contract.SalariiTarifare);
            await db.SaveChangesAsync(Ct);
        }
        await Citeste<CalculLunaDto>(await c.PostAsync("/api/spital/luna/calcul", null, Ct));

        // Angajatul necalculat și salariul sub minim opresc închiderea, chiar dacă utilizatorul ar vrea să confirme.
        var v = await Citeste<VerificareInchidere>(await c.GetAsync("/api/spital/luna/inchidere", Ct));
        Assert.False(v.SePoateInchide);
        Assert.Collection(v.Probleme,
            p => Assert.StartsWith($"Necalculat: Marca {fara} nu are salariu tarifar", p),
            p => Assert.StartsWith($"Marca {mic}: Salariul de încadrare al angajatului (1000) este sub nivelul salariului minim", p));
        var mesaje = await MesajeLuna(await c.PostAsJsonAsync("/api/spital/luna/inchidere", new { confirmCuProbleme = true }, Ct));
        Assert.Contains(mesaje, m => m.Contains("nu se poate închide cât are probleme"));

        // Nici super-adminul nu mai poate da voie: setarea nu mai există.
        var admin = await Logat(MediuMultiSpital.SuperAdmin);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PutAsJsonAsync("/api/admin/spitale/inchidereprob/setari", new { inchidereLunaCuProbleme = true }, Ct)).StatusCode);

        // Lipsesc parametrii lunii următoare: și asta e o problemă.
        await using (var db = await Baza("inchidereprob"))
        {
            await db.ParametriLegali.ExecuteUpdateAsync(s => s.SetProperty(p => p.ValabilPanaLa, (DateOnly?)new DateOnly(2026, 9, 30)), Ct);
        }
        v = await Citeste<VerificareInchidere>(await c.GetAsync("/api/spital/luna/inchidere", Ct));
        Assert.Contains(v.Probleme, p => p.StartsWith("Nu există parametrii legali pentru 10.2026", StringComparison.Ordinal));
        await using (var db = await Baza("inchidereprob"))
        {
            await db.ParametriLegali.ExecuteUpdateAsync(s => s.SetProperty(p => p.ValabilPanaLa, (DateOnly?)null), Ct);
        }

        // Problemele rezolvate (salariu tarifar pus, salariul corectat), calculul refăcut: luna se închide.
        await using (var db = await Baza("inchidereprob"))
        {
            var lipsa = await db.Contracte.Include(k => k.SalariiTarifare).SingleAsync(k => k.Marca == fara, Ct);
            var model = await db.Contracte.Include(k => k.SalariiTarifare).SingleAsync(k => k.Marca == bun, Ct);
            var t = model.SalariiTarifare.Single();
            db.Add(new SalariuTarifarContract { ContractId = lipsa.Id, Ordine = t.Ordine, ValabilDeLa = t.ValabilDeLa, ValabilPanaLa = t.ValabilPanaLa, Valoare = t.Valoare });
            var subMinim = await db.Contracte.Include(k => k.SalariiTarifare).SingleAsync(k => k.Marca == mic, Ct);
            subMinim.SalariiTarifare.Single().Valoare = 6000;
            await db.SaveChangesAsync(Ct);
        }
        await Citeste<CalculLunaDto>(await c.PostAsync("/api/spital/luna/calcul", null, Ct));
        Assert.Empty((await Citeste<VerificareInchidere>(await c.GetAsync("/api/spital/luna/inchidere", Ct))).Probleme);
        var inchidere = await Citeste<InchidereLunaDto>(await c.PostAsync("/api/spital/luna/inchidere", null, Ct));
        Assert.Equal((Octombrie, 3), (inchidere.LunaNoua, inchidere.Contracte));
        Assert.Equal(new VechimeDate(1, 1, 0, Octombrie), (await Citeste<FisaAngajat>(await c.GetAsync($"/api/spital/angajati/{bun}", Ct))).Vechime);
    }

    [Fact]
    public async Task O_lege_noua_a_deducerii_inseamna_doar_un_rand_nou_de_parametri()
    {
        var (c, n) = await Spital("legenoua");
        long marca = await Angajeaza(c, n, "1760203400317", "DEDUCERE", new VechimeDate(10, 0, 0, Septembrie), salariu: 5600);

        // „Legea nouă”: din octombrie, deducerea fără persoane în întreținere crește de la 20% la 30% din salariul minim.
        await using (var db = await Baza("legenoua"))
        {
            db.ParametriLegali.Add(new Salarii.Domeniu.ParametruLegal
            {
                Cod = Salarii.Domeniu.CoduriParametri.DeducereProcent0Persoane, ValabilDeLa = Octombrie, Valoare = 30,
            });
            await db.SaveChangesAsync(Ct);
        }

        async Task<decimal> Deducerea(DateOnly luna)
        {
            var rand = (await Citeste<StatDePlata>(await c.GetAsync($"/api/spital/luna/stat-de-plata?luna={luna:yyyy-MM-dd}", Ct)))
                .Grupe.SelectMany(g => g.Randuri).Single(r => r.Marca == marca);
            Assert.Equal(5947m, rand.VenitBrut);
            return rand.DeducerePersonala;
        }

        // Venitul brut 5947 (salariul 5600 + norma de hrană 347) = salariul minim 4325 + 1622, adică tranșa 33 de câte
        // 50 de lei (5926–5975): procentul scade cu 33 × 0,5 = 16,5 puncte.
        // Septembrie (legea veche): 20 − 16,5 = 3,5% × 4325 = 151,375 → 151 (trunchiat).
        await Citeste<CalculLunaDto>(await c.PostAsync("/api/spital/luna/calcul", null, Ct));
        Assert.Equal(151m, await Deducerea(Septembrie));
        await Citeste<InchidereLunaDto>(await c.PostAsync("/api/spital/luna/inchidere", null, Ct));

        // Octombrie (legea nouă): 30 − 16,5 = 13,5% × 4325 = 583,875 → 583. Septembrie rămâne cum a fost calculat.
        await Citeste<CalculLunaDto>(await c.PostAsync("/api/spital/luna/calcul", null, Ct));
        Assert.Equal(583m, await Deducerea(Octombrie));
        Assert.Equal(151m, await Deducerea(Septembrie));
    }
}
