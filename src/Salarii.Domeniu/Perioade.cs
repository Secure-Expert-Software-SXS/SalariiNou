using System.Globalization;
using System.Text.RegularExpressions;

namespace Salarii.Domeniu;

/// <summary>Un rând cu perioadă de valabilitate (gol la sfârșit = fără sfârșit).</summary>
public interface IPerioada
{
    DateOnly ValabilDeLa { get; set; }
    DateOnly? ValabilPanaLa { get; set; }
}

/// <summary>Ce se schimbă dintr-o lună: rândurile valabile înainte și cele valabile după (pentru același lucru).</summary>
public sealed record SchimbarePerioada<T>(DateOnly DinLuna, List<T> Inainte, List<T> Dupa);

/// <summary>
/// Regulile comune pentru valorile cu perioadă (parametrii legali, grila de impozit, procentele concediului medical):
/// o valoare nouă dintr-o lună, ce ar schimba o altă listă de valori și înlocuirea din prima lună deschisă.
/// </summary>
public static partial class Perioade
{
    /// <summary>Un număr ca text pentru comparare, fără zerourile de la sfârșit (4050.0000 din bază = 4050 din șablon).</summary>
    public static string Cheie(decimal n) => n.ToString("0.############", CultureInfo.InvariantCulture);

    public static bool ValabilLa(this IPerioada p, DateOnly zi) => p.ValabilDeLa <= zi && (p.ValabilPanaLa is null || p.ValabilPanaLa >= zi);

    /// <summary>
    /// O valoare nouă a unui parametru, din luna <paramref name="deLa"/>: perioada în vigoare atunci se încheie cu o zi
    /// înainte, iar valoarea nouă ține cât ținea ea (o schimbare deja programată mai târziu rămâne). Dacă perioada începea
    /// chiar din luna aleasă, i se schimbă valoarea; dacă revine la valoarea de dinainte, dispare. Rândurile existente se
    /// modifică pe loc; întoarce ce trebuie adăugat și ce trebuie scos.
    /// </summary>
    /// <param name="randuri">Toate rândurile parametrului.</param>
    /// <param name="marcheaza">Rândul nou sau schimbat e marcat ca adăugat de mână (<see cref="ParametruLegal.AdaugatDeSpital"/>).</param>
    public static (List<ParametruLegal> Noi, List<ParametruLegal> Scoase) AdaugaValoare(IReadOnlyCollection<ParametruLegal> randuri, string cod,
        DateOnly deLa, decimal valoare, bool marcheaza)
    {
        var ordonate = randuri.OrderBy(p => p.ValabilDeLa).ToList();
        var curent = ordonate.LastOrDefault(p => p.ValabilLa(deLa));
        if (curent is not null && curent.Valoare == valoare)
        {
            return ([], []);
        }
        if (curent is not null && curent.ValabilDeLa == deLa)
        {
            var dinainte = ordonate.LastOrDefault(p => p.ValabilPanaLa == deLa.AddDays(-1));
            if (dinainte is not null && dinainte.Valoare == valoare)
            {
                dinainte.ValabilPanaLa = curent.ValabilPanaLa;
                return ([], [curent]);
            }
            curent.Valoare = valoare;
            curent.AdaugatDeSpital = marcheaza;
            return ([], []);
        }
        DateOnly? panaLa = curent is not null
            ? curent.ValabilPanaLa
            : ordonate.FirstOrDefault(p => p.ValabilDeLa > deLa)?.ValabilDeLa.AddDays(-1);
        if (curent is not null)
        {
            curent.ValabilPanaLa = deLa.AddDays(-1);
        }
        return ([new ParametruLegal { Cod = cod, ValabilDeLa = deLa, ValabilPanaLa = panaLa, Valoare = valoare, AdaugatDeSpital = marcheaza }], []);
    }

    /// <summary>
    /// Unde diferă două liste de valori cu perioadă, din luna <paramref name="dinLuna"/> încolo: la fiecare dată unde se
    /// schimbă ceva, rândurile valabile în prima listă față de cele din a doua (comparate după <paramref name="cheie"/>).
    /// Se întoarce doar când perechea se schimbă față de data dinainte.
    /// </summary>
    public static List<SchimbarePerioada<T>> Diferente<T>(IReadOnlyCollection<T> inainte, IReadOnlyCollection<T> dupa, DateOnly dinLuna,
        Func<T, string> cheie) where T : IPerioada
    {
        var date = new SortedSet<DateOnly> { dinLuna };
        foreach (var p in inainte.Concat(dupa))
        {
            if (p.ValabilDeLa > dinLuna)
            {
                date.Add(p.ValabilDeLa);
            }
            if (p.ValabilPanaLa is { } sf && sf >= dinLuna && sf < DateOnly.MaxValue)
            {
                date.Add(sf.AddDays(1));
            }
        }
        var rezultat = new List<SchimbarePerioada<T>>();
        string? ultima = null;
        foreach (var zi in date)
        {
            var a = inainte.Where(p => p.ValabilLa(zi)).OrderBy(cheie, StringComparer.Ordinal).ToList();
            var b = dupa.Where(p => p.ValabilLa(zi)).OrderBy(cheie, StringComparer.Ordinal).ToList();
            string ka = string.Join("|", a.Select(cheie)), kb = string.Join("|", b.Select(cheie));
            string pereche = ka + "#" + kb;
            if (ka != kb && pereche != ultima)
            {
                rezultat.Add(new SchimbarePerioada<T>(zi, a, b));
            }
            ultima = ka != kb ? pereche : null;
        }
        return rezultat;
    }

    /// <summary>
    /// Pune rândurile <paramref name="noi"/> în locul celor <paramref name="existente"/> din luna <paramref name="dinLuna"/>
    /// încolo; înainte de ea nu se schimbă nimic (lunile închise). Rândurile care trec peste <paramref name="dinLuna"/> se
    /// încheie cu o zi înainte; un rând care se încheie atunci se prelungește dacă același rând (după <paramref name="cheie"/>)
    /// continuă. Rândurile
    /// existente se modifică pe loc; întoarce ce trebuie adăugat și ce trebuie scos.
    /// </summary>
    public static (List<T> Noi, List<T> Scoase) Inlocuieste<T>(IReadOnlyCollection<T> existente, IReadOnlyCollection<T> noi, DateOnly dinLuna,
        Func<T, string> cheie, Func<T, T> copie) where T : IPerioada
    {
        var scoase = existente.Where(p => p.ValabilDeLa >= dinLuna).ToList();
        foreach (var p in existente.Where(p => p.ValabilDeLa < dinLuna && (p.ValabilPanaLa is null || p.ValabilPanaLa >= dinLuna)))
        {
            p.ValabilPanaLa = dinLuna.AddDays(-1);
        }
        // Rândurile care se încheie chiar înainte de luna deschisă pot continua, dacă valoarea nouă e aceeași.
        var taiate = existente.Where(p => p.ValabilDeLa < dinLuna && p.ValabilPanaLa == dinLuna.AddDays(-1)).ToList();
        var adaugate = new List<T>();
        foreach (var n in noi.Where(p => p.ValabilPanaLa is null || p.ValabilPanaLa >= dinLuna).OrderBy(p => p.ValabilDeLa))
        {
            var deLa = n.ValabilDeLa < dinLuna ? dinLuna : n.ValabilDeLa;
            var continuat = deLa == dinLuna ? taiate.FirstOrDefault(t => cheie(t) == cheie(n)) : default;
            if (continuat is not null)
            {
                continuat.ValabilPanaLa = n.ValabilPanaLa;
                taiate.Remove(continuat);
                continue;
            }
            var c = copie(n);
            c.ValabilDeLa = deLa;
            c.ValabilPanaLa = n.ValabilPanaLa;
            adaugate.Add(c);
        }
        return (adaugate, scoase);
    }
}

/// <summary>Citirea și verificarea valorii unui parametru legal scrise de utilizator.</summary>
public static partial class ValoriParametri
{
    public static DefinitieParametru? Definitie(string cod) =>
        DefinitiiParametri.Grupe.SelectMany(g => g.Parametri).FirstOrDefault(p => p.Cod == cod);

    /// <summary>„4.325”, „4325”, „2,25”, „2.25” → număr; „4.325” cu exact trei cifre după punct înseamnă mii.</summary>
    public static decimal? CitesteNumar(string? text)
    {
        string t = (text ?? "").Trim().Replace(" ", "");
        if (t.Length == 0)
        {
            return null;
        }
        if (Mii().IsMatch(t))
        {
            t = t.Replace(".", "");
        }
        t = t.Replace(',', '.');
        return decimal.TryParse(t, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var n) ? n : null;
    }

    /// <summary>Greșeala valorii pentru unitatea parametrului (gol = valoarea e bună).</summary>
    public static string? Verifica(DefinitieParametru d, decimal n)
    {
        bool intreg = n == decimal.Truncate(n);
        return d.Unitate switch
        {
            DefinitiiParametri.DaNu when n is not (0 or 1) => "Alegeți Da sau Nu.",
            "lei" when n < 0 || n > 1_000_000 => "Scrieți o sumă între 0 și 1.000.000 de lei.",
            "lei" when decimal.Round(n, 2) != n => "Scrieți suma cu cel mult două zecimale.",
            "ore" when n <= 0 || n > 24 => "Scrieți un număr de ore între 1 și 24.",
            "ani" when !intreg || n < 0 || n > 100 => "Scrieți numărul de ani, fără zecimale.",
            "%" or "% din salariul minim" or "% din numărul mediu de angajați" or "puncte procentuale" when n < 0 || n > 100 =>
                "Scrieți un procent între 0 și 100.",
            "angajați" when !intreg || n < 0 || n > 100_000 => "Scrieți numărul de angajați, fără zecimale.",
            _ when decimal.Round(n, 4) != n => "Scrieți numărul cu cel mult patru zecimale.",
            _ => null,
        };
    }

    /// <summary>Valoarea, scrisă ca pe ecran: „4.325 lei”, „25%”, „20% din salariul minim”, „Da”.</summary>
    public static string Text(DefinitieParametru d, decimal n) => d.Unitate switch
    {
        DefinitiiParametri.DaNu => n == 1 ? "Da" : "Nu",
        var u when u.StartsWith('%') => $"{n.ToString("#,##0.####", Ro)}{u}",
        var u => $"{n.ToString("#,##0.####", Ro)} {u}",
    };

    public static readonly CultureInfo Ro = CultureInfo.GetCultureInfo("ro-RO");

    [GeneratedRegex(@"^\d{1,3}(\.\d{3})+(,\d+)?$")]
    private static partial Regex Mii();
}
