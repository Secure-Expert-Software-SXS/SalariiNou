using System.Text.Json;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using Salarii.Calcul;
using Salarii.Date;
using Salarii.Domeniu;
using Salarii.Servicii.ImportExcel;

namespace Salarii.Servicii.PrimaLuna;

/// <summary>Totalul unei sume, la angajații comparați: cât s-a plătit înainte și cât dă calculul nou.</summary>
/// <param name="Angajati">La câți angajați s-a comparat suma (0 = nu era în sumele de dinainte).</param>
public sealed record TotalComparatDto(string Suma, int Angajati, decimal Inainte, decimal Acum);

/// <summary>O sumă a unui angajat care nu iese la fel.</summary>
/// <param name="Explicatie">Greșeala programului vechi, corectată după lege, care o explică (gol = neexplicată).</param>
public sealed record DiferentaDto(long Marca, string Nume, string Suma, decimal Inainte, decimal Acum, decimal Diferenta, string? Explicatie);

public sealed record AngajatComparatDto(long Marca, string Nume);

/// <summary>
/// Raportul de diferențe al unei luni: sumele plătite înainte (programul vechi sau fișierul Excel) față de ultimul calcul
/// al programului nou.
/// </summary>
/// <param name="PrimaLuna">Spitalul n-a închis încă nicio lună în programul nou (comparația are rost).</param>
/// <param name="Sursa">De unde vin sumele de dinainte (gol = nu s-au încărcat).</param>
/// <param name="Comparati">Angajații cu sume de dinainte și cu rezultat în calculul nou.</param>
/// <param name="Identici">Câți au toate sumele la fel.</param>
/// <param name="Explicati">Câți au doar diferențe explicate.</param>
/// <param name="Neexplicati">Câți au cel puțin o diferență neexplicată.</param>
/// <param name="DoarInainte">Au sume de dinainte, dar nu au rezultat în calculul nou.</param>
/// <param name="DoarAcum">Au rezultat în calculul nou, dar nu au sume de dinainte.</param>
public sealed record ComparareLunaDto(DateOnly Luna, bool PrimaLuna, bool Deschisa, DateTimeOffset? DataCalcul, string? Sursa,
    DateTimeOffset? DataSume, int Comparati, int Identici, int Explicati, int Neexplicati, List<TotalComparatDto> Totaluri,
    List<DiferentaDto> Diferente, List<AngajatComparatDto> DoarInainte, List<AngajatComparatDto> DoarAcum);

/// <summary>Ce s-a găsit în fișierul cu sumele plătite: greșelile (nimic nu s-a salvat) sau câți angajați s-au salvat.</summary>
public sealed record IncarcareSumeDto(DateOnly Luna, int Salvati, List<ProblemaImportExcel> Probleme);

/// <summary>
/// Prima lună de verificare: sumele plătite de spital cu programul de dinainte (din programul vechi, la import, sau
/// dintr-un fișier Excel completat după model) și raportul de diferențe față de calculul programului nou. La sumele din
/// programul vechi, diferențele care vin din greșelile lui cunoscute sunt explicate (<see cref="DiferenteProgramVechi"/>).
/// </summary>
public sealed class ServiciuComparare(SalariiDbContext db, ProtectieCnp protectie)
{
    private readonly LuniSpital _luni = new(db);

    public static readonly (SumaComparata Suma, string Nume)[] Sume =
    [
        (SumaComparata.VenitBrut, "Venitul brut"),
        (SumaComparata.Cas, "CAS"),
        (SumaComparata.Cass, "CASS"),
        (SumaComparata.Impozit, "Impozitul"),
        (SumaComparata.Retineri, "Reținerile"),
        (SumaComparata.DePlata, "Suma de plată"),
    ];

    public const string FoaieSume = "Sume plătite";
    public const string ColoanaMarca = "Marca", ColoanaNume = "Numele și prenumele";

    /// <summary>Foaia fișierului cu sumele plătite (titlurile sumelor sunt cele din raport).</summary>
    public static readonly FoaieModel ModelSume = new(FoaieSume,
        "Sumele plătite fiecărui angajat în luna de verificare, de pe statul de plată făcut cu programul de dinainte.",
        [
            new(ColoanaMarca, "Marca angajatului în programul nou.", true, FelColoana.Numar, 10),
            new(ColoanaNume, "Doar ca să vă orientați; nu se citește.", Latime: 34),
            .. Sume.Select(s => new ColoanaModel(s.Nume, "În lei; gol = nu se compară.", false, FelColoana.Numar, 14)),
        ]);

    // ------------------------------------------------------------------ raportul

    public ComparareLunaDto Raport(DateOnly? luna = null)
    {
        var l = LuniSpital.PrimaZiDinLuna(luna ?? _luni.LunaDeLucru());
        bool primaLuna = !db.Luni.Any(x => x.DataInchiderii != null);
        bool deschisa = _luni.EsteDeschisa(l);
        var anterioare = db.SumeAnterioare.AsNoTracking().Where(s => s.Luna == l).ToList();
        var rezultate = db.Rezultate.AsNoTracking().Where(r => r.Luna == l).ToList();
        string? sursa = anterioare.Select(s => s.Sursa).FirstOrDefault();
        DateTimeOffset? dataSume = anterioare.Count > 0 ? anterioare.Max(s => s.DataIncarcarii) : null;
        DateTimeOffset? dataCalcul = rezultate.Count > 0 ? rezultate.Max(r => r.DataCalcul) : null;
        var gol = new ComparareLunaDto(l, primaLuna, deschisa, dataCalcul, sursa, dataSume, 0, 0, 0, 0, [], [], [], []);
        if (anterioare.Count == 0 || rezultate.Count == 0)
        {
            return gol;
        }

        var contracte = db.Contracte.AsNoTracking().Select(c => new { c.Id, c.Marca, c.PersoanaId }).ToDictionary(c => c.Id);
        var persoane = db.Persoane.AsNoTracking().Select(p => new { p.Id, p.Nume, p.Prenume }).ToDictionary(p => p.Id);
        string Nume(long contractId) => persoane.TryGetValue(contracte[contractId].PersoanaId, out var p) ? $"{p.Nume.Trim()} {p.Prenume.Trim()}" : "";

        // Greșelile programului vechi se recunosc doar la sumele venite din el (alt program poate să nu le aibă).
        bool programVechi = sursa == SumePlatiteAnterior.SursaProgramVechi;
        decimal procentCas = 0, salariuMinim = 0;
        var cuSalariulZilelor = new HashSet<long>();
        if (programVechi)
        {
            var date = DateSpital.CitesteDin(db);
            var conversie = new ConversieMotor(date, l, protectie);
            (procentCas, salariuMinim) = (conversie.Parametri.Fiscal.ProcentCas, conversie.Parametri.Fiscal.SalariuMinim);
            cuSalariulZilelor = date.Contracte
                .Where(c => conversie.FormulaSindicat(c).Contains("SALBAZAZL", StringComparison.OrdinalIgnoreCase)).Select(c => c.Id).ToHashSet();
        }

        var noi = rezultate.ToDictionary(r => r.ContractId);
        var vechi = anterioare.ToDictionary(s => s.ContractId);
        var totaluri = Sume.ToDictionary(s => s.Suma, _ => (Angajati: 0, Inainte: 0m, Acum: 0m));
        var diferente = new List<DiferentaDto>();
        int comparati = 0, identici = 0, explicati = 0, neexplicati = 0;
        foreach (var (contractId, v) in vechi.OrderBy(x => contracte[x.Key].Marca))
        {
            if (!noi.TryGetValue(contractId, out var n))
            {
                continue;
            }
            comparati++;
            List<ExplicatieDiferenta> explicatii = [];
            if (programVechi)
            {
                var r = JsonSerializer.Deserialize<RezultatCalcul>(n.RezultatComplet)!;
                explicatii = DiferenteProgramVechi.Explicatii(r, procentCas, salariuMinim,
                    new DateProgramVechi(v.Sindicat, v.DeducerePersonala, cuSalariulZilelor.Contains(contractId)));
            }
            bool areNeexplicate = false, areDiferente = false;
            foreach (var (suma, nume) in Sume)
            {
                if (Valoare(v, suma) is not { } inainte)
                {
                    continue;
                }
                decimal acum = Valoare(n, suma);
                var t = totaluri[suma];
                totaluri[suma] = (t.Angajati + 1, t.Inainte + inainte, t.Acum + acum);
                if (inainte == acum)
                {
                    continue;
                }
                areDiferente = true;
                var acopera = DiferenteProgramVechi.Acopera(explicatii, suma, acum - inainte);
                areNeexplicate |= acopera.Count == 0;
                diferente.Add(new DiferentaDto(contracte[contractId].Marca, Nume(contractId), nume, inainte, acum, acum - inainte,
                    acopera.Count == 0 ? null : string.Join(" ", acopera.Select(e => e.Text))));
            }
            if (!areDiferente)
            {
                identici++;
            }
            else if (areNeexplicate)
            {
                neexplicati++;
            }
            else
            {
                explicati++;
            }
        }

        var doarInainte = vechi.Keys.Where(id => !noi.ContainsKey(id)).Select(id => new AngajatComparatDto(contracte[id].Marca, Nume(id)))
            .OrderBy(a => a.Marca).ToList();
        var doarAcum = noi.Keys.Where(id => !vechi.ContainsKey(id)).Select(id => new AngajatComparatDto(contracte[id].Marca, Nume(id)))
            .OrderBy(a => a.Marca).ToList();
        return gol with
        {
            Comparati = comparati, Identici = identici, Explicati = explicati, Neexplicati = neexplicati,
            Totaluri = Sume.Select(s => new TotalComparatDto(s.Nume, totaluri[s.Suma].Angajati, totaluri[s.Suma].Inainte, totaluri[s.Suma].Acum))
                .ToList(),
            // Întâi cele neexplicate (de verificat), apoi cele explicate; în fiecare grupă, după marcă.
            Diferente = diferente.OrderBy(d => d.Explicatie is not null).ThenBy(d => d.Marca).ToList(),
            DoarInainte = doarInainte, DoarAcum = doarAcum,
        };
    }

    private static decimal? Valoare(SumePlatiteAnterior s, SumaComparata suma) => suma switch
    {
        SumaComparata.VenitBrut => s.VenitBrut,
        SumaComparata.Cas => s.Cas,
        SumaComparata.Cass => s.Cass,
        SumaComparata.Impozit => s.Impozit,
        SumaComparata.Retineri => s.TotalRetineri,
        _ => s.DePlata,
    };

    private static decimal Valoare(RezultatLunaContract r, SumaComparata suma) => suma switch
    {
        SumaComparata.VenitBrut => r.VenitBrut,
        SumaComparata.Cas => r.Cas,
        SumaComparata.Cass => r.Cass,
        SumaComparata.Impozit => r.Impozit,
        SumaComparata.Retineri => r.TotalRetineri,
        _ => r.DePlata,
    };

    /// <summary>Raportul în Excel: totalurile și toate diferențele, cu explicațiile lor.</summary>
    public (byte[] Continut, string Nume) RaportExcel(string spital, DateOnly? luna = null)
    {
        var r = Raport(luna);
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Diferențe");
        ws.Cell(1, 1).Value = spital;
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(2, 1).Value = $"Comparare cu sumele plătite înainte, luna {r.Luna:MM.yyyy}";
        ws.Cell(2, 1).Style.Font.Bold = true;
        ws.Cell(2, 1).Style.Font.FontSize = 13;
        ws.Cell(3, 1).Value = r.Sursa is null
            ? "Nu s-au încărcat sumele plătite înainte."
            : $"Sumele de dinainte: {r.Sursa}. Angajați comparați: {r.Comparati}; la fel: {r.Identici}; doar cu diferențe explicate: " +
              $"{r.Explicati}; cu diferențe de verificat: {r.Neexplicati}.";

        int rand = 5;
        Antet(ws, rand, "Suma", "Total înainte", "Total acum", "Diferența");
        foreach (var t in r.Totaluri.Where(t => t.Angajati > 0))
        {
            rand++;
            ws.Cell(rand, 1).Value = t.Suma;
            Lei(ws.Cell(rand, 2), t.Inainte);
            Lei(ws.Cell(rand, 3), t.Acum);
            Lei(ws.Cell(rand, 4), t.Acum - t.Inainte);
        }

        rand += 2;
        Antet(ws, rand, "Marca", "Numele și prenumele", "Suma", "Înainte", "Acum", "Diferența", "Explicația");
        int primul = rand;
        foreach (var d in r.Diferente)
        {
            rand++;
            ws.Cell(rand, 1).Value = d.Marca;
            ws.Cell(rand, 2).Value = d.Nume;
            ws.Cell(rand, 3).Value = d.Suma;
            Lei(ws.Cell(rand, 4), d.Inainte);
            Lei(ws.Cell(rand, 5), d.Acum);
            Lei(ws.Cell(rand, 6), d.Diferenta);
            ws.Cell(rand, 7).Value = d.Explicatie ?? "De verificat";
        }
        if (r.Diferente.Count == 0)
        {
            ws.Cell(++rand, 1).Value = "Nicio diferență.";
        }
        foreach (var (titlu, lista) in new[]
                 {
                     ("Au sume de dinainte, dar nu sunt în calculul nou", r.DoarInainte),
                     ("Sunt în calculul nou, dar nu au sume de dinainte", r.DoarAcum),
                 })
        {
            if (lista.Count == 0)
            {
                continue;
            }
            rand += 2;
            ws.Cell(rand, 1).Value = titlu;
            ws.Cell(rand, 1).Style.Font.Bold = true;
            foreach (var a in lista)
            {
                rand++;
                ws.Cell(rand, 1).Value = a.Marca;
                ws.Cell(rand, 2).Value = a.Nume;
            }
        }
        ws.Column(1).Width = 18;
        ws.Column(2).Width = 32;
        ws.Columns(3, 6).Width = 14;
        ws.Column(7).Width = 80;
        ws.Column(7).Style.Alignment.WrapText = true;
        ws.Range(primul, 1, Math.Max(rand, primul), 7).Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;

        using var flux = new MemoryStream();
        wb.SaveAs(flux);
        return (flux.ToArray(), $"Comparare_{r.Luna:yyyy_MM}.xlsx");
    }

    private static void Antet(IXLWorksheet ws, int rand, params string[] titluri)
    {
        for (int i = 0; i < titluri.Length; i++)
        {
            ws.Cell(rand, i + 1).Value = titluri[i];
        }
        var antet = ws.Range(rand, 1, rand, titluri.Length);
        antet.Style.Font.Bold = true;
        antet.Style.Fill.BackgroundColor = XLColor.FromHtml("#F2F2F2");
    }

    private static void Lei(IXLCell c, decimal v)
    {
        c.Value = v;
        c.Style.NumberFormat.Format = "#,##0.00";
    }

    // ------------------------------------------------------------------ sumele din Excel

    /// <summary>Modelul fișierului cu sumele plătite, cu mărcile și numele angajaților activi în lună deja scrise.</summary>
    public (byte[] Continut, string Nume) ModelSumeExcel(DateOnly? luna = null)
    {
        var l = LuniSpital.PrimaZiDinLuna(luna ?? _luni.LunaDeLucru());
        var persoane = db.Persoane.AsNoTracking().Select(p => new { p.Id, p.Nume, p.Prenume }).ToDictionary(p => p.Id);
        var contracte = db.Contracte.AsNoTracking().AsEnumerable().Where(c => LuniSpital.ActivInLuna(c, l)).OrderBy(c => c.Marca).ToList();

        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add(FoaieSume);
        for (int i = 0; i < ModelSume.Coloane.Count; i++)
        {
            var c = ModelSume.Coloane[i];
            var cap = ws.Cell(1, i + 1);
            cap.Value = c.Obligatorie ? c.Titlu + " *" : c.Titlu;
            cap.Style.Font.Bold = true;
            cap.Style.Fill.BackgroundColor = XLColor.FromHtml("#E8EEF4");
            cap.Style.Alignment.WrapText = true;
            cap.CreateComment().AddText(c.Explicatie);
            ws.Column(i + 1).Width = c.Latime;
        }
        int rand = 1;
        foreach (var c in contracte)
        {
            rand++;
            ws.Cell(rand, 1).Value = c.Marca;
            ws.Cell(rand, 2).Value = persoane.TryGetValue(c.PersoanaId, out var p) ? $"{p.Nume.Trim()} {p.Prenume.Trim()}" : "";
        }
        ws.Range(2, 3, Math.Max(rand, 2) + 500, 2 + Sume.Length).Style.NumberFormat.Format = "#,##0.00";
        ws.Row(1).Height = 32;
        ws.SheetView.FreezeRows(1);

        var instr = wb.Worksheets.Add("Instrucțiuni");
        string[] text =
        [
            $"Sumele plătite în luna {l:MM.yyyy} cu programul de dinainte",
            "",
            "1. Pentru fiecare angajat, copiați de pe statul de plată făcut cu programul de dinainte: venitul brut, CAS, CASS, impozitul, " +
            "reținerile și suma de plată (restul de plată, înainte de împărțirea pe card și numerar).",
            "2. Mărcile sunt cele din programul nou. Un angajat cu mai multe contracte are câte un rând pe fiecare marcă.",
            "3. O sumă lăsată goală nu se compară. Rândurile fără nicio sumă nu se citesc.",
            "4. Încărcați fișierul în ecranul „Comparare cu plata de dinainte”. Dacă are greșeli, nu se salvează nimic și vedeți rândul și coloana lor.",
        ];
        for (int i = 0; i < text.Length; i++)
        {
            instr.Cell(i + 1, 1).Value = text[i];
        }
        instr.Cell(1, 1).Style.Font.Bold = true;
        instr.Cell(1, 1).Style.Font.FontSize = 14;
        instr.Column(1).Width = 120;
        instr.Column(1).Style.Alignment.WrapText = true;
        ws.SetTabActive();

        using var flux = new MemoryStream();
        wb.SaveAs(flux);
        return (flux.ToArray(), $"Sume_platite_{l:yyyy_MM}.xlsx");
    }

    /// <summary>
    /// Citește fișierul cu sumele plătite în luna de lucru și, dacă nu are greșeli, le pune în locul celor de până acum
    /// (din programul vechi sau dintr-un fișier anterior). Cu greșeli nu se salvează nimic.
    /// </summary>
    public IncarcareSumeDto IncarcaSume(Stream fisier, DateOnly? luna = null)
    {
        var l = LuniSpital.PrimaZiDinLuna(luna ?? _luni.LunaDeLucru());
        if (!_luni.EsteDeschisa(l))
        {
            throw new CerereInvalidaException($"Luna {l:MM.yyyy} nu e deschisă; sumele plătite înainte se încarcă pentru luna de lucru.");
        }
        XLWorkbook wb;
        try
        {
            wb = new XLWorkbook(fisier);
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            throw new FisierExcelInvalidException("Fișierul nu se poate citi ca fișier Excel (.xlsx). Folosiți modelul descărcat din " +
                "program și salvați-l din Excel ca „Registru de lucru Excel (*.xlsx)”.");
        }
        var probleme = new List<ProblemaImportExcel>();
        var randuri = new List<SumePlatiteAnterior>();
        using (wb)
        {
            var contracte = db.Contracte.AsNoTracking().Select(c => new { c.Id, c.Marca }).ToDictionary(c => c.Marca, c => c.Id);
            var vazute = new Dictionary<long, int>();
            foreach (var r in FoaieCitita.Deschide(wb, ModelSume, probleme, obligatorie: true).Randuri())
            {
                // Rândurile din model fără nicio sumă scrisă: angajatul nu se compară.
                if (Sume.All(s => r.EGol(s.Nume)))
                {
                    continue;
                }
                var sume = Sume.ToDictionary(s => s.Suma, s => r.Suma(s.Nume, obligatoriu: false));
                foreach (var (suma, nume) in Sume)
                {
                    if (sume[suma] is not { } v)
                    {
                        continue;
                    }
                    // Suma de plată poate ieși negativă (reținerile mai mari decât salariul net); celelalte nu.
                    if (v < 0 && suma != SumaComparata.DePlata)
                    {
                        r.Problema(nume, "Suma nu poate fi negativă.");
                    }
                    else if (v != Math.Round(v, 2))
                    {
                        r.Problema(nume, "Suma are mai mult de două zecimale.");
                    }
                }
                if (r.Intreg(ColoanaMarca, obligatoriu: true, "Completați marca angajatului.") is not { } marca)
                {
                    continue;
                }
                if (!contracte.TryGetValue(marca, out long contractId))
                {
                    r.Problema(ColoanaMarca, $"Marca {marca} nu există în program.");
                    continue;
                }
                if (vazute.TryGetValue(marca, out int primul))
                {
                    r.Problema(ColoanaMarca, $"Marca {marca} apare de două ori (și pe rândul {primul}).");
                    continue;
                }
                vazute[marca] = r.Numar;
                randuri.Add(new SumePlatiteAnterior
                {
                    ContractId = contractId, Luna = l, Sursa = SumePlatiteAnterior.SursaExcel,
                    VenitBrut = sume[SumaComparata.VenitBrut], Cas = sume[SumaComparata.Cas], Cass = sume[SumaComparata.Cass],
                    Impozit = sume[SumaComparata.Impozit], TotalRetineri = sume[SumaComparata.Retineri], DePlata = sume[SumaComparata.DePlata],
                });
            }
        }
        if (probleme.Count == 0 && randuri.Count == 0)
        {
            probleme.Add(new ProblemaImportExcel(FoaieSume, null, null, "Fișierul nu are nicio sumă completată."));
        }
        if (probleme.Count > 0)
        {
            return new IncarcareSumeDto(l, 0, probleme);
        }

        var acum = DateTimeOffset.UtcNow;
        acum = acum.AddTicks(-(acum.Ticks % 10));
        using var tranzactie = db.Database.BeginTransaction();
        // Sumele de dinainte nu schimbă calculul: un singur rând de jurnal, scos din verificarea de la închidere.
        db.AuditActiv = false;
        db.SumeAnterioare.Where(s => s.Luna == l).ExecuteDelete();
        foreach (var s in randuri)
        {
            s.DataIncarcarii = acum;
        }
        db.SumeAnterioare.AddRange(randuri);
        db.SaveChanges();
        db.AuditActiv = true;
        db.Jurnal.Add(new JurnalAudit
        {
            Data = acum,
            Utilizator = db.Utilizator,
            Tabel = TabelJurnal,
            Cheie = $"{l:yyyy-MM}",
            Operatie = $"Sumele plătite înainte, din Excel: {randuri.Count} angajați",
        });
        db.SaveChanges();
        tranzactie.Commit();
        return new IncarcareSumeDto(l, randuri.Count, []);
    }

    /// <summary>Tabelul din jurnal al încărcărilor (nu cere un calcul nou la închidere).</summary>
    public const string TabelJurnal = "sume_platite_anterior";
}
