using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Salarii.Calcul;
using Salarii.Catalog;
using Salarii.Servicii;
using Salarii.Servicii.Exersare;

namespace Salarii.Teste.MultiSpital;

/// <summary>
/// Spitalul de exersare (<see cref="SpitalExersare"/>) și sarcinile din ghidul testului cu un om de la salarizare
/// (docs/18-test-cu-utilizator.md), parcurse prin API în ordinea ghidului: fiecare sarcină trebuie să se poată face, iar la
/// sfârșit luna trebuie să se închidă. Dacă un ecran sau o regulă se schimbă, ghidul se actualizează odată cu testul.
/// </summary>
[Collection(ColectieMultiSpital.Nume)]
public sealed class SpitalExersareTeste(MediuMultiSpital m) : TesteApi(m)
{
    private const string Cod = "exersare";

    [Fact]
    public async Task Sarcinile_din_ghid_se_pot_face_si_luna_se_inchide()
    {
        Mediu.SariDacaLipseste();
        // Ca în consolă: „exersare --cod exersare”.
        await using (var scope = Mediu.Scope())
        {
            var spitale = scope.ServiceProvider.GetRequiredService<ServiciuSpitale>();
            var spital = spitale.Creeaza(new SpitalNou(Cod, "Spitalul de exersare", "RO11223342", "Str. Exersării nr. 1, Iași"));
            spitale.AplicaSablonNational(spital, "test");
            using var db = spitale.DeschideBaza(spital, "test");
            Assert.Equal(28, SpitalExersare.Completeaza(db, spitale.ProtectieCnp(spital)));
        }

        // 1. Prima intrare cu parola provizorie dată de super-admin.
        var admin = await Logat(MediuMultiSpital.SuperAdmin);
        var cont = await Citeste<ContCuParolaDto>(await admin.PostAsJsonAsync($"/api/admin/spitale/{Cod}/utilizatori",
            new ContNouDate("salarizare@exersare.test.ro", "Salarizare Exersare", Roluri.Salarizare), Ct));
        var c = await PrimaIntrare("salarizare@exersare.test.ro", cont.ParolaProvizorie);

        // 2. Fișa unei angajate.
        var lista = await Citeste<List<AngajatInLista>>(await c.GetAsync("/api/spital/angajati", Ct));
        Assert.Equal(28, lista.Count);
        long Marca(string nume) => lista.Single(a => a.Nume == nume).Marca;
        var vlad = await Citeste<FisaAngajat>(await c.GetAsync($"/api/spital/angajati/{Marca("VLAD")}", Ct));
        Assert.Equal("Maria", vlad.Persoana.Prenume);

        var toate = await Json(await c.GetAsync("/api/spital/nomenclatoare", Ct));
        long Id(string lista, Func<string, bool> denumire) =>
            toate.GetProperty(lista).EnumerateArray()
                .Single(x => denumire(x.GetProperty(lista == "banci" ? "nume" : "denumire").GetString()!)).GetProperty("id").GetInt64();

        // 3. Angajarea NEAGU Teodora, de la 16.11.2026.
        var noua = await Citeste<FisaAngajat>(await c.PostAsJsonAsync("/api/spital/angajati", new DateAngajare
        {
            Persoana = new DatePersonale { Cnp = SpitalExersare.Ghid.CnpAngajatNou, Nume = "NEAGU", Prenume = "Teodora" },
            DataAngajare = new(2026, 11, 16),
            Contract = new DateContract
            {
                ContBancar = SpitalExersare.Ghid.IbanAngajatNou, BancaId = Id("banci", d => d == "Banca Transilvania"),
                SindicatId = Id("sindicate", d => d == "Sindicatul spitalului"),
            },
            Incadrare = new DateIncadrare
            {
                FunctieId = Id("functii", d => d == "Asistent medical"), LocMuncaId = Id("locuriMunca", d => d == "Secția ATI"),
                RegimLucruId = Id("regimuriLucru", d => d.EndsWith("8 ore", StringComparison.Ordinal)), SalariuTarifar = SpitalExersare.Ghid.SalariuAngajatNou,
            },
            Vechime = new VechimeDate(3, 2, 0, new(2026, 11, 16)),
            Sporuri = [new SporAcordatDate(Id("sporuri", d => d.EndsWith("(ATI)", StringComparison.Ordinal)))],
        }, OptiuniJson, Ct));
        string L(long marca) => $"/api/spital/angajati/{marca}";

        // 4–7. Concediul de odihnă, certificatul medical, gărzile, reținerea.
        await Citeste<LunaAngajat>(await c.PostAsJsonAsync($"{L(Marca("STAN"))}/concedii",
            new ConcediuDate(Id("tipuriConcediu", d => d == "Concediu de odihnă"), new(2026, 11, 9), new(2026, 11, 13)), OptiuniJson, Ct));
        await Citeste<LunaAngajat>(await c.PostAsJsonAsync($"{L(Marca("CONSTANTIN"))}/concedii-medicale", new ConcediuMedicalDate
        {
            TipConcediuMedicalId = Id("tipuriConcediuMedical", d => d.StartsWith("01 ", StringComparison.Ordinal)),
            Seria = "CCMAI", Numar = "4100871", DeLa = new(2026, 11, 17), PanaLa = new(2026, 11, 20), CodDiagnostic = "M54",
            BazaCalcul = 27300, ZileBazaCalcul = 125, LocPrescriere = LocPrescriere.MedicFamilie,
        }, OptiuniJson, Ct));
        await Citeste<LunaAngajat>(await c.PostAsJsonAsync($"{L(Marca("IONESCU"))}/garzi",
            new GardaDate(Id("tipuriGarda", d => d == "Gardă în zi nelucrătoare"), new(2026, 11, 7), 24), OptiuniJson, Ct));
        await Citeste<LunaAngajat>(await c.PostAsJsonAsync($"{L(Marca("IONESCU"))}/garzi",
            new GardaDate(Id("tipuriGarda", d => d == "Gardă în zi lucrătoare"), new(2026, 11, 12), 16), OptiuniJson, Ct));
        await Citeste<LunaAngajat>(await c.PostAsJsonAsync($"{L(Marca("MARIN"))}/retineri",
            new RetinereDate(Id("tipuriRetinere", d => d == "Rată CAR"), 350), OptiuniJson, Ct));

        // 8. Încetarea contractului lui BRATU Gheorghe la 30.11.2026.
        Assert.Equal(new DateOnly(2026, 11, 30), (await Citeste<FisaAngajat>(await c.PostAsJsonAsync($"{L(Marca("BRATU"))}/incetare",
            new Salarii.Api.CerereIncetare(new(2026, 11, 30)), Ct))).Contract.DataIncetare);

        // 9. Verificarea: problema gravă pusă intenționat (RADU, fără salariul din martie 2018) și plata în numerar a lui BRATU.
        var v = await Citeste<VerificareLuna>(await c.GetAsync("/api/spital/luna/verificare", Ct));
        Assert.Equal((SpitalExersare.Luna, 29, 1), (v.Luna, v.Angajati, v.ProblemeGrave));
        var grava = Assert.Single(v.Probleme, p => p.Grava);
        Assert.Equal((Marca("RADU"), CalculLuna.Tipuri.BazaLipsa), (grava.Marca, grava.Tip));
        Assert.Contains(v.Probleme, p => p.Marca == Marca("BRATU") && p.Tip == ServiciuCalcul.TipFaraCont);
        // Repararea: salariul din martie 2018 completat la încadrare, de la începutul lunii.
        var radu = await Citeste<FisaAngajat>(await c.GetAsync(L(Marca("RADU")), Ct));
        var inc = radu.Incadrari.Last();
        await Citeste<FisaAngajat>(await c.PostAsJsonAsync($"{L(Marca("RADU"))}/incadrari", new Salarii.Api.CerereSchimbareIncadrare(SpitalExersare.Luna,
            new DateIncadrare
            {
                FunctieId = inc.FunctieId!.Value, LocMuncaId = inc.LocMuncaId!.Value, RegimLucruId = inc.RegimLucruId!.Value,
                SalariuTarifar = radu.Salarii.Last().Valoare, SalariuMartie2018 = SpitalExersare.Ghid.SalariuMartie2018Radu,
            }), OptiuniJson, Ct));
        v = await Citeste<VerificareLuna>(await c.GetAsync("/api/spital/luna/verificare", Ct));
        Assert.Equal(0, v.ProblemeGrave);

        // 10. Calculul și statul de plată.
        var calcul = await Citeste<CalculLunaDto>(await c.PostAsync("/api/spital/luna/calcul", null, Ct));
        Assert.Equal((29, 0), (calcul.Calculati, calcul.Necalculati));
        var stat = await Citeste<StatDePlata>(await c.GetAsync("/api/spital/luna/stat-de-plata", Ct));
        var randuri = stat.Grupe.SelectMany(g => g.Randuri).ToDictionary(r => r.Marca);
        Assert.True(randuri[Marca("STAN")].IndemnizatieConcediu > 0);
        Assert.True(randuri[Marca("CONSTANTIN")].ConcediiMedicale > 0);
        Assert.True(randuri[Marca("IONESCU")].Garzi > 0);
        Assert.True(randuri[Marca("RADU")].Garzi > 0);
        Assert.True(randuri[noua.Marca].SalariuBaza > 0);
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync($"/api/spital/luna/fluturasi?marca={Marca("STAN")}", Ct)).StatusCode);

        // 11. Foaia de prezență a Chirurgiei și lista reținerilor.
        var foaie = (await Citeste<ListaLunaraDto>(await c.GetAsync("/api/spital/luna/liste/prezenta?loc=Secția Chirurgie generală", Ct))).Lista;
        Assert.Equal("Secția Chirurgie generală", Assert.Single(foaie.Grupe).Titlu);
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/api/spital/luna/liste/prezenta/pdf?loc=Secția Chirurgie generală", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/api/spital/luna/liste/retineri/pdf", Ct)).StatusCode);

        // 12. Plata pe card: Banca Transilvania și BRD, fără probleme.
        var plata = await Citeste<PlataCardDto>(await c.GetAsync("/api/spital/plata-card", Ct));
        Assert.Empty(plata.Probleme);
        Assert.Equal(["BRD", "Banca Transilvania"], plata.Banci.Select(b => b.Banca).Order(StringComparer.Ordinal));
        var bt = plata.Banci.Single(b => b.Banca == "Banca Transilvania");
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync($"/api/spital/plata-card/lista?luna=2026-11-01&banca={bt.BancaId}", Ct)).StatusCode);

        // 13. D112: fără probleme, fișierul se descarcă.
        var d112 = await Citeste<D112Dto>(await c.GetAsync("/api/spital/declaratii/d112", Ct));
        Assert.True(d112.SePoateDescarca, string.Join("; ", d112.Probleme.Select(p => p.Mesaj)));
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/api/spital/declaratii/d112/fisier", Ct)).StatusCode);

        // 14. Închiderea lunii.
        var inchidere = await Citeste<VerificareInchidere>(await c.GetAsync("/api/spital/luna/inchidere", Ct));
        Assert.True(inchidere.SePoateInchide, string.Join("; ", inchidere.Probleme));
        Assert.Equal(HttpStatusCode.OK, (await c.PostAsync("/api/spital/luna/inchidere", null, Ct)).StatusCode);
    }
}
