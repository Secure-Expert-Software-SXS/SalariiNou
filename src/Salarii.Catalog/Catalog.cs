using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Salarii.Date;
using Salarii.Domeniu;

namespace Salarii.Catalog;

// Catalogul: o bază mică, comună, cu lista spitalelor (fiecare cu baza lui de date și cheia lui CNP), conturile
// utilizatorilor și rolurile. La instalarea locală catalogul are un singur spital; codul e același.

/// <summary>Un spital (client). Datele lui stau în baza <see cref="NumeBazaDate"/>, pe același server.</summary>
public class Spital
{
    public long Id { get; set; }
    /// <summary>Cod scurt, unic (ex. „sjupb”): dă numele bazei de date și al cheii CNP.</summary>
    public string Cod { get; set; } = "";
    public string Nume { get; set; } = "";
    public string Cui { get; set; } = "";
    public string Adresa { get; set; } = "";
    public string NumeBazaDate { get; set; } = "";
    public bool Activ { get; set; } = true;
    public DateTimeOffset DataCreare { get; set; }
    public DateTimeOffset? DataDezactivare { get; set; }
    /// <summary>Ultimul export complet al datelor (la încetarea contractului).</summary>
    public DateTimeOffset? DataExport { get; set; }
    /// <summary>
    /// Datele spitalului (baza și cheia CNP) și conturile lui au fost șterse definitiv. Rândul rămâne în catalog, ca
    /// evidență, iar codul nu se mai poate folosi.
    /// </summary>
    public DateTimeOffset? DataStergere { get; set; }
}

/// <summary>Un cont de utilizator. Contul aparține unui spital; doar super-adminul nu aparține niciunuia.</summary>
public class Utilizator : IdentityUser
{
    public long? SpitalId { get; set; }
    public string NumeComplet { get; set; } = "";
    /// <summary>
    /// Contul are o parolă provizorie, dată de administrator (cont nou sau parolă uitată): până nu își alege una
    /// nouă, utilizatorul nu poate lucra în program.
    /// </summary>
    public bool AccesProvizoriu { get; set; }
    /// <summary>Când s-a dat parola provizorie: e bună <see cref="ServiciuConturiSpital.ValabilitateParolaProvizorie"/>.</summary>
    public DateTimeOffset? ParolaProvizorieDeLa { get; set; }
}

/// <summary>
/// O intrare în program sau o citire de date personale (logare reușită sau nu, ieșire, fișa unui angajat, o descărcare,
/// exportul unui spital). Jurnalul de audit al bazei ține doar modificările; acesta răspunde la „cine a văzut / a scos
/// datele?” (GDPR, ISO 27001; auditul, S5). Se păstrează 12 luni.
/// </summary>
public class IntrareAcces
{
    public long Id { get; set; }
    public DateTimeOffset Data { get; set; }
    /// <summary>E-mailul contului (la o logare nereușită: ce s-a scris).</summary>
    public string Utilizator { get; set; } = "";
    /// <summary>Spitalul contului sau al datelor; gol la super-admin, fără spital.</summary>
    public long? SpitalId { get; set; }
    public string Adresa { get; set; } = "";
    /// <summary>Ce s-a întâmplat, în cuvintele ecranului (ex. „Logare nereușită”, „Descărcare”).</summary>
    public string Actiune { get; set; } = "";
    /// <summary>Ce anume (ex. „Statul de plată, PDF, 09.2026”, „Fișa mărcii 12”).</summary>
    public string Detalii { get; set; } = "";
}

/// <summary>
/// O valoare nouă a unui parametru legal, adăugată de super-admin pentru toate spitalele (legea s-a schimbat și
/// versiunea nouă a programului nu a sosit încă). Valorile centrale sunt șablonul național cu aceste valori aplicate în
/// ordine; ajung în spitale la „Trimite la toate spitalele”.
/// </summary>
public class ValoareParametruCentrala
{
    public long Id { get; set; }
    public string Cod { get; set; } = "";
    /// <summary>Prima zi a lunii de la care se aplică.</summary>
    public DateOnly DinLuna { get; set; }
    public decimal Valoare { get; set; }
    public string Utilizator { get; set; } = "";
    public DateTimeOffset Data { get; set; }
}

/// <summary>Rolurile. Super-adminul administrează spitalele; celelalte roluri lucrează în baza propriului spital.</summary>
public static class Roluri
{
    public const string SuperAdmin = "SuperAdmin";
    public const string AdministratorSpital = "AdministratorSpital";
    public const string Salarizare = "Salarizare";
    public const string Contabilitate = "Contabilitate";
    public const string Consultare = "Consultare";

    public static readonly string[] Toate = [SuperAdmin, AdministratorSpital, Salarizare, Contabilitate, Consultare];
    public static readonly string[] DeSpital = [AdministratorSpital, Salarizare, Contabilitate, Consultare];
}

public class CatalogDbContext(DbContextOptions<CatalogDbContext> options) : IdentityDbContext<Utilizator>(options)
{
    private JurnalizareAudit? _audit;
    private JurnalizareAudit Audit => _audit ??= new JurnalizareAudit(this);

    private string? _utilizatorFix;
    private Func<string>? _furnizorUtilizator;

    /// <summary>Cine face modificările, pentru jurnal: cel pus aici sau, altfel, cel dat de <see cref="UtilizatorDin"/>.</summary>
    public string UtilizatorCurent { get => _utilizatorFix ?? _furnizorUtilizator?.Invoke() ?? "sistem"; set => _utilizatorFix = value; }

    /// <summary>
    /// Utilizatorul se află abia la salvare: în API contextul se poate crea înainte ca autentificarea să știe contul (de
    /// exemplu de verificarea sesiunii deschise), iar atunci jurnalul ar fi scris „anonim”.
    /// </summary>
    public void UtilizatorDin(Func<string> furnizor) => _furnizorUtilizator = furnizor;

    public DbSet<Spital> Spitale => Set<Spital>();
    public DbSet<JurnalAudit> Jurnal => Set<JurnalAudit>();
    public DbSet<ValoareParametruCentrala> ValoriParametriCentrale => Set<ValoareParametruCentrala>();
    public DbSet<Copii.EvenimentCopie> JurnalCopii => Set<Copii.EvenimentCopie>();
    public DbSet<IntrareAcces> JurnalAcces => Set<IntrareAcces>();

    protected override void OnModelCreating(ModelBuilder m)
    {
        base.OnModelCreating(m);
        m.Entity<Utilizator>().ToTable("utilizatori");
        m.Entity<IdentityRole>().ToTable("roluri");
        m.Entity<IdentityUserRole<string>>().ToTable("utilizatori_roluri");
        m.Entity<IdentityUserClaim<string>>().ToTable("utilizatori_revendicari");
        m.Entity<IdentityUserLogin<string>>().ToTable("utilizatori_autentificari_externe");
        m.Entity<IdentityUserToken<string>>().ToTable("utilizatori_coduri");
        m.Entity<IdentityRoleClaim<string>>().ToTable("roluri_revendicari");

        m.Entity<Spital>(e =>
        {
            e.ToTable("spitale");
            e.HasIndex(x => x.Cod).IsUnique();
            e.HasIndex(x => x.NumeBazaDate).IsUnique();
        });
        m.Entity<Utilizator>().HasOne<Spital>().WithMany().HasForeignKey(x => x.SpitalId).OnDelete(DeleteBehavior.Restrict);
        m.Entity<ValoareParametruCentrala>(e =>
        {
            e.ToTable("valori_parametri_centrale");
            e.Property(x => x.Valoare).HasPrecision(18, 4);
        });
        m.Entity<Copii.EvenimentCopie>(e =>
        {
            e.ToTable("jurnal_copii");
            e.Property(x => x.Fel).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(x => x.Data);
        });
        m.Entity<IntrareAcces>(e =>
        {
            e.ToTable("jurnal_acces");
            e.HasIndex(x => x.Data);
            e.HasIndex(x => new { x.SpitalId, x.Data });
        });
        m.Entity<JurnalAudit>(e =>
        {
            e.ToTable("jurnal_audit");
            e.Property(x => x.ValoriVechi).HasColumnType("jsonb");
            e.Property(x => x.ValoriNoi).HasColumnType("jsonb");
            e.HasIndex(x => x.Data);
        });

        foreach (var tip in m.Model.GetEntityTypes())
        {
            foreach (var p in tip.GetProperties())
            {
                p.SetColumnName(SalariiDbContext.LitereMici(p.Name));
            }
        }
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        Audit.Utilizator = UtilizatorCurent;
        return Audit.Salveaza(base.SaveChanges, acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        Audit.Utilizator = UtilizatorCurent;
        return Audit.SalveazaAsync(base.SaveChangesAsync, acceptAllChangesOnSuccess, cancellationToken);
    }
}

/// <summary>Folosit de comenzile <c>dotnet ef</c>; conexiunea nu e necesară pentru crearea migrărilor.</summary>
public class CatalogDbContextFactory : IDesignTimeDbContextFactory<CatalogDbContext>
{
    public CatalogDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<CatalogDbContext>()
            .UseNpgsql(ConexiuneBaza.PentruBaza(ConexiuneBaza.Gaseste() ?? "Host=localhost", "salarii_catalog"))
            .Options);
}

/// <summary>
/// Configurarea comună: serverul PostgreSQL (DB_CONEXIUNE), numele bazei catalogului (CATALOG_BAZA, implicit
/// „salarii_catalog”) și prefixul bazelor spitalelor (PREFIX_BAZE_SPITALE, implicit „salarii_”).
/// </summary>
public sealed record OptiuniSalarii(string ConexiuneServer, string BazaCatalog = "salarii_catalog", string PrefixBazeSpitale = "salarii_")
{
    public static OptiuniSalarii DinConfigurare(Func<string, string?> setare) => new(
        setare("DB_CONEXIUNE") is { } conexiune ? ConexiuneBaza.Normalizeaza(conexiune)
            : throw new InvalidOperationException("Lipsește DB_CONEXIUNE (conexiunea la serverul PostgreSQL)."),
        setare("CATALOG_BAZA") is { Length: > 0 } c ? c : "salarii_catalog",
        setare("PREFIX_BAZE_SPITALE") is { Length: > 0 } p ? p : "salarii_");

    public static OptiuniSalarii DinConfigurare() => DinConfigurare(ConfigurareLocala.Valoare);

    public DbContextOptions<CatalogDbContext> OptiuniCatalog() =>
        new DbContextOptionsBuilder<CatalogDbContext>().UseNpgsql(ConexiuneBaza.PentruBaza(ConexiuneServer, BazaCatalog)).Options;

    public DbContextOptions<SalariiDbContext> OptiuniSpital(Spital s) => ConexiuneBaza.Optiuni(ConexiuneBaza.PentruBaza(ConexiuneServer, s.NumeBazaDate));
}
