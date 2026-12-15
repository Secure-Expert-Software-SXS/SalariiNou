using Microsoft.EntityFrameworkCore;
using Salarii.Date;
using Salarii.Domeniu;

namespace Salarii.Servicii;

// Verificarea încadrării (fereastra „Generare salarii încadrare angajați conform sumelor aferente funcției” din programul
// vechi, generare_salarii_angajati_cffunctie.scx): salariul tarifar al fiecărui angajat se compară cu salariul stabilit
// în nomenclator pentru funcția lui, la gradația lui (la conducere, la gradul lui), adus la norma lui (jumătate la cei
// cu salariul pentru 4 ore, ca în programul vechi). Pentru cei aleși, salariul devine cel al funcției de la o dată, ca la
// indexare: o perioadă nouă de salariu (sau, dacă una începe chiar atunci, i se schimbă suma).
// Diferențe față de programul vechi: cei cu salariul mai mare decât al funcției nu sunt propuși (poate fi voit); cine nu
// are gradația sau salariul funcției completat apare cu motivul, nu primește salariul 0.

/// <param name="DeLa">Data la care se compară și de la care se schimbă salariul.</param>
/// <param name="LocMuncaId">Doar angajații unui loc de muncă (gol = toți).</param>
/// <param name="FunctieId">Doar angajații unei funcții (gol = toate).</param>
public sealed record IncadrareFiltru(DateOnly DeLa, long? LocMuncaId = null, long? FunctieId = null);

public enum StareIncadrare
{
    /// <summary>Salariul e cel al funcției.</summary>
    Corect,
    MaiMic,
    MaiMare,
    /// <summary>Lipsește ceva (funcția, gradația, salariul funcției): <see cref="RandIncadrare.Motiv"/> spune ce.</summary>
    Neverificat,
}

/// <param name="Treapta">„Gradația 3”, „Bază”, „Gradul I”.</param>
/// <param name="JumatateNorma">Salariul e pentru 4 ore (jumătate din cel al funcției).</param>
/// <param name="SalariuFunctie">Salariul cuvenit după funcție, adus la norma angajatului (0 dacă nu se știe).</param>
/// <param name="Propus">Bifat de la început (salariul e mai mic decât al funcției și angajatul nu e suspendat).</param>
/// <param name="Posibil">Salariul se poate schimba (altfel <paramref name="Motiv"/> spune de ce nu).</param>
public sealed record RandIncadrare(long Marca, string Nume, string Functie, string LocMunca, string Treapta, bool JumatateNorma,
    decimal SalariuActual, decimal SalariuFunctie, StareIncadrare Stare, bool Propus, bool Posibil, string? Motiv);

public sealed record VerificareIncadrare(DateOnly DeLa, List<RandIncadrare> Randuri);

public sealed record IncadrareAplicare(IncadrareFiltru Filtru, List<long> Marci);

public sealed record IncadrareRezultat(DateOnly DeLa, int Modificati, decimal TotalInainte, decimal TotalDupa);

public sealed class ServiciuIncadrare(SalariiDbContext db)
{
    private readonly LuniSpital _luni = new(db);

    public VerificareIncadrare Verifica(IncadrareFiltru f)
    {
        VerificaData(f.DeLa);
        var contracte = db.Contracte.AsNoTracking().Include(c => c.Incadrari).Include(c => c.SalariiTarifare).Include(c => c.Concedii)
            .Where(c => (c.DataAngajare == null || c.DataAngajare <= f.DeLa) && (c.DataIncetare == null || c.DataIncetare >= f.DeLa))
            .OrderBy(c => c.Marca).ToList();
        var persoane = db.Persoane.AsNoTracking().ToDictionary(p => p.Id, p => $"{p.Nume.Trim()} {p.Prenume.Trim()}".Trim());
        var locuri = db.LocuriMunca.AsNoTracking().ToDictionary(l => l.Id, l => l.Denumire.Trim());
        var functii = db.Functii.AsNoTracking().ToDictionary(x => x.Id);
        var gradatii = db.Gradatii.AsNoTracking().ToDictionary(x => x.Id);
        var grade = db.Grade.AsNoTracking().ToDictionary(x => x.Id);
        var faraPlata = db.TipuriConcediu.AsNoTracking().Where(t => t.Categorie == CategorieConcediu.FaraPlata).ToDictionary(t => t.Id, t => t.Denumire);

        var randuri = new List<RandIncadrare>();
        foreach (var c in contracte)
        {
            var inc = LuniSpital.IncadrareLa(c, f.DeLa);
            if (f.LocMuncaId is { } loc && inc?.LocMuncaId != loc || f.FunctieId is { } fn && inc?.FunctieId != fn)
            {
                continue;
            }
            decimal actual = ServiciuIndexare.SalariuLa(c, f.DeLa)?.Valoare ?? 0;
            var functie = inc?.FunctieId is { } idF ? functii.GetValueOrDefault(idF) : null;
            bool jumatate = inc is { Salariu8Ore: false };
            string treapta = "";
            decimal cuvenit = 0;
            string? motiv = null;
            if (inc is null)
            {
                motiv = "Nu are încadrare la această dată.";
            }
            else if (functie is null)
            {
                motiv = $"Funcția „{inc.DenumireFunctie.Trim()}” nu e în nomenclatorul de funcții.";
            }
            else
            {
                // Gradul (la conducere) sau gradația: poziția salariului în lista funcției.
                (int? pozitie, treapta) = functie.Conducere
                    ? grade.GetValueOrDefault(inc.GradId) is { Numar: > 0 } g ? (g.Numar, g.Denumire.Trim()) : ((int?)null, "")
                    : inc.GradatieId > 0 && gradatii.GetValueOrDefault(inc.GradatieId) is { } gr ? (gr.Numar, gr.Denumire.Trim()) : (null, "");
                decimal salFunctie = pozitie is >= 0 and < 6 ? functie.SalariiPeGradatii[pozitie.Value] : 0;
                if (pozitie is null)
                {
                    motiv = functie.Conducere ? "Gradul funcției de conducere nu e completat în fișă." : "Gradația nu e completată în fișă.";
                }
                else if (salFunctie <= 0)
                {
                    motiv = $"Funcția „{functie.Denumire.Trim()}” nu are salariul stabilit pentru {treapta.ToLowerInvariant()} (Nomenclatoare, Funcții).";
                }
                else
                {
                    cuvenit = jumatate ? Math.Round(salFunctie / 2, 0, MidpointRounding.AwayFromZero) : salFunctie;
                }
            }

            var stare = cuvenit == 0 ? StareIncadrare.Neverificat
                : actual == cuvenit ? StareIncadrare.Corect
                : actual < cuvenit ? StareIncadrare.MaiMic : StareIncadrare.MaiMare;
            bool posibil = stare is StareIncadrare.MaiMic or StareIncadrare.MaiMare;
            bool propus = stare == StareIncadrare.MaiMic;
            if (posibil && c.SalariiTarifare.Where(s => s.ValabilDeLa > f.DeLa).Select(s => s.ValabilDeLa).Min() is { } dupa)
            {
                (posibil, propus, motiv) = (false, false, $"Are deja un salariu nou de la {dupa:dd.MM.yyyy}.");
            }
            else if (posibil && c.Concedii.FirstOrDefault(k => faraPlata.ContainsKey(k.TipConcediuId) && k.DeLa <= f.DeLa && k.PanaLa >= f.DeLa) is { } k)
            {
                (propus, motiv) = (false, $"La această dată e în „{faraPlata[k.TipConcediuId]}” ({k.DeLa:dd.MM.yyyy}–{k.PanaLa:dd.MM.yyyy}).");
            }
            else if (stare == StareIncadrare.MaiMare)
            {
                motiv = "Salariul e mai mare decât al funcției; bifați doar dacă trebuie adus la cel al funcției.";
            }
            randuri.Add(new RandIncadrare(c.Marca, persoane.GetValueOrDefault(c.PersoanaId, ""), inc?.DenumireFunctie.Trim() ?? "",
                inc?.LocMuncaId is { } l ? locuri.GetValueOrDefault(l, "") : "", treapta, jumatate, actual, cuvenit, stare, propus, posibil, motiv));
        }
        return new VerificareIncadrare(f.DeLa, randuri);
    }

    /// <summary>Salariul celor aleși devine cel al funcției, de la data din filtru.</summary>
    public IncadrareRezultat Aplica(IncadrareAplicare a)
    {
        // Blocarea spitalului înainte de verificări (auditul, R2, R5): aplicată de doi oameni deodată, a doua așteaptă și vede ce a făcut prima.
        // Dintr-o operație mai mare (gradațiile noi) se lucrează în tranzacția ei.
        using var tranzactie = db.Database.CurrentTransaction is null ? db.Database.BeginTransaction() : null;
        db.BlocheazaSpitalul();
        var f = a.Filtru;
        var lista = Verifica(f).Randuri.ToDictionary(r => r.Marca);
        var v = new Validare();
        v.Verifica(a.Marci.Count > 0, "marci", "Alegeți cel puțin un angajat.");
        foreach (var m in a.Marci.Distinct())
        {
            if (!lista.TryGetValue(m, out var r))
            {
                v.Adauga("marci", $"Marca {m} nu e în listă (nu e activă la {f.DeLa:dd.MM.yyyy} sau nu se potrivește filtrului).");
            }
            else if (!r.Posibil)
            {
                v.Adauga("marci", $"Marca {m}: {r.Motiv ?? "are deja salariul funcției."}");
            }
        }
        v.AruncaDacaAreProbleme();

        var marci = a.Marci.Distinct().ToList();
        var contracte = db.Contracte.Include(c => c.Incadrari).Include(c => c.SalariiTarifare).Include(c => c.Sporuri)
            .Where(c => marci.Contains(c.Marca)).ToList();
        decimal inainte = 0, dupa = 0;
        foreach (var c in contracte)
        {
            var r = lista[c.Marca];
            ServiciuIndexare.PuneSalariul(c, f.DeLa, r.SalariuFunctie);
            _luni.ActualizeazaContract(c);
            inainte += r.SalariuActual;
            dupa += r.SalariuFunctie;
        }
        db.SaveChanges();
        db.Jurnal.Add(new JurnalAudit
        {
            Data = DateTimeOffset.UtcNow,
            Utilizator = db.Utilizator,
            Tabel = "salarii_tarifare",
            Cheie = $"{f.DeLa:yyyy-MM-dd}",
            Operatie = $"Salariul funcției de la {f.DeLa:dd.MM.yyyy}: {contracte.Count} angajați",
        });
        db.SaveChanges();
        tranzactie?.Commit();
        return new IncadrareRezultat(f.DeLa, contracte.Count, inainte, dupa);
    }

    private void VerificaData(DateOnly deLa)
    {
        var v = new Validare();
        var primaZi = _luni.PrimaZiModificabila();
        v.Verifica(deLa != default, "deLa", "Scrieți data la care se verifică încadrarea.");
        v.Verifica(deLa == default || deLa >= primaZi, "deLa",
            $"Luna {deLa:MM.yyyy} e închisă; salariile se pot schimba cel mai devreme de la {primaZi:dd.MM.yyyy}.");
        v.AruncaDacaAreProbleme();
    }
}
