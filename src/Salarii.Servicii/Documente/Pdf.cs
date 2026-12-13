using System.Globalization;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;

namespace Salarii.Servicii.Documente;

/// <summary>Ce au în comun documentele PDF: fontul, mărimea paginii, antetul cu spitalul, numerele în formatul românesc.</summary>
internal static class Pdf
{
    public static readonly CultureInfo Ro = CultureInfo.GetCultureInfo("ro-RO");

    /// <summary>Un document cu o singură secțiune, A4, cu stilurile de bază.</summary>
    public static (Document Document, Section Sectiune) Nou(string titlu, bool orizontal, double marimeLitera = 8)
    {
        FonturiPdf.Instaleaza();
        var d = new Document();
        d.Info.Title = titlu;
        d.Info.Author = "Salarii";
        var normal = d.Styles[StyleNames.Normal]!;
        normal.Font.Name = FonturiPdf.Familie;
        normal.Font.Size = marimeLitera;
        var s = d.AddSection();
        s.PageSetup = d.DefaultPageSetup.Clone();
        // A4 dat prin dimensiuni: pagina orizontală e 297 × 210 mm (cu Orientation.Landscape MigraDoc o lasă verticală).
        s.PageSetup.Orientation = Orientation.Portrait;
        s.PageSetup.PageWidth = Unit.FromMillimeter(orizontal ? 297 : 210);
        s.PageSetup.PageHeight = Unit.FromMillimeter(orizontal ? 210 : 297);
        s.PageSetup.TopMargin = Unit.FromMillimeter(orizontal ? 28 : 15);
        s.PageSetup.BottomMargin = Unit.FromMillimeter(14);
        s.PageSetup.LeftMargin = Unit.FromMillimeter(12);
        s.PageSetup.RightMargin = Unit.FromMillimeter(12);
        s.PageSetup.HeaderDistance = Unit.FromMillimeter(10);
        s.PageSetup.FooterDistance = Unit.FromMillimeter(7);
        return (d, s);
    }

    public static byte[] Randeaza(Document d)
    {
        var r = new PdfDocumentRenderer { Document = d };
        r.RenderDocument();
        using var flux = new MemoryStream();
        r.PdfDocument.Save(flux, false);
        return flux.ToArray();
    }

    /// <summary>„Pagina 2 din 7”, aliniat la dreapta.</summary>
    public static void AdaugaPagina(Paragraph p)
    {
        p.AddText("Pagina ");
        p.AddPageField();
        p.AddText(" din ");
        p.AddNumPagesField();
    }

    /// <summary>Lei în formatul românesc (1.234 sau 1.234,50); gol pentru 0 când <paramref name="golLaZero"/>.</summary>
    public static string Lei(decimal v, bool golLaZero = true) =>
        v == 0 && golLaZero ? "" : v.ToString(v == decimal.Truncate(v) ? "#,##0" : "#,##0.00", Ro);

    /// <summary>Un număr de zile sau ore (fără zecimale inutile).</summary>
    public static string Numar(decimal v, bool golLaZero = true) =>
        v == 0 && golLaZero ? "" : v.ToString("0.##", Ro);

    /// <summary>„septembrie 2026”.</summary>
    public static string Luna(DateOnly luna) => luna.ToString("MMMM yyyy", Ro);

    public static Table Tabel(Section s, params double[] latimiMm)
    {
        var t = s.AddTable();
        foreach (double l in latimiMm)
        {
            t.AddColumn(Unit.FromMillimeter(l));
        }
        return t;
    }

    public static Paragraph Text(Cell c, string text, bool aldin = false, ParagraphAlignment aliniere = ParagraphAlignment.Left)
    {
        // Un text pe mai multe rânduri („\n”) se scrie cu treceri la rând nou.
        var p = c.AddParagraph();
        var linii = text.Split('\n');
        for (int i = 0; i < linii.Length; i++)
        {
            if (i > 0)
            {
                p.AddLineBreak();
            }
            p.AddText(linii[i]);
        }
        p.Format.Alignment = aliniere;
        if (aldin)
        {
            p.Format.Font.Bold = true;
        }
        return p;
    }
}
