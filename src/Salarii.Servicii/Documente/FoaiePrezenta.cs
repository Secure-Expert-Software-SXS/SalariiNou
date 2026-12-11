using MigraDoc.DocumentObjectModel;
using static Salarii.Servicii.Documente.Pdf;

namespace Salarii.Servicii.Documente;

/// <summary>Un angajat pe foaia de prezență, cu ce se știe deja despre fiecare zi a lunii („CO”, „CM” …; gol = de completat).</summary>
public sealed record RandPrezenta(AngajatLista Angajat, string[] Zile);

/// <summary>
/// Foaia colectivă de prezență (programul vechi: „Pontaj”, pontaj.scx / pontaj.frx): pe fiecare loc de muncă, angajații cu
/// o coloană pentru fiecare zi a lunii și coloanele de totaluri, de completat la secție și trimis la salarizare. Zilele
/// libere (sâmbete, duminici, sărbători, din calendarul spitalului) sunt umbrite; concediile și certificatele medicale deja
/// introduse sunt trecute cu codul lor, iar zilele din afara contractului cu „–”. Contractele de gărzi nu apar (ca în
/// programul vechi).
/// </summary>
public static class FoaiePrezenta
{
    public const string Legenda = "CO = concediu de odihnă, CM = concediu medical, CFS = concediu fără plată, EV = evenimente familiale, " +
        "ZL = zi liberă pentru copii, – = în afara contractului. Zilele umbrite sunt libere (sâmbete, duminici, sărbători legale).";

    public static readonly string[] ColoaneDeCompletat = ["Ore lucrate", "Ore gardă", "Ore noapte", "CO", "CM", "CFS", "Nemot."];

    public static ListaLunara Lista(DateOnly luna, IReadOnlyList<RandPrezenta> randuri, IReadOnlySet<int> zileLibere, string filtru)
    {
        int zile = DateTime.DaysInMonth(luna.Year, luna.Month);
        List<ColoanaLista> coloane =
        [
            new("Nr.", TipColoana.Numar, 6), new("Marca", TipColoana.Cod, 10), new("Numele", TipColoana.Text, 38),
            .. Enumerable.Range(1, zile).Select(z => new ColoanaLista(z.ToString(Ro), TipColoana.Text, 4.8, Umbrita: zileLibere.Contains(z))),
            .. ColoaneDeCompletat.Select(t => new ColoanaLista(t, TipColoana.Text, t.Length > 4 ? 9 : 7)),
        ];
        var grupe = randuri.GroupBy(r => (r.Angajat.OrdineLoc, r.Angajat.LocMunca)).OrderBy(g => g.Key.OrdineLoc, StringComparer.Ordinal)
            .ThenBy(g => g.Key.LocMunca, StringComparer.Create(Ro, true))
            .Select(g => new GrupaLista(g.Key.LocMunca, [.. g.OrderBy(r => r.Angajat.Nume, StringComparer.Create(Ro, true)).ThenBy(r => r.Angajat.Marca)
                .Select((r, i) => new RandLista([(decimal)(i + 1), (decimal)r.Angajat.Marca, r.Angajat.Nume,
                    .. r.Zile.Take(zile).Select(z => (object?)(z.Length > 0 ? z : null)), .. ColoaneDeCompletat.Select(_ => (object?)null)]))], null))
            .ToList();
        return new ListaLunara(ListeLunare.Prezenta, "Foaia colectivă de prezență", luna, null, filtru, coloane, grupe, null, Orizontal: true);
    }

    /// <summary>PDF: o pagină (sau mai multe) pentru fiecare loc de muncă, cu rânduri înalte, de scris de mână, și semnăturile.</summary>
    public static byte[] Pdf(ListaLunara l, AntetDocument antet)
    {
        var (doc, s) = Nou($"{l.Titlu}, {Luna(l.Luna)}", orizontal: true, marimeLitera: 7);
        s.PageSetup.TopMargin = Unit.FromMillimeter(12);
        s.PageSetup.LeftMargin = Unit.FromMillimeter(10);
        s.PageSetup.RightMargin = Unit.FromMillimeter(10);
        var subsol = s.Footers.Primary.AddParagraph();
        subsol.Format.Alignment = ParagraphAlignment.Right;
        subsol.Format.Font.Size = 6;
        AdaugaPagina(subsol);
        var gri = new Color(225, 225, 225);

        bool prima = true;
        foreach (var g in l.Grupe)
        {
            if (!prima)
            {
                s.AddPageBreak();
            }
            prima = false;
            var p = s.AddParagraph(antet.Spital);
            p.Format.Font.Bold = true;
            p = s.AddParagraph("FOAIE COLECTIVĂ DE PREZENȚĂ");
            p.Format.Font.Size = 12;
            p.Format.Font.Bold = true;
            p.Format.Alignment = ParagraphAlignment.Center;
            p = s.AddParagraph($"Luna {Luna(l.Luna)}, locul de muncă: {g.Titlu}");
            p.Format.Font.Size = 9;
            p.Format.Alignment = ParagraphAlignment.Center;
            p.Format.SpaceAfter = Unit.FromMillimeter(3);

            var t = Tabel(s, [.. l.Coloane.Select(c => c.Latime)]);
            t.Borders.Width = 0.4;
            t.Borders.Color = Colors.Gray;
            t.LeftPadding = Unit.FromMillimeter(0.6);
            t.RightPadding = Unit.FromMillimeter(0.6);
            var cap = t.AddRow();
            cap.HeadingFormat = true;
            cap.Format.Font.Bold = true;
            cap.VerticalAlignment = MigraDoc.DocumentObjectModel.Tables.VerticalAlignment.Center;
            for (int i = 0; i < l.Coloane.Count; i++)
            {
                Text(cap.Cells[i], l.Coloane[i].Titlu, aliniere: i == 2 ? ParagraphAlignment.Left : ParagraphAlignment.Center);
                if (l.Coloane[i].Umbrita)
                {
                    cap.Cells[i].Shading.Color = gri;
                }
            }
            foreach (var r in g.Randuri)
            {
                var rr = t.AddRow();
                rr.Height = Unit.FromMillimeter(6.5);
                rr.VerticalAlignment = MigraDoc.DocumentObjectModel.Tables.VerticalAlignment.Center;
                for (int i = 0; i < l.Coloane.Count; i++)
                {
                    Text(rr.Cells[i], ListaFormat.Text(l.Coloane[i], r.Valori[i]),
                        aliniere: i == 2 ? ParagraphAlignment.Left : ParagraphAlignment.Center).Format.Font.Size = i > 2 ? 6 : 7;
                    if (l.Coloane[i].Umbrita)
                    {
                        rr.Cells[i].Shading.Color = gri;
                    }
                }
            }

            p = s.AddParagraph(Legenda);
            p.Format.Font.Size = 6.5;
            p.Format.SpaceBefore = Unit.FromMillimeter(2);
            var semn = Tabel(s, 92, 92, 92);
            semn.Format.SpaceBefore = Unit.FromMillimeter(6);
            var rs = semn.AddRow();
            rs.TopPadding = Unit.FromMillimeter(6);
            Text(rs.Cells[0], "Șef secție (serviciu),", aldin: true, ParagraphAlignment.Center);
            Text(rs.Cells[1], "Asistent(ă) șef(ă),", aldin: true, ParagraphAlignment.Center);
            Text(rs.Cells[2], "Întocmit,", aldin: true, ParagraphAlignment.Center);
            rs.KeepWith = 0;
        }
        if (l.Grupe.Count == 0)
        {
            s.AddParagraph($"{l.Titlu}, {Luna(l.Luna)}: niciun angajat.");
        }
        return Randeaza(doc);
    }
}
