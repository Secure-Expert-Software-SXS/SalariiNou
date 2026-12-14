namespace Salarii.Catalog.Copii;

/// <summary>
/// Al doilea loc al cheilor (CHEI_REZERVA_DIR), în afara serverului: un dosar pe alt calculator din rețeaua spitalului.
/// Copiile de siguranță nu cuprind cheile (corect: cine fură copia nu are și cheia), deci fără un al doilea loc, un disc
/// stricat pe server înseamnă copii de necitit (cheia copiilor) și CNP-uri de necitit (cheile spitalelor), pentru totdeauna
/// (auditul, C5). Programul copiază acolo fiecare cheie nouă (la „Spital nou”, la prima copie de siguranță și la fiecare
/// copie de noapte) și verifică octet cu octet. O cheie din rezervă nu se înlocuiește niciodată: dacă e alta decât cea de
/// pe server, e o problemă de lămurit de om, nu de program.
/// </summary>
/// <param name="Dosar">Dosarul de rezervă; gol = nu e ales (avertisment cât timp copiile le face programul).</param>
/// <param name="DosarCheiCnp">Dosarul cheilor CNP (CHEI_CNP_DIR).</param>
/// <param name="CaleCheieCopii">Cheia copiilor de siguranță, dacă e în alt dosar decât cheile CNP.</param>
public sealed record RezervaChei(string? Dosar, string? DosarCheiCnp, string? CaleCheieCopii)
{
    public bool Aleasa => Dosar is not null;

    /// <summary>
    /// Pune în rezervă cheile care lipsesc de acolo și verifică toate cheile. Nu aruncă: întoarce problemele (gol = totul
    /// e în ordine), ca o rezervă de neatins să nu oprească un spital nou sau copia de noapte.
    /// </summary>
    public List<string> Salveaza() => Verifica(copiaza: true);

    /// <summary>Doar verificarea, fără să scrie nimic (pentru avertismentele din program).</summary>
    public List<string> Verifica() => Verifica(copiaza: false);

    /// <summary>Cheia cu acest nume e în rezervă (pentru mesajul „puneți-o înapoi de acolo”).</summary>
    public string? CaleInRezerva(string numeFisier) =>
        Dosar is { } d && File.Exists(Path.Combine(d, numeFisier)) ? Path.Combine(d, numeFisier) : null;

    private List<string> Verifica(bool copiaza)
    {
        if (Dosar is not { } dosar)
        {
            return ["Nu e ales dosarul de rezervă al cheilor (CHEI_REZERVA_DIR, în setări)."];
        }
        var chei = Chei();
        if (chei.Any(c => AcelasiDosar(Path.GetDirectoryName(c)!, dosar)))
        {
            return [$"Dosarul de rezervă al cheilor ({dosar}) e chiar dosarul cheilor de pe server; alegeți un dosar pe alt calculator."];
        }
        var probleme = new List<string>();
        try
        {
            if (copiaza)
            {
                Directory.CreateDirectory(dosar);
            }
            if (!Directory.Exists(dosar))
            {
                return [$"Dosarul de rezervă al cheilor ({dosar}) nu se poate citi."];
            }
            foreach (var cheie in chei)
            {
                var nume = Path.GetFileName(cheie);
                var rezerva = Path.Combine(dosar, nume);
                if (!File.Exists(rezerva))
                {
                    if (!copiaza)
                    {
                        probleme.Add($"Cheia {nume} nu e în dosarul de rezervă ({dosar}).");
                        continue;
                    }
                    // CreateNew: o cheie din rezervă nu se înlocuiește niciodată, nici dacă apare între timp.
                    using (var f = new FileStream(rezerva, FileMode.CreateNew, FileAccess.Write))
                    {
                        f.Write(File.ReadAllBytes(cheie));
                    }
                }
                if (!File.ReadAllBytes(rezerva).AsSpan().SequenceEqual(File.ReadAllBytes(cheie)))
                {
                    probleme.Add($"Cheia {nume} din dosarul de rezervă ({dosar}) e alta decât cea de pe server; nu o înlocuiesc. Lămuriți care e cea bună.");
                }
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            probleme.Add($"Dosarul de rezervă al cheilor ({dosar}) nu se poate folosi: {e.Message}");
        }
        return probleme;
    }

    /// <summary>Fișierele-cheie de pe server: cheile CNP ale spitalelor și cheia copiilor.</summary>
    private List<string> Chei()
    {
        var chei = new List<string>();
        if (DosarCheiCnp is { } d && Directory.Exists(d))
        {
            chei.AddRange(Directory.GetFiles(d, "*.cheie").Select(Path.GetFullPath));
        }
        if (CaleCheieCopii is { } c && File.Exists(c) && !chei.Contains(Path.GetFullPath(c), StringComparer.OrdinalIgnoreCase))
        {
            chei.Add(Path.GetFullPath(c));
        }
        chei.Sort(StringComparer.Ordinal);
        return chei;
    }

    private static bool AcelasiDosar(string a, string b) =>
        string.Equals(Path.TrimEndingDirectorySeparator(Path.GetFullPath(a)), Path.TrimEndingDirectorySeparator(Path.GetFullPath(b)),
            StringComparison.OrdinalIgnoreCase);
}
