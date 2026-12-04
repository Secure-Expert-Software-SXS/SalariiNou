namespace Salarii.Domeniu;

/// <summary>
/// Verificarea unui cod numeric personal: 13 cifre, prima cifră (sexul și secolul), data nașterii și cifra de control.
/// </summary>
public static class Cnp
{
    private static readonly int[] Ponderi = [2, 7, 9, 1, 4, 6, 3, 5, 8, 2, 7, 9];

    /// <summary>Doar cifrele (spațiile sau liniuțele scrise din greșeală se ignoră).</summary>
    public static string Normalizeaza(string? cnp) => new((cnp ?? "").Where(char.IsAsciiDigit).ToArray());

    /// <summary>Mesajul de eroare pentru un CNP greșit sau null dacă e corect.</summary>
    public static string? Verifica(string? text)
    {
        var cnp = Normalizeaza(text);
        if (cnp.Length != 13 || (text ?? "").Any(c => char.IsLetter(c)))
        {
            return "CNP-ul trebuie să aibă exact 13 cifre.";
        }
        if (cnp[0] == '0')
        {
            return "CNP-ul nu poate începe cu 0.";
        }
        if (cnp[0] != '9' && DataNasterii(cnp) is null)
        {
            return "Data nașterii din CNP (cifrele 2–7) nu e o dată reală.";
        }
        int suma = 0;
        for (int i = 0; i < 12; i++)
        {
            suma += (cnp[i] - '0') * Ponderi[i];
        }
        int control = suma % 11 == 10 ? 1 : suma % 11;
        return control == cnp[12] - '0' ? null : "CNP-ul nu e corect (cifra de control nu se potrivește). Verificați cifrele.";
    }

    /// <summary>„M” sau „F” după prima cifră (gol la cetățenii străini cu cifra 9).</summary>
    public static string Sex(string cnp) => Normalizeaza(cnp) is { Length: 13 } c && c[0] != '9'
        ? ((c[0] - '0') % 2 == 1 ? "M" : "F")
        : "";

    public static DateOnly? DataNasterii(string cnp)
    {
        var c = Normalizeaza(cnp);
        if (c.Length != 13)
        {
            return null;
        }
        int secol = c[0] switch
        {
            '1' or '2' => 1900,
            '3' or '4' => 1800,
            '5' or '6' => 2000,
            // Rezidenți străini (7, 8): secolul nu e în cod; se ia cel care dă o dată din trecut.
            '7' or '8' => int.Parse(c[1..3]) + 2000 <= DateTime.Today.Year ? 2000 : 1900,
            _ => 0,
        };
        if (secol == 0)
        {
            return null;
        }
        int an = secol + int.Parse(c[1..3]), luna = int.Parse(c[3..5]), zi = int.Parse(c[5..7]);
        return luna is >= 1 and <= 12 && zi >= 1 && zi <= DateTime.DaysInMonth(an, luna) ? new DateOnly(an, luna, zi) : null;
    }
}
