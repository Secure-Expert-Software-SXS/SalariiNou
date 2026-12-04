using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Salarii.Date;
using Salarii.Domeniu;

namespace Salarii.Teste.Date;

/// <summary>Structura bazei de date, verificată fără conexiune (modelul EF Core și migrările).</summary>
public class ModelBazaTeste
{
    // Modelul se construiește fără să se conecteze; șirul nu conține parolă și nu e folosit.
    private static SalariiDbContext Context() => new(ConexiuneBaza.Optiuni("Host=localhost;Database=model"));

    private static IEntityType Tabel<T>(SalariiDbContext db) => db.Model.FindEntityType(typeof(T))!;

    [Fact]
    public void Migrarile_sunt_la_zi_cu_modelul()
    {
        using var db = Context();
        Assert.False(db.Database.HasPendingModelChanges(),
            "Modelul s-a schimbat: rulează „dotnet ef migrations add <Nume> --project src/Salarii.Date --output-dir Migrari”.");
    }

    [Fact]
    public void Tabelele_si_coloanele_au_nume_in_romana_cu_litere_mici()
    {
        using var db = Context();
        var t = Tabel<SalariuTarifarContract>(db);
        Assert.Equal("salarii_tarifare", t.GetTableName());
        Assert.Equal("valabil_de_la", t.FindProperty(nameof(SalariuTarifarContract.ValabilDeLa))!.GetColumnName());
        Assert.Equal("persoane", Tabel<Persoana>(db).GetTableName());
        Assert.Equal("cnp_amprenta", Tabel<Persoana>(db).FindProperty(nameof(Persoana.CnpAmprenta))!.GetColumnName());

        foreach (var tip in db.Model.GetEntityTypes())
        {
            Assert.Matches("^[a-z_]+$", tip.GetTableName());
            Assert.All(tip.GetProperties(), p => Assert.Matches("^[a-z0-9_]+$", p.GetColumnName()));
        }
    }

    [Fact]
    public void Banii_au_doua_zecimale_iar_procentele_patru()
    {
        using var db = Context();
        var salariu = Tabel<SalariuTarifarContract>(db).FindProperty(nameof(SalariuTarifarContract.Valoare))!;
        Assert.Equal((18, 2), (salariu.GetPrecision(), salariu.GetScale()));

        var procent = Tabel<TipRetinere>(db).FindProperty(nameof(TipRetinere.Procent))!;
        Assert.Equal(4, procent.GetScale());

        // Niciun decimal fără precizie stabilită (altfel PostgreSQL ar folosi numeric fără limită).
        var faraPrecizie = db.Model.GetEntityTypes().SelectMany(t => t.GetProperties())
            .Where(p => p.ClrType == typeof(decimal) && (p.GetPrecision() is null || p.GetScale() is null));
        Assert.Empty(faraPrecizie);
    }

    [Fact]
    public void Codurile_din_nomenclatoare_se_pastreaza_la_migrare()
    {
        using var db = Context();
        Assert.Equal(ValueGenerated.Never, Tabel<Spor>(db).FindProperty("Id")!.ValueGenerated);
        Assert.Equal(ValueGenerated.Never, Tabel<TipRetinere>(db).FindProperty("Id")!.ValueGenerated);
        Assert.Equal(ValueGenerated.OnAdd, Tabel<Persoana>(db).FindProperty("Id")!.ValueGenerated);
    }

    [Fact]
    public void Un_nomenclator_folosit_nu_se_poate_sterge_in_cascada()
    {
        using var db = Context();
        var spor = Tabel<SporAcordat>(db).GetForeignKeys().Single(f => f.PrincipalEntityType.ClrType == typeof(Spor));
        Assert.Equal(DeleteBehavior.Restrict, spor.DeleteBehavior);

        var contract = Tabel<SporAcordat>(db).GetForeignKeys().Single(f => f.PrincipalEntityType.ClrType == typeof(Contract));
        Assert.Equal(DeleteBehavior.Cascade, contract.DeleteBehavior);
    }

    [Fact]
    public void O_singura_linie_de_valori_si_de_rezultat_pe_contract_si_luna()
    {
        using var db = Context();
        foreach (var t in new[] { Tabel<ValoriLunaContract>(db), Tabel<RezultatLunaContract>(db) })
        {
            var index = Assert.Single(t.GetIndexes(), i => i.IsUnique);
            Assert.Equal(["ContractId", "Luna"], index.Properties.Select(p => p.Name));
        }
        Assert.Equal("jsonb", Tabel<RezultatLunaContract>(db).FindProperty(nameof(RezultatLunaContract.RezultatComplet))!.GetColumnType());
    }

    [Theory]
    [InlineData("CnpAmprenta", "cnp_amprenta")]
    [InlineData("Id", "id")]
    [InlineData("ValabilPanaLa", "valabil_pana_la")]
    public void Numele_proprietatii_devine_nume_de_coloana(string proprietate, string coloana) =>
        Assert.Equal(coloana, SalariiDbContext.LitereMici(proprietate));
}
