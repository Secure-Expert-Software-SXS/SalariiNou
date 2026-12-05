using Salarii.Calcul;

namespace Salarii.Teste.Golden;

/// <summary>
/// Vechimea după închiderea lunii august 2026, calculată din fișa lui august (ISTORIC), concedii și gărzi, comparată
/// cu vechimea din fișa lui septembrie (FISPERS), scrisă de programul vechi la trecerea în septembrie.
/// Raportul arată doar numărări.
/// </summary>
public class VechimeGoldenTeste(ITestOutputHelper iesire)
{
    [Fact]
    public void Vechimea_dupa_inchiderea_lui_august_e_cea_din_septembrie()
    {
        var (d, _) = Golden.DateSauSari();
        var august = new DateOnly(2026, 8, 1);
        var faraVechime = d.Concedii.Where(c => !c.SCADE_VECH).Select(c => c.ID).ToHashSet();
        var concedii = d.Concang.Where(c => faraVechime.Contains(c.ID)).ToLookup(c => c.MARCA, c => (c.DE_LA, c.PANA_LA));
        var garzi = d.GarziAng.Where(g => g.DATA is { } z && z.Year == 2026 && z.Month == 8 && g.NR_ORE > 0)
            .GroupBy(g => g.MARCA).ToDictionary(g => g.Key, g => g.Sum(x => x.NR_ORE));
        var septembrie = d.Fispers.GroupBy(f => f.MARCA).ToDictionary(g => g.Key, g => g.First());

        int total = 0, diferente = 0, cuGarzi = 0, cuConcedii = 0, corectate = 0;
        foreach (var i in d.Istoric.Where(i => i.LUNA.Trim() == "202608"))
        {
            if (!septembrie.TryGetValue(i.MARCA, out var f))
            {
                continue;
            }
            if (f.VECH_ANI * 12 + f.VECH_LUNI < i.VECH_ANI * 12 + i.VECH_LUNI)
            {
                // Vechimea a scăzut: a fost corectată de mână în fișă, nu e rezultatul închiderii lunii.
                corectate++;
                continue;
            }
            int zileFara = VechimeLunara.ZileInConcedii(concedii[i.MARCA], august);
            cuConcedii += zileFara > 0 ? 1 : 0;
            var asteptat = ((int)f.VECH_ANI, (int)f.VECH_LUNI, (int)f.VECH_ZILE, (decimal)f.VECH_ORE);
            VechimeMunca Dupa(decimal oreInainte, decimal oreGarda) => VechimeLunara.DupaLuna(
                new VechimeMunca((int)i.VECH_ANI, (int)i.VECH_LUNI, (int)i.VECH_ZILE, oreInainte), august,
                i.DATACONTRA, i.DATAINCETA, zileFara, oreGarda, i.OREREGLUC);
            total++;
            if (garzi.TryGetValue(i.MARCA, out var ore))
            {
                // Istoricul nu păstrează orele rămase de la luna anterioară (mai puține decât o zi): se caută orele
                // dinainte care, cu gărzile lui august, dau exact orele și zilele din septembrie.
                cuGarzi++;
                decimal oreZi = i.OREREGLUC == 0 ? 1 : i.OREREGLUC;
                bool gasit = Enumerable.Range(0, 32).Select(k => f.VECH_ORE + k * oreZi - ore)
                    .Where(p => p >= 0 && p < oreZi)
                    .Any(p => Dupa(p, ore) is var v && (v.Ani, v.Luni, v.Zile, v.Ore) == asteptat);
                diferente += gasit ? 0 : 1;
                continue;
            }
            var dupa = Dupa(0, 0);
            diferente += (dupa.Ani, dupa.Luni, dupa.Zile) == (asteptat.Item1, asteptat.Item2, asteptat.Item3) ? 0 : 1;
        }
        iesire.WriteLine($"{total} fișe comparate ({cuConcedii} cu zile care nu intră în vechime, {cuGarzi} cu gărzi), {diferente} diferențe; {corectate} corectate de mână, necomparate");
        Assert.True(total > 0);
        Assert.Equal(0, diferente);
    }
}
