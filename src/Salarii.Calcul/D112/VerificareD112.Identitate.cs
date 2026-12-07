using Salarii.Domeniu;

namespace Salarii.Calcul.D112;

public static partial class VerificareD112
{
    /// <summary>Tipul problemelor cu datele de identificare ale spitalului (CUI, CAEN, declarantul) în ecranul D112.</summary>
    public const string TipIdentitate = "Datele spitalului pentru D112";

    private const string UndeSetari = "completați-l în Setări, la „Datele spitalului pentru declarații”";

    /// <summary>
    /// Codul de identificare fiscală (CUI): 2–10 cifre, ultima fiind cifra de control. Cheia de control e 753217532:
    /// cifrele fără cea de control, aliniate la dreapta, se înmulțesc cu cheia; suma × 10, restul împărțirii la 11
    /// (10 devine 0) trebuie să fie cifra de control.
    /// </summary>
    public static bool EsteCuiValid(string? cui)
    {
        if (cui is null || cui.Length is < 2 or > 10 || cui[0] == '0' || !cui.All(char.IsAsciiDigit))
        {
            return false;
        }
        const string cheie = "753217532";
        string corp = cui[..^1].PadLeft(9, '0');
        int suma = 0;
        for (int i = 0; i < 9; i++)
        {
            suma += (corp[i] - '0') * (cheie[i] - '0');
        }
        int control = suma * 10 % 11 % 10;
        return control == cui[^1] - '0';
    }

    /// <summary>CUI-ul fără „RO” în față și fără spații (în D112 se trece doar cu cifre).</summary>
    public static string CuiFaraRo(string cui)
    {
        string c = string.Concat(cui.Where(ch => !char.IsWhiteSpace(ch)));
        return c.StartsWith("RO", StringComparison.OrdinalIgnoreCase) ? c[2..] : c;
    }

    /// <summary>
    /// Datele din antet și din identificarea spitalului, cu mesaje pentru contabil (câmpul D112 în paranteză). Cele cerute de
    /// schemă: CUI-ul, denumirea, codul CAEN, casa de sănătate și declarantul (nume, prenume, funcție).
    /// </summary>
    public static IEnumerable<string> VerificaIdentitate(DeclaratieD112 d)
    {
        var i = d.Identitate;
        if (string.IsNullOrWhiteSpace(i.Cif))
        {
            yield return "CUI-ul spitalului lipsește (cif). Cereți administratorului programului să-l treacă la datele spitalului.";
        }
        else if (!EsteCuiValid(i.Cif))
        {
            yield return $"CUI-ul spitalului „{i.Cif}” nu e corect: cifra de control nu se potrivește (cif). Cereți administratorului "
                + "programului să-l corecteze.";
        }
        if (string.IsNullOrWhiteSpace(i.Den))
        {
            yield return "Denumirea spitalului lipsește (den).";
        }
        if (string.IsNullOrWhiteSpace(i.Caen))
        {
            yield return $"Codul CAEN lipsește (caen); {UndeSetari}.";
        }
        else if (!NomenclatoareAnaf.CoduriCaen.Contains(i.Caen))
        {
            yield return $"Codul CAEN „{i.Caen}” nu e în lista ANAF (caen); {UndeSetari}.";
        }
        if (!NomenclatoareAnaf.EsteCasaSanatate(i.CasaAng))
        {
            yield return "Casa de sănătate a spitalului lipsește (casaAng); completați-o în Setări, la „Datele spitalului pentru declarații”.";
        }
        if (string.IsNullOrWhiteSpace(d.NumeDeclar))
        {
            yield return $"Numele celui care semnează declarația lipsește (nume_declar); {UndeSetari}.";
        }
        if (string.IsNullOrWhiteSpace(d.PrenumeDeclar))
        {
            yield return $"Prenumele celui care semnează declarația lipsește (prenume_declar); {UndeSetari}.";
        }
        if (string.IsNullOrWhiteSpace(d.FunctieDeclar))
        {
            yield return "Funcția celui care semnează declarația lipsește (functie_declar); completați-o în Setări, la „Datele spitalului "
                + "pentru declarații”.";
        }
    }

    /// <summary>
    /// Problemele datelor spitalului într-o declarație gata de scris: verificările de mai sus și ce mai găsește schema ANAF în
    /// antet și în identificarea spitalului (un câmp semnalat deja nu se mai spune o dată). Cifrele lunii se verifică separat
    /// (<see cref="ProblemeLuna"/>).
    /// </summary>
    public static IReadOnlyList<string> ProblemeIdentitate(DeclaratieD112 d)
    {
        var probleme = VerificaIdentitate(d).ToList();
        var schema = FisierD112.VerificaSchema(FisierD112.Scrie(d), d.Asigurati)
            .Where(x => !x.AbatereSchema && x.Element is "declaratieUnica" or "angajator")
            .Where(x => x.Camp == "" || !probleme.Any(m => m.Contains($"({x.Camp})", StringComparison.Ordinal)))
            .Select(x => FaraPrefix(x.ToString()));
        probleme.AddRange(schema);
        return probleme;
    }
}
