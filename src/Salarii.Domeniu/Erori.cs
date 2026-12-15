namespace Salarii.Domeniu;

/// <summary>O cerere greșită a utilizatorului (cod existent, parolă prea scurtă etc.): mesajul se poate afișa.</summary>
public sealed class CerereInvalidaException(string mesaj) : Exception(mesaj);

/// <summary>O problemă de validare: câmpul (cum îl știe ecranul) și ce e greșit, în cuvintele utilizatorului.</summary>
public sealed record ProblemaValidare(string Camp, string Mesaj);

/// <summary>Datele trimise au una sau mai multe greșeli; toate se arată deodată, lângă câmpurile lor.</summary>
public sealed class EroareValidare(IReadOnlyList<ProblemaValidare> probleme)
    : Exception(string.Join(" ", probleme.Select(p => p.Mesaj)))
{
    public IReadOnlyList<ProblemaValidare> Probleme { get; } = probleme;
}

/// <summary>Strânge problemele de validare și le aruncă pe toate la sfârșit.</summary>
public sealed class Validare
{
    private readonly List<ProblemaValidare> _probleme = [];

    public Validare Verifica(bool conditie, string camp, string mesaj)
    {
        if (!conditie)
        {
            _probleme.Add(new ProblemaValidare(camp, mesaj));
        }
        return this;
    }

    public void Adauga(string camp, string mesaj) => _probleme.Add(new ProblemaValidare(camp, mesaj));

    public bool AreProbleme => _probleme.Count > 0;

    public void AruncaDacaAreProbleme()
    {
        if (_probleme.Count > 0)
        {
            throw new EroareValidare(_probleme);
        }
    }
}

/// <summary>
/// Lipsește valoarea unui parametru legal (salariul minim, un procent, grila deducerii ...) pentru luna calculată. Mesajul
/// spune care și unde se completează (auditul, U6); API-ul îl arată ca atare, nu ca „problemă în program”. Rămâne o
/// <see cref="InvalidOperationException"/>, ca locurile care le prind pe acelea (D112 la calculul lunii) să-l prindă și pe el.
/// </summary>
public sealed class ParametruLegalLipsaException(string cod, DateOnly luna) : InvalidOperationException(
    $"Lipsește valoarea „{DefinitiiParametri.Denumire(cod)}” pentru luna {luna:MM.yyyy}. Administratorul spitalului o " +
    "completează la Setări, Parametri legali (o valoare nouă, valabilă din această lună); dacă e o valoare stabilită prin lege " +
    "pentru toate spitalele, anunțați echipa de suport.")
{
    public string Cod { get; } = cod;
    public DateOnly Luna { get; } = luna;
}

/// <summary>
/// Datele s-au schimbat între timp (alt utilizator a salvat aceeași fișă sau același rând): ecranul trebuie reîncărcat.
/// Mesajul se poate afișa; API-ul răspunde 409.
/// </summary>
public sealed class ModificatIntreTimpException(string mesaj) : Exception(mesaj)
{
    public const string MesajImplicit =
        "Între timp altcineva a modificat aceleași date (sau salvarea a fost trimisă de două ori). Reîncărcați pagina (F5), " +
        "verificați ce s-a salvat și faceți din nou modificarea, dacă mai e nevoie.";

    public ModificatIntreTimpException() : this(MesajImplicit) { }
}
