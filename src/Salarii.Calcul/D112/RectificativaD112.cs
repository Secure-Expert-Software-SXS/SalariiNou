using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;

namespace Salarii.Calcul.D112;

/// <summary>
/// Un asigurat așa cum a fost declarat într-o D112 descărcată înainte: mărcile lui, CNP-ul, numele și amprenta restului
/// datelor declarate (fără CNP și nume), ca să se vadă ce schimbă o rectificativă.
/// </summary>
public sealed record AsiguratDeclarat(IReadOnlyList<long> Marci, string Cnp, string Nume, string Prenume, string Amprenta);

public enum FelSchimbareD112
{
    /// <summary>Persoana nu era în declarația de dinainte.</summary>
    Adaugat,
    /// <summary>Persoana era în declarația de dinainte și nu mai e: ANAF o scoate.</summary>
    Scos,
    CnpCorectat,
    NumeCorectat,
    /// <summary>Altceva din datele persoanei (zile, sume, certificate medicale, condiții, casa de sănătate...).</summary>
    DateSchimbate,
}

/// <param name="Marca">Prima marcă a persoanei.</param>
public sealed record SchimbareD112(long Marca, string Nume, FelSchimbareD112 Fel);

/// <summary>
/// D112 rectificativă: înlocuiește toată declarația lunii (toți asigurații, cu datele corecte). Când CNP-ul sau numele
/// unei persoane s-au corectat după declarația de dinainte, cele vechi se trec în <c>cnpAnt</c>, <c>numeAnt</c> și
/// <c>prenAnt</c> (structura ANAF, „pentru d_rec=1”). Persoana se recunoaște după mărci, care nu se schimbă.
/// </summary>
public static class RectificativaD112
{
    /// <summary>Motivele de rectificativă pe care le poate avea un spital (null = rectificativă obișnuită).</summary>
    public static readonly IReadOnlyDictionary<int, string> Motive = new Dictionary<int, string>
    {
        [3] = "După o inspecție fiscală sau stabilirea obligațiilor din oficiu",
        [9] = "După o notificare de conformare de la ANAF",
    };

    private static readonly string[] AtributeIdentitate = ["cnpAsig", "idAsig", "numeAsig", "prenAsig", "cnpAnt", "numeAnt", "prenAnt"];

    /// <summary>Amprenta datelor declarate ale persoanei, fără CNP, nume și numărul de ordine (SHA-256, hex).</summary>
    public static string Amprenta(AsiguratD112 a)
    {
        var e = FisierD112.Asigurat(a, 0);
        foreach (var nume in AtributeIdentitate)
        {
            e.Attribute(nume)?.Remove();
        }
        var text = e.ToString(SaveOptions.DisableFormatting);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
    }

    public static AsiguratDeclarat Declarat(AsiguratD112 a) => new(a.Marci, a.CnpAsig, a.NumeAsig, a.PrenAsig, Amprenta(a));

    private static AsiguratDeclarat? Pereche(AsiguratD112 a, IReadOnlyList<AsiguratDeclarat> anteriori) =>
        anteriori.FirstOrDefault(x => x.Marci.Intersect(a.Marci).Any());

    private static string Curat(string s) => s.Trim();

    /// <summary>Asigurații rectificativei, cu CNP-ul și numele de dinainte unde s-au corectat.</summary>
    public static IReadOnlyList<AsiguratD112> CuDateAnterioare(IReadOnlyList<AsiguratD112> asigurati, IReadOnlyList<AsiguratDeclarat> anteriori) =>
        asigurati.Select(a => Pereche(a, anteriori) is { } x
            ? a with
            {
                CnpAnt = Curat(x.Cnp) != Curat(a.CnpAsig) ? Curat(x.Cnp) : "",
                NumeAnt = Curat(x.Nume) != Curat(a.NumeAsig) ? Curat(x.Nume) : "",
                PrenAnt = Curat(x.Prenume) != Curat(a.PrenAsig) ? Curat(x.Prenume) : "",
            }
            : a).ToList();

    /// <summary>Ce schimbă declarația nouă față de cea de dinainte, pe persoane (în ordinea mărcilor).</summary>
    public static IReadOnlyList<SchimbareD112> Schimbari(IReadOnlyList<AsiguratD112> asigurati, IReadOnlyList<AsiguratDeclarat> anteriori)
    {
        var rezultat = new List<SchimbareD112>();
        var gasiti = new HashSet<AsiguratDeclarat>();
        foreach (var a in asigurati)
        {
            string nume = $"{Curat(a.NumeAsig)} {Curat(a.PrenAsig)}";
            if (Pereche(a, anteriori) is not { } x)
            {
                rezultat.Add(new SchimbareD112(a.Marci[0], nume, FelSchimbareD112.Adaugat));
                continue;
            }
            gasiti.Add(x);
            if (Curat(x.Cnp) != Curat(a.CnpAsig))
            {
                rezultat.Add(new SchimbareD112(a.Marci[0], nume, FelSchimbareD112.CnpCorectat));
            }
            if (Curat(x.Nume) != Curat(a.NumeAsig) || Curat(x.Prenume) != Curat(a.PrenAsig))
            {
                rezultat.Add(new SchimbareD112(a.Marci[0], nume, FelSchimbareD112.NumeCorectat));
            }
            if (x.Amprenta != Amprenta(a))
            {
                rezultat.Add(new SchimbareD112(a.Marci[0], nume, FelSchimbareD112.DateSchimbate));
            }
        }
        rezultat.AddRange(anteriori.Where(x => !gasiti.Contains(x))
            .Select(x => new SchimbareD112(x.Marci[0], $"{Curat(x.Nume)} {Curat(x.Prenume)}", FelSchimbareD112.Scos)));
        return rezultat.OrderBy(s => s.Marca).ThenBy(s => s.Fel).ToList();
    }
}
