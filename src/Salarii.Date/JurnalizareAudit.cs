using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Salarii.Domeniu;

namespace Salarii.Date;

/// <summary>
/// Jurnalul de audit, comun bazei unui spital și catalogului: la fiecare salvare se scrie automat, în aceeași
/// tranzacție, câte un rând în jurnal_audit pentru fiecare rând adăugat, modificat sau șters (cine, când, ce, valorile
/// vechi și noi). Câmpurile criptate apar ca „[criptat]”, iar parolele și codurile de securitate ca „[secret]”.
/// </summary>
public sealed class JurnalizareAudit(DbContext db)
{
    private sealed record ModificareInCurs(EntityEntry Rand, string Tabel, string Operatie, string? ValoriVechi,
        IReadOnlyList<string> Proprietati, string? Cheie);

    /// <summary>Utilizatorul care face modificările (se completează din autentificare; implicit „sistem”).</summary>
    public string Utilizator { get; set; } = "sistem";

    /// <summary>Se oprește doar la importul inițial, care scrie în schimb un singur rând-rezumat.</summary>
    public bool Activ { get; set; } = true;

    public int Salveaza(Func<bool, int> salvareDeBaza, bool acceptAllChangesOnSuccess)
    {
        var modificari = AdunaModificari();
        if (modificari.Count == 0)
        {
            return salvareDeBaza(acceptAllChangesOnSuccess);
        }
        using var tranzactie = db.Database.CurrentTransaction is null ? db.Database.BeginTransaction() : null;
        // Prima salvare acceptă modificările, altfel a doua (cea a jurnalului) le-ar scrie încă o dată.
        int n = salvareDeBaza(true);
        db.Set<JurnalAudit>().AddRange(RanduriJurnal(modificari));
        salvareDeBaza(acceptAllChangesOnSuccess);
        tranzactie?.Commit();
        return n;
    }

    public async Task<int> SalveazaAsync(Func<bool, CancellationToken, Task<int>> salvareDeBaza, bool acceptAllChangesOnSuccess,
        CancellationToken ct)
    {
        var modificari = AdunaModificari();
        if (modificari.Count == 0)
        {
            return await salvareDeBaza(acceptAllChangesOnSuccess, ct);
        }
        await using var tranzactie = db.Database.CurrentTransaction is null ? await db.Database.BeginTransactionAsync(ct) : null;
        int n = await salvareDeBaza(true, ct);
        db.Set<JurnalAudit>().AddRange(RanduriJurnal(modificari));
        await salvareDeBaza(acceptAllChangesOnSuccess, ct);
        if (tranzactie is not null)
        {
            await tranzactie.CommitAsync(ct);
        }
        return n;
    }

    /// <summary>Înainte de salvare: ce se schimbă și valorile vechi (după salvare nu mai sunt disponibile).</summary>
    private List<ModificareInCurs> AdunaModificari()
    {
        if (!Activ)
        {
            return [];
        }
        db.ChangeTracker.DetectChanges();
        var lista = new List<ModificareInCurs>();
        foreach (var r in db.ChangeTracker.Entries())
        {
            if (r.Entity is JurnalAudit or IFaraJurnalAudit || r.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted))
            {
                continue;
            }
            string tabel = r.Metadata.GetTableName() ?? r.Metadata.ClrType.Name;
            switch (r.State)
            {
                case EntityState.Added:
                    lista.Add(new(r, tabel, "Adaugare", null, ToateProprietatile(r), null));
                    break;
                case EntityState.Modified:
                    var schimbate = r.Properties.Where(p => p.IsModified && !Equals(p.OriginalValue, p.CurrentValue))
                        .Select(p => p.Metadata.Name).ToList();
                    if (schimbate.Count > 0)
                    {
                        // Cu ce s-a schimbat se scrie și al cui e rândul (contractul, persoana), ca jurnalul unui angajat
                        // să-și găsească și modificările.
                        var cuAl = schimbate.Concat(Identificare.Where(i => r.Metadata.FindProperty(i) is not null && !schimbate.Contains(i))).ToList();
                        lista.Add(new(r, tabel, "Modificare", Json(r, cuAl, originale: true), cuAl, Cheie(r)));
                    }
                    break;
                case EntityState.Deleted:
                    lista.Add(new(r, tabel, "Stergere", Json(r, ToateProprietatile(r), originale: true), [], Cheie(r)));
                    break;
            }
        }
        return lista;
    }

    /// <summary>După salvare: cheile generate sunt cunoscute, se scriu rândurile de jurnal.</summary>
    private List<JurnalAudit> RanduriJurnal(List<ModificareInCurs> modificari)
    {
        var acum = DateTimeOffset.UtcNow;
        return modificari.Select(m => new JurnalAudit
        {
            Data = acum,
            Utilizator = Utilizator,
            Tabel = m.Tabel,
            Cheie = m.Cheie ?? Cheie(m.Rand),
            Operatie = m.Operatie,
            ValoriVechi = m.ValoriVechi,
            ValoriNoi = m.Operatie == "Stergere" ? null : Json(m.Rand, m.Proprietati, originale: false),
        }).ToList();
    }

    /// <summary>Câmpurile care spun al cui e un rând (contractul, persoana, codul unei setări); se scriu și la modificările care nu le schimbă.</summary>
    private static readonly string[] Identificare = ["ContractId", "PersoanaId", "Cod"];

    // Versiunea rândului (xmin) se schimbă la orice scriere: nu spune nimic despre ce s-a modificat.
    private static List<string> ToateProprietatile(EntityEntry r) => r.Properties.Select(p => p.Metadata.Name).Where(n => n != "Versiune").ToList();

    private static string Cheie(EntityEntry r)
    {
        var cheie = r.Metadata.FindPrimaryKey()!.Properties;
        return string.Join(",", cheie.Select(p => Convert.ToString(r.Property(p.Name).CurrentValue,
            System.Globalization.CultureInfo.InvariantCulture)));
    }

    private static readonly HashSet<string> DateMedicale = ["CodDiagnostic", "CodUrgenta", "CodBoalaContagioasa"];

    /// <summary>Parolele (hash-ul lor) și codurile de securitate nu se copiază în jurnal.</summary>
    public static bool EsteSecret(string proprietate) =>
        proprietate.Contains("Password", StringComparison.OrdinalIgnoreCase)
        || proprietate.Contains("SecurityStamp", StringComparison.OrdinalIgnoreCase)
        || proprietate.Contains("Token", StringComparison.OrdinalIgnoreCase)
        || proprietate.Contains("Parola", StringComparison.OrdinalIgnoreCase);

    private static string Json(EntityEntry r, IEnumerable<string> proprietati, bool originale)
    {
        var valori = new SortedDictionary<string, object?>(StringComparer.Ordinal);
        foreach (var nume in proprietati)
        {
            var p = r.Property(nume);
            object? valoare = originale ? p.OriginalValue : p.CurrentValue;
            valori[nume] = p.Metadata.ClrType == typeof(byte[]) ? "[criptat]"
                : EsteSecret(nume) || (nume == "Value" && r.Metadata.ClrType.Name.StartsWith("IdentityUserToken", StringComparison.Ordinal)) ? "[secret]"
                // Jurnalul se citește de mai mulți și se păstrează mult (auditul, M-7): diagnosticul nu intră, contul doar cu ultimele cifre.
                : DateMedicale.Contains(nume) ? (string.IsNullOrWhiteSpace(valoare as string) ? valoare : "[date medicale]")
                : nume == "NrCard" && (valoare as string)?.Trim() is { Length: > 4 } cont ? "…" + cont[^4..]
                : valoare;
        }
        return JsonSerializer.Serialize(valori);
    }
}
