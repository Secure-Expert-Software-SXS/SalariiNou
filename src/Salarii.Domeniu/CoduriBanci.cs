namespace Salarii.Domeniu;

/// <summary>
/// Codurile din IBAN ale băncilor din România (caracterele 5–8 ale IBAN-ului, aceleași cu începutul codului SWIFT/BIC),
/// pentru băncile din nomenclatorul programului vechi. Se folosesc la import și în șablonul unui spital nou; în
/// spital, codul fiecărei bănci se poate schimba din Nomenclatoare → Bănci.
/// </summary>
public static class CoduriBanci
{
    private static readonly (string Contine, string Cod)[] Dupa =
    [
        ("BCR", "RNCB"),
        ("COMERCIALA ROMANA", "RNCB"),
        ("BRD", "BRDE"),
        ("TRANSILVANIA", "BTRL"),
        ("BANCPOST", "BPOS"),
        ("RAIFFEISEN", "RZBR"),
        ("ING ", "INGB"),
        ("FIRSTBANK", "PIRB"),
        ("FIRST BANK", "PIRB"),
        ("UNICREDIT", "BACX"),
        ("BANCA ROMANEASCA", "BRMA"),
        ("CEC ", "CECE"),
        ("CREDIT EUROPE", "FNNB"),
        ("GARANTI", "UGBI"),
        ("ALPHA", "BUCU"),
        ("LIBRA", "BREL"),
        ("OTP", "OTPV"),
        ("TREZOR", "TREZ"),
    ];

    /// <summary>Codul din IBAN al băncii cu acest nume (ex. „BCR” → „RNCB”); gol dacă nu e cunoscută.</summary>
    public static string DupaNume(string nume)
    {
        string n = " " + new string(nume.Normalize(System.Text.NormalizationForm.FormD)
            .Where(c => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark)
            .ToArray()).ToUpperInvariant().Trim() + " ";
        return Dupa.FirstOrDefault(x => n.Contains(x.Contine.StartsWith(' ') || x.Contine.EndsWith(' ') ? " " + x.Contine.Trim() + " " : x.Contine,
            StringComparison.Ordinal)).Cod ?? "";
    }

    /// <summary>Codul băncii dintr-un IBAN românesc (RO + 2 cifre de control + 4 litere); gol pentru un număr de card.</summary>
    public static string DinIban(string iban) =>
        iban.Length >= 8 && iban.StartsWith("RO", StringComparison.Ordinal) ? iban[4..8] : "";
}
