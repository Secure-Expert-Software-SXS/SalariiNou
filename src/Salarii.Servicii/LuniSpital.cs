using Microsoft.EntityFrameworkCore;
using Salarii.Date;
using Salarii.Domeniu;

namespace Salarii.Servicii;

/// <summary>
/// Regulile comune despre lunile unui spital: luna de lucru, lunile închise (care nu se mai modifică), lunile
/// deschise și rândul fiecărui contract în ele (activ, vechimea, salariul de încadrare).
/// </summary>
public sealed class LuniSpital(SalariiDbContext db)
{
    /// <summary>Lunile pornite și neînchise (de obicei una).</summary>
    public List<DateOnly> LuniDeschise() => db.Luni.AsNoTracking().Where(l => !l.Inchisa).OrderBy(l => l.Luna).Select(l => l.Luna).ToList();

    public bool EsteDeschisa(DateOnly zi)
    {
        var luna = PrimaZiDinLuna(zi);
        return db.Luni.AsNoTracking().Any(l => !l.Inchisa && l.Luna == luna);
    }

    /// <summary>
    /// Lunile deschise (pornite, neînchise) au un rând cu starea contractului (activ, vechimea, salariul de
    /// încadrare). După o angajare sau o schimbare, rândul se creează sau se actualizează.
    /// </summary>
    public void ActualizeazaContract(Contract c, bool vechimeNoua = false)
    {
        var luni = db.Luni.AsNoTracking().Where(l => !l.Inchisa).Select(l => l.Luna).ToList();
        if (luni.Count == 0)
        {
            return;
        }
        if (c.Id != 0)
        {
            db.Entry(c).Collection(x => x.ValoriLuna).Query().Where(x => luni.Contains(x.Luna)).Load();
        }
        foreach (var luna in luni)
        {
            var rand = c.ValoriLuna.FirstOrDefault(x => x.Luna == luna);
            bool activ = ActivInLuna(c, luna);
            if (rand is null)
            {
                if (!activ)
                {
                    continue;
                }
                rand = new ValoriLunaContract { Luna = luna };
                // Sporul suplimentar rămâne de la o lună la alta, până se schimbă (ca în programul vechi, unde închiderea
                // lunii nu-l golea); celelalte sume scrise de mână țin doar de luna lor.
                var lunaTrecuta = luna.AddMonths(-1);
                if (c.Id != 0 && db.ValoriLuna.AsNoTracking().FirstOrDefault(x => x.ContractId == c.Id && x.Luna == lunaTrecuta) is { } trecut)
                {
                    rand.ProcentSporSuplimentar = trecut.ProcentSporSuplimentar;
                    rand.SporSuplimentarFix = trecut.SporSuplimentarFix;
                }
                c.ValoriLuna.Add(rand);
                vechimeNoua = true;
            }
            rand.Activ = activ;
            if (vechimeNoua)
            {
                (rand.VechimeAni, rand.VechimeLuni) = VechimeLa(c, luna);
            }
            rand.SalariuIncadrare = SalariuIncadrare(c, luna);
        }
    }

    /// <summary>
    /// Salariul tarifar adus la norma întreagă, ca la calcul (CalculSalariu.SalariuIncadrare și
    /// ConversieMotor.RegimLucru): îl folosește facilitatea pentru salariul minim.
    /// </summary>
    public decimal SalariuIncadrare(Contract c, DateOnly luna)
    {
        var sfarsit = Sfarsit(luna);
        var tarifar = c.SalariiTarifare.Where(s => (s.ValabilDeLa ?? DateOnly.MinValue) <= sfarsit)
            .OrderBy(s => s.ValabilDeLa ?? DateOnly.MinValue).ThenBy(s => s.Ordine).LastOrDefault()?.Valoare ?? 0;
        var inc = IncadrareLa(c, luna);
        if (inc is null || inc.OreRegimLucru == 0)
        {
            return 0;
        }
        var regim = inc.RegimLucruId is { } r ? db.RegimuriLucru.AsNoTracking().SingleOrDefault(x => x.Id == r) : null;
        decimal norma;
        bool intreg;
        if (regim is not null && regim.Norma >= 0 && regim.Norma <= 24)
        {
            (norma, intreg) = (regim.Norma, regim.SalariuIntregLaTimpPartial);
        }
        else
        {
            var o = db.ParametriLegali.AsNoTracking()
                .Where(p => p.Cod == CoduriParametri.OreNormaZi && p.ValabilDeLa <= luna && (p.ValabilPanaLa == null || p.ValabilPanaLa >= luna))
                .OrderByDescending(p => p.ValabilDeLa).Select(p => (decimal?)p.Valoare).FirstOrDefault();
            (norma, intreg) = (o is >= 1 and <= 12 ? o.Value : 8, true);
        }
        return intreg ? Math.Round(norma / inc.OreRegimLucru * tarifar, 0, MidpointRounding.AwayFromZero) : Math.Round(tarifar, 0, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// Vechimea (ani, luni) la începutul unei luni: cea scrisă în fișă la data ei, plus timpul trecut de atunci.
    /// Calculul exact lună de lună (fără zilele de suspendare) se face la trecerea în luna următoare.
    /// </summary>
    public static (int Ani, int Luni) VechimeLa(Contract c, DateOnly luna)
    {
        int luni = c.VechimeAni * 12 + c.VechimeLuni;
        int zile = c.VechimeZile;
        if (c.VechimeLaData is { } de && luna > de)
        {
            luni += (luna.Year - de.Year) * 12 + luna.Month - de.Month;
            zile += luna.Day - de.Day;
            if (zile < 0)
            {
                luni--;
                zile += 30;
            }
        }
        luni += zile / 30;
        return (luni / 12, luni % 12);
    }

    /// <summary>Prima zi care se mai poate modifica: după ultima lună închisă.</summary>
    public DateOnly PrimaZiModificabila() =>
        db.Luni.AsNoTracking().Where(l => l.Inchisa).Max(l => (DateOnly?)l.Luna)?.AddMonths(1) ?? DateOnly.MinValue;

    /// <summary>Luna în care se lucrează: prima lună deschisă, altfel cea de după ultima închisă, altfel luna curentă.</summary>
    public DateOnly LunaDeLucru() =>
        db.Luni.AsNoTracking().Where(l => !l.Inchisa).Min(l => (DateOnly?)l.Luna)
        ?? db.Luni.AsNoTracking().Max(l => (DateOnly?)l.Luna)?.AddMonths(1)
        ?? PrimaZiDinLuna(DateOnly.FromDateTime(DateTime.Today));

    public static DateOnly PrimaZiDinLuna(DateOnly d) => new(d.Year, d.Month, 1);
    public static DateOnly ZiuaDinainte(DateOnly d) => d == DateOnly.MinValue ? d : d.AddDays(-1);
    public static DateOnly Sfarsit(DateOnly luna) => luna.AddMonths(1).AddDays(-1);

    public static bool ActivInLuna(Contract c, DateOnly luna) =>
        (c.DataAngajare ?? DateOnly.MinValue) <= Sfarsit(luna) && (c.DataIncetare ?? DateOnly.MaxValue) >= luna;

    public static IncadrareContract? IncadrareLa(Contract c, DateOnly data) =>
        c.Incadrari.Where(i => i.ValabilDeLa <= data).MaxBy(i => i.ValabilDeLa) ?? c.Incadrari.MinBy(i => i.ValabilDeLa);
}
