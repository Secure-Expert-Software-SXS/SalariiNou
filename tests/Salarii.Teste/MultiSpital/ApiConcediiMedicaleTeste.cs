using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Salarii.Catalog;
using Salarii.Date;
using Salarii.Domeniu;
using Salarii.Servicii;

namespace Salarii.Teste.MultiSpital;

/// <summary>
/// Certificatele de concediu medical prin API, pe un spital din șablon: baza de calcul (scrisă de mână sau din
/// istoric), procentul, continuarea, verificările și sumele scrise la calculul lunii. CNP-urile sunt inventate; sumele
/// așteptate sunt socotite de mână în comentarii.
/// </summary>
[Collection(ColectieMultiSpital.Nume)]
public sealed class ApiConcediiMedicaleTeste(MediuMultiSpital m) : TesteApi(m)
{
    private const string Cod = "medical";
    private static readonly DateOnly Septembrie = new(2026, 9, 1);
    // Din șablon: tipul de concediu medical are Id = codul de indemnizație.
    private const long BoalaObisnuita = 1, Urgenta = 6, Carantina = 7, CopilBolnav = 9, ConcediuOdihna = 1;

    private sealed record Nom(long Functie, long Loc, long Regim8);

    private static Nom? _nom;

    private async Task<(HttpClient Client, Nom Nom)> Spital()
    {
        Mediu.SariDacaLipseste();
        string email = $"salarizare@{Cod}.test.ro";
        await using (var scope = Mediu.Scope())
        {
            var spitale = scope.ServiceProvider.GetRequiredService<ServiciuSpitale>();
            var conturi = scope.ServiceProvider.GetRequiredService<UserManager<Utilizator>>();
            if (await conturi.FindByEmailAsync(email) is null)
            {
                var spital = spitale.Creeaza(new SpitalNou(Cod, $"Spitalul {Cod}"));
                spitale.AplicaSablonNational(spital, "test");
                await conturi.CreeazaContAsync(email, "Salarizare", Mediu.ParolaTest, Roluri.Salarizare, spital);
            }
        }
        var c = await Logat(email);
        if (_nom is null)
        {
            const string n = "/api/spital/nomenclatoare";
            var toate = await Json(await c.GetAsync(n, Ct));
            _nom = new Nom(
                (await Citeste<FunctieDto>(await c.PostAsJsonAsync($"{n}/functii", new FunctieDate("Brancardier", false, false), OptiuniJson, Ct))).Id,
                (await Citeste<LocMuncaDto>(await c.PostAsJsonAsync($"{n}/locuri-munca", new LocMuncaDate("Secția Pediatrie"), OptiuniJson, Ct))).Id,
                toate.GetProperty("regimuriLucru").EnumerateArray().First(r => r.GetProperty("denumire").GetString()!.EndsWith("8 ore", StringComparison.Ordinal)).GetProperty("id").GetInt64());
            await Citeste<StareLuni>(await c.PostAsJsonAsync("/api/spital/luna/pornire", new { luna = "2026-09-01" }, Ct));
        }
        return (c, _nom);
    }

    private static async Task<long> Angajeaza(HttpClient c, Nom n, string cnp, string nume)
    {
        var fisa = await Citeste<FisaAngajat>(await c.PostAsJsonAsync("/api/spital/angajati", new DateAngajare
        {
            Persoana = new DatePersonale { Cnp = cnp, Nume = nume, Prenume = "Test" },
            DataAngajare = new(2026, 1, 15),
            Incadrare = new DateIncadrare { FunctieId = n.Functie, LocMuncaId = n.Loc, RegimLucruId = n.Regim8, SalariuTarifar = 6000 },
            Vechime = new VechimeDate(4, 0, 0, Septembrie),
        }, OptiuniJson, Ct));
        return fisa.Marca;
    }

    private static ConcediuMedicalDate Certificat(long tip, DateOnly deLa, DateOnly panaLa, string numar, decimal? baza = 36000, int? zile = 126,
        string diagnostic = "J06", MotivPlataPrimaZi motiv = MotivPlataPrimaZi.NuEsteCazul, bool? continuare = null) => new()
    {
        TipConcediuMedicalId = tip, Seria = "ccmab", Numar = numar, DeLa = deLa, PanaLa = panaLa, CodDiagnostic = diagnostic,
        BazaCalcul = baza, ZileBazaCalcul = zile, MotivPlataPrimaZi = motiv, Continuare = continuare,
    };

    /// <summary>
    /// Auditul, S3: codurile medicale de pe certificate (diagnostic, urgență, boală contagioasă) le văd doar administratorul
    /// spitalului și salarizarea; consultarea și contabilitatea văd certificatul fără ele (în luna angajatului și în lista
    /// pentru D112), iar Excelul comparării cu sumele de dinainte nu îl pot descărca.
    /// </summary>
    [Fact]
    public async Task Diagnosticul_il_vad_doar_administratorul_si_salarizarea()
    {
        var (c, n) = await Spital();
        long marca = await Angajeaza(c, n, "2800712400093", "DIAGNOSTIC");
        await Citeste<LunaAngajat>(await c.PostAsJsonAsync($"/api/spital/angajati/{marca}/concedii-medicale",
            Certificat(BoalaObisnuita, new(2026, 9, 21), new(2026, 9, 23), "9301"), OptiuniJson, Ct));
        Assert.Equal("J06", (await Citeste<LunaAngajat>(await c.GetAsync($"/api/spital/angajati/{marca}/luna", Ct))).ConcediiMedicale.Single().CodDiagnostic);

        foreach (var (email, rol) in new[] { ($"consultare@{Cod}.test.ro", Roluri.Consultare), ($"contabilitate@{Cod}.test.ro", Roluri.Contabilitate) })
        {
            await using (var scope = Mediu.Scope())
            {
                var conturi = scope.ServiceProvider.GetRequiredService<UserManager<Utilizator>>();
                if (await conturi.FindByEmailAsync(email) is null)
                {
                    var spital = scope.ServiceProvider.GetRequiredService<ServiciuSpitale>().Gaseste(Cod);
                    await conturi.CreeazaContAsync(email, rol, Mediu.ParolaTest, rol, spital);
                }
            }
            var cititor = await Logat(email);
            var cm = (await Citeste<LunaAngajat>(await cititor.GetAsync($"/api/spital/angajati/{marca}/luna", Ct))).ConcediiMedicale.Single();
            Assert.Equal(("", 3), (cm.CodDiagnostic, cm.ZileCalendaristice));
            var certificate = await Citeste<List<CertificatD112Dto>>(await cititor.GetAsync("/api/spital/luna/certificate-d112?luna=2026-09-01", Ct));
            Assert.All(certificate, x => Assert.Equal("", x.CodDiagnostic));
            Assert.Equal(HttpStatusCode.Forbidden, (await cititor.GetAsync("/api/spital/luna/comparare/excel", Ct)).StatusCode);
        }
    }

    [Fact]
    public async Task Certificatul_si_continuarea_lui_se_platesc_la_calculul_lunii()
    {
        var (c, n) = await Spital();
        long marca = await Angajeaza(c, n, "1850405400166", "GRIPA");
        string a = $"/api/spital/angajati/{marca}/concedii-medicale";

        // Baza scrisă de mână: 36000 lei în 126 de zile → media zilnică 285,71. Codul 01 din august 2025, 5 zile:
        // 55% → 285,71 × 0,55 = 157,1405 → 157,14 lei pe zi.
        var luna = await Citeste<LunaAngajat>(await c.PostAsJsonAsync(a, Certificat(BoalaObisnuita, new(2026, 9, 7), new(2026, 9, 11), "1001"), OptiuniJson, Ct));
        var cm = Assert.Single(luna.ConcediiMedicale);
        Assert.Equal(("CCMAB", false, 5, 5, 285.71m, 55m, 157.14m), (cm.Seria, cm.Continuare, cm.ZileCalendaristice, cm.ZileLucratoare,
            cm.MedieZilnica, cm.Procent, cm.IndemnizatieZilnica));

        // Continuarea (aceeași boală, din ziua următoare) e recunoscută singură: baza certificatului inițial, 5 zile
        // anterioare + 5 zile acum = 10 zile → 65% → 285,71 × 0,65 = 185,7115 → 185,71.
        var p = await Citeste<CalculConcediuMedical>(await c.PostAsJsonAsync($"{a}/calcul",
            Certificat(BoalaObisnuita, new(2026, 9, 12), new(2026, 9, 16), "1002", baza: null, zile: null), OptiuniJson, Ct));
        Assert.Equal((true, "CCMAB", "1001", 5, 36000m, 126, 65m, 185.71m), (p.Continuare, p.SeriaInitial, p.NumarInitial, p.ZileAnterioare,
            p.BazaCalcul, p.ZileBazaCalcul, p.Procent, p.IndemnizatieZilnica));
        luna = await Citeste<LunaAngajat>(await c.PostAsJsonAsync(a,
            Certificat(BoalaObisnuita, new(2026, 9, 12), new(2026, 9, 16), "1002", baza: null, zile: null), OptiuniJson, Ct));
        Assert.Equal(2, luna.ConcediiMedicale.Count);

        // Primul nu se mai șterge cât are o continuare.
        Assert.Contains("în continuare", await Detaliu(await c.DeleteAsync($"{a}/{cm.Id}", Ct)));

        // La calcul: prima zi nu se plătește (setarea din șablon, 02.2026–12.2027), deci unitatea plătește 8–11.09:
        // 4 zile × 157,14 = 628,56 → 629. Continuarea are zilele 5–9 ale concediului, plătite din buget; zilele
        // lucrătoare 14, 15, 16.09: 3 × 185,71 = 557,13 → 557.
        await Citeste<CalculLunaDto>(await c.PostAsync("/api/spital/luna/calcul", null, Ct));
        luna = await Citeste<LunaAngajat>(await c.GetAsync($"/api/spital/angajati/{marca}/luna", Ct));
        var (initial, cont) = (luna.ConcediiMedicale.Single(x => x.Numar == "1001"), luna.ConcediiMedicale.Single(x => x.Numar == "1002"));
        Assert.Equal((4, 629m, 0, 0m), (initial.ZileUnitate, initial.SumaUnitate, initial.ZileBuget, initial.SumaBuget));
        Assert.Equal((0, 0m, 3, 557m), (cont.ZileUnitate, cont.SumaUnitate, cont.ZileBuget, cont.SumaBuget));

        var stat = await Citeste<StatDePlata>(await c.GetAsync("/api/spital/luna/stat-de-plata", Ct));
        Assert.Equal(629 + 557, stat.Grupe.SelectMany(g => g.Randuri).Single(r => r.Marca == marca).ConcediiMedicale);
    }

    [Fact]
    public async Task Continuarea_unui_certificat_care_nu_e_in_program()
    {
        // Prima lună a unui spital nou: angajatul era deja în concediu medical; certificatul inițial (de la 27.08) nu e în
        // program. Zilele anterioare sunt cele calendaristice de la 27.08 la 06.09 = 11; prima zi nu se reține.
        var (c, n) = await Spital();
        long marca = await Angajeaza(c, n, "1860722400168", "CONTINUARE");
        string a = $"/api/spital/angajati/{marca}/concedii-medicale";
        var fara = new ConcediuMedicalDate
        {
            TipConcediuMedicalId = BoalaObisnuita, Seria = "CCMAB", Numar = "6001", DeLa = new(2026, 9, 7), PanaLa = new(2026, 9, 11),
            CodDiagnostic = "J06", BazaCalcul = 36000, ZileBazaCalcul = 126, Continuare = true,
            SeriaInitial = "ccmxy", NumarInitial = "9001", DataInceputInitial = new(2026, 8, 27),
        };
        // Data inițialului după începutul acestui certificat nu se primește.
        var p = await Probleme(await c.PostAsJsonAsync(a, new ConcediuMedicalDate
        {
            TipConcediuMedicalId = BoalaObisnuita, Seria = "CCMAB", Numar = "6001", DeLa = new(2026, 9, 7), PanaLa = new(2026, 9, 11),
            CodDiagnostic = "J06", BazaCalcul = 36000, ZileBazaCalcul = 126, Continuare = true,
            SeriaInitial = "ccmxy", NumarInitial = "9001", DataInceputInitial = new(2026, 9, 8),
        }, OptiuniJson, Ct));
        Assert.Contains("prima zi a certificatului inițial", p["dataInceputInitial"][0]);

        var calcul = await Citeste<CalculConcediuMedical>(await c.PostAsJsonAsync($"{a}/calcul", fara, OptiuniJson, Ct));
        Assert.Equal((true, "CCMXY", "9001", 11), (calcul.Continuare, calcul.SeriaInitial, calcul.NumarInitial, calcul.ZileAnterioare));
        var luna = await Citeste<LunaAngajat>(await c.PostAsJsonAsync(a, fara, OptiuniJson, Ct));
        var cm = Assert.Single(luna.ConcediiMedicale);
        Assert.Equal((true, true, new DateOnly(2026, 8, 27), 11), (cm.Continuare, cm.ContinuareDinAfara, cm.DataInceputInitial, cm.ZileAnterioare));
        // Auditul, U3: baza scrisă de mână se ține minte, ca formularul de corectare să pornească de la ea.
        Assert.Equal((true, 36000m, 126), (cm.BazaScrisaDeMana, cm.BazaCalcul, cm.ZileBazaCalcul));

        // Continuarea lui din program (12–16.09) moștenește certificatul inițial de afară și zilele lui: 11 + 5 = 16.
        var urmator = await Citeste<CalculConcediuMedical>(await c.PostAsJsonAsync($"{a}/calcul",
            Certificat(BoalaObisnuita, new(2026, 9, 12), new(2026, 9, 16), "6002", baza: null, zile: null), OptiuniJson, Ct));
        Assert.Equal((true, "CCMXY", "9001", 16), (urmator.Continuare, urmator.SeriaInitial, urmator.NumarInitial, urmator.ZileAnterioare));

        // La calcul, zilele 12–16 ale concediului se plătesc din buget (după primele 5), inclusiv prima zi a certificatului:
        // 7–11.09 sunt 5 zile lucrătoare.
        var rezultat = await Citeste<CalculLunaDto>(await c.PostAsync("/api/spital/luna/calcul", null, Ct));
        cm = Assert.Single((await Citeste<LunaAngajat>(await c.GetAsync($"/api/spital/angajati/{marca}/luna", Ct))).ConcediiMedicale);
        Assert.Equal((0, 5), (cm.ZileUnitate, cm.ZileBuget));
        // D112 știe data de început a certificatului inițial (Data_CMI), deci nu e problemă.
        Assert.DoesNotContain(rezultat.Probleme, x => x.Marca == marca && x.Mesaj.Contains("Data_CMI", StringComparison.Ordinal));

        // În D112 se declară data de început a certificatului inițial; se poate corecta din ecranul declarației.
        var d112 = (await Citeste<List<CertificatD112Dto>>(await c.GetAsync("/api/spital/luna/certificate-d112?luna=2026-09-01", Ct)))
            .Single(x => x.Marca == marca);
        Assert.Equal((true, "CCMXY", "9001", new DateOnly(2026, 8, 27)), (d112.CereDataInitial, d112.SeriaInitial, d112.NumarInitial, d112.DataInceputInitial));
        var corectat = await Citeste<CertificatD112Dto>(await c.PutAsJsonAsync($"/api/spital/luna/certificate-d112/{d112.Id}",
            new DateDeclarareCertificat("CCMAB", "6001", d112.DataCertificat, "", "J06", "", "", "", new DateOnly(2026, 8, 26)), OptiuniJson, Ct));
        Assert.Equal(new DateOnly(2026, 8, 26), corectat.DataInceputInitial);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PutAsJsonAsync($"/api/spital/luna/certificate-d112/{d112.Id}",
            new DateDeclarareCertificat("CCMAB", "6001", d112.DataCertificat, "", "J06", "", "", "", new DateOnly(2026, 9, 7)), OptiuniJson, Ct)).StatusCode);
    }

    /// <summary>
    /// Auditul, I17: diferența de indemnizație pentru luna trecută (aici procentul crescut la continuare) se scrie pe
    /// certificatul plătit în lună, nu la „Alte sume”: se păstrează pe el și intră în sumele lui la calcul (deci și în D112,
    /// la D_20a/D_21a). Doar sume pozitive, în lei întregi.
    /// </summary>
    [Fact]
    public async Task Diferenta_pentru_luna_trecuta_se_scrie_pe_certificat()
    {
        var (c, n) = await Spital();
        long marca = await Angajeaza(c, n, "1860722400256", "DIFERENTA");
        string a = $"/api/spital/angajati/{marca}/concedii-medicale";
        var date = new ConcediuMedicalDate
        {
            TipConcediuMedicalId = BoalaObisnuita, Seria = "CCMAB", Numar = "7001", DeLa = new(2026, 9, 7), PanaLa = new(2026, 9, 11),
            CodDiagnostic = "J06", BazaCalcul = 36000, ZileBazaCalcul = 126, Continuare = true,
            SeriaInitial = "ccmxy", NumarInitial = "9002", DataInceputInitial = new(2026, 8, 27),
        };
        var cm = Assert.Single((await Citeste<LunaAngajat>(await c.PostAsJsonAsync(a, date, OptiuniJson, Ct))).ConcediiMedicale);
        await Citeste<CalculLunaDto>(await c.PostAsync("/api/spital/luna/calcul", null, Ct));
        var fara = Assert.Single((await Citeste<LunaAngajat>(await c.GetAsync($"/api/spital/angajati/{marca}/luna", Ct))).ConcediiMedicale);

        var p = await Probleme(await c.PutAsJsonAsync($"{a}/{cm.Id}", new ConcediuMedicalDate
        {
            TipConcediuMedicalId = date.TipConcediuMedicalId, Seria = date.Seria, Numar = date.Numar, DeLa = date.DeLa, PanaLa = date.PanaLa,
            CodDiagnostic = date.CodDiagnostic, BazaCalcul = date.BazaCalcul, ZileBazaCalcul = date.ZileBazaCalcul, Continuare = true,
            SeriaInitial = date.SeriaInitial, NumarInitial = date.NumarInitial, DataInceputInitial = date.DataInceputInitial,
            DiferentaUnitate = -10, DiferentaAsigurari = 12.5m,
        }, OptiuniJson, Ct));
        Assert.Contains("negativă", p["diferentaUnitate"][0]);
        Assert.Contains("lei întregi", p["diferentaAsigurari"][0]);

        cm = Assert.Single((await Citeste<LunaAngajat>(await c.PutAsJsonAsync($"{a}/{cm.Id}", new ConcediuMedicalDate
        {
            TipConcediuMedicalId = date.TipConcediuMedicalId, Seria = date.Seria, Numar = date.Numar, DeLa = date.DeLa, PanaLa = date.PanaLa,
            CodDiagnostic = date.CodDiagnostic, BazaCalcul = date.BazaCalcul, ZileBazaCalcul = date.ZileBazaCalcul, Continuare = true,
            SeriaInitial = date.SeriaInitial, NumarInitial = date.NumarInitial, DataInceputInitial = date.DataInceputInitial,
            DiferentaUnitate = 120, DiferentaAsigurari = 80,
        }, OptiuniJson, Ct))).ConcediiMedicale);
        Assert.Equal((120m, 80m), (cm.DiferentaUnitate, cm.DiferentaAsigurari));

        await Citeste<CalculLunaDto>(await c.PostAsync("/api/spital/luna/calcul", null, Ct));
        var cu = Assert.Single((await Citeste<LunaAngajat>(await c.GetAsync($"/api/spital/angajati/{marca}/luna", Ct))).ConcediiMedicale);
        Assert.Equal((fara.SumaUnitate + 120, fara.SumaBuget + 80), (cu.SumaUnitate, cu.SumaBuget));
    }

    [Fact]
    public async Task Prima_zi_se_plateste_la_spitalizare()
    {
        var (c, n) = await Spital();
        long marca = await Angajeaza(c, n, "2860615400177", "SPITAL");
        await Citeste<LunaAngajat>(await c.PostAsJsonAsync($"/api/spital/angajati/{marca}/concedii-medicale",
            Certificat(BoalaObisnuita, new(2026, 9, 21), new(2026, 9, 25), "2001", motiv: MotivPlataPrimaZi.Spitalizare), OptiuniJson, Ct));
        await Citeste<CalculLunaDto>(await c.PostAsync("/api/spital/luna/calcul", null, Ct));
        var cm = Assert.Single((await Citeste<LunaAngajat>(await c.GetAsync($"/api/spital/angajati/{marca}/luna", Ct))).ConcediiMedicale);
        // Toate cele 5 zile: 5 × 157,14 = 785,70 → 786.
        Assert.Equal((MotivPlataPrimaZi.Spitalizare, 5, 786m), (cm.MotivPlataPrimaZi, cm.ZileUnitate, cm.SumaUnitate));
    }

    [Fact]
    public async Task Carantina_isi_plateste_prima_zi_fara_motiv_ales()
    {
        var (c, n) = await Spital();
        // Codul 07 (carantină) e exceptat de lege de la neplata primei zile; lista o arată.
        var tipuri = (await Json(await c.GetAsync("/api/spital/nomenclatoare", Ct))).GetProperty("tipuriConcediuMedical").EnumerateArray().ToList();
        Assert.True(tipuri.Single(t => t.GetProperty("id").GetInt64() == Carantina).GetProperty("scutitNeplataPrimaZi").GetBoolean());
        Assert.False(tipuri.Single(t => t.GetProperty("id").GetInt64() == BoalaObisnuita).GetProperty("scutitNeplataPrimaZi").GetBoolean());

        long marca = await Angajeaza(c, n, "1860720400189", "CARANTINA");
        var luna = await Citeste<LunaAngajat>(await c.PostAsJsonAsync($"/api/spital/angajati/{marca}/concedii-medicale",
            Certificat(Carantina, new(2026, 9, 21), new(2026, 9, 25), "3001"), OptiuniJson, Ct));
        Assert.Equal(MotivPlataPrimaZi.ConcediuExclus, Assert.Single(luna.ConcediiMedicale).MotivPlataPrimaZi);

        // La calcul se plătesc toate cele 5 zile lucrătoare (luni 21 – vineri 25), din buget.
        await Citeste<CalculLunaDto>(await c.PostAsync("/api/spital/luna/calcul", null, Ct));
        var cm = Assert.Single((await Citeste<LunaAngajat>(await c.GetAsync($"/api/spital/angajati/{marca}/luna", Ct))).ConcediiMedicale);
        Assert.Equal((0, 5), (cm.ZileUnitate, cm.ZileBuget));
    }

    [Fact]
    public async Task Baza_se_calculeaza_din_veniturile_lunilor_anterioare()
    {
        var (c, n) = await Spital();
        long vechi = await Angajeaza(c, n, "1870725400180", "ISTORIC");
        long nou = await Angajeaza(c, n, "2880815400197", "NOU");
        await using (var scope = Mediu.Scope())
        {
            var spitale = scope.ServiceProvider.GetRequiredService<ServiciuSpitale>();
            await using var db = spitale.DeschideBaza(spitale.Gaseste(Cod), "test");
            // Ca lunile închise aduse din programul vechi: 6 luni de 21 de zile lucrate și 6000 lei, respectiv 2 luni.
            foreach (var (marca, luni) in new[] { (vechi, 6), (nou, 2) })
            {
                long contract = await db.Contracte.Where(x => x.Marca == marca).Select(x => x.Id).SingleAsync(Ct);
                for (int i = 1; i <= luni; i++)
                {
                    db.Rezultate.Add(new RezultatLunaContract
                    {
                        ContractId = contract, Luna = Septembrie.AddMonths(-i), ZileLucratoareLuna = 21, ZileLucrate = 21, VenitBrut = 6000,
                        VersiuneMotor = "test",
                    });
                }
            }
            await db.SaveChangesAsync(Ct);
        }

        var p = await Citeste<CalculConcediuMedical>(await c.PostAsJsonAsync($"/api/spital/angajati/{vechi}/concedii-medicale/calcul",
            Certificat(BoalaObisnuita, new(2026, 9, 21), new(2026, 9, 25), "3001", baza: null, zile: null), OptiuniJson, Ct));
        Assert.Equal((true, 6, 36000m, 126, 285.71m, 157.14m), (p.BazaDinIstoric, p.LuniIstoric, p.BazaCalcul, p.ZileBazaCalcul, p.MedieZilnica,
            p.IndemnizatieZilnica));
        Assert.Empty(p.Observatii);
        // Baza socotită de program nu e marcată „scrisă de mână” (auditul, U3).
        var salvat = await Citeste<LunaAngajat>(await c.PostAsJsonAsync($"/api/spital/angajati/{vechi}/concedii-medicale",
            Certificat(BoalaObisnuita, new(2026, 9, 21), new(2026, 9, 25), "3003", baza: null, zile: null), OptiuniJson, Ct));
        Assert.False(Assert.Single(salvat.ConcediiMedicale).BazaScrisaDeMana);

        p = await Citeste<CalculConcediuMedical>(await c.PostAsJsonAsync($"/api/spital/angajati/{nou}/concedii-medicale/calcul",
            Certificat(BoalaObisnuita, new(2026, 9, 21), new(2026, 9, 25), "3002", baza: null, zile: null), OptiuniJson, Ct));
        Assert.Equal((2, 12000m, 42), (p.LuniIstoric, p.BazaCalcul, p.ZileBazaCalcul));
        Assert.Contains("din 2 luni (din 6)", Assert.Single(p.Observatii));

        // Calculul de dinainte nu cere seria, numărul și CNP-ul copilului (ecranul îl arată cât timp se completează certificatul).
        p = await Citeste<CalculConcediuMedical>(await c.PostAsJsonAsync($"/api/spital/angajati/{nou}/concedii-medicale/calcul",
            new ConcediuMedicalDate { TipConcediuMedicalId = CopilBolnav, DeLa = new(2026, 9, 21), PanaLa = new(2026, 9, 25) }, OptiuniJson, Ct));
        Assert.Equal(12000m, p.BazaCalcul);
    }

    [Fact]
    public async Task Certificatele_gresite_sunt_oprite_cu_mesaje_clare()
    {
        var (c, n) = await Spital();
        long marca = await Angajeaza(c, n, "5200315400203", "VERIFICARI");
        string a = $"/api/spital/angajati/{marca}/concedii-medicale";

        var p = await Probleme(await c.PostAsJsonAsync(a, Certificat(BoalaObisnuita, new(2026, 9, 7), new(2026, 9, 9), "4001", baza: null, zile: null), OptiuniJson, Ct));
        Assert.Contains($"Marca {marca} nu are venituri în program în cele 6 luni dinaintea concediului (03.2026–08.2026)", p["bazaCalcul"][0]);
        p = await Probleme(await c.PostAsJsonAsync(a, Certificat(BoalaObisnuita, new(2026, 9, 28), new(2026, 10, 2), "4002"), OptiuniJson, Ct));
        Assert.Contains("singură lună", p["panaLa"][0]);
        p = await Probleme(await c.PostAsJsonAsync(a, Certificat(BoalaObisnuita, new(2026, 9, 7), new(2026, 9, 9), "4003", continuare: true), OptiuniJson, Ct));
        Assert.Contains("Nu există în program niciun certificat care să se termine pe 06.09.2026", p["continuare"][0]);
        p = await Probleme(await c.PostAsJsonAsync(a, Certificat(CopilBolnav, new(2026, 9, 7), new(2026, 9, 9), "4004"), OptiuniJson, Ct));
        Assert.Contains("CNP-ul copilului", p["cnpCopil"][0]);
        p = await Probleme(await c.PostAsJsonAsync(a, Certificat(Urgenta, new(2026, 9, 7), new(2026, 9, 9), "4005"), OptiuniJson, Ct));
        Assert.Contains("codul de urgență", p["codUrgenta"][0]);
        p = await Probleme(await c.PostAsJsonAsync(a, new ConcediuMedicalDate { TipConcediuMedicalId = BoalaObisnuita, DeLa = new(2026, 9, 7), PanaLa = new(2026, 9, 9) }, OptiuniJson, Ct));
        Assert.Contains("seria", p["seria"][0]);

        // Un concediu de odihnă și un certificat nu se suprapun; nici același certificat de două ori.
        await Citeste<LunaAngajat>(await c.PostAsJsonAsync($"/api/spital/angajati/{marca}/concedii", new ConcediuDate(ConcediuOdihna, new(2026, 9, 14), new(2026, 9, 18)), OptiuniJson, Ct));
        p = await Probleme(await c.PostAsJsonAsync(a, Certificat(BoalaObisnuita, new(2026, 9, 17), new(2026, 9, 22), "4006"), OptiuniJson, Ct));
        Assert.Equal($"Marca {marca}: concediul medical se suprapune cu concediu de odihnă (14.09–18.09.2026) pe 17.09–18.09.2026.", p["deLa"][0]);
        var luna = await Citeste<LunaAngajat>(await c.PostAsJsonAsync(a, new ConcediuMedicalDate
        {
            TipConcediuMedicalId = CopilBolnav, Seria = "CCMAB", Numar = "4007", DeLa = new(2026, 9, 23), PanaLa = new(2026, 9, 25),
            CnpCopil = "5200315400203", BazaCalcul = 36000, ZileBazaCalcul = 126,
        }, OptiuniJson, Ct));
        var cm = Assert.Single(luna.ConcediiMedicale);
        Assert.Equal(("5200315400203", 85m), (cm.CnpCopil, cm.Procent));
        p = await Probleme(await c.PostAsJsonAsync(a, Certificat(BoalaObisnuita, new(2026, 9, 28), new(2026, 9, 29), "4007"), OptiuniJson, Ct));
        Assert.Contains($"seria CCMAB nr. 4007 e deja introdus (marca {marca})", p["numar"][0]);

        // Modificarea și ștergerea.
        luna = await Citeste<LunaAngajat>(await c.PutAsJsonAsync($"{a}/{cm.Id}", new ConcediuMedicalDate
        {
            TipConcediuMedicalId = CopilBolnav, Seria = "CCMAB", Numar = "4007", DeLa = new(2026, 9, 24), PanaLa = new(2026, 9, 25),
            CnpCopil = "5200315400203", BazaCalcul = 36000, ZileBazaCalcul = 126,
        }, OptiuniJson, Ct));
        Assert.Equal(2, Assert.Single(luna.ConcediiMedicale).ZileCalendaristice);
        luna = await Citeste<LunaAngajat>(await c.DeleteAsync($"{a}/{cm.Id}", Ct));
        Assert.Empty(luna.ConcediiMedicale);
    }
    /// <summary>
    /// Auditul, D14 (DOC-8): un certificat adus din programul vechi cu numărul vechi 5 și unul introdus în program cu numărul
    /// 5, la același angajat, nu se mai confundă (nici la calcul, nici în lista concediilor medicale): în motor, certificatele
    /// noi au numărul cu minus. Două certificate de câte 3 zile (7–9.09 și 21–23.09), prima zi neplătită:
    /// 2 × 157,14 = 314,28 → 314 lei fiecare.
    /// </summary>
    [Fact]
    public async Task Un_certificat_importat_nu_se_confunda_cu_unul_nou_cu_acelasi_numar()
    {
        var (c, n) = await Spital();
        long marca = await Angajeaza(c, n, "1890612400198", "DOICERTIFICATE");
        string a = $"/api/spital/angajati/{marca}/concedii-medicale";
        await Citeste<LunaAngajat>(await c.PostAsJsonAsync(a, Certificat(BoalaObisnuita, new(2026, 9, 7), new(2026, 9, 9), "1101", continuare: false), OptiuniJson, Ct));
        await Citeste<LunaAngajat>(await c.PostAsJsonAsync(a, Certificat(BoalaObisnuita, new(2026, 9, 21), new(2026, 9, 23), "1102", continuare: false), OptiuniJson, Ct));
        await using (var scope = Mediu.Scope())
        {
            var spitale = scope.ServiceProvider.GetRequiredService<ServiciuSpitale>();
            await using var db = spitale.DeschideBaza(spitale.Gaseste(Cod), "test");
            long contract = await db.Contracte.Where(x => x.Marca == marca).Select(x => x.Id).SingleAsync(Ct);
            var cert = await db.CertificateMedicale.Where(x => x.ContractId == contract).OrderBy(x => x.Id).ToListAsync(Ct);
            // Al doilea pare adus din programul vechi, unde avea exact numărul de rând al primului.
            cert[1].IdVechi = cert[0].Id;
            await db.SaveChangesAsync(Ct);
        }

        await Citeste<CalculLunaDto>(await c.PostAsync("/api/spital/luna/calcul", null, Ct));
        var luna = await Citeste<LunaAngajat>(await c.GetAsync($"/api/spital/angajati/{marca}/luna", Ct));
        Assert.Equal([("1101", 2, 314m), ("1102", 2, 314m)],
            luna.ConcediiMedicale.OrderBy(x => x.Numar).Select(x => (x.Numar, x.ZileUnitate, x.SumaUnitate)));
        var stat = await Citeste<StatDePlata>(await c.GetAsync("/api/spital/luna/stat-de-plata", Ct));
        Assert.Equal(628m, stat.Grupe.SelectMany(g => g.Randuri).Single(r => r.Marca == marca).ConcediiMedicale);
        var lista = (await Citeste<ListaLunaraDto>(await c.GetAsync("/api/spital/luna/liste/concedii-medicale", Ct))).Lista;
        var texte = lista.Grupe.SelectMany(g => g.Randuri).SelectMany(r => r.Valori).Select(v => v?.ToString() ?? "").ToList();
        Assert.Contains(texte, t => t.Contains("1101", StringComparison.Ordinal));
        Assert.Contains(texte, t => t.Contains("1102", StringComparison.Ordinal));
    }
}
