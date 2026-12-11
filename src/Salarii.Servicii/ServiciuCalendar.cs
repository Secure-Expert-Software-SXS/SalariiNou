using Microsoft.EntityFrameworkCore;
using Salarii.Date;

using Salarii.Domeniu;

namespace Salarii.Servicii;

// Calendarul spitalului (zilele lucrătoare și cele libere), pentru ecranul „Zile libere”. Vine din șablon, cu
// sărbătorile legale; spitalul schimbă o zi când Guvernul dă o zi liberă în plus (și ziua în care se recuperează) sau
// când legea adaugă o sărbătoare înainte de actualizarea programului. Lunile închise nu se mai schimbă.

/// <param name="DupaLege">Cum ar fi ziua după Codul muncii (sâmbăta, duminica și sărbătorile legale sunt libere).</param>
/// <param name="Sarbatoare">Numele sărbătorii legale din acea zi, dacă e una.</param>
/// <param name="Modificabila">Ziua e într-o lună care nu e închisă.</param>
public sealed record ZiCalendarDto(DateOnly Data, bool Lucratoare, bool DupaLege, string? Sarbatoare, bool Modificabila);

/// <param name="Concedii">Câte concedii și certificate medicale au primit alt număr de zile lucrătoare.</param>
public sealed record CalendarAnDto(int An, List<ZiCalendarDto> Zile, int Concedii = 0);

public sealed record SchimbareZiDate(DateOnly Data, bool Lucratoare);

public sealed class ServiciuCalendar(SalariiDbContext db)
{
    private readonly LuniSpital _luni = new(db);

    public CalendarAnDto An(int an)
    {
        if (an is < 1990 or > SablonNational.UltimulAnCalendar)
        {
            throw new CerereInvalidaException($"Calendarul are anii 1990–{SablonNational.UltimulAnCalendar}.");
        }
        var inceput = new DateOnly(an, 1, 1);
        var sfarsit = new DateOnly(an, 12, 31);
        var zile = db.Calendar.AsNoTracking().Where(z => z.Data >= inceput && z.Data <= sfarsit).ToDictionary(z => z.Data, z => z.Lucratoare);
        var sarbatori = SarbatoriLegale.Denumiri(an);
        var modificabil = _luni.PrimaZiModificabila();
        var lista = new List<ZiCalendarDto>();
        for (var zi = inceput; zi <= sfarsit; zi = zi.AddDays(1))
        {
            bool dupaLege = SarbatoriLegale.EsteZiLucratoare(zi);
            // O zi lipsă din calendar (ex. un an încă necompletat) se arată cum ar fi după lege.
            lista.Add(new ZiCalendarDto(zi, zile.TryGetValue(zi, out var l) ? l : dupaLege, dupaLege,
                sarbatori.GetValueOrDefault(zi), zi >= modificabil));
        }
        return new CalendarAnDto(an, lista);
    }

    /// <summary>
    /// O zi devine liberă sau lucrătoare. Concediile și certificatele medicale care o cuprind primesc din nou numărul de
    /// zile lucrătoare (îl păstrează de la introducere); calculul lunii trebuie refăcut, ca după orice modificare.
    /// </summary>
    public CalendarAnDto SchimbaZi(SchimbareZiDate d)
    {
        var v = new Validare();
        v.Verifica(d.Data >= _luni.PrimaZiModificabila(), "data",
            $"Luna {d.Data:MM.yyyy} e închisă; calendarul ei nu se mai schimbă.");
        v.Verifica(d.Data.Year <= SablonNational.UltimulAnCalendar && d.Data.Year >= 1990, "data", "Data nu e în calendar.");
        v.AruncaDacaAreProbleme();

        using var tranzactie = db.Database.BeginTransaction();
        var zi = db.Calendar.SingleOrDefault(z => z.Data == d.Data);
        if (zi is null)
        {
            db.Calendar.Add(new ZiCalendar { Data = d.Data, Lucratoare = d.Lucratoare });
        }
        else if (zi.Lucratoare == d.Lucratoare)
        {
            return An(d.Data.Year);
        }
        else
        {
            zi.Lucratoare = d.Lucratoare;
        }
        db.SaveChanges();

        int schimbate = 0;
        foreach (var k in db.Concedii.Where(k => k.DeLa <= d.Data && k.PanaLa >= d.Data).ToList())
        {
            int n = ZileLucratoare(k.DeLa!.Value, k.PanaLa!.Value);
            if (n != k.NrZileLucratoare)
            {
                k.NrZileLucratoare = n;
                schimbate++;
            }
        }
        foreach (var m in db.CertificateMedicale.Where(m => m.DeLa <= d.Data && m.PanaLa >= d.Data).ToList())
        {
            int n = ZileLucratoare(m.DeLa!.Value, m.PanaLa!.Value);
            if (n != m.ZileLucratoare)
            {
                m.ZileLucratoare = n;
                schimbate++;
            }
        }
        db.SaveChanges();
        tranzactie.Commit();
        return An(d.Data.Year) with { Concedii = schimbate };
    }

    private int ZileLucratoare(DateOnly deLa, DateOnly panaLa) =>
        db.Calendar.Count(z => z.Data >= deLa && z.Data <= panaLa && z.Lucratoare);
}
