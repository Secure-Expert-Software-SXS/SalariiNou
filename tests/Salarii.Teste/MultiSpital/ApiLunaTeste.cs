using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Salarii.Calcul;
using Salarii.Catalog;
using Salarii.Date;
using Salarii.Servicii;
using Salarii.Servicii.Documente;

namespace Salarii.Teste.MultiSpital;

/// <summary>
/// Luna de lucru prin API, pe un spital configurat doar din șablon: pornirea primei luni, pontajul, concediile,
/// gărzile, reținerile și primele, apoi calculul angajatului cu ele. CNP-urile sunt inventate.
/// </summary>
[Collection(ColectieMultiSpital.Nume)]
public sealed class ApiLunaTeste(MediuMultiSpital m) : TesteApi(m)
{
    private static readonly DateOnly Septembrie = new(2026, 9, 1);
    // Din șablonul național.
    private const long ConcediuOdihna = 1, ConcediuEvenimente = 4, GardaZiLucratoare = 1, Prima = 1;

    private sealed record Nom(long Functie, long Loc, long Regim8, long RetinereFixa, long RetinereProcent);

    private static readonly Dictionary<string, Nom> Nomenclatoare = [];

    /// <summary>Un spital nou din șablon, cu nomenclatoarele lui și un cont de salarizare (o singură dată pe cod).</summary>
    private async Task<(HttpClient Client, Nom Nom)> Spital(string cod, bool pornesteLuna = true)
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
                (await Citeste<FunctieDto>(await c.PostAsJsonAsync($"{n}/functii", new FunctieDate("Asistent medical", false, false), OptiuniJson, Ct))).Id,
                (await Citeste<LocMuncaDto>(await c.PostAsJsonAsync($"{n}/locuri-munca", new LocMuncaDate("Secția Chirurgie"), OptiuniJson, Ct))).Id,
                toate.GetProperty("regimuriLucru").EnumerateArray().First(r => r.GetProperty("denumire").GetString()!.EndsWith("8 ore", StringComparison.Ordinal)).GetProperty("id").GetInt64(),
                (await Citeste<TipRetinereDto>(await c.PostAsJsonAsync($"{n}/tipuri-retinere", new TipRetinereDate("Rată CAR", ModCalculRetinere.SumaFixa), OptiuniJson, Ct))).Id,
                (await Citeste<TipRetinereDto>(await c.PostAsJsonAsync($"{n}/tipuri-retinere", new TipRetinereDate("Cotizație 1%", ModCalculRetinere.ProcentDinSalariulTarifar, 1), OptiuniJson, Ct))).Id);
            Nomenclatoare[cod] = nom;
            if (pornesteLuna)
            {
                await Citeste<StareLuni>(await c.PostAsJsonAsync("/api/spital/luna/pornire", new { luna = "2026-09-01" }, Ct));
            }
        }
        return (c, nom);
    }

    private static async Task<long> Angajeaza(HttpClient c, Nom n, string cnp, string nume, decimal salariu = 6000)
    {
        var fisa = await Citeste<FisaAngajat>(await c.PostAsJsonAsync("/api/spital/angajati", new DateAngajare
        {
            Persoana = new DatePersonale { Cnp = cnp, Nume = nume, Prenume = "Test" },
            DataAngajare = new(2026, 1, 15),
            Incadrare = new DateIncadrare { FunctieId = n.Functie, LocMuncaId = n.Loc, RegimLucruId = n.Regim8, SalariuTarifar = salariu, SalariuMartie2018 = salariu },
            Vechime = new VechimeDate(4, 0, 0, Septembrie),
        }, OptiuniJson, Ct));
        return fisa.Marca;
    }

    [Fact]
    public async Task Prima_luna_se_porneste_o_singura_data_si_abia_apoi_se_introduc_datele()
    {
        var (c, n) = await Spital("lunanoua", pornesteLuna: false);
        long marca = await Angajeaza(c, n, "1780211400110", "PORNIRE");

        var stare = await Citeste<StareLuni>(await c.GetAsync("/api/spital/luna", Ct));
        Assert.True(stare.PoatePorniPrimaLuna);
        Assert.False(stare.Pornita);
        var p = await Probleme(await c.PostAsJsonAsync($"/api/spital/angajati/{marca}/garzi", new GardaDate(GardaZiLucratoare, new(2026, 9, 5), 12), OptiuniJson, Ct));
        Assert.Contains("nu e pornită", p["data"][0]);
        p = await Probleme(await c.PostAsJsonAsync("/api/spital/luna/pornire", new { luna = "2020-01-01" }, Ct));
        Assert.Contains("parametrii legali", p["luna"][0]);

        stare = await Citeste<StareLuni>(await c.PostAsJsonAsync("/api/spital/luna/pornire", new { luna = "2026-09-01" }, Ct));
        Assert.Equal((Septembrie, true, false), (stare.LunaDeLucru, stare.Pornita, stare.PoatePorniPrimaLuna));
        p = await Probleme(await c.PostAsJsonAsync("/api/spital/luna/pornire", new { luna = "2026-10-01" }, Ct));
        Assert.Contains("deja luni pornite", p["luna"][0]);

        // Angajatul existent a primit rândul lunii.
        await using var scope = Mediu.Scope();
        var spitale = scope.ServiceProvider.GetRequiredService<ServiciuSpitale>();
        await using var db = spitale.DeschideBaza(spitale.Gaseste("lunanoua"), "test");
        var rand = await db.ValoriLuna.SingleAsync(v => db.Contracte.Any(x => x.Id == v.ContractId && x.Marca == marca), Ct);
        Assert.Equal((Septembrie, true, 4, 6000m), (rand.Luna, rand.Activ, rand.VechimeAni, rand.SalariuIncadrare));
    }

    [Fact]
    public async Task Concediile_au_zilele_lucratoare_si_nu_se_suprapun()
    {
        var (c, n) = await Spital("luna");
        long marca = await Angajeaza(c, n, "2880303400120", "CONCEDIU");
        string a = $"/api/spital/angajati/{marca}";

        var luna = await Citeste<LunaAngajat>(await c.PostAsJsonAsync($"{a}/concedii", new ConcediuDate(ConcediuOdihna, new(2026, 9, 7), new(2026, 9, 11)), OptiuniJson, Ct));
        var co = Assert.Single(luna.Concedii);
        Assert.Equal((5, "Concediu de odihnă", true), (co.ZileLucratoare, co.Tip, co.Modificabil));

        var p = await Probleme(await c.PostAsJsonAsync($"{a}/concedii", new ConcediuDate(ConcediuEvenimente, new(2026, 9, 10), new(2026, 9, 15)), OptiuniJson, Ct));
        Assert.Equal($"Marca {marca}: concediul se suprapune cu concediu de odihnă (07.09–11.09.2026) pe 10.09–11.09.2026.", p["deLa"][0]);

        // Un concediu care trece în luna următoare se poate planifica; luna arată concediile care o ating.
        luna = await Citeste<LunaAngajat>(await c.PostAsJsonAsync($"{a}/concedii", new ConcediuDate(ConcediuOdihna, new(2026, 9, 28), new(2026, 10, 2)), OptiuniJson, Ct));
        Assert.Equal([5, 5], luna.Concedii.Select(k => k.ZileLucratoare));

        // Modificarea (mutat cu o zi) și ștergerea.
        luna = await Citeste<LunaAngajat>(await c.PutAsJsonAsync($"{a}/concedii/{co.Id}", new ConcediuDate(ConcediuOdihna, new(2026, 9, 8), new(2026, 9, 11)), OptiuniJson, Ct));
        Assert.Equal(4, luna.Concedii.Single(k => k.Id == co.Id).ZileLucratoare);
        luna = await Citeste<LunaAngajat>(await c.DeleteAsync($"{a}/concedii/{co.Id}", Ct));
        Assert.DoesNotContain(luna.Concedii, k => k.Id == co.Id);

        p = await Probleme(await c.PostAsJsonAsync($"{a}/concedii", new ConcediuDate(ConcediuOdihna, new(2026, 9, 12), new(2026, 9, 13)), OptiuniJson, Ct));
        Assert.Contains("nicio zi lucrătoare", p["deLa"][0]);
        p = await Probleme(await c.PostAsJsonAsync($"{a}/concedii", new ConcediuDate(ConcediuOdihna, new(2026, 1, 5), new(2026, 1, 9)), OptiuniJson, Ct));
        Assert.Contains("înaintea angajării", p["deLa"][0]);
    }

    [Fact]
    public async Task Garzile_primele_si_retinerile_se_verifica()
    {
        var (c, n) = await Spital("luna");
        long marca = await Angajeaza(c, n, "1791111400132", "GARDA");
        string a = $"/api/spital/angajati/{marca}";

        await Citeste<LunaAngajat>(await c.PostAsJsonAsync($"{a}/garzi", new GardaDate(GardaZiLucratoare, new(2026, 9, 14), 16), OptiuniJson, Ct));
        var p = await Probleme(await c.PostAsJsonAsync($"{a}/garzi", new GardaDate(GardaZiLucratoare, new(2026, 9, 14), 10), OptiuniJson, Ct));
        Assert.Contains("depășesc 24 de ore", p["nrOre"][0]);
        p = await Probleme(await c.PostAsJsonAsync($"{a}/prime", new PrimaDate(Prima, new(2026, 10, 5), 500), OptiuniJson, Ct));
        Assert.Contains("Luna 10.2026 nu e pornită", p["data"][0]);
        // Venitul brut se declară în D112 în lei întregi: o primă cu bani nu se primește.
        p = await Probleme(await c.PostAsJsonAsync($"{a}/prime", new PrimaDate(Prima, new(2026, 9, 20), 500.50m), OptiuniJson, Ct));
        Assert.Contains("lei întregi", p["valoare"][0]);
        p = await Probleme(await c.PostAsJsonAsync($"{a}/garzi", new GardaDate(GardaZiLucratoare, new(2026, 9, 15), 8, 100.25m), OptiuniJson, Ct));
        Assert.Contains("lei întregi", p["valoareSuplimentara"][0]);
        var luna = await Citeste<LunaAngajat>(await c.PostAsJsonAsync($"{a}/prime", new PrimaDate(Prima, new(2026, 9, 20), 500), OptiuniJson, Ct));
        Assert.Equal(500, Assert.Single(luna.Prime).Valoare);

        p = await Probleme(await c.PostAsJsonAsync($"{a}/retineri", new RetinereDate(n.RetinereFixa), OptiuniJson, Ct));
        Assert.Contains("suma reținută", p["valoare"][0]);
        luna = await Citeste<LunaAngajat>(await c.PostAsJsonAsync($"{a}/retineri", new RetinereDate(n.RetinereFixa, 150, PanaLa: new(2027, 3, 31), Act: "Contract CAR 12/2026"), OptiuniJson, Ct));
        luna = await Citeste<LunaAngajat>(await c.PostAsJsonAsync($"{a}/retineri", new RetinereDate(n.RetinereProcent, 999), OptiuniJson, Ct));
        Assert.Equal([(ModCalculRetinere.SumaFixa, 150m, (DateOnly?)Septembrie), (ModCalculRetinere.ProcentDinSalariulTarifar, 0m, Septembrie)],
            luna.Retineri.Select(r => (r.ModCalcul, r.Valoare, r.DeLa)));

        var garda = Assert.Single(luna.Garzi);
        luna = await Citeste<LunaAngajat>(await c.DeleteAsync($"{a}/garzi/{garda.Id}", Ct));
        Assert.Empty(luna.Garzi);
    }

    [Fact]
    public async Task Pontajul_se_imparte_cand_salariul_se_schimba_in_luna()
    {
        var (c, n) = await Spital("luna");
        long marca = await Angajeaza(c, n, "2890909400143", "PONTAJ");
        string a = $"/api/spital/angajati/{marca}";

        var luna = await Citeste<LunaAngajat>(await c.PutAsJsonAsync($"{a}/ore-speciale", new OreSpecialeDate(Septembrie, OreNoapte: 20), OptiuniJson, Ct));
        luna = await Citeste<LunaAngajat>(await c.PutAsJsonAsync($"{a}/ore-speciale", new OreSpecialeDate(Septembrie, OreNoapte: 24, Ore150: 4), OptiuniJson, Ct));
        var ore = Assert.Single(luna.OreSpeciale);
        Assert.Equal((Septembrie, (DateOnly?)new DateOnly(2026, 9, 30), 24m, 4m), (ore.DeLa!.Value, ore.PanaLa, ore.OreNoapte, ore.Ore150));

        // Absențele sunt zile (ca în programul vechi), cel mult zilele lucrătoare ale perioadei; nemotivatele, cel mult absențele.
        var pa = await Probleme(await c.PutAsJsonAsync($"{a}/ore-speciale", new OreSpecialeDate(Septembrie, ZileAbsente: 23), OptiuniJson, Ct));
        Assert.Contains("are 22 zile lucrătoare", pa["zileAbsente"][0]);
        pa = await Probleme(await c.PutAsJsonAsync($"{a}/ore-speciale", new OreSpecialeDate(Septembrie, ZileAbsente: 1, ZileAbsenteNemotivate: 2), OptiuniJson, Ct));
        Assert.Contains("nu pot fi mai multe decât toate zilele absente", pa["zileAbsenteNemotivate"][0]);

        await Citeste<FisaAngajat>(await c.PostAsJsonAsync($"{a}/incadrari", new { deLa = "2026-09-15", incadrare = new DateIncadrare
        {
            FunctieId = n.Functie, LocMuncaId = n.Loc, RegimLucruId = n.Regim8, SalariuTarifar = 6500,
        } }, OptiuniJson, Ct));
        var p = await Probleme(await c.PutAsJsonAsync($"{a}/ore-speciale", new OreSpecialeDate(Septembrie, OreNoapte: 10), OptiuniJson, Ct));
        Assert.Contains("01.09–14.09.2026 și 15.09–30.09.2026", p["deLa"][0]);
        p = await Probleme(await c.PutAsJsonAsync($"{a}/ore-speciale", new OreSpecialeDate(Septembrie, new(2026, 9, 10), new(2026, 9, 20), OreNoapte: 10), OptiuniJson, Ct));
        Assert.Contains("una din părțile lunii", p["deLa"][0]);

        await Citeste<LunaAngajat>(await c.PutAsJsonAsync($"{a}/ore-speciale", new OreSpecialeDate(Septembrie, new(2026, 9, 1), new(2026, 9, 14), OreNoapte: 12), OptiuniJson, Ct));
        luna = await Citeste<LunaAngajat>(await c.PutAsJsonAsync($"{a}/ore-speciale", new OreSpecialeDate(Septembrie, new(2026, 9, 15), new(2026, 9, 30), OreNoapte: 8), OptiuniJson, Ct));
        Assert.Equal(2, luna.PerioadePontaj.Count);
        Assert.Equal([(new DateOnly(2026, 9, 1), 12m), (new DateOnly(2026, 9, 15), 8m)], luna.OreSpeciale.Select(o => (o.DeLa!.Value, o.OreNoapte)));
    }

    [Fact]
    public async Task Pontajul_tuturor_se_citeste_si_se_salveaza_odata_iar_o_greseala_opreste_tot()
    {
        var (c, n) = await Spital("pontajtoti");
        long a = await Angajeaza(c, n, "1891010400159", "PRIMUL");
        long b = await Angajeaza(c, n, "2891215400161", "ALDOILEA");
        // Al doilea primește salariu nou de la 15 septembrie: are două rânduri, câte unul pentru fiecare parte a lunii.
        await Citeste<FisaAngajat>(await c.PostAsJsonAsync($"/api/spital/angajati/{b}/incadrari", new { deLa = "2026-09-15", incadrare = new DateIncadrare
        {
            FunctieId = n.Functie, LocMuncaId = n.Loc, RegimLucruId = n.Regim8, SalariuTarifar = 6500, SalariuMartie2018 = 6000,
        } }, OptiuniJson, Ct));

        var pontaj = await Citeste<PontajLunii>(await c.GetAsync("/api/spital/luna/pontaj", Ct));
        Assert.True(pontaj.Modificabila);
        Assert.Equal(22, pontaj.ZileLucratoare);
        Assert.Empty(pontaj.Sarbatori);
        Assert.Equal([(a, false, 1), (b, true, 1), (b, true, 15)], pontaj.Randuri.Select(r => (r.Marca, r.ParteDinLuna, r.DeLa.Day)));
        Assert.Equal("Secția Chirurgie", pontaj.Randuri[0].LocMunca);

        // Un rând greșit (al treilea): nu se salvează nici rândurile bune, iar greșeala e la celula ei.
        var sfarsit = new DateOnly(2026, 9, 30);
        var p = await Probleme(await c.PutAsJsonAsync("/api/spital/luna/pontaj", new PontajDate(Septembrie,
        [
            new RandPontajDate(a, Septembrie, sfarsit, OreNoapte: 24),
            new RandPontajDate(b, Septembrie, new(2026, 9, 14), Ore150: 4),
            new RandPontajDate(b, new(2026, 9, 15), sfarsit, ZileNelucrate: 40),
        ]), OptiuniJson, Ct));
        Assert.StartsWith($"Marca {b}:", Assert.Single(p["randuri[2].zileNelucrate"]));
        Assert.All((await Citeste<PontajLunii>(await c.GetAsync("/api/spital/luna/pontaj", Ct))).Randuri, r => Assert.Equal(0, r.OreNoapte + r.Ore150));

        pontaj = await Citeste<PontajLunii>(await c.PutAsJsonAsync("/api/spital/luna/pontaj", new PontajDate(Septembrie,
        [
            new RandPontajDate(a, Septembrie, sfarsit, OreNoapte: 24),
            new RandPontajDate(b, Septembrie, new(2026, 9, 14), Ore150: 4),
            new RandPontajDate(b, new(2026, 9, 15), sfarsit, ZileNelucrate: 2),
        ]), OptiuniJson, Ct));
        Assert.Equal([(24m, 0m, 0m), (0m, 4m, 0m), (0m, 0m, 2m)], pontaj.Randuri.Select(r => (r.OreNoapte, r.Ore150, r.ZileNelucrate)));
        // E același pontaj ca în luna fiecărui angajat.
        var luna = await Citeste<LunaAngajat>(await c.GetAsync($"/api/spital/angajati/{b}/luna", Ct));
        Assert.Equal([(4m, 0m), (0m, 2m)], luna.OreSpeciale.Select(o => (o.Ore150, o.ZileNelucrate)));
    }

    [Fact]
    public async Task O_zi_libera_noua_scade_zilele_concediilor_si_apare_in_jurnal()
    {
        var (c, n) = await Spital("calendar");
        long marca = await Angajeaza(c, n, "2910202400174", "CALENDAR");
        string a = $"/api/spital/angajati/{marca}";

        var an = await Citeste<CalendarAnDto>(await c.GetAsync("/api/spital/calendar?an=2026", Ct));
        Assert.Equal(365, an.Zile.Count);
        var nationala = an.Zile.Single(z => z.Data == new DateOnly(2026, 12, 1));
        Assert.Equal((false, false, "Ziua Națională", true), (nationala.Lucratoare, nationala.DupaLege, nationala.Sarbatoare, nationala.Modificabila));

        var luna = await Citeste<LunaAngajat>(await c.PostAsJsonAsync($"{a}/concedii", new ConcediuDate(ConcediuOdihna, new(2026, 9, 14), new(2026, 9, 18)), OptiuniJson, Ct));
        Assert.Equal(5, Assert.Single(luna.Concedii).ZileLucratoare);

        // Guvernul dă liberă miercurea de 16 septembrie: concediul are o zi lucrătoare mai puțin, la fel luna.
        an = await Citeste<CalendarAnDto>(await c.PutAsJsonAsync("/api/spital/calendar", new SchimbareZiDate(new(2026, 9, 16), false), OptiuniJson, Ct));
        var zi = an.Zile.Single(z => z.Data == new DateOnly(2026, 9, 16));
        Assert.Equal((false, true, 1), (zi.Lucratoare, zi.DupaLege, an.Concedii));
        luna = await Citeste<LunaAngajat>(await c.GetAsync($"{a}/luna", Ct));
        Assert.Equal(4, Assert.Single(luna.Concedii).ZileLucratoare);
        Assert.Equal(21, (await Citeste<PontajLunii>(await c.GetAsync("/api/spital/luna/pontaj", Ct))).ZileLucratoare);

        // Jurnalul angajatului: concediul adăugat și ziua lui schimbată, în cuvintele ecranelor.
        var jurnal = await Citeste<JurnalDto>(await c.GetAsync($"/api/spital/jurnal?marca={marca}&ce=Concedii", Ct));
        Assert.All(jurnal.Randuri, r => Assert.Equal((marca, "Concedii"), (r.Marca, r.Ce)));
        var adaugare = jurnal.Randuri.Single(r => r.Operatie == "Adăugare");
        Assert.Equal($"salarizare@calendar.test.ro", adaugare.Utilizator);
        Assert.Contains(new CampModificatDto("De la", null, "14.09.2026"), adaugare.Campuri);
        Assert.Contains(new CampModificatDto("Tip concediu", null, "Concediu de odihnă"), adaugare.Campuri);
        Assert.Contains(new CampModificatDto("Nr zile lucrătoare", "5", "4"), jurnal.Randuri.Single(r => r.Operatie == "Modificare").Campuri);
        var ziua = Assert.Single((await Citeste<JurnalDto>(await c.GetAsync("/api/spital/jurnal?ce=Zile%20libere", Ct))).Randuri);
        Assert.Equal(("ziua 16.09.2026", (long?)null), (ziua.Detaliu, ziua.Marca));
        Assert.Equal([new CampModificatDto("Zi lucrătoare", "da", "nu")], ziua.Campuri);

        Assert.Contains("1990", await Detaliu(await c.GetAsync("/api/spital/calendar?an=1900", Ct)));
        // Ziua redevine lucrătoare: concediul are iar 5 zile.
        await Citeste<CalendarAnDto>(await c.PutAsJsonAsync("/api/spital/calendar", new SchimbareZiDate(new(2026, 9, 16), true), OptiuniJson, Ct));
        Assert.Equal(5, Assert.Single((await Citeste<LunaAngajat>(await c.GetAsync($"{a}/luna", Ct))).Concedii).ZileLucratoare);
    }

    [Fact]
    public async Task Indexarea_creste_salariile_alese_de_la_o_data_rotunjit_in_sus()
    {
        var (c, n) = await Spital("indexare");
        long a = await Angajeaza(c, n, "1860404400196", "INDEXAT", 6000);
        long b = await Angajeaza(c, n, "2870505400192", "ROTUNJIT", 4325);
        long s = await Angajeaza(c, n, "1850606400190", "SUSPENDAT", 5280);
        const long ContractSuspendat = 7;
        await Citeste<LunaAngajat>(await c.PostAsJsonAsync($"/api/spital/angajati/{s}/concedii",
            new ConcediuDate(ContractSuspendat, new(2026, 9, 1), new(2026, 9, 30)), OptiuniJson, Ct));
        var deLa = new DateOnly(2026, 9, 15);

        var p = await Probleme(await c.PostAsJsonAsync("/api/spital/indexare/previzualizare", new IndexareDate(deLa, Procent: 5, Suma: 100), OptiuniJson, Ct));
        Assert.Contains("fie procentul, fie suma", p["procent"][0]);
        p = await Probleme(await c.PostAsJsonAsync("/api/spital/indexare/previzualizare", new IndexareDate(deLa, Procent: 0), OptiuniJson, Ct));
        Assert.Contains("între 0 și 100", p["procent"][0]);

        // 4.325 + 5% = 4.541,25 → 4.542 (în sus, la leu întreg). Cel suspendat la acea dată nu e bifat, dar se poate alege.
        var lista = await Citeste<IndexarePrevizualizare>(await c.PostAsJsonAsync("/api/spital/indexare/previzualizare", new IndexareDate(deLa, Procent: 5), OptiuniJson, Ct));
        Assert.Equal([(a, 6000m, 6300m, true), (b, 4325m, 4542m, true), (s, 5280m, 5544m, false)],
            lista.Randuri.Select(r => (r.Marca, r.SalariuActual, r.SalariuNou, r.Propus)));
        Assert.Contains("Contract suspendat", lista.Randuri[2].Motiv);
        Assert.True(lista.Randuri[2].Posibil);

        var rezultat = await Citeste<IndexareRezultat>(await c.PostAsJsonAsync("/api/spital/indexare", new IndexareAplicare(new IndexareDate(deLa, Procent: 5), [a, b]), OptiuniJson, Ct));
        Assert.Equal((2, 10325m, 10842m), (rezultat.Indexati, rezultat.TotalInainte, rezultat.TotalDupa));
        var fisa = await Citeste<FisaAngajat>(await c.GetAsync($"/api/spital/angajati/{b}", Ct));
        Assert.Equal([(4325m, (DateOnly?)new DateOnly(2026, 9, 14)), (4542m, null)], fisa.Salarii.Select(x => (x.Valoare, x.PanaLa)));
        Assert.Equal(deLa, fisa.Salarii[1].DeLa);
        async Task<UltimaIndexare?> Ultima() =>
            (await Json(await c.GetAsync("/api/spital/indexare/ultima", Ct))).GetProperty("indexare").Deserialize<UltimaIndexare>(OptiuniJson);
        long prima = (await Ultima())!.Id;

        // O a doua indexare de la aceeași dată nu se mai poate face la cei indexați; una cu sumă fixă, la cel rămas.
        lista = await Citeste<IndexarePrevizualizare>(await c.PostAsJsonAsync("/api/spital/indexare/previzualizare", new IndexareDate(deLa, Suma: 300), OptiuniJson, Ct));
        Assert.Equal([(false, "Are deja un salariu nou de la 15.09.2026."), (false, "Are deja un salariu nou de la 15.09.2026.")],
            lista.Randuri.Take(2).Select(r => (r.Posibil, r.Motiv)));
        Assert.Equal(5580m, lista.Randuri[2].SalariuNou);
        p = await Probleme(await c.PostAsJsonAsync("/api/spital/indexare", new IndexareAplicare(new IndexareDate(deLa, Suma: 300), [a]), OptiuniJson, Ct));
        Assert.Equal($"Marca {a}: Are deja un salariu nou de la 15.09.2026.", p["marci"][0]);
        Assert.Equal(1, (await Citeste<IndexareRezultat>(await c.PostAsJsonAsync("/api/spital/indexare", new IndexareAplicare(new IndexareDate(deLa, Suma: 300), [s]), OptiuniJson, Ct))).Indexati);

        var jurnal = await Citeste<JurnalDto>(await c.GetAsync("/api/spital/jurnal?ce=Salariul%20tarifar", Ct));
        Assert.Contains(jurnal.Randuri, r => r.Operatie == "Indexare cu 5% de la 15.09.2026: 2 angajați");

        // Auditul, U9: ultima indexare se poate anula; salariile revin la cele de dinainte. Doar ultima: prima se poate
        // anula abia după ea.
        var ultima = (await Ultima())!;
        Assert.Equal(("Indexare cu 300 lei de la 15.09.2026: un angajat", true), (ultima.Descriere, ultima.PoateAnula));
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsync($"/api/spital/indexare/{prima}/anulare", null, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await c.PostAsync($"/api/spital/indexare/{ultima.Id}/anulare", null, Ct)).StatusCode);
        Assert.Equal([(5280m, (DateOnly?)null)], (await Citeste<FisaAngajat>(await c.GetAsync($"/api/spital/angajati/{s}", Ct))).Salarii.Select(x => (x.Valoare, x.PanaLa)));

        // Cea de 5%: după ea salariul lui b s-a schimbat din fișă, deci anularea ar pierde schimbarea și nu se face.
        ultima = (await Ultima())!;
        Assert.Equal(prima, ultima.Id);
        await Citeste<FisaAngajat>(await c.PostAsJsonAsync($"/api/spital/angajati/{b}/incadrari", new Salarii.Api.CerereSchimbareIncadrare(new(2026, 9, 20),
            new DateIncadrare { FunctieId = n.Functie, LocMuncaId = n.Loc, RegimLucruId = n.Regim8, SalariuTarifar = 4600, SalariuMartie2018 = 4325 }),
            OptiuniJson, Ct));
        ultima = (await Ultima())!;
        Assert.False(ultima.PoateAnula);
        Assert.Contains($"marca {b}", ultima.Motiv);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsync($"/api/spital/indexare/{ultima.Id}/anulare", null, Ct)).StatusCode);
    }

    [Fact]
    public async Task Listele_de_personal_arata_angajatii_plecatii_si_persoanele_cu_handicap_din_luna()
    {
        var (c, n) = await Spital("listepersonal");
        var toate = await Json(await c.GetAsync("/api/spital/nomenclatoare", Ct));
        long mediu = toate.GetProperty("gradeHandicap").EnumerateArray()
            .Single(g => g.GetProperty("denumire").GetString() == "Handicap mediu").GetProperty("id").GetInt64();
        async Task<long> Nou(string cnp, string nume, DateOnly angajat, long? handicap = null) =>
            (await Citeste<FisaAngajat>(await c.PostAsJsonAsync("/api/spital/angajati", new DateAngajare
            {
                Persoana = new DatePersonale { Cnp = cnp, Nume = nume, Prenume = "Test", GradHandicapId = handicap },
                DataAngajare = angajat,
                Incadrare = new DateIncadrare { FunctieId = n.Functie, LocMuncaId = n.Loc, RegimLucruId = n.Regim8, SalariuTarifar = 5000, SalariuMartie2018 = 5000 },
                Vechime = new VechimeDate(4, 0, 0, Septembrie),
            }, OptiuniJson, Ct))).Marca;
        long vechi = await Nou("1861212400191", "VECHI", new(2026, 1, 15));
        long handicap = await Nou("2870101400197", "CUHANDICAP", new(2026, 1, 15), mediu);
        long pleaca = await Nou("1850202400195", "PLEACA", new(2026, 1, 15));
        long nou = await Nou("2860303400191", "NOU", new(2026, 9, 10));
        await Citeste<FisaAngajat>(await c.PostAsJsonAsync($"/api/spital/angajati/{pleaca}/incetare", new Salarii.Api.CerereIncetare(new(2026, 9, 20)), OptiuniJson, Ct));
        static decimal Numar(object? v) => ((JsonElement)v!).GetDecimal();
        static string Text(object? v) => v is null ? "" : ((JsonElement)v).GetString() ?? "";
        async Task<ListaLunara> Lista(string adresa) => (await Citeste<ListaLunaraDto>(await c.GetAsync($"/api/spital/luna/liste/{adresa}", Ct))).Lista;

        // Fără lună aleasă: luna de lucru (septembrie), chiar dacă nu e calculată. Cel plecat pe 20 a fost activ în lună.
        var personal = await Lista("personal?centralizat=true");
        Assert.Equal((Septembrie, "Angajații pe locuri de muncă (centralizat)"), (personal.Luna, personal.Titlu));
        Assert.Equal([("Secția Chirurgie", 4m)], personal.Grupe[0].Randuri.Select(r => (Text(r.Valori[0]), Numar(r.Valori[1]))));
        var detaliat = Assert.Single((await Lista("personal")).Grupe);
        Assert.Equal(["CUHANDICAP Test", "NOU Test", "PLEACA Test", "VECHI Test"], detaliat.Randuri.Select(r => Text(r.Valori[1])));
        Assert.Equal("10.09.2026", Text(detaliat.Randuri[1].Valori[3]));
        // În octombrie, cel plecat nu mai e.
        Assert.Equal(3m, Numar((await Lista("personal?centralizat=true&luna=2026-10-01")).TotalGeneral!.Valori[1]));

        var miscari = await Lista("angajati-plecati");
        Assert.Equal([("Angajați în lună", nou, "10.09.2026"), ("Plecați în lună (ultima zi de contract)", pleaca, "20.09.2026")],
            miscari.Grupe.Select(g => (g.Titlu, (long)Numar(Assert.Single(g.Randuri).Valori[0]), Text(g.Randuri[0].Valori[4]))));

        var cuHandicap = await Lista("handicap");
        var grupa = Assert.Single(cuHandicap.Grupe);
        Assert.Equal(("Handicap mediu", handicap), (grupa.Titlu, (long)Numar(Assert.Single(grupa.Randuri).Valori[0])));
        Assert.NotEqual(vechi, handicap);

        // Fără lună calculată, listele din sume spun ce lipsește.
        var p = await c.GetAsync("/api/spital/luna/liste/retineri", Ct);
        Assert.Equal(HttpStatusCode.BadRequest, p.StatusCode);
        Assert.Contains("listele lunare se fac după „Calculează luna”", await p.Content.ReadAsStringAsync(Ct));
    }

    [Fact]
    public async Task Indexarea_poate_creste_si_salariile_functiilor()
    {
        var (c, n) = await Spital("indexfunctii");
        const string f = "/api/spital/nomenclatoare/functii";
        await Citeste<FunctieDto>(await c.PutAsJsonAsync($"{f}/{n.Functie}",
            new FunctieDate("Asistent medical", false, false, SalariiPeGradatii: [5000, 5300, 0, 0, 0, 0]), OptiuniJson, Ct));
        long sef = (await Citeste<FunctieDto>(await c.PostAsJsonAsync(f,
            new FunctieDate("Medic șef secție", true, true, SalariiPeGradatii: [0, 9000, 8500, 0, 0, 0]), OptiuniJson, Ct))).Id;
        await Citeste<FunctieDto>(await c.PostAsJsonAsync(f, new FunctieDate("Infirmieră", false, false), OptiuniJson, Ct));
        long a = await Angajeaza(c, n, "1861111400193", "ANGAJAT", 6000);
        var deLa = new DateOnly(2026, 9, 15);
        const string Previzualizare = "/api/spital/indexare/previzualizare";

        // Fără bifă, funcțiile nu apar; cu bifa, toate cele cu salarii completate (Infirmieră nu are), crescute ca salariile
        // tarifare: 5.300 + 3% = 5.459; 8.500 + 3% = 8.755. Salariile necompletate (0) rămân 0.
        Assert.Empty((await Citeste<IndexarePrevizualizare>(await c.PostAsJsonAsync(Previzualizare, new IndexareDate(deLa, Procent: 3), OptiuniJson, Ct))).Functii);
        var lista = await Citeste<IndexarePrevizualizare>(await c.PostAsJsonAsync(Previzualizare,
            new IndexareDate(deLa, Procent: 3, SiFunctiile: true), OptiuniJson, Ct));
        Assert.Equal(["Asistent medical", "Medic șef secție"], lista.Functii.Select(x => x.Denumire));
        Assert.Equal([5150m, 5459m, 0, 0, 0, 0], lista.Functii[0].SalariiNoi);
        Assert.Equal([0, 9270m, 8755m, 0, 0, 0], lista.Functii[1].SalariiNoi);
        // Cu o funcție aleasă, doar ea.
        lista = await Citeste<IndexarePrevizualizare>(await c.PostAsJsonAsync(Previzualizare,
            new IndexareDate(deLa, Procent: 3, FunctieId: sef, SiFunctiile: true), OptiuniJson, Ct));
        Assert.Equal([sef], lista.Functii.Select(x => x.Id));

        // Doar salariile funcțiilor, fără niciun angajat bifat; fără bifă, trebuie ales cel puțin un angajat.
        var p = await Probleme(await c.PostAsJsonAsync("/api/spital/indexare", new IndexareAplicare(new IndexareDate(deLa, Procent: 3), []), OptiuniJson, Ct));
        Assert.Equal("Alegeți cel puțin un angajat.", p["marci"][0]);
        var rezultat = await Citeste<IndexareRezultat>(await c.PostAsJsonAsync("/api/spital/indexare",
            new IndexareAplicare(new IndexareDate(deLa, Procent: 3, SiFunctiile: true), []), OptiuniJson, Ct));
        Assert.Equal((0, 2), (rezultat.Indexati, rezultat.FunctiiIndexate));

        // Cu sumă fixă, pentru angajat și pentru funcția lui: 5.150 + 100 = 5.250; 5.459 + 100 = 5.559.
        rezultat = await Citeste<IndexareRezultat>(await c.PostAsJsonAsync("/api/spital/indexare",
            new IndexareAplicare(new IndexareDate(deLa, Suma: 100, FunctieId: n.Functie, SiFunctiile: true), [a]), OptiuniJson, Ct));
        Assert.Equal((1, 6000m, 6100m, 1), (rezultat.Indexati, rezultat.TotalInainte, rezultat.TotalDupa, rezultat.FunctiiIndexate));
        var functii = (await Citeste<List<FunctieDto>>(await c.GetAsync(f, Ct))).ToDictionary(x => x.Denumire);
        Assert.Equal([5250m, 5559m, 0, 0, 0, 0], functii["Asistent medical"].SalariiPeGradatii);
        Assert.Equal([0, 9270m, 8755m, 0, 0, 0], functii["Medic șef secție"].SalariiPeGradatii);
        Assert.Equal([0m, 0, 0, 0, 0, 0], functii["Infirmieră"].SalariiPeGradatii);

        var jurnal = await Citeste<JurnalDto>(await c.GetAsync("/api/spital/jurnal?ce=Salariul%20tarifar", Ct));
        Assert.Contains(jurnal.Randuri, r => r.Operatie == "Indexare cu 3% de la 15.09.2026: salariile a 2 funcții");
        Assert.Contains(jurnal.Randuri, r => r.Operatie == "Indexare cu 100 lei de la 15.09.2026: un angajat, salariile unei funcții");
    }

    [Fact]
    public async Task Verificarea_incadrarii_aduce_salariile_alese_la_cel_al_functiei()
    {
        var (c, n) = await Spital("incadrare");
        const string f = "/api/spital/nomenclatoare/functii";
        // Salariile funcției se cer în lei întregi.
        var p = await Probleme(await c.PutAsJsonAsync($"{f}/{n.Functie}",
            new FunctieDate("Asistent medical", false, false, SalariiPeGradatii: [5000, 5300.5m, 0, 0, 0, 0]), OptiuniJson, Ct));
        Assert.Contains("lei întregi", p["salariiPeGradatii[1]"][0]);
        var functie = await Citeste<FunctieDto>(await c.PutAsJsonAsync($"{f}/{n.Functie}",
            new FunctieDate("Asistent medical", false, false, SalariiPeGradatii: [5000, 5300, 5500, 5800, 6100, 6400]), OptiuniJson, Ct));
        Assert.Equal([5000m, 5300m, 5500m, 5800m, 6100m, 6400m], functie.SalariiPeGradatii);
        long faraSalarii = (await Citeste<FunctieDto>(await c.PostAsJsonAsync(f, new FunctieDate("Infirmieră", false, false), OptiuniJson, Ct))).Id;

        // Cu 4 ani de vechime toți sunt la gradația 1, unde funcția are 5.300 lei.
        long mic = await Angajeaza(c, n, "1860707400195", "MIC", 5000);
        long corect = await Angajeaza(c, n, "2870808400191", "CORECT", 5300);
        long mare = await Angajeaza(c, n, "1850909400191", "MARE", 5600);
        long infirmiera = (await Citeste<FisaAngajat>(await c.PostAsJsonAsync("/api/spital/angajati", new DateAngajare
        {
            Persoana = new DatePersonale { Cnp = "2861010400199", Nume = "INFIRMIERA", Prenume = "Test" },
            DataAngajare = new(2026, 1, 15),
            Incadrare = new DateIncadrare { FunctieId = faraSalarii, LocMuncaId = n.Loc, RegimLucruId = n.Regim8, SalariuTarifar = 4000, SalariuMartie2018 = 4000 },
            Vechime = new VechimeDate(4, 0, 0, Septembrie),
        }, OptiuniJson, Ct))).Marca;
        var deLa = new DateOnly(2026, 9, 1);

        var v = await Citeste<VerificareIncadrare>(await c.PostAsJsonAsync("/api/spital/incadrare/verificare", new IncadrareFiltru(deLa), OptiuniJson, Ct));
        Assert.Equal([
            (mic, "Gradația 1", 5000m, 5300m, StareIncadrare.MaiMic, true, true),
            (corect, "Gradația 1", 5300m, 5300m, StareIncadrare.Corect, false, false),
            (mare, "Gradația 1", 5600m, 5300m, StareIncadrare.MaiMare, false, true),
            (infirmiera, "Gradația 1", 4000m, 0m, StareIncadrare.Neverificat, false, false),
        ], v.Randuri.Select(r => (r.Marca, r.Treapta, r.SalariuActual, r.SalariuFunctie, r.Stare, r.Propus, r.Posibil)));
        Assert.Equal("Funcția „Infirmieră” nu are salariul stabilit pentru gradația 1 (Nomenclatoare, Funcții).", v.Randuri[3].Motiv);
        Assert.Contains("mai mare decât al funcției", v.Randuri[2].Motiv);

        p = await Probleme(await c.PostAsJsonAsync("/api/spital/incadrare", new IncadrareAplicare(new IncadrareFiltru(deLa), [corect]), OptiuniJson, Ct));
        Assert.Equal($"Marca {corect}: are deja salariul funcției.", p["marci"][0]);
        var r = await Citeste<IncadrareRezultat>(await c.PostAsJsonAsync("/api/spital/incadrare",
            new IncadrareAplicare(new IncadrareFiltru(deLa), [mic, mare]), OptiuniJson, Ct));
        Assert.Equal((2, 10600m, 10600m), (r.Modificati, r.TotalInainte, r.TotalDupa));
        var fisa = await Citeste<FisaAngajat>(await c.GetAsync($"/api/spital/angajati/{mic}", Ct));
        Assert.Equal([(5000m, (DateOnly?)new DateOnly(2026, 8, 31)), (5300m, null)], fisa.Salarii.Select(x => (x.Valoare, x.PanaLa)));

        // Salariul funcției se schimbă din nou: perioada care începe chiar la acea dată își schimbă suma, nu se face alta.
        await Citeste<FunctieDto>(await c.PutAsJsonAsync($"{f}/{n.Functie}",
            new FunctieDate("Asistent medical", false, false, SalariiPeGradatii: [5000, 5350, 5500, 5800, 6100, 6400]), OptiuniJson, Ct));
        v = await Citeste<VerificareIncadrare>(await c.PostAsJsonAsync("/api/spital/incadrare/verificare",
            new IncadrareFiltru(deLa, FunctieId: n.Functie), OptiuniJson, Ct));
        Assert.Equal([StareIncadrare.MaiMic, StareIncadrare.MaiMic, StareIncadrare.MaiMic], v.Randuri.Select(x => x.Stare));
        await Citeste<IncadrareRezultat>(await c.PostAsJsonAsync("/api/spital/incadrare",
            new IncadrareAplicare(new IncadrareFiltru(deLa, FunctieId: n.Functie), [mic]), OptiuniJson, Ct));
        fisa = await Citeste<FisaAngajat>(await c.GetAsync($"/api/spital/angajati/{mic}", Ct));
        Assert.Equal([5000m, 5350m], fisa.Salarii.Select(x => x.Valoare));

        var jurnal = await Citeste<JurnalDto>(await c.GetAsync("/api/spital/jurnal?ce=Salariul%20tarifar", Ct));
        Assert.Contains(jurnal.Randuri, x => x.Operatie == "Salariul funcției de la 01.09.2026: 2 angajați");
        jurnal = await Citeste<JurnalDto>(await c.GetAsync("/api/spital/jurnal?ce=Nomenclatoare%3A%20func%C8%9Bii", Ct));
        Assert.Contains(jurnal.Randuri, x => x.Campuri.Any(k => k.Camp == "Salariul la gradația 1 (gradul I)" && k.Inainte == "5.300" && k.Dupa == "5.350"));
    }

    [Fact]
    public async Task Motorul_calculeaza_angajatul_cu_datele_lunii()
    {
        var (c, n) = await Spital("luna");
        long marca = await Angajeaza(c, n, "1800505400150", "CALCUL", salariu: 6000);
        string a = $"/api/spital/angajati/{marca}";
        await Citeste<LunaAngajat>(await c.PostAsJsonAsync($"{a}/concedii", new ConcediuDate(ConcediuOdihna, new(2026, 9, 7), new(2026, 9, 11)), OptiuniJson, Ct));
        await Citeste<LunaAngajat>(await c.PostAsJsonAsync($"{a}/garzi", new GardaDate(GardaZiLucratoare, new(2026, 9, 16), 12), OptiuniJson, Ct));
        await Citeste<LunaAngajat>(await c.PostAsJsonAsync($"{a}/prime", new PrimaDate(Prima, new(2026, 9, 20), 500), OptiuniJson, Ct));
        await Citeste<LunaAngajat>(await c.PostAsJsonAsync($"{a}/retineri", new RetinereDate(n.RetinereFixa, 100), OptiuniJson, Ct));
        await Citeste<LunaAngajat>(await c.PutAsJsonAsync($"{a}/ore-speciale", new OreSpecialeDate(Septembrie, OreNoapte: 16), OptiuniJson, Ct));

        await using var scope = Mediu.Scope();
        var spitale = scope.ServiceProvider.GetRequiredService<ServiciuSpitale>();
        var spital = spitale.Gaseste("luna");
        await using var db = spitale.DeschideBaza(spital, "test");
        var date = DateSpital.CitesteDin(db);
        var conversie = new ConversieMotor(date, Septembrie, spitale.ProtectieCnp(spital));
        var contract = date.Contracte.Single(x => x.Marca == marca);
        Assert.Contains(contract, conversie.ContracteActive);
        var r = CalculSalariu.Calculeaza(conversie.Intrare(contract), conversie.Parametri);

        Assert.Equal(5, r.ZileConcediuOdihna);
        Assert.Equal(500, r.Prime);
        Assert.True(r.Garzi > 0, "Garda de 12 ore trebuie plătită.");
        Assert.True(r.OreNoapte > 0, "Orele de noapte trebuie să intre în calcul.");
        // Reținerea însăși; în total intră, ca în programul vechi, și impozitul pe norma de hrană.
        Assert.Equal(100, Assert.Single(r.Plata.Retineri).Valoare);
        Assert.True(r.Plata.TotalRetineri >= 100);
    }

    [Fact]
    public async Task Sumele_lunii_scrise_de_mana_intra_in_calcul()
    {
        var (c, n) = await Spital("luna");
        long marca = await Angajeaza(c, n, "1870303400120", "SUME", salariu: 6000);
        string a = $"/api/spital/angajati/{marca}";
        var l = await Citeste<LunaAngajat>(await c.GetAsync($"{a}/luna", Ct));
        Assert.Equal(new SumeLunaDto(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, false, 0, false), l.Sume);

        async Task<RezultatCalcul> Calcul()
        {
            await using var scope = Mediu.Scope();
            var spitale = scope.ServiceProvider.GetRequiredService<ServiciuSpitale>();
            var spital = spitale.Gaseste("luna");
            await using var db = spitale.DeschideBaza(spital, "test");
            var date = DateSpital.CitesteDin(db);
            var conversie = new ConversieMotor(date, Septembrie, spitale.ProtectieCnp(spital));
            return CalculSalariu.Calculeaza(conversie.Intrare(date.Contracte.Single(x => x.Marca == marca)), conversie.Parametri);
        }
        var inainte = await Calcul();

        // Greșelile se arată pe câmpuri: bani, procent prea mare, sumă negativă, bursă la cine n-are bursă.
        var gresit = await c.PutAsJsonAsync($"{a}/sume-luna", new SumeLunaDate(Septembrie, 10.5m, 0, -5, 150, 0, 0, 0, 0, 10, 0, 0, false, 0), OptiuniJson, Ct);
        Assert.Equal(HttpStatusCode.BadRequest, gresit.StatusCode);
        string text = await gresit.Content.ReadAsStringAsync(Ct);
        foreach (var camp in new[] { "premii", "coCompensat", "procentSporSuplimentar", "diferenteBursa" })
        {
            Assert.Contains($"\"{camp}\"", text);
        }
        Assert.Contains("nu are bursă de medic rezident", text);

        l = await Citeste<LunaAngajat>(await c.PutAsJsonAsync($"{a}/sume-luna",
            new SumeLunaDate(Septembrie, Premii: 500, Diferente: -200, CoCompensat: 300, ProcentSporSuplimentar: 10, SporSuplimentarFix: 50,
                DiferentaCMUnitate: 40, DiferentaCMAsigurari: 0, DiferenteNet: 25, DiferenteBursa: 0, ImpozitDiferenta: 7,
                ImpozitNormaHranaSuplimentar: 0, NormaHranaManuala: true, NormaHrana: 120), OptiuniJson, Ct));
        Assert.Equal((500m, -200m, 10m, true, 120m), (l.Sume!.Premii, l.Sume.Diferente, l.Sume.ProcentSporSuplimentar, l.Sume.NormaHranaManuala, l.Sume.NormaHrana));

        var dupa = await Calcul();
        Assert.Equal((0m, 0m, 0m), (inainte.Premii, inainte.Diferente, inainte.SporSuplimentar));
        Assert.Equal((500m, -200m), (dupa.Premii, dupa.Diferente));
        Assert.Equal(inainte.IndemnizatieCO + 300, dupa.IndemnizatieCO);
        // 10% din salariul de 6.000 lei pentru o lună întreagă, plus suma fixă.
        Assert.Equal(650m, dupa.SporSuplimentar);
        Assert.Equal(40m, dupa.CMUnitate);
        Assert.Equal((120m, 7m), (dupa.NormaHrana, dupa.ImpozitDiferenta));

        // În jurnal, cu numele din ecran.
        var jurnal = await Citeste<JurnalDto>(await c.GetAsync($"/api/spital/jurnal?marca={marca}", Ct));
        Assert.Contains(jurnal.Randuri, r => r.Campuri.Any(k => k.Camp == "Diferențe de salariu" && k.Dupa == "-200"));
    }

    [Fact]
    public async Task Consultarea_vede_luna_dar_nu_o_modifica()
    {
        var (c, n) = await Spital("luna");
        long marca = await Angajeaza(c, n, "2900202400168", "CONSULTARE");
        await using (var scope = Mediu.Scope())
        {
            var spitale = scope.ServiceProvider.GetRequiredService<ServiciuSpitale>();
            var conturi = scope.ServiceProvider.GetRequiredService<UserManager<Utilizator>>();
            if (await conturi.FindByEmailAsync("consultare@luna.test.ro") is null)
            {
                await conturi.CreeazaContAsync("consultare@luna.test.ro", "Consultare", Mediu.ParolaTest, Roluri.Consultare, spitale.Gaseste("luna"));
            }
        }
        var consultare = await Logat("consultare@luna.test.ro");
        Assert.Equal(Septembrie, (await Citeste<LunaAngajat>(await consultare.GetAsync($"/api/spital/angajati/{marca}/luna", Ct))).Luna);
        Assert.Equal(HttpStatusCode.Forbidden, (await consultare.PostAsJsonAsync($"/api/spital/angajati/{marca}/prime",
            new PrimaDate(Prima, new(2026, 9, 20), 500), OptiuniJson, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await consultare.PostAsJsonAsync("/api/spital/luna/pornire", new { luna = "2026-09-01" }, Ct)).StatusCode);
    }
}
