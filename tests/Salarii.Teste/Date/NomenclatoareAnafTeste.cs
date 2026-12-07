using Salarii.Domeniu;

namespace Salarii.Teste.Date;

/// <summary>
/// Listele oficiale ale D112 din program sunt aceleași cu cele din schema XSD a ANAF (<c>docs/anaf/</c>): o casă de
/// sănătate, un cod CAEN sau o obligație de plată pe care ANAF n-o primește s-ar vedea abia la depunere.
/// </summary>
public class NomenclatoareAnafTeste
{
    [Fact]
    public void Casele_de_sanatate_sunt_exact_cele_din_schema()
    {
        Assert.Equal(NomenclatoareAnaf.ListaDinSchema("Str_casaAngListSType").Order(),
            NomenclatoareAnaf.CaseSanatate.Select(c => c.Cod).Order());
        Assert.Equal(NomenclatoareAnaf.CaseSanatate.Count, NomenclatoareAnaf.CaseSanatate.Select(c => c.Denumire).Distinct().Count());
    }

    [Fact]
    public void Codurile_CAEN_vin_din_schema()
    {
        Assert.Contains("8610", NomenclatoareAnaf.CoduriCaen);
        Assert.DoesNotContain("0000", NomenclatoareAnaf.CoduriCaen);
        Assert.True(NomenclatoareAnaf.CoduriCaen.Count > 600);
    }

    [Fact]
    public void Obligatiile_de_plata_au_coduri_primite_de_schema()
    {
        var coduri = NomenclatoareAnaf.ListaDinSchema("Str_A_cod_obligListSType");
        var bugetare = NomenclatoareAnaf.ListaDinSchema("Str_A_codBugetarV7SType");
        Assert.All(NomenclatoareAnaf.ObligatiiPlata, o =>
        {
            Assert.True(coduri.Contains(o.Cod) != NomenclatoareAnaf.ObligatiiLipsaDinSchema.Contains(o.Cod), o.Cod);
            Assert.Contains(o.CodBugetar, bugetare);
        });
        Assert.Equal(NomenclatoareAnaf.ObligatiiPlata.Count, NomenclatoareAnaf.ObligatiiPlata.Select(o => o.Cod).Distinct().Count());
    }

    [Fact]
    public void Conditiile_de_munca_au_coduri_unice_si_zero_e_normale()
    {
        Assert.Equal(NomenclatoareAnaf.ConditiiMunca.Count, NomenclatoareAnaf.ConditiiMunca.Select(c => c.Cod).Distinct().Count());
        Assert.Equal(CategorieConditiiMunca.Normale, NomenclatoareAnaf.Conditii(0)!.Categorie);
        Assert.Equal(CategorieConditiiMunca.Deosebite, NomenclatoareAnaf.Conditii(19)!.Categorie);
        Assert.Null(NomenclatoareAnaf.Conditii(4));
        Assert.Single(NomenclatoareAnaf.ConditiiMunca, c => c.Categorie == CategorieConditiiMunca.Normale);
    }
}
