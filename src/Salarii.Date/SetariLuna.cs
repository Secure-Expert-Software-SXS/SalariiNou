using System.Globalization;
using Salarii.Domeniu;

namespace Salarii.Date;

/// <summary>
/// Setările spitalului valabile într-o lună, citite după nume. O setare fără rând valabil are valoarea implicită
/// din <see cref="SetariSpital"/>.
/// </summary>
public sealed class SetariLuna
{
    private readonly Dictionary<string, string> _valori;

    public SetariLuna(IEnumerable<Setare> setari, DateOnly luna)
    {
        var sfarsit = luna.AddMonths(1).AddDays(-1);
        _valori = setari
            .Where(s => s.ValabilDeLa <= sfarsit && (s.ValabilPanaLa is null || s.ValabilPanaLa >= luna))
            .GroupBy(s => s.Cod)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(s => s.ValabilDeLa).First().Valoare.Trim());
    }

    private SetariLuna(Dictionary<string, string> valori) => _valori = valori;

    /// <summary>Valorile de acum (cel mai nou rând al fiecărei setări), indiferent de lună.</summary>
    public static SetariLuna Curente(IEnumerable<Setare> setari) =>
        new(setari.GroupBy(s => s.Cod).ToDictionary(g => g.Key, g => g.OrderByDescending(s => s.ValabilDeLa).First().Valoare.Trim()));

    public string Text(string cod) => _valori.TryGetValue(cod, out var v) ? v : SetariSpital.Definitie(cod).ValoareImplicita;

    public bool DaNu(string cod) => Text(cod) == "1";

    public decimal Numar(string cod) =>
        decimal.TryParse(Text(cod), NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var n) ? n : 0;

    public long Id(string cod) => (long)Numar(cod);

    public DateOnly? Data(string cod) =>
        DateOnly.TryParseExact(Text(cod), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;

    public IReadOnlySet<long> ListaId(string cod) =>
        Text(cod).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(x => long.TryParse(x, out var id) ? id : 0).ToHashSet();
}
