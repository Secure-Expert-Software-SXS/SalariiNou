using System.Globalization;
using System.Text.Json;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using Salarii.Calcul;
using Salarii.Date;
using Salarii.Domeniu;
using Salarii.Servicii.Contabilitate;
using Salarii.Servicii.Documente;

namespace Salarii.Servicii;

/// <summary>
/// Documentele unei luni calculate, din rezultatele păstrate (aceleași sume ca ecranul „Stat de plată”): statul de plată
/// în PDF și în Excel și fluturașii în PDF (toți sau ai unei mărci). Nu conțin CNP-uri.
/// </summary>
public sealed partial class ServiciuDocumente(SalariiDbContext db, ProtectieCnp protectie, SpitalCatalogD112 spital)
{
    private static readonly CultureInfo Ro = CultureInfo.GetCultureInfo("ro-RO");

    /// <summary>Statul de plată în PDF: tot spitalul sau doar un loc de muncă și/sau o sursă de finanțare.</summary>
    public (string Nume, byte[] Continut) StatPdf(DateOnly? luna = null, string? locMunca = null, string? sursa = null)
    {
        var stat = Stat(luna, locMunca, sursa);
        return ($"Stat_plata{SufixFiltru(locMunca, sursa)}_{stat.Luna:yyyy}_{stat.Luna:MM}.pdf", StatPlataPdf.Scrie(stat, Antet()));
    }

    public (string Nume, byte[] Continut) StatExcel(DateOnly? luna = null, string? locMunca = null, string? sursa = null)
    {
        var stat = Stat(luna, locMunca, sursa);
        return ($"Stat_plata{SufixFiltru(locMunca, sursa)}_{stat.Luna:yyyy}_{stat.Luna:MM}.xlsx", StatExcelScrie(stat));
    }

    /// <summary>Locul și sursa în numele fișierului (litere fără diacritice, cifre și „_”).</summary>
    private static string SufixFiltru(string? locMunca, string? sursa) =>
        string.Concat(new[] { locMunca, sursa }.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => "_" + new string(
            x!.Trim().Normalize(System.Text.NormalizationForm.FormD)
                .Where(ch => CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                .Select(ch => char.IsAsciiLetterOrDigit(ch) ? ch : '_').ToArray())));

    /// <summary>Fluturașii lunii, în ordinea statului de plată; doar ai mărcii date, dacă e dată.</summary>
    public (string Nume, byte[] Continut) FluturasiPdf(DateOnly? luna = null, long? marca = null)
    {
        var stat = Stat(luna);
        var fluturasi = Fluturasi(stat, marca);
        if (fluturasi.Count == 0)
        {
            throw new CerereInvalidaException($"Marca {marca} nu are salariu calculat în {stat.Luna:MM.yyyy}.");
        }
        string nume = marca is { } m ? $"Fluturas_{m}_{stat.Luna:yyyy}_{stat.Luna:MM}.pdf" : $"Fluturasi_{stat.Luna:yyyy}_{stat.Luna:MM}.pdf";
        return (nume, FluturasPdf.Scrie(fluturasi, stat.Luna, Antet()));
    }

    /// <summary>Lunile în care angajatul are salariul calculat, cea mai nouă prima (pentru fluturașii din fișa lui).</summary>
    public List<DateOnly> LuniCalculate(long marca)
    {
        var contract = db.Contracte.AsNoTracking().Where(c => c.Marca == marca).Select(c => (long?)c.Id).SingleOrDefault()
            ?? throw new CerereInvalidaException($"Nu există angajatul cu marca {marca}.");
        return db.Rezultate.AsNoTracking().Where(r => r.ContractId == contract).Select(r => r.Luna).Distinct()
            .OrderByDescending(l => l).ToList();
    }

    /// <summary>Fluturașii (datele lor), în ordinea statului; folosit și de teste.</summary>
    public List<FluturasSalariu> Fluturasi(DateOnly? luna = null, long? marca = null) => Fluturasi(Stat(luna), marca);

    private List<FluturasSalariu> Fluturasi(StatDePlata stat, long? marca)
    {
        var marci = db.Contracte.AsNoTracking().ToDictionary(c => c.Id, c => c.Marca);
        var rezultate = db.Rezultate.AsNoTracking().Where(r => r.Luna == stat.Luna).AsEnumerable()
            .Where(r => marci.ContainsKey(r.ContractId))
            .ToDictionary(r => marci[r.ContractId]);
        var retineri = db.TipuriRetinere.AsNoTracking().ToDictionary(t => t.Id, t => t.Denumire.Trim());
        string NumeRetinere(long id) => retineri.TryGetValue(id, out var d) && d.Length > 0 ? Text.Prima(d) : "Reținere";
        var sporuri = db.Sporuri.AsNoTracking().ToDictionary(t => t.Id, t => t.Denumire.Trim());
        string NumeSpor(long id) => sporuri.TryGetValue(id, out var d) && d.Length > 0 ? Text.Prima(d) : "Spor";
        bool hranaInBrut = new SetariLuna(db.Setari.AsNoTracking().ToList(), stat.Luna).DaNu(SetariSpital.NormaHranaInVenitBrut);

        return stat.Grupe
            .SelectMany(g => g.Randuri.Select(r => (Loc: g.LocMunca, Rand: r)))
            .Where(x => marca is null || x.Rand.Marca == marca)
            .Where(x => rezultate.ContainsKey(x.Rand.Marca))
            .Select(x => rezultate[x.Rand.Marca] is var r && RezultatPastrat.DinAltaSursa(r)
                // O lună adusă din programul vechi (sau dintr-un Excel) are doar sumele statului de plată (auditul, D11).
                ? FluturasSalariu.DinStat(x.Rand, r.VenitNet, r.Somaj, x.Loc)
                : FluturasSalariu.Din(JsonSerializer.Deserialize<RezultatCalcul>(r.RezultatComplet)!, x.Rand.Nume, x.Rand.Functie, x.Loc, NumeRetinere,
                    NumeSpor, hranaInBrut))
            .ToList();
    }

    // ------------------------------------------------------------------ recapitulația

    /// <summary>
    /// Recapitulația unei luni calculate (implicit cea mai nouă), pentru tot spitalul, un loc de muncă sau o sursă de
    /// finanțare (numele lor, ca în listele din răspuns).
    /// </summary>
    public RecapitulatieDto Recapitulatie(DateOnly? luna = null, string? locMunca = null, string? sursa = null)
    {
        var date = SumeLuna.Citeste(db, protectie, luna);
        var (lista, text) = Filtreaza(date, locMunca, sursa);
        var (locuri, surse) = Alegeri(date);
        return new RecapitulatieDto(Documente.Recapitulatie.Din(date, lista, text), SumeLuna.LuniCalculate(db), locuri, surse);
    }

    public (string Nume, byte[] Continut) RecapitulatiePdf(DateOnly? luna = null, string? locMunca = null, string? sursa = null)
    {
        var r = RecapitulatieFiltrata(luna, locMunca, sursa);
        return ($"Recapitulatie_{r.Luna:yyyy}_{r.Luna:MM}.pdf", Documente.RecapitulatiePdf.Scrie(r, Antet()));
    }

    public (string Nume, byte[] Continut) RecapitulatieExcel(DateOnly? luna = null, string? locMunca = null, string? sursa = null)
    {
        var r = RecapitulatieFiltrata(luna, locMunca, sursa);
        return ($"Recapitulatie_{r.Luna:yyyy}_{r.Luna:MM}.xlsx", Documente.RecapitulatieExcel.Scrie(r, spital.Denumire));
    }

    private RecapitulatieLuna RecapitulatieFiltrata(DateOnly? luna, string? locMunca, string? sursa)
    {
        var date = SumeLuna.Citeste(db, protectie, luna);
        var (lista, text) = Filtreaza(date, locMunca, sursa);
        return Documente.Recapitulatie.Din(date, lista, text);
    }

    // ------------------------------------------------------------------ nota contabilă

    /// <summary>
    /// Nota contabilă de salarii a unei luni calculate (implicit cea mai nouă), din rândurile definite de spital: pentru
    /// tot spitalul (sau un loc de muncă, o sursă de finanțare) și pe fiecare loc de muncă.
    /// </summary>
    public NotaContabilaDto NotaContabila(DateOnly? luna = null, string? locMunca = null, string? sursa = null)
    {
        var date = SumeLuna.Citeste(db, protectie, luna);
        var (locuri, surse) = Alegeri(date);
        return new NotaContabilaDto(NotaFiltrata(date, locMunca, sursa), SumeLuna.LuniCalculate(db), locuri, surse,
            RanduriNota(date.Luna).Inchisa);
    }

    public (string Nume, byte[] Continut) NotaContabilaPdf(DateOnly? luna = null, string? locMunca = null, string? sursa = null)
    {
        var n = NotaFiltrata(SumeLuna.Citeste(db, protectie, luna), locMunca, sursa);
        return ($"Nota_contabila_{n.Luna:yyyy}_{n.Luna:MM}.pdf", Contabilitate.NotaContabilaPdf.Scrie(n, Antet()));
    }

    public (string Nume, byte[] Continut) NotaContabilaExcel(DateOnly? luna = null, string? locMunca = null, string? sursa = null)
    {
        var n = NotaFiltrata(SumeLuna.Citeste(db, protectie, luna), locMunca, sursa);
        return ($"Nota_contabila_{n.Luna:yyyy}_{n.Luna:MM}.xlsx", Contabilitate.NotaContabilaExcel.Scrie(n, spital.Denumire));
    }

    private NotaContabilaLuna NotaFiltrata(LunaContabila date, string? locMunca, string? sursa)
    {
        var definitie = RanduriNota(date.Luna).Randuri;
        if (!definitie.Any(r => r.Activ))
        {
            throw new CerereInvalidaException(
                "Nota contabilă nu are încă rânduri. Deschideți „Rândurile notei” și porniți de la șablon (conturile uzuale), apoi verificați-le.");
        }
        var (lista, text) = Filtreaza(date, locMunca, sursa);
        return Contabilitate.NotaContabila.Din(date, definitie, lista, text);
    }

    /// <summary>
    /// Rândurile notei pentru o lună: cele păstrate la închidere, într-o lună închisă (auditul, D12), altfel cele de acum.
    /// <c>Inchisa</c> e data închiderii când rândurile sunt cele de atunci.
    /// </summary>
    private (List<RandNotaContabila> Randuri, DateTimeOffset? Inchisa) RanduriNota(DateOnly luna)
    {
        var l = db.Luni.AsNoTracking().FirstOrDefault(x => x.Luna == luna && x.Inchisa && x.RanduriNotaLaInchidere != null);
        return l is null
            ? (db.RanduriNotaContabila.AsNoTracking().ToList(), null)
            : (JsonSerializer.Deserialize<List<RandNotaContabila>>(l.RanduriNotaLaInchidere!)!, l.DataInchiderii);
    }

    /// <summary>Locurile de muncă și sursele de finanțare cu angajați calculați în lună, pentru alegere.</summary>
    private static (List<string> Locuri, List<string> Surse) Alegeri(LunaContabila date) =>
        (date.Contracte.Select(c => (c.OrdineLoc, c.LocMunca)).Distinct().OrderBy(x => x.OrdineLoc, StringComparer.Ordinal)
             .ThenBy(x => x.LocMunca, StringComparer.CurrentCulture).Select(x => x.LocMunca).Distinct().ToList(),
         date.Contracte.Select(c => c.SursaFinantare).Where(x => x.Length > 0).Distinct().Order(StringComparer.CurrentCulture).ToList());

    private static (List<ContractLuna> Contracte, string Text) Filtreaza(LunaContabila date, string? locMunca, string? sursa)
    {
        var contracte = date.Contracte.AsEnumerable();
        var filtru = new List<string>();
        if (!string.IsNullOrWhiteSpace(locMunca))
        {
            contracte = contracte.Where(c => c.LocMunca == locMunca.Trim());
            filtru.Add($"locul de muncă {locMunca.Trim()}");
        }
        if (!string.IsNullOrWhiteSpace(sursa))
        {
            contracte = contracte.Where(c => c.SursaFinantare == sursa.Trim());
            filtru.Add($"sursa de finanțare {sursa.Trim()}");
        }
        var lista = contracte.ToList();
        if (lista.Count == 0)
        {
            throw new CerereInvalidaException($"Nu e niciun angajat calculat în {date.Luna:MM.yyyy} pentru {string.Join(" și ", filtru)}.");
        }
        return (lista, filtru.Count == 0 ? "Tot spitalul" : "Doar " + string.Join(", ", filtru));
    }

    private StatDePlata Stat(DateOnly? luna, string? locMunca = null, string? sursa = null)
    {
        var stat = new ServiciuCalcul(db, protectie).Stat(luna, locMunca, sursa);
        if (stat.Grupe.Count == 0 && stat.Filtru is not null && stat.DataCalcul is not null)
        {
            throw new CerereInvalidaException($"Nu e niciun angajat calculat în {stat.Luna:MM.yyyy} pentru {stat.Filtru}.");
        }
        if (stat.Grupe.Count == 0)
        {
            throw new CerereInvalidaException(
                $"Luna {stat.Luna:MM.yyyy} nu e calculată: statul de plată și fluturașii se fac după „Calculează luna”.");
        }
        return stat;
    }

    private AntetDocument Antet()
    {
        var setari = SetariLuna.Curente(db.Setari.AsNoTracking().ToList());
        var semnaturi = SetariSpital.SemnaturiStat.Select(x => (setari.Text(x.Functie).Trim(), setari.Text(x.Nume).Trim())).ToList();
        string adresa = setari.Text(SetariSpital.AdresaSediu).Trim();
        return new AntetDocument(spital.Denumire, adresa.Length > 0 ? adresa : spital.Adresa, semnaturi);
    }

    // ------------------------------------------------------------------ Excel

    private static readonly (string Titlu, Func<RandStat, decimal> Valoare)[] ColoaneExcel =
    [
        ("Salariu tarifar", r => r.SalariuTarifar),
        ("Zile lucrate", r => r.ZileLucrate),
        ("Salariu de bază", r => r.SalariuBaza),
        ("Spor de vechime", r => r.SporVechime),
        ("Sporuri", r => r.Sporuri),
        ("Ore suplimentare, noapte", r => r.OreSuplimentare),
        ("Gărzi", r => r.Garzi),
        ("Concediu de odihnă", r => r.IndemnizatieConcediu),
        ("Concedii medicale", r => r.ConcediiMedicale),
        ("Prime", r => r.Prime),
        ("Alte venituri", r => r.AlteVenituri),
        ("Venit brut", r => r.VenitBrut),
        ("CAS", r => r.Cas),
        ("CASS", r => r.Cass),
        ("Deducere personală", r => r.DeducerePersonala),
        ("Venit net", r => r.VenitNet),
        ("Baza de impozit", r => r.BazaImpozit),
        ("Impozit", r => r.Impozit),
        ("Avans", r => r.Avans),
        ("Popriri", r => r.Popriri),
        ("Sindicat", r => r.Sindicat),
        ("Alte rețineri", r => r.AlteRetineri),
        ("Total rețineri", r => r.Retineri),
        ("Sume adăugate", r => r.SumeAdaugate),
        ("Total de plată", r => r.DePlata),
        ("Pe card", r => r.Card),
        ("Numerar", r => r.RestPlata),
    ];

    private byte[] StatExcelScrie(StatDePlata stat)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Stat de plată");
        ws.Cell(1, 1).Value = spital.Denumire;
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(2, 1).Value = $"Stat de plată pentru luna {stat.Luna.ToString("MMMM yyyy", Ro)}"
            + (stat.Filtru is null ? "" : $", {stat.Filtru}");
        ws.Cell(2, 1).Style.Font.Bold = true;
        ws.Cell(2, 1).Style.Font.FontSize = 13;

        const int cap = 4;
        string[] fixe = ["Nr.", "Marca", "Numele și prenumele", "Funcția", "Locul de muncă"];
        for (int i = 0; i < fixe.Length; i++)
        {
            ws.Cell(cap, i + 1).Value = fixe[i];
        }
        for (int i = 0; i < ColoaneExcel.Length; i++)
        {
            ws.Cell(cap, fixe.Length + i + 1).Value = ColoaneExcel[i].Titlu;
        }
        int ultima = fixe.Length + ColoaneExcel.Length;
        var antet = ws.Range(cap, 1, cap, ultima);
        antet.Style.Font.Bold = true;
        antet.Style.Alignment.WrapText = true;
        antet.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        antet.Style.Fill.BackgroundColor = XLColor.FromHtml("#F2F2F2");

        int rand = cap + 1, nr = 0;
        void Sume(RandStat r, bool total)
        {
            for (int i = 0; i < ColoaneExcel.Length; i++)
            {
                if (total && ColoaneExcel[i].Titlu == "Zile lucrate")
                {
                    continue;
                }
                var c = ws.Cell(rand, fixe.Length + i + 1);
                c.Value = ColoaneExcel[i].Valoare(r);
                c.Style.NumberFormat.Format = ColoaneExcel[i].Titlu == "Zile lucrate" ? "0.##" : "#,##0";
            }
        }
        foreach (var g in stat.Grupe)
        {
            foreach (var r in g.Randuri)
            {
                ws.Cell(rand, 1).Value = ++nr;
                ws.Cell(rand, 2).Value = r.Marca;
                ws.Cell(rand, 3).Value = r.Nume;
                ws.Cell(rand, 4).Value = r.Functie;
                ws.Cell(rand, 5).Value = g.LocMunca;
                Sume(r, total: false);
                rand++;
            }
            ws.Cell(rand, 3).Value = g.Total.Nume;
            Sume(g.Total, total: true);
            ws.Range(rand, 1, rand, ultima).Style.Font.Bold = true;
            rand++;
        }
        ws.Cell(rand, 3).Value = stat.Total.Nume;
        Sume(stat.Total, total: true);
        var general = ws.Range(rand, 1, rand, ultima);
        general.Style.Font.Bold = true;
        general.Style.Border.TopBorder = XLBorderStyleValues.Thin;

        ws.Columns(1, 2).Width = 7;
        ws.Column(3).Width = 30;
        ws.Columns(4, 5).Width = 24;
        ws.Columns(fixe.Length + 1, ultima).Width = 12;
        ws.Row(cap).Height = 32;
        ws.SheetView.FreezeRows(cap);
        ws.SheetView.FreezeColumns(3);
        ws.PageSetup.PageOrientation = XLPageOrientation.Landscape;
        ws.PageSetup.FitToPages(1, 0);
        ws.PageSetup.SetRowsToRepeatAtTop(cap, cap);

        using var flux = new MemoryStream();
        wb.SaveAs(flux);
        return flux.ToArray();
    }
}

/// <param name="LocuriMunca">Locurile de muncă cu angajați calculați în lună, pentru alegere.</param>
/// <param name="SurseFinantare">Sursele de finanțare ale angajaților calculați.</param>
public sealed record RecapitulatieDto(RecapitulatieLuna Recapitulatie, List<DateOnly> LuniCalculate, List<string> LocuriMunca,
    List<string> SurseFinantare);

/// <param name="LocuriMunca">Locurile de muncă cu angajați calculați în lună, pentru alegere.</param>
/// <param name="RanduriDeLaInchidere">
/// Data închiderii, când luna e închisă și nota folosește rândurile de atunci; null când folosește rândurile de acum.
/// </param>
public sealed record NotaContabilaDto(NotaContabilaLuna Nota, List<DateOnly> LuniCalculate, List<string> LocuriMunca,
    List<string> SurseFinantare, DateTimeOffset? RanduriDeLaInchidere = null);
