using System.Data;
using System.Globalization;
using System.IO.Compression;
using System.Text;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Salarii.Date;
using Salarii.Domeniu;

namespace Salarii.Servicii;

/// <summary>Ce conține arhiva de export.</summary>
/// <param name="Tabele">Câte tabele are dosarul cu datele complete.</param>
/// <param name="Randuri">Câte rânduri au, cu totul.</param>
/// <param name="Luni">Lunile cu stat de plată (calculate).</param>
public sealed record ContinutExport(int Tabele, long Randuri, int Persoane, int Contracte, List<DateOnly> Luni);

/// <summary>
/// Exportul complet al datelor unui spital, la încetarea contractului (GDPR): o arhivă ZIP cu toate datele, tabel cu
/// tabel (CSV, ca să le poată citi orice alt program), angajații într-un fișier Excel și statul de plată al fiecărei
/// luni calculate (PDF și Excel). CNP-urile sunt în clar: sunt datele spitalului. Arhiva nu se păstrează la noi.
/// </summary>
public sealed class ExportSpital(SalariiDbContext db, ProtectieCnp protectie, SpitalCatalogD112 spital)
{
    public const string DosarDate = "1 Date complete (CSV)";
    public const string FisierAngajati = "2 Angajati.xlsx";
    public const string DosarState = "3 State de plata";
    private const string SufixCriptat = "_criptat";
    private const string SufixAmprenta = "_amprenta";
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public ContinutExport Scrie(Stream iesire)
    {
        using var zip = new ZipArchive(iesire, ZipArchiveMode.Create, leaveOpen: true);
        var (tabele, randuri) = ScrieTabele(zip);
        var (persoane, contracte) = ScrieAngajati(zip);
        var luni = ScrieState(zip);
        var continut = new ContinutExport(tabele, randuri, persoane, contracte, luni);
        ScrieText(zip, "CITESTE-MA.txt", Descriere(continut));
        return continut;
    }

    private string Descriere(ContinutExport c)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Datele spitalului: {spital.Denumire} (CUI {spital.Cui})");
        sb.AppendLine($"Exportate pe {DateTime.Now:dd.MM.yyyy HH:mm}, din programul de salarizare.");
        sb.AppendLine();
        sb.AppendLine("Arhiva conține date personale (inclusiv CNP-uri): păstrați-o în siguranță, ca pe statele de plată.");
        sb.AppendLine();
        sb.AppendLine($"{DosarDate}/");
        sb.AppendLine($"  Toate datele spitalului, câte un fișier pe tabel ({c.Tabele} tabele, {c.Randuri:N0} rânduri).");
        sb.AppendLine("  Format CSV (UTF-8, virgulă între coloane, prima linie = numele coloanelor); se deschid în Excel sau");
        sb.AppendLine("  se pot încărca în alt program. Datele sunt în formatul AAAA-LL-ZZ, sumele cu punct zecimal.");
        sb.AppendLine("  CNP-urile sunt în clar, în coloanele „cnp”, „cnp_copil” și „cnp_decedat”.");
        sb.AppendLine("  jurnal_audit.csv: toate modificările făcute în program (cine, când, ce).");
        sb.AppendLine();
        sb.AppendLine($"{FisierAngajati}");
        sb.AppendLine($"  Angajații ({c.Persoane} persoane, {c.Contracte} contracte), cu marca, CNP-ul, funcția și datele contractului.");
        sb.AppendLine();
        sb.AppendLine($"{DosarState}/");
        sb.AppendLine(c.Luni.Count == 0
            ? "  Nu există nicio lună calculată."
            : $"  Statul de plată al fiecărei luni calculate, în PDF și în Excel ({c.Luni.Count} luni, " +
              $"de la {c.Luni[0]:MM.yyyy} la {c.Luni[^1]:MM.yyyy}).");
        sb.AppendLine();
        sb.AppendLine("Statele de plată se păstrează 50 de ani (obligația unității, nu a programului).");
        return sb.ToString();
    }

    private static void ScrieText(ZipArchive zip, string cale, string text)
    {
        using var w = new StreamWriter(zip.CreateEntry(cale, CompressionLevel.Optimal).Open(), new UTF8Encoding(true));
        w.Write(text.ReplaceLineEndings("\r\n"));
    }

    private static void ScrieOcteti(ZipArchive zip, string cale, byte[] continut)
    {
        using var s = zip.CreateEntry(cale, CompressionLevel.Optimal).Open();
        s.Write(continut);
    }

    // ---- Datele complete, tabel cu tabel.

    private (int Tabele, long Randuri) ScrieTabele(ZipArchive zip)
    {
        var conexiune = (NpgsqlConnection)db.Database.GetDbConnection();
        bool deschisa = conexiune.State == ConnectionState.Open;
        if (!deschisa)
        {
            conexiune.Open();
        }
        try
        {
            var tabele = new List<string>();
            using (var cmd = new NpgsqlCommand(
                "select table_name from information_schema.tables where table_schema = 'public' and table_type = 'BASE TABLE' " +
                "and table_name <> '__EFMigrationsHistory' order by table_name", conexiune))
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    tabele.Add(r.GetString(0));
                }
            }
            long randuri = 0;
            foreach (var t in tabele)
            {
                randuri += ScrieTabel(zip, conexiune, t);
            }
            return (tabele.Count, randuri);
        }
        finally
        {
            if (!deschisa)
            {
                conexiune.Close();
            }
        }
    }

    private long ScrieTabel(ZipArchive zip, NpgsqlConnection conexiune, string tabel)
    {
        using var cmd = new NpgsqlCommand($"select * from \"{tabel}\" order by 1", conexiune);
        using var r = cmd.ExecuteReader();
        var coloane = Enumerable.Range(0, r.FieldCount)
            .Where(i => !r.GetName(i).EndsWith(SufixAmprenta, StringComparison.Ordinal))
            .ToList();
        using var w = new StreamWriter(zip.CreateEntry($"{DosarDate}/{tabel}.csv", CompressionLevel.Optimal).Open(), new UTF8Encoding(true));
        w.Write(string.Join(",", coloane.Select(i => Camp(Nume(r.GetName(i))))));
        w.Write("\r\n");
        long n = 0;
        while (r.Read())
        {
            w.Write(string.Join(",", coloane.Select(i => Camp(Valoare(r, i)))));
            w.Write("\r\n");
            n++;
        }
        return n;
    }

    /// <summary>„cnp_criptat” se scrie „cnp” (valoarea e decriptată).</summary>
    private static string Nume(string coloana) =>
        coloana.EndsWith(SufixCriptat, StringComparison.Ordinal) ? coloana[..^SufixCriptat.Length] : coloana;

    private string Valoare(NpgsqlDataReader r, int i)
    {
        if (r.IsDBNull(i))
        {
            return "";
        }
        if (r.GetName(i).EndsWith(SufixCriptat, StringComparison.Ordinal))
        {
            var octeti = (byte[])r.GetValue(i);
            return octeti.Length == 0 ? "" : protectie.Decripteaza(octeti);
        }
        return r.GetDataTypeName(i) switch
        {
            "date" => r.GetFieldValue<DateOnly>(i).ToString("yyyy-MM-dd", Inv),
            "boolean" => r.GetBoolean(i) ? "true" : "false",
            _ => r.GetValue(i) switch
            {
                DateTime d => d.ToString("yyyy-MM-dd HH:mm:ss", Inv),
                DateTimeOffset d => d.ToString("yyyy-MM-dd HH:mm:ssK", Inv),
                byte[] b => Convert.ToBase64String(b),
                IFormattable f => f.ToString(null, Inv),
                string t => FaraFormula(t),
                var v => FaraFormula(v.ToString() ?? ""),
            },
        };
    }

    /// <summary>
    /// Un text care începe cu = + - @ ar fi luat de Excel drept formulă la deschiderea fișierului CSV (ex. un nume de
    /// sindicat „=HYPERLINK(...)”): primește un apostrof în față, ca Excel să-l arate ca text (auditul, M-6). Numerele și
    /// datele nu trec pe aici.
    /// </summary>
    internal static string FaraFormula(string t) =>
        t.Length > 0 && t[0] is '=' or '+' or '-' or '@' or '\t' or '\r' ? "'" + t : t;

    /// <summary>Un câmp CSV: între ghilimele dacă are virgulă, ghilimele sau rând nou.</summary>
    private static string Camp(string s) =>
        s.IndexOfAny([',', '"', '\n', '\r']) >= 0 ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;

    // ---- Angajații, în Excel.

    private (int Persoane, int Contracte) ScrieAngajati(ZipArchive zip)
    {
        var persoane = db.Persoane.AsNoTracking().ToDictionary(p => p.Id);
        var contracte = db.Contracte.AsNoTracking().Include(c => c.Incadrari).OrderBy(c => c.Marca).ToList();
        var functii = db.Functii.AsNoTracking().ToDictionary(f => f.Id, f => f.Denumire.Trim());
        var locuri = db.LocuriMunca.AsNoTracking().ToDictionary(x => x.Id, x => x.Denumire.Trim());
        var azi = DateOnly.FromDateTime(DateTime.Today);

        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("Angajați");
        string[] titluri = ["Marca", "Numele", "Prenumele", "CNP", "Nr. contract", "Tipul contractului", "Funcția de bază / cumul",
            "Data angajării", "Data încetării", "Funcția", "Locul de muncă", "Contul (IBAN)"];
        for (int j = 0; j < titluri.Length; j++)
        {
            ws.Cell(1, j + 1).Value = titluri[j];
        }
        ws.Row(1).Style.Font.Bold = true;
        int rand = 2;
        foreach (var c in contracte)
        {
            var p = persoane[c.PersoanaId];
            var inc = LuniSpital.IncadrareLa(c, c.DataIncetare is { } sf && sf < azi ? sf : azi);
            string functie = inc?.FunctieId is { } f && functii.TryGetValue(f, out var df) ? df : inc?.DenumireFunctie.Trim() ?? "";
            string loc = inc?.LocMuncaId is { } l && locuri.TryGetValue(l, out var dl) ? dl : "";
            ws.Cell(rand, 1).Value = c.Marca;
            ws.Cell(rand, 2).Value = p.Nume.Trim();
            ws.Cell(rand, 3).Value = p.Prenume.Trim();
            ws.Cell(rand, 4).Value = p.CnpCriptat.Length == 0 ? "" : protectie.Decripteaza(p.CnpCriptat);
            ws.Cell(rand, 4).Style.NumberFormat.Format = "@";
            ws.Cell(rand, 5).Value = c.NrContract;
            ws.Cell(rand, 6).Value = c.TipContract.Trim();
            ws.Cell(rand, 7).Value = c.TipLocMunca.Trim();
            if (c.DataAngajare is { } da)
            {
                ws.Cell(rand, 8).Value = da.ToDateTime(TimeOnly.MinValue);
            }
            if (c.DataIncetare is { } di)
            {
                ws.Cell(rand, 9).Value = di.ToDateTime(TimeOnly.MinValue);
            }
            ws.Cell(rand, 10).Value = functie;
            ws.Cell(rand, 11).Value = loc;
            ws.Cell(rand, 12).Value = c.NrCard.Trim();
            rand++;
        }
        ws.Range(2, 8, Math.Max(rand - 1, 2), 9).Style.DateFormat.Format = "dd.mm.yyyy";
        ws.SheetView.FreezeRows(1);
        ws.Columns().AdjustToContents(1, Math.Min(rand, 200));
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        ScrieOcteti(zip, FisierAngajati, ms.ToArray());
        return (persoane.Count, contracte.Count);
    }

    // ---- Statele de plată, pe luni.

    private List<DateOnly> ScrieState(ZipArchive zip)
    {
        var luni = db.Rezultate.AsNoTracking().Select(r => r.Luna).Distinct().OrderBy(l => l).ToList();
        var documente = new ServiciuDocumente(db, protectie, spital);
        foreach (var l in luni)
        {
            string nume = $"{DosarState}/{l:yyyy-MM} Stat de plata";
            ScrieOcteti(zip, nume + ".pdf", documente.StatPdf(l).Continut);
            ScrieOcteti(zip, nume + ".xlsx", documente.StatExcel(l).Continut);
        }
        return luni;
    }
}
