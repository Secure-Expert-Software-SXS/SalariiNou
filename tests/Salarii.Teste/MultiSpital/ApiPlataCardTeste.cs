using System.Net;
using System.Net.Http.Json;
using System.Numerics;
using System.Text;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Salarii.Catalog;
using Salarii.Domeniu;
using Salarii.Servicii;

namespace Salarii.Teste.MultiSpital;

/// <summary>
/// Plata pe card prin API, pe un spital configurat doar din șablon (băncile vin din șablon): sumele pe bănci, banca
/// recunoscută din IBAN, problemele, lista Excel și fișierul BCR. CNP-urile și conturile sunt inventate.
/// </summary>
[Collection(ColectieMultiSpital.Nume)]
public sealed class ApiPlataCardTeste(MediuMultiSpital m) : TesteApi(m)
{
    private static readonly DateOnly Septembrie = new(2026, 9, 1);
    private const string Cod = "platacard";

    /// <summary>Un IBAN românesc corect, cu codul băncii dat (cifrele de control calculate ca la bancă).</summary>
    public static string Iban(string banca, string cont)
    {
        string bban = banca + cont;
        string numeric = string.Concat((bban + "RO00").Select(ch => char.IsAsciiDigit(ch) ? ch.ToString() : (ch - 'A' + 10).ToString()));
        int control = 98 - (int)(BigInteger.Parse(numeric) % 97);
        return $"RO{control:00}{bban}";
    }

    [Fact]
    public async Task Plata_pe_card_pe_banci_lista_Excel_si_fisierul_BCR()
    {
        Mediu.SariDacaLipseste();
        string email = $"salarizare@{Cod}.test.ro";
        await using (var scope = Mediu.Scope())
        {
            var spitale = scope.ServiceProvider.GetRequiredService<ServiciuSpitale>();
            var conturi = scope.ServiceProvider.GetRequiredService<UserManager<Utilizator>>();
            if (await conturi.FindByEmailAsync(email) is null)
            {
                var spital = spitale.Creeaza(new SpitalNou(Cod, "Spitalul plății pe card"));
                spitale.AplicaSablonNational(spital, "test");
                await conturi.CreeazaContAsync(email, "Salarizare", Mediu.ParolaTest, Roluri.Salarizare, spital);
            }
        }
        var c = await Logat(email);
        const string n = "/api/spital/nomenclatoare";
        var banci = await Citeste<List<BancaDto>>(await c.GetAsync($"{n}/banci", Ct));
        var bcr = banci.Single(b => b.Nume == "BCR");
        var bt = banci.Single(b => b.Nume == "Banca Transilvania");
        Assert.Equal(("RNCB", FormatFisierBanca.Bcr, "OPM"), (bcr.CodIban, bcr.FormatFisier, bcr.Conventie));
        Assert.Equal(("BTRL", FormatFisierBanca.ListaExcel), (bt.CodIban, bt.FormatFisier));
        Assert.Equal(ColoanaListaBanca.Implicite(), bt.ColoaneLista);

        var toate = await Json(await c.GetAsync(n, Ct));
        long functie = (await Citeste<FunctieDto>(await c.PostAsJsonAsync($"{n}/functii", new FunctieDate("Infirmier", false, false), OptiuniJson, Ct))).Id;
        long loc = (await Citeste<LocMuncaDto>(await c.PostAsJsonAsync($"{n}/locuri-munca", new LocMuncaDate("Secția Interne"), OptiuniJson, Ct))).Id;
        long regim = toate.GetProperty("regimuriLucru").EnumerateArray()
            .First(r => r.GetProperty("denumire").GetString()!.EndsWith("8 ore", StringComparison.Ordinal)).GetProperty("id").GetInt64();
        await Citeste<StareLuni>(await c.PostAsJsonAsync("/api/spital/luna/pornire", new { luna = "2026-09-01" }, Ct));
        await CompleteazaDateDeclaratii(c);

        async Task<long> Angajeaza(string cnp, string nume, string cont, long banca, string? sursa = null) =>
            (await Citeste<FisaAngajat>(await c.PostAsJsonAsync("/api/spital/angajati", new DateAngajare
            {
                Persoana = new DatePersonale { Cnp = cnp, Nume = nume, Prenume = "Ion" },
                DataAngajare = new(2026, 1, 15),
                Contract = new DateContract { ContBancar = cont, BancaId = banca, SursaFinantare = sursa },
                Incadrare = new DateIncadrare { FunctieId = functie, LocMuncaId = loc, RegimLucruId = regim, SalariuTarifar = 5000 },
                Vechime = new VechimeDate(4, 0, 0, Septembrie),
            }, OptiuniJson, Ct))).Marca;

        // A la BCR (după IBAN, deși în fișă e trecută altă bancă), B la BT, C cu număr de card la BT (banca din fișă),
        // D cu un IBAN al unei bănci care nu e în nomenclator.
        string ibanA = Iban("RNCB", "0001000000000001");
        long a = await Angajeaza("1780312400213", "POPESCU", ibanA, bt.Id);
        long b = await Angajeaza("1821107400247", "GEORGESCU", Iban("BTRL", "0001000000000002"), bt.Id, "Venituri proprii");
        long cc = await Angajeaza("2900707400258", "DUMITRESCU", "4000123412349999", bt.Id);
        long d = await Angajeaza("2850519400221", "IONESCU", Iban("ABCD", "0001000000000003"), bt.Id);
        await Citeste<CalculLunaDto>(await c.PostAsync("/api/spital/luna/calcul", null, Ct));
        var stat = await Citeste<StatDePlata>(await c.GetAsync("/api/spital/luna/stat-de-plata?luna=2026-09-01", Ct));
        decimal Card(long marca) => stat.Grupe.SelectMany(g => g.Randuri).Single(r => r.Marca == marca).Card;

        var plata = await Citeste<PlataCardDto>(await c.GetAsync("/api/spital/plata-card", Ct));
        Assert.Equal(Septembrie, plata.Luna);
        Assert.Equal(stat.Total.Card, plata.TotalCard);
        var pBcr = plata.Banci.Single(x => x.BancaId == bcr.Id);
        var pBt = plata.Banci.Single(x => x.BancaId == bt.Id);
        Assert.Equal((1, Card(a)), (pBcr.Persoane, pBcr.Total));
        Assert.Equal((2, Card(b) + Card(cc)), (pBt.Persoane, pBt.Total));
        Assert.Contains("Lipsește contul spitalului la BCR", Assert.Single(pBcr.Probleme), StringComparison.Ordinal);
        Assert.Empty(pBt.Probleme);
        var problema = Assert.Single(plata.Probleme);
        Assert.Equal(d, problema.Marca);
        Assert.Contains("codul „ABCD”", problema.Mesaj, StringComparison.Ordinal);
        Assert.Equal("Salariu septembrie 2026", plata.DetaliiImplicite);

        // Fișierul BCR nu se face fără contul spitalului; contul se trece la bancă (fără un calcul nou al lunii).
        string azi = DateOnly.FromDateTime(DateTime.Now).ToString("yyyy-MM-dd");
        string adresaBcr = $"/api/spital/plata-card/bcr?luna=2026-09-01&banca={bcr.Id}&dataPlata={azi}&detalii=Salariu%20septembrie%202026";
        var r = await c.GetAsync(adresaBcr, Ct);
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Contains("contul spitalului", await Detaliu(r), StringComparison.Ordinal);
        string contSpital = Iban("RNCB", "0099000000000099");
        await Citeste<BancaDto>(await c.PutAsJsonAsync($"{n}/banci/{bcr.Id}",
            new BancaDate(bcr.Nume, bcr.Card, bcr.CodIban, bcr.FormatFisier, contSpital, bcr.Conventie, bcr.ColoaneLista), OptiuniJson, Ct));
        Assert.True((await Citeste<VerificareInchidere>(await c.GetAsync("/api/spital/luna/inchidere", Ct))).SePoateInchide);

        var p = await Probleme(await c.GetAsync(adresaBcr.Replace(azi, "2020-01-01", StringComparison.Ordinal), Ct));
        Assert.Contains("în trecut", p["dataPlata"][0], StringComparison.Ordinal);
        p = await Probleme(await c.GetAsync(adresaBcr.Replace("Salariu%20septembrie", "Salariu%7Cseptembrie", StringComparison.Ordinal), Ct));
        Assert.Contains("doar litere", p["detalii"][0], StringComparison.Ordinal);

        r = await c.GetAsync(adresaBcr, Ct);
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Matches(@"^\d{10}\.csv$", r.Content.Headers.ContentDisposition!.FileName!.Trim('"'));
        string zi = azi.Replace("-", "", StringComparison.Ordinal);
        string suma = Card(a).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
        Assert.Equal(
            $"OPM|{suma}|{contSpital}|ROL|{zi}|{zi}|{zi}\r\n" +
            $"{suma}||||{ibanA}|1|POPESCU Ion|Salariu septembrie 2026||1780312400213|||N|6\r\n",
            Encoding.ASCII.GetString(await r.Content.ReadAsByteArrayAsync(Ct)));

        // Auditul, D8: valuta contului e a băncii (exemplul BCR are „ROL”; dacă banca cere „RON”, se scrie la bancă).
        p = await Probleme(await c.PutAsJsonAsync($"{n}/banci/{bcr.Id}",
            new BancaDate(bcr.Nume, bcr.Card, bcr.CodIban, bcr.FormatFisier, contSpital, bcr.Conventie, bcr.ColoaneLista, "LEI1"), OptiuniJson, Ct));
        Assert.Contains("3 litere", p["valutaCont"][0], StringComparison.Ordinal);
        var cuRon = await Citeste<BancaDto>(await c.PutAsJsonAsync($"{n}/banci/{bcr.Id}",
            new BancaDate(bcr.Nume, bcr.Card, bcr.CodIban, bcr.FormatFisier, contSpital, bcr.Conventie, bcr.ColoaneLista, "ron"), OptiuniJson, Ct));
        Assert.Equal("RON", cuRon.ValutaCont);
        r = await c.GetAsync(adresaBcr, Ct);
        Assert.StartsWith($"OPM|{suma}|{contSpital}|RON|{zi}|", Encoding.ASCII.GetString(await r.Content.ReadAsByteArrayAsync(Ct)), StringComparison.Ordinal);

        // Lista Excel a BT: coloanele obișnuite, persoanele după nume, totalul.
        r = await c.GetAsync($"/api/spital/plata-card/lista?luna=2026-09-01&banca={bt.Id}", Ct);
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Equal("Salarii_Banca_Transilvania_2026_09.xlsx", r.Content.Headers.ContentDisposition!.FileName!.Trim('"'));
        using var wb = new XLWorkbook(await r.Content.ReadAsStreamAsync(Ct));
        var ws = wb.Worksheet(1);
        Assert.Equal("Banca Transilvania", ws.Cell(1, 1).GetString());
        Assert.Equal("Sume pentru luna septembrie 2026", ws.Cell(3, 1).GetString());
        Assert.Equal(["Cont IBAN", "Nume", "Prenume", "CNP", "Suma"], Enumerable.Range(1, 5).Select(i => ws.Cell(5, i).GetString()));
        Assert.Equal(("4000123412349999", "DUMITRESCU", "2900707400258", Card(cc)),
            (ws.Cell(6, 1).GetString(), ws.Cell(6, 2).GetString(), ws.Cell(6, 4).GetString(), ws.Cell(6, 5).GetValue<decimal>()));
        Assert.Equal("GEORGESCU", ws.Cell(7, 2).GetString());
        Assert.Equal(("Total: 2 persoane", Card(b) + Card(cc)), (ws.Cell(8, 1).GetString(), ws.Cell(8, 5).GetValue<decimal>()));

        // Coloanele listei se aleg pentru fiecare bancă.
        await Citeste<BancaDto>(await c.PutAsJsonAsync($"{n}/banci/{bt.Id}", new BancaDate(bt.Nume, bt.Card, bt.CodIban, bt.FormatFisier, "", "",
            [new("Nr.", CampListaBanca.NrCrt), new("IBAN", CampListaBanca.Iban), new("Beneficiar", CampListaBanca.NumeComplet), new("Valoare", CampListaBanca.Suma)]),
            OptiuniJson, Ct));
        r = await c.GetAsync($"/api/spital/plata-card/lista?luna=2026-09-01&banca={bt.Id}", Ct);
        using var wb2 = new XLWorkbook(await r.Content.ReadAsStreamAsync(Ct));
        var ws2 = wb2.Worksheet(1);
        Assert.Equal(["Nr.", "IBAN", "Beneficiar", "Valoare"], Enumerable.Range(1, 4).Select(i => ws2.Cell(5, i).GetString()));
        Assert.Equal((1, "DUMITRESCU Ion"), (ws2.Cell(6, 1).GetValue<int>(), ws2.Cell(6, 3).GetString()));
        p = await Probleme(await c.PutAsJsonAsync($"{n}/banci/{bt.Id}", new BancaDate(bt.Nume, ColoaneLista: [new("Nume", CampListaBanca.Nume)]), OptiuniJson, Ct));
        Assert.Contains("contul (IBAN) și suma", p["coloaneLista"][0], StringComparison.Ordinal);

        // Auditul, D9: fiecare sursă de finanțare se plătește din alt cont, deci și fișierul se face pe sursă. B e pe
        // „Venituri proprii”, ceilalți fără sursă.
        var peSursa = await Citeste<PlataCardDto>(await c.GetAsync("/api/spital/plata-card?sursa=Venituri%20proprii", Ct));
        Assert.Equal([ServiciuPlataCard.FaraSursa, "Venituri proprii"], peSursa.Surse);
        Assert.Equal(("Venituri proprii", Card(b)), (peSursa.Sursa, peSursa.TotalCard));
        Assert.Equal((bt.Id, 1, Card(b)), (Assert.Single(peSursa.Banci).BancaId, peSursa.Banci[0].Persoane, peSursa.Banci[0].Total));
        r = await c.GetAsync($"/api/spital/plata-card/lista?luna=2026-09-01&banca={bt.Id}&sursa=Venituri%20proprii", Ct);
        Assert.Equal("Salarii_Banca_Transilvania_Venituri_proprii_2026_09.xlsx", r.Content.Headers.ContentDisposition!.FileName!.Trim('"'));
        using (var wb3 = new XLWorkbook(await r.Content.ReadAsStreamAsync(Ct)))
        {
            var ws3 = wb3.Worksheet(1);
            Assert.Equal("Sume pentru luna septembrie 2026, sursa de finanțare: Venituri proprii", ws3.Cell(3, 1).GetString());
            Assert.Equal("GEORGESCU Ion", ws3.Cell(6, 3).GetString());
            Assert.Equal("Total: 1 persoană", ws3.Cell(7, 1).GetString());
        }
        var fara = await Citeste<PlataCardDto>(await c.GetAsync($"/api/spital/plata-card?sursa={Uri.EscapeDataString(ServiciuPlataCard.FaraSursa)}", Ct));
        Assert.Equal(plata.TotalCard - Card(b) - Card(d), fara.Banci.Sum(x => x.Total));
        r = await c.GetAsync($"/api/spital/plata-card/lista?luna=2026-09-01&banca={bcr.Id}&sursa=Venituri%20proprii", Ct);
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Contains("din sursa „Venituri proprii”", await Detaliu(r), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.GetAsync("/api/spital/plata-card?sursa=Alta", Ct)).StatusCode);

        // Fișierele au CNP-urile și conturile: nu le descarcă un cont de consultare.
        Assert.Equal(HttpStatusCode.Forbidden, (await (await LogatConsultare()).GetAsync($"/api/spital/plata-card/lista?luna=2026-09-01&banca={bt.Id}", Ct)).StatusCode);
        _ = b;
    }

    private async Task<HttpClient> LogatConsultare()
    {
        string email = $"consultare@{Cod}.test.ro";
        await using (var scope = Mediu.Scope())
        {
            var spitale = scope.ServiceProvider.GetRequiredService<ServiciuSpitale>();
            var conturi = scope.ServiceProvider.GetRequiredService<UserManager<Utilizator>>();
            if (await conturi.FindByEmailAsync(email) is null)
            {
                await conturi.CreeazaContAsync(email, "Consultare", Mediu.ParolaTest, Roluri.Consultare, spitale.Gaseste(Cod));
            }
        }
        return await Logat(email);
    }
}
