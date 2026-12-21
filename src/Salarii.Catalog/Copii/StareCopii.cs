using Salarii.Domeniu;

namespace Salarii.Catalog.Copii;

public enum FelCopie
{
    /// <summary>Copia de noapte (sau una făcută de mână, ori înaintea unei actualizări).</summary>
    Copie,
    /// <summary>Proba de refacere: copia refăcută în baze separate, verificată și ștearsă.</summary>
    Proba,
    /// <summary>Refacerea adevărată a datelor dintr-o copie.</summary>
    Refacere,
    /// <summary>Copierea tuturor bazelor de pe serverul principal (Supabase) pe PostgreSQL-ul local (butonul „Migrare Postgre”).</summary>
    MigrarePostgres,
}

/// <summary>
/// O încercare de copie, probă sau refacere, trecută în catalog de consolă (pe lângă jurnal-copii.txt din dosarul
/// copiilor), ca programul să poată arăta starea copiilor fără acces la dosarul lor.
/// </summary>
public class EvenimentCopie : IFaraJurnalAudit
{
    public long Id { get; set; }
    public DateTimeOffset Data { get; set; }
    public FelCopie Fel { get; set; }
    public bool Reusita { get; set; }
    /// <summary>Numele fișierului copiei (fără dosar).</summary>
    public string? Fisier { get; set; }
    public long? Octeti { get; set; }
    /// <summary>La o încercare nereușită, motivul.</summary>
    public string? Mesaj { get; set; }
    public string Versiune { get; set; } = "";
}

/// <summary>Ce nu e în ordine cu copiile. Textul îl scrie interfața (cu datele în ora României).</summary>
public enum FelAvertismentCopii
{
    /// <summary>Nu s-a făcut încă nicio copie bună.</summary>
    FaraCopie,
    /// <summary>Ultima copie bună e mai veche de o zi (copia de noapte nu a mers sau nu a pornit).</summary>
    CopieVeche,
    /// <summary>Ultima încercare de copie nu a reușit.</summary>
    CopieNereusita,
    /// <summary>Nu s-a făcut nicio probă de refacere, deși copiile se fac de mai mult de 5 săptămâni.</summary>
    FaraProba,
    /// <summary>Ultima probă de refacere bună e mai veche de 5 săptămâni (se face la 4).</summary>
    ProbaVeche,
    /// <summary>Ultima probă de refacere nu a reușit.</summary>
    ProbaNereusita,
    /// <summary>Cheile nu sunt (toate, la fel) și în al doilea loc, în afara serverului (<see cref="RezervaChei"/>).</summary>
    RezervaChei,
}

public sealed record AvertismentCopii(FelAvertismentCopii Fel, DateTimeOffset? Data, string? Mesaj);

/// <param name="Configurat">Copiile le face programul (COPII_DIR e în setări). Altfel (în dezvoltare, sau în cloud, unde
/// copiile le face serviciul de baze de date) nu se arată nimic.</param>
public sealed record StareCopii(
    bool Configurat,
    DateTimeOffset? UltimaCopie,
    long? OctetiUltimaCopie,
    DateTimeOffset? UltimaProba,
    List<AvertismentCopii> Avertismente);

public static class RegulileCopiilor
{
    /// <summary>Copia se face în fiecare noapte; cu o marjă de două ore pentru o copie mai lungă.</summary>
    public static readonly TimeSpan CopieVeche = TimeSpan.FromHours(26);

    /// <summary>Proba se face la 4 săptămâni; cu o săptămână de marjă (serverul oprit duminica aceea).</summary>
    public static readonly TimeSpan ProbaVeche = TimeSpan.FromDays(35);

    /// <param name="evenimente">Evenimentele din jurnalul copiilor, în orice ordine.</param>
    /// <param name="problemeChei">Ce nu e în ordine cu al doilea loc al cheilor (<see cref="RezervaChei.Verifica"/>).</param>
    public static StareCopii Stare(bool configurat, IEnumerable<EvenimentCopie> evenimente, DateTimeOffset acum,
        IReadOnlyList<string>? problemeChei = null)
    {
        var copii = evenimente.Where(e => e.Fel == FelCopie.Copie).OrderByDescending(e => e.Data).ToList();
        var probe = evenimente.Where(e => e.Fel == FelCopie.Proba).OrderByDescending(e => e.Data).ToList();
        var copieBuna = copii.FirstOrDefault(e => e.Reusita);
        var probaBuna = probe.FirstOrDefault(e => e.Reusita);
        var avertismente = new List<AvertismentCopii>();

        if (configurat)
        {
            if (copieBuna is null)
            {
                avertismente.Add(new(FelAvertismentCopii.FaraCopie, null, null));
            }
            else if (acum - copieBuna.Data > CopieVeche)
            {
                avertismente.Add(new(FelAvertismentCopii.CopieVeche, copieBuna.Data, null));
            }
            if (copii.FirstOrDefault() is { Reusita: false } copieRata)
            {
                avertismente.Add(new(FelAvertismentCopii.CopieNereusita, copieRata.Data, copieRata.Mesaj));
            }

            if (probe.FirstOrDefault() is { Reusita: false } probaRata)
            {
                avertismente.Add(new(FelAvertismentCopii.ProbaNereusita, probaRata.Data, probaRata.Mesaj));
            }
            else if (probaBuna is not null && acum - probaBuna.Data > ProbaVeche)
            {
                avertismente.Add(new(FelAvertismentCopii.ProbaVeche, probaBuna.Data, null));
            }
            else if (probaBuna is null && copii.LastOrDefault(e => e.Reusita) is { } primaCopie && acum - primaCopie.Data > ProbaVeche)
            {
                avertismente.Add(new(FelAvertismentCopii.FaraProba, null, null));
            }
            // Avertismentul rămâne cât timp cheile nu sunt și în al doilea loc (auditul, C5).
            if (problemeChei is { Count: > 0 })
            {
                avertismente.Add(new(FelAvertismentCopii.RezervaChei, null, string.Join(" ", problemeChei)));
            }
        }
        return new StareCopii(configurat, copieBuna?.Data, copieBuna?.Octeti, probaBuna?.Data, avertismente);
    }
}
