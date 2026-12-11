using ClosedXML.Excel;
using MigraDoc.DocumentObjectModel;
using Salarii.Calcul;
using Salarii.Servicii.Contabilitate;
using static Salarii.Servicii.Documente.Pdf;

namespace Salarii.Servicii.Documente;

// Listele lunare (rapoartele din meniul „Tipărire” și „Lista personal” ale programului vechi): același model pentru toate,
// cu coloane, grupe și totaluri, din care se fac ecranul, PDF-ul și Excelul. Fiecare listă își construiește modelul din
// datele ei (sumele păstrate la ultimul calcul al lunii sau datele angajaților); scrierea e comună.

/// <summary>Text, lei (1.234 sau 1.234,50), număr (1.234; zile, ore, persoane) sau cod (marca, fără separator de mii).</summary>
public enum TipColoana { Text, Lei, Numar, Cod }

/// <param name="Latime">Lățimea în PDF, în milimetri (pagina verticală are 186 mm, cea orizontală 273 mm).</param>
public sealed record ColoanaLista(string Titlu, TipColoana Tip, double Latime);

/// <summary>Un rând: o valoare pe coloană (text sau număr; datele se dau ca text „dd.MM.yyyy”; null = gol).</summary>
public sealed record RandLista(object?[] Valori);

/// <param name="Titlu">Titlul grupei (ex. denumirea reținerii); gol = rândurile nu au grupă.</param>
/// <param name="Total">Totalul grupei (null = fără rând de total).</param>
public sealed record GrupaLista(string Titlu, List<RandLista> Randuri, RandLista? Total);

/// <param name="Cod">Codul listei (în adresă și în numele fișierului).</param>
/// <param name="Filtru">Ce angajați intră („Tot spitalul”, „Doar locul de muncă …”).</param>
/// <param name="DataCalcul">Când s-a calculat luna (la listele din sumele calculate).</param>
/// <param name="Orizontal">Pagina PDF e orizontală (liste cu multe coloane).</param>
public sealed record ListaLunara(string Cod, string Titlu, DateOnly Luna, DateTimeOffset? DataCalcul, string Filtru,
    List<ColoanaLista> Coloane, List<GrupaLista> Grupe, RandLista? TotalGeneral, bool Orizontal = false);

/// <summary>Datele unui certificat medical pentru liste.</summary>
/// <param name="Tip">Denumirea tipului de concediu medical (din nomenclator).</param>
public sealed record CertificatLista(string SeriaNumar, DateOnly? DeLa, DateOnly? PanaLa, string Tip);

/// <summary>O listă din meniu.</summary>
/// <param name="Centralizat">Lista are și forma centralizată (doar totalurile pe feluri).</param>
/// <param name="DinCalcul">Lista vine din sumele calculate ale lunii (altfel din datele angajaților, pentru orice lună).</param>
public sealed record TipLista(string Cod, string Denumire, string Descriere, bool Centralizat, bool DinCalcul = true);

/// <summary>Un contract pentru listele de personal (încadrarea de la sfârșitul lunii sau de la plecare).</summary>
/// <param name="Activ">Contractul e activ în cel puțin o zi a lunii.</param>
/// <param name="GradHandicap">Denumirea gradului de handicap (gol dacă nu are).</param>
public sealed record AngajatLista(long Marca, string Nume, string Functie, string LocMunca, string OrdineLoc, string SursaFinantare,
    DateOnly? DataAngajare, DateOnly? DataIncetare, bool Activ, string GradHandicap);

public static class ListeLunare
{
    public const string Retineri = "retineri";
    public const string Sporuri = "sporuri";
    public const string ConcediiMedicale = "concedii-medicale";
    public const string Personal = "personal";
    public const string Miscari = "angajati-plecati";
    public const string Handicap = "handicap";

    public static readonly IReadOnlyList<TipLista> Tipuri =
    [
        new(Retineri, "Centralizatorul reținerilor", "Reținerile lunii pe feluri (avansuri, sindicat, popriri, CAR …), cu angajații fiecăreia.", true),
        new(Sporuri, "Centralizatorul sporurilor", "Sporurile plătite în lună pe feluri (vechime, condiții, conducere …), cu angajații fiecăruia.", true),
        new(ConcediiMedicale, "Concediile medicale", "Certificatele medicale plătite în lună, pe locuri de muncă, cu partea spitalului și cea din FNUASS.", true),
        new(Personal, "Angajații pe locuri de muncă", "Angajații activi în lună, pe locuri de muncă, cu funcția și data angajării.", true, DinCalcul: false),
        new(Miscari, "Angajați și plecați", "Cine a fost angajat și cine a plecat în lună.", false, DinCalcul: false),
        new(Handicap, "Persoanele cu handicap", "Angajații activi cu grad de handicap, pe grade.", true, DinCalcul: false),
    ];

    private static readonly StringComparer Alfabetic = StringComparer.Create(Ro, ignoreCase: true);

    /// <summary>
    /// Reținerile lunii din calculul păstrat, pe feluri: cele din nomenclator, cotizațiile de sindicat (pe sindicate),
    /// impozitele pe tichete și pe indemnizația de hrană (ca la fluturaș: doar dacă s-a reținut ceva). Totalul e exact
    /// totalul reținerilor din statul de plată.
    /// </summary>
    public static ListaLunara CentralizatorRetineri(LunaContabila luna, IReadOnlyList<ContractLuna> contracte, string filtru, bool centralizat)
    {
        var sume = new List<(string Fel, ContractLuna Contract, decimal Suma)>();
        foreach (var c in contracte)
        {
            var p = c.Rezultat.Plata;
            decimal puse = 0;
            void Pune(string fel, decimal suma)
            {
                if (suma != 0)
                {
                    sume.Add((fel, c, suma));
                    puse += suma;
                }
            }
            foreach (var r in p.Retineri)
            {
                Pune(luna.Retineri.TryGetValue(r.Id, out var d) && d.Length > 0 ? d : $"Reținerea {r.Id}", r.Valoare);
            }
            Pune(c.Sindicat.Length > 0 ? $"Cotizația de sindicat ({c.Sindicat})" : "Cotizația de sindicat", p.Sindicat);
            if (p.TotalRetineri != 0)
            {
                Pune("Impozitul pe tichete și vouchere", c.Rezultat.Contributii.ImpozitBonuri);
                Pune("Impozitul pe indemnizația de hrană", c.Rezultat.Contributii.ImpozitNormaHranaTotal);
            }
            Pune("Alte rețineri", p.TotalRetineri - puse);
        }
        return PeFeluri(ListeLunare.Retineri, "Centralizatorul reținerilor", luna, filtru, sume, centralizat);
    }

    /// <summary>
    /// Sporurile lunii din calculul păstrat, pe feluri: indemnizația de conducere și salariul de merit (partea din salariul
    /// de bază, ca în recapitulație), sporul de vechime și fiecare spor din nomenclator. Ce nu se vede pe sporuri (sporul
    /// suplimentar, rotunjirile pe perioade) apare la „Alte sporuri și rotunjiri”, ca totalul să fie cel din statul de plată.
    /// </summary>
    public static ListaLunara CentralizatorSporuri(LunaContabila luna, IReadOnlyList<ContractLuna> contracte, string filtru, bool centralizat)
    {
        static decimal Prorata(decimal suma, RezultatCalcul r) =>
            r.ZileLucratoareLuna == 0 ? 0 : Rotunjire.LaLeu(suma / r.ZileLucratoareLuna * r.ZileLucrate);
        var sume = new List<(string Fel, ContractLuna Contract, decimal Suma)>();
        foreach (var c in contracte)
        {
            var r = c.Rezultat;
            void Pune(string fel, decimal suma)
            {
                if (suma != 0)
                {
                    sume.Add((fel, c, suma));
                }
            }
            Pune("Indemnizația de conducere", Prorata(r.IndemnizatieConducere, r));
            Pune("Salariul de merit", Prorata(r.SalariuMerit, r));
            Pune("Sporul de vechime", r.SporVechime);
            foreach (var s in r.SporuriCalculate)
            {
                Pune(luna.Sporuri.TryGetValue(s.SporId, out var d) && d.Length > 0 ? d : $"Sporul {s.SporId}", s.Valoare);
            }
            Pune("Alte sporuri și rotunjiri", r.Spor2 + r.SporCFP + r.SporSuplimentar - r.SporuriCalculate.Sum(s => s.Valoare));
        }
        return PeFeluri(Sporuri, "Centralizatorul sporurilor", luna, filtru, sume, centralizat);
    }

    /// <summary>
    /// Concediile medicale plătite în lună (din calculul păstrat), pe locuri de muncă, ca desfășurătorul din programul vechi
    /// (rap_cm.scx): fiecare certificat cu perioada din lună, zilele și sumele suportate de spital și cele din FNUASS (cu
    /// FAAMBP, la accidentele de muncă). Centralizat: pe coduri de indemnizație.
    /// </summary>
    /// <param name="certificat">Datele certificatului după marcă și identificatorul din calcul (null dacă nu se mai găsește).</param>
    public static ListaLunara ListaConcediiMedicale(LunaContabila luna, IReadOnlyList<ContractLuna> contracte, string filtru, bool centralizat,
        Func<long, long, CertificatLista?> certificat)
    {
        var prima = luna.Luna;
        var ultima = prima.AddMonths(1).AddDays(-1);
        var randuri = contracte.SelectMany(c => c.Rezultat.ConcediiMedicale
                .Where(m => m.SumaIndemnizatieAngajator + m.SumaIndemnizatieBuget + m.SumaIndemnizatieFaambp != 0 || m.ZileLc != 0)
                .Select(m => (C: c, M: m, Cert: certificat(c.Marca, m.IdCertificat))))
            .ToList();
        static decimal Spital(RezultatConcediuMedical m) => m.SumaIndemnizatieAngajator;
        static decimal Fnuass(RezultatConcediuMedical m) => m.SumaIndemnizatieBuget + m.SumaIndemnizatieFaambp;
        static decimal ZileFnuass(RezultatConcediuMedical m) => m.ZileIndemnizatieBuget + m.ZileIndemnizatieFaambp;
        RandLista Total(string text, IReadOnlyCollection<(ContractLuna C, RezultatConcediuMedical M, CertificatLista? Cert)> x, int coloaneText) =>
            new([.. Enumerable.Repeat<object?>(null, coloaneText - 1), text,
                (decimal)x.Sum(y => y.M.ZileIndemnizatieAngajator), x.Sum(y => Spital(y.M)), x.Sum(y => ZileFnuass(y.M)), x.Sum(y => Fnuass(y.M)),
                x.Sum(y => Spital(y.M) + Fnuass(y.M))]);
        List<ColoanaLista> sume =
        [
            new("Zile spital", TipColoana.Numar, 16), new("Lei spital", TipColoana.Lei, 22), new("Zile FNUASS", TipColoana.Numar, 18),
            new("Lei FNUASS", TipColoana.Lei, 22), new("Total lei", TipColoana.Lei, 24),
        ];

        if (centralizat)
        {
            var peCod = randuri.GroupBy(x => x.M.CodIndemnizatie.Trim()).OrderBy(g => g.Key, StringComparer.Ordinal)
                .Select(g =>
                {
                    string denumire = g.Select(x => x.Cert?.Tip).FirstOrDefault(t => !string.IsNullOrEmpty(t)) ?? "";
                    var lista = g.ToList();
                    string text = denumire.StartsWith(g.Key, StringComparison.Ordinal) && g.Key.Length > 0 ? denumire
                        : denumire.Length > 0 ? $"{g.Key} – {denumire}" : $"Codul {g.Key}";
                    var t = Total(text, lista, 1);
                    return new RandLista([t.Valori[0], (decimal)lista.Count, .. t.Valori[1..]]);
                }).ToList();
            var tg = Total("TOTAL", randuri, 1);
            return new ListaLunara(ListeLunare.ConcediiMedicale, "Concediile medicale (centralizat)", luna.Luna, luna.DataCalcul, filtru,
                [new("Codul de indemnizație", TipColoana.Text, 100), new("Certificate", TipColoana.Numar, 20), .. sume],
                [new GrupaLista("", peCod, null)], new RandLista([tg.Valori[0], (decimal)randuri.Count, .. tg.Valori[1..]]), Orizontal: true);
        }

        var grupe = randuri.GroupBy(x => (x.C.OrdineLoc, x.C.LocMunca)).Select(g =>
        {
            var lista = g.OrderBy(x => x.C.Nume, Alfabetic).ThenBy(x => x.C.Marca).ThenBy(x => x.Cert?.DeLa).ToList();
            var rand = lista.Select(x =>
            {
                string perioada = x.Cert is { DeLa: { } de, PanaLa: { } pana }
                    ? $"{(de < prima ? prima : de):dd.MM}–{(pana > ultima ? ultima : pana):dd.MM.yyyy}" : "";
                return new RandLista([(decimal)x.C.Marca, x.C.Nume, x.Cert?.SeriaNumar ?? "", x.M.CodIndemnizatie.Trim(), perioada,
                    (decimal)x.M.ZileIndemnizatieAngajator, Spital(x.M), ZileFnuass(x.M), Fnuass(x.M), Spital(x.M) + Fnuass(x.M)]);
            }).ToList();
            return new GrupaLista(g.Key.LocMunca, rand, Total($"Total {g.Key.LocMunca}", lista, 5));
        }).ToList();
        return new ListaLunara(ListeLunare.ConcediiMedicale, "Concediile medicale", luna.Luna, luna.DataCalcul, filtru,
            [new("Marca", TipColoana.Cod, 14), new("Numele", TipColoana.Text, 70), new("Certificatul", TipColoana.Text, 36),
             new("Codul", TipColoana.Text, 12), new("Perioada în lună", TipColoana.Text, 36), .. sume],
            grupe, Total("TOTAL GENERAL", randuri, 5), Orizontal: true);
    }

    /// <summary>
    /// Angajații activi în lună, pe locuri de muncă (programul vechi: „Lista număr angajați / secții”, rap_angajati_sectii):
    /// cu funcția și data angajării; centralizat, doar numărul pe fiecare loc de muncă.
    /// </summary>
    public static ListaLunara AngajatiPeLocuri(DateOnly luna, IReadOnlyList<AngajatLista> angajati, string filtru, bool centralizat)
    {
        var activi = angajati.Where(a => a.Activ).ToList();
        var peLoc = activi.GroupBy(a => (a.OrdineLoc, a.LocMunca)).OrderBy(g => g.Key.OrdineLoc, StringComparer.Ordinal)
            .ThenBy(g => g.Key.LocMunca, Alfabetic).ToList();
        if (centralizat)
        {
            return new ListaLunara(Personal, "Angajații pe locuri de muncă (centralizat)", luna, null, filtru,
                [new("Locul de muncă", TipColoana.Text, 120), new("Angajați", TipColoana.Numar, 30)],
                [new GrupaLista("", [.. peLoc.Select(g => new RandLista([g.Key.LocMunca, (decimal)g.Count()]))], null)],
                new RandLista(["TOTAL", (decimal)activi.Count]));
        }
        var grupe = peLoc.Select(g =>
        {
            var randuri = g.OrderBy(a => a.Nume, Alfabetic).ThenBy(a => a.Marca)
                .Select(a => new RandLista([(decimal)a.Marca, a.Nume, a.Functie, Data(a.DataAngajare)])).ToList();
            return new GrupaLista(g.Key.LocMunca, randuri, new RandLista([null, $"Total {g.Key.LocMunca}", Angajati(randuri.Count), null]));
        }).ToList();
        return new ListaLunara(Personal, "Angajații pe locuri de muncă", luna, null, filtru,
            [new("Marca", TipColoana.Cod, 16), new("Numele", TipColoana.Text, 70), new("Funcția", TipColoana.Text, 70), new("Angajat la", TipColoana.Text, 30)],
            grupe, new RandLista([null, "TOTAL", Angajati(activi.Count), null]));
    }

    /// <summary>
    /// Cine a fost angajat și cine a plecat în lună (programul vechi: „Personal angajat / plecat în perioadă”), cu funcția,
    /// locul de muncă și data.
    /// </summary>
    public static ListaLunara AngajatiSiPlecati(DateOnly luna, IReadOnlyList<AngajatLista> angajati, string filtru)
    {
        var sfarsit = luna.AddMonths(1).AddDays(-1);
        static bool In(DateOnly? z, DateOnly de, DateOnly pana) => z is { } x && x >= de && x <= pana;
        GrupaLista Grupa(string titlu, Func<AngajatLista, DateOnly?> data)
        {
            var randuri = angajati.Where(a => In(data(a), luna, sfarsit)).OrderBy(a => data(a)).ThenBy(a => a.Nume, Alfabetic)
                .Select(a => new RandLista([(decimal)a.Marca, a.Nume, a.Functie, a.LocMunca, Data(data(a))])).ToList();
            return new GrupaLista(titlu, randuri, new RandLista([null, $"Total {LiteraMica(titlu)}", null, Angajati(randuri.Count), null]));
        }
        return new ListaLunara(Miscari, "Angajați și plecați", luna, null, filtru,
            [new("Marca", TipColoana.Cod, 16), new("Numele", TipColoana.Text, 56), new("Funcția", TipColoana.Text, 52),
             new("Locul de muncă", TipColoana.Text, 40), new("Data", TipColoana.Text, 22)],
            [Grupa("Angajați în lună", a => a.DataAngajare), Grupa("Plecați în lună (ultima zi de contract)", a => a.DataIncetare)], null);
    }

    /// <summary>
    /// Angajații activi cu grad de handicap, pe grade (programul vechi: „Lista persoane cu handicap”, rap_handicap_lista);
    /// centralizat, numărul pe fiecare grad.
    /// </summary>
    public static ListaLunara PersoaneCuHandicap(DateOnly luna, IReadOnlyList<AngajatLista> angajati, string filtru, bool centralizat)
    {
        var cu = angajati.Where(a => a.Activ && a.GradHandicap.Length > 0).ToList();
        var peGrad = cu.GroupBy(a => a.GradHandicap).OrderBy(g => g.Key, Alfabetic).ToList();
        if (centralizat)
        {
            return new ListaLunara(Handicap, "Persoanele cu handicap (centralizat)", luna, null, filtru,
                [new("Gradul de handicap", TipColoana.Text, 120), new("Angajați", TipColoana.Numar, 30)],
                [new GrupaLista("", [.. peGrad.Select(g => new RandLista([g.Key, (decimal)g.Count()]))], null)],
                new RandLista(["TOTAL", (decimal)cu.Count]));
        }
        var grupe = peGrad.Select(g =>
        {
            var randuri = g.OrderBy(a => a.OrdineLoc, StringComparer.Ordinal).ThenBy(a => a.Nume, Alfabetic)
                .Select(a => new RandLista([(decimal)a.Marca, a.Nume, a.Functie, a.LocMunca])).ToList();
            return new GrupaLista(g.Key, randuri, new RandLista([null, $"Total {LiteraMica(g.Key)}", null, Angajati(randuri.Count)]));
        }).ToList();
        return new ListaLunara(Handicap, "Persoanele cu handicap", luna, null, filtru,
            [new("Marca", TipColoana.Cod, 16), new("Numele", TipColoana.Text, 60), new("Funcția", TipColoana.Text, 60), new("Locul de muncă", TipColoana.Text, 50)],
            grupe, new RandLista([null, "TOTAL", null, Angajati(cu.Count)]));
    }

    private static string Angajati(int n) => n == 1 ? "1 angajat" : $"{n} angajați";

    private static string Data(DateOnly? z) => z is { } x ? x.ToString("dd.MM.yyyy", Ro) : "";

    /// <summary>
    /// Sumele pe feluri: detaliat, o grupă pe fel cu angajații ei (un angajat cu mai multe sume de același fel apare o dată,
    /// cu totalul lor); centralizat, un rând pe fel, cu numărul de angajați și suma.
    /// </summary>
    private static ListaLunara PeFeluri(string cod, string titlu, LunaContabila luna, string filtru,
        List<(string Fel, ContractLuna Contract, decimal Suma)> sume, bool centralizat)
    {
        var feluri = sume.GroupBy(x => x.Fel).OrderBy(g => g.Key, Alfabetic).ToList();
        decimal total = sume.Sum(x => x.Suma);
        if (centralizat)
        {
            var randuri = feluri.Select(g => new RandLista([g.Key, (decimal)g.Select(x => x.Contract.Marca).Distinct().Count(), g.Sum(x => x.Suma)])).ToList();
            return new ListaLunara(cod, titlu + " (centralizat)", luna.Luna, luna.DataCalcul, filtru,
                [new("Felul", TipColoana.Text, 120), new("Angajați", TipColoana.Numar, 26), new("Lei", TipColoana.Lei, 40)],
                [new GrupaLista("", randuri, null)],
                new RandLista(["TOTAL", (decimal)sume.Select(x => x.Contract.Marca).Distinct().Count(), total]));
        }
        var grupe = feluri.Select(g =>
        {
            var randuri = g.GroupBy(x => x.Contract.Marca)
                .Select(m => (C: m.First().Contract, Suma: m.Sum(x => x.Suma)))
                .OrderBy(m => m.C.Nume, Alfabetic).ThenBy(m => m.C.Marca)
                .Select(m => new RandLista([(decimal)m.C.Marca, m.C.Nume, m.C.LocMunca, m.Suma])).ToList();
            return new GrupaLista(g.Key, randuri, new RandLista([null, $"Total {LiteraMica(g.Key)}", $"{randuri.Count} {(randuri.Count == 1 ? "angajat" : "angajați")}", g.Sum(x => x.Suma)]));
        }).ToList();
        return new ListaLunara(cod, titlu, luna.Luna, luna.DataCalcul, filtru,
            [new("Marca", TipColoana.Cod, 16), new("Numele", TipColoana.Text, 70), new("Locul de muncă", TipColoana.Text, 66), new("Lei", TipColoana.Lei, 34)],
            grupe, new RandLista([null, "TOTAL GENERAL", null, total]));
    }

    private static string LiteraMica(string text) =>
        text.Length > 1 && char.IsUpper(text[0]) && !char.IsUpper(text[1]) ? char.ToLower(text[0], Ro) + text[1..] : text;
}

public static class ListaLunaraPdf
{
    public static byte[] Scrie(ListaLunara l, AntetDocument antet)
    {
        string titlu = $"{l.Titlu}, {Luna(l.Luna)}";
        var (doc, s) = Nou(titlu, l.Orizontal, marimeLitera: 8);
        var subsol = s.Footers.Primary.AddParagraph();
        subsol.Format.Alignment = ParagraphAlignment.Right;
        subsol.Format.Font.Size = 7;
        if (l.DataCalcul is { } dc)
        {
            subsol.AddText($"Calculat la {dc.ToLocalTime().ToString("dd.MM.yyyy HH:mm", Ro)}    ");
        }
        AdaugaPagina(subsol);

        var p = s.AddParagraph(antet.Spital);
        p.Format.Font.Bold = true;
        if (antet.Adresa.Length > 0)
        {
            s.AddParagraph(antet.Adresa);
        }
        p = s.AddParagraph(titlu);
        p.Format.Font.Size = 13;
        p.Format.Font.Bold = true;
        p.Format.SpaceBefore = Unit.FromMillimeter(5);
        p = s.AddParagraph(l.Filtru);
        p.Format.SpaceAfter = Unit.FromMillimeter(4);

        var t = Tabel(s, [.. l.Coloane.Select(c => c.Latime)]);
        t.LeftPadding = Unit.FromMillimeter(1);
        t.RightPadding = Unit.FromMillimeter(1);
        t.TopPadding = Unit.FromMillimeter(0.5);
        t.BottomPadding = Unit.FromMillimeter(0.5);
        var r = t.AddRow();
        r.HeadingFormat = true;
        r.Format.Font.Bold = true;
        r.Borders.Bottom.Width = 0.75;
        for (int i = 0; i < l.Coloane.Count; i++)
        {
            Text(r.Cells[i], l.Coloane[i].Titlu, aliniere: Aliniere(l.Coloane[i]));
        }
        void Rand(RandLista x, bool aldin)
        {
            var rr = t.AddRow();
            rr.Borders.Bottom.Width = 0.25;
            rr.Borders.Bottom.Color = aldin ? Colors.Gray : Colors.LightGray;
            for (int i = 0; i < l.Coloane.Count; i++)
            {
                Text(rr.Cells[i], ListaFormat.Text(l.Coloane[i], x.Valori[i]), aldin, Aliniere(l.Coloane[i]));
            }
        }
        foreach (var g in l.Grupe)
        {
            if (g.Titlu.Length > 0)
            {
                var gr = t.AddRow();
                gr.KeepWith = 1;
                gr.Cells[0].MergeRight = l.Coloane.Count - 1;
                gr.Format.SpaceBefore = Unit.FromMillimeter(2);
                gr.Shading.Color = new Color(242, 242, 242);
                Text(gr.Cells[0], g.Titlu, aldin: true).Format.Font.Size = 9;
            }
            foreach (var x in g.Randuri)
            {
                Rand(x, aldin: false);
            }
            if (g.Total is { } tg)
            {
                Rand(tg, aldin: true);
            }
        }
        if (l.TotalGeneral is { } total)
        {
            Rand(total, aldin: true);
        }
        return Randeaza(doc);
    }

    private static ParagraphAlignment Aliniere(ColoanaLista c) => c.Tip == TipColoana.Text ? ParagraphAlignment.Left : ParagraphAlignment.Right;
}

public static class ListaLunaraExcel
{
    public static byte[] Scrie(ListaLunara l, string spital)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add(l.Titlu.Length > 31 ? l.Titlu[..31] : l.Titlu);
        ws.Cell(1, 1).Value = spital;
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(2, 1).Value = $"{l.Titlu}, {Luna(l.Luna)}";
        ws.Cell(2, 1).Style.Font.Bold = true;
        ws.Cell(2, 1).Style.Font.FontSize = 13;
        ws.Cell(3, 1).Value = l.Filtru;

        const int cap = 5;
        int n = l.Coloane.Count;
        for (int i = 0; i < n; i++)
        {
            ws.Cell(cap, i + 1).Value = l.Coloane[i].Titlu;
            ws.Column(i + 1).Width = Math.Max(8, l.Coloane[i].Latime / 2.2);
        }
        ws.Range(cap, 1, cap, n).Style.Font.Bold = true;
        ws.Range(cap, 1, cap, n).Style.Fill.BackgroundColor = XLColor.FromHtml("#F2F2F2");
        int rand = cap + 1;
        void Rand(RandLista x, bool aldin)
        {
            for (int i = 0; i < n; i++)
            {
                var cel = ws.Cell(rand, i + 1);
                switch (x.Valori[i])
                {
                    case decimal d:
                        cel.Value = d;
                        cel.Style.NumberFormat.Format = l.Coloane[i].Tip switch
                        {
                            TipColoana.Cod => "0",
                            TipColoana.Lei when d != decimal.Truncate(d) => "#,##0.00",
                            TipColoana.Numar when d != decimal.Truncate(d) => "#,##0.##",
                            _ => "#,##0",
                        };
                        break;
                    case string text:
                        cel.Value = text;
                        break;
                }
            }
            if (aldin)
            {
                ws.Range(rand, 1, rand, n).Style.Font.Bold = true;
            }
            rand++;
        }
        foreach (var g in l.Grupe)
        {
            if (g.Titlu.Length > 0)
            {
                ws.Cell(rand, 1).Value = g.Titlu;
                ws.Range(rand, 1, rand, n).Style.Font.Bold = true;
                ws.Range(rand, 1, rand, n).Style.Fill.BackgroundColor = XLColor.FromHtml("#F2F2F2");
                rand++;
            }
            foreach (var x in g.Randuri)
            {
                Rand(x, aldin: false);
            }
            if (g.Total is { } tg)
            {
                Rand(tg, aldin: true);
            }
        }
        if (l.TotalGeneral is { } total)
        {
            Rand(total, aldin: true);
        }
        ws.SheetView.FreezeRows(cap);
        ws.PageSetup.FitToPages(1, 0);
        if (l.Orizontal)
        {
            ws.PageSetup.PageOrientation = XLPageOrientation.Landscape;
        }
        using var flux = new MemoryStream();
        wb.SaveAs(flux);
        return flux.ToArray();
    }
}

internal static class ListaFormat
{
    public static string Text(ColoanaLista c, object? v) => v switch
    {
        null => "",
        decimal d when c.Tip == TipColoana.Lei => Lei(d, golLaZero: false),
        decimal d when c.Tip == TipColoana.Cod => d.ToString("0", Ro),
        decimal d => d.ToString("#,##0.##", Ro),
        _ => v.ToString() ?? "",
    };
}
