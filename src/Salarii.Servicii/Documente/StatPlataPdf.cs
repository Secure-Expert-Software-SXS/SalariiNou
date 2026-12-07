using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using static Salarii.Servicii.Documente.Pdf;

namespace Salarii.Servicii.Documente;

/// <summary>Antetul documentelor: spitalul (din catalog) și semnăturile statului (din setări, valorile de acum).</summary>
public sealed record AntetDocument(string Spital, string Adresa, IReadOnlyList<(string Functie, string Nume)> Semnaturi);

/// <summary>
/// Statul de plată tipărit (A4 orizontal), cu aceleași sume ca ecranul: pe locuri de muncă, cu totaluri, câte două
/// valori în fiecare coloană (ca în programul vechi, ca să încapă pe lățimea paginii), certificarea și semnăturile.
/// </summary>
public static class StatPlataPdf
{
    /// <summary>Coloanele: titlul de sus, titlul de jos, valoarea de sus, valoarea de jos.</summary>
    private static readonly (string Sus, string Jos, Func<RandStat, decimal> ValSus, Func<RandStat, decimal> ValJos)[] Sume =
    [
        ("Sal. tarifar", "Zile lucrate", r => r.SalariuTarifar, r => r.ZileLucrate),
        ("Sal. de bază", "Spor vechime", r => r.SalariuBaza, r => r.SporVechime),
        ("Sporuri", "Ore supl., noapte", r => r.Sporuri, r => r.OreSuplimentare),
        ("Gărzi", "Concediu odihnă", r => r.Garzi, r => r.IndemnizatieConcediu),
        ("Concedii medicale", "Prime", r => r.ConcediiMedicale, r => r.Prime),
        ("Alte venituri", "VENIT BRUT", r => r.AlteVenituri, r => r.VenitBrut),
        ("CAS", "CASS", r => r.Cas, r => r.Cass),
        ("Deducere pers.", "Impozit", r => r.DeducerePersonala, r => r.Impozit),
        ("Rețineri", "TOTAL DE PLATĂ", r => r.Retineri, r => r.DePlata),
        ("Pe card", "Numerar", r => r.Card, r => r.RestPlata),
    ];

    public static byte[] Scrie(StatDePlata stat, AntetDocument antet)
    {
        string luna = Luna(stat.Luna);
        var (doc, s) = Nou($"Stat de plată {luna}", orizontal: true, marimeLitera: 7.5);
        Antet(s, antet, luna, stat.DataCalcul);

        // 273 mm utili: nr./marcă, nume/funcție, 10 coloane de sume, semnătura.
        var t = Tabel(s, [12, 50, .. Enumerable.Repeat(19.0, 10), 21]);
        t.Borders.Width = 0.4;
        t.Borders.Color = Colors.Gray;
        t.LeftPadding = Unit.FromMillimeter(1);
        t.RightPadding = Unit.FromMillimeter(1);
        t.TopPadding = Unit.FromMillimeter(0.6);
        t.BottomPadding = Unit.FromMillimeter(0.6);

        var cap = t.AddRow();
        cap.HeadingFormat = true;
        cap.Shading.Color = Colors.WhiteSmoke;
        cap.Format.Font.Bold = true;
        cap.VerticalAlignment = VerticalAlignment.Center;
        Doua(cap.Cells[0], "Nr.", "Marca", ParagraphAlignment.Left);
        Doua(cap.Cells[1], "Numele și prenumele", "Funcția", ParagraphAlignment.Left);
        for (int i = 0; i < Sume.Length; i++)
        {
            Doua(cap.Cells[2 + i], Sume[i].Sus, Sume[i].Jos, ParagraphAlignment.Right);
        }
        Text(cap.Cells[12], "Semnătura", aliniere: ParagraphAlignment.Center);

        int nr = 0;
        foreach (var g in stat.Grupe)
        {
            var titlu = t.AddRow();
            titlu.KeepWith = 1;
            titlu.Cells[0].MergeRight = 12;
            titlu.Shading.Color = Colors.WhiteSmoke;
            Text(titlu.Cells[0], g.LocMunca, aldin: true);
            foreach (var r in g.Randuri)
            {
                var rand = t.AddRow();
                Doua(rand.Cells[0], (++nr).ToString(Ro), r.Marca.ToString(Ro), ParagraphAlignment.Left);
                Doua(rand.Cells[1], r.Nume, r.Functie, ParagraphAlignment.Left);
                Valori(rand, r, aldin: false, zileCaNumar: true);
            }
            Total(t, g.Total);
        }
        Total(t, stat.Total);

        Certificare(s, stat, luna);
        Semnaturi(s, antet.Semnaturi);
        return Randeaza(doc);
    }

    private static void Antet(Section s, AntetDocument antet, string luna, DateTimeOffset? dataCalcul)
    {
        var h = s.Headers.Primary;
        var t = h.AddTable();
        t.AddColumn(Unit.FromMillimeter(100));
        t.AddColumn(Unit.FromMillimeter(73));
        t.AddColumn(Unit.FromMillimeter(100));
        var r = t.AddRow();
        Text(r.Cells[0], antet.Spital, aldin: true);
        if (antet.Adresa.Length > 0)
        {
            Text(r.Cells[0], antet.Adresa);
        }
        var titlu = Text(r.Cells[1], "STAT DE PLATĂ", aldin: true, aliniere: ParagraphAlignment.Center);
        titlu.Format.Font.Size = 12;
        Text(r.Cells[1], $"pentru luna {luna}", aliniere: ParagraphAlignment.Center).Format.Font.Size = 9;
        AdaugaPagina(Text(r.Cells[2], "", aliniere: ParagraphAlignment.Right));
        if (dataCalcul is { } d)
        {
            Text(r.Cells[2], $"Calculul din {d.ToLocalTime():dd.MM.yyyy HH:mm}", aliniere: ParagraphAlignment.Right);
        }
    }

    private static void Doua(Cell c, string sus, string jos, ParagraphAlignment aliniere)
    {
        Text(c, sus, aliniere: aliniere);
        Text(c, jos, aliniere: aliniere);
    }

    private static void Valori(Row rand, RandStat r, bool aldin, bool zileCaNumar)
    {
        for (int i = 0; i < Sume.Length; i++)
        {
            var c = rand.Cells[2 + i];
            var (_, _, sus, jos) = Sume[i];
            Text(c, Lei(sus(r)), aliniere: ParagraphAlignment.Right);
            // Zilele lucrate nu sunt lei (și la totaluri nu se adună); venitul brut și totalul de plată se scriu mereu, aldin.
            string valJos = i == 0 ? (zileCaNumar ? Numar(jos(r)) : "") : Lei(jos(r), golLaZero: !(i is 5 or 8));
            Text(c, valJos, aldin: aldin || i is 5 or 8, aliniere: ParagraphAlignment.Right);
        }
    }

    private static void Total(Table t, RandStat total)
    {
        var rand = t.AddRow();
        rand.Format.Font.Bold = true;
        rand.Cells[0].MergeRight = 1;
        Text(rand.Cells[0], total.Nume, aldin: true);
        Valori(rand, total, aldin: true, zileCaNumar: false);
    }

    private static void Certificare(Section s, StatDePlata stat, string luna)
    {
        var t = stat.Total;
        var p = s.AddParagraph(
            $"Se certifică exactitatea și valabilitatea datelor cuprinse în prezentul stat de plată pentru luna {luna}, în valoare de "
            + $"{Lei(t.DePlata, golLaZero: false)} lei, din care pe card {Lei(t.Card, golLaZero: false)} lei și în numerar "
            + $"{Lei(t.RestPlata, golLaZero: false)} lei.");
        p.Format.SpaceBefore = Unit.FromMillimeter(5);
        p.Format.KeepWithNext = true;
        p.Format.Font.Size = 8.5;
    }

    private static void Semnaturi(Section s, IReadOnlyList<(string Functie, string Nume)> semnaturi)
    {
        var lista = semnaturi.Where(x => x.Functie.Length > 0 || x.Nume.Length > 0).ToList();
        if (lista.Count == 0)
        {
            return;
        }
        var t = s.AddTable();
        double latime = 273.0 / lista.Count;
        foreach (var _ in lista)
        {
            t.AddColumn(Unit.FromMillimeter(latime));
        }
        t.TopPadding = Unit.FromMillimeter(6);
        var r = t.AddRow();
        r.KeepWith = 0;
        for (int i = 0; i < lista.Count; i++)
        {
            Text(r.Cells[i], lista[i].Functie, aldin: true, aliniere: ParagraphAlignment.Center).Format.Font.Size = 8.5;
            Text(r.Cells[i], lista[i].Nume, aliniere: ParagraphAlignment.Center).Format.Font.Size = 8.5;
        }
    }
}
