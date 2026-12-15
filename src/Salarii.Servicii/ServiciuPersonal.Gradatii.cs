using Microsoft.EntityFrameworkCore;
using Salarii.Domeniu;

namespace Salarii.Servicii;

/// <param name="TreaptaActuala">„Gradatia 1” (la funcțiile de conducere, gradul).</param>
/// <param name="TreaptaNoua">Treapta cuvenită pentru vechimea din luna de lucru, din grila de vechime.</param>
public sealed record RandGradatieNoua(long Marca, string Nume, int AniVechime, string TreaptaActuala, string TreaptaNoua);

/// <param name="DeLa">Prima zi a lunii de lucru: de la ea se pune gradația nouă.</param>
public sealed record GradatiiNoi(DateOnly DeLa, List<RandGradatieNoua> Randuri);

/// <param name="CuSalariulFunctiei">Și salariul devine cel al funcției la noua gradație (doar dacă e mai mare decât cel de acum).</param>
public sealed record CerereGradatiiNoi(List<long> Marci, bool CuSalariulFunctiei = false);

/// <param name="SalariiSchimbate">Câți au primit și salariul funcției la noua gradație.</param>
/// <param name="FaraSalariu">Cei la care salariul nu s-a putut pune singur, cu motivul (se rezolvă la Verificarea încadrării).</param>
public sealed record RezultatGradatiiNoi(DateOnly DeLa, int Modificati, int SalariiSchimbate, List<string> FaraSalariu);

// Trecerea la o tranșă nouă de vechime (auditul, C6). Programul vechi schimba singur gradația și salariul (setările 85 și
// 83); specialistul a cerut ca programul nou să nu schimbe singur sumele, ci doar cu confirmare (întrebarea 21). Lista de
// mai jos e ce propune butonul „Pune gradația nouă” din lista de probleme; omul alege și confirmă.
public sealed partial class ServiciuPersonal
{
    /// <summary>Angajații activi în luna de lucru a căror gradație (sau grad, la conducere) nu e cea din grila de vechime.</summary>
    public GradatiiNoi GradatiiDePus()
    {
        var luna = LunaDeLucru();
        var functii = db.Functii.AsNoTracking().ToDictionary(f => f.Id);
        var gradatii = db.Gradatii.AsNoTracking().ToDictionary(g => g.Id, g => g.Denumire.Trim());
        var grade = db.Grade.AsNoTracking().ToDictionary(g => g.Id, g => g.Denumire.Trim());
        var persoane = db.Persoane.AsNoTracking().ToDictionary(p => p.Id, p => $"{p.Nume.Trim()} {p.Prenume.Trim()}".Trim());
        var grila = GrilaVechimeLa(luna);
        var randuri = new List<RandGradatieNoua>();
        foreach (var c in db.Contracte.AsNoTracking().Include(c => c.Incadrari).OrderBy(c => c.Marca).ToList()
                     .Where(c => ActivInLuna(c, luna)))
        {
            if (IncadrareLa(c, Max(luna, c.DataAngajare ?? luna)) is not { } inc)
            {
                continue;
            }
            var noua = new IncadrareContract();
            PuneGradatia(noua, c, luna, grila);
            bool conducere = inc.FunctieId is { } f && functii.GetValueOrDefault(f)?.Conducere == true;
            var (actual, corect, nume) = conducere ? (inc.GradId, noua.GradId, grade) : (inc.GradatieId, noua.GradatieId, gradatii);
            if (actual != corect)
            {
                string Treapta(int id) => id == 0 ? "necompletat" : nume.GetValueOrDefault(id, $"nr. {id}");
                randuri.Add(new RandGradatieNoua(c.Marca, persoane.GetValueOrDefault(c.PersoanaId, ""), VechimeLa(c, luna).Ani,
                    Treapta(actual), Treapta(corect)));
            }
        }
        return new GradatiiNoi(luna, randuri);
    }

    /// <summary>
    /// Gradația din grila de vechime, pentru cei aleși, de la începutul lunii de lucru: o încadrare nouă, la fel cu cea de
    /// acum în afară de gradație (sau gradul). Salariul nu se schimbă, decât dacă se cere și salariul funcției.
    /// </summary>
    public RezultatGradatiiNoi PuneGradatiileNoi(CerereGradatiiNoi cerere)
    {
        // Blocarea spitalului înainte de verificări (auditul, R2, R5): aplicată de doi oameni deodată, a doua așteaptă și vede ce a făcut prima.
        using var tranzactie = db.Database.BeginTransaction();
        db.BlocheazaSpitalul();
        var propuse = GradatiiDePus();
        var luna = propuse.DeLa;
        var deSchimbat = propuse.Randuri.Select(r => r.Marca).ToHashSet();
        var v = new Validare();
        v.Verifica(cerere.Marci.Count > 0, "marci", "Alegeți cel puțin un angajat.");
        foreach (var m in cerere.Marci.Distinct().Where(m => !deSchimbat.Contains(m)))
        {
            v.Adauga("marci", $"Marca {m} are deja gradația potrivită vechimii (sau nu e activă în {luna:MM.yyyy}).");
        }
        v.AruncaDacaAreProbleme();

        var marci = cerere.Marci.Distinct().ToList();
        foreach (var marca in marci)
        {
            var c = Contract(marca);
            var deLa = Max(luna, c.DataAngajare ?? luna);
            var inc = IncadrareLa(c, deLa)!;
            if (c.Incadrari.Any(i => i.ValabilDeLa > deLa))
            {
                throw new CerereInvalidaException(
                    $"Marca {marca} are deja o încadrare de la o dată ulterioară; puneți gradația din fișă, la acea încadrare.");
            }
            if (inc.ValabilDeLa < deLa)
            {
                inc.ValabilPanaLa = ZiuaDinainte(deLa);
                inc = CopieIncadrare(inc, deLa);
                c.Incadrari.Add(inc);
            }
            // Doar treapta care lipsește (gradația, sau gradul la conducere), ca în lista propusă; restul rămâne.
            var din = new IncadrareContract();
            PuneGradatia(din, c, deLa);
            if (inc.FunctieId is { } f && db.Functii.AsNoTracking().Any(x => x.Id == f && x.Conducere))
            {
                inc.GradId = din.GradId;
            }
            else
            {
                inc.GradatieId = din.GradatieId;
            }
            ActualizeazaLunileDeschise(c);
        }
        db.SaveChanges();

        int salarii = 0;
        var faraSalariu = new List<string>();
        if (cerere.CuSalariulFunctiei)
        {
            var incadrare = new ServiciuIncadrare(db);
            var verificare = incadrare.Verifica(new IncadrareFiltru(luna)).Randuri.Where(r => marci.Contains(r.Marca)).ToList();
            var cuSalariu = verificare.Where(r => r.Posibil && r.Stare == StareIncadrare.MaiMic).Select(r => r.Marca).ToList();
            faraSalariu = verificare.Where(r => !cuSalariu.Contains(r.Marca) && r.Stare != StareIncadrare.Corect)
                .Select(r => $"Marca {r.Marca}: {r.Motiv ?? "salariul de acum e mai mare decât al funcției; a rămas neschimbat."}").ToList();
            if (cuSalariu.Count > 0)
            {
                salarii = incadrare.Aplica(new IncadrareAplicare(new IncadrareFiltru(luna), cuSalariu)).Modificati;
            }
        }
        tranzactie.Commit();
        return new RezultatGradatiiNoi(luna, marci.Count, salarii, faraSalariu);
    }

    private static IncadrareContract CopieIncadrare(IncadrareContract i, DateOnly deLa) => new()
    {
        ValabilDeLa = deLa,
        FunctieId = i.FunctieId,
        DenumireFunctie = i.DenumireFunctie,
        LocMuncaId = i.LocMuncaId,
        RegimLucruId = i.RegimLucruId,
        OreRegimLucru = i.OreRegimLucru,
        Salariu8Ore = i.Salariu8Ore,
        GradId = i.GradId,
        GradatieId = i.GradatieId,
        TipAngajatOug63 = i.TipAngajatOug63,
        Specialitate = i.Specialitate,
        Grad = i.Grad,
        Functionar = i.Functionar,
        ConditiiMunca = i.ConditiiMunca,
        SalariuMartie2018 = i.SalariuMartie2018,
    };
}
