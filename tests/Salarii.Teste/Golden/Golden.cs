using System.Text;
using Salarii.Calcul;
using Salarii.Import;
using Salarii.Import.Tabele;

namespace Salarii.Teste.Golden;

/// <summary>O valoare calculată de noul motor care diferă de cea salvată de programul vechi.</summary>
public sealed record Diferenta(long Marca, string Camp, decimal Vechi, decimal Nou);

/// <summary>Rezultatele calculului lunii: perechi (fișa veche, rezultatul nou) și mărcile care n-au putut fi calculate.</summary>
public sealed record CalculLuna(int TotalActivi, IReadOnlyList<(Fispers Fisa, RezultatCalcul Rezultat)> Rezultate,
    IReadOnlyList<string> Erori);

/// <summary>Datele comune testelor golden (copia pseudonimizată, încărcată o singură dată).</summary>
public static class Golden
{
    private static readonly Lazy<(DateLegacy Date, ConversieCalcul Conversie)?> Incarcare = new(() =>
    {
        var dir = CaleDate.Gaseste();
        if (dir is null || !Directory.Exists(dir))
        {
            return null;
        }
        var date = DateLegacy.Incarca(dir);
        return (date, new ConversieCalcul(date));
    });

    public static (DateLegacy Date, ConversieCalcul Conversie) DateSauSari()
    {
        var d = Incarcare.Value;
        Assert.SkipWhen(d is null, "Copia de date (DATA_DIR) nu e disponibilă pe acest calculator.");
        return d!.Value;
    }

    private static readonly Lazy<CalculLuna> Calcul = new(() =>
    {
        var (date, conversie) = Incarcare.Value!.Value;
        // Programul vechi calculează doar angajații activi (bifa „DOAR Angajatii activi”, implicit pusă);
        // fișele celorlalți păstrează valori vechi și nu sunt rezultate ale lunii.
        // În ordinea mărcilor: la cumulul de funcții, contractele cu marcă mai mică ale aceleiași persoane sunt deja
        // calculate, iar sumele lor intră în calculul pe CNP (setarea 91).
        var activi = date.Fispers.Where(f => f.ACTIV).OrderBy(f => f.MARCA).ToList();
        var rezultate = new List<(Fispers, RezultatCalcul)>();
        var erori = new List<string>();
        var peCnp = new Dictionary<decimal, SumeContributiiCnp>();
        // La pseudonimizare numerele de card au fost golite. Dacă nicio fișă nu mai are card, testul presupune că toți
        // angajații au card (în programul vechi restul de plată în numerar e 0 la toți, deci totul s-a plătit pe card).
        bool faraCarduri = date.Fispers.All(f => string.IsNullOrWhiteSpace(f.NRCARD));
        foreach (var f in activi)
        {
            try
            {
                var intrare = conversie.Intrare(f);
                if (faraCarduri)
                {
                    intrare = intrare with { AreCard = true };
                }
                if (conversie.CumulPeCnp && peCnp.TryGetValue(f.CNP, out var anterioare))
                {
                    intrare = intrare with { ContributiiAlteContracte = anterioare };
                }
                var rezultat = CalculSalariu.Calculeaza(intrare, conversie.Parametri);
                peCnp[f.CNP] = peCnp.TryGetValue(f.CNP, out var suma) ? suma + rezultat.PentruCumul() : rezultat.PentruCumul();
                rezultate.Add((f, rezultat));
            }
            catch (Exception ex) when (ex is DateInvalideException or NotSupportedException)
            {
                erori.Add($"marca {f.MARCA}: {ex.Message}");
            }
        }
        return new CalculLuna(activi.Count, rezultate, erori);
    });

    /// <summary>Rezultatele noului motor pentru toți angajații activi din copie (calculate o singură dată).</summary>
    public static CalculLuna CalculeazaLunaSauSari()
    {
        DateSauSari();
        return Calcul.Value;
    }

    /// <summary>Compară câmpurile alese și verifică că nu sunt diferențe; raportul se scrie în ieșirea testului.</summary>
    public static void VerificaIdentic(ITestOutputHelper iesire, Action<List<Diferenta>, Fispers, RezultatCalcul> compara)
    {
        var calcul = CalculeazaLunaSauSari();
        Assert.NotEmpty(calcul.Rezultate);
        var diferente = new List<Diferenta>();
        foreach (var (f, r) in calcul.Rezultate)
        {
            compara(diferente, f, r);
        }
        var raport = Raport(diferente, calcul.TotalActivi);
        iesire.WriteLine(raport);
        foreach (var e in calcul.Erori)
        {
            iesire.WriteLine("Necalculat: " + e);
        }
        Assert.True(diferente.Count == 0 && calcul.Erori.Count == 0,
            raport + (calcul.Erori.Count > 0
                ? $"\n{calcul.Erori.Count} angajați necalculați:\n  " + string.Join("\n  ", calcul.Erori)
                : ""));
    }

    /// <summary>
    /// Raport lizibil: câte diferențe are fiecare câmp și primele exemple. Conține doar mărci și sume,
    /// fără nume sau CNP-uri; nu se salvează în git.
    /// </summary>
    public static string Raport(IReadOnlyCollection<Diferenta> diferente, int totalAngajati, int exemplePeCamp = 10)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"{diferente.Select(d => d.Marca).Distinct().Count()} din {totalAngajati} angajați au diferențe.");
        foreach (var g in diferente.GroupBy(d => d.Camp))
        {
            sb.AppendLine($"  {g.Key}: {g.Count()} diferențe");
            foreach (var d in g.Take(exemplePeCamp))
            {
                sb.AppendLine($"      marca {d.Marca}: vechi {d.Vechi}, nou {d.Nou} (dif. {d.Nou - d.Vechi:+0.##;-0.##})");
            }
        }
        return sb.ToString();
    }

    public static void Compara(List<Diferenta> lista, Fispers f, string camp, decimal vechi, decimal nou)
    {
        if (vechi != nou)
        {
            lista.Add(new Diferenta(f.MARCA, camp, vechi, nou));
        }
    }

    /// <summary>
    /// Greșeală cunoscută a programului vechi: dacă angajatul are concediu de odihnă sau evenimente speciale, la
    /// calculul indemnizației din istoric variabila SalBazaZl rămâne cu salariul de acum 3 luni, iar formula
    /// sindicatului care folosește SalBazaZl îl ia pe acela. Noul program folosește salariul lunii curente; diferența
    /// apare doar dacă salariul s-a schimbat (de ex. contract încheiat în cursul lunii).
    /// </summary>
    public static bool SindicatDinIstoric(ConversieCalcul conversie, Fispers f) =>
        f.ORECO + f.ORE_CE != 0
        && conversie.Intrare(f).Sindicat.Formula.Contains("SALBAZAZL", StringComparison.OrdinalIgnoreCase);
}
