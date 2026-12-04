using Salarii.Domeniu;
using Salarii.Servicii;

namespace Salarii.Teste.Servicii;

/// <summary>Verificarea CNP-ului, a contului bancar și calculul vechimii la o lună (CNP-uri inventate).</summary>
public class CnpSiContTeste
{
    [Theory]
    [InlineData("1850315400010", "M", 1985, 3, 15)]
    [InlineData("2850723400025", "F", 1985, 7, 23)]
    [InlineData("5150609400044", "M", 2015, 6, 9)]
    [InlineData("6150203400053", "F", 2015, 2, 3)]
    [InlineData("185 0315 400010", "M", 1985, 3, 15)]
    public void CNP_corect(string cnp, string sex, int an, int luna, int zi)
    {
        Assert.Null(Cnp.Verifica(cnp));
        Assert.Equal(sex, Cnp.Sex(cnp));
        Assert.Equal(new DateOnly(an, luna, zi), Cnp.DataNasterii(cnp));
    }

    [Theory]
    [InlineData("1850315400011", "cifra de control")]
    [InlineData("185031540001", "13 cifre")]
    [InlineData("18503154000100", "13 cifre")]
    [InlineData("1853215400010", "Data nașterii")]
    [InlineData("0850315400010", "nu poate începe cu 0")]
    [InlineData("185O315400010", "13 cifre")]
    [InlineData("", "13 cifre")]
    public void CNP_gresit_are_mesaj_clar(string cnp, string mesaj) =>
        Assert.Contains(mesaj, Cnp.Verifica(cnp));

    [Theory]
    [InlineData("RO49 AAAA 1B31 0075 9384 0000", true)]
    [InlineData("ro49aaaa1b31007593840000", true)]
    [InlineData("RO49AAAA1B31007593840001", false)]
    [InlineData("RO49AAAA1B3100759384", false)]
    [InlineData("4111111111111111", true)]
    [InlineData("41111", false)]
    [InlineData("", true)]
    public void Contul_bancar(string cont, bool corect) =>
        Assert.Equal(corect, ContBancar.Verifica(ContBancar.Normalizeaza(cont)) is null);

    [Theory]
    [InlineData(5, 3, 0, "2026-09-01", "2026-09-01", 5, 3)]
    [InlineData(5, 3, 0, "2026-09-01", "2026-10-01", 5, 4)]
    [InlineData(5, 11, 0, "2026-09-01", "2026-10-01", 6, 0)]
    [InlineData(0, 0, 20, "2026-09-15", "2026-10-01", 0, 1)]
    [InlineData(0, 0, 10, "2026-09-15", "2026-10-01", 0, 0)]
    [InlineData(10, 0, 0, "2026-09-15", "2026-09-01", 10, 0)]
    public void Vechimea_la_inceputul_unei_luni(int ani, int luni, int zile, string laData, string luna, int aniLuna, int luniLuna)
    {
        var c = new Contract { VechimeAni = ani, VechimeLuni = luni, VechimeZile = zile, VechimeLaData = DateOnly.Parse(laData) };
        Assert.Equal((aniLuna, luniLuna), ServiciuPersonal.VechimeLa(c, DateOnly.Parse(luna)));
    }
}
