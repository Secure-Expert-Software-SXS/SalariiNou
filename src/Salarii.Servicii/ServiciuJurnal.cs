using System.Globalization;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Salarii.Date;
using Salarii.Domeniu;

namespace Salarii.Servicii;

// Jurnalul modificărilor, pentru ecranul „Jurnalul modificărilor”: cine, când, ce a schimbat, cu valorile de dinainte și
// de după, în cuvintele utilizatorului (nu numele tabelelor și ale coloanelor). Jurnalul se scrie singur la fiecare
// salvare (JurnalizareAudit) și nu se modifică niciodată; aici doar se citește.

/// <param name="Inainte">Gol la o adăugare.</param>
/// <param name="Dupa">Gol la o ștergere.</param>
public sealed record CampModificatDto(string Camp, string? Inainte, string? Dupa);

/// <param name="Ce">Ce s-a schimbat, ex. „Concedii”, „Setări”.</param>
/// <param name="Operatie">„Adăugare”, „Modificare”, „Ștergere” sau descrierea unei operații a lunii (calcul, închidere, import).</param>
/// <param name="Marca">Angajatul la care e modificarea, când e una a unui angajat.</param>
/// <param name="Detaliu">Ce rând anume, când nu e al unui angajat: ziua din calendar, numele setării sau al parametrului.</param>
public sealed record RandJurnalDto(long Id, DateTimeOffset Data, string Utilizator, string Ce, string Operatie, long? Marca,
    string? Angajat, string? Detaliu, List<CampModificatDto> Campuri);

/// <param name="MaiSunt">Sunt și modificări mai vechi (se cer cu <c>inainte</c> = cel mai mic Id arătat).</param>
public sealed record JurnalDto(List<RandJurnalDto> Randuri, bool MaiSunt, List<string> Utilizatori, List<ElementCodDto> Categorii);

/// <param name="Ce">Codul unei categorii (din <see cref="JurnalDto.Categorii"/>).</param>
/// <param name="Inainte">Doar modificările cu Id mai mic (pagina următoare).</param>
public sealed record FiltruJurnal(DateOnly? DeLa = null, DateOnly? PanaLa = null, string? Utilizator = null, long? Marca = null,
    string? Ce = null, long? Inainte = null);

public sealed class ServiciuJurnal(SalariiDbContext db)
{
    public const int Pagina = 100;

    // Numele tabelelor, în cuvintele ecranelor. Tabelele care lipsesc apar cu numele lor.
    private static readonly Dictionary<string, string> Categorii = new()
    {
        ["persoane"] = "Date personale",
        ["persoane_intretinere"] = "Persoane în întreținere",
        ["contracte"] = "Contract",
        ["contracte_incadrari"] = "Încadrare",
        ["salarii_tarifare"] = "Salariul tarifar",
        ["sporuri_acordate"] = "Sporurile angajatului",
        ["valori_referinta"] = "Valori de referință",
        ["concedii"] = "Concedii",
        ["certificate_medicale"] = "Concedii medicale",
        ["ore_speciale"] = "Pontaj",
        ["garzi"] = "Gărzi",
        ["prime"] = "Prime",
        ["retineri_contract"] = "Rețineri",
        ["ajutoare_deces"] = "Ajutoare de deces",
        ["valori_luna"] = "Angajatul în lună",
        ["luni"] = "Lunile de lucru",
        ["luni_calcul"] = "Închiderea lunii",
        ["rezultate_luna"] = "Calculul lunii",
        ["probleme_luna"] = "Problemele lunii",
        ["sume_platite_anterior"] = "Sume plătite înainte",
        ["calendar"] = "Zile libere",
        ["setari"] = "Setări",
        ["setari_program_vechi"] = "Setări din programul vechi",
        ["parametri_legali"] = "Parametri legali",
        ["grila_impozit"] = "Parametri legali",
        ["grila_vechime"] = "Parametri legali",
        ["procente_concediu_medical"] = "Parametri legali",
        ["transe_concediu_medical"] = "Parametri legali",
        ["functii"] = "Nomenclatoare: funcții",
        ["locuri_munca"] = "Nomenclatoare: locuri de muncă",
        ["sporuri"] = "Nomenclatoare: sporuri",
        ["plafonari_sporuri"] = "Nomenclatoare: sporuri",
        ["tipuri_retinere"] = "Nomenclatoare: rețineri",
        ["sindicate"] = "Nomenclatoare: sindicate",
        ["banci"] = "Nomenclatoare: bănci",
        ["tipuri_prima"] = "Nomenclatoare: prime",
        ["tipuri_concediu"] = "Nomenclatoare: concedii",
        ["tipuri_concediu_medical"] = "Nomenclatoare: concedii medicale",
        ["tipuri_garda"] = "Nomenclatoare: gărzi",
        ["ore_lunare_garda"] = "Nomenclatoare: gărzi",
        ["regimuri_lucru"] = "Nomenclatoare: regimuri de lucru",
        ["grade"] = "Nomenclatoare: grade",
        ["gradatii"] = "Nomenclatoare: gradații",
        ["grade_handicap"] = "Nomenclatoare: grade de handicap",
        ["tipuri_bursa"] = "Nomenclatoare: burse",
        ["note_contabile_randuri"] = "Nota contabilă",
        ["*"] = "Import",
    };

    private static readonly Dictionary<string, string> Operatii = new()
    {
        ["Adaugare"] = "Adăugare",
        ["Modificare"] = "Modificare",
        ["Stergere"] = "Ștergere",
    };

    // Câmpuri care nu spun nimic utilizatorului: cheile interne și amprenta CNP-ului.
    private static readonly HashSet<string> Ascunse = ["Id", "ContractId", "PersoanaId", "CnpAmprenta", "Ordine"];

    // Numele câmpurilor, cu diacritice; restul se despart singure („OreNoapte” → „Ore noapte”).
    private static readonly Dictionary<string, string> NumeCampuri = new()
    {
        ["DeLa"] = "De la",
        ["PanaLa"] = "Până la",
        ["CnpCriptat"] = "CNP",
        ["Lucratoare"] = "Zi lucrătoare",
        ["Data"] = "Data",
        ["Marca"] = "Marca",
        ["ValabilDeLa"] = "Valabil de la",
        ["SalariuGradatie0"] = "Salariul la bază",
        ["SalariuGradatie1"] = "Salariul la gradația 1 (gradul I)",
        ["SalariuGradatie2"] = "Salariul la gradația 2 (gradul II)",
        ["SalariuGradatie3"] = "Salariul la gradația 3",
        ["SalariuGradatie4"] = "Salariul la gradația 4",
        ["SalariuGradatie5"] = "Salariul la gradația 5",
        ["ValabilPanaLa"] = "Valabil până la",
        ["Premii"] = "Premii",
        ["Diferente"] = "Diferențe de salariu",
        ["CoPlatit"] = "Concediu de odihnă compensat",
        ["ProcentSporSuplimentar"] = "Spor suplimentar (procent)",
        ["SporSuplimentarFix"] = "Spor suplimentar (lei)",
        ["DiferentaCMUnitate"] = "Diferență concediu medical (spitalul)",
        ["DiferentaCMAsigurari"] = "Diferență concediu medical (FNUASS)",
        ["DiferentaLunaAnterioaraUnitate"] = "Diferență pentru luna anterioară (spitalul)",
        ["DiferentaLunaAnterioaraAsigurari"] = "Diferență pentru luna anterioară (FNUASS)",
        ["DiferenteNet"] = "Diferențe la salariul net",
        ["DiferenteBursa"] = "Diferențe la bursă",
        ["ImpozitDiferenta"] = "Diferență de impozit",
        ["ImpozitNormaHranaSuplimentar"] = "Impozit suplimentar pe norma de hrană",
        ["NormaHranaManuala"] = "Norma de hrană scrisă de mână",
        ["NormaHrana"] = "Norma de hrană",
    };

    // Cuvintele fără diacritice din numele câmpurilor (codul nu le are), puse cum se scriu.
    private static readonly Dictionary<string, string> Cuvinte = new(StringComparer.OrdinalIgnoreCase)
    {
        ["lucratoare"] = "lucrătoare", ["functie"] = "funcție", ["functia"] = "funcția", ["munca"] = "muncă",
        ["plata"] = "plată", ["retinere"] = "reținere", ["retineri"] = "rețineri", ["suma"] = "sumă", ["sume"] = "sume",
        ["pana"] = "până", ["incadrare"] = "încadrare", ["absente"] = "absențe", ["intretinere"] = "întreținere",
        ["garda"] = "gardă", ["garzi"] = "gărzi", ["prima"] = "primă", ["denumire"] = "denumire", ["numar"] = "număr",
        ["luna"] = "luna", ["lunii"] = "lunii", ["indemnizatie"] = "indemnizație", ["baza"] = "baza", ["zilnica"] = "zilnică",
        ["medie"] = "medie", ["incetare"] = "încetare", ["angajare"] = "angajare", ["inlocuitor"] = "înlocuitor",
        ["anul"] = "anul", ["trecut"] = "trecut", ["noapte"] = "noapte", ["penalizare"] = "penalizare",
        ["repaos"] = "repaus", ["nemotivate"] = "nemotivate", ["procent"] = "procent", ["valoare"] = "valoare",
        ["calatorie"] = "călătorie", ["strain"] = "străin", ["adresa"] = "adresa", ["strada"] = "strada",
        ["judet"] = "județ", ["localitate"] = "localitate", ["cetatenie"] = "cetățenie", ["sanatate"] = "sănătate",
        ["casa"] = "casa", ["conditii"] = "condiții", ["norma"] = "normă", ["timp"] = "timp", ["partial"] = "parțial",
        ["inchisa"] = "închisă", ["inchiderii"] = "închiderii", ["platit"] = "plătit", ["platita"] = "plătită",
        ["bugetul"] = "bugetul", ["urgenta"] = "urgență", ["spitalizare"] = "spitalizare", ["sectie"] = "secție",
        ["batrinete"] = "bătrânețe", ["batranete"] = "bătrânețe", ["sindicat"] = "sindicat", ["banca"] = "bancă",
    };

    // Câmpurile care arată spre o listă a spitalului: se arată denumirea, nu numărul ei.
    private readonly Dictionary<string, Dictionary<long, string>> _liste = new();

    public JurnalDto Lista(FiltruJurnal f)
    {
        IQueryable<JurnalAudit> q = db.Jurnal.AsNoTracking();
        if (f.Inainte is { } inainte)
        {
            q = q.Where(j => j.Id < inainte);
        }
        if (f.DeLa is { } deLa)
        {
            var d = InceputZi(deLa);
            q = q.Where(j => j.Data >= d);
        }
        if (f.PanaLa is { } panaLa)
        {
            var d = InceputZi(panaLa.AddDays(1));
            q = q.Where(j => j.Data < d);
        }
        if (!string.IsNullOrWhiteSpace(f.Utilizator))
        {
            q = q.Where(j => j.Utilizator == f.Utilizator);
        }
        if (!string.IsNullOrWhiteSpace(f.Ce))
        {
            var tabele = Categorii.Where(c => c.Value == f.Ce).Select(c => c.Key).Append(f.Ce).ToList();
            q = q.Where(j => tabele.Contains(j.Tabel));
        }
        if (f.Marca is { } marca)
        {
            var c = db.Contracte.AsNoTracking().Where(x => x.Marca == marca).Select(x => new { x.Id, x.PersoanaId }).SingleOrDefault()
                ?? throw new CerereInvalidaException($"Nu există angajatul cu marca {marca}.");
            string id = c.Id.ToString(CultureInfo.InvariantCulture), persoana = c.PersoanaId.ToString(CultureInfo.InvariantCulture);
            // Valorile sunt jsonb: rândurile care au contractul sau persoana angajatului.
            string cuContract = $"{{\"ContractId\":{id}}}", cuPersoana = $"{{\"PersoanaId\":{persoana}}}";
            q = q.Where(j => (j.Tabel == "contracte" && j.Cheie == id) || (j.Tabel == "persoane" && j.Cheie == persoana)
                || (j.ValoriNoi != null && (EF.Functions.JsonContains(j.ValoriNoi, cuContract) || EF.Functions.JsonContains(j.ValoriNoi, cuPersoana)))
                || (j.ValoriVechi != null && (EF.Functions.JsonContains(j.ValoriVechi, cuContract) || EF.Functions.JsonContains(j.ValoriVechi, cuPersoana))));
        }
        var randuri = q.OrderByDescending(j => j.Id).Take(Pagina + 1).ToList();
        bool maiSunt = randuri.Count > Pagina;
        if (maiSunt)
        {
            randuri.RemoveAt(Pagina);
        }

        var contracte = db.Contracte.AsNoTracking().Select(c => new { c.Id, c.Marca, c.PersoanaId }).ToList();
        var nume = db.Persoane.AsNoTracking().Select(p => new { p.Id, p.Nume, p.Prenume }).ToDictionary(p => p.Id, p => $"{p.Nume} {p.Prenume}".Trim());
        var dupaContract = contracte.ToDictionary(c => c.Id);
        var dupaPersoana = contracte.GroupBy(c => c.PersoanaId).ToDictionary(g => g.Key, g => g.OrderBy(c => c.Marca).First());

        var rezultat = randuri.Select(j =>
        {
            var noi = Valori(j.ValoriNoi);
            var vechi = Valori(j.ValoriVechi);
            long? contractId = j.Tabel == "contracte" ? Numar(j.Cheie) : Id(noi, "ContractId") ?? Id(vechi, "ContractId");
            long? persoanaId = j.Tabel == "persoane" ? Numar(j.Cheie) : Id(noi, "PersoanaId") ?? Id(vechi, "PersoanaId");
            var c = contractId is { } ci && dupaContract.TryGetValue(ci, out var x) ? x
                : persoanaId is { } pi && dupaPersoana.TryGetValue(pi, out var y) ? y : null;
            persoanaId ??= c?.PersoanaId;
            string? angajat = persoanaId is { } p && nume.TryGetValue(p, out var n) ? n : null;
            return new RandJurnalDto(j.Id, j.Data, j.Utilizator, Categorii.GetValueOrDefault(j.Tabel, j.Tabel),
                Operatii.GetValueOrDefault(j.Operatie, j.Operatie), c?.Marca, angajat, Detaliu(j, noi, vechi), Campuri(j.Tabel, vechi, noi));
        }).ToList();

        var utilizatori = db.Jurnal.AsNoTracking().Select(j => j.Utilizator).Distinct().OrderBy(u => u).ToList();
        var categorii = Categorii.Values.Distinct().OrderBy(c => c, StringComparer.Create(new CultureInfo("ro-RO"), false))
            .Select(c => new ElementCodDto(c, c)).ToList();
        return new JurnalDto(rezultat, maiSunt, utilizatori, categorii);
    }

    private static string? Detaliu(JurnalAudit j, Dictionary<string, JsonElement> noi, Dictionary<string, JsonElement> vechi)
    {
        if (j.Tabel == "calendar" && DateOnly.TryParse(j.Cheie, CultureInfo.InvariantCulture, out var zi))
        {
            return $"ziua {zi:dd.MM.yyyy}";
        }
        string? cod = (noi.TryGetValue("Cod", out var a) ? a : vechi.TryGetValue("Cod", out var b) ? b : default) is { ValueKind: JsonValueKind.String } e
            ? e.GetString() : null;
        return (j.Tabel, cod) switch
        {
            (_, null) => null,
            ("setari", _) => SetariSpital.Exista(cod) ? SetariSpital.Definitie(cod).Denumire : cod,
            ("parametri_legali", _) => ValoriParametri.Definitie(cod)?.Denumire ?? cod,
            _ => null,
        };
    }

    private static DateTimeOffset InceputZi(DateOnly zi)
    {
        var ora = TimeZoneInfo.FindSystemTimeZoneById("Europe/Bucharest");
        var local = zi.ToDateTime(TimeOnly.MinValue);
        return new DateTimeOffset(local, ora.GetUtcOffset(local)).ToUniversalTime();
    }

    private static Dictionary<string, JsonElement> Valori(string? json)
    {
        if (string.IsNullOrEmpty(json))
        {
            return [];
        }
        try
        {
            using var doc = JsonDocument.Parse(json);
            return doc.RootElement.ValueKind == JsonValueKind.Object
                ? doc.RootElement.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.Clone())
                : [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private static long? Numar(string text) => long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) ? n : null;

    private static long? Id(Dictionary<string, JsonElement> v, string camp) =>
        v.TryGetValue(camp, out var e) && e.ValueKind == JsonValueKind.Number && e.TryGetInt64(out var n) ? n : null;

    private List<CampModificatDto> Campuri(string tabel, Dictionary<string, JsonElement> vechi, Dictionary<string, JsonElement> noi)
    {
        var lista = new List<CampModificatDto>();
        foreach (var camp in vechi.Keys.Union(noi.Keys).Distinct())
        {
            // Codul unei setări sau al unui parametru e deja în numele lui (Detaliu).
            if (Ascunse.Contains(camp) || camp == "Cod" && tabel is "setari" or "parametri_legali")
            {
                continue;
            }
            string? inainte = vechi.TryGetValue(camp, out var a) ? Text(camp, a) : null;
            string? dupa = noi.TryGetValue(camp, out var b) ? Text(camp, b) : null;
            // La o adăugare sau ștergere, câmpurile goale (sau zero, „nu”) nu spun nimic.
            if ((vechi.Count == 0 || noi.Count == 0) && (inainte ?? dupa) is null or "" or "0" or "nu")
            {
                continue;
            }
            lista.Add(new CampModificatDto(NumeCamp(tabel, camp), inainte, dupa));
        }
        return lista;
    }

    private string Text(string camp, JsonElement v)
    {
        switch (v.ValueKind)
        {
            case JsonValueKind.Null or JsonValueKind.Undefined:
                return "";
            case JsonValueKind.True:
                return "da";
            case JsonValueKind.False:
                return "nu";
            case JsonValueKind.Number:
                if (camp.EndsWith("Id", StringComparison.Ordinal) && v.TryGetInt64(out var id) && Denumire(camp, id) is { } d)
                {
                    return d;
                }
                return v.GetDecimal().ToString("#,##0.####", new CultureInfo("ro-RO"));
            case JsonValueKind.String:
                var s = v.GetString() ?? "";
                if (s == "[criptat]")
                {
                    return "(criptat)";
                }
                if (s == "[secret]")
                {
                    return "(ascuns)";
                }
                if (DateOnly.TryParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var zi))
                {
                    return zi.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
                }
                if (s.Length > 10 && s[4] == '-' && s[10] == 'T' && DateTimeOffset.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out var t))
                {
                    return TimeZoneInfo.ConvertTime(t, TimeZoneInfo.FindSystemTimeZoneById("Europe/Bucharest")).ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture);
                }
                return s;
            default:
                return v.GetRawText();
        }
    }

    private string? Denumire(string camp, long id)
    {
        if (!_liste.TryGetValue(camp, out var lista))
        {
            lista = camp switch
            {
                "FunctieId" => db.Functii.AsNoTracking().ToDictionary(x => x.Id, x => x.Denumire),
                "LocMuncaId" => db.LocuriMunca.AsNoTracking().ToDictionary(x => x.Id, x => x.Denumire),
                "SporId" => db.Sporuri.AsNoTracking().ToDictionary(x => x.Id, x => x.Denumire),
                "TipRetinereId" => db.TipuriRetinere.AsNoTracking().ToDictionary(x => x.Id, x => x.Denumire),
                "SindicatId" => db.Sindicate.AsNoTracking().ToDictionary(x => x.Id, x => x.Denumire),
                "BancaId" => db.Banci.AsNoTracking().ToDictionary(x => x.Id, x => x.Nume),
                "TipPrimaId" => db.TipuriPrima.AsNoTracking().ToDictionary(x => x.Id, x => x.Denumire),
                "TipConcediuId" => db.TipuriConcediu.AsNoTracking().ToDictionary(x => x.Id, x => x.Denumire),
                "TipConcediuMedicalId" => db.TipuriConcediuMedical.AsNoTracking().ToDictionary(x => x.Id, x => x.Denumire),
                "TipGardaId" => db.TipuriGarda.AsNoTracking().ToDictionary(x => x.Id, x => x.Denumire),
                "GradId" => db.Grade.AsNoTracking().ToDictionary(x => x.Id, x => x.Denumire),
                "GradatieId" => db.Gradatii.AsNoTracking().ToDictionary(x => x.Id, x => x.Denumire),
                "GradHandicapId" => db.GradeHandicap.AsNoTracking().ToDictionary(x => x.Id, x => x.Denumire),
                "TipBursaId" => db.TipuriBursa.AsNoTracking().ToDictionary(x => x.Id, x => x.Denumire),
                _ => [],
            };
            _liste[camp] = lista;
        }
        return lista.TryGetValue(id, out var d) ? d : null;
    }

    /// <summary>„OreNoapte” → „Ore noapte”, „FunctieId” → „Funcție”, cu diacriticele cuvintelor cunoscute.</summary>
    public static string NumeCamp(string tabel, string camp)
    {
        if (NumeCampuri.TryGetValue(camp, out var n))
        {
            return n;
        }
        if (tabel == "setari" && camp == "Valoare")
        {
            return "Valoarea";
        }
        string fara = camp.EndsWith("Id", StringComparison.Ordinal) && camp.Length > 2 ? camp[..^2] : camp;
        var cuvinte = new List<string>();
        var sb = new StringBuilder();
        for (int i = 0; i < fara.Length; i++)
        {
            char ch = fara[i];
            bool inceput = i > 0 && (char.IsUpper(ch) && !char.IsUpper(fara[i - 1]) || char.IsDigit(ch) && !char.IsDigit(fara[i - 1]));
            if (inceput)
            {
                cuvinte.Add(sb.ToString());
                sb.Clear();
            }
            sb.Append(ch);
        }
        cuvinte.Add(sb.ToString());
        var text = cuvinte.Select(c => Cuvinte.TryGetValue(c, out var d) ? d : c.ToLowerInvariant()).ToList();
        text[0] = char.ToUpper(text[0][0], CultureInfo.InvariantCulture) + text[0][1..];
        return string.Join(" ", text);
    }
}
