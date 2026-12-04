namespace Salarii.Calcul;

/// <summary>
/// Datele unui angajat nu permit calculul (ex. concediu fără dată de început, concedii suprapuse).
/// Programul vechi afișa un mesaj „CORECTAȚI !!!” și oprea calculul angajatului.
/// </summary>
public sealed class DateInvalideException(long marca, string mesaj)
    : Exception($"Marca {marca}: {mesaj}")
{
    public long Marca { get; } = marca;
}
