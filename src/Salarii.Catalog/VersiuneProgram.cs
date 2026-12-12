namespace Salarii.Catalog;

/// <summary>
/// Versiunea programului instalat: fișierul versiune.txt din pachet, pus de instalare în dosarul programului, lângă
/// dosarele „program” (API-ul) și „consola”. În dezvoltare fișierul lipsește și versiunea e „dezvoltare”.
/// </summary>
public static class VersiuneProgram
{
    public const string Dezvoltare = "dezvoltare";

    public static string Citeste() => Citeste(AppContext.BaseDirectory);

    public static string Citeste(string dosarExecutabil)
    {
        var fisier = Path.Combine(dosarExecutabil, "..", "versiune.txt");
        return File.Exists(fisier) && File.ReadAllText(fisier).Trim() is { Length: > 0 } v ? v : Dezvoltare;
    }
}
