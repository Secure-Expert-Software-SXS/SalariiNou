using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using static Salarii.Servicii.Documente.Pdf;

namespace Salarii.Servicii.Documente;

/// <summary>Antetul documentelor: spitalul (din catalog) și semnăturile statului (din setări, valorile de acum).</summary>
public sealed record AntetDocument(string Spital, string Adresa, IReadOnlyList<(string Functie, string Nume)> Semnaturi);

/// <summary>
/// Statul de plată tipărit (A4 orizontal), cu aceleași sume ca ecranul: pe locuri de muncă, cu totaluri, câte trei
/// valori în fiecare coloană (ca în programul vechi, ca să încapă pe lățimea paginii), certificarea și semnăturile.
/// Rândul se verifică cu creionul (auditul, D13): veniturile adunate dau venitul brut; brut − CAS − CASS = venit net;
/// venit net − impozit − total rețineri + sume adăugate = total de plată = card + numerar.
/// </summary>
public static class StatPlataPdf
{
    /// <summary>O valoare dintr-o coloană: titlul, valoarea și dacă se scrie aldin și chiar când e 0.</summary>
    private sealed record Suma(string Titlu, Func<RandStat, decimal> Valoare, bool Mereu = false);

    /// <summary>Coloanele, câte trei valori. Prima valoare din prima coloană sunt zilele lucrate (nu lei).</summary>
    private static readonly Suma[][] Sume =
    [
        [new("Zile lucrate", r => r.ZileLucrate), new("Sal. tarifar", r => r.SalariuTarifar), new("Sal. de bază", r => r.SalariuBaza)],
        [new("Spor vechime", r => r.SporVechime), new("Alte sporuri", r => r.Sporuri), new("Ore supl., noapte", r => r.OreSuplimentare)],
        [new("Gărzi", r => r.Garzi), new("Concediu odihnă", r => r.IndemnizatieConcediu), new("Concedii medicale", r => r.ConcediiMedicale)],
        [new("Prime", r => r.Prime), new("Alte venituri", r => r.AlteVenituri), new("VENIT BRUT", r => r.VenitBrut, Mereu: true)],
        [new("CAS", r => r.Cas), new("CASS", r => r.Cass), new("Venit net", r => r.VenitNet, Mereu: true)],
        [new("Deducere pers.", r => r.DeducerePersonala), new("Baza impozit", r => r.BazaImpozit), new("Impozit", r => r.Impozit)],
        [new("Avans", r => r.Avans), new("Popriri", r => r.Popriri), new("Sindicat", r => r.Sindicat)],
        [new("Alte rețineri", r => r.AlteRetineri), new("Total rețineri", r => r.Retineri), new("Sume adăugate", r => r.SumeAdaugate)],
        [new("TOTAL DE PLATĂ", r => r.DePlata, Mereu: true), new("Pe card", r => r.Card), new("Numerar", r => r.RestPlata)],
    ];

    public static byte[] Scrie(StatDePlata stat, AntetDocument antet)
    {
        string luna = Luna(stat.Luna);
        var (doc, s) = Nou($"Stat de plată {luna}", orizontal: true, marimeLitera: 7.5);
        Antet(s, antet, luna, stat.DataCalcul, stat.Filtru);

        // 273 mm utili: nr./marcă, nume/funcție, 9 coloane de sume, semnătura.
        var t = Tabel(s, [12, 50, .. Enumerable.Repeat(21.0, 9), 22]);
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
            foreach (var x in Sume[i])
            {
                Text(cap.Cells[2 + i], x.Titlu, aliniere: ParagraphAlignment.Right);
            }
        }
        Text(cap.Cells[2 + Sume.Length], "Semnătura", aliniere: ParagraphAlignment.Center);

        int nr = 0;
        foreach (var g in stat.Grupe)
        {
            var titlu = t.AddRow();
            titlu.KeepWith = 1;
            titlu.Cells[0].MergeRight = 2 + Sume.Length;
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

    private static void Antet(Section s, AntetDocument antet, string luna, DateTimeOffset? dataCalcul, string? filtru)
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
        if (filtru is not null)
        {
            Text(r.Cells[1], char.ToUpper(filtru[0], Ro) + filtru[1..], aliniere: ParagraphAlignment.Center).Format.Font.Size = 9;
        }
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
            for (int j = 0; j < Sume[i].Length; j++)
            {
                var x = Sume[i][j];
                // Zilele lucrate nu sunt lei (și la totaluri nu se adună); venitul brut, cel net și totalul de plată se scriu
                // mereu, aldin.
                string val = i == 0 && j == 0 ? (zileCaNumar ? Numar(x.Valoare(r)) : "") : Lei(x.Valoare(r), golLaZero: !x.Mereu);
                Text(c, val, aldin: aldin || x.Mereu, aliniere: ParagraphAlignment.Right);
            }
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
