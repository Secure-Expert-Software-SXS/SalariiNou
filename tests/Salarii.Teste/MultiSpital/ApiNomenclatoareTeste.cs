using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Salarii.Catalog;
using Salarii.Servicii;

namespace Salarii.Teste.MultiSpital;

/// <summary>Nomenclatoarele spitalului prin API: adăugare, modificare, validare, drepturi și separarea spitalelor.</summary>
[Collection(ColectieMultiSpital.Nume)]
public sealed class ApiNomenclatoareTeste(MediuMultiSpital m) : TesteApi(m)
{
    private const string Baza = "/api/spital/nomenclatoare";

    [Fact]
    public async Task Salarizarea_adauga_si_modifica_nomenclatoarele()
    {
        var alfa = await Logat(MediuMultiSpital.UtilizatorAlfa);

        var functie = await Citeste<FunctieDto>(await alfa.PostAsJsonAsync($"{Baza}/functii",
            new FunctieDate("Asistent medical", false, false, CategorieOug63.AsistentiTehnicieni), OptiuniJson, Ct));
        Assert.True(functie.Id > 0);
        Assert.Equal(CategorieOug63.AsistentiTehnicieni, functie.CategorieOug63);

        var loc = await Citeste<LocMuncaDto>(await alfa.PostAsJsonAsync($"{Baza}/locuri-munca", new LocMuncaDate("Secția Interne", "010"), OptiuniJson, Ct));
        var sporProcent = await Citeste<SporDto>(await alfa.PostAsJsonAsync($"{Baza}/sporuri",
            new SporDate("Spor condiții periculoase", null, FelSpor.Obisnuit, ModCalculSpor.ProcentDinSalariu, 15, SePlatesteSiInConcediu: true), OptiuniJson, Ct));
        var sporFix = await Citeste<SporDto>(await alfa.PostAsJsonAsync($"{Baza}/sporuri",
            new SporDate("Indemnizație de conducere", "Ind cond", FelSpor.IndemnizatieConducere, ModCalculSpor.ProcentDinSalariu, 20), OptiuniJson, Ct));
        var retinere = await Citeste<TipRetinereDto>(await alfa.PostAsJsonAsync($"{Baza}/tipuri-retinere",
            new TipRetinereDate("Cotizație casa de ajutor", ModCalculRetinere.ProcentDinSalariulTarifar, 1.5m), OptiuniJson, Ct));
        await Citeste<SindicatDto>(await alfa.PostAsJsonAsync($"{Baza}/sindicate", new SindicatDate("Sindicatul Sanitas", "VenitBrut1 * 1 / 100"), OptiuniJson, Ct));
        await Citeste<BancaDto>(await alfa.PostAsJsonAsync($"{Baza}/banci", new BancaDate("Banca de test"), OptiuniJson, Ct));
        await Citeste<TipPrimaDto>(await alfa.PostAsJsonAsync($"{Baza}/tipuri-prima", new TipPrimaDate("Premiu anual"), OptiuniJson, Ct));

        Assert.Equal(1.5m, retinere.Procent);
        Assert.True(sporProcent.SePlatesteSiInConcediu);
        Assert.Equal("Spor condiți", sporProcent.DenumireScurta);

        // Modificarea: denumirea și procentul se schimbă, felul rămâne.
        var modificat = await Citeste<SporDto>(await alfa.PutAsJsonAsync($"{Baza}/sporuri/{sporProcent.Id}",
            sporProcent with { Denumire = "Spor condiții deosebit de periculoase", Procent = 25 }, OptiuniJson, Ct));
        Assert.Equal(25, modificat.Procent);
        Assert.Equal(sporProcent.Id, modificat.Id);

        // Toate listele odată.
        var toate = await Json(await alfa.GetAsync(Baza, Ct));
        Assert.Contains(toate.GetProperty("functii").EnumerateArray(), f => f.GetProperty("denumire").GetString() == "Asistent medical");
        Assert.Contains(toate.GetProperty("sporuri").EnumerateArray(), s => s.GetProperty("fel").GetString() == "IndemnizatieConducere");

        // În baza spitalului se scriu codurile pe care le folosește motorul de calcul, iar modificările intră în jurnal.
        await using var scope = Mediu.Scope();
        var spitale = scope.ServiceProvider.GetRequiredService<ServiciuSpitale>();
        await using var db = spitale.DeschideBaza(spitale.Gaseste("alfa"), "test");
        var spor = await db.Sporuri.SingleAsync(s => s.Id == sporProcent.Id, Ct);
        Assert.Equal((Vocabular.TipPlatitSiInConcediu, "Procent Salar", 25m), (spor.Tip, spor.ModCalcul, spor.Procent));
        var fix = await db.Sporuri.SingleAsync(s => s.Id == sporFix.Id, Ct);
        Assert.Equal((Vocabular.TipConducere, "Procent Salar", 20m, "Ind cond"), (fix.Tip, fix.ModCalcul, fix.Procent, fix.Abreviere));
        var r = await db.TipuriRetinere.SingleAsync(x => x.Id == retinere.Id, Ct);
        Assert.Equal(("Procent Sal Tarifar", 0.015m, "ALTE"), (r.ModCalcul, r.Procent, r.Tip));
        Assert.Equal("PersonalSpecialitateMedical_AsistentiTehnicieni", (await db.Functii.SingleAsync(f => f.Id == functie.Id, Ct)).TipAngajatOug63);
        Assert.Equal("010", (await db.LocuriMunca.SingleAsync(l => l.Id == loc.Id, Ct)).Ordine);
        Assert.True(await db.Jurnal.AnyAsync(j => j.Utilizator == MediuMultiSpital.UtilizatorAlfa && j.Operatie == "Modificare", Ct));
    }

    [Fact]
    public async Task Datele_gresite_sunt_explicate_pe_campuri()
    {
        var alfa = await Logat(MediuMultiSpital.UtilizatorAlfa);
        await Citeste<FunctieDto>(await alfa.PostAsJsonAsync($"{Baza}/functii", new FunctieDate("Infirmieră", false, false), OptiuniJson, Ct));

        var p = await Probleme(await alfa.PostAsJsonAsync($"{Baza}/functii", new FunctieDate("  INFIRMIERĂ ", false, false), OptiuniJson, Ct));
        Assert.Contains("Există deja", Assert.Single(p["denumire"]));

        p = await Probleme(await alfa.PostAsJsonAsync($"{Baza}/sporuri", new SporDate(" ", null, FelSpor.Obisnuit, ModCalculSpor.ProcentDinSalariu, 0), OptiuniJson, Ct));
        Assert.Contains("denumire", p.Keys);
        Assert.Contains("procent", p.Keys);

        p = await Probleme(await alfa.PostAsJsonAsync($"{Baza}/tipuri-retinere",
            new TipRetinereDate("Avans dublu", ModCalculRetinere.SumaFixa, EsteAvans: true, EsteAvansConcediu: true), OptiuniJson, Ct));
        Assert.Contains("esteAvans", p.Keys);

        // Auditul, I9: indemnizația de conducere în sumă fixă ar ieși 0 lei la calcul, deci nu se primește (întrebarea 61).
        p = await Probleme(await alfa.PostAsJsonAsync($"{Baza}/sporuri",
            new SporDate("Conducere fixă", null, FelSpor.IndemnizatieConducere, ModCalculSpor.SumaFixa, ValoareImplicita: 500), OptiuniJson, Ct));
        Assert.Contains("procent din salariu", Assert.Single(p["modCalcul"]));

        // Un spor nou nu poate fi „din programul vechi”.
        p = await Probleme(await alfa.PostAsJsonAsync($"{Baza}/sporuri", new SporDate("Spor Covid", null, FelSpor.DinProgramulVechi, ModCalculSpor.SumaFixa), OptiuniJson, Ct));
        Assert.Contains("fel", p.Keys);

        // Formula sindicatului se verifică la salvare, nu abia la calculul lunii.
        p = await Probleme(await alfa.PostAsJsonAsync($"{Baza}/sindicate", new SindicatDate("Sindicat greșit", "VenitBrut * 1 /"), OptiuniJson, Ct));
        Assert.Contains("formula", p.Keys);
        p = await Probleme(await alfa.PostAsJsonAsync($"{Baza}/sindicate", new SindicatDate("Sindicat necunoscut", "SalariuNet * 1 / 100"), OptiuniJson, Ct));
        Assert.Contains("SALARIUNET", Assert.Single(p["formula"]));
        await Citeste<SindicatDto>(await alfa.PostAsJsonAsync($"{Baza}/sindicate", new SindicatDate("Sindicat bun", "SalBazaZl * 0.5 / 100"), OptiuniJson, Ct));

        var r = await alfa.PutAsJsonAsync($"{Baza}/banci/999999", new BancaDate("Banca lipsă"), OptiuniJson, Ct);
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Contains("nu există", await Detaliu(r));
    }

    [Fact]
    public async Task Consultarea_poate_doar_citi_si_fiecare_spital_isi_vede_doar_nomenclatoarele_lui()
    {
        await using (var scope = Mediu.Scope())
        {
            var spitale = scope.ServiceProvider.GetRequiredService<ServiciuSpitale>();
            var conturi = scope.ServiceProvider.GetRequiredService<Microsoft.AspNetCore.Identity.UserManager<Utilizator>>();
            if (await conturi.FindByEmailAsync("consultare@alfa.test.ro") is null)
            {
                await conturi.CreeazaContAsync("consultare@alfa.test.ro", "Consultare alfa", Mediu.ParolaTest, Roluri.Consultare, spitale.Gaseste("alfa"));
            }
        }
        var alfa = await Logat(MediuMultiSpital.UtilizatorAlfa);
        var consultare = await Logat("consultare@alfa.test.ro");
        var beta = await Logat(MediuMultiSpital.UtilizatorBeta);

        var sindicat = await Citeste<SindicatDto>(await alfa.PostAsJsonAsync($"{Baza}/sindicate", new SindicatDate("Sindicatul Alfa", "0"), OptiuniJson, Ct));

        Assert.Contains(await Citeste<List<SindicatDto>>(await consultare.GetAsync($"{Baza}/sindicate", Ct)), s => s.Id == sindicat.Id);
        Assert.Equal(HttpStatusCode.Forbidden, (await consultare.PostAsJsonAsync($"{Baza}/sindicate", new SindicatDate("Alt sindicat", "0"), OptiuniJson, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await consultare.PutAsJsonAsync($"{Baza}/sindicate/{sindicat.Id}", new SindicatDate("Redenumit", "0"), OptiuniJson, Ct)).StatusCode);

        Assert.DoesNotContain(await Citeste<List<SindicatDto>>(await beta.GetAsync($"{Baza}/sindicate", Ct)), s => s.Denumire == "Sindicatul Alfa");
        // Beta poate avea un sindicat cu același nume: nomenclatoarele sunt ale fiecărui spital.
        await Citeste<SindicatDto>(await beta.PostAsJsonAsync($"{Baza}/sindicate", new SindicatDate("Sindicatul Alfa", "0"), OptiuniJson, Ct));
    }

    [Fact]
    public async Task Un_spital_configurat_din_sablon_are_listele_nationale()
    {
        Mediu.SariDacaLipseste();
        await using (var scope = Mediu.Scope())
        {
            var spitale = scope.ServiceProvider.GetRequiredService<ServiciuSpitale>();
            var conturi = scope.ServiceProvider.GetRequiredService<Microsoft.AspNetCore.Identity.UserManager<Utilizator>>();
            var spital = spitale.Creeaza(new SpitalNou("nomenclator", "Spitalul nomenclator"));
            spitale.AplicaSablonNational(spital, "test");
            await conturi.CreeazaContAsync("salarizare@nomenclator.test.ro", "Salarizare", Mediu.ParolaTest, Roluri.Salarizare, spital);
        }
        var client = await Logat("salarizare@nomenclator.test.ro");
        var toate = await Json(await client.GetAsync(Baza, Ct));
        foreach (var lista in new[] { "regimuriLucru", "tipuriConcediu", "tipuriConcediuMedical", "tipuriGarda", "gradeHandicap", "gradatii", "grade", "tipuriPrima", "banci" })
        {
            Assert.True(toate.GetProperty(lista).GetArrayLength() > 0, $"Lista {lista} e goală.");
        }
        // Ce e al spitalului pornește gol.
        foreach (var lista in new[] { "functii", "locuriMunca", "sporuri", "tipuriRetinere", "sindicate" })
        {
            Assert.Equal(0, toate.GetProperty(lista).GetArrayLength());
        }
        // Băncile vin din șablon (spitalul le poate modifica), fiecare cu codul din IBAN după care se recunoaște contul.
        Assert.All(toate.GetProperty("banci").EnumerateArray(), b => Assert.Equal(4, b.GetProperty("codIban").GetString()!.Length));
    }
}
