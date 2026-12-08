using ClosedXML.Excel;
using Salarii.Servicii.ImportExcel;
using A = Salarii.Servicii.ImportExcel.ModelExcel.Angajati;

namespace Salarii.Teste.MultiSpital;

/// <summary>
/// Modelul Excel al importului, completat ca de un spital: două funcții, un loc de muncă, trei contracte (al treilea e
/// cumulul celei de-a doua persoane, doar gărzi), un spor, un copil în întreținere și două luni de venituri anterioare.
/// Persoane inventate; CNP-urile au doar cifra de control corectă.
/// </summary>
internal static class ExcelImportTest
{
    public const string CnpA = "1780312400213", CnpB = "2850519400221", CnpCopil = "5150904400236";
    public const string Card = "4000123412349999";

    public static void Scrie(IXLWorksheet ws, int rand, params (string Coloana, XLCellValue Valoare)[] valori)
    {
        var coloane = ws.Row(1).CellsUsed().ToDictionary(c => ModelExcel.Cheie(c.GetString()), c => c.Address.ColumnNumber);
        foreach (var (coloana, valoare) in valori)
        {
            ws.Cell(rand, coloane[ModelExcel.Cheie(coloana)]).Value = valoare;
        }
    }

    /// <summary>Prima valoare din lista de alegere a modelului (foaia ascunsă „Liste”) care îndeplinește condiția.</summary>
    public static string DinLista(XLWorkbook wb, string lista, Func<string, bool>? conditie = null)
    {
        var ws = wb.Worksheet("Liste");
        int col = ws.Row(1).CellsUsed().Single(c => c.GetString() == lista).Address.ColumnNumber;
        return ws.Column(col).CellsUsed().Skip(1).Select(c => c.GetString()).First(v => conditie?.Invoke(v) ?? true);
    }

    /// <param name="spor">Sporul dat mărcii 101 (gol = fără sporuri).</param>
    public static byte[] Completeaza(byte[] model, string? spor, Action<XLWorkbook>? schimba = null)
    {
        using var wb = new XLWorkbook(new MemoryStream(model));
        string regim = DinLista(wb, ModelExcel.ListaRegimuri, r => r.EndsWith("8 ore", StringComparison.Ordinal));
        string banca = DinLista(wb, ModelExcel.ListaBanci);

        var f = wb.Worksheet(ModelExcel.FoaieFunctii.Nume);
        Scrie(f, 2, (ModelExcel.Functii.Denumirea, "Asistent medical"), (ModelExcel.Functii.Oug63, "Asistenți și tehnicieni"));
        Scrie(f, 3, (ModelExcel.Functii.Denumirea, "Medic primar"), (ModelExcel.Functii.Studii, "Da"),
            (ModelExcel.Functii.Oug63, "Medici primari și specialiști"));
        Scrie(wb.Worksheet(ModelExcel.FoaieLocuri.Nume), 2, (ModelExcel.Locuri.Denumirea, "Secția Chirurgie"), (ModelExcel.Locuri.Ordinea, "01"));

        var a = wb.Worksheet(ModelExcel.FoaieAngajati.Nume);
        // Locul de muncă scris fără diacritice și funcția cu litere mari: se recunosc.
        Scrie(a, 2, (A.Marca, 101), (A.Cnp, CnpA), (A.Nume, "POPESCU"), (A.Prenume, "Ion"), (A.DataAngajarii, new DateTime(2010, 1, 15)),
            (A.Functia, "ASISTENT MEDICAL"), (A.Locul, "Sectia Chirurgie"), (A.Regimul, regim), (A.Salariul, 6000), (A.VechimeAni, 16),
            (A.Banca, banca), (A.Contul, Card));
        Scrie(a, 3, (A.Marca, 102), (A.Cnp, CnpB), (A.Nume, "IONESCU"), (A.Prenume, "Maria"), (A.DataAngajarii, "01.03.2018"),
            (A.Functia, "Medic primar"), (A.Locul, "Secția Chirurgie"), (A.Regimul, regim), (A.Salariul, "9.000"), (A.VechimeAni, 8),
            (A.VechimeLuni, 4));
        Scrie(a, 4, (A.Marca, 103), (A.Cnp, CnpB), (A.Nume, "IONESCU"), (A.Prenume, "Maria"), (A.DataAngajarii, new DateTime(2020, 6, 1)),
            (A.Functia, "Medic primar"), (A.Locul, "Secția Chirurgie"), (A.Regimul, regim), (A.Salariul, 0), (A.Felul, "Doar gărzi"),
            (A.FunctiaDeBaza, "Nu"), (A.VechimeAni, 8), (A.VechimeLuni, 4));

        if (spor is not null)
        {
            Scrie(wb.Worksheet(ModelExcel.FoaieSporuri.Nume), 2, (ModelExcel.Sporuri.Marca, 101), (ModelExcel.Sporuri.Sporul, spor));
        }
        // Copilul e scris la marca de cumul: merge pe persoană.
        Scrie(wb.Worksheet(ModelExcel.FoaieIntretinere.Nume), 2, (ModelExcel.Intretinere.Marca, 103), (ModelExcel.Intretinere.Nume, "IONESCU"),
            (ModelExcel.Intretinere.Prenume, "Copil"), (ModelExcel.Intretinere.Cnp, CnpCopil), (ModelExcel.Intretinere.Ruda, "Copil"),
            (ModelExcel.Intretinere.LaScoala, "Da"));
        var v = wb.Worksheet(ModelExcel.FoaieVenituri.Nume);
        Scrie(v, 2, (ModelExcel.Venituri.Marca, 101), (ModelExcel.Venituri.Luna, "08.2026"), (ModelExcel.Venituri.SalariulDeBaza, 6900),
            (ModelExcel.Venituri.VenitulBrut, 7200), (ModelExcel.Venituri.ZileLucratoare, 21), (ModelExcel.Venituri.ZileLucrate, 16),
            (ModelExcel.Venituri.ZileCo, 5));
        Scrie(v, 3, (ModelExcel.Venituri.Marca, 101), (ModelExcel.Venituri.Luna, "07.2026"), (ModelExcel.Venituri.SalariulDeBaza, 6900),
            (ModelExcel.Venituri.VenitulBrut, 7100), (ModelExcel.Venituri.ZileLucratoare, 23), (ModelExcel.Venituri.ZileLucrate, 23));

        schimba?.Invoke(wb);
        using var flux = new MemoryStream();
        wb.SaveAs(flux);
        return flux.ToArray();
    }
}
