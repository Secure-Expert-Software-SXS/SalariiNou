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
