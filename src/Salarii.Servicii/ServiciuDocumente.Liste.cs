using Microsoft.EntityFrameworkCore;
using Salarii.Date;
using Salarii.Domeniu;
using Salarii.Servicii.Contabilitate;
using Salarii.Servicii.Documente;

namespace Salarii.Servicii;

/// <param name="Luni">Lunile care se pot alege, de la cea mai nouă: cele calculate (listele din sume) sau toate (listele de personal).</param>
/// <param name="LocuriMunca">Locurile de muncă din lună, pentru alegere.</param>
public sealed record ListaLunaraDto(ListaLunara Lista, List<DateOnly> Luni, List<string> LocuriMunca, List<string> SurseFinantare);

// Listele lunare (centralizatoarele, concediile medicale, listele de personal): pe ecran, în PDF și în Excel. Fără CNP-uri.
public sealed partial class ServiciuDocumente
{
    public ListaLunaraDto Lista(string cod, DateOnly? luna = null, string? locMunca = null, string? sursa = null, bool centralizat = false)
    {
        if (Tip(cod).DinCalcul)
        {
            var date = SumeLuna.Citeste(db, protectie, luna, "listele lunare");
            var (locuri, surse) = Alegeri(date);
            return new ListaLunaraDto(DinCalcul(cod, date, locMunca, sursa, centralizat), SumeLuna.LuniCalculate(db), locuri, surse);
        }
        var l = LunaPersonal(luna);
        var toti = Angajati(l);
        return new ListaLunaraDto(DinPersonal(cod, l, toti, locMunca, sursa, centralizat),
            [.. db.Luni.AsNoTracking().Select(x => x.Luna).OrderByDescending(x => x)],
            [.. toti.Select(a => (a.OrdineLoc, a.LocMunca)).Distinct().OrderBy(x => x.OrdineLoc, StringComparer.Ordinal)
                .ThenBy(x => x.LocMunca, StringComparer.CurrentCulture).Select(x => x.LocMunca).Distinct()],
            [.. toti.Select(a => a.SursaFinantare).Where(x => x.Length > 0).Distinct().Order(StringComparer.CurrentCulture)]);
    }

    public (string Nume, byte[] Continut) ListaPdf(string cod, DateOnly? luna = null, string? locMunca = null, string? sursa = null, bool centralizat = false)
    {
        var l = Construieste(cod, luna, locMunca, sursa, centralizat);
        return (NumeFisier(l, centralizat, "pdf"), l.Cod == ListeLunare.Prezenta ? FoaiePrezenta.Pdf(l, Antet()) : ListaLunaraPdf.Scrie(l, Antet()));
    }

    public (string Nume, byte[] Continut) ListaExcel(string cod, DateOnly? luna = null, string? locMunca = null, string? sursa = null, bool centralizat = false)
    {
        var l = Construieste(cod, luna, locMunca, sursa, centralizat);
        return (NumeFisier(l, centralizat, "xlsx"), ListaLunaraExcel.Scrie(l, spital.Denumire));
    }

    private static TipLista Tip(string cod) =>
        ListeLunare.Tipuri.FirstOrDefault(t => t.Cod == cod) ?? throw new CerereInvalidaException($"Lista „{cod}” nu există.");

    private ListaLunara Construieste(string cod, DateOnly? luna, string? locMunca, string? sursa, bool centralizat)
    {
        if (Tip(cod).DinCalcul)
        {
            return DinCalcul(cod, SumeLuna.Citeste(db, protectie, luna, "listele lunare"), locMunca, sursa, centralizat);
        }
        var l = LunaPersonal(luna);
        return DinPersonal(cod, l, Angajati(l), locMunca, sursa, centralizat);
    }

    private ListaLunara DinCalcul(string cod, LunaContabila date, string? locMunca, string? sursa, bool centralizat)
    {
        var (contracte, filtru) = Filtreaza(date, locMunca, sursa);
        return cod switch
        {
            ListeLunare.Retineri => ListeLunare.CentralizatorRetineri(date, contracte, filtru, centralizat),
            ListeLunare.Sporuri => ListeLunare.CentralizatorSporuri(date, contracte, filtru, centralizat),
            ListeLunare.ConcediiMedicale => ListeLunare.ListaConcediiMedicale(date, contracte, filtru, centralizat, Certificate()),
            ListeLunare.Concedii => ListeLunare.ListaConcedii(date, contracte, filtru, centralizat, ConcediiLuna(date.Luna)),
            ListeLunare.Garzi => ListeLunare.ListaGarzi(date, contracte, filtru, centralizat),
            ListeLunare.Numerar => ListeLunare.ListaNumerar(date, contracte, filtru, centralizat),
            ListeLunare.Prime => ListeLunare.ListaPrime(date, contracte, filtru, centralizat, PrimeLuna(date.Luna)),
            ListeLunare.FondHandicap => ListeLunare.ListaFondHandicap(date, contracte, filtru, centralizat),
            ListeLunare.Transparenta => Transparenta(date, contracte, filtru),
            _ => throw new CerereInvalidaException($"Lista „{cod}” nu există."),
        };
    }

    private ListaLunara DinPersonal(string cod, DateOnly luna, List<AngajatLista> toti, string? locMunca, string? sursa, bool centralizat)
    {
        var angajati = toti.AsEnumerable();
        var filtru = new List<string>();
        if (!string.IsNullOrWhiteSpace(locMunca))
        {
            angajati = angajati.Where(a => a.LocMunca == locMunca.Trim());
            filtru.Add($"locul de muncă {locMunca.Trim()}");
        }
        if (!string.IsNullOrWhiteSpace(sursa))
        {
            angajati = angajati.Where(a => a.SursaFinantare == sursa.Trim());
            filtru.Add($"sursa de finanțare {sursa.Trim()}");
        }
        var lista = angajati.ToList();
        string text = filtru.Count == 0 ? "Tot spitalul" : "Doar " + string.Join(", ", filtru);
        return cod switch
        {
            ListeLunare.Personal => ListeLunare.AngajatiPeLocuri(luna, lista, text, centralizat),
            ListeLunare.Miscari => ListeLunare.AngajatiSiPlecati(luna, lista, text),
            ListeLunare.Handicap => ListeLunare.PersoaneCuHandicap(luna, lista, text, centralizat),
            ListeLunare.Vechime => ListeLunare.TreceriVechime(luna, TreceriVechime(luna, lista), text),
            ListeLunare.Prezenta => Prezenta(luna, lista, text),
            _ => throw new CerereInvalidaException($"Lista „{cod}” nu există."),
        };
    }

    /// <summary>Luna aleasă pentru listele de personal; fără alegere, luna de lucru.</summary>
    private DateOnly LunaPersonal(DateOnly? luna) =>
        luna is { } l ? LuniSpital.PrimaZiDinLuna(l) : new LuniSpital(db).LunaDeLucru();

    /// <summary>
    /// Contractele care au o zi în lună sau care au început sau s-au încheiat în ea, cu încadrarea de la sfârșitul lunii
    /// (sau din ultima zi de contract).
    /// </summary>
    private List<AngajatLista> Angajati(DateOnly luna)
    {
        var sfarsit = LuniSpital.Sfarsit(luna);
        var contracte = db.Contracte.AsNoTracking().Include(c => c.Incadrari)
            .Where(c => (c.DataAngajare == null || c.DataAngajare <= sfarsit) && (c.DataIncetare == null || c.DataIncetare >= luna))
            .ToList();
        var persoane = db.Persoane.AsNoTracking().Select(p => new { p.Id, p.Nume, p.Prenume, p.GradHandicapId }).ToDictionary(p => p.Id);
        var locuri = db.LocuriMunca.AsNoTracking().ToDictionary(x => x.Id, x => (Denumire: x.Denumire.Trim(), x.Ordine));
        var grade = db.GradeHandicap.AsNoTracking().ToDictionary(g => g.Id, g => Text.Prima(g.Denumire.Trim()));
        return contracte.Select(c =>
        {
            var data = c.DataIncetare is { } inc && inc < sfarsit ? inc : sfarsit;
            var incadrare = LuniSpital.IncadrareLa(c, data) ?? c.Incadrari.OrderBy(i => i.ValabilDeLa).LastOrDefault();
            var loc = incadrare?.LocMuncaId is { } idl && locuri.TryGetValue(idl, out var x) ? x : ("Fără loc de muncă", "~");
            var p = persoane.GetValueOrDefault(c.PersoanaId);
            string grad = p?.GradHandicapId is { } g && grade.TryGetValue(g, out var dg) ? dg : "";
            bool activ = (c.DataAngajare == null || c.DataAngajare <= sfarsit) && (c.DataIncetare == null || c.DataIncetare >= luna);
            return new AngajatLista(c.Marca, p is null ? "" : $"{p.Nume.Trim()} {p.Prenume.Trim()}".Trim(), incadrare?.DenumireFunctie.Trim() ?? "",
                loc.Item1, loc.Item2, c.SursaFinantare.Trim(), c.DataAngajare, c.DataIncetare, activ, grad);
        }).ToList();
    }

    /// <summary>Concediile care ating luna, după marcă, cu felul pe scurt (pentru lista concediilor).</summary>
    private Func<long, IReadOnlyList<PerioadaConcediuLista>> ConcediiLuna(DateOnly luna)
    {
        var sfarsit = LuniSpital.Sfarsit(luna);
        var marci = db.Contracte.AsNoTracking().ToDictionary(c => c.Id, c => c.Marca);
        var tipuri = db.TipuriConcediu.AsNoTracking().ToDictionary(t => t.Id);
        string Fel(long tip) => tipuri.GetValueOrDefault(tip) switch
        {
            { Categorie: CategorieConcediu.Odihna } => "odihnă",
            { Categorie: CategorieConcediu.Evenimente } => "evenimente",
            { Categorie: CategorieConcediu.FaraPlata } => "fără plată",
            { Categorie: CategorieConcediu.ZiLiberCopilScoala } => "zi liberă copii",
            { } t => Text.Prima(t.Denumire.Trim()).ToLower(Ro),
            null => "",
        };
        var dupa = db.Concedii.AsNoTracking().Where(k => k.DeLa != null && k.DeLa <= sfarsit && (k.PanaLa ?? k.DeLa) >= luna).AsEnumerable()
            .Where(k => marci.ContainsKey(k.ContractId))
            .GroupBy(k => marci[k.ContractId])
            .ToDictionary(g => g.Key, g => (IReadOnlyList<PerioadaConcediuLista>)
                [.. g.Select(k => new PerioadaConcediuLista(k.DeLa!.Value, k.PanaLa ?? k.DeLa!.Value, Fel(k.TipConcediuId)))]);
        return marca => dupa.GetValueOrDefault(marca) ?? [];
    }

    /// <summary>Primele introduse în lună, după marcă, cu denumirea tipului.</summary>
    private Func<long, IReadOnlyList<(string Fel, decimal Valoare)>> PrimeLuna(DateOnly luna)
    {
        var sfarsit = LuniSpital.Sfarsit(luna);
        var marci = db.Contracte.AsNoTracking().ToDictionary(c => c.Id, c => c.Marca);
        var tipuri = db.TipuriPrima.AsNoTracking().ToDictionary(t => t.Id, t => Text.Prima(t.Denumire.Trim()));
        var dupa = db.Prime.AsNoTracking().Where(p => p.Data >= luna && p.Data <= sfarsit).AsEnumerable()
            .Where(p => marci.ContainsKey(p.ContractId))
            .GroupBy(p => marci[p.ContractId])
            .ToDictionary(g => g.Key, g => (IReadOnlyList<(string, decimal)>)
                [.. g.Select(p => (p.TipPrimaId is { } t && tipuri.TryGetValue(t, out var d) && d.Length > 0 ? d : "Primă fără tip", p.Valoare))]);
        return marca => dupa.GetValueOrDefault(marca) ?? [];
    }

    /// <summary>
    /// Cine intră în lună într-o tranșă nouă de vechime: vechimea lunii (din rândul lunii) are exact anii de început ai unei
    /// tranșe valabile în lună, fără luni (ca în programul vechi).
    /// </summary>
    private List<VechimeLista> TreceriVechime(DateOnly luna, List<AngajatLista> angajati)
    {
        var transe = db.GrilaVechime.AsNoTracking().Where(t => t.ValabilDeLa <= luna && (t.ValabilPanaLa == null || t.ValabilPanaLa >= luna))
            .OrderBy(t => t.AniDeLa).ToList();
        var gradatii = db.Gradatii.AsNoTracking().ToDictionary(g => g.Id, g => g.Denumire.Trim());
        string Transa(TransaVechime t) =>
            string.Join(", ", new[] { gradatii.GetValueOrDefault(t.GradatieId, ""), t.Procent > 0 ? $"spor {t.Procent.ToString("0.##", Ro)}%" : "" }
                .Where(x => x.Length > 0)) is { Length: > 0 } text ? text : $"de la {t.AniDeLa} ani";
        var marci = angajati.ToDictionary(a => a.Marca);
        var vechimi = db.ValoriLuna.AsNoTracking().Where(v => v.Luna == luna && v.Activ && v.VechimeLuni == 0 && v.VechimeAni > 0)
            .Join(db.Contracte, v => v.ContractId, c => c.Id, (v, c) => new { c.Marca, v.VechimeAni }).ToList();
        var rezultat = new List<VechimeLista>();
        foreach (var v in vechimi)
        {
            int i = transe.FindIndex(t => t.AniDeLa == v.VechimeAni);
            if (i > 0 && marci.TryGetValue(v.Marca, out var a))
            {
                rezultat.Add(new VechimeLista(a, v.VechimeAni, Transa(transe[i - 1]), Transa(transe[i])));
            }
        }
        return rezultat;
    }

    private ListaLunara Prezenta(DateOnly luna, List<AngajatLista> angajati, string filtru)
    {
        var libere = ZileLibere(luna);
        return FoaiePrezenta.Lista(luna, RanduriPrezenta(luna, angajati, libere), libere, filtru);
    }

    /// <summary>Zilele libere ale lunii (numărul zilei), din calendarul spitalului; o zi lipsă din calendar e liberă dacă e la sfârșit de săptămână.</summary>
    private HashSet<int> ZileLibere(DateOnly luna)
    {
        var sfarsit = LuniSpital.Sfarsit(luna);
        var calendar = db.Calendar.AsNoTracking().Where(z => z.Data >= luna && z.Data <= sfarsit).ToDictionary(z => z.Data, z => z.Lucratoare);
        return [.. Enumerable.Range(1, sfarsit.Day).Where(d =>
        {
            var zi = new DateOnly(luna.Year, luna.Month, d);
            return calendar.TryGetValue(zi, out var lucratoare) ? !lucratoare : zi.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
        })];
    }

    /// <summary>
    /// Rândurile foii de prezență: angajații activi în lună (fără contractele de gărzi), cu ce se știe deja despre fiecare zi:
    /// „–” în afara contractului, „CM” pe toate zilele unui certificat medical, iar codul concediului în zilele lucrătoare ale lui.
    /// </summary>
    private List<RandPrezenta> RanduriPrezenta(DateOnly luna, List<AngajatLista> angajati, HashSet<int> libere)
    {
        var sfarsit = LuniSpital.Sfarsit(luna);
        var contracte = db.Contracte.AsNoTracking().Select(c => new { c.Id, c.Marca, c.TipContract }).ToList();
        var deGarzi = contracte.Where(c => c.TipContract.Contains("GARZI", StringComparison.OrdinalIgnoreCase)).Select(c => c.Marca).ToHashSet();
        var marci = contracte.ToDictionary(c => c.Id, c => c.Marca);
        var tipuri = db.TipuriConcediu.AsNoTracking().ToDictionary(t => t.Id, t => t.Categorie);
        var concedii = db.Concedii.AsNoTracking().Where(k => k.DeLa != null && k.DeLa <= sfarsit && (k.PanaLa ?? k.DeLa) >= luna).AsEnumerable()
            .Where(k => marci.ContainsKey(k.ContractId)).ToLookup(k => marci[k.ContractId]);
        var medicale = db.CertificateMedicale.AsNoTracking().Where(m => m.DeLa != null && m.PanaLa != null && m.DeLa <= sfarsit && m.PanaLa >= luna)
            .AsEnumerable().Where(m => marci.ContainsKey(m.ContractId)).ToLookup(m => marci[m.ContractId]);
        string Cod(long tip) => tipuri.GetValueOrDefault(tip) switch
        {
            CategorieConcediu.Odihna => "CO",
            CategorieConcediu.FaraPlata => "CFS",
            CategorieConcediu.Evenimente => "EV",
            CategorieConcediu.ZiLiberCopilScoala => "ZL",
            _ => "C",
        };
        return [.. angajati.Where(a => a.Activ && !deGarzi.Contains(a.Marca)).Select(a => new RandPrezenta(a, [.. Enumerable.Range(1, sfarsit.Day).Select(d =>
        {
            var zi = new DateOnly(luna.Year, luna.Month, d);
            if ((a.DataAngajare is { } an && zi < an) || (a.DataIncetare is { } inc && zi > inc))
            {
                return "–";
            }
            if (medicale[a.Marca].Any(m => zi >= m.DeLa && zi <= m.PanaLa))
            {
                return "CM";
            }
            var k = concedii[a.Marca].FirstOrDefault(k => zi >= k.DeLa && zi <= (k.PanaLa ?? k.DeLa));
            return k is not null && !libere.Contains(d) ? Cod(k.TipConcediuId) : "";
        })]))];
    }

    /// <summary>Certificatele medicale după marcă și identificatorul folosit de calcul (cel vechi, la cele importate).</summary>
    private Func<long, long, CertificatLista?> Certificate()
    {
        var marci = db.Contracte.AsNoTracking().ToDictionary(c => c.Id, c => c.Marca);
        var tipuri = db.TipuriConcediuMedical.AsNoTracking().ToDictionary(t => t.Id, t => t.Denumire.Trim());
        var dupa = db.CertificateMedicale.AsNoTracking().AsEnumerable()
            .Where(c => marci.ContainsKey(c.ContractId))
            .GroupBy(c => (Marca: marci[c.ContractId], Id: ConversieMotor.IdCertificat(c)))
            .ToDictionary(g => g.Key, g =>
            {
                var c = g.First();
                string tip = c.TipConcediuMedicalId is { } t && tipuri.TryGetValue(t, out var d) ? Text.Prima(d) : "";
                return new CertificatLista($"{c.Seria.Trim()} {c.Numar.Trim()}".Trim(), c.DeLa, c.PanaLa, tip);
            });
        // O lună calculată înainte ca certificatele noi să aibă număr cu minus le are cu plus.
        return (marca, id) => dupa.GetValueOrDefault((marca, id)) ?? (id > 0 ? dupa.GetValueOrDefault((marca, -id)) : null);
    }

    private static string NumeFisier(ListaLunara l, bool centralizat, string extensie) =>
        $"{char.ToUpperInvariant(l.Cod[0])}{l.Cod[1..].Replace('-', '_')}{(centralizat ? "_centralizat" : "")}_{l.Luna:yyyy}_{l.Luna:MM}.{extensie}";
}
