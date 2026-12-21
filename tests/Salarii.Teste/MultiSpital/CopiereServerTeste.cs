using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Salarii.Catalog;
using Salarii.Catalog.Copii;
using Salarii.Date;
using Salarii.Domeniu;

namespace Salarii.Teste.MultiSpital;

/// <summary>
/// Copierea tuturor bazelor pe alt server (ex. Supabase), încercată pe același server sub alte nume: catalogul și
/// spitalele ies la fel (verificate tabel cu tabel), numerotarea continuă, serverul de acum nu se schimbă, iar o copiere
/// care ar suprascrie bazele de acum sau pe cele deja copiate se refuză.
/// </summary>
[Collection(ColectieMultiSpital.Nume)]
public class CopiereServerTeste(MediuMultiSpital mediu)
{
    [Fact]
    public async Task Bazele_se_copiaza_unu_la_unu_pe_alt_server()
    {
        mediu.SariDacaLipseste();
        await using var scope = mediu.Scope();
        var sursa = scope.ServiceProvider.GetRequiredService<OptiuniSalarii>();
        var prefix = mediu.NumeBaza("copie_");
        // Prefixul bazelor copiate începe cu cel al bazelor de test, deci mediul le șterge la sfârșit.
        var destinatie = new OptiuniSalarii(
            new NpgsqlConnectionStringBuilder(sursa.ConexiuneServer) { Host = "127.0.0.1" }.ConnectionString, prefix + "catalog", prefix);

        // Același server, aceleași nume: s-ar șterge bazele de acum.
        var peSine = new CopiereServer(sursa, sursa with { ConexiuneServer = destinatie.ConexiuneServer }, ["alfa"]);
        Assert.Throws<CopieException>(() => peSine.Copiaza(inlocuieste: true).ToList());

        // Doar două spitale: celelalte teste din grup fac multe, iar copierea lor ar lungi testele fără folos.
        var copiere = new CopiereServer(sursa, destinatie, ["alfa", "beta"]);
        var spitale = scope.ServiceProvider.GetRequiredService<ServiciuSpitale>();
        var catalog = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
        string[] coduri = ["alfa", "beta"];
        int persoaneAlfa;
        using (var db = spitale.DeschideBaza(spitale.Gaseste("alfa"), "test"))
        {
            persoaneAlfa = db.Persoane.Count();
        }

        var linii = copiere.Copiaza(inlocuieste: false).ToList();
        Assert.Equal(1 + coduri.Length, linii.Count);
        Assert.All(linii, l => Assert.Contains("verificate", l));

        using (var c = new NpgsqlConnection(ConexiuneBaza.PentruBaza(destinatie.ConexiuneServer, destinatie.BazaCatalog)))
        {
            c.Open();
            var copiate = new List<string>();
            using (var cmd = new NpgsqlCommand("select cod, nume_baza_date from spitale where cod in ('alfa', 'beta') order by cod", c))
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    Assert.Equal(prefix + r.GetString(0), r.GetString(1));
                    copiate.Add(r.GetString(0));
                }
            }
            Assert.Equal(coduri, copiate);
            Assert.Equal(catalog.Users.Count(), Numar(c, "utilizatori"));
        }

        // În copie, un rând nou primește următorul număr, nu unul deja folosit.
        using (var copie = new SalariiDbContext(ConexiuneBaza.Optiuni(ConexiuneBaza.PentruBaza(destinatie.ConexiuneServer, prefix + "alfa"))))
        {
            Assert.Equal(persoaneAlfa, copie.Persoane.Count());
            copie.Utilizator = "test";
            copie.Persoane.Add(new Persoana { CnpCriptat = [1], CnpAmprenta = [2], Nume = "NOU", Prenume = "IN COPIE" });
            copie.SaveChanges();
            Assert.Equal(persoaneAlfa + 1, copie.Persoane.Count());
        }
        using (var db = spitale.DeschideBaza(spitale.Gaseste("alfa"), "test"))
        {
            Assert.Equal(persoaneAlfa, db.Persoane.Count());
        }

        // A doua oară: bazele copiate există, deci se înlocuiesc doar la cerere.
        Assert.Throws<CopieException>(() => copiere.Copiaza(inlocuieste: false).ToList());
        Assert.Equal(1 + coduri.Length, copiere.Copiaza(inlocuieste: true).Count());
        using (var copie = new SalariiDbContext(ConexiuneBaza.Optiuni(ConexiuneBaza.PentruBaza(destinatie.ConexiuneServer, prefix + "alfa"))))
        {
            Assert.Equal(persoaneAlfa, copie.Persoane.Count());
        }
        NpgsqlConnection.ClearAllPools();
    }

    private static long Numar(NpgsqlConnection c, string tabel)
    {
        using var cmd = new NpgsqlCommand($"select count(*) from {tabel}", c);
        return (long)cmd.ExecuteScalar()!;
    }
}
