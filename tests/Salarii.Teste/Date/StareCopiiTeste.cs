using Salarii.Catalog.Copii;

namespace Salarii.Teste.Date;

/// <summary>Avertismentele despre copiile de siguranță de pe pagina de start (fără bază de date).</summary>
public class StareCopiiTeste
{
    private static readonly DateTimeOffset Acum = new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);

    private static EvenimentCopie Ev(FelCopie fel, bool reusita, double oreInUrma, string? mesaj = null) =>
        new() { Fel = fel, Reusita = reusita, Data = Acum.AddHours(-oreInUrma), Octeti = reusita ? 1000 : null, Mesaj = mesaj };

    private static List<FelAvertismentCopii> Avertismente(params EvenimentCopie[] ev) =>
        RegulileCopiilor.Stare(true, ev, Acum).Avertismente.Select(a => a.Fel).ToList();

    [Fact]
    public void Copia_de_azi_noapte_si_proba_recenta_nu_dau_avertismente()
    {
        var stare = RegulileCopiilor.Stare(true, [Ev(FelCopie.Copie, true, 8), Ev(FelCopie.Copie, true, 32), Ev(FelCopie.Proba, true, 24 * 10)], Acum);

        Assert.Empty(stare.Avertismente);
        Assert.Equal(Acum.AddHours(-8), stare.UltimaCopie);
        Assert.Equal(1000, stare.OctetiUltimaCopie);
        Assert.Equal(Acum.AddDays(-10), stare.UltimaProba);
    }

    [Fact]
    public void Fara_nicio_copie_sau_cu_ultima_copie_buna_mai_veche_de_o_zi()
    {
        Assert.Equal([FelAvertismentCopii.FaraCopie], Avertismente());
        Assert.Empty(Avertismente(Ev(FelCopie.Copie, true, 25.9)));
        Assert.Equal([FelAvertismentCopii.CopieVeche], Avertismente(Ev(FelCopie.Copie, true, 26.1)));
    }

    [Fact]
    public void Ultima_incercare_nereusita_se_arata_cu_motivul_chiar_daca_ieri_a_mers()
    {
        var stare = RegulileCopiilor.Stare(true, [Ev(FelCopie.Copie, false, 8, "disc plin"), Ev(FelCopie.Copie, true, 20)], Acum);

        var a = Assert.Single(stare.Avertismente);
        Assert.Equal(FelAvertismentCopii.CopieNereusita, a.Fel);
        Assert.Equal("disc plin", a.Mesaj);
        Assert.Equal(Acum.AddHours(-8), a.Data);
        // după o copie bună, greșeala de dinainte nu se mai arată
        Assert.Empty(Avertismente(Ev(FelCopie.Copie, true, 2), Ev(FelCopie.Copie, false, 8)));
        // fără nicio copie bună de două zile: amândouă
        Assert.Equal([FelAvertismentCopii.CopieVeche, FelAvertismentCopii.CopieNereusita],
            Avertismente(Ev(FelCopie.Copie, false, 8), Ev(FelCopie.Copie, false, 32), Ev(FelCopie.Copie, true, 56)));
    }

    [Fact]
    public void Proba_nereusita_veche_sau_lipsa_dupa_cinci_saptamani_de_copii()
    {
        var copie = Ev(FelCopie.Copie, true, 5);
        Assert.Equal([FelAvertismentCopii.ProbaNereusita], Avertismente(copie, Ev(FelCopie.Proba, false, 3), Ev(FelCopie.Proba, true, 24 * 28)));
        Assert.Equal([FelAvertismentCopii.ProbaVeche], Avertismente(copie, Ev(FelCopie.Proba, true, 24 * 36)));
        Assert.Empty(Avertismente(copie, Ev(FelCopie.Proba, true, 24 * 34)));
        // Fără nicio probă: abia după 5 săptămâni de la prima copie (la instalare proba se face odată cu prima copie).
        Assert.Empty(Avertismente(copie, Ev(FelCopie.Copie, true, 24 * 20)));
        Assert.Equal([FelAvertismentCopii.FaraProba], Avertismente(copie, Ev(FelCopie.Copie, true, 24 * 36)));
    }

    [Fact]
    public void Refacerile_nu_conteaza_iar_fara_copii_facute_de_program_nu_se_arata_nimic()
    {
        Assert.Empty(Avertismente(Ev(FelCopie.Copie, true, 3), Ev(FelCopie.Refacere, false, 1), Ev(FelCopie.Proba, true, 24)));

        var stare = RegulileCopiilor.Stare(false, [], Acum);
        Assert.False(stare.Configurat);
        Assert.Empty(stare.Avertismente);
    }
}
