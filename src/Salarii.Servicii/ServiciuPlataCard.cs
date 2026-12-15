using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using Salarii.Date;
using Salarii.Domeniu;

namespace Salarii.Servicii;

/// <summary>Plata pe card la o bancă: câte persoane, cât, și dacă fișierul se poate face.</summary>
/// <param name="Probleme">Ce oprește fișierul acestei bănci (ex. lipsește contul spitalului la BCR).</param>
public sealed record BancaPlataDto(long BancaId, string Banca, FormatFisierBanca Format, int Persoane, decimal Total, List<string> Probleme)
{
    public bool SePoateDescarca => Probleme.Count == 0 && Persoane > 0;
}

/// <summary>Plata pe card a unei luni calculate, pe bănci.</summary>
/// <param name="Luna">Luna; lipsește când nicio lună nu e calculată.</param>
/// <param name="TotalCard">Suma pe card a tuturor angajaților (din statul de plată).</param>
/// <param name="Probleme">Persoanele care nu intră în niciun fișier (cont greșit, bancă necunoscută ...).</param>
/// <param name="Avertisment">Datele lunii de lucru s-au schimbat după calcul: statul (și plata) nu mai e la zi.</param>
/// <param name="Surse">Sursele de finanțare ale celor plătiți pe card în lună (pentru alegere; „Fără sursă” la cei fără).</param>
/// <param name="Sursa">Sursa aleasă (null = toate).</param>
public sealed record PlataCardDto(DateOnly? Luna, List<DateOnly> LuniCalculate, DateTimeOffset? DataCalcul, decimal TotalCard,
    List<BancaPlataDto> Banci, List<ProblemaDto> Probleme, string? Avertisment, string DetaliiImplicite)
{
    public List<string> Surse { get; init; } = [];
    public string? Sursa { get; init; }
}

/// <summary>Ce se cere la fișierul BCR: data plății și textul de la „Detalii plată”.</summary>
public sealed record FisierBcrDate(DateOnly DataPlata, string Detalii);

/// <summary>
/// Plata salariilor pe card, din rezultatele păstrate la calculul lunii (aceleași sume ca în statul de plată): suma pe
/// card a fiecărei persoane (toate contractele ei, adunate pe CNP, ca în programul vechi), banca recunoscută din IBAN și
/// fișierul pentru fiecare bancă: lista Excel cu coloanele alese sau fișierul de plăți salarii BCR. Plata se poate face și
/// pe o singură sursă de finanțare (fiecare sursă se plătește din alt cont, ca în programul vechi; auditul, D9): atunci intră
/// doar contractele acelei surse, cu sursa din luna plății (la o lună închisă, cea de la închidere).
/// </summary>
public sealed class ServiciuPlataCard(SalariiDbContext db, ProtectieCnp protectie)
{
    public const string TipProbleme = "Plata pe card";

    /// <summary>
    /// Valuta contului plătitor când banca nu are alta scrisă (<see cref="Banca.ValutaCont"/>): „ROL”, ca în exemplul din
    /// instrucțiunile BCR, deși codul monedei e RON din 2005. De confirmat cu banca printr-un fișier de probă (auditul, D8).
    /// </summary>
    public const string ValutaBcr = "ROL";

    private static readonly CultureInfo Ro = CultureInfo.GetCultureInfo("ro-RO");

    /// <summary>Cum apare la alegere sursa contractelor care nu au una scrisă.</summary>
    public const string FaraSursa = "Fără sursă";

    public PlataCardDto Rezumat(DateOnly? luna = null, string? sursa = null)
    {
        var luni = LuniCalculate();
        if (luni.Count == 0 && luna is null)
        {
            return new PlataCardDto(null, luni, null, 0, [], [], null, "");
        }
        var p = Pregateste(luna, luni, sursa);
        var banci = p.Banci.Select(b => new BancaPlataDto(b.Banca.Id, b.Banca.Nume.Trim(), b.Banca.FormatFisier, b.Plati.Count,
            b.Plati.Sum(x => x.Suma), b.Probleme)).ToList();
        return new PlataCardDto(p.Luna, luni, p.DataCalcul, p.TotalCard, banci, p.Probleme, Avertisment(p.Luna), DetaliiImplicite(p.Luna))
        {
            Surse = p.Surse, Sursa = p.Sursa,
        };
    }

    /// <summary>Lista Excel pentru o bancă (orice format), cu coloanele alese pentru ea.</summary>
    public (string Nume, byte[] Continut) ListaExcel(DateOnly luna, long bancaId, string? sursa = null)
    {
        var (l, b, s) = Banca(luna, bancaId, faraProblemeBanca: false, sursa);
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("Salarii");
        ws.Cell(1, 1).Value = b.Banca.Nume.Trim();
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(3, 1).Value = $"Sume pentru luna {l.ToString("MMMM yyyy", Ro)}" + (s is null ? "" : $", sursa de finanțare: {s}");
        ws.Cell(3, 1).Style.Font.Bold = true;
        var coloane = b.Banca.ColoaneLista.Count > 0 ? b.Banca.ColoaneLista : ColoanaListaBanca.Implicite();
        const int antet = 5;
        for (int c = 0; c < coloane.Count; c++)
        {
            ws.Cell(antet, c + 1).Value = coloane[c].Titlu;
        }
        ws.Row(antet).Style.Font.Bold = true;
        bool cuBani = b.Plati.Any(x => x.Suma != decimal.Truncate(x.Suma));
        string formatSuma = cuBani ? "#,##0.00" : "#,##0";
        int r = antet;
        foreach (var (plata, nr) in b.Plati.Select((x, i) => (x, i + 1)))
        {
            r++;
            for (int c = 0; c < coloane.Count; c++)
            {
                var cell = ws.Cell(r, c + 1);
                switch (coloane[c].Camp)
                {
                    case CampListaBanca.Suma:
                        cell.Value = plata.Suma;
                        cell.Style.NumberFormat.Format = formatSuma;
                        break;
                    case CampListaBanca.Marca:
                        cell.Value = plata.Marca;
                        break;
                    case CampListaBanca.NrCrt:
                        cell.Value = nr;
                        break;
                    default:
                        // Text, nu număr: CNP-ul și IBAN-ul nu se transformă în 1,8E+12 și nu pierd zerourile.
                        cell.SetValue(Text(plata, coloane[c].Camp));
                        cell.Style.NumberFormat.Format = "@";
                        break;
                }
            }
        }
        r++;
        int colSuma = coloane.FindIndex(c => c.Camp == CampListaBanca.Suma);
        ws.Cell(r, 1).Value = $"Total: {b.Plati.Count} {(b.Plati.Count == 1 ? "persoană" : "persoane")}";
        if (colSuma >= 0)
        {
            ws.Cell(r, colSuma + 1).Value = b.Plati.Sum(x => x.Suma);
            ws.Cell(r, colSuma + 1).Style.NumberFormat.Format = formatSuma;
        }
        ws.Row(r).Style.Font.Bold = true;
        ws.Columns(1, Math.Max(1, coloane.Count)).AdjustToContents();
        using var flux = new MemoryStream();
        wb.SaveAs(flux);
        string numeSursa = s is null ? "" : "_" + new string(FaraDiacritice(s).Select(ch => char.IsLetterOrDigit(ch) ? ch : '_').ToArray());
        return ($"Salarii_{FaraDiacritice(b.Banca.Nume).Replace(' ', '_')}{numeSursa}_{l:yyyy}_{l:MM}.xlsx", flux.ToArray());
    }

    /// <summary>
    /// Fișierul de plăți salarii BCR („Instrucțiuni de configurare fișiere de plăți salarii”): text cu „|”, primul rând
    /// convenția, totalul, contul spitalului, valuta și data plății, apoi câte un rând pe persoană (suma, IBAN-ul, numărul
    /// ordinului, numele, detaliile, CNP-ul). Numele recomandat: aallzzhhmm.csv.
    /// </summary>
    public (string Nume, byte[] Continut) FisierBcr(DateOnly luna, long bancaId, FisierBcrDate d, DateTime acum, string? sursa = null)
    {
        var v = new Validare();
        v.Verifica(d.DataPlata >= DateOnly.FromDateTime(acum), "dataPlata", "Data plății nu poate fi în trecut (BCR nu primește fișierul).");
        string detalii = d.Detalii.Trim();
        v.Verifica(detalii.Length > 0, "detalii", "Scrieți textul plății (ex. „Salariu septembrie 2026”).");
        v.Verifica(detalii.Length <= 140, "detalii", "Textul plății poate avea cel mult 140 de caractere.");
        v.Verifica(detalii.Length == 0 || CaractereBcr(FaraDiacritice(detalii)) == FaraDiacritice(detalii), "detalii",
            "Textul plății poate avea doar litere, cifre, spații și semnele / - ? : ( ) . , ' + _ & ;");
        v.AruncaDacaAreProbleme();

        var (_, b, _) = Banca(luna, bancaId, faraProblemeBanca: true, sursa);
        if (b.Banca.FormatFisier != FormatFisierBanca.Bcr)
        {
            throw new CerereInvalidaException($"Pentru {b.Banca.Nume.Trim()} se face lista Excel, nu fișierul BCR.");
        }
        string data = d.DataPlata.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
        var sb = new StringBuilder();
        // Convenția e scrisă de om: fără „|” sau rânduri noi, care ar strica fișierul (auditul, M-6).
        string conventie = CaractereBcr(FaraDiacritice(b.Banca.Conventie)).Trim() is { Length: > 0 } c ? c : "OPM";
        sb.Append(CultureInfo.InvariantCulture, $"{conventie}|{Suma(b.Plati.Sum(x => x.Suma))}|{ContBancar.Normalizeaza(b.Banca.ContPlatitor)}|{(b.Banca.ValutaCont.Trim() is { Length: > 0 } valuta ? valuta : ValutaBcr)}|{data}|{data}|{data}\r\n");
        string text = CaractereBcr(FaraDiacritice(detalii));
        foreach (var (p, nr) in b.Plati.Select((x, i) => (x, i + 1)))
        {
            string nume = CaractereBcr(FaraDiacritice($"{p.Nume} {p.Prenume}")).Trim();
            nume = nume.Length > 35 ? nume[..35].TrimEnd() : nume;
            sb.Append(CultureInfo.InvariantCulture, $"{Suma(p.Suma)}||||{p.Iban}|{nr}|{nume}|{text}||{p.Cnp}|||N|6\r\n");
        }
        return ($"{acum:yyMMddHHmm}.csv", Encoding.ASCII.GetBytes(sb.ToString()));
    }

    // ------------------------------------------------------------------ pregătirea

    private sealed record Plata(long Marca, string Nume, string Prenume, string Cnp, string Iban, decimal Suma);

    private sealed record GrupaBanca(Banca Banca, List<Plata> Plati, List<string> Probleme);

    private sealed record Pregatire(DateOnly Luna, DateTimeOffset? DataCalcul, decimal TotalCard, List<GrupaBanca> Banci, List<ProblemaDto> Probleme,
        List<string> Surse, string? Sursa);

    private (DateOnly Luna, GrupaBanca Banca, string? Sursa) Banca(DateOnly luna, long bancaId, bool faraProblemeBanca, string? sursa)
    {
        var p = Pregateste(luna, LuniCalculate(), sursa);
        var b = p.Banci.FirstOrDefault(x => x.Banca.Id == bancaId)
            ?? throw new CerereInvalidaException($"În {p.Luna:MM.yyyy} nu se plătește nimic pe card la această bancă"
                + (p.Sursa is null ? "." : $" din sursa „{p.Sursa}”."));
        if (faraProblemeBanca && b.Probleme.Count > 0)
        {
            throw new CerereInvalidaException(string.Join(" ", b.Probleme));
        }
        return (p.Luna, b, p.Sursa);
    }

    private List<DateOnly> LuniCalculate() =>
        db.Rezultate.AsNoTracking().Select(r => r.Luna).Distinct().OrderByDescending(l => l).ToList();

    private Pregatire Pregateste(DateOnly? luna, List<DateOnly> luni, string? sursa)
    {
        var l = luna is { } z ? LuniSpital.PrimaZiDinLuna(z) : luni[0];
        if (!luni.Contains(l))
        {
            throw new CerereInvalidaException($"Luna {l:MM.yyyy} nu e calculată; plata pe card se face după „Calculează luna”.");
        }
        var rezultate = db.Rezultate.AsNoTracking().Where(r => r.Luna == l).ToList();
        var dataCalcul = rezultate.Max(r => (DateTimeOffset?)r.DataCalcul);
        var cuCard = rezultate.Where(r => r.SumaCard != 0).ToList();
        var idContracte = cuCard.Select(r => r.ContractId).ToHashSet();
        var contracte = db.Contracte.AsNoTracking().Where(c => idContracte.Contains(c.Id))
            .Select(c => new { c.Id, c.Marca, c.PersoanaId, c.NrCard, c.BancaId, c.SursaFinantare }).ToDictionary(c => c.Id);
        // Sursa de finanțare nu are istoric: într-o lună închisă, cea păstrată la închidere (ca recapitulația și nota).
        var laInchidere = db.ValoriLuna.AsNoTracking().Where(v => v.Luna == l && idContracte.Contains(v.ContractId) && v.DateLaInchidere != null)
            .Select(v => new { v.ContractId, v.DateLaInchidere }).AsEnumerable()
            .ToDictionary(v => v.ContractId, v => v.DateLaInchidere!.SursaFinantare);
        string SursaContract(long id) =>
            (laInchidere.TryGetValue(id, out var s) ? s : contracte[id].SursaFinantare).Trim() is { Length: > 0 } t ? t : FaraSursa;
        var surse = idContracte.Select(SursaContract).Distinct().Order(StringComparer.Create(Ro, true)).ToList();
        string? aleasa = string.IsNullOrWhiteSpace(sursa) ? null
            : surse.FirstOrDefault(s => s.Equals(sursa.Trim(), StringComparison.CurrentCultureIgnoreCase))
              ?? throw new CerereInvalidaException($"În {l:MM.yyyy} nimeni nu e plătit pe card din sursa „{sursa.Trim()}”.");
        if (aleasa is not null)
        {
            cuCard = cuCard.Where(r => SursaContract(r.ContractId) == aleasa).ToList();
        }
        var idPersoane = contracte.Values.Select(c => c.PersoanaId).ToHashSet();
        var persoane = db.Persoane.AsNoTracking().Where(p => idPersoane.Contains(p.Id))
            .Select(p => new { p.Id, p.Nume, p.Prenume, p.CnpCriptat }).ToDictionary(p => p.Id);
        var banci = db.Banci.AsNoTracking().OrderBy(b => b.Id).ToList();

        var probleme = new List<ProblemaDto>();
        var grupe = new Dictionary<long, (Banca Banca, List<Plata> Plati)>();
        foreach (var g in cuCard.GroupBy(r => contracte[r.ContractId].PersoanaId))
        {
            var pers = persoane[g.Key];
            var contr = g.Select(r => contracte[r.ContractId]).OrderBy(c => c.Marca).ToList();
            long marca = contr[0].Marca;
            string numeComplet = $"{pers.Nume.Trim()} {pers.Prenume.Trim()}";
            decimal suma = g.Sum(r => r.SumaCard);
            void Problema(string mesaj) => probleme.Add(new ProblemaDto(marca, numeComplet, TipProbleme, $"{mesaj} Suma de {suma.ToString("N0", Ro)} lei nu intră în niciun fișier.", false));

            var conturi = contr.Select(c => ContBancar.Normalizeaza(c.NrCard)).Where(c => c != "").Distinct().ToList();
            if (suma < 0)
            {
                Problema("Suma pe card e negativă.");
                continue;
            }
            if (conturi.Count == 0)
            {
                Problema("Nu are cont bancar în fișă.");
                continue;
            }
            if (conturi.Count > 1)
            {
                Problema($"Contractele lui au conturi diferite ({string.Join(", ", conturi)}); lăsați același cont la toate.");
                continue;
            }
            string cont = conturi[0];
            if (ContBancar.Verifica(cont) is { } eroare)
            {
                Problema($"Contul „{cont}” nu e corect: {eroare}");
                continue;
            }
            // Banca: după codul din IBAN (cea din fișă, dacă au mai multe același cod); la un număr de card, cea din fișă.
            string cod = CoduriBanci.DinIban(cont);
            var dinFisa = contr.Select(c => c.BancaId).FirstOrDefault(x => x is not null);
            var banca = cod != ""
                ? banci.Where(b => b.CodIban.Trim().Equals(cod, StringComparison.OrdinalIgnoreCase)).OrderBy(b => b.Id == dinFisa ? 0 : 1).FirstOrDefault()
                  ?? (dinFisa is { } f1 ? banci.FirstOrDefault(b => b.Id == f1 && b.CodIban.Trim() == "") : null)
                : dinFisa is { } f ? banci.FirstOrDefault(b => b.Id == f) : null;
            if (banca is null)
            {
                Problema(cod != ""
                    ? $"Nicio bancă din Nomenclatoare → Bănci nu are codul „{cod}” (din IBAN). Completați codul la banca lui."
                    : "Nu se știe banca: alegeți-o în fișa angajatului.");
                continue;
            }
            string cnp = protectie.Decripteaza(pers.CnpCriptat);
            if (!grupe.TryGetValue(banca.Id, out var grupa))
            {
                grupa = (banca, []);
                grupe[banca.Id] = grupa;
            }
            grupa.Plati.Add(new Plata(marca, pers.Nume.Trim(), pers.Prenume.Trim(), cnp, cont, suma));
        }

        var rezultat = grupe.Values.OrderBy(x => x.Banca.Nume, StringComparer.Create(Ro, true)).Select(x =>
        {
            var plati = x.Plati.OrderBy(p => p.Nume, StringComparer.Create(Ro, true)).ThenBy(p => p.Prenume, StringComparer.Create(Ro, true)).ToList();
            return new GrupaBanca(x.Banca, plati, ProblemeBanca(x.Banca, plati));
        }).ToList();
        return new Pregatire(l, dataCalcul, cuCard.Sum(r => r.SumaCard), rezultat,
            probleme.OrderBy(p => p.Marca).ToList(), surse, aleasa);
    }

    /// <summary>Ce oprește fișierul unei bănci (la lista Excel, nimic).</summary>
    private static List<string> ProblemeBanca(Banca b, List<Plata> plati)
    {
        var probleme = new List<string>();
        if (b.FormatFisier != FormatFisierBanca.Bcr)
        {
            return probleme;
        }
        string cont = ContBancar.Normalizeaza(b.ContPlatitor);
        if (cont == "")
        {
            probleme.Add($"Lipsește contul spitalului la {b.Nume.Trim()} (din care se plătesc salariile): completați-l în Nomenclatoare → Bănci.");
        }
        else if (ContBancar.Verifica(cont) is not null || !cont.StartsWith("RO", StringComparison.Ordinal))
        {
            probleme.Add($"Contul spitalului la {b.Nume.Trim()} („{cont}”) nu e un IBAN corect: verificați-l în Nomenclatoare → Bănci.");
        }
        var carduri = plati.Where(p => !p.Iban.StartsWith("RO", StringComparison.Ordinal)).ToList();
        if (carduri.Count > 0)
        {
            probleme.Add($"Fișierul BCR cere IBAN, nu număr de card: {string.Join(", ", carduri.Take(5).Select(p => $"marca {p.Marca}"))}"
                + (carduri.Count > 5 ? $" și încă {carduri.Count - 5}" : "") + ". Treceți IBAN-ul în fișa lor.");
        }
        return probleme;
    }

    /// <summary>În luna de lucru: datele s-au schimbat după calcul (statul de plată și plata nu mai sunt la zi).</summary>
    private string? Avertisment(DateOnly luna)
    {
        if (!db.Luni.AsNoTracking().Any(x => x.Luna == luna && !x.Inchisa) || new LuniSpital(db).LunaDeLucru() != luna)
        {
            return null;
        }
        try
        {
            return new ServiciuInchidere(db).Verifica().Probleme.FirstOrDefault(p => p.StartsWith("Datele s-au schimbat", StringComparison.Ordinal));
        }
        catch (CerereInvalidaException)
        {
            return null;
        }
    }

    private static string DetaliiImplicite(DateOnly luna) => $"Salariu {luna.ToString("MMMM yyyy", Ro)}";

    private static string Text(Plata p, CampListaBanca camp) => camp switch
    {
        CampListaBanca.Iban => p.Iban,
        CampListaBanca.Nume => p.Nume,
        CampListaBanca.Prenume => p.Prenume,
        CampListaBanca.NumeComplet => $"{p.Nume} {p.Prenume}",
        CampListaBanca.Cnp => p.Cnp,
        _ => "",
    };

    private static string Suma(decimal s) => s.ToString("0.##", CultureInfo.InvariantCulture);

    internal static string FaraDiacritice(string text) =>
        new string(text.Normalize(NormalizationForm.FormD)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray()).Normalize(NormalizationForm.FormC);

    /// <summary>Caracterele primite de BCR în nume și detalii: litere, cifre, spațiu și / - ? : ( ) . , ' + _ &amp; ; (restul devin spațiu).</summary>
    internal static string CaractereBcr(string text) =>
        new(text.Select(c => char.IsAsciiLetterOrDigit(c) || "/-?:().,'+ _&;".Contains(c) ? c : ' ').ToArray());
}
