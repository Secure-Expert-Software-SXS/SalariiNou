using System.Globalization;
using System.Text.Json;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using Salarii.Calcul;
using Salarii.Date;
using Salarii.Domeniu;
using Salarii.Servicii.Documente;

namespace Salarii.Servicii;

/// <summary>
/// Documentele unei luni calculate, din rezultatele păstrate (aceleași sume ca ecranul „Stat de plată”): statul de plată
/// în PDF și în Excel și fluturașii în PDF (toți sau ai unei mărci). Nu conțin CNP-uri.
/// </summary>
public sealed class ServiciuDocumente(SalariiDbContext db, ProtectieCnp protectie, SpitalCatalogD112 spital)
{
    private static readonly CultureInfo Ro = CultureInfo.GetCultureInfo("ro-RO");

    public (string Nume, byte[] Continut) StatPdf(DateOnly? luna = null)
    {
        var stat = Stat(luna);
        return ($"Stat_plata_{stat.Luna:yyyy}_{stat.Luna:MM}.pdf", StatPlataPdf.Scrie(stat, Antet()));
    }

    public (string Nume, byte[] Continut) StatExcel(DateOnly? luna = null)
    {
        var stat = Stat(luna);
        return ($"Stat_plata_{stat.Luna:yyyy}_{stat.Luna:MM}.xlsx", StatExcelScrie(stat));
    }

    /// <summary>Fluturașii lunii, în ordinea statului de plată; doar ai mărcii date, dacă e dată.</summary>
    public (string Nume, byte[] Continut) FluturasiPdf(DateOnly? luna = null, long? marca = null)
    {
        var stat = Stat(luna);
        var fluturasi = Fluturasi(stat, marca);
        if (fluturasi.Count == 0)
        {
            throw new CerereInvalidaException($"Marca {marca} nu are salariu calculat în {stat.Luna:MM.yyyy}.");
        }
        string nume = marca is { } m ? $"Fluturas_{m}_{stat.Luna:yyyy}_{stat.Luna:MM}.pdf" : $"Fluturasi_{stat.Luna:yyyy}_{stat.Luna:MM}.pdf";
        return (nume, FluturasPdf.Scrie(fluturasi, stat.Luna, Antet()));
    }

    /// <summary>Fluturașii (datele lor), în ordinea statului; folosit și de teste.</summary>
    public List<FluturasSalariu> Fluturasi(DateOnly? luna = null, long? marca = null) => Fluturasi(Stat(luna), marca);

    private List<FluturasSalariu> Fluturasi(StatDePlata stat, long? marca)
    {
        var marci = db.Contracte.AsNoTracking().ToDictionary(c => c.Id, c => c.Marca);
        var rezultate = db.Rezultate.AsNoTracking().Where(r => r.Luna == stat.Luna).AsEnumerable()
            .Where(r => marci.ContainsKey(r.ContractId))
            .ToDictionary(r => marci[r.ContractId], r => r.RezultatComplet);
        var retineri = db.TipuriRetinere.AsNoTracking().ToDictionary(t => t.Id, t => t.Denumire.Trim());
        string NumeRetinere(long id) => retineri.TryGetValue(id, out var d) && d.Length > 0 ? Prima(d) : "Reținere";

        return stat.Grupe
            .SelectMany(g => g.Randuri.Select(r => (Loc: g.LocMunca, Rand: r)))
            .Where(x => marca is null || x.Rand.Marca == marca)
            .Where(x => rezultate.ContainsKey(x.Rand.Marca))
            .Select(x => FluturasSalariu.Din(JsonSerializer.Deserialize<RezultatCalcul>(rezultate[x.Rand.Marca])!,
                x.Rand.Nume, x.Rand.Functie, x.Loc, NumeRetinere))
            .ToList();
    }

    /// <summary>„POPRIRE” → „Poprire”: denumirile vechi sunt cu litere mari.</summary>
    private static string Prima(string text) =>
        text.Any(char.IsLower) ? text : text[..1] + text[1..].ToLower(Ro);

    private StatDePlata Stat(DateOnly? luna)
    {
        var stat = new ServiciuCalcul(db, protectie).Stat(luna);
        if (stat.Grupe.Count == 0)
        {
            throw new CerereInvalidaException(
                $"Luna {stat.Luna:MM.yyyy} nu e calculată: statul de plată și fluturașii se fac după „Calculează luna”.");
        }
        return stat;
    }

    private AntetDocument Antet()
    {
        var setari = SetariLuna.Curente(db.Setari.AsNoTracking().ToList());
        var semnaturi = SetariSpital.SemnaturiStat.Select(x => (setari.Text(x.Functie).Trim(), setari.Text(x.Nume).Trim())).ToList();
        string adresa = setari.Text(SetariSpital.AdresaSediu).Trim();
        return new AntetDocument(spital.Denumire, adresa.Length > 0 ? adresa : spital.Adresa, semnaturi);
    }

    // ------------------------------------------------------------------ Excel

    private static readonly (string Titlu, Func<RandStat, decimal> Valoare)[] ColoaneExcel =
    [
        ("Salariu tarifar", r => r.SalariuTarifar),
        ("Zile lucrate", r => r.ZileLucrate),
        ("Salariu de bază", r => r.SalariuBaza),
        ("Spor de vechime", r => r.SporVechime),
        ("Sporuri", r => r.Sporuri),
        ("Ore suplimentare, noapte", r => r.OreSuplimentare),
        ("Gărzi", r => r.Garzi),
        ("Concediu de odihnă", r => r.IndemnizatieConcediu),
        ("Concedii medicale", r => r.ConcediiMedicale),
        ("Prime", r => r.Prime),
        ("Alte venituri", r => r.AlteVenituri),
        ("Venit brut", r => r.VenitBrut),
        ("CAS", r => r.Cas),
        ("CASS", r => r.Cass),
        ("Deducere personală", r => r.DeducerePersonala),
        ("Impozit", r => r.Impozit),
        ("Rețineri", r => r.Retineri),
        ("Total de plată", r => r.DePlata),
        ("Pe card", r => r.Card),
        ("Numerar", r => r.RestPlata),
    ];

    private byte[] StatExcelScrie(StatDePlata stat)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Stat de plată");
        ws.Cell(1, 1).Value = spital.Denumire;
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(2, 1).Value = $"Stat de plată pentru luna {stat.Luna.ToString("MMMM yyyy", Ro)}";
        ws.Cell(2, 1).Style.Font.Bold = true;
        ws.Cell(2, 1).Style.Font.FontSize = 13;

        const int cap = 4;
        string[] fixe = ["Nr.", "Marca", "Numele și prenumele", "Funcția", "Locul de muncă"];
        for (int i = 0; i < fixe.Length; i++)
        {
            ws.Cell(cap, i + 1).Value = fixe[i];
        }
        for (int i = 0; i < ColoaneExcel.Length; i++)
        {
            ws.Cell(cap, fixe.Length + i + 1).Value = ColoaneExcel[i].Titlu;
        }
        int ultima = fixe.Length + ColoaneExcel.Length;
        var antet = ws.Range(cap, 1, cap, ultima);
        antet.Style.Font.Bold = true;
        antet.Style.Alignment.WrapText = true;
        antet.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        antet.Style.Fill.BackgroundColor = XLColor.FromHtml("#F2F2F2");

        int rand = cap + 1, nr = 0;
        void Sume(RandStat r, bool total)
        {
            for (int i = 0; i < ColoaneExcel.Length; i++)
            {
                if (total && ColoaneExcel[i].Titlu == "Zile lucrate")
                {
                    continue;
                }
                var c = ws.Cell(rand, fixe.Length + i + 1);
                c.Value = ColoaneExcel[i].Valoare(r);
                c.Style.NumberFormat.Format = ColoaneExcel[i].Titlu == "Zile lucrate" ? "0.##" : "#,##0";
            }
        }
        foreach (var g in stat.Grupe)
        {
            foreach (var r in g.Randuri)
            {
                ws.Cell(rand, 1).Value = ++nr;
                ws.Cell(rand, 2).Value = r.Marca;
                ws.Cell(rand, 3).Value = r.Nume;
                ws.Cell(rand, 4).Value = r.Functie;
                ws.Cell(rand, 5).Value = g.LocMunca;
                Sume(r, total: false);
                rand++;
            }
            ws.Cell(rand, 3).Value = g.Total.Nume;
            Sume(g.Total, total: true);
            ws.Range(rand, 1, rand, ultima).Style.Font.Bold = true;
            rand++;
        }
        ws.Cell(rand, 3).Value = stat.Total.Nume;
        Sume(stat.Total, total: true);
        var general = ws.Range(rand, 1, rand, ultima);
        general.Style.Font.Bold = true;
        general.Style.Border.TopBorder = XLBorderStyleValues.Thin;

        ws.Columns(1, 2).Width = 7;
        ws.Column(3).Width = 30;
        ws.Columns(4, 5).Width = 24;
        ws.Columns(fixe.Length + 1, ultima).Width = 12;
        ws.Row(cap).Height = 32;
        ws.SheetView.FreezeRows(cap);
        ws.SheetView.FreezeColumns(3);
        ws.PageSetup.PageOrientation = XLPageOrientation.Landscape;
        ws.PageSetup.FitToPages(1, 0);
        ws.PageSetup.SetRowsToRepeatAtTop(cap, cap);

        using var flux = new MemoryStream();
        wb.SaveAs(flux);
        return flux.ToArray();
    }
}
