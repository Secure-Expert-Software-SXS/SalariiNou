using System.Text.RegularExpressions;
using Microsoft.Playwright;
using Salarii.Teste.MultiSpital;
using static Microsoft.Playwright.Assertions;

namespace Salarii.Teste.SpitalGol;

/// <summary>
/// Testul „spital gol” prin interfață: aceeași poveste ca <see cref="SpitalGolTeste"/>, dar salarizarea lucrează în
/// browser, ca un utilizator: completează nomenclatoarele, pornește luna, angajează 4 oameni pas cu pas, introduce
/// luna, vede problemele, calculează, citește statul de plată, închide septembrie, descarcă D112 și lista pentru bancă, apoi calculează octombrie. Sumele
/// așteptate sunt cele socotite de mână în <see cref="SpitalGolTeste"/>.
/// Spitalul îl pune în funcțiune super-adminul, din ecranele de administrare.
/// </summary>
[Collection(ColectieMultiSpital.Nume)]
public sealed partial class SpitalGolInterfataTeste(MediuMultiSpital m) : TesteApi(m)
{
    private const string Cod = "spitalgolui";
    private const string Salarizare = "salarizare@spitalgolui.test.ro";
    private const string Administrator = "administrator@spitalgolui.test.ro";

    [Fact]
    public async Task De_la_spital_nou_la_statul_de_plata_prin_interfata()
    {
        Mediu.SariDacaLipseste();
        await using var program = await InterfataPornita.PornesteAsync(Mediu);
        var admin = await program.PaginaNouaAsync();
        var pagina = await program.PaginaNouaAsync();
        try
        {
            string provizorie = await PuneInFunctiune(admin);
            await Scenariu(pagina, provizorie);
        }
        catch (Exception)
        {
            foreach (var (p, nume) in new[] { (pagina, "salarii_spital_gol_interfata.png"), (admin, "salarii_spital_gol_administrare.png") })
            {
                string poza = Path.Combine(Path.GetTempPath(), nume);
                await p.ScreenshotAsync(new() { Path = poza, FullPage = true });
                TestContext.Current.TestOutputHelper?.WriteLine($"Ecranul de la greșeală: {poza} ({p.Url})");
            }
            throw;
        }
    }

    /// <summary>
    /// ---- 1. Super-adminul pune spitalul în funcțiune din ecranul „Spital nou” (datele, șablonul național, primul
    /// administrator), apoi face din fișa spitalului contul salarizării. Întoarce parola provizorie a salarizării.
    /// </summary>
    private async Task<string> PuneInFunctiune(IPage a)
    {
        await a.GotoAsync("/");
        await a.GetByLabel("E-mail").FillAsync(MediuMultiSpital.SuperAdmin);
        await a.GetByLabel("Parola").FillAsync(Mediu.ParolaTest);
        await a.GetByRole(AriaRole.Button, new() { Name = "Intră în cont" }).ClickAsync();
        await Expect(a).ToHaveURLAsync(new Regex("/administrare$"));
        await a.GetByRole(AriaRole.Link, new() { Name = "Spital nou" }).ClickAsync();

        // Pasul 1: codul se propune din nume; CUI-ul greșit se vede pe loc.
        await a.GetByLabel("Numele spitalului").FillAsync("Spitalul Municipal de Test");
        await Expect(a.GetByLabel("Codul spitalului în program")).ToHaveValueAsync("sm_test");
        await a.GetByLabel("Codul spitalului în program").FillAsync(Cod);
        await a.GetByLabel("Codul fiscal (CUI)").FillAsync("RO23456780");
        await a.GetByRole(AriaRole.Button, new() { Name = "Continuă" }).ClickAsync();
        await Expect(a.GetByText("cifra de control nu se potrivește")).ToBeVisibleAsync();
        await a.GetByLabel("Codul fiscal (CUI)").FillAsync("RO23456783");
        await a.GetByLabel("Adresa").FillAsync("Str. Testului 1");
        await a.GetByRole(AriaRole.Button, new() { Name = "Continuă" }).ClickAsync();

        // Pasul 2: din șablonul național (alegerea de la început).
        await Expect(a.GetByLabel("Din șablonul național")).ToBeCheckedAsync();
        await a.GetByRole(AriaRole.Button, new() { Name = "Continuă" }).ClickAsync();

        // Pasul 3: primul administrator; pasul 4: confirmarea.
        await a.GetByLabel("E-mail").FillAsync(Administrator);
        await a.GetByLabel("Numele și prenumele").FillAsync("Administrator Test");
        await a.GetByRole(AriaRole.Button, new() { Name = "Continuă" }).ClickAsync();
        await Expect(a.GetByText("CUI 23456783, cod în program spitalgolui")).ToBeVisibleAsync();
        await a.GetByRole(AriaRole.Button, new() { Name = "Pune spitalul în funcțiune" }).ClickAsync();

        var mesaj = a.GetByRole(AriaRole.Status).Filter(new() { HasText = "Parola provizorie pentru Administrator Test" });
        await Expect(mesaj).ToBeVisibleAsync();
        Assert.Matches("^[a-z2-9]{4}(-[a-z2-9]{4}){3}$", (await mesaj.Locator("p").First.InnerTextAsync()).Trim());
        await a.GetByRole(AriaRole.Button, new() { Name = "Am notat-o" }).ClickAsync();

        // Fișa spitalului: configurat, fără angajați; contul salarizării.
        await Expect(a.GetByRole(AriaRole.Heading, new() { Name = "Spitalul Municipal de Test" })).ToBeVisibleAsync();
        await Expect(a.GetByText("Configurat, luna de lucru nepornită")).ToBeVisibleAsync();
        await a.GetByRole(AriaRole.Button, new() { Name = "Adaugă un cont" }).ClickAsync();
        await a.GetByLabel("E-mail").FillAsync(Salarizare);
        await a.GetByLabel("Numele și prenumele").FillAsync("Salarizare Test");
        await a.GetByLabel("Rolul").SelectOptionAsync(new SelectOptionValue { Label = "Salarizare" });
        await a.GetByRole(AriaRole.Button, new() { Name = "Creează contul" }).ClickAsync();
        mesaj = a.GetByRole(AriaRole.Status).Filter(new() { HasText = "Parola provizorie pentru Salarizare Test" });
        await Expect(mesaj).ToBeVisibleAsync();
        string provizorie = (await mesaj.Locator("p").First.InnerTextAsync()).Trim();

        // Lista spitalelor îl arată (după CUI: testul prin API face un spital cu același nume).
        await a.GetByRole(AriaRole.Link, new() { Name = "Spitale" }).First.ClickAsync();
        await Expect(a.GetByRole(AriaRole.Row).Filter(new() { HasText = "23456783" }))
            .ToContainTextAsync("Spitalul Municipal de Test", new() { UseInnerText = true });
        return provizorie;
    }

    private async Task Scenariu(IPage p, string provizorie)
    {
        // ---- 2. Salarizarea intră prima dată, cu parola provizorie, și își alege una; spitalul e gol.
        await p.GotoAsync("/");
        await Expect(p).ToHaveURLAsync(new Regex("/logare"));
        await p.GetByLabel("E-mail").FillAsync(Salarizare);
        await p.GetByLabel("Parola").FillAsync(provizorie);
        await p.GetByRole(AriaRole.Button, new() { Name = "Intră în cont" }).ClickAsync();
        await Expect(p).ToHaveURLAsync(new Regex("/parola$"));
        await p.GetByLabel("Parola provizorie").FillAsync(provizorie);
        await p.GetByLabel("Parola nouă", new() { Exact = true }).FillAsync(Mediu.ParolaTest);
        await p.GetByLabel("Parola nouă, încă o dată").FillAsync(Mediu.ParolaTest);
        await p.GetByRole(AriaRole.Button, new() { Name = "Schimbă parola" }).ClickAsync();
        await Expect(p).ToHaveURLAsync(new Regex("/$"));
        await Expect(p.GetByText("Spitalul Municipal de Test").First).ToBeVisibleAsync();

        // ---- 3. Nomenclatoarele proprii ale spitalului.
        await Adauga(p, "functii", "Adaugă o funcție", "Adaugă funcția", "Asistent medical", async () =>
            await p.GetByLabel("Denumirea", new() { Exact = true }).FillAsync("Asistent medical"));
        await Adauga(p, "locuri-munca", "Adaugă un loc de muncă", "Adaugă locul de muncă", "Secția Chirurgie", async () =>
            await p.GetByLabel("Denumirea", new() { Exact = true }).FillAsync("Secția Chirurgie"));
        await Adauga(p, "banci", "Adaugă o bancă", "Adaugă banca", "Banca de test", async () =>
        {
            await p.GetByLabel("Numele băncii").FillAsync("Banca de test");
            await p.GetByLabel("Salariile se plătesc pe card la această bancă").CheckAsync();
        });
        await Adauga(p, "sporuri", "Adaugă un spor", "Adaugă sporul", "Spor pentru condiții deosebit de periculoase", async () =>
        {
            await p.GetByLabel("Denumirea", new() { Exact = true }).FillAsync("Spor pentru condiții deosebit de periculoase");
            await p.GetByLabel("Denumirea scurtă").FillAsync("Spor cond.");
            await p.GetByLabel("Se calculează ca").SelectOptionAsync("ProcentDinSalariu");
            await p.GetByLabel("Procentul (%)").FillAsync("15");
        });
        await Adauga(p, "sindicate", "Adaugă un sindicat", "Adaugă sindicatul", "Sindicatul de test", async () =>
        {
            await p.GetByLabel("Denumirea", new() { Exact = true }).FillAsync("Sindicatul de test");
            await p.GetByLabel("Cotizația lunară").SelectOptionAsync("baza");
            await p.GetByLabel("Procentul (%)").FillAsync("1");
        });
        await Adauga(p, "tipuri-retinere", "Adaugă un tip de reținere", "Adaugă tipul", "Rată CAR", async () =>
            await p.GetByLabel("Denumirea", new() { Exact = true }).FillAsync("Rată CAR"));

        // ---- 4. Prima lună de lucru.
        await p.GotoAsync("/luna");
        // Luna se alege în română (lista lunilor și anul), oricare ar fi limba browserului.
        await p.GetByLabel("Luna", new() { Exact = true }).SelectOptionAsync(new SelectOptionValue { Label = "septembrie" });
        await p.GetByLabel("Anul").FillAsync("2026");
        await p.GetByRole(AriaRole.Button, new() { Name = "Pornește luna" }).ClickAsync();
        // Prima lună nu se mai schimbă după pornire, deci programul întreabă întâi (auditul, U8).
        await p.GetByRole(AriaRole.Button, new() { Name = "Pornesc septembrie 2026" }).ClickAsync();
        await Expect(p.GetByRole(AriaRole.Heading, new() { Name = "septembrie 2026" })).ToBeVisibleAsync();

        // Casa de sănătate a spitalului (pentru D112): fără ea, declarația are greșeli și luna nu se închide.
        await p.GotoAsync("/setari");
        await p.GetByRole(AriaRole.Navigation, new() { Name = "Grupele de setări" })
            .GetByRole(AriaRole.Button, new() { Name = "Datele spitalului pentru declarații" }).ClickAsync();
        await p.GetByRole(AriaRole.Button, new() { Name = "Modifică: Casa de sănătate a spitalului" }).ClickAsync();
        var formCasa = p.GetByRole(AriaRole.Form, new() { Name = "Modifică: Casa de sănătate a spitalului" });
        await formCasa.GetByLabel("Casa de sănătate").SelectOptionAsync(new SelectOptionValue { Label = "CAS Iași" });
        await formCasa.GetByRole(AriaRole.Button, new() { Name = "Salvează" }).ClickAsync();
        await Expect(formCasa).ToHaveCountAsync(0);
        await Expect(p.GetByText("CAS Iași")).ToBeVisibleAsync();

        // ---- 5. Angajările, pas cu pas (aceiași 4 oameni ca în testul prin API).
        long a = await Angajeaza(p, "1780312400213", "POPESCU", "6000", card: true);
        long b = await Angajeaza(p, "2850519400221", "IONESCU", "4325", card: false, copil: ("IONESCU", "Copil", "5150904400236"));
        long cc = await Angajeaza(p, "1821107400247", "GEORGESCU", "5280", card: true, sindicat: "Sindicatul de test",
            spor: "Spor pentru condiții deosebit de periculoase");
        long d = await Angajeaza(p, "2900707400258", "DUMITRESCU", "4800", card: true);

        // ---- 6. Datele lunii, în luna de lucru, la fiecare angajat.
        await InLuna(p, a, "prime", "Adaugă o primă", "Adaugă prima", "25.09.2026", async () =>
        {
            await p.GetByLabel("Tipul primei").SelectOptionAsync(new SelectOptionValue { Label = "Primă (sumă brută)" });
            await p.GetByLabel("Suma (lei)").FillAsync("500");
            await p.GetByLabel("Data", new() { Exact = true }).FillAsync("25.09.2026");
        });
        await InLuna(p, cc, "concedii", "Adaugă un concediu", "Adaugă concediul", "14.09.2026", async () =>
        {
            await p.GetByLabel("Tipul concediului").SelectOptionAsync(new SelectOptionValue { Label = "Concediu de odihnă" });
            await p.GetByLabel("De la").FillAsync("14.09.2026");
            await p.GetByLabel("Până la (inclusiv)").FillAsync("16.9.26");
        });
        await InLuna(p, cc, "garzi", "Adaugă o gardă", "Adaugă garda", "10.09.2026", async () =>
        {
            await p.GetByLabel("Ziua").FillAsync("2026-09-10");
            await p.GetByLabel("Tipul gărzii").SelectOptionAsync(new SelectOptionValue { Label = "Gardă în zi lucrătoare" });
            await p.GetByLabel("Ore", new() { Exact = true }).FillAsync("16");
        });
        await InLuna(p, cc, "retineri", "Adaugă o reținere", "Adaugă reținerea", "Rată CAR", async () =>
        {
            await p.GetByLabel("Tipul reținerii").SelectOptionAsync(new SelectOptionValue { Label = "Rată CAR" });
            await p.GetByLabel("Suma lunară (lei)").FillAsync("200");
        });
        // Alte sume ale lunii (premii, diferențe ...): o sumă scrisă se vede în eticheta secțiunii; apoi se golește la loc,
        // ca sumele așteptate ale testului să rămână cele de mai jos.
        await p.GotoAsync($"/luna?marca={a}&sectiune=sume");
        await p.GetByLabel("Premii (lei)").FillAsync("300");
        await p.GetByRole(AriaRole.Button, new() { Name = "Salvează sumele lunii" }).ClickAsync();
        await Expect(p.GetByRole(AriaRole.Tab, new() { Name = "Alte sume (1)" })).ToBeVisibleAsync();
        await p.GetByLabel("Premii (lei)").FillAsync("");
        await p.GetByRole(AriaRole.Button, new() { Name = "Salvează sumele lunii" }).ClickAsync();
        await Expect(p.GetByRole(AriaRole.Tab, new() { Name = "Alte sume", Exact = true })).ToBeVisibleAsync();
        await InLuna(p, d, "medicale", "Adaugă un certificat medical", "Adaugă certificatul", "21.09.2026", async () =>
        {
            await p.GetByLabel("Codul de indemnizație").SelectOptionAsync(new SelectOptionValue { Label = "01 – Boală obișnuită" });
            await p.GetByLabel("Seria").FillAsync("CCMAB");
            await p.GetByLabel("Numărul").FillAsync("5001");
            await p.GetByLabel("De la").FillAsync("2026-09-21");
            await p.GetByLabel("Până la (inclusiv)").FillAsync("2026-09-25");
            await p.GetByLabel("Codul de diagnostic").FillAsync("J06");
            await p.GetByLabel("Cine l-a eliberat").SelectOptionAsync(new SelectOptionValue { Label = "Medicul de familie" });
            await p.GetByLabel("Scriu baza de calcul de mână (din adeverință)").CheckAsync();
            await p.GetByLabel("Baza de calcul (lei)").FillAsync("28.800");
            await p.GetByLabel("Zilele bazei de calcul").FillAsync("126");
            // Calculul indemnizației se vede înainte de salvare: 28800 / 126 = 228,57 pe zi, 55% = 125,71.
            var calcul = p.GetByRole(AriaRole.Complementary, new() { Name = "Calculul indemnizației" });
            await Expect(calcul).ToContainTextAsync("228,57 lei");
            await Expect(calcul).ToContainTextAsync("125,71 lei");
        });

        // ---- 7. Verificarea dinainte de calcul: singura observație e plata în numerar a lui B.
        await p.GotoAsync("/calcul");
        await Expect(p.GetByText("4 angajați de calculat. Toți se pot calcula; mai jos sunt câteva lucruri de verificat.")).ToBeVisibleAsync();
        var probleme = p.GetByRole(AriaRole.Row).Filter(new() { HasText = "Nu are cont bancar" });
        await Expect(probleme).ToHaveCountAsync(1);
        await Expect(probleme.GetByRole(AriaRole.Cell).First).ToHaveTextAsync(b.ToString(Ro));

        // ---- 8. Calculul lunii și statul de plată (sumele socotite de mână în SpitalGolTeste).
        await p.GetByRole(AriaRole.Button, new() { Name = "Calculează luna", Exact = true }).ClickAsync();
        await Expect(p.GetByText("Luna a fost calculată pe")).ToBeVisibleAsync();
        await Expect(p.Locator("dl")).ToContainTextAsync("Venit brut, total" + Lei(6847 + 4672 + 6744 + 4480) + " lei");
        await Expect(p.Locator("dl")).ToContainTextAsync("De plată, total" + Lei(4005 + 2919 + 3698 + 2699) + " lei");
        await p.GetByRole(AriaRole.Link, new() { Name = "Vezi statul de plată" }).ClickAsync();
        await Expect(p.GetByRole(AriaRole.Cell, new() { Name = "Secția Chirurgie", Exact = true })).ToBeVisibleAsync();
        var stat = await CitesteStat(p);
        Verifica(stat[a], salariuBaza: 6000, sporuri: 0, garzi: 0, concediu: 0, cm: 0, prime: 500, alte: 347, brut: 6847,
            cas: 1712, cass: 685, deducere: 0, impozit: 410, retineri: 35, dePlata: 4005, card: 4005);
        Verifica(stat[b], salariuBaza: 4325, sporuri: 0, garzi: 0, concediu: 0, cm: 0, prime: 0, alte: 347, brut: 4672,
            cas: 1118, cass: 447, deducere: 1029, impozit: 153, retineri: 35, dePlata: 2919, card: 0);
        Verifica(stat[cc], salariuBaza: 4560, sporuri: 684, garzi: 480, concediu: 720, cm: 0, prime: 0, alte: 300, brut: 6744,
            cas: 1686, cass: 674, deducere: 0, impozit: 403, retineri: 283, dePlata: 3698, card: 3698);
        Verifica(stat[d], salariuBaza: 3709, sporuri: 0, garzi: 0, concediu: 0, cm: 503, prime: 0, alte: 268, brut: 4480,
            cas: 1120, cass: 448, deducere: 778, impozit: 186, retineri: 27, dePlata: 2699, card: 2699);
        var total = stat[-1];
        Assert.Equal((Lei(6847 + 4672 + 6744 + 4480), Lei(4005 + 2919 + 3698 + 2699), Lei(2919)),
            (total["Venit brut"], total["De plată"], total["Rest de plată"]));

        // ---- 8a. Statul tipărit, în Excel și fluturașii se descarcă din ecranul statului.
        foreach (var (buton, fisier) in new[] { ("Statul în PDF", "Stat_plata_2026_09.pdf"), ("Statul în Excel", "Stat_plata_2026_09.xlsx"),
            ("Fluturașii", "Fluturasi_2026_09.pdf") })
        {
            var document = await p.RunAndWaitForDownloadAsync(() => p.GetByRole(AriaRole.Button, new() { Name = buton }).ClickAsync());
            Assert.Equal(fisier, document.SuggestedFilename);
        }

        // ---- 8a'. Recapitulația lunii, din meniu: aceleași totaluri ca statul (SpitalGolTeste), apoi PDF-ul.
        await p.GetByRole(AriaRole.Link, new() { Name = "Recapitulație" }).ClickAsync();
        var recapitulatie = p.GetByRole(AriaRole.Table, new() { Name = "Recapitulația salariilor" });
        await Expect(recapitulatie.GetByRole(AriaRole.Row, new() { Name = "TOTAL VENIT BRUT" })).ToContainTextAsync(Lei(22743));
        await Expect(recapitulatie.GetByRole(AriaRole.Row, new() { Name = "TOTAL DE PLATĂ" })).ToContainTextAsync(Lei(13321));
        await Expect(recapitulatie.GetByRole(AriaRole.Row, new() { Name = "Contribuția asiguratorie pentru muncă" })).ToContainTextAsync("507");
        var recapPdf = await p.RunAndWaitForDownloadAsync(() => p.GetByRole(AriaRole.Button, new() { Name = "Recapitulația în PDF" }).ClickAsync());
        Assert.Equal("Recapitulatie_2026_09.pdf", recapPdf.SuggestedFilename);

        // ---- 8a'''. Listele lunare, din meniu: centralizatorul reținerilor (380 lei, ca reținerile din recapitulație), apoi cel
        // al sporurilor, doar cu totalurile, și PDF-ul lui.
        await p.GetByRole(AriaRole.Link, new() { Name = "Liste lunare" }).ClickAsync();
        var listaRetineri = p.GetByRole(AriaRole.Table, new() { Name = "Centralizatorul reținerilor" });
        await Expect(listaRetineri.GetByRole(AriaRole.Row, new() { Name = "Rată CAR", Exact = true })).ToBeVisibleAsync();
        await Expect(listaRetineri.GetByRole(AriaRole.Row, new() { Name = "TOTAL GENERAL" })).ToContainTextAsync("380");
        await p.GetByLabel("Lista", new() { Exact = true }).SelectOptionAsync(new SelectOptionValue { Label = "Centralizatorul sporurilor" });
        await p.GetByLabel("Forma").SelectOptionAsync(new SelectOptionValue { Label = "Doar totalurile pe feluri" });
        var listaSporuri = p.GetByRole(AriaRole.Table, new() { Name = "Centralizatorul sporurilor (centralizat)" });
        await Expect(listaSporuri.GetByRole(AriaRole.Row, new() { Name = "Spor pentru condiții deosebit de periculoase 1 684" })).ToBeVisibleAsync();
        var sporuriPdf = await p.RunAndWaitForDownloadAsync(() => p.GetByRole(AriaRole.Button, new() { Name = "Lista în PDF" }).ClickAsync());
        Assert.Equal("Sporuri_centralizat_2026_09.pdf", sporuriPdf.SuggestedFilename);
        if (Environment.GetEnvironmentVariable("CAPTURI_DIR") is { Length: > 0 } dosarListe)
        {
            await p.GetByLabel("Lista", new() { Exact = true }).SelectOptionAsync(new SelectOptionValue { Label = "Centralizatorul reținerilor" });
            await p.GetByLabel("Forma").SelectOptionAsync(new SelectOptionValue { Label = "Cu angajații fiecăruia" });
            await Expect(listaRetineri.GetByRole(AriaRole.Row, new() { Name = "TOTAL GENERAL" })).ToContainTextAsync("380");
            await p.ScreenshotAsync(new() { Path = Path.Combine(dosarListe, "19-liste-retineri-1366.png") });
        }

        // ---- 8a''. Nota contabilă, din meniu: rândurile din șablon, CAM-ul pe contul lui; contabilul mută rândul CAM mai sus,
        // apoi descarcă nota în Excel.
        await p.GetByRole(AriaRole.Link, new() { Name = "Notă contabilă" }).ClickAsync();
        var nota = p.GetByRole(AriaRole.Table, new() { Name = "Nota contabilă" });
        await Expect(nota.GetByRole(AriaRole.Row, new() { Name = "Personal – salarii de bază" })).ToContainTextAsync(Lei(18594));
        await Expect(nota.GetByRole(AriaRole.Row, new() { Name = "Angajator – contribuția asiguratorie pentru muncă" })).ToContainTextAsync("431.06.00");
        await Expect(p.GetByText("Nota nu cuprinde corect toate sumele lunii")).ToHaveCountAsync(0);
        await p.GetByRole(AriaRole.Tab, new() { Name = "Rândurile notei" }).ClickAsync();
        var sus = p.GetByRole(AriaRole.Button, new() { Name = "Mută mai sus: Angajator – contribuția asiguratorie pentru muncă" });
        await sus.ClickAsync();
        await Expect(sus).ToBeEnabledAsync();
        await p.GetByRole(AriaRole.Tab, new() { Name = "Nota lunii" }).ClickAsync();
        // CAM-ul era ultimul rând cu sume (după reținerile terților); acum e înaintea lor (ultimul rând e totalul).
        await Expect(nota.GetByRole(AriaRole.Row).Nth(-2)).ToContainTextAsync("Personal – rețineri datorate terților");
        await Expect(nota.GetByRole(AriaRole.Row).Nth(-3)).ToContainTextAsync("Angajator – contribuția asiguratorie pentru muncă");
        var notaExcel = await p.RunAndWaitForDownloadAsync(() => p.GetByRole(AriaRole.Button, new() { Name = "În Excel" }).ClickAsync());
        Assert.Equal("Nota_contabila_2026_09.xlsx", notaExcel.SuggestedFilename);

        // ---- 9. Închiderea lui septembrie (plata în numerar a lui B nu o oprește).
        await p.GotoAsync("/inchidere");
        await p.GetByRole(AriaRole.Button, new() { Name = "Închide luna septembrie 2026" }).ClickAsync();
        await p.GetByRole(AriaRole.Alertdialog).GetByRole(AriaRole.Button, new() { Name = "Închide luna" }).ClickAsync();
        await Expect(p.GetByText("Luna septembrie 2026 a fost închisă.").First).ToBeVisibleAsync();

        // ---- 9b. Declarația D112 pe septembrie: lipsesc codul CAEN și cine semnează. Se completează în Setări (de la
        // trimiterea din lista de greșeli), apoi fișierul se descarcă (aceleași sume de plată ca în SpitalGolTeste).
        await p.GetByRole(AriaRole.Link, new() { Name = "Declarația D112" }).ClickAsync();
        await Expect(p.GetByText("Codul CAEN lipsește (caen)", new() { Exact = false })).ToBeVisibleAsync();
        await Expect(p.GetByRole(AriaRole.Button, new() { Name = "Descarcă fișierul D112" })).ToBeDisabledAsync();
        await p.GetByRole(AriaRole.Main).GetByRole(AriaRole.Link, new() { Name = "Setări", Exact = true }).First.ClickAsync();
        await SeteazaText(p, "Codul CAEN", "Codul CAEN", "8610");
        await SeteazaText(p, "Numele celui care semnează declarațiile", null, "Popa");
        await SeteazaText(p, "Prenumele celui care semnează declarațiile", null, "Maria");
        await SeteazaText(p, "Funcția celui care semnează declarațiile", null, "Director financiar-contabil");
        await p.GetByRole(AriaRole.Link, new() { Name = "Declarația D112" }).ClickAsync();
        await Expect(p.GetByText("Declarația e completă și a trecut verificările ANAF.")).ToBeVisibleAsync();
        await Expect(p.GetByRole(AriaRole.Row, new() { Name = "Total de plată" })).ToContainTextAsync(Lei(1279 + 5636 + 2254 + 507) + " lei");
        var descarcare = await p.RunAndWaitForDownloadAsync(() =>
            p.GetByRole(AriaRole.Link, new() { Name = "Descarcă fișierul D112" }).ClickAsync());
        Assert.Equal("D112_23456783_2026_09.xml", descarcare.SuggestedFilename);
        var xml = System.Xml.Linq.XDocument.Load(await descarcare.PathAsync());
        Assert.Equal(4, xml.Descendants().Count(e => e.Name.LocalName == "asigurat"));

        // D112 rectificativă: numărul certificatului medical al lui D era greșit. Se corectează pe același ecran (luna e
        // închisă, banii nu se schimbă), iar ecranul arată ce se schimbă față de declarația descărcată.
        await p.ReloadAsync();
        await Expect(p.GetByLabel("Declarația", new() { Exact = true })).ToHaveValueAsync("r");
        await Expect(p.GetByRole(AriaRole.Table, new() { Name = "Declarațiile descărcate" })).ToContainTextAsync("Inițială");
        await Expect(p.GetByText("Nimic nu s-a schimbat față de declarația descărcată atunci.")).ToBeVisibleAsync();
        await p.GetByRole(AriaRole.Button, new() { Name = "Corectează certificatul CCMAB 5001" }).ClickAsync();
        var corectare = p.GetByRole(AriaRole.Form, new() { Name = "Corectarea certificatului CCMAB 5001" });
        await corectare.GetByLabel("Numărul").FillAsync("5002");
        await corectare.GetByRole(AriaRole.Button, new() { Name = "Salvează" }).ClickAsync();
        await Expect(p.GetByText("Certificatul a fost corectat.")).ToBeVisibleAsync();
        await Expect(p.GetByRole(AriaRole.Table, new() { Name = "Persoanele cu date schimbate" })).ToContainTextAsync("Date schimbate");
        var rectificativa = await p.RunAndWaitForDownloadAsync(() =>
            p.GetByRole(AriaRole.Link, new() { Name = "Descarcă rectificativa D112" }).ClickAsync());
        Assert.Equal("D112_23456783_2026_09_rectificativa.xml", rectificativa.SuggestedFilename);
        var xmlRect = System.Xml.Linq.XDocument.Load(await rectificativa.PathAsync());
        Assert.Equal("1", (string?)xmlRect.Root!.Attribute("d_rec"));
        Assert.Equal("5002", (string?)xmlRect.Descendants().Single(e => e.Name.LocalName == "asiguratD").Attribute("D_2"));

        // D100: cu 4 angajați spitalul e sub pragul de 50, deci nu datorează vărsământul pentru persoanele cu handicap.
        await p.GetByRole(AriaRole.Link, new() { Name = "Declarația D100" }).ClickAsync();
        await Expect(p.GetByText("nu e nimic de declarat în D100", new() { Exact = false })).ToBeVisibleAsync();
        await Expect(p.GetByText("Spitalul are sub 50 de angajați", new() { Exact = false })).ToBeVisibleAsync();

        // ---- 9c. Plata pe card pe septembrie: A, C și D la „Banca de test” (B e plătit în numerar), lista Excel.
        await p.GetByRole(AriaRole.Link, new() { Name = "Plata pe card" }).ClickAsync();
        var randBanca = p.GetByRole(AriaRole.Row, new() { Name = "Banca de test" });
        await Expect(randBanca).ToContainTextAsync("3" + Lei(4005 + 3698 + 2699));
        var lista = await p.RunAndWaitForDownloadAsync(() =>
            p.GetByRole(AriaRole.Button, new() { Name = "Descarcă lista Excel pentru Banca de test" }).ClickAsync());
        Assert.Equal("Salarii_Banca_de_test_2026_09.xlsx", lista.SuggestedFilename);
        await using (var flux = File.OpenRead(await lista.PathAsync()))
        using (var wb = new ClosedXML.Excel.XLWorkbook(flux))
        {
            var ws = wb.Worksheet(1);
            Assert.Equal(["DUMITRESCU", "GEORGESCU", "POPESCU"], Enumerable.Range(6, 3).Select(r => ws.Cell(r, 2).GetString()));
            Assert.Equal(4005 + 3698 + 2699, ws.Cell(9, 5).GetValue<decimal>());
        }

        // ---- 10. Octombrie, fără date noi: prima lui A a fost doar în septembrie; sporul, sindicatul și rata CAR ale
        // lui C continuă; D nu mai are concediu medical.
        await p.GotoAsync("/calcul");
        // Luna apare și în bara de sus; aici contează cea din pagina calculului.
        await Expect(p.GetByRole(AriaRole.Main).GetByText("octombrie 2026", new() { Exact = true })).ToBeVisibleAsync();
        // Verificarea lunii poate dura mai mult pe un calculator încă ocupat (prima rulare după construirea interfeței).
        await Expect(p.GetByText("4 angajați de calculat.", new() { Exact = false })).ToBeVisibleAsync(new() { Timeout = 60_000 });
        await p.GetByRole(AriaRole.Button, new() { Name = "Calculează luna", Exact = true }).ClickAsync();
        await Expect(p.GetByText("Luna a fost calculată pe")).ToBeVisibleAsync(new() { Timeout = 60_000 });
        await p.GetByRole(AriaRole.Link, new() { Name = "Vezi statul de plată" }).ClickAsync();
        await Expect(p).ToHaveURLAsync(new Regex("/stat-de-plata"));
        await Expect(p.GetByRole(AriaRole.Cell, new() { Name = "Secția Chirurgie", Exact = true })).ToBeVisibleAsync();
        var oct = await CitesteStat(p);
        Verifica(oct[a], salariuBaza: 6000, sporuri: 0, garzi: 0, concediu: 0, cm: 0, prime: 0, alte: 347, brut: 6347,
            cas: 1587, cass: 635, deducere: 0, impozit: 378, retineri: 35, dePlata: 3712, card: 3712);
        Verifica(oct[b], salariuBaza: 4325, sporuri: 0, garzi: 0, concediu: 0, cm: 0, prime: 0, alte: 347, brut: 4672,
            cas: 1118, cass: 447, deducere: 1029, impozit: 153, retineri: 35, dePlata: 2919, card: 0);
        Verifica(oct[cc], salariuBaza: 5280, sporuri: 792, garzi: 0, concediu: 0, cm: 0, prime: 0, alte: 347, brut: 6419,
            cas: 1605, cass: 642, deducere: 0, impozit: 377, retineri: 288, dePlata: 3507, card: 3507);
        Verifica(oct[d], salariuBaza: 4800, sporuri: 0, garzi: 0, concediu: 0, cm: 0, prime: 0, alte: 347, brut: 5147,
            cas: 1287, cass: 515, deducere: 497, impozit: 250, retineri: 35, dePlata: 3060, card: 3060);

        // Statul lui septembrie a rămas cum era.
        await p.GotoAsync("/stat-de-plata?luna=2026-09");
        await Expect(p.GetByRole(AriaRole.Cell, new() { Name = "Secția Chirurgie", Exact = true })).ToBeVisibleAsync();
        var sep = (await CitesteStat(p))[-1];
        Assert.Equal((Lei(6847 + 4672 + 6744 + 4480), Lei(4005 + 2919 + 3698 + 2699)), (sep["Venit brut"], sep["De plată"]));

        await PontajDeLaTastatura(p, a, d);
        await ZileLibereJurnalSiFluturas(p, a);
        await Indexare(p);
        await VerificareaIncadrarii(p);
        await Capturi(p, a);
    }

    /// <summary>
    /// ---- 13. Indexarea salariilor cu 5% din noiembrie (după luna calculată): lista arată salariul nou, unul se scoate,
    /// ceilalți trei se indexează; cu ei și salariile funcției „Asistent medical” (4.571 → 4.800 la bază, 4.800 → 5.040 la
    /// gradația 1), puse înainte la Nomenclatoare.
    /// </summary>
    private static async Task Indexare(IPage p)
    {
        await p.GotoAsync("/nomenclatoare?lista=functii");
        await p.GetByRole(AriaRole.Row).Filter(new() { HasText = "Asistent medical" })
            .GetByRole(AriaRole.Button, new() { Name = "Modifică" }).ClickAsync();
        await p.GetByLabel("Bază").FillAsync("4.571");
        await p.GetByLabel("Gradația 1").FillAsync("4.800");
        await p.GetByRole(AriaRole.Button, new() { Name = "Salvează funcția" }).ClickAsync();
        await Expect(p.GetByRole(AriaRole.Row).Filter(new() { HasText = "Asistent medical" })).ToContainTextAsync("4.571 – 4.800 lei");

        await p.GotoAsync("/angajati");
        await p.GetByRole(AriaRole.Link, new() { Name = "Indexare salarii" }).ClickAsync();
        await p.GetByLabel("De la data").FillAsync("01.11.2026");
        await p.GetByLabel("Creșterea (%)").FillAsync("5");
        await p.GetByRole(AriaRole.Checkbox, new() { Name = "Indexează și salariile funcțiilor" }).CheckAsync();
        await p.GetByRole(AriaRole.Button, new() { Name = "Arată cine se indexează" }).ClickAsync();
        await Expect(p.GetByRole(AriaRole.Row).Filter(new() { HasText = "Asistent medical" }).Last).ToContainTextAsync("Bază 4.800, Gradația 1 5.040");
        var popescu = p.GetByRole(AriaRole.Row).Filter(new() { HasText = "POPESCU" });
        await Expect(popescu).ToContainTextAsync("6.300");
        await p.GetByRole(AriaRole.Checkbox, new() { Name = "Indexează IONESCU Test" }).UncheckAsync();
        if (Environment.GetEnvironmentVariable("CAPTURI_DIR") is { Length: > 0 } dosar)
        {
            await p.ScreenshotAsync(new() { Path = Path.Combine(dosar, "17-indexare-lista-1366.png") });
        }
        await p.GetByRole(AriaRole.Button, new() { Name = "Indexează 3 salarii și salariile unei funcții" }).ClickAsync();
        await p.GetByRole(AriaRole.Button, new() { Name = "Indexează", Exact = true }).ClickAsync();
        await Expect(p.GetByText("3 salarii au fost indexate de la 01.11.2026.")).ToBeVisibleAsync();
        await Expect(p.GetByText("Salariile unei funcții au fost indexate")).ToBeVisibleAsync();
    }

    /// <summary>
    /// ---- 14. Verificarea încadrării, cu salariile funcției indexate la pasul 13: DUMITRESCU (5.040) are exact salariul
    /// gradației 1, IONESCU (4.325, neindexat) are mai puțin și e bifat, POPESCU și GEORGESCU au mai mult.
    /// </summary>
    private static async Task VerificareaIncadrarii(IPage p)
    {
        await p.GotoAsync("/nomenclatoare?lista=functii");
        await Expect(p.GetByRole(AriaRole.Row).Filter(new() { HasText = "Asistent medical" })).ToContainTextAsync("4.800 – 5.040 lei");

        await p.GotoAsync("/angajati");
        await p.GetByRole(AriaRole.Link, new() { Name = "Verificarea încadrării" }).ClickAsync();
        await p.GetByLabel("La data").FillAsync("01.11.2026");
        await p.GetByRole(AriaRole.Button, new() { Name = "Verifică încadrarea" }).ClickAsync();
        await Expect(p.GetByText("Din 4 angajați: 1 cu salariul funcției, 1 cu salariul mai mic, 2 cu salariul mai mare, 0 care nu se pot verifica."))
            .ToBeVisibleAsync();
        await Expect(p.GetByRole(AriaRole.Row).Filter(new() { HasText = "IONESCU" })).ToContainTextAsync("+715");
        await Expect(p.GetByRole(AriaRole.Checkbox, new() { Name = "Salariul funcției pentru IONESCU Test" })).ToBeCheckedAsync();
        await Expect(p.GetByRole(AriaRole.Checkbox, new() { Name = "Salariul funcției pentru POPESCU Test" })).Not.ToBeCheckedAsync();
        if (Environment.GetEnvironmentVariable("CAPTURI_DIR") is { Length: > 0 } dosar)
        {
            await p.ScreenshotAsync(new() { Path = Path.Combine(dosar, "18-incadrare-lista-1366.png") });
        }
        await p.GetByRole(AriaRole.Button, new() { Name = "Pune salariul funcției la un angajat" }).ClickAsync();
        await p.GetByRole(AriaRole.Button, new() { Name = "Pune salariul funcției", Exact = true }).ClickAsync();
        await Expect(p.GetByText("Un angajat are salariul funcției de la 01.11.2026.")).ToBeVisibleAsync();
    }

    /// <summary>
    /// ---- 12. O zi liberă dată de Guvern (joi, 15 octombrie) și luată înapoi; jurnalul arată cine a schimbat-o; fluturașul
    /// din fișa angajatului, pe lunile calculate.
    /// </summary>
    private static async Task ZileLibereJurnalSiFluturas(IPage p, long a)
    {
        await p.GotoAsync("/zile-libere?an=2026");
        var octombrie = p.GetByRole(AriaRole.Region, new() { Name = "Octombrie 2026" });
        await Expect(octombrie).ToContainTextAsync("22 zile lucrătoare");
        await p.GetByRole(AriaRole.Button, new() { Name = "joi 15.10.2026, zi lucrătoare" }).ClickAsync();
        await p.GetByRole(AriaRole.Button, new() { Name = "Fă ziua liberă" }).ClickAsync();
        await Expect(p.GetByText("15.10.2026 e acum zi liberă.")).ToBeVisibleAsync();
        await Expect(octombrie).ToContainTextAsync("21 zile lucrătoare");
        // Sărbătorile legale au numele lor; lunile închise (septembrie) nu se mai schimbă.
        await Expect(p.GetByRole(AriaRole.Button, new() { Name = "marți 01.12.2026, zi liberă, Ziua Națională" })).ToBeVisibleAsync();
        await Expect(p.GetByRole(AriaRole.Button, new() { Name = "luni 14.09.2026, zi lucrătoare" })).ToBeDisabledAsync();
        await p.GetByRole(AriaRole.Button, new() { Name = "joi 15.10.2026, zi liberă, schimbată de spital" }).ClickAsync();
        await p.GetByRole(AriaRole.Button, new() { Name = "Fă ziua lucrătoare" }).ClickAsync();
        await Expect(octombrie).ToContainTextAsync("22 zile lucrătoare");

        await p.GotoAsync("/jurnal?ce=Zile%20libere");
        var randuri = p.GetByRole(AriaRole.Row).Filter(new() { HasText = "Zile libere" });
        await Expect(randuri).ToHaveCountAsync(2);
        await Expect(randuri.First).ToContainTextAsync("salarizare@");
        await Expect(randuri.First).ToContainTextAsync("ziua 15.10.2026");
        await Expect(randuri.First).ToContainTextAsync("Zi lucrătoare");

        await p.GotoAsync($"/angajati/{a}?sectiune=fluturasi");
        await Expect(p.GetByLabel("Luna")).ToHaveValueAsync("2026-10-01");
        await Expect(p.GetByRole(AriaRole.Region, new() { Name = "Fluturașul din octombrie 2026" })).ToContainTextAsync("De plată");
        await p.GetByLabel("Luna").SelectOptionAsync(new SelectOptionValue { Label = "septembrie 2026" });
        await Expect(p.GetByRole(AriaRole.Region, new() { Name = "Fluturașul din septembrie 2026" })).ToContainTextAsync("Venit brut");
        await p.GetByRole(AriaRole.Link, new() { Name = "Istoricul modificărilor" }).ClickAsync();
        await Expect(p.GetByLabel("Marca")).ToHaveValueAsync(a.ToString(System.Globalization.CultureInfo.InvariantCulture));
        await Expect(p.GetByRole(AriaRole.Row).Filter(new() { HasText = "Date personale" }).First).ToBeVisibleAsync();
    }

    /// <summary>
    /// ---- 11. Pontajul tuturor, doar de la tastatură, ca în Excel: orele de noapte ale lui A, Enter coboară la B pe aceeași
    /// coloană, săgeata dreapta trece la orele suplimentare, Ctrl+S salvează. Orele se văd apoi și în luna angajatului.
    /// </summary>
    private static async Task PontajDeLaTastatura(IPage p, long a, long d)
    {
        await p.GotoAsync("/luna?vedere=pontaj");
        var noapteA = p.GetByRole(AriaRole.Textbox, new() { Name = "Ore de noapte, POPESCU Test" });
        await noapteA.ClickAsync();
        await p.Keyboard.TypeAsync("12");
        await p.Keyboard.PressAsync("Enter");
        await Expect(p.GetByRole(AriaRole.Textbox, new() { Name = "Ore de noapte, IONESCU Test" })).ToBeFocusedAsync();
        await p.Keyboard.PressAsync("ArrowRight");
        await Expect(p.GetByRole(AriaRole.Textbox, new() { Name = "Ore suplimentare plătite cu 150%, IONESCU Test" })).ToBeFocusedAsync();
        await p.Keyboard.TypeAsync("4,5");
        await Expect(p.GetByText("2 rânduri modificate.")).ToBeVisibleAsync();
        await p.Keyboard.PressAsync("Control+s");
        await Expect(p.GetByText("Pontajul a fost salvat.")).ToBeVisibleAsync();
        await Expect(p.GetByText("Nimic de salvat.")).ToBeVisibleAsync();
        await Expect(p.GetByRole(AriaRole.Row, new() { Name = "Total" })).ToContainTextAsync("12");

        await p.GotoAsync($"/luna?marca={a}&sectiune=pontaj");
        await Expect(p.GetByLabel("Ore de noapte")).ToHaveValueAsync("12");
        await p.GotoAsync($"/luna?marca={d}&sectiune=pontaj");
        await Expect(p.GetByLabel("Ore de noapte")).ToHaveValueAsync("");
    }

    /// <summary>
    /// Pozele ecranelor principale, cu datele inventate ale testului, la 1366×768 (ecranul cel mai des întâlnit în spitale)
    /// și la 1920×1080. Se fac doar dacă e dat dosarul în variabila CAPTURI_DIR (ex. la sfârșitul unei etape de interfață).
    /// </summary>
    private static async Task Capturi(IPage p, long marca)
    {
        string? dosar = Environment.GetEnvironmentVariable("CAPTURI_DIR");
        if (string.IsNullOrWhiteSpace(dosar))
        {
            return;
        }
        Directory.CreateDirectory(dosar);
        (string Nume, string Adresa)[] ecrane =
        [
            ("01-start", "/"), ("02-angajati", "/angajati"), ("03-fisa", $"/angajati/{marca}"),
            ("04-pontaj", $"/luna?marca={marca}&sectiune=pontaj"), ("04c-alte-sume", $"/luna?marca={marca}&sectiune=sume"), ("04b-pontaj-tuturor", "/luna?vedere=pontaj"), ("05-calcul", "/calcul"),
            ("06-stat", "/stat-de-plata?luna=2026-10"), ("07-recapitulatie", "/recapitulatie"),
            ("08-nota-contabila", "/nota-contabila"), ("09-plata-card", "/plata-card"), ("10-inchidere", "/inchidere"),
            ("11-d112", "/declaratii/d112?luna=2026-09"), ("11b-d100", "/declaratii/d100"), ("12-nomenclatoare", "/nomenclatoare"), ("13-setari", "/setari"),
            ("14-zile-libere", "/zile-libere?an=2026"), ("15-jurnal", "/jurnal"), ("16-fluturas", $"/angajati/{marca}?sectiune=fluturasi"),
            ("17-indexare", "/angajati/indexare"),
            ("18-incadrare", "/angajati/incadrare"),
            ("19-liste", "/liste?lista=sporuri"),
            ("19b-liste-personal", "/liste?lista=personal"), ("19c-liste-concedii-medicale", "/liste?lista=concedii-medicale&luna=2026-09"),
            ("19d-liste-concedii", "/liste?lista=concedii&luna=2026-09"), ("19e-liste-garzi", "/liste?lista=garzi&luna=2026-09"),
            ("19f-liste-prezenta", "/liste?lista=prezenta&luna=2026-09"),
            ("19g-liste-fond-handicap", "/liste?lista=fond-handicap&luna=2026-09"), ("19h-liste-transparenta", "/liste?lista=transparenta&luna=2026-09"),
        ];
        foreach (var (latime, inaltime) in new[] { (1366, 768), (1920, 1080) })
        {
            await p.SetViewportSizeAsync(latime, inaltime);
            foreach (var (nume, adresa) in ecrane)
            {
                await p.GotoAsync(adresa);
                await p.WaitForLoadStateAsync(LoadState.NetworkIdle);
                await p.ScreenshotAsync(new() { Path = Path.Combine(dosar, $"{nume}-{latime}.png") });
            }
            await p.Keyboard.PressAsync("F1");
            await Expect(p.GetByRole(AriaRole.Dialog, new() { Name = "Lucrul de la tastatură" })).ToBeVisibleAsync();
            await p.ScreenshotAsync(new() { Path = Path.Combine(dosar, $"14-scurtaturi-{latime}.png") });
            await p.Keyboard.PressAsync("Escape");
        }
    }

    private static readonly System.Globalization.CultureInfo Ro = System.Globalization.CultureInfo.GetCultureInfo("ro-RO");

    /// <summary>Suma cum apare pe ecran: „6.847”.</summary>
    private static string Lei(decimal suma) => suma.ToString("#,0", Ro);

    /// <summary>
    /// Statul de plată de pe ecran, cu toate coloanele: pentru fiecare marcă, coloana → textul celulei (o sumă 0 e goală
    /// pe rândurile angajaților). Totalul general are cheia -1.
    /// </summary>
    private static async Task<Dictionary<long, Dictionary<string, string>>> CitesteStat(IPage p)
    {
        await p.GetByRole(AriaRole.Button, new() { Name = "Toate coloanele" }).ClickAsync();
        var tabel = await p.EvaluateAsync<string[][]>(@"() => {
            const t = document.querySelector('table');
            const antet = [...t.querySelectorAll('thead th')].map(th => th.innerText.trim());
            const randuri = [...t.querySelectorAll('tbody tr')].map(tr => [...tr.querySelectorAll('td')].map(td => td.innerText.trim()));
            return [antet, ...randuri.filter(r => r.length === antet.length)];
        }");
        var antet = tabel[0];
        var rez = new Dictionary<long, Dictionary<string, string>>();
        foreach (var r in tabel.Skip(1))
        {
            long cheie = r[1] == "Total general" ? -1 : long.TryParse(r[0], out var marca) ? marca : 0;
            if (cheie != 0)
            {
                rez[cheie] = antet.Zip(r).ToDictionary(x => x.First, x => x.Second);
            }
        }
        return rez;
    }

    private static void Verifica(Dictionary<string, string> r, decimal salariuBaza, decimal sporuri, decimal garzi, decimal concediu,
        decimal cm, decimal prime, decimal alte, decimal brut, decimal cas, decimal cass, decimal deducere, decimal impozit,
        decimal retineri, decimal dePlata, decimal card)
    {
        string t(decimal v) => v == 0 ? "" : Lei(v);
        var asteptat = new Dictionary<string, string>
        {
            ["Salariul de bază"] = t(salariuBaza), ["Spor de vechime"] = "", ["Alte sporuri"] = t(sporuri),
            ["Ore suplimentare și de noapte"] = "", ["Gărzi"] = t(garzi), ["Concediu de odihnă"] = t(concediu),
            ["Concedii medicale"] = t(cm), ["Prime"] = t(prime), ["Alte venituri"] = t(alte), ["Venit brut"] = t(brut),
            ["CAS"] = t(cas), ["CASS"] = t(cass), ["Deducere personală"] = t(deducere), ["Impozit"] = t(impozit),
            ["Total rețineri"] = t(retineri), ["De plată"] = t(dePlata), ["Pe card"] = t(card), ["Rest de plată"] = t(dePlata - card),
        };
        Assert.Equal(asteptat, asteptat.Keys.ToDictionary(k => k, k => r[k]));
    }

    /// <summary>
    /// Angajarea ghidată, pas cu pas: CNP, date personale, contract, încadrare, vechime, sporuri, confirmare. Toți sunt
    /// angajați pe 15.01.2026, asistenți medicali la Chirurgie, normă întreagă, cu 4 ani vechime la 1.09.2026.
    /// Întoarce marca, din adresa fișei deschise după angajare.
    /// </summary>
    private static async Task<long> Angajeaza(IPage p, string cnp, string nume, string salariu, bool card,
        (string Nume, string Prenume, string Cnp)? copil = null, string? sindicat = null, string? spor = null)
    {
        var continua = p.GetByRole(AriaRole.Button, new() { Name = "Continuă" });
        await p.GotoAsync("/angajati/nou");
        await p.GetByLabel("CNP").FillAsync(cnp);
        await continua.ClickAsync();

        await Expect(p.GetByRole(AriaRole.Heading, new() { Name = "Date personale" })).ToBeVisibleAsync();
        await p.Locator("#persoana-nume").FillAsync(nume);
        await p.Locator("#persoana-prenume").FillAsync("Test");
        if (copil is { } c)
        {
            await p.GetByRole(AriaRole.Button, new() { Name = "Adaugă o persoană" }).ClickAsync();
            await p.Locator("#persoana-persoaneIntretinere-0-nume").FillAsync(c.Nume);
            await p.Locator("#persoana-persoaneIntretinere-0-prenume").FillAsync(c.Prenume);
            await p.Locator("#persoana-persoaneIntretinere-0-cnp").FillAsync(c.Cnp);
            await p.Locator("#persoana-persoaneIntretinere-0-scoala").CheckAsync();
        }
        await continua.ClickAsync();

        await Expect(p.GetByRole(AriaRole.Heading, new() { Name = "Contract" })).ToBeVisibleAsync();
        await p.GetByLabel("Data angajării").FillAsync("150126");
        if (card)
        {
            await p.GetByLabel("Banca", new() { Exact = true }).SelectOptionAsync(new SelectOptionValue { Label = "Banca de test" });
            await p.GetByLabel("Cont (IBAN) sau card").FillAsync("4000123412349999");
        }
        if (sindicat is not null)
        {
            await p.GetByLabel("Sindicat", new() { Exact = true }).SelectOptionAsync(new SelectOptionValue { Label = sindicat });
        }
        await continua.ClickAsync();

        await Expect(p.GetByRole(AriaRole.Heading, new() { Name = "Încadrare și salariu" })).ToBeVisibleAsync();
        await p.GetByLabel("Salariul de încadrare (lei)").FillAsync(salariu);
        await p.GetByLabel("Salariul din martie 2018 (lei)").FillAsync(salariu);
        await p.GetByLabel("Funcția", new() { Exact = true }).SelectOptionAsync(new SelectOptionValue { Label = "Asistent medical" });
        await p.GetByLabel("Locul de muncă").SelectOptionAsync(new SelectOptionValue { Label = "Secția Chirurgie" });
        await p.GetByLabel("Programul de lucru").SelectOptionAsync(new SelectOptionValue { Label = "Normă întreagă, 8 ore" });
        await continua.ClickAsync();

        await Expect(p.GetByRole(AriaRole.Heading, new() { Name = "Vechime" })).ToBeVisibleAsync();
        await p.GetByLabel("Ani").FillAsync("4");
        await p.GetByLabel("Luni").FillAsync("0");
        await p.GetByLabel("Zile").FillAsync("0");
        await p.GetByLabel("La data").FillAsync("2026-09-01");
        await continua.ClickAsync();

        await Expect(p.GetByRole(AriaRole.Heading, new() { Name = "Sporuri" })).ToBeVisibleAsync();
        if (spor is not null)
        {
            await p.GetByRole(AriaRole.Button, new() { Name = "Adaugă un spor" }).ClickAsync();
            await p.GetByLabel("Sporul", new() { Exact = true }).SelectOptionAsync(new SelectOptionValue { Label = spor });
        }
        await continua.ClickAsync();

        await Expect(p.GetByRole(AriaRole.Heading, new() { Name = "Confirmare" })).ToBeVisibleAsync();
        await p.GetByRole(AriaRole.Button, new() { Name = "Angajează" }).ClickAsync();
        await Expect(p).ToHaveURLAsync(new Regex(@"/angajati/\d+$"));
        return long.Parse(p.Url[(p.Url.LastIndexOf('/') + 1)..], System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Un rând nou în luna de lucru a unui angajat (prime, concedii, gărzi ...), din formularul secțiunii; după salvare
    /// rândul apare în tabel (la gărzi formularul rămâne deschis pentru garda următoare).
    /// </summary>
    private static async Task InLuna(IPage p, long marca, string sectiune, string deschide, string salveaza, string apare, Func<Task> completeaza)
    {
        await p.GotoAsync($"/luna?marca={marca}&sectiune={sectiune}");
        await p.GetByRole(AriaRole.Button, new() { Name = deschide }).ClickAsync();
        await completeaza();
        await p.GetByRole(AriaRole.Button, new() { Name = salveaza }).ClickAsync();
        await Expect(p.GetByRole(AriaRole.Cell, new() { Name = apare })).ToBeVisibleAsync();
    }

    /// <summary>O setare cu text, din ecranul Setări deschis la grupa ei (eticheta câmpului e denumirea setării, dacă nu se dă).</summary>
    private static async Task SeteazaText(IPage p, string denumire, string? eticheta, string valoare)
    {
        await p.GetByRole(AriaRole.Button, new() { Name = $"Modifică: {denumire}" }).ClickAsync();
        var form = p.GetByRole(AriaRole.Form, new() { Name = $"Modifică: {denumire}" });
        await form.GetByLabel(eticheta ?? denumire, new() { Exact = true }).FillAsync(valoare);
        await form.GetByRole(AriaRole.Button, new() { Name = "Salvează" }).ClickAsync();
        await Expect(form).ToHaveCountAsync(0);
    }

    /// <summary>Un rând nou într-o listă a nomenclatoarelor, din formularul ei; rândul apare apoi în tabel.</summary>
    private static async Task Adauga(IPage p, string lista, string deschide, string salveaza, string apare, Func<Task> completeaza)
    {
        await p.GotoAsync($"/nomenclatoare?lista={lista}");
        await p.GetByRole(AriaRole.Button, new() { Name = deschide }).ClickAsync();
        await completeaza();
        await p.GetByRole(AriaRole.Button, new() { Name = salveaza }).ClickAsync();
        await Expect(p.GetByRole(AriaRole.Cell, new() { Name = apare, Exact = true })).ToBeVisibleAsync();
    }
}
