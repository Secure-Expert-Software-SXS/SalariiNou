using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Salarii.Catalog;
using Salarii.Date;
using Salarii.Domeniu;

namespace Salarii.Teste.MultiSpital;

[CollectionDefinition(Nume)]
public sealed class ColectieMultiSpital : ICollectionFixture<MediuMultiSpital>
{
    public const string Nume = "Multi-spital";
}

/// <summary>
/// Un mediu complet, separat de bazele de lucru: un catalog de test („…_test_catalog”), bazele spitalelor de test
/// („…_test_sp_&lt;cod&gt;”) și un dosar temporar de chei. Se șterg la început și la sfârșit. Conține:
/// spitalele „alfa” (2 persoane) și „beta” (1 persoană), fiecare cu un cont de salarizare, plus super-adminul.
/// Se sare fără DB_CONEXIUNE.
/// </summary>
public sealed class MediuMultiSpital : IAsyncLifetime
{
    public bool Disponibil { get; private set; }
    public Dictionary<string, string?> Setari { get; } = new();
    public ServiceProvider Servicii { get; private set; } = null!;
    public string ParolaTest { get; } = "parola-de-test-" + Guid.NewGuid().ToString("N")[..8];

    public const string SuperAdmin = "admin@test.ro";
    public const string UtilizatorAlfa = "salarizare@alfa.test.ro";
    public const string UtilizatorBeta = "salarizare@beta.test.ro";

    private string _server = "";
    private string _prefix = "";
    private string _catalog = "";
    private string _dirChei = "";

    public void SariDacaLipseste() => Livrare.SkipUnless(Disponibil, "Baza de date (DB_CONEXIUNE) nu e configurată pe acest calculator.");

    public async ValueTask InitializeAsync()
    {
        var conexiune = ConexiuneBaza.Gaseste();
        if (conexiune is null)
        {
            return;
        }
        _server = conexiune;
        var baza = new NpgsqlConnectionStringBuilder(conexiune).Database ?? "salarii";
        _catalog = $"{baza}_test_catalog";
        _prefix = $"{baza}_test_sp_";
        _dirChei = Path.Combine(Path.GetTempPath(), "salarii_test_chei_" + Guid.NewGuid().ToString("N"));
        await StergeBazeleDeTest();

        Setari["DB_CONEXIUNE"] = conexiune;
        Setari["CATALOG_BAZA"] = _catalog;
        Setari["PREFIX_BAZE_SPITALE"] = _prefix;
        Setari["CHEI_CNP_DIR"] = _dirChei;

        var s = new ServiceCollection();
        s.AddLogging();
        s.AddSingleton<IUtilizatorAudit>(new UtilizatorAuditFix("test.pregatire"));
        s.AdaugaCatalog(_ => cheie => Setari.GetValueOrDefault(cheie));
        Servicii = s.BuildServiceProvider();

        using var scope = Servicii.CreateScope();
        var spitale = scope.ServiceProvider.GetRequiredService<ServiciuSpitale>();
        var conturi = scope.ServiceProvider.GetRequiredService<UserManager<Utilizator>>();
        spitale.PregatesteCatalog();
        await conturi.CreeazaContAsync(SuperAdmin, "Super Admin", ParolaTest, Roluri.SuperAdmin, null);
        foreach (var (cod, utilizator, persoane) in new[] { ("alfa", UtilizatorAlfa, 2), ("beta", UtilizatorBeta, 1) })
        {
            var spital = spitale.Creeaza(new SpitalNou(cod, $"Spitalul {cod}"));
            await conturi.CreeazaContAsync(utilizator, $"Salarizare {cod}", ParolaTest, Roluri.Salarizare, spital);
            var cnp = spitale.ProtectieCnp(spital);
            using var db = spitale.DeschideBaza(spital, "test.pregatire");
            for (int i = 0; i < persoane; i++)
            {
                var text = $"19001010000{i}{cod.Length}";
                db.Persoane.Add(new Persoana { CnpCriptat = cnp.Cripteaza(text), CnpAmprenta = cnp.Amprenta(text), Nume = "TEST", Prenume = $"{cod} {i}" });
            }
            db.SaveChanges();
        }
        Disponibil = true;
    }

    /// <summary>Un context nou, ca o cerere separată.</summary>
    public AsyncServiceScope Scope() => Servicii.CreateAsyncScope();

    public string NumeBaza(string cod) => _prefix + cod;

    public string DirChei => _dirChei;

    public async Task<bool> BazaExista(string numeBaza)
    {
        await using var c = new NpgsqlConnection(ConexiuneBaza.PentruBaza(_server, "postgres"));
        await c.OpenAsync();
        await using var cmd = new NpgsqlCommand("select count(*) from pg_database where datname = @n", c);
        cmd.Parameters.AddWithValue("n", numeBaza);
        return (long)(await cmd.ExecuteScalarAsync())! > 0;
    }

    /// <summary>O bază goală (fără tabele), ca una rămasă de la o creare întreruptă.</summary>
    public async Task CreeazaBazaGoala(string numeBaza)
    {
        await using var c = new NpgsqlConnection(ConexiuneBaza.PentruBaza(_server, "postgres"));
        await c.OpenAsync();
        await using var cmd = new NpgsqlCommand($"create database \"{numeBaza}\"", c);
        await cmd.ExecuteNonQueryAsync();
    }

    public async ValueTask DisposeAsync()
    {
        ArhivaCopie.Sterge();
        if (_server.Length == 0)
        {
            return;
        }
        if (Servicii is not null)
        {
            await Servicii.DisposeAsync();
        }
        NpgsqlConnection.ClearAllPools();
        await StergeBazeleDeTest();
        if (Directory.Exists(_dirChei))
        {
            Directory.Delete(_dirChei, recursive: true);
        }
    }

    private async Task StergeBazeleDeTest()
    {
        await using var c = new NpgsqlConnection(ConexiuneBaza.PentruBaza(_server, "postgres"));
        await c.OpenAsync();
        var nume = new List<string>();
        await using (var cmd = new NpgsqlCommand("select datname from pg_database where datname = @c or starts_with(datname, @p)", c))
        {
            cmd.Parameters.AddWithValue("c", _catalog);
            cmd.Parameters.AddWithValue("p", _prefix);
            await using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync())
            {
                nume.Add(r.GetString(0));
            }
        }
        foreach (var n in nume)
        {
            // Numele vin din pg_database și încep cu prefixul de test; ghilimelele protejează identificatorul.
            await using var drop = new NpgsqlCommand($"drop database \"{n.Replace("\"", "\"\"")}\" with (force)", c) { CommandTimeout = 300 };
            await drop.ExecuteNonQueryAsync();
        }
    }
}
