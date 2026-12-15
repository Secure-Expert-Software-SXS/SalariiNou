using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Salarii.Catalog;
using Salarii.Domeniu;
using Salarii.Servicii;
using Salarii.Servicii.Documente;
using Salarii.Teste.MultiSpital;

namespace Salarii.Teste.SpitalGol;

/// <summary>
/// A doua poveste „spital gol” (auditul, T6): cazuri mai grele decât cei 4 angajați din <see cref="SpitalGolTeste"/>, tot
/// numai prin API și cu sumele socotite de mână. Septembrie 2026 (22 de zile lucrătoare: 11 în 1–15.09 și 11 în 16–30.09),
/// parametrii din șablon (salariul minim 4325, CAS 25%, CASS 10%, impozit 10%, hrana 347 lei în venitul brut).
/// E: salariul crește prin indexare de la 16.09 (două perioade de salariu în lună).
/// F: o diferență de net de 300 lei scrisă de mână („Alte sume”), care se plătește peste venitul net: statul de plată
/// trebuie să se închidă la vedere și cu ea (auditul, D13).
/// CNP-urile sunt inventate.
/// </summary>
[Collection(ColectieMultiSpital.Nume)]
public sealed class SpitalGolCazuriGreleTeste(MediuMultiSpital m) : TesteApi(m)
{
    private const string Cod = "spitalgreu";
    private static readonly DateOnly Septembrie = new(2026, 9, 1);

    [Fact]
    public async Task Salariu_schimbat_in_luna_si_diferenta_de_net()
    {
        Mediu.SariDacaLipseste();
        string email = $"salarizare@{Cod}.test.ro";
        await using (var scope = Mediu.Scope())
        {
            var spitale = scope.ServiceProvider.GetRequiredService<ServiciuSpitale>();
            var conturi = scope.ServiceProvider.GetRequiredService<UserManager<Utilizator>>();
            if (await conturi.FindByEmailAsync(email) is null)
            {
                var spital = spitale.Creeaza(new SpitalNou(Cod, "Spitalul cazurilor grele"));
                spitale.AplicaSablonNational(spital, "test");
                await conturi.CreeazaContAsync(email, "Salarizare", Mediu.ParolaTest, Roluri.Salarizare, spital);
            }
        }
        var c = await Logat(email);
        const string n = "/api/spital/nomenclatoare";
        long functie = (await Citeste<FunctieDto>(await c.PostAsJsonAsync($"{n}/functii", new FunctieDate("Infirmier", false, false), OptiuniJson, Ct))).Id;
        long loc = (await Citeste<LocMuncaDto>(await c.PostAsJsonAsync($"{n}/locuri-munca", new LocMuncaDate("Secția Medicală"), OptiuniJson, Ct))).Id;
        var toate = await Json(await c.GetAsync(n, Ct));
        long regim = toate.GetProperty("regimuriLucru").EnumerateArray()
            .First(r => r.GetProperty("denumire").GetString()!.EndsWith("8 ore", StringComparison.Ordinal)).GetProperty("id").GetInt64();
        await Citeste<StareLuni>(await c.PostAsJsonAsync("/api/spital/luna/pornire", new { luna = "2026-09-01" }, Ct));
        await CompleteazaDateDeclaratii(c);

        async Task<long> Angajeaza(string cnp, string nume, decimal salariu) =>
            (await Citeste<FisaAngajat>(await c.PostAsJsonAsync("/api/spital/angajati", new DateAngajare
            {
                Persoana = new DatePersonale { Cnp = cnp, Nume = nume, Prenume = "Test" },
                DataAngajare = new(2026, 1, 15),
                Incadrare = new DateIncadrare { FunctieId = functie, LocMuncaId = loc, RegimLucruId = regim, SalariuTarifar = salariu, SalariuMartie2018 = salariu },
                Vechime = new VechimeDate(4, 0, 0, Septembrie),
            }, OptiuniJson, Ct))).Marca;
        long e = await Angajeaza("1800220400210", "ENESCU", 4800);
        long f = await Angajeaza("2830914400226", "FLOREA", 6000);

        // E: indexare 10% de la 16.09: 4800 → 5280 (întreg, fără rotunjire).
        var indexare = await Citeste<IndexareRezultat>(await c.PostAsJsonAsync("/api/spital/indexare",
            new IndexareAplicare(new IndexareDate(new(2026, 9, 16), Procent: 10), [e]), OptiuniJson, Ct));
        Assert.Equal((1, 4800m, 5280m), (indexare.Indexati, indexare.TotalInainte, indexare.TotalDupa));
        // F: diferența de net 300 lei, la „Alte sume”.
        await Citeste<LunaAngajat>(await c.PutAsJsonAsync($"/api/spital/angajati/{f}/sume-luna",
            new SumeLunaDate(Septembrie, 0, 0, 0, 0, 0, 0, 0, 300, 0, 0, 0, false, 0), OptiuniJson, Ct));

        var calcul = await Citeste<CalculLunaDto>(await c.PostAsync("/api/spital/luna/calcul", null, Ct));
        Assert.Equal((2, 0), (calcul.Calculati, calcul.Necalculati));
        var stat = await Citeste<StatDePlata>(await c.GetAsync("/api/spital/luna/stat-de-plata", Ct));
        var r = stat.Grupe.SelectMany(g => g.Randuri).ToDictionary(x => x.Marca);

        // E. Salariul pe perioade: 4800 / 22 × 11 = 2400 (1–15.09) și 5280 / 22 × 11 = 2640 (16–30.09), deci 5040, o
        //    singură dată (nu de două ori, ca la gărzile din programul vechi, I7). Hrana 347 întreagă. Venit brut 5387.
        //    CAS 25% × 5387 = 1346,75 → 1347; CASS 538,7 → 539; venit net 5387 − 1347 − 539 = 3501.
        //    Deducerea, fără persoane în întreținere: 5387 e în tranșa 22 de 50 de lei peste salariul minim
        //    ((5387 − 4325) / 50 = 21,24 → 22), deci 20% − 22 × 0,5% = 9% × 4325 = 389,25 → 389.
        //    Impozit: 10% × (3501 − 389) = 311,2 → 311, minus 10% × 347 = 34,7 → 35, deci 276; baza de impozit afișată
        //    3112 − 347 = 2765. Rețineri: impozitul hranei 35. De plată 3501 − 276 − 35 = 3190.
        var re = r[e];
        Assert.Equal((22m, 5040m, 5387m), (re.ZileLucrate, re.SalariuBaza, re.VenitBrut));
        Assert.Equal((1347m, 539m, 3501m, 389m, 2765m, 276m), (re.Cas, re.Cass, re.VenitNet, re.DeducerePersonala, re.BazaImpozit, re.Impozit));
        Assert.Equal((35m, 0m, 3190m), (re.Retineri, re.SumeAdaugate, re.DePlata));

        // F. Salariul 6000 + hrana 347 = 6347, peste 4325 + 2000: fără deducere. CAS 1586,75 → 1587; CASS 634,7 → 635;
        //    venit net 6347 − 1587 − 635 = 4125. Impozit 10% × 4125 = 412,5 → 413 (rotunjire în sus la jumătate, ca
        //    în programul vechi), minus 35 pentru hrană: 378. Rețineri 35. Diferența de net de 300 nu se impozitează și
        //    se adaugă la plată: 4125 − 378 − 35 + 300 = 4012. Pe stat apare la „Sume adăugate”, deci rândul se închide.
        var rf = r[f];
        Assert.Equal((6347m, 1587m, 635m, 4125m, 0m, 378m), (rf.VenitBrut, rf.Cas, rf.Cass, rf.VenitNet, rf.DeducerePersonala, rf.Impozit));
        Assert.Equal((35m, 300m, 4012m), (rf.Retineri, rf.SumeAdaugate, rf.DePlata));
        foreach (var x in r.Values.Append(stat.Total))
        {
            Assert.Equal(x.DePlata, x.VenitNet - x.Impozit - x.Retineri + x.SumeAdaugate);
        }

        // Fluturașul lui F spune de unde vin cei 300 de lei; recapitulația îi arată la sumele adăugate.
        var fluturas = Assert.Single(await Citeste<List<FluturasSalariu>>(await c.GetAsync($"/api/spital/luna/fluturasi/date?marca={f}", Ct)));
        Assert.Contains(new LinieFluturas("Sume adăugate la plată", "", -300m), fluturas.Retineri);
        var recap = (await Citeste<RecapitulatieDto>(await c.GetAsync("/api/spital/luna/recapitulatie", Ct))).Recapitulatie;
        Assert.Equal(300m, recap.Randuri.Single(x => x.Explicatie == "Sume adăugate la plată (neimpozabile)").Suma);
        Assert.Equal(3190m + 4012, recap.Randuri.Single(x => x.Explicatie == "TOTAL DE PLATĂ").Suma);
    }
}
