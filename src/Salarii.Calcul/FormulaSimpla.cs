using System.Globalization;

namespace Salarii.Calcul;

/// <summary>
/// O formulă aritmetică simplă, salvată ca text în setări sau nomenclatoare (ex. cotizația de sindicat
/// „VenitBrut1 * 0.8 / 100”). În programul vechi astfel de texte erau rulate ca cod FoxPro (macro <c>&amp;</c>);
/// aici se acceptă doar numere, nume de câmpuri, + − * / și paranteze, deci textul nu poate face nimic altceva.
/// </summary>
public sealed class FormulaSimpla
{
    private readonly string _text;
    private Func<string, decimal>? _valoareCamp;
    private int _pozitie;

    private FormulaSimpla(string text) => _text = text;

    /// <summary>Calculează formula; <paramref name="valoareCamp"/> primește numele câmpului cu litere mari.</summary>
    public static decimal Evalueaza(string text, Func<string, decimal> valoareCamp)
    {
        var f = new FormulaSimpla(text.Trim()) { _valoareCamp = valoareCamp };
        if (f._text.Length == 0)
        {
            return 0;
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
        int start = _pozitie;
        if (_pozitie < _text.Length && (char.IsDigit(_text[_pozitie]) || _text[_pozitie] == '.'))
        {
            while (_pozitie < _text.Length && (char.IsDigit(_text[_pozitie]) || _text[_pozitie] == '.'))
            {
                _pozitie++;
            }
            return decimal.Parse(_text[start.._pozitie], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);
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

    private NotSupportedException Eroare(string motiv) => new($"Formula „{_text}” nu poate fi calculată: {motiv}.");
}
