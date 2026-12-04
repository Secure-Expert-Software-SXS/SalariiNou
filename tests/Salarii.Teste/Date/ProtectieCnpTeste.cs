using Salarii.Date;

namespace Salarii.Teste.Date;

/// <summary>Criptarea și amprenta CNP-ului (cu chei de test, generate în test).</summary>
public class ProtectieCnpTeste
{
    private const string Cnp = "1900101000000";
    private static readonly ProtectieCnp Protectie = new(ProtectieCnp.DinText(ProtectieCnp.CheieNoua()));

    [Fact]
    public void Cnp_ul_criptat_se_decripteaza_la_loc()
    {
        var criptat = Protectie.Cripteaza(Cnp);

        Assert.Equal(Cnp, Protectie.Decripteaza(criptat));
        Assert.DoesNotContain("1900101", System.Text.Encoding.ASCII.GetString(criptat));
    }

    [Fact]
    public void Acelasi_cnp_criptat_de_doua_ori_arata_diferit()
    {
        Assert.NotEqual(Protectie.Cripteaza(Cnp), Protectie.Cripteaza(Cnp));
    }

    [Fact]
    public void Amprenta_e_aceeasi_pentru_acelasi_cnp_si_diferita_pentru_altul()
    {
        Assert.Equal(Protectie.Amprenta(Cnp), Protectie.Amprenta(" 1900101000000 "));
        Assert.NotEqual(Protectie.Amprenta(Cnp), Protectie.Amprenta("2900101000000"));
        Assert.Equal(32, Protectie.Amprenta(Cnp).Length);
    }

    [Fact]
    public void Alt_spital_cu_alta_cheie_nu_poate_citi_cnp_ul_si_are_alta_amprenta()
    {
        var altSpital = new ProtectieCnp(ProtectieCnp.DinText(ProtectieCnp.CheieNoua()));

        Assert.Throws<CheieCnpException>(() => altSpital.Decripteaza(Protectie.Cripteaza(Cnp)));
        Assert.NotEqual(Protectie.Amprenta(Cnp), altSpital.Amprenta(Cnp));
    }

    [Fact]
    public void O_valoare_criptata_modificata_e_respinsa()
    {
        var criptat = Protectie.Cripteaza(Cnp);
        criptat[^1] ^= 1;

        Assert.Throws<CheieCnpException>(() => Protectie.Decripteaza(criptat));
    }

    [Theory]
    [InlineData("nu e base64!")]
    [InlineData("AAAA")]                 // 3 octeți, nu 32
    public void O_cheie_gresita_e_respinsa_cu_mesaj_clar(string cheie)
    {
        var e = Assert.Throws<CheieCnpException>(() => new ProtectieCnp(ProtectieCnp.DinText(cheie)));
        Assert.DoesNotContain(cheie, e.Message);
    }

    [Fact]
    public void Cheile_in_fisiere_cate_una_pe_spital_si_niciodata_inlocuite()
    {
        var dir = Path.Combine(Path.GetTempPath(), "salarii_test_chei_" + Guid.NewGuid().ToString("N"));
        try
        {
            var chei = new CheiCnpInFisiere(dir);
            Assert.False(chei.Exista("alfa"));
            var lipsa = Assert.Throws<CheieCnpException>(() => chei.Pentru("alfa"));
            Assert.Contains("alfa", lipsa.Message);

            chei.Creeaza("alfa");
            chei.Creeaza("beta");
            Assert.True(chei.Exista("alfa"));
            var criptat = chei.Pentru("alfa").Cripteaza(Cnp);
            Assert.Equal(Cnp, chei.Pentru("alfa").Decripteaza(criptat));
            Assert.NotEqual(chei.Pentru("alfa").Amprenta(Cnp), chei.Pentru("beta").Amprenta(Cnp));

            // O cheie existentă nu se înlocuiește: datele criptate cu ea ar deveni de necitit.
            Assert.Throws<IOException>(() => chei.Creeaza("alfa"));
            Assert.Equal(Cnp, chei.Pentru("alfa").Decripteaza(criptat));
            Assert.ThrowsAny<ArgumentException>(() => chei.Exista("../alt-dosar"));
        }
        finally
        {
            if (Directory.Exists(dir))
            {
                Directory.Delete(dir, recursive: true);
            }
        }
    }

    [Fact]
    public void Fara_locul_cheilor_configurat_eroarea_e_clara()
    {
        var e = Assert.Throws<CheieCnpException>(() => FurnizorCheiCnp.DinConfigurare(_ => null));
        Assert.Contains("CHEI_CNP_DIR", e.Message);
    }
}
