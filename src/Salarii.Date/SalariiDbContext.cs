using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Salarii.Domeniu;

namespace Salarii.Date;

/// <summary>
/// Baza de date a unui spital (o bază PostgreSQL pentru fiecare spital). Tabelele și coloanele au nume în română,
/// fără diacritice, cu litere mici și „_” (ex. <c>salarii_tarifare.valabil_de_la</c>).
/// </summary>
public partial class SalariiDbContext(DbContextOptions<SalariiDbContext> options) : DbContext(options)
{
    public DbSet<Spor> Sporuri => Set<Spor>();
    public DbSet<PlafonareSpor> PlafonariSporuri => Set<PlafonareSpor>();
    public DbSet<Functie> Functii => Set<Functie>();
    public DbSet<LocMunca> LocuriMunca => Set<LocMunca>();
    public DbSet<RegimLucru> RegimuriLucru => Set<RegimLucru>();
    public DbSet<TipConcediu> TipuriConcediu => Set<TipConcediu>();
    public DbSet<TipConcediuMedical> TipuriConcediuMedical => Set<TipConcediuMedical>();
    public DbSet<TransaConcediuMedical> TranseConcediuMedical => Set<TransaConcediuMedical>();
    public DbSet<TipGarda> TipuriGarda => Set<TipGarda>();
    public DbSet<OreLunareGarda> OreLunareGarda => Set<OreLunareGarda>();
    public DbSet<TipRetinere> TipuriRetinere => Set<TipRetinere>();
    public DbSet<Sindicat> Sindicate => Set<Sindicat>();
    public DbSet<GradHandicap> GradeHandicap => Set<GradHandicap>();
    public DbSet<TipBursa> TipuriBursa => Set<TipBursa>();
    public DbSet<Banca> Banci => Set<Banca>();
    public DbSet<RandNotaContabila> RanduriNotaContabila => Set<RandNotaContabila>();
    public DbSet<Gradatie> Gradatii => Set<Gradatie>();
    public DbSet<Grad> Grade => Set<Grad>();

    public DbSet<ParametruLegal> ParametriLegali => Set<ParametruLegal>();
    public DbSet<TransaImpozit> GrilaImpozit => Set<TransaImpozit>();
    public DbSet<ProcentConcediuMedical> ProcenteConcediuMedical => Set<ProcentConcediuMedical>();
    public DbSet<TransaVechime> GrilaVechime => Set<TransaVechime>();
    public DbSet<Setare> Setari => Set<Setare>();
    public DbSet<SetareProgramVechi> SetariProgramVechi => Set<SetareProgramVechi>();
    public DbSet<ZiCalendar> Calendar => Set<ZiCalendar>();

    public DbSet<Persoana> Persoane => Set<Persoana>();
    public DbSet<PersoanaIntretinere> PersoaneIntretinere => Set<PersoanaIntretinere>();
    public DbSet<Contract> Contracte => Set<Contract>();
    public DbSet<IncadrareContract> Incadrari => Set<IncadrareContract>();
    public DbSet<SalariuTarifarContract> SalariiTarifare => Set<SalariuTarifarContract>();
    public DbSet<SporAcordat> SporuriAcordate => Set<SporAcordat>();
    public DbSet<ValoareReferinta> ValoriReferinta => Set<ValoareReferinta>();

    public DbSet<LunaCalcul> Luni => Set<LunaCalcul>();
    public DbSet<TipPrima> TipuriPrima => Set<TipPrima>();
    public DbSet<ConcediuContract> Concedii => Set<ConcediuContract>();
    public DbSet<CertificatMedical> CertificateMedicale => Set<CertificatMedical>();
    public DbSet<OreSpecialeContract> OreSpeciale => Set<OreSpecialeContract>();
    public DbSet<GardaEfectuata> Garzi => Set<GardaEfectuata>();
    public DbSet<PrimaAcordata> Prime => Set<PrimaAcordata>();
    public DbSet<RetinereContract> Retineri => Set<RetinereContract>();
    public DbSet<AjutorDeces> AjutoareDeces => Set<AjutorDeces>();
    public DbSet<ValoriLunaContract> ValoriLuna => Set<ValoriLunaContract>();

    public DbSet<RezultatLunaContract> Rezultate => Set<RezultatLunaContract>();
    public DbSet<SumePlatiteAnterior> SumeAnterioare => Set<SumePlatiteAnterior>();
    public DbSet<ProblemaLuna> Probleme => Set<ProblemaLuna>();
    public DbSet<JurnalAudit> Jurnal => Set<JurnalAudit>();
    public DbSet<DeclaratieD112Descarcata> DeclaratiiD112 => Set<DeclaratieD112Descarcata>();
    public DbSet<IndexareAplicata> Indexari => Set<IndexareAplicata>();

    protected override void ConfigureConventions(ModelConfigurationBuilder b)
    {
        // Bani: numeric(18,2). Procentele, orele și parametrii se suprascriu mai jos.
        b.Properties<decimal>().HavePrecision(18, 2);
    }

    protected override void OnModelCreating(ModelBuilder m)
    {
        // Codurile din programul vechi se păstrează la migrare (setările le folosesc), deci nu se generează automat.
        Nomenclator<Spor>(m, "sporuri");
        Nomenclator<Functie>(m, "functii");
        m.Entity<Functie>().Ignore(f => f.SalariiPeGradatii);
        Nomenclator<LocMunca>(m, "locuri_munca");
        Nomenclator<RegimLucru>(m, "regimuri_lucru");
        Nomenclator<TipConcediu>(m, "tipuri_concediu");
        Nomenclator<TipConcediuMedical>(m, "tipuri_concediu_medical");
        Nomenclator<TipGarda>(m, "tipuri_garda");
        Nomenclator<TipRetinere>(m, "tipuri_retinere");
        Nomenclator<Sindicat>(m, "sindicate");
        Nomenclator<GradHandicap>(m, "grade_handicap");
        Nomenclator<TipBursa>(m, "tipuri_bursa");
        Nomenclator<Banca>(m, "banci");
        Nomenclator<Gradatie>(m, "gradatii");
        Nomenclator<Grad>(m, "grade");
        Nomenclator<TipPrima>(m, "tipuri_prima");

        m.Entity<Banca>(e =>
        {
            e.Property(x => x.FormatFisier).HasConversion<string>().HasMaxLength(20);
            // Coloanele listei se țin într-un singur câmp (jsonb): se schimbă și se citesc mereu împreună cu banca.
            e.Property(x => x.ColoaneLista).HasColumnType("jsonb").HasConversion(
                v => System.Text.Json.JsonSerializer.Serialize(v, OptiuniJsonColoane),
                v => System.Text.Json.JsonSerializer.Deserialize<List<ColoanaListaBanca>>(v, OptiuniJsonColoane) ?? new List<ColoanaListaBanca>(),
                new Microsoft.EntityFrameworkCore.ChangeTracking.ValueComparer<List<ColoanaListaBanca>>(
                    (a, b) => a!.SequenceEqual(b!), v => v.Aggregate(0, (h, x) => HashCode.Combine(h, x)), v => v.ToList()));
        });
        Nomenclator<RandNotaContabila>(m, "note_contabile_randuri");
        // Codurile sumelor unui rând: o listă scurtă, citită și schimbată mereu împreună cu rândul.
        m.Entity<RandNotaContabila>().Property(x => x.Sume).HasColumnType("jsonb").HasConversion(
            v => System.Text.Json.JsonSerializer.Serialize(v, (System.Text.Json.JsonSerializerOptions?)null),
            v => System.Text.Json.JsonSerializer.Deserialize<List<string>>(v, (System.Text.Json.JsonSerializerOptions?)null) ?? new List<string>(),
            new Microsoft.EntityFrameworkCore.ChangeTracking.ValueComparer<List<string>>(
                (a, b) => a!.SequenceEqual(b!), v => v.Aggregate(0, (h, x) => HashCode.Combine(h, x)), v => v.ToList()));
        m.Entity<PlafonareSpor>().ToTable("plafonari_sporuri");
        m.Entity<PlafonareSpor>().HasOne<Spor>().WithMany().HasForeignKey(x => x.SporId);
        m.Entity<TransaConcediuMedical>().ToTable("transe_concediu_medical");
        m.Entity<TransaConcediuMedical>().HasOne<TipConcediuMedical>().WithMany().HasForeignKey(x => x.TipConcediuMedicalId);
        m.Entity<TransaConcediuMedical>().Property(x => x.Procent).HasPrecision(9, 4);
        m.Entity<ProcentConcediuMedical>(e =>
        {
            e.ToTable("procente_concediu_medical");
            e.Property(x => x.Procent).HasPrecision(9, 4);
        });
        m.Entity<OreLunareGarda>().ToTable("ore_lunare_garda");

        m.Entity<Spor>().Property(x => x.Procent).HasPrecision(9, 4);
        m.Entity<TipGarda>().Property(x => x.Procent).HasPrecision(9, 4);
        m.Entity<TipRetinere>().Property(x => x.Procent).HasPrecision(9, 4);
        m.Entity<RegimLucru>(e =>
        {
            e.Property(x => x.OrePeZi).HasPrecision(9, 2);
            e.Property(x => x.Norma).HasPrecision(9, 2);
        });
        m.Entity<OreLunareGarda>(e =>
        {
            e.Property(x => x.OrePeZi).HasPrecision(9, 2);
            e.Property(x => x.OreLuna).HasPrecision(9, 2);
        });

        m.Entity<ParametruLegal>(e =>
        {
            e.ToTable("parametri_legali");
            e.Property(x => x.Valoare).HasPrecision(18, 4);
            e.HasIndex(x => new { x.Cod, x.ValabilDeLa }).IsUnique();
        });
        m.Entity<TransaImpozit>(e =>
        {
            e.ToTable("grila_impozit");
            e.Property(x => x.Procent).HasPrecision(9, 4);
        });
        m.Entity<TransaVechime>(e =>
        {
            e.ToTable("grila_vechime");
            e.Property(x => x.Procent).HasPrecision(9, 4);
            e.Property(x => x.ProcentInclusInSalariu).HasPrecision(9, 4);
        });
        m.Entity<Setare>(e =>
        {
            e.ToTable("setari");
            e.HasIndex(x => new { x.Cod, x.ValabilDeLa }).IsUnique();
        });
        m.Entity<SetareProgramVechi>(e =>
        {
            e.ToTable("setari_program_vechi");
            e.Property(x => x.ValoareNumerica).HasPrecision(18, 4);
            e.HasIndex(x => x.Numar).IsUnique();
        });
        m.Entity<ZiCalendar>(e =>
        {
            e.ToTable("calendar");
            e.HasKey(x => x.Data);
        });

        m.Entity<Persoana>(e =>
        {
            e.ToTable("persoane");
            e.Property(x => x.Versiune).IsRowVersion();
            e.HasIndex(x => x.CnpAmprenta).IsUnique();
            e.HasOne<GradHandicap>().WithMany().HasForeignKey(x => x.GradHandicapId);
            e.HasMany(x => x.PersoaneIntretinere).WithOne().HasForeignKey(x => x.PersoanaId);
            e.HasMany(x => x.Contracte).WithOne().HasForeignKey(x => x.PersoanaId);
        });
        m.Entity<PersoanaIntretinere>().ToTable("persoane_intretinere");

        m.Entity<Contract>(e =>
        {
            e.ToTable("contracte");
            e.Property(x => x.Versiune).IsRowVersion();
            e.HasIndex(x => x.Marca).IsUnique();
            e.HasOne<Banca>().WithMany().HasForeignKey(x => x.BancaId);
            e.HasOne<Sindicat>().WithMany().HasForeignKey(x => x.SindicatId);
            e.HasOne<TipBursa>().WithMany().HasForeignKey(x => x.TipBursaId);
            e.HasMany(x => x.Incadrari).WithOne().HasForeignKey(x => x.ContractId);
            e.HasMany(x => x.SalariiTarifare).WithOne().HasForeignKey(x => x.ContractId);
            e.HasMany(x => x.Sporuri).WithOne().HasForeignKey(x => x.ContractId);
        });
        m.Entity<IncadrareContract>(e =>
        {
            e.ToTable("contracte_incadrari");
            e.Property(x => x.OreRegimLucru).HasPrecision(9, 2);
            e.HasOne<Functie>().WithMany().HasForeignKey(x => x.FunctieId);
            e.HasOne<LocMunca>().WithMany().HasForeignKey(x => x.LocMuncaId);
            e.HasOne<RegimLucru>().WithMany().HasForeignKey(x => x.RegimLucruId);
        });
        m.Entity<SalariuTarifarContract>().ToTable("salarii_tarifare");
        m.Entity<SporAcordat>(e =>
        {
            e.ToTable("sporuri_acordate");
            e.Property(x => x.NrOre).HasPrecision(9, 2);
            e.HasOne<Spor>().WithMany().HasForeignKey(x => x.SporId);
        });

        m.Entity<ValoareReferinta>(e =>
        {
            e.ToTable("valori_referinta");
            e.HasOne<Contract>().WithMany(c => c.ValoriReferinta).HasForeignKey(x => x.ContractId);
            e.HasIndex(x => new { x.ContractId, x.Cod }).IsUnique();
        });

        // Datele lunii.
        m.Entity<LunaCalcul>(e =>
        {
            e.ToTable("luni");
            e.HasIndex(x => x.Luna).IsUnique();
            e.Property(x => x.FondHandicapLaInchidere).HasColumnType("jsonb");
            e.Property(x => x.RanduriNotaLaInchidere).HasColumnType("jsonb");
        });
        m.Entity<ConcediuContract>(e =>
        {
            e.ToTable("concedii");
            e.HasOne<Contract>().WithMany(c => c.Concedii).HasForeignKey(x => x.ContractId);
            e.HasOne<TipConcediu>().WithMany().HasForeignKey(x => x.TipConcediuId);
        });
        m.Entity<CertificatMedical>(e =>
        {
            e.ToTable("certificate_medicale");
            e.HasOne<Contract>().WithMany(c => c.CertificateMedicale).HasForeignKey(x => x.ContractId);
            e.HasOne<TipConcediuMedical>().WithMany().HasForeignKey(x => x.TipConcediuMedicalId);
            e.Property(x => x.MedieZilnicaBaza).HasPrecision(18, 4);
            e.Property(x => x.IndemnizatieZilnica).HasPrecision(18, 4);
            e.HasIndex(x => new { x.ContractId, x.LunaPlata });
        });
        m.Entity<OreSpecialeContract>(e =>
        {
            e.ToTable("ore_speciale");
            e.HasOne<Contract>().WithMany(c => c.OreSpeciale).HasForeignKey(x => x.ContractId);
        });
        m.Entity<GardaEfectuata>(e =>
        {
            e.ToTable("garzi");
            e.HasOne<Contract>().WithMany(c => c.Garzi).HasForeignKey(x => x.ContractId);
            e.HasOne<TipGarda>().WithMany().HasForeignKey(x => x.TipGardaId);
            e.Property(x => x.NrOre).HasPrecision(9, 2);
            e.HasIndex(x => new { x.ContractId, x.Data });
        });
        m.Entity<PrimaAcordata>(e =>
        {
            e.ToTable("prime");
            e.HasOne<Contract>().WithMany(c => c.Prime).HasForeignKey(x => x.ContractId);
            e.HasOne<TipPrima>().WithMany().HasForeignKey(x => x.TipPrimaId);
        });
        m.Entity<RetinereContract>(e =>
        {
            e.ToTable("retineri_contract");
            e.HasOne<Contract>().WithMany(c => c.Retineri).HasForeignKey(x => x.ContractId);
            e.HasOne<TipRetinere>().WithMany().HasForeignKey(x => x.TipRetinereId);
        });
        m.Entity<AjutorDeces>(e =>
        {
            e.ToTable("ajutoare_deces");
            e.HasOne<Contract>().WithMany(c => c.AjutoareDeces).HasForeignKey(x => x.ContractId);
        });
        m.Entity<ValoriLunaContract>(e =>
        {
            e.ToTable("valori_luna");
            e.HasOne<Contract>().WithMany(c => c.ValoriLuna).HasForeignKey(x => x.ContractId);
            e.HasIndex(x => new { x.ContractId, x.Luna }).IsUnique();
            e.Property(x => x.ProcentSporSuplimentar).HasPrecision(9, 4);
            e.Property(x => x.NrBonuriManual).HasPrecision(9, 2);
            e.Property(x => x.DreptBonuri).HasPrecision(9, 2);
            // Scrise o dată, la închiderea lunii, și citite mereu împreună: un singur câmp jsonb.
            e.Property(x => x.DateLaInchidere).HasColumnType("jsonb").HasConversion(
                v => System.Text.Json.JsonSerializer.Serialize(v, (System.Text.Json.JsonSerializerOptions?)null),
                v => System.Text.Json.JsonSerializer.Deserialize<DateContractLaInchidere>(v, (System.Text.Json.JsonSerializerOptions?)null),
                new Microsoft.EntityFrameworkCore.ChangeTracking.ValueComparer<DateContractLaInchidere?>(
                    (a, b) => System.Text.Json.JsonSerializer.Serialize(a, (System.Text.Json.JsonSerializerOptions?)null)
                        == System.Text.Json.JsonSerializer.Serialize(b, (System.Text.Json.JsonSerializerOptions?)null),
                    v => v == null ? 0 : v.PersoaneIntretinere.GetHashCode(),
                    v => System.Text.Json.JsonSerializer.Deserialize<DateContractLaInchidere>(
                        System.Text.Json.JsonSerializer.Serialize(v, (System.Text.Json.JsonSerializerOptions?)null),
                        (System.Text.Json.JsonSerializerOptions?)null)));
        });

        // Rezultate și jurnal.
        m.Entity<RezultatLunaContract>(e =>
        {
            e.ToTable("rezultate_luna");
            e.HasOne<Contract>().WithMany(c => c.Rezultate).HasForeignKey(x => x.ContractId);
            e.HasIndex(x => new { x.ContractId, x.Luna }).IsUnique();
            e.Property(x => x.RezultatComplet).HasColumnType("jsonb");
        });
        m.Entity<SumePlatiteAnterior>(e =>
        {
            e.ToTable("sume_platite_anterior");
            e.HasOne<Contract>().WithMany(c => c.SumeAnterioare).HasForeignKey(x => x.ContractId);
            e.HasIndex(x => new { x.ContractId, x.Luna }).IsUnique();
        });
        m.Entity<ProblemaLuna>(e =>
        {
            e.ToTable("probleme_luna");
            e.HasIndex(x => x.Luna);
        });
        m.Entity<DeclaratieD112Descarcata>(e =>
        {
            e.ToTable("declaratii_unice");
            e.Property(x => x.Obligatii).HasColumnType("jsonb");
            e.Property(x => x.Asigurati).HasColumnType("jsonb");
            e.HasIndex(x => x.Luna);
        });
        m.Entity<IndexareAplicata>(e =>
        {
            e.ToTable("indexari");
            e.Property(x => x.Inainte).HasColumnType("jsonb");
            e.Property(x => x.Dupa).HasColumnType("jsonb");
        });
        m.Entity<JurnalAudit>(e =>
        {
            e.ToTable("jurnal_audit");
            e.Property(x => x.ValoriVechi).HasColumnType("jsonb");
            e.Property(x => x.ValoriNoi).HasColumnType("jsonb");
            e.HasIndex(x => new { x.Tabel, x.Cheie });
            e.HasIndex(x => x.Data);
        });

        // Orele și zilele: numeric(9,2).
        foreach (var p in m.Model.FindEntityType(typeof(OreSpecialeContract))!.GetProperties().Where(p => p.ClrType == typeof(decimal)))
        {
            p.SetPrecision(9);
            p.SetScale(2);
        }

        // Ștergerea unui rând dintr-un nomenclator folosit trebuie să eșueze, nu să șteargă în cascadă date salariale.
        foreach (var fk in m.Model.GetEntityTypes().SelectMany(t => t.GetForeignKeys()))
        {
            bool copil = fk.PrincipalEntityType.ClrType == typeof(Persoana) || fk.PrincipalEntityType.ClrType == typeof(Contract);
            fk.DeleteBehavior = copil ? DeleteBehavior.Cascade : DeleteBehavior.Restrict;
        }

        // Coloanele: din „ValabilDeLa” devine „valabil_de_la”.
        foreach (var tip in m.Model.GetEntityTypes())
        {
            foreach (var p in tip.GetProperties())
            {
                // Versiunea rândului e coloana de sistem xmin din PostgreSQL (se schimbă la fiecare scriere a rândului).
                p.SetColumnName(p.Name == nameof(Contract.Versiune) && p.IsConcurrencyToken ? "xmin" : LitereMici(p.Name));
            }
        }
    }

    private static readonly System.Text.Json.JsonSerializerOptions OptiuniJsonColoane = new()
    {
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() },
    };

    private static void Nomenclator<T>(ModelBuilder m, string tabel) where T : class
    {
        m.Entity<T>().ToTable(tabel);
        m.Entity<T>().Property<long>("Id").ValueGeneratedNever();
    }

    /// <summary>„CnpAmprenta” → „cnp_amprenta”.</summary>
    public static string LitereMici(string nume)
    {
        var sb = new StringBuilder(nume.Length + 8);
        for (int i = 0; i < nume.Length; i++)
        {
            char c = nume[i];
            if (char.IsUpper(c) && i > 0)
            {
                sb.Append('_');
            }
            sb.Append(char.ToLowerInvariant(c));
        }
        return sb.ToString();
    }
}

/// <summary>Folosit de comenzile <c>dotnet ef</c> (creare migrări); conexiunea nu e necesară pentru asta.</summary>
public class SalariiDbContextFactory : IDesignTimeDbContextFactory<SalariiDbContext>
{
    public SalariiDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<SalariiDbContext>()
            .UseNpgsql(ConexiuneBaza.Gaseste() ?? "Host=localhost;Database=salarii_dev")
            .Options);
}

/// <summary>
/// Conexiunea la serverul PostgreSQL: DB_CONEXIUNE din mediu sau din .env.local (care nu intră în git). Fiecare spital
/// are baza lui pe același server; doar numele bazei diferă (<see cref="PentruBaza"/>).
/// </summary>
public static class ConexiuneBaza
{
    public static string? Gaseste() => ConfigurareLocala.Valoare("DB_CONEXIUNE") is { } c ? Normalizeaza(c) : null;

    /// <summary>
    /// Conexiunea în forma Npgsql („Host=...;Username=...”). Primește și adresa în forma
    /// <c>postgresql://utilizator:parola@server:port/baza?sslmode=require</c>, cum o arată Supabase și alte servere din cloud
    /// (utilizatorul și parola pot avea caractere codate cu %). La un server Supabase, legătura e criptată chiar dacă
    /// adresa nu o cere (Supabase refuză altfel).
    /// </summary>
    public static string Normalizeaza(string conexiune)
    {
        conexiune = conexiune.Trim();
        Npgsql.NpgsqlConnectionStringBuilder b;
        if (conexiune.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase)
            || conexiune.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        {
            var uri = new Uri(conexiune);
            var info = uri.UserInfo.Split(':', 2);
            b = new Npgsql.NpgsqlConnectionStringBuilder
            {
                Host = uri.Host.Trim('[', ']'),
                Port = uri.IsDefaultPort || uri.Port <= 0 ? 5432 : uri.Port,
                Username = Uri.UnescapeDataString(info[0]),
                Database = uri.AbsolutePath.Trim('/') is { Length: > 0 } baza ? Uri.UnescapeDataString(baza) : "postgres",
            };
            if (info.Length > 1)
            {
                b.Password = Uri.UnescapeDataString(info[1]);
            }
            foreach (var parte in uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
            {
                var kv = parte.Split('=', 2);
                if (kv[0].Equals("sslmode", StringComparison.OrdinalIgnoreCase) && kv.Length == 2
                    && Enum.TryParse<Npgsql.SslMode>(kv[1].Replace("-", ""), ignoreCase: true, out var ssl))
                {
                    b.SslMode = ssl;
                }
            }
        }
        else
        {
            b = new Npgsql.NpgsqlConnectionStringBuilder(conexiune);
        }
        if (b.Host is { } host && (host.EndsWith(".supabase.co", StringComparison.OrdinalIgnoreCase)
            || host.EndsWith(".supabase.com", StringComparison.OrdinalIgnoreCase))
            && b.SslMode is Npgsql.SslMode.Disable or Npgsql.SslMode.Allow or Npgsql.SslMode.Prefer)
        {
            b.SslMode = Npgsql.SslMode.Require;
        }
        return b.ConnectionString;
    }

    /// <summary>Aceeași conexiune (server, utilizator, parolă), dar cu altă bază de date.</summary>
    public static string PentruBaza(string conexiuneServer, string numeBaza) =>
        new Npgsql.NpgsqlConnectionStringBuilder(conexiuneServer) { Database = numeBaza }.ConnectionString;

    public static DbContextOptions<SalariiDbContext> Optiuni(string conexiune) =>
        new DbContextOptionsBuilder<SalariiDbContext>().UseNpgsql(conexiune).Options;
}
