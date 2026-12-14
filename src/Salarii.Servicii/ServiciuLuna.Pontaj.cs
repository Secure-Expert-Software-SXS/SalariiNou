using Microsoft.EntityFrameworkCore;
using Salarii.Domeniu;

namespace Salarii.Servicii;

/// <summary>
/// Un rând din pontajul tuturor: orele în plus și absențele unui angajat pe lună (sau pe o parte a lunii, când salariul
/// se schimbă în timpul ei: atunci angajatul are câte un rând pentru fiecare parte).
/// </summary>
/// <param name="ParteDinLuna">Luna angajatului e împărțită (rândul ține doar de la DeLa până la PanaLa).</param>
public sealed record RandPontaj(long Marca, string Nume, string LocMunca, DateOnly DeLa, DateOnly PanaLa, bool ParteDinLuna,
    decimal OreNoapte, decimal Ore150, decimal Ore200, decimal Ore300, decimal OreDuble, decimal ZileRepaos,
    decimal ZileAbsente, decimal ZileAbsenteNemotivate, decimal ZileNelucrate, decimal OrePenalizare);

/// <summary>Pontajul tuturor angajaților activi într-o lună, cu zilele lucrătoare și sărbătorile ei.</summary>
/// <param name="Sarbatori">Zilele nelucrătoare din timpul săptămânii (sărbători legale, zile libere date de Guvern).</param>
public sealed record PontajLunii(DateOnly Luna, bool Modificabila, int ZileLucratoare, List<DateOnly> Sarbatori, List<RandPontaj> Randuri);

/// <summary>Un rând modificat în pontajul tuturor (marca și partea lunii, ca în <see cref="RandPontaj"/>).</summary>
public sealed record RandPontajDate(long Marca, DateOnly DeLa, DateOnly PanaLa,
    decimal OreNoapte = 0, decimal Ore150 = 0, decimal Ore200 = 0, decimal Ore300 = 0, decimal OreDuble = 0, decimal ZileRepaos = 0,
    decimal ZileAbsente = 0, decimal ZileAbsenteNemotivate = 0, decimal ZileNelucrate = 0, decimal OrePenalizare = 0);

public sealed record PontajDate(DateOnly Luna, List<RandPontajDate> Randuri);

public sealed partial class ServiciuLuna
{
    /// <summary>Pontajul tuturor angajaților activi în lună (implicit luna de lucru), în ordinea mărcilor.</summary>
    public PontajLunii Pontaj(DateOnly? luna = null)
    {
        var l = LuniSpital.PrimaZiDinLuna(luna ?? _luni.LunaDeLucru());
        var sfarsit = LuniSpital.Sfarsit(l);
        var locuri = db.LocuriMunca.AsNoTracking().ToDictionary(x => x.Id, x => x.Denumire.Trim());
        var persoane = db.Persoane.AsNoTracking().Select(p => new { p.Id, p.Nume, p.Prenume }).ToDictionary(p => p.Id);
        var zile = db.Calendar.AsNoTracking().Where(z => z.Data >= l && z.Data <= sfarsit).ToList();
        var randuri = new List<RandPontaj>();
        foreach (var c in db.Contracte.AsNoTracking().Include(c => c.Incadrari).Include(c => c.SalariiTarifare).Include(c => c.OreSpeciale)
                     .AsSplitQuery().OrderBy(c => c.Marca).AsEnumerable().Where(c => LuniSpital.ActivInLuna(c, l)))
        {
            var p = persoane[c.PersoanaId];
            string nume = $"{p.Nume.Trim()} {p.Prenume.Trim()}";
            var inc = LuniSpital.IncadrareLa(c, sfarsit);
            string loc = inc?.LocMuncaId is { } id && locuri.TryGetValue(id, out var dl) ? dl : "";
            var perioade = PerioadePontaj(c, l);
            foreach (var parte in perioade)
            {
                var o = c.OreSpeciale.FirstOrDefault(x => x.DeLa is { } d && d >= parte.DeLa && d <= parte.PanaLa);
                randuri.Add(new RandPontaj(c.Marca, nume, loc, parte.DeLa, parte.PanaLa, perioade.Count > 1,
                    o?.OreNoapte ?? 0, o?.Ore150 ?? 0, o?.Ore200 ?? 0, o?.Ore300 ?? 0, o?.OreDuble ?? 0, o?.ZileRepaos ?? 0,
                    o?.ZileAbsente ?? 0, o?.ZileAbsenteNemotivate ?? 0, o?.ZileNelucrate ?? 0, o?.OrePenalizare ?? 0));
            }
        }
        return new PontajLunii(l, _luni.EsteDeschisa(l), zile.Count(z => z.Lucratoare),
            zile.Where(z => !z.Lucratoare && z.Data.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday)).Select(z => z.Data).Order().ToList(),
            randuri);
    }

    /// <summary>
    /// Salvează rândurile modificate din pontajul tuturor, toate odată: dacă un rând are o greșeală, nu se salvează
    /// nimic, iar greșeala apare la celula ei (câmpul „randuri[i].oreNoapte” ...), cu marca în mesaj.
    /// </summary>
    public PontajLunii SalveazaPontaj(PontajDate d)
    {
        var luna = LuniSpital.PrimaZiDinLuna(d.Luna);
        var probleme = new List<ProblemaValidare>();
        using var tranzactie = db.Database.BeginTransaction();
        for (int i = 0; i < d.Randuri.Count; i++)
        {
            var r = d.Randuri[i];
            try
            {
                SalveazaOreSpeciale(r.Marca, new OreSpecialeDate(luna, r.DeLa, r.PanaLa, r.OreNoapte, r.Ore150, r.Ore200, r.Ore300,
                    r.OreDuble, r.ZileAbsente, r.ZileAbsenteNemotivate, r.ZileNelucrate, r.OrePenalizare, r.ZileRepaos));
            }
            catch (EroareValidare e)
            {
                probleme.AddRange(e.Probleme.Select(p => new ProblemaValidare($"randuri[{i}].{p.Camp}",
                    p.Mesaj.StartsWith("Marca ", StringComparison.Ordinal) ? p.Mesaj : $"Marca {r.Marca}: {p.Mesaj}")));
            }
            catch (CerereInvalidaException e)
            {
                probleme.Add(new ProblemaValidare($"randuri[{i}].marca", e.Message));
            }
        }
        if (probleme.Count > 0)
        {
            tranzactie.Rollback();
            db.ChangeTracker.Clear();
            throw new EroareValidare(probleme);
        }
        tranzactie.Commit();
        return Pontaj(luna);
    }
}
