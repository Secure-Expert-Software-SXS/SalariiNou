using System.Globalization;
using Salarii.Calcul;
using Salarii.Date;

namespace Salarii.Teste.Golden;

/// <summary>
/// Baza de calcul, procentul și indemnizația pe zi a certificatelor medicale, comparate cu cele salvate de programul
/// vechi în CONCMANG (certificatele din 2025 încoace din copia pseudonimizată). Raportul arată doar numărări.
/// </summary>
public class ConcediiMedicaleGoldenTeste(ITestOutputHelper iesire)
{
    private static readonly string LunaDeLa = "202501";

    [Fact]
    public void Media_zilnica_si_indemnizatia_pe_zi_identice_cu_programul_vechi()
    {
        var (d, _) = Golden.DateSauSari();
        var randuri = d.Concmang.Where(c => string.CompareOrdinal(c.LUNA, LunaDeLa) >= 0 && c.ZILE_BAZA_ > 0 && c.PROCINDEMN > 0).ToList();
        Assert.NotEmpty(randuri);
        int diferente = randuri.Count(c =>
            IndemnizatieConcediuMedical.PeZi(c.BAZA_CALCU, c.ZILE_BAZA_, c.PROCINDEMN / 100m) != (c.MED_ZI_BC, c.CUANT_INDE));
        iesire.WriteLine($"{randuri.Count} certificate, {diferente} diferențe");
        Assert.Equal(0, diferente);
    }

    [Fact]
    public void Procentul_identic_cu_programul_vechi()
    {
        var (d, _) = Golden.DateSauSari();
        var grile = SablonNational.Incarca().ProcenteConcediuMedical
            .Select(g => new GrilaProcentConcediuMedical(g.ValabilDeLa, g.ValabilPanaLa, g.ZileDeLa, g.ZilePanaLa, g.Procent)).ToList();
        var coduri = d.ConcMed.GroupBy(t => t.ID).ToDictionary(g => g.Key, g => g.First().COD_INDEMN.Trim());
        // Certificatele inițiale (la continuare procentul ține de data certificatului inițial).
        var randuri = d.Concmang.Where(c => string.CompareOrdinal(c.LUNA, LunaDeLa) >= 0 && c.INITIAL && c.PROCINDEMN > 0 && c.DE_LA is not null).ToList();
        Assert.NotEmpty(randuri);
        int diferente = randuri.Count(c =>
        {
            var transe = d.ConfCM.Where(t => t.ID == c.ID).Select(t => new TransaProcentConcediuMedical((int)t.DE_LA, (int)t.PANA_LA, t.PROCENT)).ToList();
            var grila = grile.Where(_ => coduri.GetValueOrDefault(c.ID) == "01").ToList();
            decimal p = IndemnizatieConcediuMedical.Procent(transe, grila, c.DATACERTIF ?? c.DE_LA!.Value, c.ZILE_INI, c.INRZILE);
            return p * 100 != c.PROCINDEMN;
        });
        iesire.WriteLine($"{randuri.Count} certificate inițiale, {diferente} diferențe");
        Assert.Equal(0, diferente);
    }

    [Fact]
    public void Baza_din_istoric_identica_cu_programul_vechi_cand_istoricul_e_complet()
    {
        var (d, _) = Golden.DateSauSari();
        decimal salariuMinim = d.Parlun[0].SALMIN;
        var istoric = d.Istoric.ToLookup(i => i.MARCA, i => new LunaBazaConcediuMedical(
            DateOnly.ParseExact(i.LUNA.Trim() + "01", "yyyyMMdd", CultureInfo.InvariantCulture),
            i.ORELUCRATO, i.ORELUCRATE + i.ORECO + i.ORECM, i.VENITBRUT));
        int total = 0, diferente = 0;
        foreach (var c in d.Concmang.Where(c => string.CompareOrdinal(c.LUNA, LunaDeLa) >= 0 && c.INITIAL && c.ZILE_BAZA_ > 0))
        {
            var luna = DateOnly.ParseExact(c.LUNA.Trim() + "01", "yyyyMMdd", CultureInfo.InvariantCulture);
            var b = IndemnizatieConcediuMedical.Baza(istoric[c.MARCA], luna, 6, salariuMinim);
            if (b.LuniGasite < 6)
            {
                continue; // Istoric incomplet în program: baza a fost scrisă de mână (ex. din adeverința angajatorului anterior).
            }
            total++;
            diferente += b.Baza == c.BAZA_CALCU && b.Zile == c.ZILE_BAZA_ ? 0 : 1;
        }
        iesire.WriteLine($"{total} certificate inițiale cu 6 luni de istoric, {diferente} cu altă bază");
        Assert.True(total > 0);
        // Câteva baze au fost corectate de mână în programul vechi (3 în copia din septembrie 2026).
        Assert.True(diferente <= Math.Max(3, total / 20), $"{diferente} baze diferite din {total}");
    }
}
