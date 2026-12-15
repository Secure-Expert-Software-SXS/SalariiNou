using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Xml.Linq;
using Salarii.Calcul.D112;
using Salarii.Domeniu;
using Salarii.Servicii;
using Salarii.Servicii.Contabilitate;
using Salarii.Servicii.Documente;
using Salarii.Teste.MultiSpital;
using Cat = Salarii.Catalog;

namespace Salarii.Teste.SpitalGol;

/// <summary>
/// Testul „spital gol” (vezi CLAUDE.md): de la un spital nou, fără niciun dat importat, până la statul de plată,
/// numai prin API, așa cum ar lucra interfața. Super-adminul pune spitalul în funcțiune (din șablonul național, cu
/// primul administrator), administratorul spitalului face contul salarizării; salarizarea completează nomenclatoarele, angajează 4 oameni, introduce luna
/// septembrie 2026, vede problemele înainte de calcul, calculează luna și citește statul de plată, apoi închide
/// septembrie și calculează octombrie.
/// Sumele așteptate sunt socotite de mână, cu regulile scrise în comentarii; CNP-urile și cardurile sunt inventate.
///
/// Septembrie 2026: 22 de zile lucrătoare (1.09 e marți; sâmbetele și duminicile 5–6, 12–13, 19–20, 26–27).
/// Parametrii din șablon: salariul minim 4325 (cu 200 de lei netaxabili la salariul minim, iulie–decembrie 2026), CAS 25%, CASS 10%, impozit 10%, norma de hrană 347 lei pe lună
/// (proporțional cu zilele lucrate, intră în venitul brut, cu impozit separat de 10%), prima zi de concediu medical
/// nu se plătește. Din 2018 vechimea e în gradație, deci sporul de vechime separat e 0.
/// </summary>
[Collection(ColectieMultiSpital.Nume)]
public sealed class SpitalGolTeste(MediuMultiSpital m) : TesteApi(m)
{
    private const string Cod = "spitalgol";
    private const string Salarizare = "salarizare@spitalgol.test.ro";
    private const string Administrator = "administrator@spitalgol.test.ro";
    private const string Card = "4000123412349999";
    private static readonly DateOnly Septembrie = new(2026, 9, 1);
    private static readonly DateOnly Octombrie = new(2026, 10, 1);

    [Fact]
    public async Task De_la_spital_nou_la_statul_de_plata()
    {
        // ---- 1. Super-adminul pune spitalul în funcțiune, ca în ecranul „Spital nou”: datele spitalului, configurarea din
        //         șablonul național și primul administrator, cu parolă provizorie.
        var admin = await Logat(MediuMultiSpital.SuperAdmin);
        var pus = await Citeste<Cat.SpitalPusInFunctiuneDto>(await admin.PostAsJsonAsync("/api/admin/spitale",
            new Cat.SpitalNouDate(Cod, "Spitalul Municipal de Test", "RO12345674", "Str. Testului 1", DinSablon: true,
                new Cat.AdministratorNouDate(Administrator, "Administrator Test")), Ct));
        Assert.Equal((true, 0, 1), (pus.Spital.Configurat, pus.Spital.Angajati, pus.Spital.Conturi));

        // ---- 1'. Administratorul spitalului intră cu parola provizorie, își alege una și face contul salarizării.
        var adminSpital = await PrimaIntrare(Administrator, pus.Administrator.ParolaProvizorie);
        var contSalarizare = await Citeste<Cat.ContCuParolaDto>(await adminSpital.PostAsJsonAsync("/api/spital/utilizatori",
            new Cat.ContNouDate(Salarizare, "Salarizare Test", Cat.Roluri.Salarizare), Ct));
        await PrimaIntrare(Salarizare, contSalarizare.ParolaProvizorie);

        // ---- 2. Salarizarea intră în spitalul ei: e gol.
        var c = await Logat(Salarizare);
        var rezumat = await Json(await c.GetAsync("/api/spital/rezumat", Ct));
        Assert.Equal(Cod, rezumat.GetProperty("spital").GetProperty("cod").GetString());
        Assert.Equal(0, rezumat.GetProperty("persoane").GetInt32());

        // ---- 3. Nomenclatoarele proprii ale spitalului (cele naționale vin din șablon).
        const string n = "/api/spital/nomenclatoare";
        long functie = (await Citeste<FunctieDto>(await c.PostAsJsonAsync($"{n}/functii", new FunctieDate("Asistent medical", false, false), OptiuniJson, Ct))).Id;
        long loc = (await Citeste<LocMuncaDto>(await c.PostAsJsonAsync($"{n}/locuri-munca", new LocMuncaDate("Secția Chirurgie"), OptiuniJson, Ct))).Id;
        long banca = (await Citeste<BancaDto>(await c.PostAsJsonAsync($"{n}/banci", new BancaDate("Banca de test"), OptiuniJson, Ct))).Id;
        long spor = (await Citeste<SporDto>(await c.PostAsJsonAsync($"{n}/sporuri",
            new SporDate("Spor pentru condiții deosebit de periculoase", "Spor cond.", FelSpor.Obisnuit, ModCalculSpor.ProcentDinSalariu, 15,
                TemeiLegal: "temeiul de test"), OptiuniJson, Ct))).Id;
        long sindicat = (await Citeste<SindicatDto>(await c.PostAsJsonAsync($"{n}/sindicate",
            new SindicatDate("Sindicatul de test", "SalBazaZl * 1 / 100"), OptiuniJson, Ct))).Id;
        long car = (await Citeste<TipRetinereDto>(await c.PostAsJsonAsync($"{n}/tipuri-retinere",
            new TipRetinereDate("Rată CAR", ModCalculRetinere.SumaFixa), OptiuniJson, Ct))).Id;

        var toate = await Json(await c.GetAsync(n, Ct));
        long regim8 = Id(toate, "regimuriLucru", d => d.EndsWith("8 ore", StringComparison.Ordinal));
        long co = Id(toate, "tipuriConcediu", d => d == "Concediu de odihnă");
        long cm01 = Id(toate, "tipuriConcediuMedical", d => d.StartsWith("01 ", StringComparison.Ordinal));
        long garda = Id(toate, "tipuriGarda", d => d == "Gardă în zi lucrătoare");
        long prima = Id(toate, "tipuriPrima", d => d.StartsWith("Primă", StringComparison.Ordinal));

        // ---- 4. Prima lună de lucru.
        var stare = await Citeste<StareLuni>(await c.PostAsJsonAsync("/api/spital/luna/pornire", new { luna = "2026-09-01" }, Ct));
        Assert.Equal((Septembrie, true), (stare.LunaDeLucru, stare.Pornita));
        // Datele spitalului pentru declarații (Setări): casa de sănătate, de care are nevoie D112.
        await CompleteazaDateDeclaratii(c);

        // ---- 5. Angajările.
        async Task<long> Angajeaza(string cnp, string nume, decimal salariu, string? card = Card, long? sindicatId = null,
            List<PersoanaIntretinereDate>? intretinere = null, List<SporAcordatDate>? sporuri = null) =>
            (await Citeste<FisaAngajat>(await c.PostAsJsonAsync("/api/spital/angajati", new DateAngajare
            {
                Persoana = new DatePersonale { Cnp = cnp, Nume = nume, Prenume = "Test", PersoaneIntretinere = intretinere ?? [] },
                DataAngajare = new(2026, 1, 15),
                Contract = new DateContract { ContBancar = card, BancaId = card is null ? null : banca, SindicatId = sindicatId },
                Incadrare = new DateIncadrare { FunctieId = functie, LocMuncaId = loc, RegimLucruId = regim8, SalariuTarifar = salariu, SalariuMartie2018 = salariu },
                Vechime = new VechimeDate(4, 0, 0, Septembrie),
                Sporuri = sporuri ?? [],
            }, OptiuniJson, Ct))).Marca;

        // A: salariu și primă, toată luna lucrată.
        long a = await Angajeaza("1780312400213", "POPESCU", 6000);
        // B: salariul minim, un copil în întreținere care merge la școală; fără cont bancar (plata în numerar).
        long b = await Angajeaza("2850519400221", "IONESCU", 4325, card: null,
            intretinere: [new PersoanaIntretinereDate("IONESCU", "Copil", "5150904400236", RudaIntretinere.Copil, LaScoala: true)]);
        // C: spor 15%, concediu de odihnă, o gardă, membru de sindicat și o rată la CAR.
        long cc = await Angajeaza("1821107400247", "GEORGESCU", 5280, sindicatId: sindicat, sporuri: [new SporAcordatDate(spor)]);
        // D: concediu medical (boală obișnuită), cu baza de calcul din adeverința angajatorului anterior.
        long d = await Angajeaza("2900707400258", "DUMITRESCU", 4800);

        // ---- 6. Datele lunii.
        string L(long marca) => $"/api/spital/angajati/{marca}";
        await Citeste<LunaAngajat>(await c.PostAsJsonAsync($"{L(a)}/prime", new PrimaDate(prima, new(2026, 9, 25), 500), OptiuniJson, Ct));
        await Citeste<LunaAngajat>(await c.PostAsJsonAsync($"{L(cc)}/concedii", new ConcediuDate(co, new(2026, 9, 14), new(2026, 9, 16)), OptiuniJson, Ct));
        await Citeste<LunaAngajat>(await c.PostAsJsonAsync($"{L(cc)}/garzi", new GardaDate(garda, new(2026, 9, 10), 16), OptiuniJson, Ct));
        await Citeste<LunaAngajat>(await c.PostAsJsonAsync($"{L(cc)}/retineri", new RetinereDate(car, 200), OptiuniJson, Ct));
        var lunaD = await Citeste<LunaAngajat>(await c.PostAsJsonAsync($"{L(d)}/concedii-medicale", new ConcediuMedicalDate
        {
            TipConcediuMedicalId = cm01, Seria = "CCMAB", Numar = "5001", DeLa = new(2026, 9, 21), PanaLa = new(2026, 9, 25),
            CodDiagnostic = "J06", BazaCalcul = 28800, ZileBazaCalcul = 126,
            LocPrescriere = LocPrescriere.MedicFamilie, // cerut în D112
        }, OptiuniJson, Ct));
        // Media zilnică 28800 / 126 = 228,571… → 228,57; 5 zile de boală obișnuită: 55% → 228,57 × 0,55 = 125,7135 → 125,71.
        var certificat = Assert.Single(lunaD.ConcediiMedicale);
        Assert.Equal((228.57m, 55m, 125.71m), (certificat.MedieZilnica, certificat.Procent, certificat.IndemnizatieZilnica));

        // ---- 7. Verificarea dinainte de calcul: singura observație e plata în numerar a lui B; nimic grav.
        var v = await Citeste<VerificareLuna>(await c.GetAsync("/api/spital/luna/verificare", Ct));
        Assert.Equal((Septembrie, 4, 0), (v.Luna, v.Angajati, v.ProblemeGrave));
        var problema = Assert.Single(v.Probleme);
        Assert.Equal((b, ServiciuCalcul.TipFaraCont), (problema.Marca, problema.Tip));

        // ---- 8. Calculul lunii și statul de plată.
        var calcul = await Citeste<CalculLunaDto>(await c.PostAsync("/api/spital/luna/calcul", null, Ct));
        Assert.Equal((4, 0), (calcul.Calculati, calcul.Necalculati));
        var stat = await Citeste<StatDePlata>(await c.GetAsync("/api/spital/luna/stat-de-plata", Ct));
        var grupa = Assert.Single(stat.Grupe);
        Assert.Equal("Secția Chirurgie", grupa.LocMunca);
        var r = grupa.Randuri.ToDictionary(x => x.Marca);
        Assert.Equal(4, r.Count);

        // A. Venit brut = 6000 + primă 500 + norma de hrană 347 = 6847.
        //    CAS 25% × 6847 = 1711,75 → 1712; CASS 10% × 6847 = 684,7 → 685; venit net 6847 − 1712 − 685 = 4450.
        //    Deducere: venitul depășește salariul minim + 2000 (6325) → 0.
        //    Impozit pe salariu: 10% × 4450 = 445 minus impozitul normei de hrană 10% × 347 = 34,7 → 35, deci 410;
        //    impozitul normei de hrană (35) intră la rețineri. De plată 4450 − 410 − 35 = 4005, toată pe card.
        Verifica(r[a], salariuBaza: 6000, sporuri: 0, garzi: 0, concediu: 0, cm: 0, prime: 500, alte: 347, brut: 6847,
            cas: 1712, cass: 685, deducere: 0, impozit: 410, retineri: 35, dePlata: 4005, card: 4005);

        // B. Venit brut = 4325 + 347 = 4672. Salariul de bază e chiar salariul minim, cu normă întreagă, iar venitul fără
        //    norma de hrană (4325) nu trece de 4600: din iulie 2026, 200 de lei nu intră în baza CAS, CASS și impozit
        //    (OUG 89/2025). CAS 25% × (4672 − 200) = 1118; CASS 447,2 → 447; venit net 4672 − 1118 − 447 = 3107.
        //    Deducerea personală: cu o persoană în întreținere 25% din salariul minim până la 4325; peste, scade cu 0,5
        //    puncte la fiecare 50 de lei. 4672 e în a 7-a tranșă (4626–4675) → 25 − 3,5 = 21,5% × 4325 = 929,875 → 929
        //    (trunchiat), plus 100 de lei pentru copilul de 11 ani care merge la școală = 1029.
        //    Impozit: 10% × (3107 − 1029 − 200) = 187,8 → 188, minus 35 pe norma de hrană = 153. Rețineri: impozitul
        //    normei 35. De plată 3107 − 153 − 35 = 2919, în numerar (fără card).
        Verifica(r[b], salariuBaza: 4325, sporuri: 0, garzi: 0, concediu: 0, cm: 0, prime: 0, alte: 347, brut: 4672,
            cas: 1118, cass: 447, deducere: 1029, impozit: 153, retineri: 35, dePlata: 2919, card: 0);

        // C. Salariul pe zi 5280 / 22 = 240. Concediu de odihnă 14–16.09 (3 zile), deci 19 zile lucrate.
        //    Salariul zilelor lucrate 240 × 19 = 4560; sporul 15% doar pe zilele lucrate: 36 × 19 = 684;
        //    indemnizația de concediu 240 × 3 = 720 (fără istoric, media din ultimele 3 luni nu se aplică);
        //    garda de 16 ore în zi lucrătoare, 100% din salariul pe oră: 5280 / (22 × 8) = 30 × 16 = 480;
        //    norma de hrană 347 × 19 / 22 = 299,68 → 300. Venit brut 4560 + 684 + 720 + 480 + 300 = 6744.
        //    CAS 25% × 6744 = 1686; CASS 674,4 → 674; venit net 6744 − 1686 − 674 = 4384. Deducere 0 (peste 6325).
        //    Sindicat 1% din salariul de bază lunar 5280 = 52,8 → 53, scade din baza de impozit.
        //    Impozit: 10% × (4384 − 53) = 433,1 → 433, minus 10% × 300 = 30 → 403.
        //    Rețineri: sindicat 53 + CAR 200 + impozitul normei de hrană 30 = 283. De plată 4384 − 403 − 283 = 3698.
        Verifica(r[cc], salariuBaza: 4560, sporuri: 684, garzi: 480, concediu: 720, cm: 0, prime: 0, alte: 300, brut: 6744,
            cas: 1686, cass: 674, deducere: 0, impozit: 403, retineri: 283, dePlata: 3698, card: 3698);

        // D. Concediu medical 21–25.09 (5 zile lucrătoare): prima zi nu se plătește, unitatea plătește 22–25.09:
        //    4 × 125,71 = 502,84 → 503. Zile lucrate 22 − 5 = 17: salariul 4800 / 22 × 17 = 3709,09 → 3709;
        //    norma de hrană 347 × 17 / 22 = 268,14 → 268. Venit brut 3709 + 503 + 268 = 4480.
        //    CAS: pe salariu 25% × (4480 − 503) = 994,25 → 994, plus pe concediul medical 25% × 503 = 125,75 → 126
        //    = 1120. CASS 10% × 4480 = 448 (concediul de boală obișnuită intră în baza CASS).
        //    Venit net 4480 − 1120 − 448 = 2912. Deducere fără persoane în întreținere: 20%; 4480 e în a 4-a tranșă
        //    (4476–4525) → 18% × 4325 = 778,5 → 778. Impozit 10% × (2912 − 778) = 213,4 → 213, minus 10% × 268 =
        //    26,8 → 27, deci 186. Rețineri: impozitul normei 27. De plată 2912 − 186 − 27 = 2699.
        Verifica(r[d], salariuBaza: 3709, sporuri: 0, garzi: 0, concediu: 0, cm: 503, prime: 0, alte: 268, brut: 4480,
            cas: 1120, cass: 448, deducere: 778, impozit: 186, retineri: 27, dePlata: 2699, card: 2699);

        // Totalurile: suma rândurilor, aceleași în statul de plată și în rezumatul calculului.
        Assert.Equal(6847 + 4672 + 6744 + 4480, stat.Total.VenitBrut);
        Assert.Equal(4005 + 2919 + 3698 + 2699, stat.Total.DePlata);
        Assert.Equal(2919, stat.Total.RestPlata);
        Assert.Equal((stat.Total.VenitBrut, stat.Total.DePlata), (calcul.TotalVenitBrut, calcul.TotalDePlata));
        Assert.Equal((stat.Total.VenitBrut, stat.Total.Impozit, stat.Total.DePlata), (grupa.Total.VenitBrut, grupa.Total.Impozit, grupa.Total.DePlata));
        Assert.Contains(stat.Probleme, p => p.Marca == b && p.Tip == ServiciuCalcul.TipFaraCont);
        // Auditul, D13: fiecare rând se închide la vedere, cu creionul: brut − CAS − CASS = venit net; venit net − impozit −
        // rețineri + sume adăugate = de plată; reținerile pe feluri dau totalul lor. Aici nu sunt sume adăugate (hrana e în brut).
        // La C: avans 0, popriri 0, sindicat 53, alte rețineri 200 + 30 (CAR-ul și impozitul pe hrană).
        foreach (var x in stat.Grupe.SelectMany(g => g.Randuri).Append(stat.Total))
        {
            Assert.Equal(x.VenitBrut - x.Cas - x.Cass, x.VenitNet);
            Assert.Equal((x.DePlata, 0m), (x.VenitNet - x.Impozit - x.Retineri + x.SumeAdaugate, x.SumeAdaugate));
            Assert.Equal(x.Retineri, x.Avans + x.Popriri + x.Sindicat + x.AlteRetineri);
        }
        Assert.Equal((0m, 0m, 53m, 230m), r[cc] is var rc ? (rc.Avans, rc.Popriri, rc.Sindicat, rc.AlteRetineri) : default);
        // Baza de impozit a lui C: venitul net minus sindicatul și minus hrana scutită, 4384 − 53 − 300 = 4031 (10% = 403).
        Assert.Equal((4384m, 4031m), (r[cc].VenitNet, r[cc].BazaImpozit));
        // Statul doar pentru un loc de muncă (și în PDF): totalul e cel al grupei; o sursă fără angajați spune asta.
        var doarLoc = await Citeste<StatDePlata>(await c.GetAsync($"/api/spital/luna/stat-de-plata?loc={Uri.EscapeDataString(grupa.LocMunca)}", Ct));
        Assert.Equal(($"locul de muncă {grupa.LocMunca}", grupa.Total.DePlata), (doarLoc.Filtru, Assert.Single(doarLoc.Grupe).Total.DePlata));
        Assert.Equal(stat.Grupe.Select(g => g.LocMunca), stat.Locuri);
        var faraSursa = await c.GetAsync("/api/spital/luna/stat-de-plata/pdf?sursa=Alta", Ct);
        Assert.Equal(HttpStatusCode.BadRequest, faraSursa.StatusCode);
        Assert.Contains("sursa de finanțare Alta", await Detaliu(faraSursa), StringComparison.Ordinal);

        // ---- 8a. Statul de plată tipărit (PDF, Excel) și fluturașii, cu aceleași sume.
        // Fluturașul lui C: veniturile adunate dau venitul brut (6744), iar venitul brut minus contribuții, impozit și
        // rețineri dă totalul de plată: 6744 − 1686 − 674 − 403 − 30 − 200 − 53 = 3698.
        var fluturasC = Assert.Single(await Citeste<List<FluturasSalariu>>(await c.GetAsync($"/api/spital/luna/fluturasi/date?marca={cc}", Ct)));
        // Auditul, D13: fiecare spor are rândul lui, cu denumirea din nomenclator.
        Assert.Equal([("Salariul de bază", "19 zile", 4560m), ("Spor pentru condiții deosebit de periculoase", "", 684m), ("Gărzi", "16 ore", 480m),
            ("Concediu de odihnă", "3 zile", 720m), ("Indemnizația de hrană", "", 300m)],
            fluturasC.Venituri.Select(x => (x.Denumire, x.Detaliu, x.Suma!.Value)));
        Assert.Equal([("CAS (pensie)", 1686m), ("CASS (sănătate)", 674m), ("Impozitul pe venit", 403m),
            ("Impozitul pe indemnizația de hrană", 30m), ("Rată CAR", 200m), ("Cotizația de sindicat", 53m)],
            fluturasC.Retineri.Select(x => (x.Denumire, x.Suma!.Value)));
        Assert.Equal((6744m, 3698m, 3698m, 0m), (fluturasC.VenitBrut, fluturasC.DePlata, fluturasC.Card, fluturasC.Numerar));
        // B: deducerea personală apare doar ca informație; plata e în numerar.
        var fluturasi = await Citeste<List<FluturasSalariu>>(await c.GetAsync("/api/spital/luna/fluturasi/date", Ct));
        Assert.Equal(4, fluturasi.Count);
        var fluturasB = fluturasi.Single(x => x.Marca == b);
        Assert.Contains(new LinieFluturas("Deducerea personală", "1.029", null), fluturasB.Retineri);
        Assert.Equal((2919m, 0m, 2919m), (fluturasB.DePlata, fluturasB.Card, fluturasB.Numerar));
        // D: certificatul medical are rândul lui, cu codul și zilele plătite (503 lei, toți de la spital).
        var cmFluturasD = Assert.Single(fluturasi.Single(x => x.Marca == d).Venituri, x => x.Denumire.StartsWith("Concediu medical", StringComparison.Ordinal));
        Assert.Equal(503m, cmFluturasD.Suma);
        Assert.Matches(@"^Concediu medical, cod \d\d$", cmFluturasD.Denumire);
        Assert.All(fluturasi, f =>
        {
            Assert.Equal(f.VenitBrut, f.Venituri.Sum(x => x.Suma!.Value));
            Assert.Equal(f.DePlata, f.VenitBrut - f.Retineri.Sum(x => x.Suma ?? 0));
        });

        async Task<HttpResponseMessage> Document(string adresa, string tip, string numeFisier)
        {
            var raspuns = await c.GetAsync(adresa, Ct);
            Assert.Equal(HttpStatusCode.OK, raspuns.StatusCode);
            Assert.Equal((tip, numeFisier), (raspuns.Content.Headers.ContentType?.MediaType, raspuns.Content.Headers.ContentDisposition?.FileName));
            return raspuns;
        }
        int Pagini(byte[] pdf)
        {
            using var flux = new MemoryStream(pdf);
            return PdfSharp.Pdf.IO.PdfReader.Open(flux, PdfSharp.Pdf.IO.PdfDocumentOpenMode.Import).PageCount;
        }
        // Semnăturile statului (Setări); nu schimbă sumele, deci nu cer un calcul nou (închiderea de la pasul 9 o arată).
        foreach (var (setare, valoare) in new[] { (SetariSpital.SemnaturiStat[0].Functie, "Manager"), (SetariSpital.SemnaturiStat[0].Nume, "Ion Pavel"),
            (SetariSpital.SemnaturiStat[1].Functie, "Director financiar-contabil"), (SetariSpital.SemnaturiStat[1].Nume, "Maria Popa") })
        {
            await Citeste<JsonElement>(await c.PutAsJsonAsync($"/api/spital/setari/{setare}", new { valoare }, Ct));
        }
        var pdfStat = await (await Document("/api/spital/luna/stat-de-plata/pdf", "application/pdf", "Stat_plata_2026_09.pdf")).Content.ReadAsByteArrayAsync(Ct);
        Assert.Equal(1, Pagini(pdfStat));
        var pdfFluturasi = await (await Document("/api/spital/luna/fluturasi", "application/pdf", "Fluturasi_2026_09.pdf")).Content.ReadAsByteArrayAsync(Ct);
        Assert.InRange(Pagini(pdfFluturasi), 1, 2);
        // Ca să poată fi văzute de om: în dosarul temporar.
        await File.WriteAllBytesAsync(Path.Combine(Path.GetTempPath(), "salarii_spital_gol_stat.pdf"), pdfStat, Ct);
        await File.WriteAllBytesAsync(Path.Combine(Path.GetTempPath(), "salarii_spital_gol_fluturasi.pdf"), pdfFluturasi, Ct);
        await Document($"/api/spital/luna/fluturasi?marca={cc}", "application/pdf", $"Fluturas_{cc}_2026_09.pdf");
        var excel = await Document("/api/spital/luna/stat-de-plata/excel",
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Stat_plata_2026_09.xlsx");
        using (var wb = new ClosedXML.Excel.XLWorkbook(await excel.Content.ReadAsStreamAsync(Ct)))
        {
            var ws = wb.Worksheet(1);
            Assert.Equal("Stat de plată pentru luna septembrie 2026", ws.Cell(2, 1).GetString());
            // Rândul 5 e primul angajat (A, cea mai mică marcă); coloana 17 e venitul brut, 30 totalul de plată.
            Assert.Equal(("Venit brut", "Total de plată"), (ws.Cell(4, 17).GetString(), ws.Cell(4, 30).GetString()));
            Assert.Equal((a, 6847m, 4005m), (ws.Cell(5, 2).GetValue<long>(), ws.Cell(5, 17).GetValue<decimal>(), ws.Cell(5, 30).GetValue<decimal>()));
            Assert.Equal(("Total general", stat.Total.DePlata), (ws.Cell(10, 3).GetString(), ws.Cell(10, 30).GetValue<decimal>()));
        }

        // ---- 8a'. Recapitulația lunii: veniturile adunate dau venitul brut, iar venitul brut minus contribuții, impozit și
        // rețineri dă totalul de plată; contribuția spitalului e CAM-ul din D112.
        var recap = (await Citeste<RecapitulatieDto>(await c.GetAsync("/api/spital/luna/recapitulatie", Ct))).Recapitulatie;
        Assert.Equal((Septembrie, "Tot spitalul"), (recap.Luna, recap.Filtru));
        Assert.Equal([("Numărul de posturi (contracte calculate)", 4m), ("Numărul de persoane", 4m)],
            recap.Randuri.Where(x => x.Numar).Select(x => (x.Explicatie, x.Suma!.Value)));
        Assert.Equal([
            // Salariile de bază 6000 + 4325 + 4560 + 3709; sporul lui C; garda, concediul de odihnă și sporul lui C;
            // prima lui A; norma de hrană 347 + 347 + 300 + 268.
            ("1", "Salarii de bază", 18594m), ("2", "Sporuri", 684m), ("3", "Gărzi", 480m),
            ("4", "Indemnizații de concediu de odihnă", 720m), ("5", "Prime", 500m), ("6", "Indemnizația de hrană", 1262m),
            ("7", "TOTAL SALARII BRUTE (fără concediile medicale)", 22240m),
            ("8", "Indemnizații de concediu medical suportate de spital", 503m), ("9", "TOTAL VENIT BRUT", 22743m),
            // CAS și CASS ca în stat; impozitul 410 + 153 + 403 + 186; impozitul normei de hrană 35 + 35 + 30 + 27.
            ("10", "CAS reținut salariaților (25%)", 5636m), ("11", "CASS reținut salariaților (10%)", 2254m),
            ("12", "Impozitul pe salarii", 1152m), ("13", "Impozitul pe indemnizația de hrană", 127m),
            ("14", "Cotizații de sindicat", 53m), ("15", "Rată CAR", 200m),
            // 22743 − venitul net 14853 + impozitul 1152 + reținerile 380 = 9422; 22743 − 9422 = 13321 de plată.
            ("16", "TOTAL CONTRIBUȚII, IMPOZIT ȘI REȚINERI", 9422m), ("17", "TOTAL DE PLATĂ", 13321m),
            ("18", "Contribuția asiguratorie pentru muncă (2,25%)", 507m), ("19", "TOTAL CONTRIBUȚII ALE SPITALULUI", 507m)],
            recap.Randuri.Where(x => x.Nr.Length > 0).Select(x => (x.Nr, x.Explicatie, x.Suma!.Value)));
        // Defalcările: sporul pe numele lui, plata pe card și în numerar.
        Assert.Equal([("Spor pentru condiții deosebit de periculoase", 684m), ("pe card", 4005m + 3698 + 2699), ("în numerar", 2919m)],
            recap.Randuri.Where(x => x.Detaliu && x.Explicatie is not ("Venitul net" or "Deduceri personale" or "Baza de calcul a impozitului"))
                .Select(x => (x.Explicatie, x.Suma!.Value)));
        // Un loc de muncă (aici e unul singur): aceleași sume; un loc fără angajați calculați nu are recapitulație.
        var recapLoc = (await Citeste<RecapitulatieDto>(await c.GetAsync("/api/spital/luna/recapitulatie?loc=Secția Chirurgie", Ct))).Recapitulatie;
        Assert.Equal("Doar locul de muncă Secția Chirurgie", recapLoc.Filtru);
        Assert.Equal(recap.Randuri, recapLoc.Randuri);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.GetAsync("/api/spital/luna/recapitulatie?loc=Nicăieri", Ct)).StatusCode);
        var pdfRecap = await (await Document("/api/spital/luna/recapitulatie/pdf", "application/pdf", "Recapitulatie_2026_09.pdf")).Content.ReadAsByteArrayAsync(Ct);
        Assert.Equal(1, Pagini(pdfRecap));
        await File.WriteAllBytesAsync(Path.Combine(Path.GetTempPath(), "salarii_spital_gol_recapitulatie.pdf"), pdfRecap, Ct);
        var excelRecap = await Document("/api/spital/luna/recapitulatie/excel",
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Recapitulatie_2026_09.xlsx");
        using (var wb = new ClosedXML.Excel.XLWorkbook(await excelRecap.Content.ReadAsStreamAsync(Ct)))
        {
            var randTotal = wb.Worksheet(1).RowsUsed().Single(x => x.Cell(2).GetString() == "TOTAL DE PLATĂ");
            Assert.Equal(13321m, randTotal.Cell(3).GetValue<decimal>());
        }

        // ---- 8a'''. Listele lunare: centralizatorul reținerilor are exact reținerile din recapitulație (127 + 53 + 200 = 380),
        // pe feluri, cu angajații fiecăruia; centralizatorul sporurilor, sporul lui C.
        static decimal Numar(object? v) => ((JsonElement)v!).GetDecimal();
        var retineri = (await Citeste<ListaLunaraDto>(await c.GetAsync("/api/spital/luna/liste/retineri?centralizat=true", Ct))).Lista;
        Assert.Equal("Centralizatorul reținerilor (centralizat)", retineri.Titlu);
        var feluri = Assert.Single(retineri.Grupe).Randuri.Select(r => (Fel: r.Valori[0]!.ToString()!, Angajati: Numar(r.Valori[1]), Lei: Numar(r.Valori[2]))).ToList();
        Assert.Equal([("Cotizația de sindicat (Sindicatul de test)", 1m, 53m), ("Impozitul pe indemnizația de hrană", 4m, 127m), ("Rată CAR", 1m, 200m)], feluri);
        Assert.Equal(380m, Numar(retineri.TotalGeneral!.Valori[2]));
        var retineriDetaliat = (await Citeste<ListaLunaraDto>(await c.GetAsync("/api/spital/luna/liste/retineri", Ct))).Lista;
        Assert.Equal(4, retineriDetaliat.Grupe.Single(g => g.Titlu == "Impozitul pe indemnizația de hrană").Randuri.Count);
        Assert.Equal(380m, Numar(retineriDetaliat.TotalGeneral!.Valori[3]));
        var sporuri = (await Citeste<ListaLunaraDto>(await c.GetAsync("/api/spital/luna/liste/sporuri", Ct))).Lista;
        var grupaSpor = Assert.Single(sporuri.Grupe);
        Assert.Equal("Spor pentru condiții deosebit de periculoase", grupaSpor.Titlu);
        Assert.Equal(((decimal)cc, 684m), (Numar(Assert.Single(grupaSpor.Randuri).Valori[0]), Numar(grupaSpor.Randuri[0].Valori[3])));
        // Concediile medicale: certificatul lui D (4 zile plătite de spital: prima zi nu se plătește, 4 × 125,71 → 503 lei).
        var medicale = (await Citeste<ListaLunaraDto>(await c.GetAsync("/api/spital/luna/liste/concedii-medicale", Ct))).Lista;
        var grupaCm = Assert.Single(medicale.Grupe);
        Assert.Equal("Secția Chirurgie", grupaCm.Titlu);
        var randCm = Assert.Single(grupaCm.Randuri).Valori;
        Assert.Equal(((decimal)d, "DUMITRESCU Test", "CCMAB 5001", "01", "21.09–25.09.2026"),
            (Numar(randCm[0]), randCm[1]!.ToString(), randCm[2]!.ToString(), randCm[3]!.ToString(), randCm[4]!.ToString()));
        Assert.Equal([4m, 503m, 0m, 0m, 503m], randCm[5..].Select(Numar));
        var medicaleCentralizat = (await Citeste<ListaLunaraDto>(await c.GetAsync("/api/spital/luna/liste/concedii-medicale?centralizat=true", Ct))).Lista;
        Assert.Equal(("01 – Boală obișnuită", 1m, 503m), (Assert.Single(medicaleCentralizat.Grupe[0].Randuri).Valori[0]!.ToString(),
            Numar(medicaleCentralizat.Grupe[0].Randuri[0].Valori[1]), Numar(medicaleCentralizat.TotalGeneral!.Valori[^1])));
        var pdfMedicale = await (await Document("/api/spital/luna/liste/concedii-medicale/pdf", "application/pdf", "Concedii_medicale_2026_09.pdf"))
            .Content.ReadAsByteArrayAsync(Ct);
        await File.WriteAllBytesAsync(Path.Combine(Path.GetTempPath(), "salarii_spital_gol_concedii_medicale.pdf"), pdfMedicale, Ct);
        // Concediile: cel de odihnă al lui C (14–16.09, 3 zile, 720 lei); gărzile: garda lui C (16 ore, 480 lei); primele:
        // prima lui A (500 lei).
        static string Text(object? v) => v is null ? "" : ((JsonElement)v).ValueKind == JsonValueKind.String ? ((JsonElement)v).GetString()! : ((JsonElement)v).ToString();
        var concedii = (await Citeste<ListaLunaraDto>(await c.GetAsync("/api/spital/luna/liste/concedii", Ct))).Lista;
        var randCo = Assert.Single(Assert.Single(concedii.Grupe).Randuri).Valori;
        Assert.Equal(((decimal)cc, "GEORGESCU Test", "14.09–16.09 odihnă"), (Numar(randCo[0]), Text(randCo[1]), Text(randCo[2])));
        Assert.Equal([3m, 720m, 0m, 0m, 0m], randCo[3..].Select(Numar));
        var garzi = (await Citeste<ListaLunaraDto>(await c.GetAsync("/api/spital/luna/liste/garzi?centralizat=true", Ct))).Lista;
        Assert.Equal(("Secția Chirurgie", 1m, 1m, 16m, 480m), Assert.Single(garzi.Grupe[0].Randuri).Valori is var g
            ? (Text(g[0]), Numar(g[1]), Numar(g[2]), Numar(g[3]), Numar(g[4])) : default);
        // Plata în numerar (statul pentru casierie): doar cel fără card, cu restul lui de plată din stat, 2.919 lei.
        var numerar = (await Citeste<ListaLunaraDto>(await c.GetAsync("/api/spital/luna/liste/numerar", Ct))).Lista;
        var randNumerar = Assert.Single(Assert.Single(numerar.Grupe).Randuri).Valori;
        Assert.Equal((2919m, 2919m), (Numar(randNumerar[2]), Numar(numerar.TotalGeneral!.Valori[2])));
        var prime = (await Citeste<ListaLunaraDto>(await c.GetAsync("/api/spital/luna/liste/prime?centralizat=true", Ct))).Lista;
        Assert.Equal(("Primă (sumă brută)", 1m, 500m), Assert.Single(prime.Grupe[0].Randuri).Valori is var pr
            ? (Text(pr[0]), Numar(pr[1]), Numar(pr[2])) : default);
        // Transparența veniturilor salariale: o singură funcție (toți patru sunt asistenți medicali), fără nume. Salariile de
        // bază la normă întreagă 4.325–6.000; sporul lui C: 15% × 5.280 = 792 lei pe lună; garda lui C: 100% din tariful orar
        // al salariului din martie 2018, 480 lei; indemnizația de hrană 347 lei pe lună, 347 × 12 = 4.164 lei pe an.
        var transparenta = (await Citeste<ListaLunaraDto>(await c.GetAsync("/api/spital/luna/liste/transparenta", Ct))).Lista;
        var randFunctie = Assert.Single(transparenta.Grupe[0].Randuri).Valori;
        Assert.Equal(("Asistent medical", 4m, "4.325 – 6.000"), (Text(randFunctie[1]), Numar(randFunctie[3]), Text(randFunctie[4])));
        Assert.Equal(
            [
                "Spor pentru condiții deosebit de periculoase: 15% din salariul de bază, 792 lei pe lună (temeiul de test)",
                "Gărzi: 100% din tariful orar al salariului din martie 2018, 480 lei în luna septembrie 2026 " +
                    "(cap. II art. 3 alin. (2) și (3) din anexa nr. II la Legea-cadru nr. 153/2017)",
                "Indemnizația de hrană: 347 lei pe lună, 4.164 lei pe an (art. 18 alin. (5) din Legea-cadru nr. 153/2017)",
            ], Text(randFunctie[5]).Split('\n'));
        Assert.DoesNotContain(transparenta.Grupe.SelectMany(x => x.Randuri).SelectMany(x => x.Valori).OfType<string>(),
            t => t.Contains("POPESCU", StringComparison.Ordinal) || t.Contains("GEORGESCU", StringComparison.Ordinal));
        Assert.Equal(["Voucherele de vacanță", "Limitările venitului salarial"], transparenta.Grupe[1].Randuri.Select(x => Text(x.Valori[1])));
        var pdfTransparenta = await (await Document("/api/spital/luna/liste/transparenta/pdf", "application/pdf",
            "Transparenta_2026_09.pdf")).Content.ReadAsByteArrayAsync(Ct);
        await File.WriteAllBytesAsync(Path.Combine(Path.GetTempPath(), "salarii_spital_gol_transparenta.pdf"), pdfTransparenta, Ct);
        var pdfConcedii = await (await Document("/api/spital/luna/liste/concedii/pdf", "application/pdf", "Concedii_2026_09.pdf")).Content.ReadAsByteArrayAsync(Ct);
        await File.WriteAllBytesAsync(Path.Combine(Path.GetTempPath(), "salarii_spital_gol_concedii.pdf"), pdfConcedii, Ct);
        // Nimeni nu intră în septembrie într-o tranșă nouă de vechime (toți au 4 ani).
        Assert.Empty(Assert.Single((await Citeste<ListaLunaraDto>(await c.GetAsync("/api/spital/luna/liste/vechime", Ct))).Lista.Grupe).Randuri);
        // Foaia colectivă de prezență: septembrie 2026 începe marți, deci sâmbetele și duminicile sunt 5–6, 12–13, 19–20 și
        // 26–27; concediul de odihnă al lui C (14–16) și certificatul lui D (21–25) sunt deja trecute.
        var prezenta = (await Citeste<ListaLunaraDto>(await c.GetAsync("/api/spital/luna/liste/prezenta?luna=2026-09-01", Ct))).Lista;
        Assert.Equal(3 + 30 + FoaiePrezenta.ColoaneDeCompletat.Length, prezenta.Coloane.Count);
        Assert.Equal([5, 6, 12, 13, 19, 20, 26, 27], prezenta.Coloane.Select((k, i) => (k, i)).Where(x => x.k.Umbrita).Select(x => x.i - 2));
        var foaie = Assert.Single(prezenta.Grupe);
        Assert.Equal(4, foaie.Randuri.Count);
        string[] Zile(long marca) => [.. foaie.Randuri.Single(r => Numar(r.Valori[1]) == marca).Valori[3..33].Select(Text)];
        Assert.Equal(["CO", "CO", "CO"], Zile(cc)[13..16]);
        Assert.Equal(3, Zile(cc).Count(z => z.Length > 0));
        Assert.Equal(["CM", "CM", "CM", "CM", "CM"], Zile(d)[20..25]);
        Assert.All(Zile(a), z => Assert.Equal("", z));
        var pdfPrezenta = await (await Document("/api/spital/luna/liste/prezenta/pdf?luna=2026-09-01", "application/pdf", "Prezenta_2026_09.pdf"))
            .Content.ReadAsByteArrayAsync(Ct);
        Assert.Equal(1, Pagini(pdfPrezenta));
        await File.WriteAllBytesAsync(Path.Combine(Path.GetTempPath(), "salarii_spital_gol_prezenta.pdf"), pdfPrezenta, Ct);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.GetAsync("/api/spital/luna/liste/necunoscuta", Ct)).StatusCode);
        var pdfRetineri = await (await Document("/api/spital/luna/liste/retineri/pdf", "application/pdf", "Retineri_2026_09.pdf")).Content.ReadAsByteArrayAsync(Ct);
        Assert.Equal(1, Pagini(pdfRetineri));
        await File.WriteAllBytesAsync(Path.Combine(Path.GetTempPath(), "salarii_spital_gol_retineri.pdf"), pdfRetineri, Ct);
        var excelSporuri = await Document("/api/spital/luna/liste/sporuri/excel?centralizat=true",
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Sporuri_centralizat_2026_09.xlsx");
        using (var wb = new ClosedXML.Excel.XLWorkbook(await excelSporuri.Content.ReadAsStreamAsync(Ct)))
        {
            var randTotal = wb.Worksheet(1).RowsUsed().Single(x => x.Cell(1).GetString() == "TOTAL");
            Assert.Equal(684m, randTotal.Cell(3).GetValue<decimal>());
        }

        // ---- 8a''. Nota contabilă: spitalul nou are rândurile din șablon (conturile instituțiilor publice). Aceleași sume ca
        // în recapitulație, pe conturi; ce rămâne în 421 și 423 (credit − debit) e exact totalul de plată.
        const string adresaNota = "/api/spital/luna/nota-contabila";
        var definitie = await Citeste<DefinitieNotaDto>(await c.GetAsync("/api/spital/nota-contabila/randuri", Ct));
        Assert.Contains(definitie.Sume, x => x.Cod == $"{SumeNota.PrefixSpor}{spor}");
        var nota = (await Citeste<NotaContabilaDto>(await c.GetAsync(adresaNota, Ct))).Nota;
        Assert.Empty(nota.Probleme);
        const string ch = "641.00.00", d421 = "421.00.00.00";
        Assert.Equal([
            ("Personal – salarii de bază", ch, d421, "10.01.01", 18594m), ("Personal – sporuri", ch, d421, "10.01.05", 684m),
            ("Personal – gărzi", ch, d421, "10.01.01", 480m), ("Personal – concedii de odihnă și zile libere plătite", ch, d421, "10.01.01", 720m),
            ("Personal – prime și premii", ch, d421, "10.01.08", 500m), ("Personal – indemnizația de hrană", ch, d421, "10.01.17", 1262m),
            ("Personal – concedii medicale suportate de unitate", "645.08.00.01", "423.00.00", "10.01.30", 503m),
            ("Personal – impozit pe veniturile din salarii", d421, "444.00.00.01", "", 1152m),
            ("Personal – impozit pe indemnizația de hrană", d421, "444.00.00.03", "", 127m),
            ("Personal – contribuția de asigurări sociale (CAS)", d421, "431.02.00", "", 5636m),
            ("Personal – contribuția de asigurări sociale de sănătate (CASS)", d421, "431.04.00", "", 2254m),
            ("Personal – cotizații de sindicat", d421, "427.01.00.01", "", 53m),
            ("Personal – rețineri datorate terților", d421, "427.01.00.01", "", 200m),
            ("Angajator – contribuția asiguratorie pentru muncă", "645.07.00", "431.06.00", "10.03.07", 507m)],
            nota.Total.Linii.Select(l => (l.Explicatie, l.ContDebit, l.ContCredit, l.ArticolBugetar, l.Suma)));
        // Venitul brut 22743 + contribuțiile, impozitul și reținerile 9422 + CAM 507.
        Assert.Equal(32672m, nota.Total.Total);
        // Credit 421: 22240, credit 423: 503; debit 421: 9422 → 13321, totalul de plată din recapitulație.
        static bool Datorat(string cont) => cont.StartsWith("421", StringComparison.Ordinal) || cont.StartsWith("423", StringComparison.Ordinal);
        Assert.Equal(13321m, nota.Total.Linii.Where(l => Datorat(l.ContCredit)).Sum(l => l.Suma) - nota.Total.Linii.Where(l => Datorat(l.ContDebit)).Sum(l => l.Suma));
        Assert.Equal(nota.Total.Linii, Assert.Single(nota.PeLocuri).Linii);

        // Contabilul mută sindicatul în rândul reținerilor datorate terților: întâi trebuie scos din rândul lui (o sumă se
        // înregistrează o singură dată); cât timp nu e în niciun rând, nota îl arată ca problemă.
        var randSindicat = definitie.Randuri.Single(x => x.Sume.SequenceEqual(["Sindicat"]));
        var randTerti = definitie.Randuri.Single(x => x.Sume.Contains(SumeNota.ToateRetinerile));
        RandNotaDate DateRand(RandNotaDto x, List<string> sume, bool activ = true) =>
            new(x.Explicatie, x.ContDebit, x.ContCredit, x.ArticolBugetar, sume, activ);
        var greseli = await Probleme(await c.PutAsJsonAsync($"/api/spital/nota-contabila/randuri/{randTerti.Id}",
            DateRand(randTerti, [.. randTerti.Sume, "Sindicat"]), OptiuniJson, Ct));
        Assert.Contains("e deja în rândul „Personal – cotizații de sindicat”", Assert.Single(greseli["sume"]));
        await Citeste<RandNotaDto>(await c.PutAsJsonAsync($"/api/spital/nota-contabila/randuri/{randSindicat.Id}",
            DateRand(randSindicat, randSindicat.Sume, activ: false), OptiuniJson, Ct));
        nota = (await Citeste<NotaContabilaDto>(await c.GetAsync(adresaNota, Ct))).Nota;
        Assert.Equal("Suma „Cotizațiile de sindicat” (53 lei) nu e în niciun rând al notei: adăugați-o la rândul potrivit.", Assert.Single(nota.Probleme));
        await Citeste<RandNotaDto>(await c.PutAsJsonAsync($"/api/spital/nota-contabila/randuri/{randTerti.Id}",
            DateRand(randTerti, [.. randTerti.Sume, "Sindicat"]), OptiuniJson, Ct));
        nota = (await Citeste<NotaContabilaDto>(await c.GetAsync(adresaNota, Ct))).Nota;
        Assert.Empty(nota.Probleme);
        Assert.Equal(253m, nota.Total.Linii.Single(l => l.Explicatie == "Personal – rețineri datorate terților").Suma);
        Assert.DoesNotContain(nota.Total.Linii, l => l.Explicatie == "Personal – cotizații de sindicat");
        // Un cont greșit se spune lângă câmp.
        greseli = await Probleme(await c.PutAsJsonAsync($"/api/spital/nota-contabila/randuri/{randTerti.Id}",
            new RandNotaDate(randTerti.Explicatie, "421 00", randTerti.ContCredit, "", randTerti.Sume), OptiuniJson, Ct));
        Assert.Equal(["contDebit"], greseli.Keys);
        var pdfNota = await (await Document($"{adresaNota}/pdf", "application/pdf", "Nota_contabila_2026_09.pdf")).Content.ReadAsByteArrayAsync(Ct);
        Assert.Equal(1, Pagini(pdfNota));
        await File.WriteAllBytesAsync(Path.Combine(Path.GetTempPath(), "salarii_spital_gol_nota_contabila.pdf"), pdfNota, Ct);
        var excelNota = await Document($"{adresaNota}/excel",
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Nota_contabila_2026_09.xlsx");
        using (var wb = new ClosedXML.Excel.XLWorkbook(await excelNota.Content.ReadAsStreamAsync(Ct)))
        {
            // Coloanele: locul de muncă, nr., explicația, contul debitor, creditor, articolul, suma.
            var randCam = wb.Worksheet(1).RowsUsed().Single(x => x.Cell(4).GetString() == "645.07.00");
            Assert.Equal(("Tot spitalul", 507m), (randCam.Cell(1).GetString(), randCam.Cell(7).GetValue<decimal>()));
        }

        // ---- 8b. Declarația D112 pe septembrie. Lipsesc încă datele spitalului: codul CAEN și cine semnează.
        const string adresaD112 = "/api/spital/declaratii/d112";
        var d112 = await Citeste<D112Dto>(await c.GetAsync(adresaD112, Ct));
        Assert.Equal((Septembrie, false), (d112.Luna, d112.SePoateDescarca));
        Assert.Equal(["(caen)", "(nume_declar)", "(prenume_declar)", "(functie_declar)"],
            d112.Probleme.Select(p => System.Text.RegularExpressions.Regex.Match(p.Mesaj, @"\([a-z_]+\)").Value));
        Assert.All(d112.Probleme, p => Assert.Equal((0L, VerificareD112.TipIdentitate), (p.Marca, p.Tip)));
        Assert.Equal(HttpStatusCode.BadRequest, (await c.GetAsync($"{adresaD112}/fisier", Ct)).StatusCode);
        foreach (var (setare, valoare) in new[] { (SetariSpital.CodCaen, "8610"), (SetariSpital.DeclarantNume, "Popa"),
            (SetariSpital.DeclarantPrenume, "Maria"), (SetariSpital.DeclarantFunctie, "Director financiar-contabil") })
        {
            await Citeste<JsonElement>(await c.PutAsJsonAsync($"/api/spital/setari/{setare}", new { valoare }, Ct));
        }

        d112 = await Citeste<D112Dto>(await c.GetAsync(adresaD112, Ct));
        Assert.True(d112.SePoateDescarca, string.Join("; ", d112.Probleme.Select(p => p.Mesaj)));
        // CUI-ul se scrie fără „RO”.
        Assert.Equal(("12345674", "D112_12345674_2026_09.xml", "Popa Maria"), (d112.Spital!.Cui, d112.NumeFisier, d112.Spital.Declarant));
        Assert.Equal((4, 4), (d112.Asigurati, d112.Salariati));
        var datorat = d112.Obligatii.ToDictionary(o => o.Cod, o => o.Datorat);
        // Impozitul reținut: cel din stat plus cel pe norma de hrană (trecut la rețineri): 445 + 188 + 433 + 213 = 1279.
        Assert.Equal(410 + 35 + 153 + 35 + 403 + 30 + 186 + 27, datorat["602"]);
        // CAS și CASS: ce s-a reținut în stat (1712 + 1118 + 1686 + 1120, 685 + 447 + 674 + 448).
        Assert.Equal((5636m, 2254m), (datorat["412"], datorat["432"]));
        Assert.Equal((stat.Total.Cas, stat.Total.Cass), (datorat["412"], datorat["432"]));
        // CAM 2,25%, o singură rotunjire pe spital: baza = veniturile brute fără cei 200 de lei netaxabili ai lui B
        // (OUG 89/2025 art. III: nici CAM nu se datorează pe ei; 6847 + 4472 + 6744 + 4480 = 22543) → 507,2175 → 507.
        Assert.Equal(507, datorat["480"]);
        Assert.Equal(1279 + 5636 + 2254 + 507, d112.TotalPlata);

        var fisier = await c.GetAsync($"{adresaD112}/fisier", Ct);
        Assert.Equal(HttpStatusCode.OK, fisier.StatusCode);
        Assert.Equal(("application/xml", "D112_12345674_2026_09.xml"),
            (fisier.Content.Headers.ContentType?.MediaType, fisier.Content.Headers.ContentDisposition?.FileName));
        var xml = XDocument.Load(await fisier.Content.ReadAsStreamAsync(Ct));
        // Și programul ANAF (DUKIntegrator), când e pe calculator, îl primește fără greșeli.
        if (DukIntegrator.Disponibil || Livrare.Activa)
        {
            Assert.Empty(DukIntegrator.Verifica("D112", xml));
        }
        XNamespace ns = FisierD112.SpatiuNume;
        Assert.Equal(("12345674", "8610", "IS"), ((string?)xml.Root!.Element(ns + "angajator")?.Attribute("cif"),
            (string?)xml.Root.Element(ns + "angajator")?.Attribute("caen"), (string?)xml.Root.Element(ns + "angajator")?.Attribute("casaAng")));
        Assert.Equal(4, xml.Root.Elements(ns + "asigurat").Count());
        Assert.DoesNotContain(FisierD112.VerificaSchema(xml, []), p => !p.AbatereSchema);

        // ---- 8c. D100 (vărsământul pentru persoanele cu handicap): 4 angajați toată luna, sub pragul de 50, deci nimic de
        // plată și niciun fișier; datele spitalului sunt deja complete.
        var d100 = await Citeste<D100Dto>(await c.GetAsync("/api/spital/declaratii/d100", Ct));
        Assert.Equal((Septembrie, false, 0), (d100.Luna, d100.SePoateDescarca, d100.Probleme.Count));
        Assert.Equal((4m, true, 0m), (d100.Fond!.NumarMediuAngajati, d100.Fond.SubPrag, d100.Fond.Suma));
        Assert.Equal(("25.10.2026", "10810010926251026000044"), (d100.Scadenta, d100.NumarEvidenta));
        Assert.Equal(HttpStatusCode.BadRequest, (await c.GetAsync("/api/spital/declaratii/d100/fisier", Ct)).StatusCode);

        // ---- 9. Închiderea lui septembrie. Plata în numerar a lui B nu oprește închiderea.
        var inchidere = await Citeste<VerificareInchidere>(await c.GetAsync("/api/spital/luna/inchidere", Ct));
        Assert.True(inchidere.SePoateInchide, string.Join("; ", inchidere.Probleme));
        var inchisa = await Citeste<InchidereLunaDto>(await c.PostAsync("/api/spital/luna/inchidere", null, Ct));
        Assert.Equal((Septembrie, Octombrie, 4), (inchisa.LunaInchisa, inchisa.LunaNoua, inchisa.Contracte));

        // ---- 9a. D112 rectificativă pe septembrie (închis). D112 a fost descărcată o dată, deci acum se propune rectificativa;
        // fără corecturi nu schimbă nimic.
        var rect = await Citeste<D112Dto>(await c.GetAsync(adresaD112, Ct));
        Assert.Equal((true, 1, 0, 0), (rect.Rectificativa, rect.Descarcari.Count, rect.Schimbari.Count, rect.DiferenteObligatii.Count));
        Assert.False(rect.Descarcari[0].Rectificativa);
        // Corecturi după depunere: CNP-ul lui A era greșit (se corectează în fișă) și numărul certificatului lui D (în luna
        // închisă se pot corecta datele de declarat ale certificatului, fără să se schimbe banii).
        var fisaA = await Citeste<FisaAngajat>(await c.GetAsync(L(a), Ct));
        await Citeste<JsonElement>(await c.PutAsJsonAsync($"/api/spital/persoane/{fisaA.Persoana.Id}",
            new DatePersonale { Cnp = "1780312400231", Nume = "POPESCU", Prenume = "Test" }, OptiuniJson, Ct));
        var certificateSep = await Citeste<List<CertificatD112Dto>>(await c.GetAsync("/api/spital/luna/certificate-d112?luna=2026-09-01", Ct));
        var cmD = Assert.Single(certificateSep);
        Assert.Equal((d, "CCMAB", "5001"), (cmD.Marca, cmD.Seria, cmD.Numar));
        var cmCorectat = await Citeste<CertificatD112Dto>(await c.PutAsJsonAsync($"/api/spital/luna/certificate-d112/{cmD.Id}",
            new DateDeclarareCertificat("CCMAB", "5002", cmD.DataCertificat, "", "J06", "", "", ""), OptiuniJson, Ct));
        Assert.Equal("5002", cmCorectat.Numar);
        // O dată de acordare după sfârșitul concediului nu se primește.
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PutAsJsonAsync($"/api/spital/luna/certificate-d112/{cmD.Id}",
            new DateDeclarareCertificat("CCMAB", "5002", new DateOnly(2026, 9, 30), "", "J06", "", "", ""), OptiuniJson, Ct)).StatusCode);

        rect = await Citeste<D112Dto>(await c.GetAsync(adresaD112, Ct));
        Assert.True(rect.SePoateDescarca, string.Join("; ", rect.Probleme.Select(p => p.Mesaj)));
        Assert.Equal([(a, "CnpCorectat"), (d, "DateSchimbate")], rect.Schimbari.Select(s => (s.Marca, s.Fel)));
        // Banii nu se schimbă.
        Assert.Empty(rect.DiferenteObligatii);
        Assert.Equal(1279 + 5636 + 2254 + 507, rect.TotalPlata);
        var fisierRect = await c.GetAsync($"{adresaD112}/fisier?rectificativa=true&tip=9", Ct);
        Assert.Equal(HttpStatusCode.OK, fisierRect.StatusCode);
        Assert.Equal("D112_12345674_2026_09_rectificativa.xml", fisierRect.Content.Headers.ContentDisposition?.FileName);
        var xmlRect = XDocument.Load(await fisierRect.Content.ReadAsStreamAsync(Ct));
        if (DukIntegrator.Disponibil || Livrare.Activa)
        {
            Assert.Empty(DukIntegrator.Verifica("D112", xmlRect));
        }
        Assert.Equal(("1", "9"), ((string?)xmlRect.Root!.Attribute("d_rec"), (string?)xmlRect.Root.Attribute("tip_rec")));
        var asigA = xmlRect.Root.Elements(ns + "asigurat").Single(e => (string?)e.Attribute("cnpAsig") == "1780312400231");
        Assert.Equal(("1780312400213", null), ((string?)asigA.Attribute("cnpAnt"), (string?)asigA.Attribute("numeAnt")));
        Assert.Equal("5002", (string?)xmlRect.Descendants(ns + "asiguratD").Single().Attribute("D_2"));
        Assert.DoesNotContain(FisierD112.VerificaSchema(xmlRect, []), p => !p.AbatereSchema);
        // A doua rectificativă se compară cu prima: nimic schimbat. Inițiala se poate alege în continuare.
        rect = await Citeste<D112Dto>(await c.GetAsync(adresaD112, Ct));
        Assert.Equal((2, true, 9, 0), (rect.Descarcari.Count, rect.Descarcari[0].Rectificativa, rect.Descarcari[0].TipRec, rect.Schimbari.Count));
        var initiala = await Citeste<D112Dto>(await c.GetAsync($"{adresaD112}?rectificativa=false", Ct));
        Assert.Equal((false, "D112_12345674_2026_09.xml"), (initiala.Rectificativa, initiala.NumeFisier));
        Assert.Equal(HttpStatusCode.BadRequest, (await c.GetAsync($"{adresaD112}?rectificativa=true&tip=2", Ct)).StatusCode);

        // Vechimea: toți aveau 4 ani la 1.09; septembrie are 30 de zile, toate socotite (concediul de odihnă și cel
        // medical intră în vechime) → 4 ani și o lună. C mai are 16 ore de gardă, la 8 ore pe zi = 2 zile.
        async Task<VechimeDate> Vechime(long marca) => (await Citeste<FisaAngajat>(await c.GetAsync($"{L(marca)}", Ct))).Vechime;
        Assert.Equal(new VechimeDate(4, 1, 0, Octombrie), await Vechime(a));
        Assert.Equal(new VechimeDate(4, 1, 2, Octombrie), await Vechime(cc));
        Assert.Equal(new VechimeDate(4, 1, 0, Octombrie), await Vechime(d));

        // ---- 10. Octombrie (22 de zile lucrătoare, toate lucrate): fără date noi. Prima lui A a fost doar în
        // septembrie; sporul, sindicatul și rata CAR ale lui C continuă; D nu mai are concediu medical.
        var calculOct = await Citeste<CalculLunaDto>(await c.PostAsync("/api/spital/luna/calcul", null, Ct));
        Assert.Equal((Octombrie, 4, 0), (calculOct.Luna, calculOct.Calculati, calculOct.Necalculati));
        var oct = (await Citeste<StatDePlata>(await c.GetAsync("/api/spital/luna/stat-de-plata", Ct))).Grupe.Single().Randuri.ToDictionary(x => x.Marca);

        // A. 6000 + 347 = 6347. CAS 1586,75 → 1587; CASS 634,7 → 635; net 6347 − 1587 − 635 = 4125; deducere 0
        //    (peste 6325). Impozit 10% × 4125 = 412,5 → 413, minus 35 = 378. De plată 4125 − 378 − 35 = 3712.
        Verifica(oct[a], salariuBaza: 6000, sporuri: 0, garzi: 0, concediu: 0, cm: 0, prime: 0, alte: 347, brut: 6347,
            cas: 1587, cass: 635, deducere: 0, impozit: 378, retineri: 35, dePlata: 3712, card: 3712);
        // B. La fel ca în septembrie.
        Verifica(oct[b], salariuBaza: 4325, sporuri: 0, garzi: 0, concediu: 0, cm: 0, prime: 0, alte: 347, brut: 4672,
            cas: 1118, cass: 447, deducere: 1029, impozit: 153, retineri: 35, dePlata: 2919, card: 0);
        // C. 5280 + spor 36 × 22 = 792 + 347 = 6419. CAS 1604,75 → 1605; CASS 641,9 → 642; net 6419 − 1605 − 642
        //    = 4172; deducere 0. Impozit 10% × (4172 − sindicat 53) = 411,9 → 412, minus 35 = 377.
        //    Rețineri 53 + 200 + 35 = 288. De plată 4172 − 377 − 288 = 3507.
        Verifica(oct[cc], salariuBaza: 5280, sporuri: 792, garzi: 0, concediu: 0, cm: 0, prime: 0, alte: 347, brut: 6419,
            cas: 1605, cass: 642, deducere: 0, impozit: 377, retineri: 288, dePlata: 3507, card: 3507);
        // D. 4800 + 347 = 5147. CAS 1286,75 → 1287; CASS 514,7 → 515; net 5147 − 1287 − 515 = 3345. Deducere:
        //    5147 e în tranșa a 17-a (5126–5175) → 20 − 8,5 = 11,5% × 4325 = 497,375 → 497. Impozit 10% ×
        //    (3345 − 497) = 284,8 → 285, minus 35 = 250. De plată 3345 − 250 − 35 = 3060.
        Verifica(oct[d], salariuBaza: 4800, sporuri: 0, garzi: 0, concediu: 0, cm: 0, prime: 0, alte: 347, brut: 5147,
            cas: 1287, cass: 515, deducere: 497, impozit: 250, retineri: 35, dePlata: 3060, card: 3060);

        // Septembrie a rămas cum era.
        var sep = await Citeste<StatDePlata>(await c.GetAsync("/api/spital/luna/stat-de-plata?luna=2026-09-01", Ct));
        Assert.Equal((6847m + 4672 + 6744 + 4480, 4005m + 2919 + 3698 + 2699), (sep.Total.VenitBrut, sep.Total.DePlata));

        // ---- 11. D112 pe septembrie se face și după închidere, cu aceleași sume (luna se calculează cu datele ei).
        var d112Sep = await Citeste<D112Dto>(await c.GetAsync($"{adresaD112}?luna=2026-09-01", Ct));
        Assert.True(d112Sep.SePoateDescarca, string.Join("; ", d112Sep.Probleme.Select(p => p.Mesaj)));
        Assert.Equal((d112.TotalPlata, d112.Asigurati), (d112Sep.TotalPlata, d112Sep.Asigurati));
        // Fără lună aleasă: cea mai nouă lună calculată. O primă adăugată după calcul cere un calcul nou, altfel declarația
        // n-ar fi la fel cu statul de plată.
        var d112Oct = await Citeste<D112Dto>(await c.GetAsync(adresaD112, Ct));
        Assert.Equal((Octombrie, true), (d112Oct.Luna, d112Oct.SePoateDescarca));
        Assert.Equal([Octombrie, Septembrie], d112Oct.LuniCalculate);
        // O corectură a certificatului din septembrie (închis), pentru rectificativă, nu cere un calcul nou al lui octombrie.
        await Citeste<CertificatD112Dto>(await c.PutAsJsonAsync($"/api/spital/luna/certificate-d112/{cmD.Id}",
            new DateDeclarareCertificat("CCMAB", "5003", cmD.DataCertificat, "", "J06", "", "", ""), OptiuniJson, Ct));
        var inchidereOct = await Citeste<VerificareInchidere>(await c.GetAsync("/api/spital/luna/inchidere", Ct));
        Assert.True(inchidereOct.SePoateInchide, string.Join("; ", inchidereOct.Probleme));
        await Citeste<LunaAngajat>(await c.PostAsJsonAsync($"{L(a)}/prime", new PrimaDate(prima, new(2026, 10, 20), 100), OptiuniJson, Ct));
        d112Oct = await Citeste<D112Dto>(await c.GetAsync(adresaD112, Ct));
        var schimbat = Assert.Single(d112Oct.Probleme);
        Assert.Equal((a, ServiciuD112.TipCalculVechi, false), (schimbat.Marca, schimbat.Tip, d112Oct.SePoateDescarca));
    }

    private static void Verifica(RandStat r, decimal salariuBaza, decimal sporuri, decimal garzi, decimal concediu, decimal cm,
        decimal prime, decimal alte, decimal brut, decimal cas, decimal cass, decimal deducere, decimal impozit, decimal retineri,
        decimal dePlata, decimal card)
    {
        Assert.Equal(
            (salariuBaza, 0m, sporuri, 0m, garzi, concediu, cm, prime, alte, brut),
            (r.SalariuBaza, r.SporVechime, r.Sporuri, r.OreSuplimentare, r.Garzi, r.IndemnizatieConcediu, r.ConcediiMedicale, r.Prime,
                r.AlteVenituri, r.VenitBrut));
        Assert.Equal((cas, cass, deducere, impozit, retineri, dePlata, card, dePlata - card),
            (r.Cas, r.Cass, r.DeducerePersonala, r.Impozit, r.Retineri, r.DePlata, r.Card, r.RestPlata));
    }

    /// <summary>Id-ul rândului dintr-o listă de nomenclator, după denumire (cum alege utilizatorul din listă).</summary>
    private static long Id(JsonElement toate, string lista, Func<string, bool> denumire) =>
        toate.GetProperty(lista).EnumerateArray().Single(x => denumire(x.GetProperty("denumire").GetString()!)).GetProperty("id").GetInt64();
}
