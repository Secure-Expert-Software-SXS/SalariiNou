namespace Salarii.Calcul;

/// <summary>Vechimea în muncă: ani, luni, zile și orele de gardă care nu fac încă o zi întreagă.</summary>
public sealed record VechimeMunca(int Ani, int Luni, int Zile, decimal Ore);

/// <summary>
/// Creșterea vechimii la închiderea unei luni. Sursa: <c>perlucr.scx.txt</c>, procedura <c>vechime</c> (~463),
/// rulată de programul vechi la trecerea în luna următoare.
/// <list type="bullet">
/// <item>Fiecare zi calendaristică a lunii adaugă o zi de vechime, mai puțin zilele „suspendate”: concediile care nu
/// intră în vechime (în programul vechi bifa SCADE_VECH nepusă: concediul fără plată, contractul suspendat), zilele
/// dinaintea angajării și cele de după încetare.</item>
/// <item>Orele de gardă din lună se adună la orele rămase; fiecare număr de ore egal cu regimul de lucru face o zi.</item>
/// <item>Zilele se transformă în luni la numărul de zile al lunii închise, iar lunile în ani la 12.</item>
/// </list>
/// </summary>
public static class VechimeLunara
{
    /// <param name="vechime">Vechimea la începutul lunii.</param>
    /// <param name="luna">Prima zi a lunii care se închide.</param>
    /// <param name="zileFaraVechime">Zilele calendaristice din lună în concedii care nu intră în vechime
    /// (<see cref="ZileInConcedii"/>).</param>
    /// <param name="oreGarda">Orele de gardă din lună.</param>
    /// <param name="oreRegimLucru">Orele pe zi ale regimului de lucru (0 se ia ca 1, ca în programul vechi).</param>
    /// <returns>Vechimea la începutul lunii următoare; aceeași, dacă contractul încetase înainte de lună.</returns>
    public static VechimeMunca DupaLuna(VechimeMunca vechime, DateOnly luna, DateOnly? dataAngajare, DateOnly? dataIncetare,
        int zileFaraVechime, decimal oreGarda, decimal oreRegimLucru)
    {
        var sfarsit = luna.AddMonths(1).AddDays(-1);
        int zileLuna = sfarsit.Day;
        var incetare = dataIncetare ?? sfarsit.AddDays(1);
        if (incetare < luna)
        {
            return vechime;
        }
        decimal oreZi = oreRegimLucru == 0 ? 1 : oreRegimLucru;

        int suspendate = zileFaraVechime;
        if (dataAngajare is { } angajare && angajare > luna)
        {
            suspendate += angajare.DayNumber - luna.DayNumber;
        }
        if (incetare <= sfarsit)
        {
            // Ca în programul vechi, ziua încetării se socotește la vechime.
            suspendate += sfarsit.DayNumber - incetare.DayNumber;
        }
        suspendate = Math.Min(suspendate, zileLuna);

        int zile = vechime.Zile + (zileLuna - suspendate);
        decimal ore = vechime.Ore + oreGarda;
        int zileGarda = (int)decimal.Truncate(ore / oreZi);
        if (zileGarda > 0)
        {
            zile += zileGarda;
            ore -= decimal.Truncate(zileGarda * oreZi);
        }

        int luni = vechime.Luni;
        if (zile >= zileLuna)
        {
            int luniPlus = zile / zileLuna;
            luni += luniPlus;
            zile -= luniPlus * zileLuna;
        }
        int ani = vechime.Ani;
        if (luni > 11)
        {
            // Programul vechi aduna mereu 1 an; e același lucru cât timp lunile nu trec de 23.
            int aniPlus = luni / 12;
            luni -= aniPlus * 12;
            ani += aniPlus;
        }
        return new VechimeMunca(ani, luni, zile, ore);
    }

    /// <summary>
    /// Zilele calendaristice din lună acoperite de concediile date (fiecare concediu tăiat la marginile lunii; un
    /// concediu fără una dintre date nu se numără).
    /// </summary>
    public static int ZileInConcedii(IEnumerable<(DateOnly? DeLa, DateOnly? PanaLa)> concedii, DateOnly luna)
    {
        var sfarsit = luna.AddMonths(1).AddDays(-1);
        int zile = 0;
        foreach (var (deLa, panaLa) in concedii)
        {
            if (deLa is not { } d || panaLa is not { } p || d > sfarsit || p < luna)
            {
                continue;
            }
            var de = d < luna ? luna : d;
            var pana = p > sfarsit ? sfarsit : p;
            zile += pana.DayNumber - de.DayNumber + 1;
        }
        return zile;
    }
}
