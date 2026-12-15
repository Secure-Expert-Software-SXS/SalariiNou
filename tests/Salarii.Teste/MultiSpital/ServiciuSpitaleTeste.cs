using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Salarii.Catalog;
using Salarii.Domeniu;
using Salarii.Date;

namespace Salarii.Teste.MultiSpital;

/// <summary>Crearea spitalelor: baza proprie, cheia proprie, înscrierea în catalog și refuzurile.</summary>
[Collection(ColectieMultiSpital.Nume)]
public class ServiciuSpitaleTeste(MediuMultiSpital mediu, ITestOutputHelper iesire)
{
    [Fact]
    public async Task Fiecare_spital_are_baza_lui_migrata_si_cheia_lui()
    {
        mediu.SariDacaLipseste();
        await using var scope = mediu.Scope();
        var spitale = scope.ServiceProvider.GetRequiredService<ServiciuSpitale>();
        var alfa = spitale.Gaseste("alfa");
        var beta = spitale.Gaseste("beta");

        Assert.Equal(mediu.NumeBaza("alfa"), alfa.NumeBazaDate);
        Assert.True(await mediu.BazaExista(alfa.NumeBazaDate));
        Assert.True(await mediu.BazaExista(beta.NumeBazaDate));
        using (var db = spitale.DeschideBaza(alfa, "test"))
        {
            Assert.Empty(db.Database.GetPendingMigrations());
            Assert.Equal(2, db.Persoane.Count());
        }
        using (var db = spitale.DeschideBaza(beta, "test"))
        {
            Assert.Equal(1, db.Persoane.Count());
        }

        // Chei diferite: același CNP are amprente diferite, iar ce a criptat un spital nu se decriptează cu cheia altuia.
        var cnpAlfa = spitale.ProtectieCnp(alfa);
        var cnpBeta = spitale.ProtectieCnp(beta);
        const string cnp = "1900101000011";
        Assert.NotEqual(cnpAlfa.Amprenta(cnp), cnpBeta.Amprenta(cnp));
        Assert.ThrowsAny<Exception>(() => cnpBeta.Decripteaza(cnpAlfa.Cripteaza(cnp)));
        Assert.Equal(cnp, cnpAlfa.Decripteaza(cnpAlfa.Cripteaza(cnp)));
    }

    [Theory]
    [InlineData("A")]
    [InlineData("1abc")]
    [InlineData("spital-nou")]
    [InlineData("x; drop database")]
    public async Task Un_cod_invalid_e_refuzat_fara_sa_creeze_ceva(string cod)
    {
        mediu.SariDacaLipseste();
        await using var scope = mediu.Scope();
        var spitale = scope.ServiceProvider.GetRequiredService<ServiciuSpitale>();
        Assert.ThrowsAny<ArgumentException>(() => spitale.Creeaza(new SpitalNou(cod, "Spital")));
        Assert.False(scope.ServiceProvider.GetRequiredService<CatalogDbContext>().Spitale.Any(s => s.Cod == cod));
    }

    [Fact]
    public async Task Un_cod_existent_e_refuzat()
    {
        mediu.SariDacaLipseste();
        await using var scope = mediu.Scope();
        var spitale = scope.ServiceProvider.GetRequiredService<ServiciuSpitale>();
        var e = Assert.Throws<CerereInvalidaException>(() => spitale.Creeaza(new SpitalNou("alfa", "Alt spital")));
        Assert.Contains("există deja", e.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task O_baza_goala_ramasa_de_la_o_creare_intrerupta_nu_blocheaza_codul()
    {
        mediu.SariDacaLipseste();
        // Auditul, R6: procesul oprit după crearea bazei și înainte de rândul din catalog lăsa o bază fără spital, iar codul nu
        // se mai putea folosi. Una goală se șterge și se face din nou; una cu date rămâne neatinsă.
        await mediu.CreeazaBazaGoala(mediu.NumeBaza("intrerupt"));
        await using var scope = mediu.Scope();
        var spitale = scope.ServiceProvider.GetRequiredService<ServiciuSpitale>();
        var s = spitale.Creeaza(new SpitalNou("intrerupt", "Spital întrerupt"));
        Assert.True(await mediu.BazaExista(s.NumeBazaDate));
        Assert.True(scope.ServiceProvider.GetRequiredService<CatalogDbContext>().Spitale.Any(x => x.Cod == "intrerupt"));
    }

    [Fact]
    public async Task O_cheie_existenta_nu_se_refoloseste_si_nu_ramane_nimic_pe_jumatate()
    {
        mediu.SariDacaLipseste();
        // O cheie rămasă de la altceva, cu același cod: spitalul nou nu o preia, iar baza lui nu se creează.
        var chei = new CheiCnpInFisiere(mediu.DirChei);
        chei.Creeaza("orfan");
        await using var scope = mediu.Scope();
        var spitale = scope.ServiceProvider.GetRequiredService<ServiciuSpitale>();

        Assert.Throws<CerereInvalidaException>(() => spitale.Creeaza(new SpitalNou("orfan", "Spital")));
        Assert.False(await mediu.BazaExista(mediu.NumeBaza("orfan")));
        Assert.False(scope.ServiceProvider.GetRequiredService<CatalogDbContext>().Spitale.Any(s => s.Cod == "orfan"));
        Assert.Throws<IOException>(() => chei.Creeaza("orfan"));
    }

    [Fact]
    public async Task Un_spital_nou_se_configureaza_din_sablon_o_singura_data()
    {
        mediu.SariDacaLipseste();
        await using var scope = mediu.Scope();
        var spitale = scope.ServiceProvider.GetRequiredService<ServiciuSpitale>();
        var spital = spitale.Creeaza(new SpitalNou("din_sablon", "Spital configurat din șablon"));
        var ceas = System.Diagnostics.Stopwatch.StartNew();
        spitale.AplicaSablonNational(spital, "test.sablon");
        iesire.WriteLine($"Șablonul s-a aplicat în {ceas.Elapsed.TotalSeconds:0.0} s");

        DateSpital date;
        using (var db = spitale.DeschideBaza(spital, "test"))
        {
            date = DateSpital.CitesteDin(db);
            var jurnal = Assert.Single(db.Jurnal.ToList());
            Assert.Equal("Configurare din șablonul național", jurnal.Operatie);
            Assert.Equal("test.sablon", jurnal.Utilizator);
        }
        var sablon = SablonNational.Incarca();
        Assert.Equal(sablon.ParametriLegali.Count, date.ParametriLegali.Count);
        Assert.Equal(sablon.Calendar().Count, date.Calendar.Count);
        var p = new ConversieMotor(date, new DateOnly(2026, 12, 1), spitale.ProtectieCnp(spital)).Parametri;
        Assert.Equal(25m, p.Fiscal.ProcentCas);

        // A doua oară e refuzat: nu se amestecă două configurări.
        var e = Assert.Throws<CerereInvalidaException>(() => spitale.AplicaSablonNational(spital, "test.sablon"));
        Assert.Contains("are deja configurarea", e.Message);
    }

    [Fact]
    public async Task Migrarea_tuturor_spitalelor()
    {
        mediu.SariDacaLipseste();
        await using var scope = mediu.Scope();
        var rezultat = scope.ServiceProvider.GetRequiredService<ServiciuSpitale>().MigreazaToate();
        Assert.Contains("alfa: la zi", rezultat);
        Assert.Contains("beta: la zi", rezultat);
    }

    [Fact]
    public async Task Parolele_si_datele_secrete_nu_intra_in_jurnalul_catalogului()
    {
        mediu.SariDacaLipseste();
        await using var scope = mediu.Scope();
        var catalog = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
        var randuri = catalog.Jurnal.Where(j => j.Tabel == "utilizatori").ToList();
        Assert.NotEmpty(randuri);
        Assert.Contains(randuri, j => j.Utilizator == "test.pregatire");
        Assert.All(randuri.Where(j => j.Operatie == "Adaugare"), j =>
        {
            Assert.DoesNotContain("AQAAAA", j.ValoriNoi ?? ""); // începutul oricărui hash de parolă ASP.NET Identity
            Assert.Contains("[secret]", j.ValoriNoi ?? "");
        });
        Assert.Contains(catalog.Jurnal, j => j.Tabel == "spitale" && j.Operatie == "Adaugare");
    }
}
