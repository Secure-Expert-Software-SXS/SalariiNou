using System.Globalization;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using Salarii.Domeniu;

namespace Salarii.Servicii.ImportExcel;

/// <summary>O greșeală din fișierul Excel: unde (foaia, rândul, coloana) și ce e greșit, în cuvintele utilizatorului.</summary>
/// <param name="Rand">Numărul rândului, ca în Excel (gol = toată foaia sau tot fișierul).</param>
public sealed record ProblemaImportExcel(string Foaie, int? Rand, string? Coloana, string Mesaj);

/// <summary>Fișierul nu se poate citi deloc (nu e Excel, e stricat): mesajul se arată ca atare.</summary>
public sealed class FisierExcelInvalidException(string mesaj) : Exception(mesaj);

/// <summary>Deschiderea unui fișier Excel primit de la utilizator.</summary>
public static class ExcelPrimit
{
    /// <summary>Cât ocupă cel mult fișierul despachetat (un model completat pentru un spital mare are câțiva MB).</summary>
    public const long MarimeDespachetataMaxima = 200L << 20;

    private const int FisiereMaxime = 2_000;

    private const string NuSePoateCiti = "Fișierul nu se poate citi ca fișier Excel (.xlsx). Folosiți modelul descărcat din " +
        "program și salvați-l din Excel ca „Registru de lucru Excel (*.xlsx)”.";

    /// <summary>
    /// Un fișier .xlsx e o arhivă ZIP: înainte de a-l deschide se verifică cât ar ocupa despachetat, ca un fișier mic care
    /// se umflă la gigaocteți să nu oprească programul pentru toți (auditul, S4).
    /// </summary>
    public static XLWorkbook Deschide(Stream fisier)
    {
        long inceput = fisier.CanSeek ? fisier.Position : 0;
        try
        {
            using (var zip = new System.IO.Compression.ZipArchive(fisier, System.IO.Compression.ZipArchiveMode.Read, leaveOpen: true))
            {
                long total = 0;
                if (zip.Entries.Count > FisiereMaxime)
                {
                    throw new FisierExcelInvalidException(NuSePoateCiti);
                }
                foreach (var e in zip.Entries)
                {
                    total += e.Length;
                    if (e.Length < 0 || total > MarimeDespachetataMaxima)
                    {
                        throw new FisierExcelInvalidException(
                            $"Fișierul Excel e prea mare (despachetat ar avea peste {MarimeDespachetataMaxima >> 20} MB). Trimiteți doar modelul completat.");
                    }
                }
            }
            if (fisier.CanSeek)
            {
                fisier.Position = inceput;
            }
            return new XLWorkbook(fisier);
        }
        catch (Exception e) when (e is not (OutOfMemoryException or FisierExcelInvalidException))
        {
            throw new FisierExcelInvalidException(NuSePoateCiti);
        }
    }
}

/// <summary>Un rând al unei foi: valorile după titlul coloanei, cu greșelile notate pe loc.</summary>
public sealed partial class RandCitit
{
    private readonly FoaieCitita _foaie;
    private readonly IXLRow _rand;

    internal RandCitit(FoaieCitita foaie, IXLRow rand)
    {
        _foaie = foaie;
        _rand = rand;
    }

    public int Numar => _rand.RowNumber();

    public void Problema(string coloana, string mesaj) => _foaie.Probleme.Add(new ProblemaImportExcel(_foaie.Model.Nume, Numar, coloana, mesaj));

    private IXLCell? Celula(string coloana) => _foaie.Coloane.TryGetValue(coloana, out int c) ? _rand.Cell(c) : null;

    public bool EGol(string coloana) => Text(coloana).Length == 0;

    /// <summary>Textul celulei, cu spațiile strânse (un număr devine text fără zecimale inutile, ex. un CNP scris ca număr).</summary>
    public string Text(string coloana)
    {
        var c = Celula(coloana);
        if (c is null || c.IsEmpty())
        {
            return "";
        }
        string t = c.DataType switch
        {
            XLDataType.Number => c.GetDouble().ToString("0.##########", CultureInfo.InvariantCulture),
            XLDataType.DateTime => c.GetDateTime().ToString("dd.MM.yyyy", CultureInfo.InvariantCulture),
            XLDataType.Boolean => c.GetBoolean() ? "Da" : "Nu",
            _ => c.GetFormattedString(),
        };
        return string.Join(' ', t.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }

    public string? Obligatoriu(string coloana, string mesaj)
    {
        string t = Text(coloana);
        if (t.Length == 0)
        {
            Problema(coloana, mesaj);
            return null;
        }
        return t;
    }

    /// <summary>Un număr: din celulă numerică sau din text („36.000”, „1 234,50”, „4325”).</summary>
    public decimal? Suma(string coloana, bool obligatoriu, string? mesajGol = null)
    {
        var c = Celula(coloana);
        if (c is null || c.IsEmpty() || (c.DataType == XLDataType.Text && c.GetString().Trim().Length == 0))
        {
            if (obligatoriu)
            {
                Problema(coloana, mesajGol ?? $"Completați coloana „{coloana}”.");
            }
            return null;
        }
        if (c.DataType == XLDataType.Number)
        {
            return Math.Round((decimal)c.GetDouble(), 6);
        }
        string t = Text(coloana).Replace(" ", "").Replace("lei", "", StringComparison.OrdinalIgnoreCase);
        if (t.Contains(','))
        {
            t = t.Replace(".", "").Replace(',', '.');
        }
        else if (Mii().IsMatch(t))
        {
            t = t.Replace(".", "");
        }
        if (decimal.TryParse(t, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var v))
        {
            return v;
        }
        Problema(coloana, $"„{Text(coloana)}” nu e un număr.");
        return null;
    }

    public long? Intreg(string coloana, bool obligatoriu, string? mesajGol = null)
    {
        var v = Suma(coloana, obligatoriu, mesajGol);
        if (v is null)
        {
            return null;
        }
        if (v != Math.Truncate(v.Value) || v < long.MinValue || v > long.MaxValue)
        {
            Problema(coloana, $"„{Text(coloana)}” trebuie să fie un număr întreg.");
            return null;
        }
        return (long)v.Value;
    }

    public DateOnly? Data(string coloana, bool obligatoriu, string? mesajGol = null)
    {
        var c = Celula(coloana);
        if (c is null || EGol(coloana))
        {
            if (obligatoriu)
            {
                Problema(coloana, mesajGol ?? $"Completați coloana „{coloana}”.");
            }
            return null;
        }
        if (c.DataType == XLDataType.DateTime)
        {
            return DateOnly.FromDateTime(c.GetDateTime());
        }
        if (c.DataType == XLDataType.Number && c.GetDouble() is >= 1 and < 2958466)
        {
            return DateOnly.FromDateTime(DateTime.FromOADate(c.GetDouble()));
        }
        string t = Text(coloana);
        string[] formate = ["d.M.yyyy", "d/M/yyyy", "d-M-yyyy", "yyyy-M-d"];
        if (DateOnly.TryParseExact(t, formate, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d))
        {
            return d;
        }
        Problema(coloana, $"„{t}” nu e o dată; scrieți-o ca zz.ll.aaaa (ex. 15.03.2012).");
        return null;
    }

    /// <summary>O lună („08.2026”, „8.2026”, „2026-08” sau o dată din lună): prima ei zi.</summary>
    public DateOnly? Luna(string coloana, bool obligatoriu)
    {
        var c = Celula(coloana);
        if (c is null || EGol(coloana))
        {
            if (obligatoriu)
            {
                Problema(coloana, $"Completați coloana „{coloana}”.");
            }
            return null;
        }
        if (c.DataType == XLDataType.DateTime)
        {
            var d = c.GetDateTime();
            return new DateOnly(d.Year, d.Month, 1);
        }
        // „10.2020” scris într-o celulă numerică devine 10,202: cu patru zecimale se reface.
        string t = c.DataType == XLDataType.Number ? c.GetDouble().ToString("0.0000", CultureInfo.InvariantCulture) : Text(coloana);
        string[] formate = ["M.yyyy", "M/yyyy", "M-yyyy", "yyyy-M", "d.M.yyyy"];
        if (DateTime.TryParseExact(t, formate, CultureInfo.InvariantCulture, DateTimeStyles.None, out var l))
        {
            return new DateOnly(l.Year, l.Month, 1);
        }
        Problema(coloana, $"„{Text(coloana)}” nu e o lună; scrieți-o ca ll.aaaa (ex. 08.2026).");
        return null;
    }

    /// <summary>Da sau Nu; gol = valoarea implicită.</summary>
    public bool DaNu(string coloana, bool valoareImplicita)
    {
        string t = ModelExcel.Cheie(Text(coloana));
        switch (t)
        {
            case "":
                return valoareImplicita;
            case "da" or "d" or "x" or "1" or "true" or "adevarat":
                return true;
            case "nu" or "n" or "0" or "false" or "fals":
                return false;
            default:
                Problema(coloana, $"Scrieți Da sau Nu (nu „{Text(coloana)}”).");
                return valoareImplicita;
        }
    }

    /// <summary>O valoare dintr-o listă, recunoscută fără diacritice și fără deosebire de litere mari/mici.</summary>
    public T? DinLista<T>(string coloana, IReadOnlyDictionary<string, T> lista, string numeLista, bool obligatoriu, string? mesajGol = null)
    {
        string t = Text(coloana);
        if (t.Length == 0)
        {
            if (obligatoriu)
            {
                Problema(coloana, mesajGol ?? $"Alegeți {numeLista.ToLowerInvariant()} din listă.");
            }
            return default;
        }
        if (lista.TryGetValue(ModelExcel.Cheie(t), out var v))
        {
            return v;
        }
        Problema(coloana, $"„{t}” nu e în lista „{numeLista}”.");
        return default;
    }

    [GeneratedRegex(@"^-?\d{1,3}(\.\d{3})+$")]
    private static partial Regex Mii();
}

/// <summary>O foaie a fișierului: coloanele găsite după titlu și rândurile completate.</summary>
public sealed class FoaieCitita
{
    public FoaieModel Model { get; }
    internal IXLWorksheet? Ws { get; }
    internal Dictionary<string, int> Coloane { get; } = [];
    internal List<ProblemaImportExcel> Probleme { get; }

    private FoaieCitita(FoaieModel model, IXLWorksheet? ws, List<ProblemaImportExcel> probleme)
    {
        Model = model;
        Ws = ws;
        Probleme = probleme;
    }

    /// <summary>Cel mult atâtea rânduri se citesc dintr-o foaie (un spital mare are ~1.500 de contracte).</summary>
    public const int RanduriMaxime = 20_000;

    public static FoaieCitita Deschide(XLWorkbook wb, FoaieModel model, List<ProblemaImportExcel> probleme, bool obligatorie)
    {
        var ws = wb.Worksheets.FirstOrDefault(w => ModelExcel.Cheie(w.Name) == ModelExcel.Cheie(model.Nume));
        var f = new FoaieCitita(model, ws, probleme);
        if (ws is null)
        {
            if (obligatorie)
            {
                probleme.Add(new ProblemaImportExcel(model.Nume, null, null,
                    $"Fișierul nu are foaia „{model.Nume}”. Folosiți modelul descărcat din program."));
            }
            return f;
        }
        var titluri = model.Coloane.ToDictionary(c => ModelExcel.Cheie(c.Titlu), c => c.Titlu);
        foreach (var cap in ws.Row(1).CellsUsed())
        {
            if (titluri.TryGetValue(ModelExcel.Cheie(cap.GetFormattedString()), out var titlu) && !f.Coloane.ContainsKey(titlu))
            {
                f.Coloane[titlu] = cap.Address.ColumnNumber;
            }
        }
        bool areRanduri = f.Randuri().Any();
        foreach (var c in model.Coloane.Where(c => c.Obligatorie && !f.Coloane.ContainsKey(c.Titlu)))
        {
            if (areRanduri || obligatorie)
            {
                probleme.Add(new ProblemaImportExcel(model.Nume, 1, c.Titlu,
                    $"Foaia „{model.Nume}” nu are coloana „{c.Titlu}”. Nu schimbați titlurile coloanelor din model."));
            }
        }
        return f;
    }

    /// <summary>Rândurile cu cel puțin o valoare în coloanele modelului (cele goale se sar).</summary>
    public IEnumerable<RandCitit> Randuri()
    {
        if (Ws is null || Coloane.Count == 0)
        {
            yield break;
        }
        int ultimul = Math.Min(Ws.LastRowUsed()?.RowNumber() ?? 1, RanduriMaxime + 1);
        for (int r = 2; r <= ultimul; r++)
        {
            var rand = Ws.Row(r);
            if (Coloane.Values.Any(c => !rand.Cell(c).IsEmpty() && rand.Cell(c).GetFormattedString().Trim().Length > 0))
            {
                yield return new RandCitit(this, rand);
            }
        }
    }
}
