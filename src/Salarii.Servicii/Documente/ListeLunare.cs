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
/// <param name="Umbrita">Coloana se arată umbrită (zilele libere din foaia de prezență).</param>
public sealed record ColoanaLista(string Titlu, TipColoana Tip, double Latime, bool Umbrita = false);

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

/// <summary>Un concediu care atinge luna, pentru lista concediilor (felul pe scurt: „odihnă”, „fără plată” …).</summary>
public sealed record PerioadaConcediuLista(DateOnly DeLa, DateOnly PanaLa, string Fel);

/// <summary>
/// Un angajat care intră în luna aceasta într-o tranșă nouă de vechime, cu tranșa de dinainte și cea nouă (gradația și,
/// dacă există, procentul sporului de vechime).
/// </summary>
public sealed record VechimeLista(AngajatLista Angajat, int Ani, string Inainte, string Nou);

public static class ListeLunare
{
    public const string Retineri = "retineri";
    public const string Sporuri = "sporuri";
    public const string ConcediiMedicale = "concedii-medicale";
    public const string Personal = "personal";
    public const string Miscari = "angajati-plecati";
    public const string Handicap = "handicap";
    public const string Concedii = "concedii";
    public const string Garzi = "garzi";
    public const string Prime = "prime";
    public const string Vechime = "vechime";
    public const string Prezenta = "prezenta";
    public const string FondHandicap = "fond-handicap";
    public const string Transparenta = "transparenta";
    public const string Numerar = "numerar";

    public static readonly IReadOnlyList<TipLista> Tipuri =
    [
        new(Retineri, "Centralizatorul reținerilor", "Reținerile lunii pe feluri (avansuri, sindicat, popriri, CAR …), cu angajații fiecăreia.", true),
        new(Sporuri, "Centralizatorul sporurilor", "Sporurile plătite în lună pe feluri (vechime, condiții, conducere …), cu angajații fiecăruia.", true),
        new(ConcediiMedicale, "Concediile medicale", "Certificatele medicale plătite în lună, pe locuri de muncă, cu partea spitalului și cea din FNUASS.", true),
        new(Concedii, "Concediile de odihnă și celelalte concedii", "Zilele și indemnizațiile de concediu de odihnă, concediile pentru evenimente (cu zilele libere pentru copii) și zilele fără plată, cu perioadele lor.", true),
        new(Garzi, "Gărzile", "Gărzile plătite în lună: numărul lor, orele și suma, pe locuri de muncă.", true),
        new(Prime, "Primele și premiile", "Primele și premiile lunii pe feluri, cu angajații fiecăruia.", true),
        new(Numerar, "Plata în numerar", "Cei care primesc restul de plată în numerar (fără card), pe locuri de muncă, cu suma și locul pentru semnătura de primire (statul pentru casierie).", true),
        new(FondHandicap, "Vărsământul pentru persoanele cu handicap", "Numărul mediu de angajați al lunii, cât a contat fiecare angajat, locurile pentru persoane cu handicap neocupate și suma de plătit (D100, obligația 810).", true),
        new(Personal, "Angajații pe locuri de muncă", "Angajații activi în lună, pe locuri de muncă, cu funcția și data angajării.", true, DinCalcul: false),
        new(Miscari, "Angajați și plecați", "Cine a fost angajat și cine a plecat în lună.", false, DinCalcul: false),
        new(Handicap, "Persoanele cu handicap", "Angajații activi cu grad de handicap, pe grade.", true, DinCalcul: false),
        new(Transparenta, "Transparența veniturilor salariale", "Lista funcțiilor, de publicat pe 31 martie și 30 septembrie (Legea 153/2017 art. 33): salariul de bază, sporurile și celelalte drepturi, cu temeiul legal. Fără nume.", false),
        new(Prezenta, "Foaia colectivă de prezență", "Foaia de pontaj pe zile a fiecărui loc de muncă, de completat la secție. Zilele libere sunt umbrite, iar concediile deja introduse sunt trecute.", false, DinCalcul: false),
        new(Vechime, "Trecerea la o tranșă nouă de vechime", "Angajații care împlinesc în lună anii unei tranșe noi de vechime, cu procentul vechi și cel nou.", false, DinCalcul: false),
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

    /// <summary>
    /// Vărsământul pentru persoanele cu handicap neîncadrate (programul vechi: „Personal - Fond handicap”, rap_fondhandicap):
    /// cât a contat fiecare contract în numărul mediu de angajați (zilele și zilele înmulțite cu norma) și partea lui din
    /// vărsământ, pe angajații cu handicap și ceilalți; la sfârșit, socoteala lunii pentru tot spitalul. Centralizat, doar
    /// socoteala.
    /// </summary>
    public static ListaLunara ListaFondHandicap(LunaContabila luna, IReadOnlyList<ContractLuna> contracte, string filtru, bool centralizat)
    {
        var f = luna.FondHandicap ?? throw new Salarii.Domeniu.CerereInvalidaException(
            "Lipsesc parametrii vărsământului pentru persoanele cu handicap (Setări, Parametri legali).");
        var randuri = f.Randuri.ToDictionary(r => r.Marca);
        List<ColoanaLista> coloane =
        [
            new("Marca", TipColoana.Cod, 16), new("Numele", TipColoana.Text, 66), new("Locul de muncă", TipColoana.Text, 46),
            new("Zile", TipColoana.Numar, 16), new("Zile × normă", TipColoana.Numar, 20), new("Partea din vărsământ", TipColoana.Lei, 22),
        ];
        var grupe = new List<GrupaLista>();
        if (!centralizat)
        {
            var numarate = contracte.Where(c => randuri.ContainsKey(c.Marca)).ToList();
            foreach (var (titlu, cuHandicap) in new[] { ("Angajații cu handicap", true), ("Ceilalți angajați", false) })
            {
                var dinGrupa = numarate.Where(c => randuri[c.Marca].CuHandicap == cuHandicap).ToList();
                if (dinGrupa.Count == 0)
                {
                    continue;
                }
                var rr = dinGrupa.Select(c => new RandLista([(decimal)c.Marca, c.Nume, c.LocMunca, (decimal)randuri[c.Marca].Zile,
                    randuri[c.Marca].ZileNorma, c.Angajator.FondHandicap])).ToList();
                grupe.Add(new GrupaLista(titlu, rr, new RandLista([null, $"Total {LiteraMica(titlu)} ({Angajati(rr.Count)})", null, null,
                    dinGrupa.Sum(c => randuri[c.Marca].ZileNorma), dinGrupa.Sum(c => c.Angajator.FondHandicap)])));
            }
        }
        var p = f.Parametri;
        string Numar(decimal x) => x.ToString("#,##0.##", Ro);
        RandLista Socoteala(string text, decimal? valoare, decimal? lei = null) => new([null, text, null, null, valoare, lei]);
        var socoteala = new List<RandLista>
        {
            Socoteala("Zilele numărate înmulțite cu norma, ale tuturor angajaților", f.Randuri.Sum(r => r.ZileNorma)),
            Socoteala($"Numărul mediu de angajați (împărțit la cele {f.ZileLuna} de zile ale lunii)", f.NumarMediuAngajati),
            Socoteala("Numărul mediu al angajaților cu handicap", f.NumarMediuCuHandicap),
        };
        if (f.SubPrag)
        {
            socoteala.Add(Socoteala($"Sub {Numar(p.PragAngajati)} de angajați: spitalul nu are obligația", null, 0));
        }
        else
        {
            socoteala.Add(Socoteala($"Locuri obligatorii pentru persoane cu handicap ({Numar(p.ProcentAngajati)}%)", f.LocuriObligatorii));
            socoteala.Add(Socoteala("Locuri neocupate", f.LocuriNeocupate));
            socoteala.Add(Socoteala($"De plată: locurile neocupate × {Numar(p.ProcentSalariuMinim)}% din salariul minim de " +
                $"{Numar(p.SalariuMinim)} lei", null, f.Suma));
        }
        grupe.Add(new GrupaLista("Socoteala lunii (tot spitalul)", socoteala, null));
        return new ListaLunara(FondHandicap, "Vărsământul pentru persoanele cu handicap neîncadrate", luna.Luna, luna.DataCalcul, filtru,
            coloane, grupe, new RandLista([null, "VĂRSĂMÂNTUL LUNII (D100, obligația 810)", null, null, null, f.Suma]));
    }

    /// <summary>
    /// Concediile din lună (programul vechi: „Concedii”, rap_co.scx), din calculul păstrat: zilele și indemnizația de odihnă,
    /// concediile pentru evenimente (cu zilele libere pentru copii) și zilele fără plată, cu perioadele introduse. Pe locuri
    /// de muncă; centralizat, totalurile fiecărui loc.
    /// </summary>
    /// <param name="perioade">Concediile unui angajat care ating luna (după marcă).</param>
    public static ListaLunara ListaConcedii(LunaContabila luna, IReadOnlyList<ContractLuna> contracte, string filtru, bool centralizat,
        Func<long, IReadOnlyList<PerioadaConcediuLista>> perioade)
    {
        var prima = luna.Luna;
        var ultima = prima.AddMonths(1).AddDays(-1);
        var cu = contracte.Where(c => c.Rezultat is var r && (r.ZileConcediuOdihna + r.ZileEvenimente + r.ZileLibereCopii + r.ZileFaraPlata != 0
            || r.IndemnizatieCO != 0 || r.ValoareEvenimente + r.ValoareZileLibereCopii != 0)).ToList();
        static object?[] Sume(IReadOnlyCollection<ContractLuna> x) =>
        [
            (decimal)x.Sum(c => c.Rezultat.ZileConcediuOdihna), x.Sum(c => c.Rezultat.IndemnizatieCO),
            (decimal)x.Sum(c => c.Rezultat.ZileEvenimente + c.Rezultat.ZileLibereCopii),
            x.Sum(c => c.Rezultat.ValoareEvenimente + c.Rezultat.ValoareZileLibereCopii), (decimal)x.Sum(c => c.Rezultat.ZileFaraPlata),
        ];
        List<ColoanaLista> sume =
        [
            new("Zile odihnă", TipColoana.Numar, 20), new("Lei odihnă", TipColoana.Lei, 24), new("Zile evenimente", TipColoana.Numar, 24),
            new("Lei evenimente", TipColoana.Lei, 24), new("Zile fără plată", TipColoana.Numar, 22),
        ];
        var peLoc = cu.GroupBy(c => (c.OrdineLoc, c.LocMunca)).OrderBy(g => g.Key.OrdineLoc, StringComparer.Ordinal)
            .ThenBy(g => g.Key.LocMunca, Alfabetic).ToList();
        if (centralizat)
        {
            return new ListaLunara(Concedii, "Concediile (centralizat)", luna.Luna, luna.DataCalcul, filtru,
                [new("Locul de muncă", TipColoana.Text, 100), new("Angajați", TipColoana.Numar, 20), .. sume],
                [new GrupaLista("", [.. peLoc.Select(g => new RandLista([g.Key.LocMunca, (decimal)g.Count(), .. Sume([.. g])]))], null)],
                new RandLista(["TOTAL", (decimal)cu.Count, .. Sume(cu)]), Orizontal: true);
        }
        string Perioade(long marca) => string.Join("; ", perioade(marca)
            .Where(p => p.DeLa <= ultima && p.PanaLa >= prima).OrderBy(p => p.DeLa)
            .Select(p =>
            {
                var (de, pana) = (p.DeLa < prima ? prima : p.DeLa, p.PanaLa > ultima ? ultima : p.PanaLa);
                return (de == pana ? $"{de:dd.MM}" : $"{de:dd.MM}–{pana:dd.MM}") + $" {p.Fel}";
            }));
        var grupe = peLoc.Select(g =>
        {
            var lista = g.OrderBy(c => c.Nume, Alfabetic).ThenBy(c => c.Marca).ToList();
            var randuri = lista.Select(c => new RandLista([(decimal)c.Marca, c.Nume, Perioade(c.Marca), .. Sume([c])])).ToList();
            return new GrupaLista(g.Key.LocMunca, randuri, new RandLista([null, $"Total {g.Key.LocMunca}", Angajati(lista.Count), .. Sume(lista)]));
        }).ToList();
        return new ListaLunara(Concedii, "Concediile", luna.Luna, luna.DataCalcul, filtru,
            [new("Marca", TipColoana.Cod, 14), new("Numele", TipColoana.Text, 56), new("Perioadele în lună", TipColoana.Text, 88), .. sume],
            grupe, new RandLista([null, "TOTAL GENERAL", Angajati(cu.Count), .. Sume(cu)]), Orizontal: true);
    }

    /// <summary>
    /// Gărzile plătite în lună (programul vechi: „Gărzi angajați”, rap_garziangajati.scx), din calculul păstrat: numărul de
    /// gărzi, orele și suma fiecărui angajat, pe locuri de muncă; centralizat, totalurile fiecărui loc.
    /// </summary>
    public static ListaLunara ListaGarzi(LunaContabila luna, IReadOnlyList<ContractLuna> contracte, string filtru, bool centralizat)
    {
        var cu = contracte.Where(c => c.Rezultat.Garzi != 0 || c.Rezultat.GarziCalculate.Count > 0).ToList();
        static object?[] Sume(IReadOnlyCollection<ContractLuna> x) =>
        [
            (decimal)x.Sum(c => c.Rezultat.GarziCalculate.Count), x.Sum(c => c.Rezultat.GarziCalculate.Sum(g => g.NrOre)), x.Sum(c => c.Rezultat.Garzi),
        ];
        List<ColoanaLista> sume = [new("Gărzi", TipColoana.Numar, 18), new("Ore", TipColoana.Numar, 22), new("Lei", TipColoana.Lei, 30)];
        var peLoc = cu.GroupBy(c => (c.OrdineLoc, c.LocMunca)).OrderBy(g => g.Key.OrdineLoc, StringComparer.Ordinal)
            .ThenBy(g => g.Key.LocMunca, Alfabetic).ToList();
        if (centralizat)
        {
            return new ListaLunara(Garzi, "Gărzile (centralizat)", luna.Luna, luna.DataCalcul, filtru,
                [new("Locul de muncă", TipColoana.Text, 96), new("Angajați", TipColoana.Numar, 20), .. sume],
                [new GrupaLista("", [.. peLoc.Select(g => new RandLista([g.Key.LocMunca, (decimal)g.Count(), .. Sume([.. g])]))], null)],
                new RandLista(["TOTAL", (decimal)cu.Count, .. Sume(cu)]));
        }
        var grupe = peLoc.Select(g =>
        {
            var lista = g.OrderBy(c => c.Nume, Alfabetic).ThenBy(c => c.Marca).ToList();
            var randuri = lista.Select(c => new RandLista([(decimal)c.Marca, c.Nume, .. Sume([c])])).ToList();
            return new GrupaLista(g.Key.LocMunca, randuri, new RandLista([null, $"Total {g.Key.LocMunca} ({Angajati(lista.Count)})", .. Sume(lista)]));
        }).ToList();
        return new ListaLunara(Garzi, "Gărzile", luna.Luna, luna.DataCalcul, filtru,
            [new("Marca", TipColoana.Cod, 16), new("Numele", TipColoana.Text, 90), .. sume],
            grupe, new RandLista([null, $"TOTAL GENERAL ({Angajati(cu.Count)})", .. Sume(cu)]));
    }

    /// <summary>
    /// Plata în numerar (auditul, D9 / BANCA-5): restul de plată al celor fără card, din calculul păstrat (aceeași sumă ca în
    /// statul de plată), pe locuri de muncă, cu coloana pentru semnătura de primire, ca statul pentru casierie.
    /// </summary>
    public static ListaLunara ListaNumerar(LunaContabila luna, IReadOnlyList<ContractLuna> contracte, string filtru, bool centralizat)
    {
        var cu = contracte.Where(c => c.Rezultat.Plata.RestPlata != 0).ToList();
        var peLoc = cu.GroupBy(c => (c.OrdineLoc, c.LocMunca)).OrderBy(g => g.Key.OrdineLoc, StringComparer.Ordinal)
            .ThenBy(g => g.Key.LocMunca, Alfabetic).ToList();
        static decimal Suma(IEnumerable<ContractLuna> x) => x.Sum(c => c.Rezultat.Plata.RestPlata);
        if (centralizat)
        {
            return new ListaLunara(Numerar, "Plata în numerar (centralizat)", luna.Luna, luna.DataCalcul, filtru,
                [new("Locul de muncă", TipColoana.Text, 116), new("Angajați", TipColoana.Numar, 30), new("Lei", TipColoana.Lei, 40)],
                [new GrupaLista("", [.. peLoc.Select(g => new RandLista([g.Key.LocMunca, (decimal)g.Count(), Suma(g)]))], null)],
                new RandLista(["TOTAL", (decimal)cu.Count, Suma(cu)]));
        }
        var grupe = peLoc.Select(g =>
        {
            var lista = g.OrderBy(c => c.Nume, Alfabetic).ThenBy(c => c.Marca).ToList();
            var randuri = lista.Select(c => new RandLista([(decimal)c.Marca, c.Nume, c.Rezultat.Plata.RestPlata, null])).ToList();
            return new GrupaLista(g.Key.LocMunca, randuri, new RandLista([null, $"Total {g.Key.LocMunca} ({Angajati(lista.Count)})", Suma(lista), null]));
        }).ToList();
        return new ListaLunara(Numerar, "Plata în numerar", luna.Luna, luna.DataCalcul, filtru,
            [new("Marca", TipColoana.Cod, 16), new("Numele", TipColoana.Text, 80), new("Suma (lei)", TipColoana.Lei, 30), new("Semnătura", TipColoana.Text, 60)],
            grupe, new RandLista([null, $"TOTAL GENERAL ({Angajati(cu.Count)})", Suma(cu), null]));
    }

    /// <summary>
    /// Primele și premiile lunii (programul vechi: „Prime angajați”, lista_prime.scx), din calculul păstrat, pe feluri:
    /// fiecare tip de primă introdus în lună și premiile; ce nu se regăsește pe tipuri (prima veche de pe fișă) la „Alte
    /// prime”, ca totalul să fie cel din statul de plată.
    /// </summary>
    /// <param name="prime">Primele introduse ale unui angajat în lună, cu denumirea tipului (după marcă).</param>
    public static ListaLunara ListaPrime(LunaContabila luna, IReadOnlyList<ContractLuna> contracte, string filtru, bool centralizat,
        Func<long, IReadOnlyList<(string Fel, decimal Valoare)>> prime)
    {
        var sume = new List<(string Fel, ContractLuna Contract, decimal Suma)>();
        foreach (var c in contracte)
        {
            decimal puse = 0;
            foreach (var (fel, valoare) in prime(c.Marca))
            {
                if (valoare != 0)
                {
                    sume.Add((fel, c, valoare));
                    puse += valoare;
                }
            }
            if (c.Rezultat.Prime - puse != 0)
            {
                sume.Add(("Alte prime", c, c.Rezultat.Prime - puse));
            }
            if (c.Rezultat.Premii != 0)
            {
                sume.Add(("Premii", c, c.Rezultat.Premii));
            }
        }
        return PeFeluri(Prime, "Primele și premiile", luna, filtru, sume, centralizat);
    }

    /// <summary>
    /// Angajații care intră în luna aceasta într-o tranșă nouă de vechime (programul vechi: „Angajați care au schimbat sporul
    /// de vechime”, rap_sp_vechime.scx): vechimea lunii are exact anii de început ai unei tranșe, fără luni. Cu tranșa de
    /// dinainte și cea nouă: la spitalele publice, gradația (salariul se schimbă din „Verificarea încadrării”).
    /// </summary>
    public static ListaLunara TreceriVechime(DateOnly luna, IReadOnlyList<VechimeLista> angajati, string filtru)
    {
        var randuri = angajati.OrderBy(a => a.Angajat.OrdineLoc, StringComparer.Ordinal).ThenBy(a => a.Angajat.LocMunca, Alfabetic)
            .ThenBy(a => a.Angajat.Nume, Alfabetic)
            .Select(a => new RandLista([(decimal)a.Angajat.Marca, a.Angajat.Nume, a.Angajat.Functie, a.Angajat.LocMunca,
                $"{a.Ani} ani", a.Inainte, a.Nou])).ToList();
        return new ListaLunara(Vechime, "Trecerea la o tranșă nouă de vechime", luna, null, filtru,
            [new("Marca", TipColoana.Cod, 14), new("Numele", TipColoana.Text, 60), new("Funcția", TipColoana.Text, 60),
             new("Locul de muncă", TipColoana.Text, 46), new("Vechimea", TipColoana.Text, 20), new("Înainte", TipColoana.Text, 36),
             new("Acum", TipColoana.Text, 36)],
            [new GrupaLista("", randuri, null)], new RandLista([null, "TOTAL", Angajati(randuri.Count), null, null, null, null]), Orizontal: true);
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
            ws.Column(i + 1).Width = Math.Max(l.Coloane[i].Latime < 6 ? 4 : 8, l.Coloane[i].Latime / 2.2);
        }
        ws.Range(cap, 1, cap, n).Style.Font.Bold = true;
        ws.Range(cap, 1, cap, n).Style.Fill.BackgroundColor = XLColor.FromHtml("#F2F2F2");
        int rand = cap + 1;
        var umbrite = Enumerable.Range(0, n).Where(i => l.Coloane[i].Umbrita).ToList();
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
                        if (text.Contains('\n'))
                        {
                            cel.Style.Alignment.WrapText = true;
                            ws.Row(rand).Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;
                        }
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
        foreach (int i in umbrite)
        {
            ws.Range(cap, i + 1, Math.Max(cap, rand - 1), i + 1).Style.Fill.BackgroundColor = XLColor.FromHtml("#E1E1E1");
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
