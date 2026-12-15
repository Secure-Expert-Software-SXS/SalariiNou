using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Salarii.Date;
using Salarii.Import;
using Salarii.Teste.Golden;
using G = Salarii.Teste.Golden.Golden;

namespace Salarii.Teste.Date;

/// <summary>
/// Drumul complet: DBF → entități → PostgreSQL → citire înapoi → calculul lunii. Rezultatele trebuie să fie
/// identice cu calculul făcut direct din DBF (295 din 295). Folosește o bază separată, „…_test_import”, refăcută la
/// fiecare rulare; baza de lucru (salarii_dev) nu se atinge. Se sare fără DATA_DIR sau DB_CONEXIUNE.
/// </summary>
public class ImportBazaTeste(ITestOutputHelper iesire)
{
    [Fact]
    public void Datele_importate_in_baza_si_citite_inapoi_dau_aceleasi_rezultate()
    {
        var (legacy, _) = G.DateSauSari();
        var conexiune = ConexiuneBaza.Gaseste();
        Livrare.SkipWhen(conexiune is null, "Baza de date (DB_CONEXIUNE) nu e configurată pe acest calculator.");
        var cs = new NpgsqlConnectionStringBuilder(conexiune) { Database = $"{new NpgsqlConnectionStringBuilder(conexiune).Database}_test_import" };
        var optiuni = ConexiuneBaza.Optiuni(cs.ConnectionString);
        var protectie = new ProtectieCnp(ProtectieCnp.DinText(ProtectieCnp.CheieNoua()));
        var ceas = Stopwatch.StartNew();

        using (var db = new SalariiDbContext(optiuni))
        {
            db.Database.EnsureDeleted();
            db.Database.Migrate();
            db.AuditActiv = false;
            ImportEntitati.Importa(legacy, protectie, out _).ScrieIn(db);
        }
        iesire.WriteLine($"Scriere: {ceas.Elapsed.TotalSeconds:0.0} s");

        ceas.Restart();
        DateSpital citite;
        using (var db = new SalariiDbContext(optiuni))
        {
            citite = DateSpital.CitesteDin(db);
            Assert.Equal(legacy.Fispers.Count, db.Contracte.Count());
            Assert.Equal(0, db.Jurnal.Count());
        }
        iesire.WriteLine($"Citire: {ceas.Elapsed.TotalSeconds:0.0} s");

        var asteptat = G.CalculeazaLunaSauSari();
        var luna = ImportEntitatiGoldenTeste.CalculeazaPrinEntitati(citite, legacy, protectie);
        var vechi = asteptat.Rezultate.ToDictionary(x => x.Rezultat.Marca, x => ImportEntitatiGoldenTeste.Text(x.Rezultat));
        var diferite = luna.Rezultate.Where(r => vechi[r.Marca] != ImportEntitatiGoldenTeste.Text(r)).Select(r => r.Marca).ToList();
        iesire.WriteLine($"Rezultate identice: {luna.Rezultate.Count - diferite.Count} din {luna.Rezultate.Count}");
        if (diferite.Count > 0)
        {
            var r = luna.Rezultate.First(x => x.Marca == diferite[0]);
            var v = asteptat.Rezultate.First(x => x.Rezultat.Marca == diferite[0]).Rezultat;
            iesire.WriteLine($"Prima diferență (marca {r.Marca}): {ImportEntitatiGoldenTeste.PrimaDiferenta(v, r)}");
        }

        Assert.Equal(asteptat.Rezultate.Count, luna.Rezultate.Count);
        Assert.Empty(diferite);
    }
}
