using Salarii.Catalog.Copii;
using Salarii.Date;

namespace Salarii.Teste.Date;

/// <summary>
/// Auditul, C5: cheile (CNP și a copiilor) se pun și într-un al doilea loc, în afara serverului; o cheie din rezervă nu se
/// înlocuiește niciodată; cheia copiilor nu se mai face din nou, în tăcere, când există deja copii făcute cu ea.
/// </summary>
public class RezervaCheiTeste : IDisposable
{
    private readonly string _radacina = Directory.CreateTempSubdirectory("salarii_test_rezerva_").FullName;
    private string Chei => Path.Combine(_radacina, "chei");
    private string Rezerva => Path.Combine(_radacina, "rezerva");

    public RezervaCheiTeste()
    {
        Directory.CreateDirectory(Chei);
        File.WriteAllText(Path.Combine(Chei, "alfa.cheie"), ProtectieCnp.CheieNoua());
        File.WriteAllText(Path.Combine(Chei, CheieCopii.NumeFisier), ProtectieCnp.CheieNoua());
    }

    public void Dispose() => Directory.Delete(_radacina, recursive: true);

    private RezervaChei Cu(string? rezerva) => new(rezerva, Chei, Path.Combine(Chei, CheieCopii.NumeFisier));

    [Fact]
    public void Cheile_lipsa_se_pun_in_rezerva_si_se_verifica()
    {
        var r = Cu(Rezerva);
        Assert.Contains("nu se poate citi", Assert.Single(r.Verifica()));     // dosarul nu există încă
        Directory.CreateDirectory(Rezerva);
        Assert.Equal(2, r.Verifica().Count);                                 // nicio cheie încă acolo
        Assert.Empty(r.Salveaza());
        Assert.Empty(r.Verifica());
        Assert.Equal(File.ReadAllText(Path.Combine(Chei, "alfa.cheie")), File.ReadAllText(Path.Combine(Rezerva, "alfa.cheie")));

        // un spital nou: doar cheia lui se adaugă
        File.WriteAllText(Path.Combine(Chei, "beta.cheie"), ProtectieCnp.CheieNoua());
        Assert.Contains(r.Verifica(), p => p.Contains("beta.cheie"));
        Assert.Empty(r.Salveaza());
        Assert.True(File.Exists(Path.Combine(Rezerva, "beta.cheie")));
    }

    [Fact]
    public void O_cheie_diferita_din_rezerva_nu_se_inlocuieste()
    {
        Directory.CreateDirectory(Rezerva);
        var straina = ProtectieCnp.CheieNoua();
        File.WriteAllText(Path.Combine(Rezerva, "alfa.cheie"), straina);

        var p = Assert.Single(Cu(Rezerva).Salveaza());
        Assert.Contains("alfa.cheie", p);
        Assert.Contains("e alta decât cea de pe server", p);
        Assert.Equal(straina, File.ReadAllText(Path.Combine(Rezerva, "alfa.cheie")));
    }

    [Fact]
    public void Rezerva_trebuie_aleasa_si_sa_nu_fie_dosarul_cheilor()
    {
        Assert.False(Cu(null).Aleasa);
        Assert.Contains("CHEI_REZERVA_DIR", Assert.Single(Cu(null).Verifica()));
        Assert.Contains("chiar dosarul cheilor", Assert.Single(Cu(Chei + Path.DirectorySeparatorChar).Salveaza()));
    }

    [Fact]
    public void Avertismentul_ramane_cat_timp_cheile_nu_sunt_in_rezerva()
    {
        var acum = new DateTimeOffset(2026, 12, 14, 10, 0, 0, TimeSpan.Zero);
        var copie = new EvenimentCopie { Data = acum.AddHours(-3), Fel = FelCopie.Copie, Reusita = true };
        var proba = new EvenimentCopie { Data = acum.AddHours(-2), Fel = FelCopie.Proba, Reusita = true };
        Directory.CreateDirectory(Rezerva);

        var a = Assert.Single(RegulileCopiilor.Stare(true, [copie, proba], acum, Cu(Rezerva).Verifica()).Avertismente);
        Assert.Equal(FelAvertismentCopii.RezervaChei, a.Fel);
        Assert.Contains("alfa.cheie", a.Mesaj);

        Cu(Rezerva).Salveaza();
        Assert.Empty(RegulileCopiilor.Stare(true, [copie, proba], acum, Cu(Rezerva).Verifica()).Avertismente);
        // unde copiile nu le face programul (cloud, dezvoltare), nu se arată nimic
        Assert.Empty(RegulileCopiilor.Stare(false, [], acum, Cu(null).Verifica()).Avertismente);
    }

    [Fact]
    public void Cheia_copiilor_nu_se_face_din_nou_cand_exista_copii()
    {
        var cale = Path.Combine(_radacina, "alta", CheieCopii.NumeFisier);
        var e = Assert.Throws<CopieException>(() => CheieCopii.CitesteSauCreeaza(cale, existaCopii: true, Path.Combine(Rezerva, CheieCopii.NumeFisier), out _));
        Assert.Contains("Nu fac o cheie nouă", e.Message);
        Assert.Contains(Rezerva, e.Message);
        Assert.False(File.Exists(cale));

        // prima copie: cheia se face; apoi se citește aceeași
        var noua = CheieCopii.CitesteSauCreeaza(cale, existaCopii: false, null, out bool creata);
        Assert.True(creata);
        Assert.Equal(noua, CheieCopii.CitesteSauCreeaza(cale, existaCopii: true, null, out creata));
        Assert.False(creata);
    }
}
