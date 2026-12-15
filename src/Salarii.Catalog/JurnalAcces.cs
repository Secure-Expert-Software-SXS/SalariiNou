using Microsoft.EntityFrameworkCore;

namespace Salarii.Catalog;

/// <param name="Spital">Codul spitalului (gol la super-admin).</param>
public sealed record IntrareAccesDto(DateTimeOffset Data, string Utilizator, string Spital, string Adresa, string Actiune, string Detalii);

/// <summary>
/// Jurnalul intrărilor în program și al citirilor de date personale (<see cref="IntrareAcces"/>; auditul, S5). Se scrie direct,
/// fără jurnalul de audit al catalogului (altfel fiecare citire ar deveni și o „modificare”), și se păstrează 12 luni.
/// </summary>
public static class JurnalAcces
{
    public const string Logare = "Logare";
    public const string LogareNereusita = "Logare nereușită";
    public const string Iesire = "Ieșire";
    public const string Descarcare = "Descărcare";
    public const string Citire = "Citire date personale";
    public const string Export = "Export complet";

    public static readonly TimeSpan Pastrare = TimeSpan.FromDays(366);

    public static async Task ScrieAsync(CatalogDbContext catalog, string utilizator, long? spital, string adresa, string actiune, string detalii,
        CancellationToken ct = default)
    {
        var acum = DateTimeOffset.UtcNow;
        utilizator = Taie(utilizator, 256);
        detalii = Taie(detalii, 500);
        await catalog.Database.ExecuteSqlAsync(
            $"insert into jurnal_acces (data, utilizator, spital_id, adresa, actiune, detalii) values ({acum}, {utilizator}, {spital}, {adresa}, {actiune}, {detalii})",
            ct);
    }

    /// <summary>Șterge ce e mai vechi de 12 luni (la fiecare logare reușită; e o singură comandă, pe index).</summary>
    public static Task CurataAsync(CatalogDbContext catalog, CancellationToken ct = default)
    {
        var limita = DateTimeOffset.UtcNow - Pastrare;
        return catalog.JurnalAcces.Where(x => x.Data < limita).ExecuteDeleteAsync(ct);
    }

    /// <summary>Ultimele intrări (cel mult 1.000), cele mai noi întâi; cu spital = doar ale lui.</summary>
    public static async Task<List<IntrareAccesDto>> ListaAsync(CatalogDbContext catalog, long? spital, DateOnly? deLa, DateOnly? panaLa,
        string? utilizator, CancellationToken ct = default)
    {
        var q = catalog.JurnalAcces.AsNoTracking();
        if (spital is { } s)
        {
            q = q.Where(x => x.SpitalId == s);
        }
        if (deLa is { } d)
        {
            var de = Local(d);
            q = q.Where(x => x.Data >= de);
        }
        if (panaLa is { } p)
        {
            var pana = Local(p.AddDays(1));
            q = q.Where(x => x.Data < pana);
        }
        if (!string.IsNullOrWhiteSpace(utilizator))
        {
            string u = utilizator.Trim().ToLowerInvariant();
            q = q.Where(x => x.Utilizator.ToLower().Contains(u));
        }
        var randuri = await q.OrderByDescending(x => x.Id).Take(1000).ToListAsync(ct);
        var coduri = await catalog.Spitale.AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.Cod, ct);
        return randuri.Select(x => new IntrareAccesDto(x.Data, x.Utilizator, x.SpitalId is { } id ? coduri.GetValueOrDefault(id, "") : "",
            x.Adresa, x.Actiune, x.Detalii)).ToList();
    }

    /// <summary>Începutul zilei, după ora serverului (ora României la spital).</summary>
    private static DateTimeOffset Local(DateOnly zi)
    {
        var t = zi.ToDateTime(TimeOnly.MinValue);
        return new DateTimeOffset(t, TimeZoneInfo.Local.GetUtcOffset(t)).ToUniversalTime();
    }

    private static string Taie(string text, int lungime) => text.Length <= lungime ? text : text[..lungime];
}
