using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Salarii.Calcul;
using Salarii.Catalog;
using Salarii.Date;
using Salarii.Domeniu;
using Salarii.Servicii;

namespace Salarii.Teste.MultiSpital;

/// <summary>
/// Angajarea și fișa angajatului prin API, pe un spital configurat doar din șablon (fără date din programul vechi).
/// CNP-urile sunt inventate (corecte ca formă).
/// </summary>
[Collection(ColectieMultiSpital.Nume)]
public sealed class ApiPersonalTeste(MediuMultiSpital m) : TesteApi(m)
{
    private const string Cod = "personal";
    private const string Salarizare = "salarizare@personal.test.ro";
    private const string Consultare = "consultare@personal.test.ro";
    private const string Contabilitate = "contabilitate@personal.test.ro";
    private static readonly DateOnly Angajare = new(2026, 9, 1);

    private sealed record Nomenclatoare(long Functie, long FunctieConducere, long Loc, long Regim8, long RegimJumatate,
        long SporProcent, long SporFix, long Banca, long Sindicat);

    private static Nomenclatoare? _nom;

    /// <summary>Spitalul de test (o singură dată): din șablon, cu nomenclatoarele lui și două conturi.</summary>
    private async Task<(HttpClient Client, Nomenclatoare Nom)> Pregateste()
    {
        Mediu.SariDacaLipseste();
        await using (var scope = Mediu.Scope())
        {
            var spitale = scope.ServiceProvider.GetRequiredService<ServiciuSpitale>();
            var conturi = scope.ServiceProvider.GetRequiredService<UserManager<Utilizator>>();
            if (await conturi.FindByEmailAsync(Salarizare) is null)
            {
                var spital = spitale.Creeaza(new SpitalNou(Cod, "Spitalul personal"));
                spitale.AplicaSablonNational(spital, "test");
                await conturi.CreeazaContAsync(Salarizare, "Salarizare", Mediu.ParolaTest, Roluri.Salarizare, spital);
                await conturi.CreeazaContAsync(Consultare, "Consultare", Mediu.ParolaTest, Roluri.Consultare, spital);
                await conturi.CreeazaContAsync(Contabilitate, "Contabilitate", Mediu.ParolaTest, Roluri.Contabilitate, spital);
            }
        }
        var c = await Logat(Salarizare);
        if (_nom is null)
        {
            const string n = "/api/spital/nomenclatoare";
            var toate = await Json(await c.GetAsync(n, Ct));
            long Regim(string text) => toate.GetProperty("regimuriLucru").EnumerateArray()
                .First(r => r.GetProperty("denumire").GetString()!.StartsWith(text, StringComparison.Ordinal)).GetProperty("id").GetInt64();
            _nom = new Nomenclatoare(
                (await Citeste<FunctieDto>(await c.PostAsJsonAsync($"{n}/functii", new FunctieDate("Asistent medical", false, false), OptiuniJson, Ct))).Id,
                (await Citeste<FunctieDto>(await c.PostAsJsonAsync($"{n}/functii", new FunctieDate("Medic șef secție", true, true), OptiuniJson, Ct))).Id,
                (await Citeste<LocMuncaDto>(await c.PostAsJsonAsync($"{n}/locuri-munca", new LocMuncaDate("Secția Interne"), OptiuniJson, Ct))).Id,
                Regim("Normă întreagă, 8 ore"),
                Regim("Jumătate de normă (4 din 8"),
                (await Citeste<SporDto>(await c.PostAsJsonAsync($"{n}/sporuri",
                    new SporDate("Spor condiții", null, FelSpor.Obisnuit, ModCalculSpor.ProcentDinSalariu, 15, SePlatesteSiInConcediu: true), OptiuniJson, Ct))).Id,
                (await Citeste<SporDto>(await c.PostAsJsonAsync($"{n}/sporuri",
                    new SporDate("Spor fix de test", null, FelSpor.Obisnuit, ModCalculSpor.SumaFixa), OptiuniJson, Ct))).Id,
                (await Citeste<BancaDto>(await c.PostAsJsonAsync($"{n}/banci", new BancaDate("Banca de test"), OptiuniJson, Ct))).Id,
                (await Citeste<SindicatDto>(await c.PostAsJsonAsync($"{n}/sindicate", new SindicatDate("Sindicatul de test", "0"), OptiuniJson, Ct))).Id);
        }
        return (c, _nom);
    }

    private static DateAngajare Angajat(Nomenclatoare n, string cnp, string nume, long? marca = null, bool existenta = false,
        FelContract fel = FelContract.ContractDeMunca, string? casa = null, int conditii = 0) => new()
    {
        Persoana = new DatePersonale
        {
            Cnp = cnp,
            Nume = nume,
            Prenume = "Ion  Andrei ",
            Localitate = "Iași",
            PersoaneIntretinere = [new PersoanaIntretinereDate("POPESCU", "Ana", "6150203400053", RudaIntretinere.Copil, LaScoala: true)],
        },
        PersoanaExistenta = existenta,
        Marca = marca,
        DataAngajare = Angajare,
        Contract = Contract(n, fel, casa),
        Incadrare = new DateIncadrare { FunctieId = n.Functie, LocMuncaId = n.Loc, RegimLucruId = n.Regim8, SalariuTarifar = 5000, ConditiiMunca = conditii },
        Vechime = new VechimeDate(7, 2, 0),
        Sporuri = [new SporAcordatDate(n.SporProcent), new SporAcordatDate(n.SporFix, 200)],
    };

    private static DateContract Contract(Nomenclatoare n, FelContract fel = FelContract.ContractDeMunca, string? casa = null) => new()
    {
        Fel = fel, BancaId = n.Banca, ContBancar = "RO49 AAAA 1B31 0075 9384 0000", SindicatId = n.Sindicat, NrContract = 123, CasaAsigurari = casa,
    };

    [Fact]
    public async Task Angajarea_scrie_fisa_completa_pe_care_motorul_o_poate_calcula()
    {
        var (c, n) = await Pregateste();
        var fisa = await Citeste<FisaAngajat>(await c.PostAsJsonAsync("/api/spital/angajati", Angajat(n, "1850315400010", "POPESCU", marca: 101), OptiuniJson, Ct));

        Assert.Equal(101, fisa.Marca);
        Assert.Equal(("POPESCU", "Ion Andrei", "M", new DateOnly(1985, 3, 15)), (fisa.Persoana.Nume, fisa.Persoana.Prenume, fisa.Persoana.Sex, fisa.Persoana.DataNasterii));
        Assert.Equal("1850315400010", fisa.Persoana.Cnp);
        var copil = Assert.Single(fisa.Persoana.PersoaneIntretinere);
        Assert.Equal((RudaIntretinere.Copil, true), (copil.Ruda, copil.LaScoala));
        Assert.Equal((FelContract.ContractDeMunca, true, "RO49AAAA1B31007593840000", (long?)n.Sindicat),
            (fisa.Contract.Fel, fisa.Contract.LocDeMuncaPrincipal, fisa.Contract.ContBancar, fisa.Contract.SindicatId));
        var inc = Assert.Single(fisa.Incadrari);
        // 7 ani de vechime: tranșa 5–10 ani din grila națională (gradația 3).
        Assert.Equal((Angajare, (DateOnly?)null, 8m, 3), (inc.DeLa, inc.PanaLa, inc.OrePeZi, inc.GradatieId));
        Assert.Null(inc.CategorieOug63);
        Assert.Equal(5000, Assert.Single(fisa.Salarii).Valoare);
        Assert.Equal([(n.SporProcent, 0m), (n.SporFix, 200m)], fisa.Sporuri.Select(s => (s.SporId, s.Valoare)));
        Assert.All(fisa.Sporuri, s => Assert.Equal((Angajare, (DateOnly?)null), (s.DeLa, s.PanaLa)));

        // În bază: CNP-ul doar criptat, iar motorul calculează angajatul (sporurile fără dată de sfârșit inclusiv).
        await using var scope = Mediu.Scope();
        var spitale = scope.ServiceProvider.GetRequiredService<ServiciuSpitale>();
        var spital = spitale.Gaseste(Cod);
        await using var db = spitale.DeschideBaza(spital, "test");
        var persoana = await db.Persoane.SingleAsync(p => p.Contracte.Any(x => x.Marca == 101), Ct);
        Assert.DoesNotContain("1850315400010", System.Text.Encoding.ASCII.GetString(persoana.CnpCriptat));
        var date = DateSpital.CitesteDin(db);
        var conversie = new ConversieMotor(date, Angajare, spitale.ProtectieCnp(spital));
        var r = CalculSalariu.Calculeaza(conversie.Intrare(date.Contracte.Single(x => x.Marca == 101)), conversie.Parametri);
        Assert.Equal(5000, r.SalariuTarifar);
        Assert.True(r.VenitBrut > 5000, $"Venitul brut {r.VenitBrut} ar trebui să includă sporurile.");
        Assert.True(r.Plata.DePlata > 0);
    }

    /// <summary>
    /// Auditul, C4: felul pensiei (doar limita de vârstă scutește de baza minimă) și bifa de elev sau student (scutește sub 26
    /// de ani) se salvează în fișă și ajung la calcul.
    /// </summary>
    [Fact]
    public async Task Felul_pensiei_si_bifa_de_student_ajung_la_calcul()
    {
        var (c, n) = await Pregateste();
        var student = await Citeste<FisaAngajat>(await c.PostAsJsonAsync("/api/spital/angajati", Angajat(n, "6050615400011", "STUDENTA", marca: 151), OptiuniJson, Ct));
        var pensionar = await Citeste<FisaAngajat>(await c.PostAsJsonAsync("/api/spital/angajati", Angajat(n, "1500202400013", "PENSIONAR", marca: 152), OptiuniJson, Ct));
        async Task<PersoanaDto> Modifica(FisaAngajat f, bool pensie, bool limita, bool elev) =>
            await Citeste<PersoanaDto>(await c.PutAsJsonAsync($"/api/spital/persoane/{f.Persoana.Id}", new DatePersonale
            {
                Cnp = f.Persoana.Cnp, Nume = f.Persoana.Nume, Prenume = f.Persoana.Prenume,
                Pensionar = pensie, PensieLimitaVarsta = limita, ElevStudent = elev,
            }, OptiuniJson, Ct));

        var p = await Modifica(student, false, false, true);
        Assert.Equal((false, false, true), (p.Pensionar, p.PensieLimitaVarsta, p.ElevStudent));
        // Pensia pentru limită de vârstă e și pensie, chiar dacă nu s-a bifat separat.
        p = await Modifica(pensionar, false, true, false);
        Assert.Equal((true, true, false), (p.Pensionar, p.PensieLimitaVarsta, p.ElevStudent));

        await using var scope = Mediu.Scope();
        var spitale = scope.ServiceProvider.GetRequiredService<ServiciuSpitale>();
        var spital = spitale.Gaseste(Cod);
        IntrareAngajat Intrare(long marca)
        {
            using var db = spitale.DeschideBaza(spital, "test");
            var date = DateSpital.CitesteDin(db);
            return new ConversieMotor(date, Angajare, spitale.ProtectieCnp(spital)).Intrare(date.Contracte.Single(x => x.Marca == marca));
        }
        Assert.Equal((false, true), (Intrare(151).PensionarLimitaVarsta, Intrare(151).ElevStudentSub26));    // 21 de ani
        Assert.Equal((true, true, false), (Intrare(152).Pensionar, Intrare(152).PensionarLimitaVarsta, Intrare(152).ElevStudentSub26));

        // Alt fel de pensie: pensionar (fără șomaj), dar fără scutirea de la baza minimă.
        await Modifica(pensionar, true, false, false);
        Assert.Equal((true, false), (Intrare(152).Pensionar, Intrare(152).PensionarLimitaVarsta));
    }

    [Fact]
    public async Task Greselile_de_la_angajare_sunt_aratate_pe_campuri()
    {
        var (c, n) = await Pregateste();
        var gresit = new DateAngajare
        {
            Persoana = new DatePersonale { Cnp = "1850315400011", Nume = " " },
            DataAngajare = Angajare,
            Contract = new DateContract { ContBancar = "RO49AAAA1B31007593840001" },
            Incadrare = new DateIncadrare { FunctieId = 999, LocMuncaId = n.Loc, RegimLucruId = n.Regim8, SalariuTarifar = 0 },
            Vechime = new VechimeDate(7, 12, 0),
            Sporuri = [new SporAcordatDate(n.SporFix)],
        };
        var p = await Probleme(await c.PostAsJsonAsync("/api/spital/angajati", gresit, OptiuniJson, Ct));
        Assert.Contains("cifra de control", p["persoana.cnp"][0]);
        Assert.Contains("persoana.nume", p.Keys);
        Assert.Contains("persoana.prenume", p.Keys);
        Assert.Contains("incadrare.functieId", p.Keys);
        Assert.Contains("incadrare.salariuTarifar", p.Keys);
        Assert.Contains("contract.contBancar", p.Keys);
        Assert.Contains("contract.bancaId", p.Keys);
        Assert.Contains("vechime.luni", p.Keys);
        Assert.Contains("Spor fix de test", p["sporuri[0].valoare"][0]);

        // Casa de sănătate și condițiile de muncă: doar din listele D112.
        var bun = Angajat(n, "1850315400037", "IONESCU", casa: "CASMB", conditii: 4);
        p = await Probleme(await c.PostAsJsonAsync("/api/spital/angajati", bun, OptiuniJson, Ct));
        Assert.Equal(["contract.casaAsigurari", "incadrare.conditiiMunca"], p.Keys.Order());
    }

    [Fact]
    public async Task Casa_de_sanatate_lipsa_e_a_spitalului_iar_conditiile_de_munca_se_pastreaza_pe_incadrare()
    {
        var (c, n) = await Pregateste();
        var casa = await c.PutAsJsonAsync($"/api/spital/setari/{SetariSpital.CasaSanatateSpital}", new SetareDate("IS"), OptiuniJson, Ct);
        Assert.True(casa.IsSuccessStatusCode);

        var date = Angajat(n, "2900101400049", "DEOSEBIT", marca: 301, conditii: 19);
        var fisa = await Citeste<FisaAngajat>(await c.PostAsJsonAsync("/api/spital/angajati", date, OptiuniJson, Ct));
        Assert.Equal("IS", fisa.Contract.CasaAsigurari);
        Assert.Equal(19, Assert.Single(fisa.Incadrari).ConditiiMunca);

        // O casă aleasă se scrie cu literele codului; golită, revine la a spitalului.
        fisa = await Citeste<FisaAngajat>(await c.PutAsJsonAsync("/api/spital/angajati/301/contract", Contract(n, casa: "cj"), OptiuniJson, Ct));
        Assert.Equal("CJ", fisa.Contract.CasaAsigurari);
        fisa = await Citeste<FisaAngajat>(await c.PutAsJsonAsync("/api/spital/angajati/301/contract", Contract(n, casa: ""), OptiuniJson, Ct));
        Assert.Equal("IS", fisa.Contract.CasaAsigurari);
    }

    [Fact]
    public async Task Aceeasi_persoana_poate_avea_mai_multe_contracte_doar_cerut_explicit()
    {
        var (c, n) = await Pregateste();
        await Citeste<FisaAngajat>(await c.PostAsJsonAsync("/api/spital/angajati", Angajat(n, "2850723400025", "IONESCU"), OptiuniJson, Ct));

        var p = await Probleme(await c.PostAsJsonAsync("/api/spital/angajati", Angajat(n, "2850723400025", "IONESCU"), OptiuniJson, Ct));
        Assert.Contains("Există deja o persoană cu acest CNP: IONESCU", p["persoana.cnp"][0]);

        var garzi = await Citeste<FisaAngajat>(await c.PostAsJsonAsync("/api/spital/angajati",
            Angajat(n, "2850723400025", "ignorat", existenta: true, fel: FelContract.Garzi), OptiuniJson, Ct));
        Assert.Equal("IONESCU", garzi.Persoana.Nume);
        Assert.Equal(FelContract.Garzi, garzi.Contract.Fel);
        var prima = Assert.Single(garzi.AlteContracte);

        var gasita = await c.PostAsJsonAsync("/api/spital/persoane/cauta-cnp", new { cnp = "2850723400025" }, Ct);
        var json = await Json(gasita);
        Assert.Equal(2, json.GetProperty("persoana").GetProperty("contracte").GetArrayLength());
        json = await Json(await c.PostAsJsonAsync("/api/spital/persoane/cauta-cnp", new { cnp = "1901120400038" }, Ct));
        Assert.Equal(System.Text.Json.JsonValueKind.Null, json.GetProperty("persoana").ValueKind);

        p = await Probleme(await c.PostAsJsonAsync("/api/spital/angajati", Angajat(n, "1901120400038", "VASILE", marca: prima.Marca), OptiuniJson, Ct));
        Assert.Contains("e deja folosită", p["marca"][0]);
    }

    [Fact]
    public async Task Schimbarile_se_scriu_pe_perioade_si_incetarea_scoate_din_lista_activilor()
    {
        var (c, n) = await Pregateste();
        var fisa = await Citeste<FisaAngajat>(await c.PostAsJsonAsync("/api/spital/angajati", Angajat(n, "5150609400044", "GEORGESCU"), OptiuniJson, Ct));
        string a = $"/api/spital/angajati/{fisa.Marca}";

        // Salariu nou și jumătate de normă de la 1 noiembrie; de două ori aceeași dată = corectare.
        var noua = new DateIncadrare { FunctieId = n.Functie, LocMuncaId = n.Loc, RegimLucruId = n.RegimJumatate, SalariuTarifar = 5500 };
        await Citeste<FisaAngajat>(await c.PostAsJsonAsync($"{a}/incadrari", new CerereSchimbareIncadrareTest(new(2026, 11, 1), noua), OptiuniJson, Ct));
        fisa = await Citeste<FisaAngajat>(await c.PostAsJsonAsync($"{a}/incadrari",
            new CerereSchimbareIncadrareTest(new(2026, 11, 1), new DateIncadrare { FunctieId = n.Functie, LocMuncaId = n.Loc, RegimLucruId = n.RegimJumatate, SalariuTarifar = 5600 }), OptiuniJson, Ct));
        Assert.Equal([(Angajare, (DateOnly?)new DateOnly(2026, 10, 31)), (new DateOnly(2026, 11, 1), null)], fisa.Incadrari.Select(i => (i.DeLa, i.PanaLa)));
        Assert.Equal([5000m, 5600m], fisa.Salarii.Select(s => s.Valoare));
        Assert.Equal(4m, fisa.Incadrari[1].OrePeZi);

        var p = await Probleme(await c.PostAsJsonAsync($"{a}/incadrari", new CerereSchimbareIncadrareTest(new(2026, 8, 1), noua), OptiuniJson, Ct));
        Assert.Contains("înaintea angajării", p["deLa"][0]);

        // Sporul fix: nu se poate acorda de două ori în aceeași perioadă; se încheie, apoi se acordă din nou cu altă sumă.
        p = await Probleme(await c.PostAsJsonAsync($"{a}/sporuri", new SporAcordatDate(n.SporFix, 300, new(2026, 12, 1)), OptiuniJson, Ct));
        Assert.Contains("deja acordat", p["deLa"][0]);
        var fix = fisa.Sporuri.Single(s => s.SporId == n.SporFix);
        await Citeste<FisaAngajat>(await c.PutAsJsonAsync($"{a}/sporuri/{fix.Id}", new SporAcordatDate(n.SporFix, 200, null, new(2026, 11, 30)), OptiuniJson, Ct));
        fisa = await Citeste<FisaAngajat>(await c.PostAsJsonAsync($"{a}/sporuri", new SporAcordatDate(n.SporFix, 300, new(2026, 12, 1)), OptiuniJson, Ct));
        Assert.Equal([200m, 300m], fisa.Sporuri.Where(s => s.SporId == n.SporFix).Select(s => s.Valoare));

        // Încetarea: înaintea angajării nu; apoi angajatul nu mai e activ (luna de lucru e decembrie), dar rămâne în listă.
        p = await Probleme(await c.PostAsJsonAsync($"{a}/incetare", new { data = "2026-08-31" }, Ct));
        Assert.Contains("dataIncetare", p.Keys);
        fisa = await Citeste<FisaAngajat>(await c.PostAsJsonAsync($"{a}/incetare", new { data = "2026-11-30" }, Ct));
        Assert.Equal(new DateOnly(2026, 11, 30), fisa.Contract.DataIncetare);
        var activi = await Citeste<List<AngajatInLista>>(await c.GetAsync("/api/spital/angajati", Ct));
        var toti = await Citeste<List<AngajatInLista>>(await c.GetAsync("/api/spital/angajati?activi=false", Ct));
        Assert.DoesNotContain(activi, x => x.Marca == fisa.Marca);
        Assert.Contains(toti, x => x.Marca == fisa.Marca && x.Functie == "Asistent medical" && x.LocMunca == "Secția Interne");
    }

    /// <summary>
    /// Auditul, I9: o indemnizație de conducere în sumă fixă (adusă din programul vechi) ar ieși 0 lei la calcul, fără
    /// avertisment. Până la răspunsul specialistului (întrebarea 61) nu se mai acordă în fișă, cu mesaj despre ce e de făcut.
    /// </summary>
    [Fact]
    public async Task Indemnizatia_de_conducere_in_suma_fixa_nu_se_acorda()
    {
        var (c, n) = await Pregateste();
        var fisa = await Citeste<FisaAngajat>(await c.PostAsJsonAsync("/api/spital/angajati", Angajat(n, "1701215400029", "SEF"), OptiuniJson, Ct));
        long sporId;
        await using (var scope = Mediu.Scope())
        {
            var spitale = scope.ServiceProvider.GetRequiredService<ServiciuSpitale>();
            await using var db = spitale.DeschideBaza(spitale.Gaseste(Cod), "test");
            var spor = new Spor { Denumire = "Indemnizație conducere fixă", Abreviere = "Cond fix", Tip = Vocabular.TipConducere, ModCalcul = "Suma fixa" };
            db.Sporuri.Add(spor);
            await db.SaveChangesAsync(Ct);
            sporId = spor.Id;
        }
        var p = await Probleme(await c.PostAsJsonAsync($"/api/spital/angajati/{fisa.Marca}/sporuri", new SporAcordatDate(sporId, 500), OptiuniJson, Ct));
        Assert.Contains("e în sumă fixă", p["sporId"][0], StringComparison.Ordinal);
        Assert.Contains("Nomenclatoare", p["sporId"][0], StringComparison.Ordinal);
    }

    [Fact]
    public async Task Lunile_inchise_nu_se_mai_modifica_iar_luna_deschisa_primeste_angajatul()
    {
        var (c, n) = await Pregateste();
        var fisa = await Citeste<FisaAngajat>(await c.PostAsJsonAsync("/api/spital/angajati", Angajat(n, "2991231400061", "MARIN"), OptiuniJson, Ct));
        await using var scope = Mediu.Scope();
        var spitale = scope.ServiceProvider.GetRequiredService<ServiciuSpitale>();
        await using var db = spitale.DeschideBaza(spitale.Gaseste(Cod), "test");
        db.Luni.AddRange(new LunaCalcul { Luna = new(2026, 10, 1), Inchisa = true }, new LunaCalcul { Luna = new(2026, 11, 1) });
        await db.SaveChangesAsync(Ct);
        try
        {
            string a = $"/api/spital/angajati/{fisa.Marca}";
            var noua = new DateIncadrare { FunctieId = n.Functie, LocMuncaId = n.Loc, RegimLucruId = n.Regim8, SalariuTarifar = 6000 };
            var p = await Probleme(await c.PostAsJsonAsync($"{a}/incadrari", new CerereSchimbareIncadrareTest(new(2026, 10, 15), noua), OptiuniJson, Ct));
            Assert.Contains("Luna 10.2026 e închisă", p["deLa"][0]);
            var fix = fisa.Sporuri.Single(s => s.SporId == n.SporFix);
            p = await Probleme(await c.PutAsJsonAsync($"{a}/sporuri/{fix.Id}", new SporAcordatDate(n.SporFix, 250), OptiuniJson, Ct));
            Assert.Contains("plătit în luni închise", p["valoare"][0]);

            // Angajat nou în luna deschisă: primește rândul lunii (activ, vechimea, salariul de încadrare).
            var nou = await Citeste<FisaAngajat>(await c.PostAsJsonAsync("/api/spital/angajati",
                Angajat(n, "1700405400070", "DUMITRU"), OptiuniJson, Ct));
            Assert.Equal(new DateOnly(2026, 11, 1), Assert.Single(nou.Incadrari).DeLa); // perioadele încep după luna închisă
            var rand = await db.ValoriLuna.AsNoTracking().SingleAsync(v => v.Luna == new DateOnly(2026, 11, 1) && db.Contracte.Any(x => x.Id == v.ContractId && x.Marca == nou.Marca), Ct);
            Assert.Equal((true, 7, 4, 5000m), (rand.Activ, rand.VechimeAni, rand.VechimeLuni, rand.SalariuIncadrare));
        }
        finally
        {
            await db.Luni.Where(l => l.Luna >= new DateOnly(2026, 10, 1)).ExecuteDeleteAsync(Ct);
        }
    }

    [Fact]
    public async Task Consultarea_vede_fisa_dar_nu_poate_angaja()
    {
        var (salarizare, n) = await Pregateste();
        var fisa = await Citeste<FisaAngajat>(await salarizare.PostAsJsonAsync("/api/spital/angajati", Angajat(n, "2801012400080", "CONSULT"), OptiuniJson, Ct));
        var consultare = await Logat(Consultare);
        Assert.Equal(HttpStatusCode.OK, (await consultare.GetAsync($"/api/spital/angajati/{fisa.Marca}", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await consultare.PostAsJsonAsync("/api/spital/angajati", Angajat(n, "1751212400099", "X"), OptiuniJson, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await consultare.PostAsJsonAsync($"/api/spital/angajati/{fisa.Marca}/incetare", new { data = "2026-12-31" }, Ct)).StatusCode);
    }

    /// <summary>
    /// Auditul, S3: CNP-ul angajatului și al copiilor și contul bancar întregi le văd doar administratorul spitalului și
    /// salarizarea; consultarea și contabilitatea le văd ascunse, iar căutarea după CNP (de la angajare) nu le e deschisă.
    /// </summary>
    [Fact]
    public async Task Consultarea_si_contabilitatea_vad_CNP_ul_si_contul_ascunse()
    {
        var (salarizare, n) = await Pregateste();
        var marca = (await Citeste<FisaAngajat>(await salarizare.PostAsJsonAsync("/api/spital/angajati", Angajat(n, "1850612400080", "GDPR"), OptiuniJson, Ct))).Marca;

        var intreaga = await Citeste<FisaAngajat>(await salarizare.GetAsync($"/api/spital/angajati/{marca}", Ct));
        Assert.Equal(("1850612400080", "6150203400053", "RO49AAAA1B31007593840000"),
            (intreaga.Persoana.Cnp, intreaga.Persoana.PersoaneIntretinere.Single().Cnp, intreaga.Contract.ContBancar));

        foreach (var cont in new[] { Consultare, Contabilitate })
        {
            var c = await Logat(cont);
            var f = await Citeste<FisaAngajat>(await c.GetAsync($"/api/spital/angajati/{marca}", Ct));
            Assert.Equal(("1********0080", "6********0053", "********************0000"),
                (f.Persoana.Cnp, f.Persoana.PersoaneIntretinere.Single().Cnp, f.Contract.ContBancar));
            Assert.Equal(intreaga.Persoana.Nume, f.Persoana.Nume);
            Assert.Equal(HttpStatusCode.Forbidden, (await c.PostAsJsonAsync("/api/spital/persoane/cauta-cnp", new { cnp = "1850612400080" }, Ct)).StatusCode);
        }
    }

    private sealed record CerereSchimbareIncadrareTest(DateOnly DeLa, DateIncadrare Incadrare);
}
