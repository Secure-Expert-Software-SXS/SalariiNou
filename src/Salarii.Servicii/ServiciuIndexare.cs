using System.Text.Json;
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

/// <summary>Ultima indexare aplicată și dacă se mai poate anula (altfel, de ce nu).</summary>
public sealed record UltimaIndexare(long Id, DateTimeOffset Data, string Utilizator, DateOnly DeLa, string Descriere, bool PoateAnula,
    string? Motiv);

/// <summary>Salariile unei indexări, înainte sau după (JSON în <see cref="IndexareAplicata"/>).</summary>
internal sealed record SalariiIndexare(List<SalariiIndexare.ContractSalarii> Contracte, List<SalariiIndexare.FunctieSalarii> Functii)
{
    internal sealed record Rand(int Ordine, DateOnly? ValabilDeLa, DateOnly? ValabilPanaLa, decimal Valoare);
    internal sealed record ContractSalarii(long ContractId, long Marca, List<Rand> Randuri);
    internal sealed record FunctieSalarii(long Id, string Denumire, decimal[] Salarii);

    internal static List<Rand> Randuri(Contract c) =>
        c.SalariiTarifare.OrderBy(r => r.Ordine).ThenBy(r => r.ValabilDeLa).Select(r => new Rand(r.Ordine, r.ValabilDeLa, r.ValabilPanaLa, r.Valoare)).ToList();

    internal static SalariiIndexare Din(IEnumerable<Contract> contracte, IEnumerable<Functie> functii) => new(
        contracte.Select(c => new ContractSalarii(c.Id, c.Marca, Randuri(c))).ToList(),
        functii.Select(f => new FunctieSalarii(f.Id, f.Denumire.Trim(), f.SalariiPeGradatii)).ToList());
}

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
        var functiiIndexate = previzualizare.Functii.Select(f => f.Id).ToList();
        // Salariile de dinainte, ca indexarea să se poată anula (auditul, U9).
        var salariiInainte = SalariiIndexare.Din(contracte, db.Functii.AsNoTracking().Where(f => functiiIndexate.Contains(f.Id)).ToList());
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
        db.Indexari.Add(new IndexareAplicata
        {
            Data = DateTimeOffset.UtcNow,
            Utilizator = db.Utilizator,
            DeLa = d.DeLa,
            Descriere = $"Indexare cu {cu} de la {d.DeLa:dd.MM.yyyy}: {ce}",
            Inainte = JsonSerializer.Serialize(salariiInainte),
            Dupa = JsonSerializer.Serialize(SalariiIndexare.Din(contracte, db.Functii.Where(f => functiiIndexate.Contains(f.Id)).ToList())),
        });
        db.SaveChanges();
        tranzactie.Commit();
        return new IndexareRezultat(d.DeLa, contracte.Count, inainte, dupa, functii.Count);
    }

    /// <summary>Ultima indexare neanulată (null dacă nu e niciuna) și dacă se mai poate anula.</summary>
    public UltimaIndexare? Ultima()
    {
        var x = db.Indexari.AsNoTracking().Where(i => i.AnulataLa == null).OrderByDescending(i => i.Id).FirstOrDefault();
        if (x is null)
        {
            return null;
        }
        var motiv = MotivFaraAnulare(x, out _, out _);
        return new UltimaIndexare(x.Id, x.Data, x.Utilizator, x.DeLa, x.Descriere, motiv is null, motiv);
    }

    /// <summary>
    /// Anulează ultima indexare: salariile tarifare ale contractelor indexate și salariile funcțiilor revin la cele de
    /// dinainte. Merge doar cât luna e deschisă și dacă nimeni nu le-a schimbat după indexare (altfel s-ar pierde acele
    /// schimbări); atunci mesajul spune la cine.
    /// </summary>
    public void Anuleaza(long id)
    {
        using var tranzactie = db.Database.BeginTransaction();
        db.BlocheazaSpitalul();
        var x = db.Indexari.FirstOrDefault(i => i.Id == id && i.AnulataLa == null)
            ?? throw new CerereInvalidaException("Indexarea nu mai există sau a fost deja anulată. Reîncărcați pagina.");
        if (db.Indexari.Any(i => i.Id > id && i.AnulataLa == null))
        {
            throw new CerereInvalidaException("Se poate anula doar ultima indexare. Reîncărcați pagina.");
        }
        if (MotivFaraAnulare(x, out var inainte, out var contracte) is { } motiv)
        {
            throw new CerereInvalidaException(motiv);
        }
        foreach (var cs in inainte.Contracte)
        {
            var c = contracte[cs.ContractId];
            db.RemoveRange(c.SalariiTarifare.ToList());
            c.SalariiTarifare.Clear();
            foreach (var r in cs.Randuri)
            {
                c.SalariiTarifare.Add(new SalariuTarifarContract { Ordine = r.Ordine, ValabilDeLa = r.ValabilDeLa, ValabilPanaLa = r.ValabilPanaLa, Valoare = r.Valoare });
            }
            _luni.ActualizeazaContract(c);
        }
        var functii = inainte.Functii.ToDictionary(f => f.Id);
        foreach (var f in db.Functii.Where(f => functii.Keys.Contains(f.Id)))
        {
            f.SalariiPeGradatii = functii[f.Id].Salarii;
        }
        x.AnulataLa = DateTimeOffset.UtcNow;
        db.Jurnal.Add(new JurnalAudit
        {
            Data = DateTimeOffset.UtcNow,
            Utilizator = db.Utilizator,
            Tabel = "salarii_tarifare",
            Cheie = $"{x.DeLa:yyyy-MM-dd}",
            Operatie = $"Anularea indexării: {x.Descriere}",
        });
        db.SaveChanges();
        tranzactie.Commit();
    }

    /// <summary>De ce nu se poate anula indexarea (null = se poate); dă și salariile de dinainte și contractele încărcate.</summary>
    private string? MotivFaraAnulare(IndexareAplicata x, out SalariiIndexare inainte, out Dictionary<long, Contract> contracte)
    {
        inainte = JsonSerializer.Deserialize<SalariiIndexare>(x.Inainte)!;
        var dupa = JsonSerializer.Deserialize<SalariiIndexare>(x.Dupa)!;
        var ids = dupa.Contracte.Select(c => c.ContractId).ToList();
        contracte = db.Contracte.Include(c => c.SalariiTarifare).Where(c => ids.Contains(c.Id)).ToDictionary(c => c.Id);
        if (x.DeLa < _luni.PrimaZiModificabila())
        {
            return $"Indexarea e de la {x.DeLa:dd.MM.yyyy}, dintr-o lună închisă: nu se mai poate anula. Un salariu greșit se corectează " +
                "din fișa angajatului, în luna de lucru.";
        }
        var schimbate = new List<long>();
        foreach (var cs in dupa.Contracte)
        {
            if (!contracte.TryGetValue(cs.ContractId, out var c) || !SalariiIndexare.Randuri(c).SequenceEqual(cs.Randuri))
            {
                schimbate.Add(cs.Marca);
            }
        }
        if (schimbate.Count > 0)
        {
            return $"Salariul s-a schimbat după indexare la marca {string.Join(", ", schimbate.Take(10))}{(schimbate.Count > 10 ? " …" : "")}; " +
                "anularea ar pierde acea schimbare. Corectați salariile din fișa angajaților.";
        }
        var functiiDupa = dupa.Functii.ToDictionary(f => f.Id);
        var functiiSchimbate = db.Functii.AsNoTracking().Where(f => functiiDupa.Keys.Contains(f.Id)).AsEnumerable()
            .Where(f => !f.SalariiPeGradatii.SequenceEqual(functiiDupa[f.Id].Salarii)).Select(f => f.Denumire.Trim()).ToList();
        return functiiSchimbate.Count > 0
            ? $"Salariile funcției „{functiiSchimbate[0]}” s-au schimbat după indexare; corectați-le la Nomenclatoare, Funcții."
            : null;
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
