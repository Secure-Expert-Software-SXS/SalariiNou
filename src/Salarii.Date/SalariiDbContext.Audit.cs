using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Salarii.Domeniu;

namespace Salarii.Date;

// Jurnalul de audit: la fiecare salvare se scrie automat, în aceeași tranzacție, câte un rând în jurnal_audit pentru
// fiecare rând adăugat, modificat sau șters (cine, când, ce, valorile vechi și noi).
public partial class SalariiDbContext
{
    /// <summary>Utilizatorul care face modificările (se completează din autentificare; implicit „sistem”).</summary>
    public string Utilizator { get; set; } = "sistem";

    /// <summary>
    /// Se oprește doar la importul inițial din programul vechi (zeci de mii de rânduri), care scrie în schimb un singur
    /// rând de jurnal cu rezumatul importului.
    /// </summary>
    public bool AuditActiv { get; set; } = true;

    private sealed record ModificareInCurs(EntityEntry Rand, string Tabel, string Operatie, string? ValoriVechi,
        IReadOnlyList<string> Proprietati, string? Cheie);

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        var modificari = AdunaModificari();
        if (modificari.Count == 0)
        {
            return base.SaveChanges(acceptAllChangesOnSuccess);
        }
        using var tranzactie = Database.CurrentTransaction is null ? Database.BeginTransaction() : null;
        // Prima salvare acceptă modificările, altfel a doua (cea a jurnalului) le-ar scrie încă o dată.
        int n = base.SaveChanges(acceptAllChangesOnSuccess: true);
        Jurnal.AddRange(RanduriJurnal(modificari));
        base.SaveChanges(acceptAllChangesOnSuccess);
        tranzactie?.Commit();
        return n;
    }

    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        var modificari = AdunaModificari();
        if (modificari.Count == 0)
        {
            return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }
        await using var tranzactie = Database.CurrentTransaction is null
            ? await Database.BeginTransactionAsync(cancellationToken)
            : null;
        int n = await base.SaveChangesAsync(acceptAllChangesOnSuccess: true, cancellationToken);
        Jurnal.AddRange(RanduriJurnal(modificari));
        await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        if (tranzactie is not null)
        {
            await tranzactie.CommitAsync(cancellationToken);
        }
        return n;
    }

    /// <summary>Înainte de salvare: ce se schimbă și valorile vechi (după salvare nu mai sunt disponibile).</summary>
    private List<ModificareInCurs> AdunaModificari()
    {
        if (!AuditActiv)
        {
            return [];
        }
        ChangeTracker.DetectChanges();
        var lista = new List<ModificareInCurs>();
        foreach (var r in ChangeTracker.Entries())
        {
            if (r.Entity is JurnalAudit || r.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted))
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
                        lista.Add(new(r, tabel, "Modificare", Json(r, schimbate, originale: true), schimbate, Cheie(r)));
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

    private static List<string> ToateProprietatile(EntityEntry r) => r.Properties.Select(p => p.Metadata.Name).ToList();

    private static string Cheie(EntityEntry r)
    {
        var cheie = r.Metadata.FindPrimaryKey()!.Properties;
        return string.Join(",", cheie.Select(p => Convert.ToString(r.Property(p.Name).CurrentValue,
            System.Globalization.CultureInfo.InvariantCulture)));
    }

    /// <summary>Valorile ca JSON. Câmpurile criptate (CNP) nu se copiază în jurnal.</summary>
    private static string Json(EntityEntry r, IEnumerable<string> proprietati, bool originale)
    {
        var valori = new SortedDictionary<string, object?>(StringComparer.Ordinal);
        foreach (var nume in proprietati)
        {
            var p = r.Property(nume);
            valori[nume] = p.Metadata.ClrType == typeof(byte[])
                ? "[criptat]"
                : originale ? p.OriginalValue : p.CurrentValue;
        }
        return JsonSerializer.Serialize(valori);
    }
}
