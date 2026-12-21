using Microsoft.EntityFrameworkCore;
using Npgsql;
using Salarii.Date;
using Salarii.Domeniu;

namespace Salarii.Catalog.Copii;

/// <summary>
/// Al doilea server PostgreSQL (de obicei cel de pe calculator), pe care butonul „Migrare Postgre” copiază toate bazele
/// de pe serverul principal (Supabase). Setarea <c>DB_CONEXIUNE_POSTGRES</c>; fără ea butonul spune ce lipsește.
/// </summary>
public sealed record OptiuniMigrarePostgres(string? ConexiuneServer)
{
    public const string Setare = "DB_CONEXIUNE_POSTGRES";

    public static OptiuniMigrarePostgres DinConfigurare(Func<string, string?> setare) =>
        new(setare(Setare) is { Length: > 0 } c ? ConexiuneBaza.Normalizeaza(c) : null);
}

/// <summary>O bază a programului, cum apare pe ecranul migrării.</summary>
public sealed record BazaMigrare(string Baza, string? Spital, bool ExistaPePostgres);

/// <summary>Ce se copiază și unde; <c>Problema</c> spune de ce nu se poate (setarea lipsește, serverul nu răspunde ...).</summary>
public sealed record StareMigrarePostgres(
    bool Configurata, string? Server, IReadOnlyList<BazaMigrare> Baze, string? Problema, EvenimentMigrare? Ultima);

public sealed record EvenimentMigrare(DateTimeOffset Data, bool Reusita, string? Mesaj);

public sealed record RezultatMigrarePostgres(IReadOnlyList<string> Linii);

/// <summary>
/// Butonul „Migrare Postgre” (super-admin): copiază catalogul și bazele tuturor spitalelor de pe serverul principal pe
/// serverul PostgreSQL din <see cref="OptiuniMigrarePostgres"/>, cu aceleași nume, unu la unu (<see cref="CopiereServer"/>),
/// înlocuind ce era acolo. Serverul principal doar se citește. Fiecare încercare se trece în jurnalul copiilor.
/// </summary>
public sealed class ServiciuMigrarePostgres(CatalogDbContext catalog, OptiuniSalarii optiuni, OptiuniMigrarePostgres migrare)
{
    // O singură migrare odată (două ar șterge una bazele celeilalte).
    private static readonly SemaphoreSlim Una = new(1, 1);

    public StareMigrarePostgres Stare()
    {
        var ultima = catalog.JurnalCopii.AsNoTracking().Where(e => e.Fel == FelCopie.MigrarePostgres)
            .OrderByDescending(e => e.Id).Select(e => new EvenimentMigrare(e.Data, e.Reusita, e.Mesaj)).FirstOrDefault();
        if (migrare.ConexiuneServer is null)
        {
            return new(false, null, [], $"Lipsește setarea {OptiuniMigrarePostgres.Setare} (serverul PostgreSQL pe care se copiază datele).", ultima);
        }
        var copiere = Copiere();
        try
        {
            var existente = copiere.ExistaPeDestinatie().ToHashSet();
            var baze = copiere.Baze().Select(b => new BazaMigrare(b.Baza, b.Spital, existente.Contains(b.Baza))).ToList();
            return new(true, copiere.DescriereDestinatie, baze, null, ultima);
        }
        catch (CopieException e)
        {
            return new(true, copiere.DescriereDestinatie, [], e.Message, ultima);
        }
        catch (Exception e) when (e is NpgsqlException or TimeoutException)
        {
            return new(true, copiere.DescriereDestinatie, [], $"Un server de date nu răspunde: {e.Message}", ultima);
        }
    }

    public RezultatMigrarePostgres Migreaza()
    {
        if (migrare.ConexiuneServer is null)
        {
            throw new CerereInvalidaException($"Lipsește setarea {OptiuniMigrarePostgres.Setare} (serverul PostgreSQL pe care se copiază datele).");
        }
        if (!Una.Wait(0))
        {
            throw new CerereInvalidaException("O migrare e deja în curs. Așteptați să se termine.");
        }
        try
        {
            var linii = Copiere().Copiaza(inlocuieste: true).ToList();
            Noteaza(true, $"{linii.Count} baze");
            return new(linii);
        }
        catch (Exception e) when (e is NpgsqlException or CopieException or TimeoutException or InvalidOperationException)
        {
            Noteaza(false, e.Message);
            throw new CerereInvalidaException($"Migrarea nu a reușit: {e.Message}");
        }
        finally
        {
            Una.Release();
        }
    }

    private CopiereServer Copiere() => new(optiuni, optiuni with { ConexiuneServer = migrare.ConexiuneServer! });

    private void Noteaza(bool reusita, string mesaj)
    {
        try
        {
            catalog.ChangeTracker.Clear();
            catalog.JurnalCopii.Add(new EvenimentCopie
            {
                Data = DateTimeOffset.UtcNow,
                Fel = FelCopie.MigrarePostgres,
                Reusita = reusita,
                Mesaj = mesaj.Length > 1000 ? mesaj[..1000] : mesaj,
                Versiune = VersiuneProgram.Citeste(),
            });
            catalog.SaveChanges();
        }
        catch (Exception e) when (e is DbUpdateException or NpgsqlException)
        {
            // Jurnalul nu are voie să strice rezultatul migrării.
        }
    }
}
