using Salarii.Domeniu;
using static Salarii.Domeniu.SetariSpital;

namespace Salarii.Import;

/// <summary>
/// Traduce setările numerotate ale programului vechi în setările cu nume ale noului program. Interpretarea e cea a
/// conversiei directe (<see cref="ConversieCalcul"/>), verificată de testele golden, deci calculul rămâne identic.
/// </summary>
public static class SetariDinProgramulVechi
{
    public static List<Setare> Traduce(DateLegacy d, DateOnly luna)
    {
        var conversie = new ConversieCalcul(d);
        var s = conversie.Parametri.Setari;
        var fiscal = conversie.Parametri.Fiscal;
        // Formulele sindicatului: textul setării, cu litere mari; fără setare = 0 (FoxPro ~9946).
        string formula(int id) => d.Setare(id) is { } x ? x.VAL_C.Trim().ToUpperInvariant() : "0";

        var valori = new Dictionary<string, string>
        {
            [CumulPeCnp] = Text(conversie.CumulPeCnp),
            [FormulaSindicatMembri] = formula(51),
            [FormulaSindicatNemembri] = formula(52),
            [SindicatSiLaPrima2] = Text(!s.SindicatFaraPrima2),
            [NrSalariiMediiPlafonareCas] = Text(fiscal.NrSalariiMediiPlafonareCas),
            [NrSalariiMediiPlafonareCass] = Text(fiscal.NrSalariiMediiPlafonareCass),
            [SporNoapteSiLaCO] = Text(s.SporNoapteSiLaCO),
            [OreSuplimentareLaSalariuBaza] = Text(s.OreSuplimentareLaSalariuBaza),
            [BazaOreDuble] = s.BazaOreDuble?.NumeCamp ?? "",
            [BazaOreNoapte] = s.BazaOreNoapte?.NumeCamp ?? "",
            [BazaOreSuplimentare] = s.BazaOreSuplimentare?.NumeCamp ?? "",
            [ProcentOreDuble] = Text(s.ProcentOreDuble),
            [TipSporCovidZile] = Text(s.TipSporCovidZile),
            [TipSporCovidGarzi] = Text(s.TipSporCovidGarzi),
            [PlafonareDoctoratDeLa] = Text(s.PlafonareDoctorat?.DeLa),
            [PlafonareDoctoratPanaLa] = Text(s.PlafonareDoctorat?.PanaLa),
            [PlafonareDoctoratValoare] = Text(s.PlafonareDoctorat?.Valoare ?? 0),
            [NeplataZi1DeLa] = Text(s.NeplataZi1DeLa),
            [NeplataZi1PanaLa] = Text(s.NeplataZi1PanaLa),
            [GarziNeplatite] = Text(s.GarziNeplatite),
            [GarziNeplatiteSuntOrePenalizare] = Text(s.GarziNeplatiteSuntOrePenalizare),
            [NormaHranaLunara] = Text(s.NormaHranaLunara),
            [NormaHranaInVenitBrut] = Text(s.NormaHranaInVenitBrut),
            [NormaHranaInBazaCam] = Text(s.NormaHranaInBazaCam),
            [NormaHranaInContributii] = Text(s.NormaHranaInContributii),
            [PlafonAnulareNormaHrana] = Text(s.PlafonAnulareNormaHrana),
            [Oug63OreLinieGarda] = Text(s.Oug63OreLinieGarda),
            [Oug63AsistentiProportional] = Text(s.Oug63AsistentiProportional),
            [Oug63GarziDoarPersonalUnitate] = Text(s.Oug63GarziDoarPersonalUnitate),
            [Oug63ZileCOSuntLucrate] = Text(s.Oug63ZileCOSuntLucrate),
            [Prima2InBazaSomaj] = Text(s.Prima2InBazaSomaj),
            [CassPeTichete] = Text(s.CassPeTichete),
            [ValoareTichet] = Text(s.ValoareTichet),
            [SmsrDeductibil] = Text(s.SmsrDeductibil),
            [TipRetinereSmsr] = Text(s.IdRetinereSmsr),
            [SmsrAnuleazaSindicat] = Text(s.SmsrAnuleazaSindicat),
            [FsmaprDeductibil] = Text(s.FsmaprDeductibil),
            [TipRetinereFsmapr] = Text(s.IdRetinereFsmapr),
            [FsmaprAnuleazaSindicat] = Text(s.FsmaprAnuleazaSindicat),
            [TipRetinereAvans] = Text(s.IdRetinereAvans),
            [SumaCardEgalaCuDePlata] = Text(s.SumaCardEgalaCuDePlata),
            [AvertizareGradatieEronata] = Text(s.AvertizareGradatieEronata),
            [ValoareBursaRezident] = Text(s.ValoareBursaRezident),
            [PlafonBursaRezident] = Text(s.PlafonBursaRezident),
        };
        var lipsa = Toate.Select(x => x.Cod).Except(valori.Keys).ToList();
        if (lipsa.Count > 0)
        {
            throw new InvalidOperationException($"Setări fără traducere din programul vechi: {string.Join(", ", lipsa)}.");
        }
        return valori.Select(kv => new Setare { Cod = kv.Key, ValabilDeLa = luna, Valoare = kv.Value }).ToList();
    }
}
