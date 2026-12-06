using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Salarii.Catalog;
using Salarii.Date;
using Salarii.Domeniu;
using Salarii.Servicii;

namespace Salarii.Teste.MultiSpital;

/// <summary>
/// Setările spitalului și parametrii legali prin API: o setare schimbată se aplică din luna de lucru, lunile închise
/// își păstrează valoarea, valorile greșite se opresc cu mesaj, consultarea doar citește.
/// </summary>
[Collection(ColectieMultiSpital.Nume)]
public sealed class ApiSetariTeste(MediuMultiSpital m) : TesteApi(m)
{
    private const string Setari = "/api/spital/setari";

    private async Task<(HttpClient Salarizare, HttpClient Consultare)> Spital(string cod)
    {
        Mediu.SariDacaLipseste();
        await using (var scope = Mediu.Scope())
        {
            var spitale = scope.ServiceProvider.GetRequiredService<ServiciuSpitale>();
            var conturi = scope.ServiceProvider.GetRequiredService<UserManager<Utilizator>>();
            var spital = spitale.Creeaza(new SpitalNou(cod, $"Spitalul {cod}"));
            spitale.AplicaSablonNational(spital, "test");
            await conturi.CreeazaContAsync($"salarizare@{cod}.test.ro", "Salarizare", Mediu.ParolaTest, Roluri.Salarizare, spital);
            await conturi.CreeazaContAsync($"consultare@{cod}.test.ro", "Consultare", Mediu.ParolaTest, Roluri.Consultare, spital);
            await conturi.CreeazaContAsync($"admin@{cod}.test.ro", "Administrator", Mediu.ParolaTest, Roluri.AdministratorSpital, spital);
        }
        var c = await Logat($"salarizare@{cod}.test.ro");
        await Citeste<StareLuni>(await c.PostAsJsonAsync("/api/spital/luna/pornire", new { luna = "2026-09-01" }, Ct));
        return (c, await Logat($"consultare@{cod}.test.ro"));
    }

    private static SetareDto Gaseste(SetariDto s, string cod) => s.Grupe.SelectMany(g => g.Setari).Single(x => x.Cod == cod);

    private static Task<HttpResponseMessage> Schimba(HttpClient c, string cod, string valoare) =>
        c.PutAsJsonAsync($"{Setari}/{cod}", new SetareDate(valoare), OptiuniJson, Ct);

    [Fact]
    public async Task O_setare_schimbata_se_aplica_din_luna_de_lucru_iar_lunile_inchise_raman_cum_erau()
    {
        var (c, _) = await Spital("setari");

        var setari = await Citeste<SetariDto>(await c.GetAsync(Setari, Ct));
        Assert.Equal(new DateOnly(2026, 9, 1), setari.Luna);
        Assert.Equal(SetariSpital.Toate.Count, setari.Grupe.Sum(g => g.Setari.Count));
        Assert.Equal("0", Gaseste(setari, SetariSpital.ValoareTichet).Valoare);

        // Valoarea șablonului e din ianuarie 2026; cea nouă se aplică din luna de lucru (septembrie).
        var dinSablon = new PerioadaValoareDto(new(2026, 1, 1), new(2026, 8, 31), "0");
        var tichet = await Citeste<SetareDto>(await Schimba(c, SetariSpital.ValoareTichet, "25,5"));
        Assert.Equal("25.5", tichet.Valoare);
        Assert.Equal([new PerioadaValoareDto(new(2026, 9, 1), null, "25.5"), dinSablon], tichet.Istoric);

        // Septembrie se închide; din octombrie valoarea nouă, septembrie rămâne cu a lui.
        await using (var scope = Mediu.Scope())
        {
            var spitale = scope.ServiceProvider.GetRequiredService<ServiciuSpitale>();
            await using var db = spitale.DeschideBaza(spitale.Gaseste("setari"), "test");
            var sept = await db.Luni.SingleAsync(l => l.Luna == new DateOnly(2026, 9, 1), Ct);
            sept.Inchisa = true;
            db.Luni.Add(new LunaCalcul { Luna = new DateOnly(2026, 10, 1) });
            await db.SaveChangesAsync(Ct);
        }
        tichet = await Citeste<SetareDto>(await Schimba(c, SetariSpital.ValoareTichet, "30"));
        Assert.Equal("30", tichet.Valoare);
        Assert.Equal(
            [new PerioadaValoareDto(new(2026, 10, 1), null, "30"), new PerioadaValoareDto(new(2026, 9, 1), new(2026, 9, 30), "25.5"), dinSablon],
            tichet.Istoric);

        // Aceeași valoare din nou: nimic nou.
        tichet = await Citeste<SetareDto>(await Schimba(c, SetariSpital.ValoareTichet, "30"));
        Assert.Equal(3, tichet.Istoric.Count);

        // Înapoi la valoarea din septembrie: perioada lui octombrie dispare, iar cea din septembrie continuă.
        tichet = await Citeste<SetareDto>(await Schimba(c, SetariSpital.ValoareTichet, "25.5"));
        Assert.Equal([new PerioadaValoareDto(new(2026, 9, 1), null, "25.5"), dinSablon], tichet.Istoric);
        tichet = await Citeste<SetareDto>(await Schimba(c, SetariSpital.ValoareTichet, "30"));

        await using (var scope = Mediu.Scope())
        {
            var spitale = scope.ServiceProvider.GetRequiredService<ServiciuSpitale>();
            await using var db = spitale.DeschideBaza(spitale.Gaseste("setari"), "test");
            var toate = await db.Setari.AsNoTracking().ToListAsync(Ct);
            Assert.Equal(25.5m, new SetariLuna(toate, new DateOnly(2026, 9, 1)).Numar(SetariSpital.ValoareTichet));
            Assert.Equal(30m, new SetariLuna(toate, new DateOnly(2026, 10, 1)).Numar(SetariSpital.ValoareTichet));
            Assert.True(await db.Jurnal.AnyAsync(j => j.Tabel == "setari", Ct));
        }
    }

    [Fact]
    public async Task Valorile_gresite_se_opresc_cu_mesaj()
    {
        var (c, _) = await Spital("setarigresite");

        async Task Greseala(string cod, string valoare, string contine)
        {
            var r = await Schimba(c, cod, valoare);
            Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
            Assert.Contains(contine, Assert.Single((await Probleme(r))["valoare"]), StringComparison.Ordinal);
        }

        await Greseala(SetariSpital.ValoareTichet, "abc", "scrieți un număr");
        await Greseala(SetariSpital.CumulPeCnp, "poate", "alegeți Da sau Nu");
        await Greseala(SetariSpital.TipRetinereAvans, "999", "alegeți din listă");
        await Greseala(SetariSpital.FormulaSindicatMembri, "SalariuNet * 1 / 100", "SALARIUNET");
        await Greseala(SetariSpital.BazaOreNoapte, "ALTCEVA", "alegeți baza de calcul din listă");
        await Greseala(SetariSpital.NeplataZi1DeLa, "31.02.2026", "data nu e validă");
        await Greseala(SetariSpital.GarziNeplatite, "1,999", "tipurile de gardă");
        await Greseala(SetariSpital.CodCaen, "0000", "nu e un cod CAEN");
        await Greseala(SetariSpital.CasaSanatateSpital, "XX", "alegeți casa din listă");
        await Greseala(SetariSpital.Email, "salarizare.spital.ro", "e-mail nu e validă");
        await Greseala(SetariSpital.Telefon, "0213456789012345", "cel mult 15 caractere");

        var necunoscuta = await Schimba(c, "NuExista", "1");
        Assert.Equal(HttpStatusCode.BadRequest, necunoscuta.StatusCode);

        // Valorile bune se scriu în formatul fix: baza cu litere mari, lista de gărzi în ordine.
        Assert.Equal("SALBAZA", (await Citeste<SetareDto>(await Schimba(c, SetariSpital.BazaOreNoapte, "salbaza"))).Valoare);
        var toate = await Json(await c.GetAsync("/api/spital/nomenclatoare", Ct));
        var ids = toate.GetProperty("tipuriGarda").EnumerateArray().Select(t => t.GetProperty("id").GetInt64()).Order().ToList();
        string lista = $"{ids[^1]}, {ids[0]}";
        Assert.Equal($"{ids[0]},{ids[^1]}", (await Citeste<SetareDto>(await Schimba(c, SetariSpital.GarziNeplatite, lista))).Valoare);
        // Datele spitalului pentru D112: CAEN din lista ANAF, casa de sănătate cu literele codului.
        Assert.Equal("8610", (await Citeste<SetareDto>(await Schimba(c, SetariSpital.CodCaen, " 8610 "))).Valoare);
        Assert.Equal("_B", (await Citeste<SetareDto>(await Schimba(c, SetariSpital.CasaSanatateSpital, "_b"))).Valoare);
        Assert.Equal("IS", (await Citeste<SetareDto>(await Schimba(c, SetariSpital.CasaSanatateSpital, "is"))).Valoare);
        Assert.Equal("VenitBrut1 * 1 / 100",
            (await Citeste<SetareDto>(await Schimba(c, SetariSpital.FormulaSindicatMembri, " VenitBrut1 * 1 / 100 "))).Valoare);
    }

    [Fact]
    public async Task Consultarea_citeste_setarile_si_parametrii_dar_nu_le_schimba()
    {
        var (_, consultare) = await Spital("setaricitire");

        var setari = await Citeste<SetariDto>(await consultare.GetAsync(Setari, Ct));
        Assert.NotEmpty(setari.Grupe);
        Assert.Equal(HttpStatusCode.Forbidden, (await Schimba(consultare, SetariSpital.ValoareTichet, "10")).StatusCode);

        var p = await Citeste<ParametriLegaliDto>(await consultare.GetAsync("/api/spital/parametri-legali", Ct));
        Assert.Equal(new DateOnly(2026, 9, 1), p.Luna);
        var minim = p.Grupe.SelectMany(g => g.Parametri).Single(x => x.Cod == CoduriParametri.SalariuMinim);
        Assert.Equal(("Salariul minim brut", "lei"), (minim.Denumire, minim.Unitate));
        Assert.NotNull(minim.Valoare);
        Assert.Equal(10m, Assert.Single(p.Impozit).Procent);
        // Suma neimpozabilă: 200 de lei în septembrie 2026; se văd și perioadele din 2024, 2025 și începutul lui 2026.
        var neimpozabila = p.Grupe.SelectMany(g => g.Parametri).Single(x => x.Cod == CoduriParametri.SumaNeimpozabilaSalariuMinim);
        Assert.Equal(200m, neimpozabila.Valoare);
        Assert.Equal(5, neimpozabila.Istoric.Count);
    }

    private const string Parametri = "/api/spital/parametri-legali";

    private static Task<HttpResponseMessage> ValoareNoua(HttpClient c, string cod, string valoare, string dinLuna) =>
        c.PostAsJsonAsync($"{Parametri}/{cod}", new { valoare, dinLuna }, Ct);

    [Fact]
    public async Task Administratorul_spitalului_adauga_o_valoare_noua_a_unui_parametru_legal_dintr_o_luna_deschisa()
    {
        var (salarizare, consultare) = await Spital("parametrinoi");
        var admin = await Logat("admin@parametrinoi.test.ro");

        // Doar administratorul spitalului.
        Assert.Equal(HttpStatusCode.Forbidden, (await ValoareNoua(salarizare, CoduriParametri.SalariuMinim, "4700", "2027-01-01")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await ValoareNoua(consultare, CoduriParametri.SalariuMinim, "4700", "2027-01-01")).StatusCode);

        var inainte = (await Citeste<ParametriLegaliDto>(await admin.GetAsync(Parametri, Ct)))
            .Grupe.SelectMany(g => g.Parametri).Single(x => x.Cod == CoduriParametri.SalariuMinim);
        var vechi = inainte.Istoric[0];
        Assert.Null(vechi.ValabilPanaLa);
        Assert.False(vechi.AdaugatDeSpital);

        // Legea dă salariul minim nou din ianuarie; luna de lucru (septembrie) rămâne cu valoarea veche.
        var minim = await Citeste<ParametruDto>(await ValoareNoua(admin, CoduriParametri.SalariuMinim, "4.700", "2027-01-01"));
        Assert.Equal(inainte.Valoare, minim.Valoare);
        Assert.Equal(new PerioadaParametruDto(new(2027, 1, 1), null, 4700m, true), minim.Istoric[0]);
        Assert.Equal(vechi with { ValabilPanaLa = new(2026, 12, 31) }, minim.Istoric[1]);
        Assert.Equal(inainte.Istoric.Count + 1, minim.Istoric.Count);

        // Corectată în aceeași lună: aceeași perioadă, altă valoare.
        minim = await Citeste<ParametruDto>(await ValoareNoua(admin, CoduriParametri.SalariuMinim, "4800", "2027-01-01"));
        Assert.Equal(new PerioadaParametruDto(new(2027, 1, 1), null, 4800m, true), minim.Istoric[0]);
        Assert.Equal(inainte.Istoric.Count + 1, minim.Istoric.Count);

        // Înapoi la valoarea veche: perioada adăugată dispare.
        minim = await Citeste<ParametruDto>(await ValoareNoua(admin, CoduriParametri.SalariuMinim, inainte.Valoare!.Value.ToString(System.Globalization.CultureInfo.InvariantCulture), "2027-01-01"));
        Assert.Equal(inainte.Istoric, minim.Istoric);

        // Un parametru cu perioadă stabilită prin lege (suma netaxabilă, iulie–decembrie 2026): valoarea nouă se aplică
        // din septembrie până la sfârșitul acelei perioade.
        var suma = await Citeste<ParametruDto>(await ValoareNoua(admin, CoduriParametri.SumaNeimpozabilaSalariuMinim, "300", "2026-09-01"));
        Assert.Equal(300m, suma.Valoare);
        Assert.Equal(new PerioadaParametruDto(new(2026, 9, 1), new(2026, 12, 31), 300m, true), suma.Istoric[0]);
        Assert.Equal(new PerioadaParametruDto(new(2026, 7, 1), new(2026, 8, 31), 200m, false), suma.Istoric[1]);

        await using var scope = Mediu.Scope();
        var spitale = scope.ServiceProvider.GetRequiredService<ServiciuSpitale>();
        await using var db = spitale.DeschideBaza(spitale.Gaseste("parametrinoi"), "test");
        Assert.True(await db.Jurnal.AnyAsync(j => j.Tabel == "parametri_legali", Ct));
    }

    [Fact]
    public async Task Valorile_gresite_ale_parametrilor_legali_se_opresc_cu_mesaj()
    {
        await Spital("parametrigresiti");
        var admin = await Logat("admin@parametrigresiti.test.ro");

        async Task Greseala(string cod, string valoare, string dinLuna, string camp, string contine)
        {
            var r = await ValoareNoua(admin, cod, valoare, dinLuna);
            Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
            Assert.Contains(contine, Assert.Single((await Probleme(r))[camp]), StringComparison.Ordinal);
        }

        await Greseala(CoduriParametri.SalariuMinim, "4700", "2026-08-01", "dinLuna", "lunile închise nu se schimbă");
        await Greseala(CoduriParametri.SalariuMinim, "4700", "2026-10-15", "dinLuna", "lunile închise nu se schimbă");
        await Greseala(CoduriParametri.SalariuMinim, "abc", "2027-01-01", "valoare", "Scrieți un număr");
        await Greseala(CoduriParametri.SalariuMinim, "4700,555", "2027-01-01", "valoare", "două zecimale");
        await Greseala(CoduriParametri.ProcentCas, "150", "2027-01-01", "valoare", "între 0 și 100");
        await Greseala(CoduriParametri.SumaNeimpozabilaFaraNormaHrana, "2", "2027-01-01", "valoare", "Da sau Nu");
        await Greseala(CoduriParametri.DeducereVarstaTanar, "26,5", "2027-01-01", "valoare", "fără zecimale");
        Assert.Equal(HttpStatusCode.BadRequest, (await ValoareNoua(admin, "NuExista", "1", "2027-01-01")).StatusCode);

        // Procentele cu virgulă se citesc corect.
        var cam = await Citeste<ParametruDto>(await ValoareNoua(admin, CoduriParametri.ProcentCam, "2,5", "2027-01-01"));
        Assert.Equal(2.5m, cam.Istoric[0].Valoare);
    }

    [Fact]
    public void Fiecare_setare_e_intr_o_singura_grupa_si_fiecare_parametru_are_denumire()
    {
        var inGrupe = SetariSpital.Grupe.SelectMany(g => g.Coduri).ToList();
        Assert.Equal(inGrupe.Count, inGrupe.Distinct().Count());
        Assert.Equal(SetariSpital.Toate.Select(d => d.Cod).Order(), inGrupe.Order());

        var coduri = typeof(CoduriParametri).GetFields(BindingFlags.Public | BindingFlags.Static).Select(f => (string)f.GetValue(null)!).Order();
        Assert.Equal(coduri, DefinitiiParametri.Grupe.SelectMany(g => g.Parametri).Select(p => p.Cod).Order());
    }
}
