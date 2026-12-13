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
        // Datele unității (Date_Soc.dbf), ca în exportul D112 vechi: adresa, telefonul, faxul și e-mailul sediului,
        // cu cele ale unității când lipsesc; adresa fiscală doar dacă diferă de a sediului.
        var soc = d.DateSoc.FirstOrDefault();
        string prima(params string?[] v) => v.Select(x => x?.Trim() ?? "").FirstOrDefault(x => x.Length > 0) ?? "";
        string adresaSediu = prima(soc?.ADR_SEDIUS, soc?.ADRESA_SOC);
        string adresaFiscala = prima(soc?.ADRESA_SOC);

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
            [CodCaen] = prima(soc?.COD_CAEN),
            [CasaSanatateSpital] = prima(soc?.CASAASIG).ToUpperInvariant(),
            [RegistrulComertului] = prima(soc?.RJ),
            [AdresaSediu] = adresaSediu,
            [AdresaFiscala] = adresaFiscala == adresaSediu ? "" : adresaFiscala,
            [Telefon] = prima(soc?.TEL_SEDS, soc?.TELEFON),
            [Fax] = prima(soc?.FAX_SEDS, soc?.FAX),
            [Email] = prima(soc?.EMAIL_SEDS, soc?.EMAIL),
            [DeclarantNume] = prima(soc?.SNUME),
            [DeclarantPrenume] = prima(soc?.SPRENUME),
            [DeclarantFunctie] = prima(soc?.SFUNCTIE),
        };
        string[] functii = [prima(soc?.FUNC_SEMNA), prima(soc?.FUNC_SEMN2), prima(soc?.FUNC_SEMN3), prima(soc?.FUNC_SEMN4)];
        string[] nume = [prima(soc?.NUME_SEMNA), prima(soc?.NUME_SEMN2), prima(soc?.NUME_SEMN3), prima(soc?.NUME_SEMN4)];
        for (int i = 0; i < SemnaturiStat.Count; i++)
        {
            valori[SemnaturiStat[i].Functie] = functii[i];
            valori[SemnaturiStat[i].Nume] = nume[i];
        }
        // Textele pentru transparența veniturilor erau scrise în codul programului vechi: se iau cele implicite (aceleași).
        foreach (var cod in Transparenta)
        {
            valori[cod] = Definitie(cod).ValoareImplicita;
        }
        // O valoare veche pe care noul program n-o primește (ex. un cod CAEN greșit) se lasă goală, de completat în setări.
        foreach (var cod in valori.Keys.ToList().Where(c => Verifica(c, valori[c]) is not null && Definitie(c).NumarVechi is null))
        {
            valori[cod] = "";
        }
        var lipsa = Toate.Select(x => x.Cod).Except(valori.Keys).ToList();
        if (lipsa.Count > 0)
        {
            throw new InvalidOperationException($"Setări fără traducere din programul vechi: {string.Join(", ", lipsa)}.");
        }
        return valori.Select(kv => new Setare { Cod = kv.Key, ValabilDeLa = luna, Valoare = kv.Value }).ToList();
    }
}
