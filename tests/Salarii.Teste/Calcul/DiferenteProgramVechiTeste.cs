using Salarii.Calcul;

namespace Salarii.Teste.Calcul;

/// <summary>
/// Explicațiile diferențelor față de programul vechi (raportul primei luni): o diferență e explicată doar dacă are semnul și
/// mărimea pe care le dă greșeala veche, cu cel mult rotunjirea (auditul, T1; anexa 02, constatarea 6).
/// </summary>
public class DiferenteProgramVechiTeste
{
    private static readonly ExplicatieDiferenta Deduceri = new(DiferenteProgramVechi.TextDeduceri,
        new Dictionary<SumaComparata, decimal> { [SumaComparata.Impozit] = 10, [SumaComparata.DePlata] = -10 });

    [Theory]
    [InlineData(-10, true)]
    [InlineData(-11, true)]   // rotunjirea
    [InlineData(10, false)]   // semnul opus greșelii vechi
    [InlineData(-30, false)]  // mai mult decât face greșeala
    [InlineData(-5, false)]   // mai puțin: altă cauză ascunsă sub explicație
    public void Diferenta_se_explica_doar_cu_semnul_si_marimea_greselii(decimal diferenta, bool explicata) =>
        Assert.Equal(explicata, DiferenteProgramVechi.Acopera([Deduceri], SumaComparata.DePlata, diferenta).Count > 0);

    [Fact]
    public void O_suma_pe_care_greseala_nu_o_schimba_nu_e_explicata() =>
        Assert.Empty(DiferenteProgramVechi.Acopera([Deduceri], SumaComparata.VenitBrut, -10));

    [Fact]
    public void Doua_greseli_la_acelasi_angajat_se_aduna()
    {
        var sindicat = new ExplicatieDiferenta(DiferenteProgramVechi.TextSindicat,
            new Dictionary<SumaComparata, decimal> { [SumaComparata.Retineri] = 4, [SumaComparata.DePlata] = -4 }, 0);
        Assert.Equal(2, DiferenteProgramVechi.Acopera([Deduceri, sindicat], SumaComparata.DePlata, -14).Count);
        Assert.Empty(DiferenteProgramVechi.Acopera([Deduceri, sindicat], SumaComparata.DePlata, -4 + 10));
    }
}
