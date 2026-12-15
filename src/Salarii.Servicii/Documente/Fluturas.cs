using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using Salarii.Calcul;
using static Salarii.Servicii.Documente.Pdf;

namespace Salarii.Servicii.Documente;

/// <param name="Detaliu">Zilele, orele sau procentul (la venituri); o sumă doar informativă (la deducere).</param>
/// <param name="Suma">Suma care intră în total; lipsește la rândurile doar informative.</param>
public sealed record LinieFluturas(string Denumire, string Detaliu, decimal? Suma);

/// <summary>
/// Fluturașul unui contract: veniturile care adunate dau venitul brut, apoi contribuțiile, impozitul și reținerile care,
/// scăzute (cu alte sume de plată), dau totalul de plată. Rândurile cu 0 lei nu apar.
/// </summary>
public sealed record FluturasSalariu(long Marca, string Nume, string Functie, string LocMunca, decimal SalariuIncadrare,
    List<LinieFluturas> Venituri, decimal VenitBrut, List<LinieFluturas> Retineri, decimal DePlata, decimal Card, decimal Numerar)
{
    /// <summary>
    /// Fluturașul din rezultatul calculului păstrat al lunii. Fiecare spor și fiecare certificat medical au rândul lor, iar
    /// indemnizația de hrană apare cu suma ei (auditul, D13): angajatul vede ce a primit, fără să întrebe la ghișeu.
    /// </summary>
    /// <param name="numeRetinere">Denumirea unui tip de reținere din nomenclator.</param>
    /// <param name="numeSpor">Denumirea unui spor din nomenclator (null = sporurile într-un singur rând).</param>
    /// <param name="hranaInBrut">Setarea lunii „indemnizația de hrană intră în venitul brut” (altfel e la sumele adăugate).</param>
    public static FluturasSalariu Din(RezultatCalcul r, string nume, string functie, string locMunca, Func<long, string> numeRetinere,
        Func<long, string>? numeSpor = null, bool hranaInBrut = true)
    {
        var v = new List<LinieFluturas>();
        void Venit(string denumire, string detaliu, decimal suma)
        {
            if (suma != 0)
            {
                v.Add(new LinieFluturas(denumire, detaliu, suma));
            }
        }
        string Zile(decimal z) => z == 0 ? "" : $"{Numar(z)} {(z == 1 ? "zi" : "zile")}";
        string Ore(decimal o) => o == 0 ? "" : $"{Numar(o)} {(o == 1 ? "oră" : "ore")}";

        Venit("Salariul de bază", Zile(r.ZileLucrate), r.SalariuBaza);
        Venit("Sporul de vechime", r.ProcentVechime == 0 ? "" : $"{Numar(r.ProcentVechime)}%", r.SporVechime);
        decimal sporuri = r.Spor2 + r.SporCFP + r.SporSuplimentar;
        var peSpor = numeSpor is null ? [] : r.SporuriCalculate.Where(x => x.Valoare != 0).GroupBy(x => x.SporId)
            .Select(g => (Nume: numeSpor(g.Key), Suma: g.Sum(x => x.Valoare))).ToList();
        foreach (var (numeS, suma) in peSpor)
        {
            Venit(numeS, "", suma);
        }
        // Sporul suplimentar și rotunjirile pe perioadele lunii (ca în recapitulație).
        Venit(peSpor.Count == 0 ? "Sporuri" : "Alte sporuri", "", sporuri - peSpor.Sum(x => x.Suma));
        Venit("Ore suplimentare", Ore(r.OreSuplimentare), r.SumaOreSuplimentare);
        Venit("Ore de noapte", Ore(r.OreNoapte), r.SumaNoapte);
        Venit("Ore plătite dublu", Ore(r.OreDuble), r.ValoareOreDuble);
        Venit("Gărzi", Ore(r.GarziCalculate.Sum(g => g.NrOre)), r.Garzi);
        Venit("Concediu de odihnă", Zile(r.ZileConcediuOdihna), r.IndemnizatieCO);
        Venit("Zile libere plătite", Zile(r.ZileEvenimente + r.ZileLibereCopii), r.ValoareEvenimente + r.ValoareZileLibereCopii);
        decimal medicale = r.CMUnitate + r.CMAsigurari + r.CMAccident;
        var certificate = r.ConcediiMedicale.Where(x => x.ValoareUnitate + x.ValoareAsigurari != 0).ToList();
        foreach (var cm in certificate)
        {
            string plata = cm.ValoareAsigurari == 0 ? "" : $", din care {Lei(cm.ValoareAsigurari)} lei din FNUASS";
            Venit($"Concediu medical, cod {cm.CodIndemnizatie.Trim()}", Zile(cm.ZileLc) + plata, cm.ValoareUnitate + cm.ValoareAsigurari);
        }
        Venit(certificate.Count == 0 ? "Concedii medicale" : "Alte sume pentru concedii medicale",
            certificate.Count == 0 ? Zile(r.ZileCMPlatite) : "", medicale - certificate.Sum(x => x.ValoareUnitate + x.ValoareAsigurari));
        Venit("Prime", "", r.Prime);
        Venit("Premii", "", r.Premii);
        Venit("Diferențe", "", r.Diferente);
        Venit("Sume OUG 63/2023", "", r.Oug63Garzi + r.Oug63Asistenti + r.Oug63ZileRepaus);
        // Indemnizația de hrană cu suma ei, când intră în venitul brut (altfel e la sumele adăugate la plată); restul
        // venitului brut (penalizări, sume compensate ...) separat.
        if (hranaInBrut)
        {
            Venit("Indemnizația de hrană", "", r.NormaHrana);
        }
        Venit("Alte sume", "", r.VenitBrut - v.Sum(x => x.Suma!.Value));

        var c = r.Contributii;
        var p = r.Plata;
        var ret = new List<LinieFluturas>();
        void Retinere(string denumire, decimal suma)
        {
            if (suma != 0)
            {
                ret.Add(new LinieFluturas(denumire, "", suma));
            }
        }
        // Venitul brut − (contribuțiile + impozitul + reținerile) + sumele adăugate = totalul de plată, ca în calcul.
        Retinere("CAS (pensie)", c.Cas);
        Retinere("CASS (sănătate)", c.Cass);
        Retinere("Șomaj", c.Somaj);
        Retinere("Alte sume scăzute din venitul brut", r.VenitBrut - c.VenitNet - c.Cas - c.Cass - c.Somaj);
        if (c.DeducerePersonala != 0)
        {
            ret.Add(new LinieFluturas("Deducerea personală", Lei(c.DeducerePersonala), null));
        }
        Retinere("Impozitul pe venit", c.Impozit);
        // În totalul reținerilor intră și impozitul pe indemnizația de hrană și pe tichete (ca la statul de plată), dacă
        // s-a reținut ceva în lună.
        bool cuRetineri = p.TotalRetineri != 0;
        decimal impozitHrana = cuRetineri ? c.ImpozitNormaHranaTotal : 0;
        decimal impozitTichete = cuRetineri ? c.ImpozitBonuri : 0;
        Retinere("Impozitul pe indemnizația de hrană", impozitHrana);
        Retinere("Impozitul pe tichete", impozitTichete);
        decimal retineri = 0;
        foreach (var g in p.Retineri.Where(x => x.Valoare != 0).GroupBy(x => x.Id))
        {
            decimal suma = g.Sum(x => x.Valoare);
            Retinere(numeRetinere(g.Key), suma);
            retineri += suma;
        }
        Retinere("Cotizația de sindicat", p.Sindicat);
        Retinere("Alte rețineri", p.TotalRetineri - retineri - p.Sindicat - impozitHrana - impozitTichete);
        // Ce se adaugă la plată fără să fie în venitul brut (diferențe de net, indemnizația de hrană din afara brutului);
        // cu minus, fiindcă rândurile din dreapta se scad.
        Retinere("Sume adăugate la plată", -(p.DePlata - (c.VenitNet - c.Impozit - p.TotalRetineri)));

        return new FluturasSalariu(r.Marca, nume, functie, locMunca, p.SalariuIncadrare, v, r.VenitBrut, ret, p.DePlata, p.SumaCard, p.RestPlata);
    }

    /// <summary>
    /// Fluturașul unei luni care nu a fost calculată de acest program (adusă din programul vechi sau dintr-un Excel): doar
    /// sumele rândului din statul de plată, grupate ca acolo, plus netul și șomajul păstrate.
    /// </summary>
    public static FluturasSalariu DinStat(RandStat s, decimal venitNet, decimal somaj, string locMunca)
    {
        var v = new List<LinieFluturas>();
        void Venit(string denumire, string detaliu, decimal suma)
        {
            if (suma != 0)
            {
                v.Add(new LinieFluturas(denumire, detaliu, suma));
            }
        }
        Venit("Salariul de bază", s.ZileLucrate == 0 ? "" : $"{Numar(s.ZileLucrate)} {(s.ZileLucrate == 1 ? "zi" : "zile")}", s.SalariuBaza);
        Venit("Sporul de vechime", "", s.SporVechime);
        Venit("Sporuri", "", s.Sporuri);
        Venit("Ore suplimentare, de noapte și dublu", "", s.OreSuplimentare);
        Venit("Gărzi", "", s.Garzi);
        Venit("Concediu de odihnă și zile libere plătite", "", s.IndemnizatieConcediu);
        Venit("Concedii medicale", "", s.ConcediiMedicale);
        Venit("Prime, premii și diferențe", "", s.Prime);
        Venit("Alte sume", "", s.AlteVenituri);

        var ret = new List<LinieFluturas>();
        void Retinere(string denumire, decimal suma)
        {
            if (suma != 0)
            {
                ret.Add(new LinieFluturas(denumire, "", suma));
            }
        }
        Retinere("CAS (pensie)", s.Cas);
        Retinere("CASS (sănătate)", s.Cass);
        Retinere("Șomaj", somaj);
        Retinere("Alte sume scăzute din venitul brut", s.VenitBrut - venitNet - s.Cas - s.Cass - somaj);
        if (s.DeducerePersonala != 0)
        {
            ret.Add(new LinieFluturas("Deducerea personală", Lei(s.DeducerePersonala), null));
        }
        Retinere("Impozitul pe venit", s.Impozit);
        Retinere("Rețineri", s.Retineri);
        Retinere("Sume adăugate la plată", -(s.DePlata - (venitNet - s.Impozit - s.Retineri)));

        return new FluturasSalariu(s.Marca, s.Nume, s.Functie, locMunca, s.SalariuTarifar, v, s.VenitBrut, ret, s.DePlata, s.Card, s.RestPlata);
    }
}

/// <summary>Fluturașii tipăriți: A4 vertical, câte unul sub altul, fiecare întreg pe o pagină, cu linie de tăiere.</summary>
public static class FluturasPdf
{
    public static byte[] Scrie(IReadOnlyList<FluturasSalariu> fluturasi, DateOnly luna, AntetDocument antet)
    {
        string textLuna = Luna(luna);
        var (doc, s) = Nou($"Fluturași {textLuna}", orizontal: false, marimeLitera: 8.5);
        var subsol = s.Footers.Primary.AddParagraph();
        subsol.Format.Alignment = ParagraphAlignment.Right;
        subsol.Format.Font.Size = 7;
        AdaugaPagina(subsol);
        for (int i = 0; i < fluturasi.Count; i++)
        {
            Unul(s, fluturasi[i], textLuna, antet);
            if (i < fluturasi.Count - 1)
            {
                var taiere = s.AddParagraph();
                taiere.Format.SpaceBefore = Unit.FromMillimeter(3);
                taiere.Format.SpaceAfter = Unit.FromMillimeter(4);
                taiere.Format.Borders.Bottom.Width = 0.5;
                taiere.Format.Borders.Bottom.Style = BorderStyle.Dot;
                taiere.Format.Borders.Bottom.Color = Colors.Gray;
            }
        }
        return Randeaza(doc);
    }

    private static void Unul(Section s, FluturasSalariu f, string luna, AntetDocument antet)
    {
        // Venituri: denumire, detaliu, lei | spațiu | contribuții și rețineri: denumire, detaliu, lei (186 mm).
        var t = Tabel(s, 48, 18, 24, 8, 50, 16, 22);
        t.LeftPadding = Unit.FromMillimeter(1);
        t.RightPadding = Unit.FromMillimeter(1);
        t.TopPadding = Unit.FromMillimeter(0.4);
        t.BottomPadding = Unit.FromMillimeter(0.4);

        var r = t.AddRow();
        r.Cells[0].MergeRight = 2;
        r.Cells[4].MergeRight = 2;
        Text(r.Cells[0], antet.Spital, aldin: true);
        Text(r.Cells[4], $"Fluturaș de salariu, {luna}", aldin: true, aliniere: ParagraphAlignment.Right);

        r = t.AddRow();
        r.Cells[0].MergeRight = 2;
        r.Cells[4].MergeRight = 2;
        Text(r.Cells[0], $"Marca {f.Marca.ToString(Ro)}, {f.Nume}", aldin: true).Format.Font.Size = 9.5;
        Text(r.Cells[4], string.Join(", ", new[] { f.Functie, f.LocMunca }.Where(x => x.Length > 0)), aliniere: ParagraphAlignment.Right);
        if (f.SalariuIncadrare != 0)
        {
            r = t.AddRow();
            r.Cells[0].MergeRight = 6;
            Text(r.Cells[0], $"Salariul de încadrare: {Lei(f.SalariuIncadrare)} lei");
        }

        r = t.AddRow();
        r.Format.Font.Bold = true;
        r.Borders.Bottom.Width = 0.5;
        r.Borders.Bottom.Color = Colors.Gray;
        r.Cells[0].MergeRight = 2;
        r.Cells[4].MergeRight = 2;
        r.Format.SpaceBefore = Unit.FromMillimeter(1.5);
        Text(r.Cells[0], "Venituri", aldin: true);
        Text(r.Cells[4], "Contribuții, impozit și rețineri", aldin: true);

        int n = Math.Max(f.Venituri.Count, f.Retineri.Count);
        for (int i = 0; i < n; i++)
        {
            r = t.AddRow();
            Linie(r, 0, i < f.Venituri.Count ? f.Venituri[i] : null);
            Linie(r, 4, i < f.Retineri.Count ? f.Retineri[i] : null);
        }

        r = t.AddRow();
        r.Format.Font.Bold = true;
        r.Borders.Top.Width = 0.5;
        r.Borders.Top.Color = Colors.Gray;
        r.Cells[0].MergeRight = 1;
        r.Cells[4].MergeRight = 1;
        Text(r.Cells[0], "Venitul brut", aldin: true);
        Text(r.Cells[2], Lei(f.VenitBrut, golLaZero: false), aldin: true, aliniere: ParagraphAlignment.Right);
        Text(r.Cells[4], "Total de plată", aldin: true);
        Text(r.Cells[6], Lei(f.DePlata, golLaZero: false), aldin: true, aliniere: ParagraphAlignment.Right);

        r = t.AddRow();
        r.Cells[4].MergeRight = 2;
        string plata = f.Card != 0 && f.Numerar != 0 ? $"Plătit pe card {Lei(f.Card)} lei și în numerar {Lei(f.Numerar)} lei"
            : f.Card != 0 ? "Plătit pe card" : f.DePlata != 0 ? "Plătit în numerar" : "";
        Text(r.Cells[4], plata, aliniere: ParagraphAlignment.Right);

        t.Rows[0].KeepWith = t.Rows.Count - 1;
    }

    private static void Linie(Row r, int start, LinieFluturas? l)
    {
        if (l is null)
        {
            return;
        }
        Text(r.Cells[start], l.Denumire);
        Text(r.Cells[start + 1], l.Detaliu, aliniere: ParagraphAlignment.Right).Format.Font.Color = Colors.DimGray;
        // O sumă negativă în coloana reținerilor e una adăugată la plată.
        string suma = l.Suma is { } x ? (x < 0 && start > 0 ? "+" + Lei(-x, golLaZero: false) : Lei(x, golLaZero: false)) : "";
        Text(r.Cells[start + 2], suma, aliniere: ParagraphAlignment.Right);
    }
}
