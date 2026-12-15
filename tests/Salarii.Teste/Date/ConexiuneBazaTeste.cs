using Microsoft.EntityFrameworkCore;
using Salarii.Date;
using Salarii.Domeniu;

namespace Salarii.Teste.Date;

/// <summary>
/// Teste pe baza de date PostgreSQL de dezvoltare. Se sar dacă DB_CONEXIUNE nu e setată (variabilă de mediu sau
/// .env.local). Aplică migrările (creează baza dacă lipsește), apoi scriu și citesc într-o tranzacție anulată.
/// </summary>
public class ConexiuneBazaTeste
{
    private static SalariiDbContext ContextSauSari()
    {
        var conexiune = ConexiuneBaza.Gaseste();
        Livrare.SkipWhen(conexiune is null, "Baza de date (DB_CONEXIUNE) nu e configurată pe acest calculator.");
        return new SalariiDbContext(ConexiuneBaza.Optiuni(conexiune!));
    }

    [Fact]
    public void Migrarile_se_aplica_si_un_contract_se_scrie_si_se_citeste()
    {
        using var db = ContextSauSari();
        db.Database.Migrate();
        Assert.Empty(db.Database.GetPendingMigrations());

        using var tranzactie = db.Database.BeginTransaction();
        var spor = new Spor { Id = 999_999_001, Denumire = "Spor test", ModCalcul = "Procent Salar", Procent = 12.5m };
        db.Sporuri.Add(spor);
        var persoana = new Persoana
        {
            CnpCriptat = [1, 2, 3],
            CnpAmprenta = [9, 9, 9, 1],
            Nume = "TEST",
            Prenume = "Ion",
            Contracte =
            [
                new Contract
                {
                    Marca = 999_999_001,
                    TipContract = "CONTRACT DE MUNCA",
                    SalariiTarifare = [new SalariuTarifarContract { ValabilDeLa = new(2026, 1, 1), Valoare = 4567.89m }],
                    Sporuri = [new SporAcordat { SporId = spor.Id, ValabilDeLa = new(2026, 1, 1) }],
                },
            ],
        };
        db.Persoane.Add(persoana);
        db.SaveChanges();
        db.ChangeTracker.Clear();

        var citit = db.Contracte
            .Include(c => c.SalariiTarifare)
            .Include(c => c.Sporuri)
            .Single(c => c.Marca == 999_999_001);
        Assert.Equal(persoana.Id, citit.PersoanaId);
        Assert.Equal(4567.89m, Assert.Single(citit.SalariiTarifare).Valoare);
        Assert.Equal(spor.Id, Assert.Single(citit.Sporuri).SporId);
        Assert.Equal(12.5m, db.Sporuri.Single(s => s.Id == spor.Id).Procent);

        tranzactie.Rollback();
    }

    [Fact]
    public void Fiecare_modificare_se_scrie_in_jurnalul_de_audit()
    {
        using var db = ContextSauSari();
        db.Database.Migrate();
        db.Utilizator = "test.audit";
        using var tranzactie = db.Database.BeginTransaction();

        var contract = new Contract { Marca = 999_999_002, TipContract = "CONTRACT DE MUNCA" };
        db.Persoane.Add(new Persoana { CnpCriptat = [7, 7], CnpAmprenta = [9, 9, 9, 2], Nume = "AUDIT", Contracte = [contract] });
        db.SaveChanges();

        var valori = new ValoriLunaContract { ContractId = contract.Id, Luna = new(2026, 9, 1), Premii = 100 };
        db.ValoriLuna.Add(valori);
        db.SaveChanges();
        valori.Premii = 250;
        db.SaveChanges();
        db.ValoriLuna.Remove(valori);
        db.SaveChanges();

        db.ChangeTracker.Clear();
        var jurnal = db.Jurnal.Where(j => j.Utilizator == "test.audit").OrderBy(j => j.Id).ToList();
        var persoana = Assert.Single(jurnal, j => j.Tabel == "persoane");
        Assert.Contains("[criptat]", persoana.ValoriNoi);       // CNP-ul criptat nu se copiază în jurnal
        Assert.NotEqual("0", persoana.Cheie);                   // cheia generată e cea reală, nu 0

        var luna = jurnal.Where(j => j.Tabel == "valori_luna").ToList();
        Assert.Equal(["Adaugare", "Modificare", "Stergere"], luna.Select(j => j.Operatie));
        Assert.Equal(valori.Id.ToString(), luna[1].Cheie);
        Assert.Equal(100m, Valoare(luna[1].ValoriVechi, "Premii"));
        Assert.Equal(250m, Valoare(luna[1].ValoriNoi, "Premii"));
        Assert.DoesNotContain("Diferente", luna[1].ValoriNoi);  // la modificare: doar ce s-a schimbat
        Assert.Contains("ContractId", luna[1].ValoriNoi);       // ... și al cui e rândul
        Assert.Null(luna[2].ValoriNoi);

        tranzactie.Rollback();
    }

    private static decimal Valoare(string? json, string camp) =>
        System.Text.Json.JsonDocument.Parse(json!).RootElement.GetProperty(camp).GetDecimal();
}
