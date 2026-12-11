using Microsoft.EntityFrameworkCore;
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
        return (NumeFisier(l, centralizat, "pdf"), ListaLunaraPdf.Scrie(l, Antet()));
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
            _ => throw new CerereInvalidaException($"Lista „{cod}” nu există."),
        };
    }

    private static ListaLunara DinPersonal(string cod, DateOnly luna, List<AngajatLista> toti, string? locMunca, string? sursa, bool centralizat)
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

    /// <summary>Certificatele medicale după marcă și identificatorul folosit de calcul (cel vechi, la cele importate).</summary>
    private Func<long, long, CertificatLista?> Certificate()
    {
        var marci = db.Contracte.AsNoTracking().ToDictionary(c => c.Id, c => c.Marca);
        var tipuri = db.TipuriConcediuMedical.AsNoTracking().ToDictionary(t => t.Id, t => t.Denumire.Trim());
        var dupa = db.CertificateMedicale.AsNoTracking().AsEnumerable()
            .Where(c => marci.ContainsKey(c.ContractId))
            .GroupBy(c => (Marca: marci[c.ContractId], Id: c.IdVechi ?? c.Id))
            .ToDictionary(g => g.Key, g =>
            {
                var c = g.First();
                string tip = c.TipConcediuMedicalId is { } t && tipuri.TryGetValue(t, out var d) ? Text.Prima(d) : "";
                return new CertificatLista($"{c.Seria.Trim()} {c.Numar.Trim()}".Trim(), c.DeLa, c.PanaLa, tip);
            });
        return (marca, id) => dupa.GetValueOrDefault((marca, id));
    }

    private static string NumeFisier(ListaLunara l, bool centralizat, string extensie) =>
        $"{char.ToUpperInvariant(l.Cod[0])}{l.Cod[1..].Replace('-', '_')}{(centralizat ? "_centralizat" : "")}_{l.Luna:yyyy}_{l.Luna:MM}.{extensie}";
}
