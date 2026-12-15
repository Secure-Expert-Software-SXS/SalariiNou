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
public sealed class ServiciuSpitale(CatalogDbContext catalog, OptiuniSalarii optiuni, IFurnizorCheiCnp chei, Copii.OptiuniCopii copii)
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
            // O bază rămasă de la o punere în funcțiune întreruptă (procesul oprit între crearea bazei și rândul din catalog):
            // nu e în catalog și nu are nimic scris în ea, deci se poate șterge și face din nou (auditul, R6). Una cu date
            // rămâne neatinsă.
            if (!BazaGoala(db))
            {
                throw new CerereInvalidaException($"Baza de date „{spital.NumeBazaDate}” există deja și are date; nu o folosesc pentru un spital nou.");
            }
            db.Database.EnsureDeleted();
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
            // Cheia nouă ajunge imediat și în al doilea loc; dacă nu se poate, avertismentul copiilor rămâne până se repară.
            if (copii.Rezerva.Aleasa)
            {
                copii.Rezerva.Salveaza();
            }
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
            // Dacă nici ștergerea bazei nu merge (PostgreSQL nu răspunde), greșeala adevărată e cea de mai sus; baza rămasă
            // goală se șterge la următoarea încercare cu același cod.
            try
            {
                db.Database.EnsureDeleted();
            }
            catch (Exception e) when (e is Npgsql.NpgsqlException or InvalidOperationException)
            {
            }
            throw;
        }
    }

    /// <summary>Baza nu are nimic scris în ea: nici tabele, nici parametri, persoane sau luni (o creare întreruptă).</summary>
    private static bool BazaGoala(SalariiDbContext db)
    {
        try
        {
            return !db.ParametriLegali.Any() && !db.Persoane.Any() && !db.Luni.Any() && !db.Contracte.Any();
        }
        catch (Npgsql.PostgresException e) when (e.SqlState == "42P01")
        {
            // Tabelele nici nu există (oprit înainte de migrare).
            return true;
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

    /// <summary>
    /// Cheia CNP a spitalului deschide CNP-urile din baza lui (încercată pe prima persoană): o cheie lipsă sau alta decât
    /// cea a spitalului se vede imediat, nu la primul ecran cu CNP-uri (auditul, R13). Gol = în ordine.
    /// </summary>
    public string? ProblemaCheieCnp(Spital spital)
    {
        if (!chei.Exista(spital.Cod))
        {
            return $"Lipsește cheia CNP a spitalului (fișierul {spital.Cod}.cheie): CNP-urile nu se pot citi. Puneți-o înapoi din dosarul de rezervă al cheilor sau de pe stick.";
        }
        using var db = DeschideBaza(spital, "verificare-cheie");
        var cnp = db.Persoane.OrderBy(p => p.Id).Select(p => p.CnpCriptat).FirstOrDefault();
        if (cnp is null)
        {
            return null;
        }
        try
        {
            chei.Pentru(spital.Cod).Decripteaza(cnp);
            return null;
        }
        catch (CheieCnpException)
        {
            return $"Cheia CNP de pe server ({spital.Cod}.cheie) nu deschide CNP-urile din baza spitalului: nu e cheia lui. Puneți înapoi cheia bună, din dosarul de rezervă al cheilor sau de pe stick.";
        }
    }

    /// <summary>
    /// La o versiune nouă a programului: migrările catalogului și ale tuturor spitalelor neșterse, și ale celor dezactivate
    /// (la reactivare sau la export baza lor trebuie să fie la zi; auditul, R10).
    /// </summary>
    public List<string> MigreazaToate()
    {
        PregatesteCatalog();
        var rezultat = new List<string>();
        foreach (var s in catalog.Spitale.Where(s => s.DataStergere == null).OrderBy(s => s.Cod).ToList())
        {
            int aplicate = Migreaza(s);
            rezultat.Add($"{s.Cod}: {(aplicate == 0 ? "la zi" : $"{aplicate} migrări aplicate")}{(s.Activ ? "" : " (dezactivat)")}");
        }
        return rezultat;
    }

    /// <summary>Aduce la zi baza unui spital (fără nimic de făcut dacă e deja la zi); întoarce câte migrări s-au aplicat.</summary>
    public int Migreaza(Spital s)
    {
        using var db = new SalariiDbContext(optiuni.OptiuniSpital(s));
        var lipsa = db.Database.GetPendingMigrations().ToList();
        if (lipsa.Count > 0)
        {
            db.Database.Migrate();
        }
        return lipsa.Count;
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
