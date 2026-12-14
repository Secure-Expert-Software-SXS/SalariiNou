using System.Globalization;

namespace Salarii.Calcul;

/// <summary>
/// O formulă aritmetică simplă, salvată ca text în setări sau nomenclatoare (ex. cotizația de sindicat
/// „VenitBrut1 * 0.8 / 100”). În programul vechi astfel de texte erau rulate ca cod FoxPro (macro <c>&amp;</c>);
/// aici se acceptă doar numere, nume de câmpuri, + − * / și paranteze, deci textul nu poate face nimic altceva.
/// </summary>
public sealed class FormulaSimpla
{
    /// <summary>
    /// Cea mai lungă formulă acceptată. Formulele adevărate au câteva zeci de caractere; limita (ca și cea de adâncime)
    /// oprește o formulă „bombă” (de exemplu 200.000 de paranteze) să oprească programul pentru toate spitalele (auditul, S1).
    /// </summary>
    public const int LungimeMaxima = 300;

    /// <summary>Câte paranteze (sau semne „−” la rând) pot fi una în alta.</summary>
    public const int AdancimeMaxima = 20;

    private readonly string _text;
    private Func<string, decimal>? _valoareCamp;
    private int _pozitie;
    private int _adancime;

    private FormulaSimpla(string text) => _text = text;

    /// <summary>Calculează formula; <paramref name="valoareCamp"/> primește numele câmpului cu litere mari.</summary>
    public static decimal Evalueaza(string text, Func<string, decimal> valoareCamp)
    {
        var f = new FormulaSimpla(text.Trim()) { _valoareCamp = valoareCamp };
        if (f._text.Length == 0)
        {
            return 0;
        }
        if (f._text.Length > LungimeMaxima)
        {
            throw f.Eroare($"are {f._text.Length} de caractere, iar o formulă poate avea cel mult {LungimeMaxima}");
        }
        decimal rezultat = f.Suma();
        f.SariSpatii();
        if (f._pozitie < f._text.Length)
        {
            throw f.Eroare($"caracter neașteptat „{f._text[f._pozitie]}”");
        }
        return rezultat;
    }

    private decimal Suma()
    {
        decimal v = Produs();
        while (true)
        {
            SariSpatii();
            if (Urmeaza('+'))
            {
                v += Produs();
            }
            else if (Urmeaza('-'))
            {
                v -= Produs();
            }
            else
            {
                return v;
            }
        }
    }

    private decimal Produs()
    {
        decimal v = Factor();
        while (true)
        {
            SariSpatii();
            if (Urmeaza('*'))
            {
                v *= Factor();
            }
            else if (Urmeaza('/'))
            {
                decimal impartitor = Factor();
                if (impartitor == 0)
                {
                    throw Eroare("împărțire la zero");
                }
                v /= impartitor;
            }
            else
            {
                return v;
            }
        }
    }

    private decimal Factor()
    {
        SariSpatii();
        if (_adancime >= AdancimeMaxima)
        {
            throw Eroare($"are mai mult de {AdancimeMaxima} de paranteze una în alta");
        }
        _adancime++;
        try
        {
            if (Urmeaza('-'))
            {
                return -Factor();
            }
            if (Urmeaza('+'))
            {
                return Factor();
            }
            if (Urmeaza('('))
            {
                decimal v = Suma();
                SariSpatii();
                if (!Urmeaza(')'))
                {
                    throw Eroare("lipsește „)”");
                }
                return v;
            }
        }
        finally
        {
            _adancime--;
        }
        int start = _pozitie;
        if (_pozitie < _text.Length && (char.IsDigit(_text[_pozitie]) || _text[_pozitie] == '.'))
        {
            while (_pozitie < _text.Length && (char.IsDigit(_text[_pozitie]) || _text[_pozitie] == '.'))
            {
                _pozitie++;
            }
            return decimal.TryParse(_text[start.._pozitie], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal numar)
                ? numar
                : throw Eroare($"„{Scurt(_text[start.._pozitie])}” nu e un număr");
        }
        if (_pozitie < _text.Length && (char.IsLetter(_text[_pozitie]) || _text[_pozitie] == '_'))
        {
            while (_pozitie < _text.Length && (char.IsLetterOrDigit(_text[_pozitie]) || _text[_pozitie] is '_' or '.'))
            {
                _pozitie++;
            }
            string nume = _text[start.._pozitie].ToUpperInvariant();
            // „fp.VenitBrut1” sau „m.VenitBrut1” înseamnă același câmp.
            int punct = nume.LastIndexOf('.');
            return _valoareCamp!(punct >= 0 ? nume[(punct + 1)..] : nume);
        }
        throw Eroare(_pozitie < _text.Length ? $"caracter neașteptat „{_text[_pozitie]}”" : "formula se termină prea devreme");
    }

    private bool Urmeaza(char c)
    {
        if (_pozitie < _text.Length && _text[_pozitie] == c)
        {
            _pozitie++;
            return true;
        }
        return false;
    }

    private void SariSpatii()
    {
        while (_pozitie < _text.Length && char.IsWhiteSpace(_text[_pozitie]))
        {
            _pozitie++;
        }
    }

    private NotSupportedException Eroare(string motiv) => new($"Formula „{Scurt(_text)}” nu poate fi calculată: {motiv}.");

    /// <summary>Textul formulei în mesaje, tăiat dacă e foarte lung.</summary>
    private static string Scurt(string text) => text.Length <= 60 ? text : text[..60] + "…";
}
