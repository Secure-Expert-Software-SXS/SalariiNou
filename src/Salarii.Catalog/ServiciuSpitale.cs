using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Salarii.Date;
using Salarii.Domeniu;

namespace Salarii.Catalog;

public sealed record SpitalNou(string Cod, string Nume, string Cui = "", string Adresa = "");

/// <summary>
/// Punerea în funcțiune și administrarea spitalelor: creează baza de date a spitalului (cu migrările aplicate) și
/// cheia lui CNP, apoi îl înscrie în catalog. Folosit de consola de administrare și, mai târziu, de modulul de
/// administrare din interfață.
/// </summary>
public sealed class ServiciuSpitale(CatalogDbContext catalog, OptiuniSalarii optiuni, IFurnizorCheiCnp chei)
{
    /// <summary>Creează catalogul (dacă lipsește) și rolurile; aplică migrările catalogului.</summary>
    public void PregatesteCatalog()
    {
        catalog.Database.Migrate();
        foreach (var rol in Roluri.Toate)
        {
            if (!catalog.Roles.Any(r => r.Name == rol))
            {
                catalog.Roles.Add(new IdentityRole(rol) { NormalizedName = rol.ToUpperInvariant() });
            }
        }
        catalog.SaveChanges();
    }

    public Spital Creeaza(SpitalNou cerere)
    {
        string cod = CodSpital.Valideaza(cerere.Cod);
        if (string.IsNullOrWhiteSpace(cerere.Nume))
        {
            throw new CerereInvalidaException("Numele spitalului e obligatoriu.");
        }
        if (catalog.Spitale.Any(s => s.Cod == cod))
        {
            throw new CerereInvalidaException($"Există deja un spital cu codul „{cod}”.");
        }
        var spital = new Spital
        {
            Cod = cod,
            Nume = cerere.Nume.Trim(),
            Cui = cerere.Cui.Trim(),
            Adresa = cerere.Adresa.Trim(),
            NumeBazaDate = optiuni.PrefixBazeSpitale + cod,
            DataCreare = DateTimeOffset.UtcNow,
        };
        using var db = new SalariiDbContext(optiuni.OptiuniSpital(spital));
        if (db.Database.CanConnect())
        {
            throw new CerereInvalidaException($"Baza de date „{spital.NumeBazaDate}” există deja; nu o folosesc pentru un spital nou.");
        }
        if (chei.Exista(cod))
        {
            throw new CerereInvalidaException($"Există deja o cheie CNP pentru codul „{cod}”; nu o refolosesc pentru un spital nou.");
        }

        // Ordinea: baza, apoi rândul din catalog, apoi cheia (ultima: se șterge doar odată cu datele spitalului). Dacă un pas
        // eșuează, se anulează cei de dinainte, ca să se poată încerca din nou cu același cod.
        bool inCatalog = false;
        try
        {
            db.Database.Migrate();
            catalog.Spitale.Add(spital);
            catalog.SaveChanges();
            inCatalog = true;
            chei.Creeaza(cod);
            return spital;
        }
        catch
        {
            if (inCatalog)
            {
                catalog.Spitale.Remove(spital);
                catalog.SaveChanges();
            }
            else
            {
                catalog.Entry(spital).State = EntityState.Detached;
            }
            db.Database.EnsureDeleted();
            throw;
        }
    }

    /// <summary>
    /// Configurarea inițială a unui spital nou din șablonul național (parametri legali centrali, nomenclatoare naționale,
    /// calendar). Doar într-o bază încă neconfigurată: nu amestecă șablonul cu date importate.
    /// </summary>
    public void AplicaSablonNational(Spital spital, string utilizator)
    {
        using var db = DeschideBaza(spital, utilizator);
        VerificaBazaNeconfigurata(db, spital);
        var sablon = SablonNational.Incarca();
        // Parametrii legali: cei centrali (șablonul cu valorile adăugate în administrare).
        var centrale = ServiciuParametriCentrali.Valori(catalog).Parametri;
        foreach (var p in centrale)
        {
            p.AdaugatDeSpital = false;
        }
        sablon.ParametriLegali.Clear();
        sablon.ParametriLegali.AddRange(centrale);
        var date = new DateSpital();
        sablon.AdaugaIn(date);
        db.AuditActiv = false;
        date.ScrieIn(db);
        db.AuditActiv = true;
        db.Jurnal.Add(new JurnalAudit
        {
            Data = DateTimeOffset.UtcNow,
            Utilizator = utilizator,
            Tabel = "*",
            Cheie = $"{sablon.ValabilDeLa:yyyy-MM-dd}",
            Operatie = "Configurare din șablonul național",
        });
        db.SaveChanges();
    }

    /// <summary>Eroare clară dacă baza spitalului are deja configurare sau angajați (șablon aplicat sau import făcut).</summary>
    public static void VerificaBazaNeconfigurata(SalariiDbContext db, Spital spital)
    {
        if (db.ParametriLegali.Any() || db.TipuriConcediu.Any() || db.Contracte.Any())
        {
            throw new CerereInvalidaException(
                $"Spitalul „{spital.Nume}” are deja configurarea făcută (din șablon sau din import); nu o suprascriu.");
        }
    }

    public Spital Gaseste(string cod) =>
        catalog.Spitale.SingleOrDefault(s => s.Cod == cod) ?? throw new CerereInvalidaException($"Nu există spitalul „{cod}”.");

    /// <summary>Baza de date a spitalului, cu utilizatorul curent trecut în jurnalul de audit.</summary>
    public SalariiDbContext DeschideBaza(Spital spital, string utilizator) =>
        new(optiuni.OptiuniSpital(spital)) { Utilizator = utilizator };

    public ProtectieCnp ProtectieCnp(Spital spital) => chei.Pentru(spital.Cod);

    /// <summary>La o versiune nouă a programului: migrările catalogului și ale tuturor spitalelor active.</summary>
    public List<string> MigreazaToate()
    {
        PregatesteCatalog();
        var rezultat = new List<string>();
        foreach (var s in catalog.Spitale.Where(s => s.Activ).OrderBy(s => s.Cod).ToList())
        {
            using var db = new SalariiDbContext(optiuni.OptiuniSpital(s));
            var lipsa = db.Database.GetPendingMigrations().ToList();
            db.Database.Migrate();
            rezultat.Add($"{s.Cod}: {(lipsa.Count == 0 ? "la zi" : $"{lipsa.Count} migrări aplicate")}");
        }
        return rezultat;
    }

    public void Dezactiveaza(string cod)
    {
        var s = Gaseste(cod);
        s.Activ = false;
        s.DataDezactivare = DateTimeOffset.UtcNow;
        catalog.SaveChanges();
    }

    /// <summary>Șterge definitiv baza de date a spitalului și cheia lui CNP (verificările le face administrarea).</summary>
    public void StergeDatele(Spital spital)
    {
        using (var db = new SalariiDbContext(optiuni.OptiuniSpital(spital)))
        {
            // Conexiunile păstrate deschise de program către baza aceasta s-ar opune ștergerii.
            Npgsql.NpgsqlConnection.ClearAllPools();
            db.Database.EnsureDeleted();
        }
        chei.Sterge(spital.Cod);
    }
}
