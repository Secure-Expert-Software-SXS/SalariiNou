using System.Text.RegularExpressions;
using Salarii.Domeniu;

namespace Salarii.Date;

/// <summary>
/// De unde vin cheile CNP ale spitalelor: o cheie pentru fiecare spital, niciodată în baza de date. La instalarea
/// locală (și în dezvoltare) cheile sunt fișiere într-un dosar protejat; în cloud vor sta într-un seif de chei.
/// Restul programului vede doar această interfață, deci merge la fel în ambele variante.
/// </summary>
public interface IFurnizorCheiCnp
{
    /// <summary>Protecția CNP a spitalului; eroare clară dacă cheia lipsește.</summary>
    ProtectieCnp Pentru(string codSpital);

    bool Exista(string codSpital);

    /// <summary>Creează o cheie nouă, aleatoare. Nu suprascrie niciodată o cheie existentă.</summary>
    void Creeaza(string codSpital);

    /// <summary>
    /// Șterge definitiv cheia (doar la ștergerea datelor spitalului, la încetarea contractului): fără ea, CNP-urile
    /// criptate rămase în copiile de siguranță nu se mai pot citi.
    /// </summary>
    void Sterge(string codSpital);
}

/// <summary>Codul unui spital: litere mici, cifre și „_” (folosit în numele bazei de date și al cheii).</summary>
public static partial class CodSpital
{
    [GeneratedRegex("^[a-z][a-z0-9_]{1,29}$")]
    private static partial Regex Format();

    /// <summary>
    /// Refacerea din copie lucrează în baze „&lt;baza&gt;_refacere”, pe care proba lunară le șterge: un spital cu un astfel de
    /// cod ar avea baza ștearsă de probă (auditul, R16). La fel bazele „&lt;baza&gt;_refacere_vechi”, de la înlocuire.
    /// </summary>
    public const string SufixRezervat = "_refacere";

    public static bool EsteValid(string cod) => Format().IsMatch(cod) && !cod.Contains(SufixRezervat, StringComparison.Ordinal);

    public static string Valideaza(string cod) => EsteValid(cod)
        ? cod
        : throw new ArgumentException($"Codul spitalului „{cod}” nu e valid: 2–30 de caractere, litere mici, cifre și „_”, începând cu o literă, fără „{SufixRezervat}”.");
}

/// <summary>Cheile ca fișiere „&lt;cod&gt;.cheie” (text base64) într-un dosar, pe serverul spitalului sau al aplicației.</summary>
public sealed class CheiCnpInFisiere(string director) : IFurnizorCheiCnp
{
    private string Cale(string cod) => Path.Combine(director, $"{CodSpital.Valideaza(cod)}.cheie");

    public bool Exista(string codSpital) => File.Exists(Cale(codSpital));

    public ProtectieCnp Pentru(string codSpital)
    {
        var cale = Cale(codSpital);
        if (!File.Exists(cale))
        {
            throw new CheieCnpException($"Lipsește cheia CNP a spitalului „{codSpital}” (fișierul {Path.GetFileName(cale)} din dosarul de chei).");
        }
        return new ProtectieCnp(ProtectieCnp.DinText(File.ReadAllText(cale)));
    }

    public void Creeaza(string codSpital)
    {
        Directory.CreateDirectory(director);
        // CreateNew: dacă fișierul există deja, eroare (o cheie nu se înlocuiește niciodată).
        using var f = new FileStream(Cale(codSpital), FileMode.CreateNew, FileAccess.Write);
        using var w = new StreamWriter(f);
        w.Write(ProtectieCnp.CheieNoua());
    }

    public void Sterge(string codSpital) => File.Delete(Cale(codSpital));
}

/// <summary>Alege furnizorul de chei din configurare.</summary>
public static class FurnizorCheiCnp
{
    /// <summary>
    /// CHEI_CNP_DIR = dosarul cu fișierele-cheie (instalare locală, dezvoltare). Seiful de chei din cloud se va adăuga
    /// aici, ca a doua variantă, când se alege furnizorul de cloud.
    /// </summary>
    public static IFurnizorCheiCnp DinConfigurare(Func<string, string?> setare) =>
        setare("CHEI_CNP_DIR") is { Length: > 0 } dir
            ? new CheiCnpInFisiere(dir)
            : throw new CheieCnpException("Nu e configurat locul cheilor CNP: setează CHEI_CNP_DIR (dosarul cu fișierele-cheie ale spitalelor).");

    public static IFurnizorCheiCnp DinConfigurare() => DinConfigurare(ConfigurareLocala.Valoare);
}
