using ClosedXML.Excel;
using MigraDoc.DocumentObjectModel;
using Salarii.Calcul;
using Salarii.Servicii.Contabilitate;
using static Salarii.Servicii.Documente.Pdf;

namespace Salarii.Servicii.Documente;

/// <summary>Un rând al recapitulației.</summary>
/// <param name="Nr">Numărul rândului principal („1”, „2” …); gol la rândurile „din care” și la titluri.</param>
/// <param name="Suma">Lipsește la titlurile de capitol.</param>
/// <param name="Detaliu">Rând „din care” (sau doar informativ), scris mai la dreapta.</param>
/// <param name="Total">Rând de total, scris îngroșat.</param>
/// <param name="Numar">Un număr de persoane, nu lei.</param>
public sealed record RandRecapitulatie(string Nr, string Explicatie, decimal? Suma, bool Detaliu = false, bool Total = false, bool Numar = false);

/// <param name="Filtru">Ce angajați intră („Tot spitalul”, „Locul de muncă …”, „Sursa de finanțare …”).</param>
public sealed record RecapitulatieLuna(DateOnly Luna, DateTimeOffset DataCalcul, string Filtru, List<RandRecapitulatie> Randuri);

/// <summary>
/// Recapitulația salariilor pe o lună: veniturile pe feluri care adunate dau venitul brut, contribuțiile, impozitul și
/// reținerile care scăzute dau totalul de plată, apoi contribuțiile spitalului. Rândurile principale ale fiecărui capitol
/// se adună exact (rândurile „din care” sunt doar defalcări); rândurile cu 0 lei nu apar, în afară de totaluri.
/// Sursa: programul vechi, rap_recapitulatie.scx (recapitulatie_75) și tabelul Recapitulatie_Institut, fără rândurile
/// contribuțiilor desființate din 2018 (șomajul salariaților, CAS și CASS ale unității, fondul de garantare).
/// </summary>
public static class Recapitulatie
{
    public static RecapitulatieLuna Din(LunaContabila luna, IReadOnlyList<ContractLuna> contracte, string filtru)
    {
        var randuri = new List<RandRecapitulatie>();
        int nr = 0;
        decimal S(Func<ContractLuna, decimal> v) => contracte.Sum(v);
        void Principal(string text, decimal suma, bool mereu = false, bool total = false)
        {
            if (suma != 0 || mereu)
            {
                randuri.Add(new RandRecapitulatie((++nr).ToString(Ro), text, suma, Total: total));
            }
        }
        void DinCare(string text, decimal suma)
        {
            if (suma != 0)
            {
                randuri.Add(new RandRecapitulatie("", text, suma, Detaliu: true));
            }
        }
        void Titlu(string text) => randuri.Add(new RandRecapitulatie("", text, null, Total: true));
        string Procent(decimal p) => $"{p.ToString("0.##", Ro)}%";

        randuri.Add(new RandRecapitulatie("", "Numărul de posturi (contracte calculate)", contracte.Count, Numar: true));
        randuri.Add(new RandRecapitulatie("", "Numărul de persoane", contracte.Select(c => c.PersoanaId).Distinct().Count(), Numar: true));

        // ---- Venituri: rândurile principale adunate dau venitul brut.
        Titlu("Venituri");
        static decimal Prorata(decimal suma, RezultatCalcul r) =>
            r.ZileLucratoareLuna == 0 ? 0 : Rotunjire.LaLeu(suma / r.ZileLucratoareLuna * r.ZileLucrate);
        decimal bazaTotal = S(c => c.Rezultat.SalariuBaza);
        decimal conducere = S(c => Prorata(c.Rezultat.IndemnizatieConducere, c.Rezultat));
        decimal merit = S(c => Prorata(c.Rezultat.SalariuMerit, c.Rezultat));
        Principal("Salarii de bază", bazaTotal, mereu: true);
        if (conducere + merit != 0)
        {
            DinCare("salarii tarifare", bazaTotal - conducere - merit);
            DinCare("indemnizații de conducere", conducere);
            DinCare("salarii de merit", merit);
        }
        Principal("Spor de vechime", S(c => c.Rezultat.SporVechime));

        decimal sporuri = S(c => c.Rezultat.Spor2 + c.Rezultat.SporCFP + c.Rezultat.SporSuplimentar);
        Principal("Sporuri", sporuri);
        if (sporuri != 0)
        {
            var peSpor = contracte.SelectMany(c => c.Rezultat.SporuriCalculate)
                .GroupBy(x => luna.Sporuri.TryGetValue(x.SporId, out var d) && d.Length > 0 ? d : $"Sporul {x.SporId}")
                .Select(g => (Denumire: g.Key, Suma: g.Sum(x => x.Valoare))).Where(x => x.Suma != 0)
                .OrderBy(x => x.Denumire, StringComparer.CurrentCulture).ToList();
            foreach (var (denumire, suma) in peSpor)
            {
                DinCare(denumire, suma);
            }
            // Ce nu se vede pe sporuri (sporul suplimentar, rotunjirile pe perioade ale lunii). Lunile calculate înainte ca
            // programul să păstreze valoarea fiecărui spor nu au defalcare.
            if (peSpor.Count > 0)
            {
                DinCare("alte sporuri și rotunjiri", sporuri - peSpor.Sum(x => x.Suma));
            }
        }
        Principal("Ore suplimentare", S(c => c.Rezultat.SumaOreSuplimentare));
        Principal("Ore de noapte", S(c => c.Rezultat.SumaNoapte));
        Principal("Ore plătite dublu", S(c => c.Rezultat.ValoareOreDuble));
        Principal("Gărzi", S(c => c.Rezultat.Garzi));
        Principal("Indemnizații de concediu de odihnă", S(c => c.Rezultat.IndemnizatieCO));
        Principal("Zile libere plătite (evenimente, zile libere pentru copii)",
            S(c => c.Rezultat.ValoareEvenimente + c.Rezultat.ValoareZileLibereCopii));
        Principal("Prime", S(c => c.Rezultat.Prime));
        Principal("Premii", S(c => c.Rezultat.Premii));
        Principal("Diferențe de salarii", S(c => c.Rezultat.Diferente));
        decimal oug = S(c => c.Rezultat.Oug63Garzi + c.Rezultat.Oug63Asistenti + c.Rezultat.Oug63ZileRepaus);
        Principal("Sume acordate potrivit OUG 63/2023", oug);
        if (oug != 0)
        {
            DinCare("pentru gărzi", S(c => c.Rezultat.Oug63Garzi));
            DinCare("pentru asistenți, tehnicieni, moașe, surori medicale", S(c => c.Rezultat.Oug63Asistenti));
            DinCare("pentru zilele de repaus săptămânal", S(c => c.Rezultat.Oug63ZileRepaus));
        }
        // Hrana în afara venitului brut nu e un venit al brutului: apare la sumele adăugate la plată (auditul, D14).
        if (luna.HranaInBrut)
        {
            Principal("Indemnizația de hrană", S(c => c.Rezultat.NormaHrana));
        }
        decimal medicale = S(c => c.Rezultat.CMUnitate + c.Rezultat.CMAsigurari + c.Rezultat.CMAccident);
        decimal brut = S(c => c.Rezultat.VenitBrut);
        decimal faraCm = brut - medicale;
        // Restul venitului brut: penalizările (cu minus) și ce nu are rând al lui.
        Principal("Alte venituri", faraCm - randuri.Where(r => r.Nr.Length > 0).Sum(r => r.Suma!.Value));
        Principal("TOTAL SALARII BRUTE (fără concediile medicale)", faraCm, mereu: true, total: true);
        Principal("Indemnizații de concediu medical suportate de spital", S(c => c.Rezultat.CMUnitate));
        Principal("Indemnizații de concediu medical din FNUASS", S(c => c.Rezultat.CMAsigurari));
        Principal("Indemnizații de concediu medical din FAAMBP (accidente de muncă)", S(c => c.Rezultat.CMAccident));
        Principal("TOTAL VENIT BRUT", brut, mereu: true, total: true);

        // ---- Contribuțiile, impozitul și reținerile: scăzute din venitul brut (plus sumele adăugate) dau totalul de plată.
        Titlu("Contribuții, impozit și rețineri");
        decimal cas = S(c => c.Rezultat.Contributii.Cas), cass = S(c => c.Rezultat.Contributii.Cass), somaj = S(c => c.Rezultat.Contributii.Somaj);
        decimal venitNet = S(c => c.Rezultat.Contributii.VenitNet);
        Principal($"CAS reținut salariaților ({Procent(luna.Procente.Cas)})", cas, mereu: true);
        Principal($"CASS reținut salariaților ({Procent(luna.Procente.Cass)})", cass, mereu: true);
        Principal("Contribuția salariaților la șomaj", somaj);
        Principal("Alte sume scăzute din venitul brut", brut - venitNet - cas - cass - somaj);
        randuri.Add(new RandRecapitulatie("", "Venitul net", venitNet, Detaliu: true));
        randuri.Add(new RandRecapitulatie("", "Deduceri personale", S(c => c.Rezultat.Contributii.DeducerePersonala), Detaliu: true));
        randuri.Add(new RandRecapitulatie("", "Baza de calcul a impozitului", S(c => c.Rezultat.Contributii.BazaImpozit), Detaliu: true));
        Principal("Impozitul pe salarii", S(c => c.Rezultat.Contributii.Impozit), mereu: true);

        // Ca la fluturaș: impozitele pe tichete și pe indemnizația de hrană intră în reținerile lunii, dacă s-a reținut ceva.
        static bool CuRetineri(ContractLuna c) => c.Rezultat.Plata.TotalRetineri != 0;
        decimal impTichete = S(c => CuRetineri(c) ? c.Rezultat.Contributii.ImpozitBonuri : 0);
        decimal impHrana = S(c => CuRetineri(c) ? c.Rezultat.Contributii.ImpozitNormaHranaTotal : 0);
        Principal("Impozitul pe tichete și vouchere", impTichete);
        Principal("Impozitul pe indemnizația de hrană", impHrana);
        decimal sindicat = S(c => c.Rezultat.Plata.Sindicat);
        Principal("Cotizații de sindicat", sindicat);
        if (contracte.Where(c => c.Rezultat.Plata.Sindicat != 0).Select(c => c.Sindicat).Distinct().Count() > 1)
        {
            foreach (var g in contracte.Where(c => c.Rezultat.Plata.Sindicat != 0).GroupBy(c => c.Sindicat.Length > 0 ? c.Sindicat : "Sindicat")
                         .OrderBy(g => g.Key, StringComparer.CurrentCulture))
            {
                DinCare(g.Key, g.Sum(c => c.Rezultat.Plata.Sindicat));
            }
        }
        var peRetinere = contracte.SelectMany(c => c.Rezultat.Plata.Retineri)
            .GroupBy(x => luna.Retineri.TryGetValue(x.Id, out var d) && d.Length > 0 ? d : $"Reținerea {x.Id}")
            .Select(g => (Denumire: g.Key, Suma: g.Sum(x => x.Valoare))).Where(x => x.Suma != 0)
            .OrderBy(x => x.Denumire, StringComparer.CurrentCulture).ToList();
        foreach (var (denumire, suma) in peRetinere)
        {
            Principal(denumire, suma);
        }
        decimal totalRetineri = S(c => c.Rezultat.Plata.TotalRetineri);
        Principal("Alte rețineri", totalRetineri - impTichete - impHrana - sindicat - peRetinere.Sum(x => x.Suma));
        decimal impozit = S(c => c.Rezultat.Contributii.Impozit);
        Principal("TOTAL CONTRIBUȚII, IMPOZIT ȘI REȚINERI", brut - venitNet + impozit + totalRetineri, mereu: true, total: true);
        decimal dePlata = S(c => c.Rezultat.Plata.DePlata);
        decimal adaugate = dePlata - (venitNet - impozit - totalRetineri);
        Principal("Sume adăugate la plată (neimpozabile)", adaugate);
        if (!luna.HranaInBrut && adaugate != 0)
        {
            DinCare("indemnizația de hrană", S(c => c.Rezultat.NormaHrana));
        }
        Principal("TOTAL DE PLATĂ", dePlata, mereu: true, total: true);
        DinCare("pe card", S(c => c.Rezultat.Plata.SumaCard));
        DinCare("în numerar", S(c => c.Rezultat.Plata.RestPlata));

        // ---- Contribuțiile spitalului (ca în D112), plus vărsământul pentru persoanele cu handicap (D100).
        Titlu("Contribuțiile spitalului");
        Principal($"Contribuția asiguratorie pentru muncă ({Procent(luna.Procente.Cam)})", S(c => c.Angajator.Cam), mereu: true);
        Principal($"CAS pentru condiții deosebite de muncă ({Procent(luna.Procente.CasConditiiDeosebite)})", S(c => c.Angajator.CasConditiiDeosebite));
        Principal($"CAS pentru condiții speciale de muncă ({Procent(luna.Procente.CasConditiiSpeciale)})", S(c => c.Angajator.CasConditiiSpeciale));
        Principal("CAS plătit de spital pentru salariați, până la baza minimă", S(c => c.Angajator.CasPlatitDeSpital));
        Principal("CASS plătit de spital pentru salariați, până la baza minimă", S(c => c.Angajator.CassPlatitDeSpital));
        Principal("Vărsământ pentru persoanele cu handicap neîncadrate", S(c => c.Angajator.FondHandicap));
        Principal("TOTAL CONTRIBUȚII ALE SPITALULUI", S(c => c.Angajator.Total), mereu: true, total: true);

        return new RecapitulatieLuna(luna.Luna, luna.DataCalcul, filtru, randuri);
    }
}

public static class RecapitulatiePdf
{
    public static byte[] Scrie(RecapitulatieLuna rec, AntetDocument antet)
    {
        string textLuna = Luna(rec.Luna);
        var (doc, s) = Nou($"Recapitulația salariilor, {textLuna}", orizontal: false, marimeLitera: 9);
        var subsol = s.Footers.Primary.AddParagraph();
        subsol.Format.Alignment = ParagraphAlignment.Right;
        subsol.Format.Font.Size = 7;
        subsol.AddText($"Calculat la {rec.DataCalcul.ToLocalTime().ToString("dd.MM.yyyy HH:mm", Ro)}    ");
        AdaugaPagina(subsol);

        var p = s.AddParagraph(antet.Spital);
        p.Format.Font.Bold = true;
        if (antet.Adresa.Length > 0)
        {
            s.AddParagraph(antet.Adresa);
        }
        p = s.AddParagraph($"Recapitulația salariilor, {textLuna}");
        p.Format.Font.Size = 13;
        p.Format.Font.Bold = true;
        p.Format.SpaceBefore = Unit.FromMillimeter(5);
        p = s.AddParagraph(rec.Filtru);
        p.Format.SpaceAfter = Unit.FromMillimeter(4);

        // Nr. | explicația | lei (186 mm).
        var t = Tabel(s, 12, 140, 34);
        t.LeftPadding = Unit.FromMillimeter(1);
        t.RightPadding = Unit.FromMillimeter(1);
        t.TopPadding = Unit.FromMillimeter(0.6);
        t.BottomPadding = Unit.FromMillimeter(0.6);
        var r = t.AddRow();
        r.HeadingFormat = true;
        r.Format.Font.Bold = true;
        r.Borders.Bottom.Width = 0.75;
        Text(r.Cells[0], "Nr.");
        Text(r.Cells[1], "Explicații");
        Text(r.Cells[2], "Lei", aliniere: ParagraphAlignment.Right);
        foreach (var x in rec.Randuri)
        {
            r = t.AddRow();
            r.Borders.Bottom.Width = 0.25;
            r.Borders.Bottom.Color = Colors.LightGray;
            if (x.Suma is null)
            {
                r.Format.SpaceBefore = Unit.FromMillimeter(2);
                r.Cells[0].MergeRight = 2;
                Text(r.Cells[0], x.Explicatie, aldin: true).Format.Font.Size = 10;
                continue;
            }
            Text(r.Cells[0], x.Nr);
            var e = Text(r.Cells[1], x.Explicatie, aldin: x.Total);
            if (x.Detaliu)
            {
                e.Format.LeftIndent = Unit.FromMillimeter(8);
                e.Format.Font.Color = Colors.DimGray;
            }
            string suma = x.Numar ? x.Suma.Value.ToString("#,##0", Ro) : Lei(x.Suma.Value, golLaZero: false);
            Text(r.Cells[2], suma, aldin: x.Total, aliniere: ParagraphAlignment.Right);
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
}

public static class RecapitulatieExcel
{
    public static byte[] Scrie(RecapitulatieLuna rec, string spital)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Recapitulație");
        ws.Cell(1, 1).Value = spital;
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(2, 1).Value = $"Recapitulația salariilor, {Luna(rec.Luna)}";
        ws.Cell(2, 1).Style.Font.Bold = true;
        ws.Cell(2, 1).Style.Font.FontSize = 13;
        ws.Cell(3, 1).Value = rec.Filtru;

        const int cap = 5;
        ws.Cell(cap, 1).Value = "Nr.";
        ws.Cell(cap, 2).Value = "Explicații";
        ws.Cell(cap, 3).Value = "Lei";
        ws.Range(cap, 1, cap, 3).Style.Font.Bold = true;
        ws.Range(cap, 1, cap, 3).Style.Fill.BackgroundColor = XLColor.FromHtml("#F2F2F2");
        int rand = cap + 1;
        foreach (var x in rec.Randuri)
        {
            ws.Cell(rand, 1).Value = x.Nr;
            ws.Cell(rand, 2).Value = x.Detaliu ? "    " + x.Explicatie : x.Explicatie;
            if (x.Suma is { } v)
            {
                ws.Cell(rand, 3).Value = v;
                ws.Cell(rand, 3).Style.NumberFormat.Format = "#,##0";
            }
            if (x.Total)
            {
                ws.Range(rand, 1, rand, 3).Style.Font.Bold = true;
            }
            rand++;
        }
        ws.Column(1).Width = 6;
        ws.Column(2).Width = 70;
        ws.Column(3).Width = 16;
        ws.SheetView.FreezeRows(cap);
        ws.PageSetup.FitToPages(1, 0);
        using var flux = new MemoryStream();
        wb.SaveAs(flux);
        return flux.ToArray();
    }
}
