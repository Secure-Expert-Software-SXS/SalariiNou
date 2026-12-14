using System.Text.Json;
using Salarii.Domeniu;

namespace Salarii.Servicii;

/// <summary>
/// Rezultatul păstrat al unei luni care nu vine din calculul acestui program: lunile aduse din programul vechi (istoric.dbf,
/// cu sumele sub numele vechi ale câmpurilor, în <c>Sume</c>) sau dintr-un fișier Excel. Au doar coloanele principale și
/// câteva sume, nu rezultatul complet al motorului, deci statul de plată și fluturașul le citesc altfel (auditul, D11).
/// </summary>
internal static class RezultatPastrat
{
    /// <summary>Numele din rezultatul motorului → câmpul din istoricul programului vechi (verificate de testele golden).</summary>
    private static readonly Dictionary<string, string> CampuriVechi = new(StringComparer.Ordinal)
    {
        ["SalariuTarifar"] = "SALTARIFAR",
        ["SporVechime"] = "SPORVEC",
        ["ProcentVechime"] = "SPVPROC",
        ["Spor2"] = "SPOR2",
        ["SporCFP"] = "SPORCFP",
        ["SporSuplimentar"] = "SP_15_VAL",
        ["SumaOreSuplimentare"] = "SUMORESUP",
        ["SumaNoapte"] = "SUMANOAPTE",
        ["ValoareOreDuble"] = "VALDUBLE",
        ["Garzi"] = "GARZI",
        ["IndemnizatieCO"] = "INDCO",
        ["ValoareEvenimente"] = "VAL_CE",
        ["ValoareZileLibereCopii"] = "VAL_COZLCS",
        ["CMUnitate"] = "CMSOC",
        ["CMAsigurari"] = "CMASIG",
        ["CMAccident"] = "CMACC",
        ["Prime"] = "PRIME",
        ["Premii"] = "PREMII",
        ["Diferente"] = "DIFERENTE",
        ["Oug63Garzi"] = "INDGD_O63",
        ["Oug63Asistenti"] = "INDAS_O63",
        ["Oug63ZileRepaus"] = "INDZL_O63",
    };

    /// <summary>Rezultatul vine din altă parte decât motorul (are câmpul <c>Sursa</c>).</summary>
    public static bool DinAltaSursa(JsonElement radacina) =>
        radacina.ValueKind == JsonValueKind.Object && radacina.TryGetProperty("Sursa", out _);

    public static bool DinAltaSursa(RezultatLunaContract r)
    {
        using var json = JsonDocument.Parse(r.RezultatComplet);
        return DinAltaSursa(json.RootElement);
    }

    /// <summary>O sumă a motorului (după numele ei) dintr-un rezultat din altă sursă; 0 dacă lipsește.</summary>
    public static decimal Suma(JsonElement radacina, string nume) =>
        CampuriVechi.TryGetValue(nume, out var camp) && radacina.TryGetProperty("Sume", out var sume)
            && sume.ValueKind == JsonValueKind.Object && sume.TryGetProperty(camp, out var v) && v.ValueKind == JsonValueKind.Number
            ? v.GetDecimal() : 0;

    /// <summary>
    /// Totalul de plată. Istoricul vechi nu îl are; e cardul plus restul de plată (în copia de date, la 99% din rânduri exact
    /// netul minus impozitul și reținerile; restul au sume adăugate la plată).
    /// </summary>
    public static decimal DePlata(RezultatLunaContract r) => r.DePlata != 0 ? r.DePlata : r.SumaCard + r.RestPlata;
}
