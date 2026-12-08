using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Salarii.Catalog;
using Salarii.Import;
using Salarii.Servicii;
using Salarii.Domeniu;
using Salarii.Servicii.ImportExcel;
using Salarii.Servicii.PrimaLuna;
using A = Salarii.Servicii.ImportExcel.ModelExcel.Angajati;

namespace Salarii.Teste.MultiSpital;

/// <summary>
/// Importul angajaților din Excel, din ecranul de administrare: modelul cu listele spitalului, un fișier cu greșeli
/// (arătate pe foaie, rând și coloană, fără să se scrie ceva), apoi fișierul corect, verificat și importat; angajații
/// importați se calculează. Persoane inventate. Se sare fără baza de date.
/// </summary>
[Collection(ColectieMultiSpital.Nume)]
public sealed class ApiImportExcelTeste(MediuMultiSpital m) : TesteApi(m)
{
    private const string Cod = "importexcel";
    private const string Adresa = $"/api/admin/spitale/{Cod}/import-excel";
    private const string Luna = "2026-09-01";
    private const string Salarizare = "salarizare@importexcel.test.ro";
    private const string Spor = "Spor pentru condiții deosebit de periculoase";

    private static async Task<HttpResponseMessage> Trimite(HttpClient c, string adresa, byte[] fisier)
    {
        using var continut = new ByteArrayContent(fisier);
        continut.Headers.ContentType = new MediaTypeHeaderValue(ImportDinExcel.TipContinut);
        return await c.PostAsync(adresa, continut, Ct);
    }

    /// <summary>
    /// Prima lună de verificare a unui spital venit din Excel: sumele plătite înainte se încarcă dintr-un fișier după
    /// model (cu greșelile la rândul și coloana lor, fără să se salveze ceva), apoi raportul arată ce iese la fel și ce
    /// nu. Fără programul vechi, diferențele nu au explicații.
    /// </summary>
    private static async Task SumelePlatiteInainteSeComparaCuCalculul(HttpClient c)
    {
        const string Sume = "/api/spital/luna/comparare/sume";
        var gol = await Citeste<ComparareLunaDto>(await c.GetAsync("/api/spital/luna/comparare", Ct));
        Assert.Equal((true, true, 0), (gol.PrimaLuna, gol.Deschisa, gol.Comparati));
        Assert.Null(gol.Sursa);
        Assert.NotNull(gol.DataCalcul);

        // Modelul are deja mărcile și numele angajaților lunii.
        var model = await (await c.GetAsync("/api/spital/luna/comparare/model", Ct)).Content.ReadAsByteArrayAsync(Ct);
        byte[] Completeaza(Action<IXLWorksheet> scrie)
        {
            using var wb = new XLWorkbook(new MemoryStream(model));
            scrie(wb.Worksheet(ServiciuComparare.FoaieSume));
            using var flux = new MemoryStream();
            wb.SaveAs(flux);
            return flux.ToArray();
        }
        using (var wb = new XLWorkbook(new MemoryStream(model)))
        {
            var ws = wb.Worksheet(ServiciuComparare.FoaieSume);
            Assert.Equal(["101", "102", "103"], Enumerable.Range(2, 3).Select(r => ws.Cell(r, 1).GetFormattedString()));
            Assert.Equal("POPESCU Ion", ws.Cell(2, 2).GetString());
        }

        // Ce s-a calculat acum (statul de plată), ca să se scrie aceleași sume la 101 și altele la 102.
        var stat = await Citeste<StatDePlata>(await c.GetAsync("/api/spital/luna/stat-de-plata", Ct));
        var randuri = stat.Grupe.SelectMany(g => g.Randuri).ToDictionary(r => r.Marca);
        void Rand(IXLWorksheet ws, int rand, RandStat r, decimal inPlusBrut = 0) =>
            ExcelImportTest.Scrie(ws, rand, ("Venitul brut", r.VenitBrut + inPlusBrut), ("CAS", r.Cas), ("CASS", r.Cass), ("Impozitul", r.Impozit),
                ("Reținerile", r.Retineri), ("Suma de plată", r.DePlata));

        // Greșeli: o marcă necunoscută, una de două ori, o sumă negativă, un text în loc de număr. Nimic nu se salvează.
        var gresit = Completeaza(ws =>
        {
            Rand(ws, 2, randuri[101]);
            ExcelImportTest.Scrie(ws, 3, ("CAS", -5));
            ExcelImportTest.Scrie(ws, 4, ("Marca", 101), ("CASS", "mult"));
            ExcelImportTest.Scrie(ws, 5, ("Marca", 999), ("Venitul brut", 100));
        });
        var cuGreseli = await Citeste<IncarcareSumeDto>(await Trimite(c, Sume, gresit));
        Assert.Equal(0, cuGreseli.Salvati);
        Assert.Equal(
            [
                (3, "CAS", "Suma nu poate fi negativă."),
                (4, "CASS", "„mult” nu e un număr."),
                (4, "Marca", "Marca 101 apare de două ori (și pe rândul 2)."),
                (5, "Marca", "Marca 999 nu există în program."),
            ],
            cuGreseli.Probleme.Select(p => (p.Rand ?? 0, p.Coloana ?? "", p.Mesaj)));
        Assert.Null((await Citeste<ComparareLunaDto>(await c.GetAsync("/api/spital/luna/comparare", Ct))).Sursa);
        Assert.Contains("fișierul Excel", await Detaliu(await c.PostAsJsonAsync(Sume, new { }, Ct)), StringComparison.Ordinal);

        // Fișierul corect: 101 la fel, 102 cu 100 de lei mai mult la venitul brut; 103 nu are sume.
        var corect = Completeaza(ws =>
        {
            Rand(ws, 2, randuri[101]);
            Rand(ws, 3, randuri[102], inPlusBrut: 100);
        });
        Assert.Equal(2, (await Citeste<IncarcareSumeDto>(await Trimite(c, Sume, corect))).Salvati);
        var r = await Citeste<ComparareLunaDto>(await c.GetAsync("/api/spital/luna/comparare", Ct));
        Assert.Equal((SumePlatiteAnterior.SursaExcel, 2, 1, 0, 1), (r.Sursa, r.Comparati, r.Identici, r.Explicati, r.Neexplicati));
        var d = Assert.Single(r.Diferente);
        Assert.Equal((102L, "Venitul brut", randuri[102].VenitBrut + 100, randuri[102].VenitBrut, -100m), (d.Marca, d.Suma, d.Inainte, d.Acum, d.Diferenta));
        Assert.Null(d.Explicatie);
        Assert.Equal([103L], r.DoarAcum.Select(a => a.Marca));
        var brut = r.Totaluri.Single(t => t.Suma == "Venitul brut");
        Assert.Equal((2, brut.Inainte - 100), (brut.Angajati, brut.Acum));

        // Raportul în Excel; sumele de dinainte nu cer un calcul nou la închiderea lunii.
        var excel = await c.GetAsync("/api/spital/luna/comparare/excel", Ct);
        using (var wb = new XLWorkbook(await excel.Content.ReadAsStreamAsync(Ct)))
        {
            Assert.Contains(wb.Worksheet(1).CellsUsed(), x => x.GetString() == "De verificat");
        }
        var inchidere = await Json(await c.GetAsync("/api/spital/luna/inchidere", Ct));
        Assert.DoesNotContain("după ultimul calcul", inchidere.GetRawText(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Fisierul_se_verifica_rand_cu_rand_apoi_se_importa()
    {
        Mediu.SariDacaLipseste();
        var admin = await Logat(MediuMultiSpital.SuperAdmin);
        await Citeste<SpitalPusInFunctiuneDto>(await admin.PostAsJsonAsync("/api/admin/spitale", new SpitalNouDate(Cod,
            "Spitalul din Excel", "56789016", "", DinSablon: true, new AdministratorNouDate($"admin@{Cod}.test.ro", "Admin Excel")), Ct));
        // Sporurile (cu regulile lor) le pune spitalul în program înainte de import.
        await ContCuParolaTest(Cod, Salarizare, Roluri.Salarizare);
        var c = await Logat(Salarizare);
        await Citeste<SporDto>(await c.PostAsJsonAsync("/api/spital/nomenclatoare/sporuri",
            new SporDate(Spor, "Spor cond.", FelSpor.Obisnuit, ModCalculSpor.ProcentDinSalariu, 15), OptiuniJson, Ct));

        // Modelul: foile, titlurile cu * la coloanele obligatorii și listele spitalului (sporul de mai sus).
        var r = await admin.GetAsync($"{Adresa}/model", Ct);
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Equal($"Model_import_angajati_{Cod}.xlsx", r.Content.Headers.ContentDisposition?.FileNameStar);
        var model = await r.Content.ReadAsByteArrayAsync(Ct);
        using (var wb = new XLWorkbook(new MemoryStream(model)))
        {
            Assert.Equal(["Instrucțiuni", "Funcții", "Locuri de muncă", "Angajați", "Sporuri", "Persoane în întreținere", "Venituri anterioare", "Liste"],
                wb.Worksheets.Select(w => w.Name));
            Assert.Equal("CNP *", wb.Worksheet("Angajați").Cell(1, 2).GetString());
            Assert.Equal(Spor, ExcelImportTest.DinLista(wb, ModelExcel.ListaSporuri));
        }

        // Altceva decât un fișier Excel.
        Assert.Contains("Trimiteți fișierul Excel", await Detaliu(await admin.PostAsJsonAsync($"{Adresa}/verificare?luna={Luna}", new { }, Ct)),
            StringComparison.Ordinal);
        Assert.Contains("nu se poate citi ca fișier Excel", await Detaliu(await Trimite(admin, $"{Adresa}/verificare?luna={Luna}", "nu e excel"u8.ToArray())),
            StringComparison.Ordinal);

        // Greșeli de citire: fiecare la foaia, rândul și coloana ei.
        var cuGreseli = ExcelImportTest.Completeaza(model, Spor, wb =>
        {
            var a = wb.Worksheet(ModelExcel.FoaieAngajati.Nume);
            ExcelImportTest.Scrie(a, 2, (A.Cnp, "1780312400214"));
            ExcelImportTest.Scrie(a, 3, (A.Functia, "Medic specialist"));
            ExcelImportTest.Scrie(a, 4, (A.FunctiaDeBaza, "poate"));
            ExcelImportTest.Scrie(wb.Worksheet(ModelExcel.FoaieSporuri.Nume), 3, (ModelExcel.Sporuri.Marca, 999), (ModelExcel.Sporuri.Sporul, Spor));
            ExcelImportTest.Scrie(wb.Worksheet(ModelExcel.FoaieVenituri.Nume), 4, (ModelExcel.Venituri.Marca, 101), (ModelExcel.Venituri.Luna, "09.2026"),
                (ModelExcel.Venituri.SalariulDeBaza, 1), (ModelExcel.Venituri.VenitulBrut, 1), (ModelExcel.Venituri.ZileLucratoare, 22),
                (ModelExcel.Venituri.ZileLucrate, 22));
        });
        var v = await Citeste<VerificareImportExcelDto>(await Trimite(admin, $"{Adresa}/verificare?luna={Luna}", cuGreseli));
        Assert.Empty(v.Opresc);
        Assert.True(5 == v.TotalProbleme, string.Join(" | ", v.Probleme));
        Assert.Contains(v.Probleme, p => p is { Foaie: "Angajați", Rand: 2, Coloana: A.Cnp } && p.Mesaj.Contains("cifra de control", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(v.Probleme, p => p is { Foaie: "Angajați", Rand: 3, Coloana: A.Functia, Mesaj: "Funcția „Medic specialist” nu e în foaia Funcții; adăugați-o acolo." });
        Assert.Contains(v.Probleme, p => p is { Foaie: "Angajați", Rand: 4, Coloana: A.FunctiaDeBaza, Mesaj: "Scrieți Da sau Nu (nu „poate”)." });
        Assert.Contains(v.Probleme, p => p is { Foaie: "Sporuri", Rand: 3, Mesaj: "Marca 999 nu e în foaia Angajați." });
        Assert.Contains(v.Probleme, p => p is { Foaie: "Venituri anterioare", Rand: 4, Coloana: ModelExcel.Venituri.Luna }
            && p.Mesaj.Contains("nu e înaintea primei luni în program (09.2026)", StringComparison.Ordinal));
        Assert.Equal(HttpStatusCode.BadRequest, (await Trimite(admin, $"{Adresa}?luna={Luna}", cuGreseli)).StatusCode);

        // O greșeală găsită abia la angajare (aceleași verificări ca în ecran): pusă la rândul și coloana ei.
        var cardGresit = ExcelImportTest.Completeaza(model, Spor, wb => ExcelImportTest.Scrie(wb.Worksheet("Angajați"), 2, (A.Contul, "123")));
        v = await Citeste<VerificareImportExcelDto>(await Trimite(admin, $"{Adresa}/verificare?luna={Luna}", cardGresit));
        var problema = Assert.Single(v.Probleme);
        Assert.Equal(("Angajați", 2, A.Contul), (problema.Foaie, problema.Rand, problema.Coloana));
        Assert.Contains("12 și 19 cifre", problema.Mesaj, StringComparison.Ordinal);

        // Fișierul corect: verificarea arată ce se importă și nu păstrează nimic (nici luna, nici funcțiile).
        var corect = ExcelImportTest.Completeaza(model, Spor);
        v = await Citeste<VerificareImportExcelDto>(await Trimite(admin, $"{Adresa}/verificare?luna={Luna}", corect));
        Assert.Equal((0, 2, new DateOnly(2026, 9, 1)), (v.TotalProbleme, v.Angajati, v.Luna));
        Assert.Equal([("functii", 2), ("locuri_munca", 1), ("persoane", 2), ("contracte", 3), ("sporuri_acordate", 1),
            ("persoane_intretinere", 1), ("venituri_anterioare", 2)], v.Gasite.Select(g => (g.Ce, g.Cate)));
        var stare = await Citeste<StareSpitalDto>(await admin.GetAsync($"/api/admin/spitale/{Cod}", Ct));
        Assert.Equal((0, (DateOnly?)null), (stare.Angajati, stare.LunaDeLucru));
        Assert.Empty(await Citeste<List<FunctieDto>>(await c.GetAsync("/api/spital/nomenclatoare/functii", Ct)));

        // Importul.
        var rezultat = await Citeste<RezultatImportExcelDto>(await Trimite(admin, $"{Adresa}?luna={Luna}", corect));
        Assert.Equal((2, (DateOnly?)new DateOnly(2026, 9, 1)), (rezultat.Spital.Angajati, rezultat.Spital.LunaDeLucru));

        var a = await Citeste<FisaAngajat>(await c.GetAsync("/api/spital/angajati/101", Ct));
        Assert.Equal(("POPESCU", "Asistent medical", Spor, ExcelImportTest.Card), (a.Persoana.Nume, a.Incadrari.Single().Functie,
            a.Sporuri.Single().Spor, a.Contract.ContBancar));
        Assert.Equal(new VechimeDate(16, 0, 0, new DateOnly(2026, 9, 1)), a.Vechime);
        var b = await Citeste<FisaAngajat>(await c.GetAsync("/api/spital/angajati/102", Ct));
        Assert.Equal((9000m, true), (b.Salarii.Single().Valoare, b.Contract.LocDeMuncaPrincipal));
        var cumul = await Citeste<FisaAngajat>(await c.GetAsync("/api/spital/angajati/103", Ct));
        Assert.Equal((FelContract.Garzi, false, b.Persoana.Id), (cumul.Contract.Fel, cumul.Contract.LocDeMuncaPrincipal, cumul.Persoana.Id));
        var copil = Assert.Single(b.Persoana.PersoaneIntretinere);
        Assert.Equal((ExcelImportTest.CnpCopil, RudaIntretinere.Copil, true), (copil.Cnp, copil.Ruda, copil.LaScoala));
        var medic = (await Citeste<List<FunctieDto>>(await c.GetAsync("/api/spital/nomenclatoare/functii", Ct))).Single(f => f.Denumire == "Medic primar");
        Assert.Equal((true, CategorieOug63.MediciPrimariSpecialisti), (medic.StudiiSuperioare, medic.CategorieOug63));

        // Veniturile anterioare: rezultatele a două luni închise, pentru baza concediilor medicale.
        await using (var scope = Mediu.Scope())
        {
            var spitale = scope.ServiceProvider.GetRequiredService<ServiciuSpitale>();
            await using var db = spitale.DeschideBaza(spitale.Gaseste(Cod), "test");
            var luni = await db.Rezultate.Where(x => db.Contracte.Any(k => k.Id == x.ContractId && k.Marca == 101))
                .OrderBy(x => x.Luna).Select(x => new { x.Luna, x.VenitBrut, x.ZileLucratoareLuna, x.ZileLucrate, x.ZileConcediuOdihna }).ToListAsync(Ct);
            Assert.Equal([(new DateOnly(2026, 7, 1), 7100m, 23m, 23m, 0m), (new DateOnly(2026, 8, 1), 7200m, 21m, 16m, 5m)],
                luni.Select(x => (x.Luna, x.VenitBrut, x.ZileLucratoareLuna, x.ZileLucrate, x.ZileConcediuOdihna)));
            Assert.Equal(1, await db.Jurnal.CountAsync(j => j.Operatie == "Import din Excel", Ct));
        }

        // Angajații importați se calculează ca oricare alții.
        await CompleteazaDateDeclaratii(c);
        var calcul = await Citeste<CalculLunaDto>(await c.PostAsync("/api/spital/luna/calcul", null, Ct));
        Assert.Equal((3, 0), (calcul.Calculati, calcul.Necalculati));
        await SumelePlatiteInainteSeComparaCuCalculul(c);

        // A doua oară nu: spitalul are angajați. Și doar super-adminul importă.
        v = await Citeste<VerificareImportExcelDto>(await Trimite(admin, $"{Adresa}/verificare?luna={Luna}", corect));
        Assert.Contains(v.Opresc, o => o.Contains("are deja angajați", StringComparison.Ordinal));
        Assert.Equal(HttpStatusCode.BadRequest, (await Trimite(admin, $"{Adresa}?luna={Luna}", corect)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Trimite(c, $"{Adresa}/verificare?luna={Luna}", corect)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync($"{Adresa}/model", Ct)).StatusCode);
    }

    [Fact]
    public async Task Un_spital_neconfigurat_nu_primeste_importul_din_Excel()
    {
        Mediu.SariDacaLipseste();
        var admin = await Logat(MediuMultiSpital.SuperAdmin);
        await Citeste<SpitalPusInFunctiuneDto>(await admin.PostAsJsonAsync("/api/admin/spitale", new SpitalNouDate("excelgol",
            "Spitalul neconfigurat", "44556670", "", DinSablon: false,
            new AdministratorNouDate("admin@excelgol.test.ro", "Admin gol")), Ct));
        var model = await (await admin.GetAsync("/api/admin/spitale/excelgol/import-excel/model", Ct)).Content.ReadAsByteArrayAsync(Ct);
        var v = await Citeste<VerificareImportExcelDto>(await Trimite(admin, $"/api/admin/spitale/excelgol/import-excel/verificare?luna={Luna}", model));
        Assert.Contains(v.Opresc, o => o.Contains("nu e configurat", StringComparison.Ordinal));
        Assert.Contains("Alegeți prima lună", await Detaliu(await Trimite(admin, "/api/admin/spitale/excelgol/import-excel/verificare", model)),
            StringComparison.Ordinal);
    }
}
