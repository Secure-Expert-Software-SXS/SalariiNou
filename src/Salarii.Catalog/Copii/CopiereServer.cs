using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;
using Salarii.Date;
using Salarii.Domeniu;

namespace Salarii.Catalog.Copii;

/// <summary>
/// Copiază toate bazele programului (catalogul și baza fiecărui spital) de pe serverul de acum pe alt server PostgreSQL,
/// de exemplu unul din cloud (Supabase), ca să se poată testa acolo. Structura se face pe serverul nou cu aceleași
/// migrări (până la ultima aplicată aici), apoi rândurile fiecărui tabel trec cu COPY, în ordinea legăturilor dintre
/// tabele, într-o singură tranzacție pe bază; la sfârșit se pun contoarele (secvențele) la fel și se compară fiecare tabel
/// (numărul de rânduri și o sumă de control a conținutului). Nu se folosește pg_dump: serverul nou poate avea altă versiune.
/// Serverul de acum se citește doar (conexiunea e deschisă numai pentru citire). Cheile CNP nu se copiază: rămân în
/// dosarul lor, iar programul legat la serverul nou le folosește de acolo.
/// </summary>
public sealed class CopiereServer
{
    private const string IstoricMigrari = "__EFMigrationsHistory";

    private readonly OptiuniSalarii _sursa;
    private readonly OptiuniSalarii _destinatie;
    private readonly HashSet<string>? _doarSpitalele;

    /// <param name="doarSpitalele">Doar bazele acestor spitale (plus catalogul); implicit toate. Pentru teste.</param>
    public CopiereServer(OptiuniSalarii sursa, OptiuniSalarii destinatie, IEnumerable<string>? doarSpitalele = null)
    {
        // Ștergerea, crearea unei baze și tabelele mari pot dura mai mult decât cele 30 de secunde obișnuite (mai ales în cloud).
        var s = new NpgsqlConnectionStringBuilder(sursa.ConexiuneServer) { CommandTimeout = 600 };
        // Sursa doar se citește: orice scriere din greșeală ar fi refuzată de server.
        s.Options = ((s.Options ?? "") + " -c default_transaction_read_only=on").Trim();
        _sursa = sursa with { ConexiuneServer = s.ConnectionString };
        _destinatie = destinatie with
        {
            ConexiuneServer = new NpgsqlConnectionStringBuilder(destinatie.ConexiuneServer) { CommandTimeout = 600 }.ConnectionString,
        };
        _doarSpitalele = doarSpitalele?.ToHashSet();
    }

    /// <summary>Server și utilizator ale destinației, fără parolă (pentru mesaje).</summary>
    public string DescriereDestinatie
    {
        get
        {
            var d = new NpgsqlConnectionStringBuilder(_destinatie.ConexiuneServer);
            return $"{d.Host}:{d.Port} (utilizatorul {d.Username})";
        }
    }

    /// <summary>
    /// Bazele de copiat: catalogul și bazele spitalelor din catalog care există pe serverul de acum. Pe serverul nou, baza
    /// unui spital are prefixul de acolo (de obicei același, deci și numele e același). Dacă destinația e chiar serverul de
    /// acum (sub alt nume, ex. 127.0.0.1 în loc de localhost), niciun nume nu are voie să fie același: copierea ar șterge
    /// baza de acum.
    /// </summary>
    public List<(string Baza, string? Spital)> Baze()
    {
        var existente = NumeleBazelor(_sursa.ConexiuneServer);
        if (!existente.Contains(_sursa.BazaCatalog))
        {
            throw new CopieException($"Nu există catalogul programului ({_sursa.BazaCatalog}) pe serverul de acum.");
        }
        using var catalog = new CatalogDbContext(_sursa.OptiuniCatalog());
        var baze = new List<(string Baza, string? Spital)> { (_sursa.BazaCatalog, null) };
        baze.AddRange(catalog.Spitale.OrderBy(s => s.Cod).Select(s => new { s.Cod, s.NumeBazaDate }).AsEnumerable()
            .Where(s => existente.Contains(s.NumeBazaDate) && (_doarSpitalele is null || _doarSpitalele.Contains(s.Cod)))
            .Select(s => (s.NumeBazaDate, (string?)s.Cod)));
        if (Server(_sursa.ConexiuneServer) == Server(_destinatie.ConexiuneServer))
        {
            var aceleasi = baze.Where(b => NumeDestinatie(b.Baza, b.Spital) == b.Baza).Select(b => b.Baza).ToList();
            if (aceleasi.Count > 0)
            {
                throw new CopieException("Serverul de destinație e chiar serverul de acum, iar bazele ar avea aceleași nume " +
                    $"({string.Join(", ", aceleasi)}). Nu am schimbat nimic; copierea se face pe alt server.");
            }
        }
        return baze;
    }

    /// <summary>Ce deosebește un server PostgreSQL pornit de altul, oricum s-ar scrie adresa lui.</summary>
    private static string Server(string conexiuneServer)
    {
        using var c = new NpgsqlConnection(ConexiuneBaza.PentruBaza(conexiuneServer, "postgres"));
        c.Open();
        using var cmd = new NpgsqlCommand("select pg_postmaster_start_time()::text || ' ' || version() || ' ' || current_setting('port')", c);
        return (string)cmd.ExecuteScalar()!;
    }

    /// <summary>Bazele care există deja pe serverul de destinație (se înlocuiesc doar cu acordul celui care copiază).</summary>
    public List<string> ExistaPeDestinatie()
    {
        var existente = NumeleBazelor(_destinatie.ConexiuneServer);
        return Baze().Select(b => NumeDestinatie(b.Baza, b.Spital)).Where(existente.Contains).ToList();
    }

    /// <summary>Copiază toate bazele; dă câte o linie pentru fiecare bază copiată și verificată.</summary>
    public IEnumerable<string> Copiaza(bool inlocuieste)
    {
        var baze = Baze();
        var existente = ExistaPeDestinatie();
        if (existente.Count > 0 && !inlocuieste)
        {
            throw new CopieException($"Pe serverul de destinație există deja: {string.Join(", ", existente)}. Nu am schimbat nimic; " +
                "ca să fie înlocuite cu datele de aici, rulați din nou cu --inlocuieste.");
        }
        foreach (var (baza, spital) in baze)
        {
            var rezultat = CopiazaBaza(baza, spital);
            yield return $"{(spital is null ? "catalogul" : $"spitalul „{spital}”"),-28} {NumeDestinatie(baza, spital)}: {rezultat.Tabele} tabele, " +
                $"{rezultat.Randuri:N0} rânduri, verificate";
        }
    }

    private string NumeDestinatie(string baza, string? spital) =>
        spital is null ? _destinatie.BazaCatalog : _destinatie.PrefixBazeSpitale + spital;

    private (int Tabele, long Randuri) CopiazaBaza(string baza, string? spital)
    {
        var tinta = NumeDestinatie(baza, spital);
        var conexiuneSursa = ConexiuneBaza.PentruBaza(_sursa.ConexiuneServer, baza);
        var conexiuneTinta = ConexiuneBaza.PentruBaza(_destinatie.ConexiuneServer, tinta);

        // 1. Baza nouă, goală, cu aceeași structură (migrările aplicate aici, nici mai multe, nici mai puține).
        ExecutaSql(_destinatie.ConexiuneServer, $"drop database if exists {Nume(tinta)} with (force)");
        // Legăturile păstrate pentru refolosire spre baza ștearsă au fost închise de server.
        NpgsqlConnection.ClearAllPools();
        ExecutaSql(_destinatie.ConexiuneServer, $"create database {Nume(tinta)} template template0 encoding 'UTF8'");
        var migrari = Migrari(conexiuneSursa);
        if (migrari.Count == 0)
        {
            throw new CopieException($"Baza {baza} nu are nicio migrare aplicată; nu o pot copia.");
        }
        using (DbContext db = spital is null
            ? new CatalogDbContext(new DbContextOptionsBuilder<CatalogDbContext>().UseNpgsql(conexiuneTinta).Options)
            : new SalariiDbContext(ConexiuneBaza.Optiuni(conexiuneTinta)))
        {
            db.GetService<IMigrator>().Migrate(migrari[^1]);
        }
        var migrariTinta = Migrari(conexiuneTinta);
        if (!migrari.SequenceEqual(migrariTinta))
        {
            throw new CopieException($"Baza {baza} are migrări pe care programul de acum nu le cunoaște (sau invers); rulați întâi „migreaza” " +
                "cu aceeași versiune a programului.");
        }

        // 2. Rândurile, tabel cu tabel, în ordinea legăturilor, într-o singură tranzacție.
        using var sursa = new NpgsqlConnection(conexiuneSursa);
        using var destinatie = new NpgsqlConnection(conexiuneTinta);
        sursa.Open();
        destinatie.Open();
        foreach (var c in new[] { sursa, destinatie })
        {
            Executa(c, "set datestyle = 'ISO, YMD'; set intervalstyle = 'postgres'; set time zone 'UTC'; set extra_float_digits = 3");
        }
        // Toată baza se citește într-un singur moment (copierea și verificarea), chiar dacă programul lucrează între timp pe ea.
        using var instantaneu = sursa.BeginTransaction(System.Data.IsolationLevel.RepeatableRead);
        var tabele = Tabele(sursa);
        var tabeleTinta = Tabele(destinatie);
        foreach (var t in tabele)
        {
            var tt = tabeleTinta.FirstOrDefault(x => x.Nume == t.Nume);
            if (tt is null || !tt.Coloane.SequenceEqual(t.Coloane))
            {
                throw new CopieException($"Tabelul {t.Nume} din {baza} nu are aceleași coloane pe serverul de destinație.");
            }
        }
        long randuri = 0;
        using (var tranzactie = destinatie.BeginTransaction())
        {
            if (tabele.Count > 0)
            {
                // Rândurile puse de migrări (dacă sunt) se înlocuiesc cu cele de aici.
                Executa(destinatie, "truncate " + string.Join(", ", tabele.Select(t => Nume(t.Nume))));
            }
            foreach (var t in OrdineLegaturi(sursa, tabele))
            {
                var coloane = string.Join(", ", t.Coloane.Select(Nume));
                using var cititor = sursa.BeginTextExport($"copy {Nume(t.Nume)} ({coloane}) to stdout");
                using (var scriitor = destinatie.BeginTextImport($"copy {Nume(t.Nume)} ({coloane}) from stdin"))
                {
                    var buffer = new char[1 << 16];
                    int n;
                    while ((n = cititor.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        scriitor.Write(buffer, 0, n);
                    }
                }
            }
            // Contoarele (numerotarea automată) continuă de unde au rămas aici.
            foreach (var (secventa, valoare, folosita) in Secvente(sursa))
            {
                using var cmd = new NpgsqlCommand("select setval(@s::regclass, @v, @f)", destinatie);
                cmd.Parameters.AddWithValue("s", Nume(secventa));
                cmd.Parameters.AddWithValue("v", valoare);
                cmd.Parameters.AddWithValue("f", folosita);
                cmd.ExecuteScalar();
            }
            tranzactie.Commit();
        }

        // 3. Verificarea: fiecare tabel are aceleași rânduri (număr și conținut) pe ambele servere.
        foreach (var t in tabele)
        {
            var aici = Amprenta(sursa, t);
            var acolo = Amprenta(destinatie, t);
            if (aici != acolo)
            {
                throw new CopieException($"Tabelul {t.Nume} din {baza} nu a ieșit la fel pe serverul de destinație " +
                    $"({aici.Randuri} rânduri aici, {acolo.Randuri} acolo).");
            }
            randuri += aici.Randuri;
        }
        instantaneu.Commit();
        if (spital is not null && tinta != baza)
        {
            // Catalogul de acolo (copiat primul) trimite la baza spitalului cu numele de acolo.
            using var catalog = new NpgsqlConnection(ConexiuneBaza.PentruBaza(_destinatie.ConexiuneServer, _destinatie.BazaCatalog));
            catalog.Open();
            using var cmd = new NpgsqlCommand("update spitale set nume_baza_date = @b where cod = @c", catalog);
            cmd.Parameters.AddWithValue("b", tinta);
            cmd.Parameters.AddWithValue("c", spital);
            cmd.ExecuteNonQuery();
        }
        NpgsqlConnection.ClearAllPools();
        return (tabele.Count, randuri);
    }

    private sealed record Tabel(string Nume, List<string> Coloane);

    /// <summary>Tabelele bazei (schema public), fără istoricul migrărilor, cu coloanele care se scriu (fără cele calculate).</summary>
    private static List<Tabel> Tabele(NpgsqlConnection c)
    {
        var tabele = new Dictionary<string, List<string>>();
        using var cmd = new NpgsqlCommand("""
            select cl.relname, a.attname
            from pg_class cl
            join pg_namespace n on n.oid = cl.relnamespace
            join pg_attribute a on a.attrelid = cl.oid
            where n.nspname = 'public' and cl.relkind in ('r', 'p') and a.attnum > 0 and not a.attisdropped
              and a.attgenerated = '' and cl.relname <> @istoric
            order by cl.relname, a.attnum
            """, c);
        cmd.Parameters.AddWithValue("istoric", IstoricMigrari);
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            var t = r.GetString(0);
            if (!tabele.TryGetValue(t, out var coloane))
            {
                tabele[t] = coloane = [];
            }
            coloane.Add(r.GetString(1));
        }
        return tabele.Select(kv => new Tabel(kv.Key, kv.Value)).ToList();
    }

    /// <summary>Tabelele în ordinea în care se pot scrie: întâi cele la care trimit cheile străine ale altora.</summary>
    private static List<Tabel> OrdineLegaturi(NpgsqlConnection c, List<Tabel> tabele)
    {
        var depinde = tabele.ToDictionary(t => t.Nume, _ => new HashSet<string>());
        using (var cmd = new NpgsqlCommand("""
            select cl.relname, ref.relname
            from pg_constraint co
            join pg_class cl on cl.oid = co.conrelid
            join pg_class ref on ref.oid = co.confrelid
            join pg_namespace n on n.oid = cl.relnamespace
            where co.contype = 'f' and n.nspname = 'public'
            """, c))
        using (var r = cmd.ExecuteReader())
        {
            while (r.Read())
            {
                var (t, referit) = (r.GetString(0), r.GetString(1));
                if (t != referit && depinde.ContainsKey(t) && depinde.ContainsKey(referit))
                {
                    depinde[t].Add(referit);
                }
            }
        }
        var ordine = new List<Tabel>();
        var puse = new HashSet<string>();
        while (ordine.Count < tabele.Count)
        {
            var urmatoare = tabele.Where(t => !puse.Contains(t.Nume) && depinde[t.Nume].All(puse.Contains)).ToList();
            if (urmatoare.Count == 0)
            {
                throw new CopieException("Tabelele au legături în cerc; nu le pot copia în ordine: " +
                    string.Join(", ", tabele.Where(t => !puse.Contains(t.Nume)).Select(t => t.Nume)));
            }
            foreach (var t in urmatoare)
            {
                ordine.Add(t);
                puse.Add(t.Nume);
            }
        }
        return ordine;
    }

    private static List<(string Secventa, long Valoare, bool Folosita)> Secvente(NpgsqlConnection c)
    {
        var rezultat = new List<(string, long, bool)>();
        using var cmd = new NpgsqlCommand(
            "select sequencename, coalesce(last_value, start_value), last_value is not null from pg_sequences where schemaname = 'public'", c);
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            rezultat.Add((r.GetString(0), r.GetInt64(1), r.GetBoolean(2)));
        }
        return rezultat;
    }

    /// <summary>Numărul de rânduri și o sumă de control a conținutului (nu depinde de ordinea rândurilor).</summary>
    private static (long Randuri, decimal Suma) Amprenta(NpgsqlConnection c, Tabel t)
    {
        var coloane = string.Join(", ", t.Coloane.Select(Nume));
        using var cmd = new NpgsqlCommand(
            $"select count(*), coalesce(sum(hashtextextended(row({coloane})::text, 0)::numeric), 0) from {Nume(t.Nume)}", c);
        using var r = cmd.ExecuteReader();
        r.Read();
        return (r.GetInt64(0), r.GetDecimal(1));
    }

    private static List<string> Migrari(string conexiune)
    {
        var migrari = new List<string>();
        using var c = new NpgsqlConnection(conexiune);
        c.Open();
        using var cmd = new NpgsqlCommand($"select \"MigrationId\" from {Nume(IstoricMigrari)} order by 1", c);
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            migrari.Add(r.GetString(0));
        }
        return migrari;
    }

    private static HashSet<string> NumeleBazelor(string conexiuneServer)
    {
        var nume = new HashSet<string>();
        using var c = new NpgsqlConnection(ConexiuneBaza.PentruBaza(conexiuneServer, "postgres"));
        c.Open();
        using var cmd = new NpgsqlCommand("select datname from pg_database", c);
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            nume.Add(r.GetString(0));
        }
        return nume;
    }

    private static void ExecutaSql(string conexiuneServer, string sql)
    {
        using var c = new NpgsqlConnection(ConexiuneBaza.PentruBaza(conexiuneServer, "postgres"));
        c.Open();
        Executa(c, sql);
    }

    private static void Executa(NpgsqlConnection c, string sql)
    {
        using var cmd = new NpgsqlCommand(sql, c);
        cmd.ExecuteNonQuery();
    }

    private static string Nume(string nume) => "\"" + nume.Replace("\"", "\"\"") + "\"";
}
