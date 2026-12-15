using Microsoft.EntityFrameworkCore;
using Salarii.Date;
using Salarii.Domeniu;

namespace Salarii.Servicii;

// Indexarea salariilor tarifare (fereastra „Indexare salarii tarifare” din programul vechi, indexari.scx): de la o dată,
// salariul tarifar al angajaților aleși crește cu un procent sau cu o sumă. Fiecare primește o perioadă nouă de salariu
// (cea veche se încheie în ziua dinainte), ca la o schimbare de salariu din fișă; încadrarea și salariul din martie 2018
// (baza gărzilor) nu se schimbă. Salariul nou se rotunjește în sus, la leu întreg (în favoarea angajatului), ca în
// programul vechi. Programul vechi îi lăsa deoparte pe cei cu un salariu nou de după dată și pe cei suspendați sau în
// concediu de creștere a copilului la acea dată; aici aceștia din urmă apar în listă, nebifați, și se pot alege.
// La cerere, cu aceeași creștere și aceeași rotunjire, se indexează și salariile funcțiilor din nomenclator (salariile pe
// gradații, folosite la verificarea încadrării): toate funcțiile sau doar cea aleasă. Ele nu au dată: valoarea nouă se
// folosește de acum. Programul vechi nu le schimba la indexare.

/// <param name="Procent">Creșterea în procente (ex. 5 sau 2,5); sau</param>
/// <param name="Suma">creșterea în lei întregi, aceeași pentru toți.</param>
/// <param name="LocMuncaId">Doar angajații unui loc de muncă (gol = toți).</param>
/// <param name="FunctieId">Doar angajații unei funcții (gol = toate).</param>
/// <param name="SiFunctiile">Se indexează și salariile funcțiilor din nomenclator (toate sau doar <paramref name="FunctieId"/>).</param>
public sealed record IndexareDate(DateOnly DeLa, decimal? Procent = null, decimal? Suma = null, long? LocMuncaId = null, long? FunctieId = null,
    bool SiFunctiile = false);

/// <param name="Propus">Bifat de la început: angajatul se indexează dacă utilizatorul nu-l scoate.</param>
/// <param name="Posibil">Se poate indexa (altfel <paramref name="Motiv"/> spune de ce nu).</param>
/// <param name="Motiv">De ce nu e bifat de la început sau de ce nu se poate.</param>
public sealed record RandIndexare(long Marca, string Nume, string Functie, string LocMunca, decimal SalariuActual, decimal SalariuNou,
    bool Propus, bool Posibil, string? Motiv);

/// <summary>O funcție din nomenclator cu salariile ei pe gradații (0–5; la conducere 1 = gradul I, 2 = gradul II), acum și după.</summary>
public sealed record FunctieIndexata(long Id, string Denumire, bool Conducere, decimal[] SalariiActuale, decimal[] SalariiNoi);

/// <param name="Functii">Funcțiile care se indexează (doar cu „și salariile funcțiilor”; cele fără salarii completate lipsesc).</param>
public sealed record IndexarePrevizualizare(DateOnly DeLa, List<RandIndexare> Randuri, List<FunctieIndexata> Functii);

public sealed record IndexareAplicare(IndexareDate Date, List<long> Marci);

public sealed record IndexareRezultat(DateOnly DeLa, int Indexati, decimal TotalInainte, decimal TotalDupa, int FunctiiIndexate = 0);

public sealed class ServiciuIndexare(SalariiDbContext db)
{
    private readonly LuniSpital _luni = new(db);

    /// <summary>Salariul nou: crescut cu procentul (rotunjit la bani, apoi în sus la leu întreg) sau cu suma.</summary>
    public static decimal SalariuNou(decimal actual, decimal? procent, decimal? suma) =>
        procent is { } p ? Math.Ceiling(Math.Round(actual + actual * p / 100m, 2, MidpointRounding.AwayFromZero)) : actual + (suma ?? 0);

    public IndexarePrevizualizare Previzualizare(IndexareDate d)
    {
        Verifica(d);
        var contracte = db.Contracte.AsNoTracking().Include(c => c.Incadrari).Include(c => c.SalariiTarifare).Include(c => c.Concedii)
            .Where(c => (c.DataAngajare == null || c.DataAngajare <= d.DeLa) && (c.DataIncetare == null || c.DataIncetare >= d.DeLa))
            .OrderBy(c => c.Marca).ToList();
        var persoane = db.Persoane.AsNoTracking().ToDictionary(p => p.Id, p => $"{p.Nume.Trim()} {p.Prenume.Trim()}".Trim());
        var locuri = db.LocuriMunca.AsNoTracking().ToDictionary(l => l.Id, l => l.Denumire.Trim());
        var fataPlata = db.TipuriConcediu.AsNoTracking().Where(t => t.Categorie == CategorieConcediu.FaraPlata).ToDictionary(t => t.Id, t => t.Denumire);

        var randuri = new List<RandIndexare>();
        foreach (var c in contracte)
        {
            var inc = LuniSpital.IncadrareLa(c, d.DeLa);
            if (d.LocMuncaId is { } loc && inc?.LocMuncaId != loc || d.FunctieId is { } f && inc?.FunctieId != f)
            {
                continue;
            }
            var actual = SalariuLa(c, d.DeLa);
            string? motiv = null;
            bool posibil = true, propus = true;
            var dupa = c.SalariiTarifare.Where(s => s.ValabilDeLa >= d.DeLa).Select(s => s.ValabilDeLa).Min();
            if (actual is null || actual.Valoare <= 0)
            {
                (posibil, motiv) = (false, "Nu are salariu tarifar la această dată.");
            }
            else if (dupa is { } x)
            {
                (posibil, motiv) = (false, $"Are deja un salariu nou de la {x:dd.MM.yyyy}.");
            }
            else if (c.Concedii.FirstOrDefault(k => fataPlata.ContainsKey(k.TipConcediuId) && k.DeLa <= d.DeLa && k.PanaLa >= d.DeLa) is { } k)
            {
                (propus, motiv) = (false, $"La această dată e în „{fataPlata[k.TipConcediuId]}” ({k.DeLa:dd.MM.yyyy}–{k.PanaLa:dd.MM.yyyy}).");
            }
            decimal valoare = actual?.Valoare ?? 0;
            randuri.Add(new RandIndexare(c.Marca, persoane.GetValueOrDefault(c.PersoanaId, ""), inc?.DenumireFunctie.Trim() ?? "",
                inc?.LocMuncaId is { } l ? locuri.GetValueOrDefault(l, "") : "", valoare,
                posibil ? SalariuNou(valoare, d.Procent, d.Suma) : valoare, posibil && propus, posibil, motiv));
        }
        return new IndexarePrevizualizare(d.DeLa, randuri, d.SiFunctiile ? FunctiiDeIndexat(d) : []);
    }

    /// <summary>Funcțiile care au cel puțin un salariu completat (0 = nestabilit, rămâne 0), cu salariile noi.</summary>
    private List<FunctieIndexata> FunctiiDeIndexat(IndexareDate d) =>
        [.. db.Functii.AsNoTracking().Where(f => d.FunctieId == null || f.Id == d.FunctieId).OrderBy(f => f.Denumire).AsEnumerable()
            .Where(f => f.SalariiPeGradatii.Any(v => v > 0))
            .Select(f => new FunctieIndexata(f.Id, f.Denumire.Trim(), f.Conducere, f.SalariiPeGradatii,
                [.. f.SalariiPeGradatii.Select(v => v > 0 ? SalariuNou(v, d.Procent, d.Suma) : 0)]))];

    public IndexareRezultat Aplica(IndexareAplicare a)
    {
        // Blocarea spitalului înainte de verificări (auditul, R2, R5): aplicată de doi oameni deodată, a doua așteaptă și vede ce a făcut prima.
        using var tranzactie = db.Database.BeginTransaction();
        db.BlocheazaSpitalul();
        var d = a.Date;
        var previzualizare = Previzualizare(d);
        var lista = previzualizare.Randuri.ToDictionary(r => r.Marca);
        var v = new Validare();
        v.Verifica(a.Marci.Count > 0 || previzualizare.Functii.Count > 0, "marci",
            d.SiFunctiile ? "Alegeți cel puțin un angajat (nicio funcție nu are salariile completate)." : "Alegeți cel puțin un angajat.");
        foreach (var m in a.Marci.Distinct())
        {
            if (!lista.TryGetValue(m, out var r))
            {
                v.Adauga("marci", $"Marca {m} nu e în lista de indexat (nu e activă la {d.DeLa:dd.MM.yyyy} sau nu se potrivește filtrului).");
            }
            else if (!r.Posibil)
            {
                v.Adauga("marci", $"Marca {m}: {r.Motiv}");
            }
        }
        v.AruncaDacaAreProbleme();

        var marci = a.Marci.Distinct().ToList();
        var contracte = db.Contracte.Include(c => c.Incadrari).Include(c => c.SalariiTarifare).Include(c => c.Sporuri)
            .Where(c => marci.Contains(c.Marca)).ToList();
        decimal inainte = 0, dupa = 0;
        foreach (var c in contracte)
        {
            var actual = SalariuLa(c, d.DeLa)!;
            decimal nou = SalariuNou(actual.Valoare, d.Procent, d.Suma);
            PuneSalariul(c, d.DeLa, nou);
            _luni.ActualizeazaContract(c);
            inainte += actual.Valoare;
            dupa += nou;
        }
        var functii = previzualizare.Functii.ToDictionary(f => f.Id);
        var idFunctii = functii.Keys.ToList();
        foreach (var f in db.Functii.Where(f => idFunctii.Contains(f.Id)))
        {
            f.SalariiPeGradatii = functii[f.Id].SalariiNoi;
        }
        db.SaveChanges();
        string cu = d.Procent is { } p ? $"{p:0.##}%" : $"{d.Suma:0} lei";
        string ce = string.Join(", ", new[]
        {
            contracte.Count switch { 0 => "", 1 => "un angajat", var n => $"{n} angajați" },
            functii.Count switch { 0 => "", 1 => "salariile unei funcții", var n => $"salariile a {n} funcții" },
        }.Where(x => x != ""));
        db.Jurnal.Add(new JurnalAudit
        {
            Data = DateTimeOffset.UtcNow,
            Utilizator = db.Utilizator,
            Tabel = "salarii_tarifare",
            Cheie = $"{d.DeLa:yyyy-MM-dd}",
            Operatie = $"Indexare cu {cu} de la {d.DeLa:dd.MM.yyyy}: {ce}",
        });
        db.SaveChanges();
        tranzactie.Commit();
        return new IndexareRezultat(d.DeLa, contracte.Count, inainte, dupa, functii.Count);
    }

    private void Verifica(IndexareDate d)
    {
        var v = new Validare();
        var primaZi = _luni.PrimaZiModificabila();
        v.Verifica(d.DeLa != default, "deLa", "Scrieți data de la care se aplică indexarea.");
        v.Verifica(d.DeLa == default || d.DeLa >= primaZi, "deLa",
            $"Luna {d.DeLa:MM.yyyy} e închisă; indexarea poate începe cel mai devreme pe {primaZi:dd.MM.yyyy}.");
        v.Verifica((d.Procent is null) != (d.Suma is null), "procent", "Scrieți fie procentul, fie suma creșterii.");
        if (d.Procent is { } p)
        {
            v.Verifica(p > 0 && p <= 100, "procent", "Procentul trebuie să fie între 0 și 100.");
            v.Verifica(decimal.Round(p, 2) == p, "procent", "Procentul poate avea cel mult două zecimale.");
        }
        if (d.Suma is { } s)
        {
            v.Verifica(s > 0 && s < 100_000, "suma", "Scrieți o sumă mai mare decât zero.");
            v.Verifica(Lei.SuntIntregi(s), "suma", Lei.MesajIntregi);
        }
        v.AruncaDacaAreProbleme();
    }

    /// <summary>
    /// Salariul tarifar devine <paramref name="valoare"/> de la <paramref name="deLa"/>: perioada care începe chiar atunci
    /// își schimbă suma; altfel cele în curs se încheie în ziua dinainte și începe una nouă (ca în programul vechi).
    /// </summary>
    internal static void PuneSalariul(Contract c, DateOnly deLa, decimal valoare)
    {
        if (c.SalariiTarifare.Where(s => s.ValabilDeLa == deLa).OrderBy(s => s.Ordine).LastOrDefault() is { } acum)
        {
            acum.Valoare = valoare;
            return;
        }
        foreach (var vechi in c.SalariiTarifare.Where(s => s.ValabilPanaLa is null || s.ValabilPanaLa >= deLa))
        {
            vechi.ValabilPanaLa = deLa.AddDays(-1);
        }
        c.SalariiTarifare.Add(new SalariuTarifarContract
        {
            ValabilDeLa = deLa,
            Ordine = c.SalariiTarifare.Select(s => s.Ordine).DefaultIfEmpty(0).Max() + 1,
            Valoare = valoare,
        });
    }

    /// <summary>Salariul tarifar valabil la o dată (ultimul început până atunci, ca în ordinea tabelului vechi).</summary>
    internal static SalariuTarifarContract? SalariuLa(Contract c, DateOnly data) =>
        c.SalariiTarifare.Where(s => (s.ValabilDeLa ?? DateOnly.MinValue) <= data && (s.ValabilPanaLa is null || s.ValabilPanaLa >= data))
            .OrderBy(s => s.ValabilDeLa ?? DateOnly.MinValue).ThenBy(s => s.Ordine).LastOrDefault();
}
