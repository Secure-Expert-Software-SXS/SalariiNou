using System.Text;
using Salarii.Import;
using Salarii.Import.Tabele;

namespace Salarii.Teste.Golden;

/// <summary>O valoare calculată de noul motor care diferă de cea salvată de programul vechi.</summary>
public sealed record Diferenta(long Marca, string Camp, decimal Vechi, decimal Nou);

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
}
