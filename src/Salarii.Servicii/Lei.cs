namespace Salarii.Servicii;

/// <summary>
/// Sumele care intră în venitul brut (salariul tarifar, sporurile în sumă fixă, primele, sumele suplimentare la gărzi) se scriu
/// în lei întregi, ca în programul vechi (câmpuri fără zecimale) și ca în D112, unde ANAF primește bazele și venitul brut doar
/// în lei întregi. O sumă cu bani ar ajunge în statul de plată, dar D112 n-ar mai putea fi depusă.
/// </summary>
internal static class Lei
{
    public const string MesajIntregi = "Scrieți suma în lei întregi, fără bani (așa se declară în D112).";

    public static bool SuntIntregi(decimal suma) => decimal.Truncate(suma) == suma;
}
