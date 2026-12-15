using ClosedXML.Excel;
using MigraDoc.DocumentObjectModel;
using Salarii.Domeniu;
using Salarii.Servicii.Documente;
using static Salarii.Servicii.Documente.Pdf;

namespace Salarii.Servicii.Contabilitate;

/// <summary>Un rând al notei unei luni: sumele adunate ale rândului din definiție.</summary>
public sealed record LinieNota(int Nr, string Explicatie, string ContDebit, string ContCredit, string ArticolBugetar, decimal Suma);

/// <summary>Nota pentru tot spitalul sau pentru un loc de muncă.</summary>
public sealed record NotaParte(string Titlu, List<LinieNota> Linii, decimal Total);

/// <param name="Probleme">
/// Sume ale lunii care nu sunt în niciun rând al notei sau sunt în mai multe (s-ar înregistra de două ori).
/// </param>
public sealed record NotaContabilaLuna(DateOnly Luna, DateTimeOffset DataCalcul, string Filtru, NotaParte Total, List<NotaParte> PeLocuri,
    List<string> Probleme);

/// <summary>
/// Nota contabilă de salarii a unei luni, din rândurile definite de spital (<see cref="RandNotaContabila"/>) și sumele
/// lunii pe contracte. Se face pentru tot spitalul și pentru fiecare loc de muncă (ca programul vechi, care o păstra pe
/// secții în NoteContabile_Valori); contribuțiile spitalului sunt deja împărțite pe contracte, deci totalul e suma
/// locurilor de muncă. Rândurile cu 0 lei nu apar.
/// Sursa: legacy/progs/notecontabile_generarenc_prg.prg.txt.
/// </summary>
public static class NotaContabila
{
    public static NotaContabilaLuna Din(LunaContabila luna, IReadOnlyList<RandNotaContabila> definitie, IReadOnlyList<ContractLuna> contracte,
        string filtru)
    {
        var randuri = definitie.Where(r => r.Activ).OrderBy(r => r.Ordine).ThenBy(r => r.Id).ToList();
        var explicite = randuri.SelectMany(r => r.Sume).Where(c => c is not (SumeNota.ToateSporurile or SumeNota.ToateRetinerile)).ToHashSet();
        // Codurile fiecărui rând, cu „toate sporurile / reținerile” înlocuite de cele care nu sunt alese explicit.
        bool InRand(RandNotaContabila r, string cod) =>
            r.Sume.Contains(cod)
            || (cod.StartsWith(SumeNota.PrefixSpor, StringComparison.Ordinal) && !explicite.Contains(cod) && r.Sume.Contains(SumeNota.ToateSporurile))
            || (cod.StartsWith(SumeNota.PrefixRetinere, StringComparison.Ordinal) && !explicite.Contains(cod) && r.Sume.Contains(SumeNota.ToateRetinerile));

        var peContract = contracte.Select(c => (Contract: c, Sume: SumeNota.PeContract(c, luna.HranaInBrut))).ToList();
        NotaParte Parte(string titlu, IEnumerable<Dictionary<string, decimal>> sume)
        {
            var total = new Dictionary<string, decimal>();
            foreach (var (cod, suma) in sume.SelectMany(x => x))
            {
                total[cod] = total.GetValueOrDefault(cod) + suma;
            }
            var linii = new List<LinieNota>();
            foreach (var r in randuri)
            {
                decimal s = total.Where(x => InRand(r, x.Key)).Sum(x => x.Value);
                if (s != 0)
                {
                    linii.Add(new LinieNota(linii.Count + 1, r.Explicatie, r.ContDebit, r.ContCredit, r.ArticolBugetar, s));
                }
            }
            return new NotaParte(titlu, linii, linii.Sum(l => l.Suma));
        }

        var totalSpital = Parte(filtru, peContract.Select(x => x.Sume));
        var peLocuri = peContract.GroupBy(x => (x.Contract.OrdineLoc, x.Contract.LocMunca))
            .OrderBy(g => g.Key.OrdineLoc, StringComparer.Ordinal).ThenBy(g => g.Key.LocMunca, StringComparer.CurrentCulture)
            .Select(g => Parte(g.Key.LocMunca, g.Select(x => x.Sume))).ToList();

        // Verificarea: fiecare sumă a lunii, o dată și doar o dată.
        var denumiri = SumeNota.Lista(luna.Sporuri, luna.Retineri).ToDictionary(x => x.Cod, x => x.Denumire);
        var probleme = new List<string>();
        var totaluri = peContract.SelectMany(x => x.Sume).GroupBy(x => x.Key).Select(g => (Cod: g.Key, Suma: g.Sum(x => x.Value)))
            .Where(x => x.Suma != 0);
        foreach (var (cod, suma) in totaluri.OrderBy(x => SumeNota.Grupa(x.Cod)).ThenBy(x => x.Cod, StringComparer.Ordinal))
        {
            string nume = denumiri.GetValueOrDefault(cod, cod);
            var cu = randuri.Where(r => InRand(r, cod)).ToList();
            if (cu.Count == 0)
            {
                probleme.Add($"Suma „{nume}” ({Lei(suma, golLaZero: false)} lei) nu e în niciun rând al notei: adăugați-o la rândul potrivit.");
            }
            else if (cu.Count > 1)
            {
                probleme.Add($"Suma „{nume}” e în {cu.Count} rânduri ({string.Join(", ", cu.Select(r => $"„{r.Explicatie}”"))}): " +
                    "s-ar înregistra de mai multe ori. Lăsați-o într-unul singur.");
            }
        }
        return new NotaContabilaLuna(luna.Luna, luna.DataCalcul, filtru, totalSpital, peLocuri, probleme);
    }
}

public static class NotaContabilaPdf
{
    public static byte[] Scrie(NotaContabilaLuna nota, AntetDocument antet)
    {
        string textLuna = Luna(nota.Luna);
        var (doc, s) = Nou($"Nota contabilă de salarii, {textLuna}", orizontal: false, marimeLitera: 8.5);
        var subsol = s.Footers.Primary.AddParagraph();
        subsol.Format.Alignment = ParagraphAlignment.Right;
        subsol.Format.Font.Size = 7;
        subsol.AddText($"Calculat la {nota.DataCalcul.ToLocalTime().ToString("dd.MM.yyyy HH:mm", Ro)}    ");
        AdaugaPagina(subsol);

        var p = s.AddParagraph(antet.Spital);
        p.Format.Font.Bold = true;
        if (antet.Adresa.Length > 0)
        {
            s.AddParagraph(antet.Adresa);
        }
        p = s.AddParagraph($"Nota contabilă de salarii, {textLuna}");
        p.Format.Font.Size = 13;
        p.Format.Font.Bold = true;
        p.Format.SpaceBefore = Unit.FromMillimeter(5);
        p.Format.SpaceAfter = Unit.FromMillimeter(3);
        if (nota.Probleme.Count > 0)
        {
            p = s.AddParagraph($"Atenție: nota are {nota.Probleme.Count} {(nota.Probleme.Count == 1 ? "problemă" : "probleme")} (vezi ecranul „Notă contabilă”).");
            p.Format.Font.Color = Colors.DarkRed;
            p.Format.SpaceAfter = Unit.FromMillimeter(3);
        }

        Parte(s, nota.Total, primul: true);
        if (nota.PeLocuri.Count > 1)
        {
            foreach (var parte in nota.PeLocuri)
            {
                Parte(s, parte, primul: false);
            }
        }

        var semnaturi = antet.Semnaturi.Where(x => x.Functie.Length + x.Nume.Length > 0).ToList();
        if (semnaturi.Count > 0)
        {
            s.AddParagraph().Format.SpaceBefore = Unit.FromMillimeter(10);
            var ts = Tabel(s, Enumerable.Repeat(186.0 / semnaturi.Count, semnaturi.Count).ToArray());
            var f = ts.AddRow();
            var n = ts.AddRow();
            for (int i = 0; i < semnaturi.Count; i++)
            {
                Text(f.Cells[i], semnaturi[i].Functie, aldin: true, aliniere: ParagraphAlignment.Center);
                Text(n.Cells[i], semnaturi[i].Nume, aliniere: ParagraphAlignment.Center);
            }
        }
        return Randeaza(doc);
    }

    private static void Parte(Section s, NotaParte parte, bool primul)
    {
        var titlu = s.AddParagraph(primul ? parte.Titlu : $"Locul de muncă: {parte.Titlu}");
        titlu.Format.Font.Bold = true;
        titlu.Format.Font.Size = 10;
        titlu.Format.SpaceBefore = Unit.FromMillimeter(primul ? 2 : 6);
        titlu.Format.SpaceAfter = Unit.FromMillimeter(1.5);
        titlu.Format.KeepWithNext = true;

        // Nr. | explicația | debit | credit | articol | lei (186 mm).
        var t = Tabel(s, 8, 88, 24, 24, 18, 24);
        t.LeftPadding = Unit.FromMillimeter(1);
        t.RightPadding = Unit.FromMillimeter(1);
        t.TopPadding = Unit.FromMillimeter(0.5);
        t.BottomPadding = Unit.FromMillimeter(0.5);
        var r = t.AddRow();
        r.HeadingFormat = true;
        r.Format.Font.Bold = true;
        r.Borders.Bottom.Width = 0.75;
        string[] cap = ["Nr.", "Explicații", "Cont debitor", "Cont creditor", "Articol", "Lei"];
        for (int i = 0; i < cap.Length; i++)
        {
            Text(r.Cells[i], cap[i], aliniere: i == cap.Length - 1 ? ParagraphAlignment.Right : ParagraphAlignment.Left);
        }
        foreach (var l in parte.Linii)
        {
            r = t.AddRow();
            r.Borders.Bottom.Width = 0.25;
            r.Borders.Bottom.Color = Colors.LightGray;
            Text(r.Cells[0], l.Nr.ToString(Ro));
            Text(r.Cells[1], l.Explicatie);
            Text(r.Cells[2], l.ContDebit);
            Text(r.Cells[3], l.ContCredit);
            Text(r.Cells[4], l.ArticolBugetar);
            Text(r.Cells[5], Lei(l.Suma, golLaZero: false), aliniere: ParagraphAlignment.Right);
        }
        r = t.AddRow();
        r.Format.Font.Bold = true;
        r.Cells[0].MergeRight = 4;
        Text(r.Cells[0], "Total");
        Text(r.Cells[5], Lei(parte.Total, golLaZero: false), aliniere: ParagraphAlignment.Right);
        // O notă mică nu se rupe între pagini.
        if (parte.Linii.Count < 25)
        {
            t.Rows[0].KeepWith = t.Rows.Count - 1;
        }
    }
}

public static class NotaContabilaExcel
{
    /// <summary>Un singur tabel (loc de muncă, rând, conturi, articol, sumă), ușor de preluat în programul de contabilitate.</summary>
    public static byte[] Scrie(NotaContabilaLuna nota, string spital)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Notă contabilă");
        ws.Cell(1, 1).Value = spital;
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(2, 1).Value = $"Nota contabilă de salarii, {Luna(nota.Luna)}";
        ws.Cell(2, 1).Style.Font.Bold = true;
        ws.Cell(2, 1).Style.Font.FontSize = 13;

        const int cap = 4;
        string[] coloane = ["Locul de muncă", "Nr.", "Explicații", "Cont debitor", "Cont creditor", "Articol bugetar", "Suma"];
        for (int i = 0; i < coloane.Length; i++)
        {
            ws.Cell(cap, i + 1).Value = coloane[i];
        }
        ws.Range(cap, 1, cap, coloane.Length).Style.Font.Bold = true;
        ws.Range(cap, 1, cap, coloane.Length).Style.Fill.BackgroundColor = XLColor.FromHtml("#F2F2F2");
        int rand = cap + 1;
        foreach (var parte in new[] { nota.Total }.Concat(nota.PeLocuri.Count > 1 ? nota.PeLocuri : []))
        {
            foreach (var l in parte.Linii)
            {
                ws.Cell(rand, 1).Value = parte.Titlu;
                ws.Cell(rand, 2).Value = l.Nr;
                ws.Cell(rand, 3).Value = l.Explicatie;
                // Conturile și articolele ca text, ca Excel să nu le transforme în numere (641.00.00).
                ws.Cell(rand, 4).SetValue(l.ContDebit);
                ws.Cell(rand, 5).SetValue(l.ContCredit);
                ws.Cell(rand, 6).SetValue(l.ArticolBugetar);
                ws.Cell(rand, 7).Value = l.Suma;
                ws.Cell(rand, 7).Style.NumberFormat.Format = "#,##0";
                rand++;
            }
            ws.Cell(rand, 1).Value = parte.Titlu;
            ws.Cell(rand, 3).Value = "Total";
            ws.Cell(rand, 7).Value = parte.Total;
            ws.Cell(rand, 7).Style.NumberFormat.Format = "#,##0";
            ws.Range(rand, 1, rand, coloane.Length).Style.Font.Bold = true;
            rand++;
        }
        ws.Column(1).Width = 30;
        ws.Column(2).Width = 5;
        ws.Column(3).Width = 60;
        ws.Columns(4, 6).Width = 15;
        ws.Column(7).Width = 14;
        ws.SheetView.FreezeRows(cap);
        ws.PageSetup.FitToPages(1, 0);
        using var flux = new MemoryStream();
        wb.SaveAs(flux);
        return flux.ToArray();
    }
}
