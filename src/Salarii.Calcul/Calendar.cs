namespace Salarii.Calcul;

/// <summary>Spune dacă o zi e lucrătoare (în programul vechi: tabelul zile.dbf, funcția zilucratoare1).</summary>
public interface ICalendarLucru
{
    bool EsteZiLucratoare(DateOnly zi);
}

/// <summary>O perioadă închisă [DeLa, PanaLa], ambele zile incluse.</summary>
public readonly record struct Perioada(DateOnly DeLa, DateOnly PanaLa)
{
    public bool Contine(DateOnly zi) => zi >= DeLa && zi <= PanaLa;

    public IEnumerable<DateOnly> Zile()
    {
        for (var z = DeLa; z <= PanaLa; z = z.AddDays(1))
        {
            yield return z;
        }
    }

    public int ZileLucratoare(ICalendarLucru calendar) => Zile().Count(calendar.EsteZiLucratoare);

    /// <summary>Luna care începe la <paramref name="primaZi"/>.</summary>
    public static Perioada Luna(DateOnly primaZi)
    {
        var inceput = new DateOnly(primaZi.Year, primaZi.Month, 1);
        return new Perioada(inceput, inceput.AddMonths(1).AddDays(-1));
    }
}

public static class DataExtensii
{
    public static DateOnly Max(DateOnly a, DateOnly b) => a > b ? a : b;
    public static DateOnly Min(DateOnly a, DateOnly b) => a < b ? a : b;
}
