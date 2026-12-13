namespace Salarii.Calcul;

/// <summary>Norma unui contract pe o perioadă: 1 = normă întreagă, 0,5 = 4 ore din 8 ...</summary>
public sealed record NormaContract(DateOnly DeLa, decimal Norma);

/// <summary>Un contract, cu ce trebuie pentru numărul mediu de angajați al lunii (Ordinul ANPDPD 1001/2022).</summary>
public sealed record ContractFondHandicap
{
    public required long Marca { get; init; }
    public required long PersoanaId { get; init; }
    public DateOnly? DataAngajare { get; init; }
    /// <summary>Ultima zi a contractului (inclusă).</summary>
    public DateOnly? DataIncetare { get; init; }
    /// <summary>Persoana are un grad de handicap care se numără la cei 4% (inclusiv invaliditatea de gradul III).</summary>
    public bool CuHandicap { get; init; }
    /// <summary>Norma pe perioade (încadrările contractului); înainte de prima perioadă se ia prima.</summary>
    public IReadOnlyList<NormaContract> Norme { get; init; } = [];
    /// <summary>Zilele în care contractul nu se numără: concediu fără plată, contract suspendat, creșterea copilului.</summary>
    public IReadOnlyList<Perioada> Suspendari { get; init; } = [];
}

/// <param name="ProcentAngajati">Procentul obligatoriu de angajați cu handicap (4%).</param>
/// <param name="PragAngajati">De la câți angajați (numărul mediu) există obligația (50).</param>
/// <param name="ProcentSalariuMinim">Cât din salariul minim se plătește pentru un loc neocupat (100%).</param>
/// <param name="SalariuMinim">Salariul minim brut pe țară al lunii.</param>
public sealed record ParametriFondHandicap(decimal ProcentAngajati, decimal PragAngajati, decimal ProcentSalariuMinim, decimal SalariuMinim);

/// <summary>Cât a contat un contract în numărul mediu al lunii.</summary>
/// <param name="Zile">Zilele calendaristice în care s-a numărat.</param>
/// <param name="ZileNorma">Zilele înmulțite cu norma din fiecare zi (ex. 30 de zile cu jumătate de normă = 15).</param>
/// <param name="Echivalent">Partea contractului din numărul mediu: <c>ZileNorma / zilele lunii</c>, nerotunjită.</param>
public sealed record RandFondHandicap(long Marca, long PersoanaId, bool CuHandicap, int Zile, decimal ZileNorma, decimal Echivalent);

/// <param name="NumarMediuAngajati">Numărul mediu de angajați al lunii, cu două zecimale.</param>
/// <param name="NumarMediuCuHandicap">Numărul mediu al angajaților cu handicap, cu două zecimale.</param>
/// <param name="SubPrag">Sub pragul legii (50): nu există obligația.</param>
/// <param name="LocuriObligatorii">4% din numărul mediu, cu două zecimale (art. 4 din ordin).</param>
/// <param name="LocuriNeocupate">Locurile obligatorii minus angajații cu handicap (nu mai puțin de 0).</param>
/// <param name="Suma">Vărsământul lunii, în lei întregi (D100, obligația 810).</param>
public sealed record RezultatFondHandicap(DateOnly Luna, int ZileLuna, ParametriFondHandicap Parametri, decimal NumarMediuAngajati,
    decimal NumarMediuCuHandicap, bool SubPrag, decimal LocuriObligatorii, decimal LocuriNeocupate, decimal Suma,
    IReadOnlyList<RandFondHandicap> Randuri);

/// <summary>
/// Vărsământul pentru persoanele cu handicap neîncadrate (Legea 448/2006, art. 78 alin. 2–3, varianta a): spitalele cu cel
/// puțin 50 de angajați care nu au 4% angajați cu handicap plătesc lunar salariul minim pentru fiecare loc neocupat.
/// <para>
/// Numărul de angajați (Ordinul ANPDPD 1001/2022, art. 2–4): media efectivelor zilnice pe toate zilele calendaristice ale
/// lunii; cei cu fracțiune de normă se numără proporțional cu norma; nu se numără cei în concediu fără plată sau cu
/// contractul suspendat; în zilele nelucrătoare se ia efectivul din ziua lucrătoare dinainte, fără cei al căror contract
/// a încetat până atunci. Rezultatul procentului de 4% are două zecimale.
/// </para>
/// <para>
/// Programul vechi (<c>SumeUnitate</c>, „Fond handicap”) rotunjea locurile la număr întreg, număra orice contract care nu
/// era de 8 ore ca jumătate de normă, nu verifica pragul și număra fiecare persoană cu handicap o dată, întreagă. Aici
/// angajații cu handicap se numără ca ceilalți (pe zile și normă); legea nu spune altfel (întrebare pentru specialist).
/// </para>
/// </summary>
public static class CalculFondHandicap
{
    public static RezultatFondHandicap Calculeaza(DateOnly luna, IEnumerable<ContractFondHandicap> contracte, ICalendarLucru calendar,
        ParametriFondHandicap p)
    {
        var perioada = Perioada.Luna(luna);
        int zileLuna = perioada.PanaLa.Day;
        var randuri = new List<RandFondHandicap>();
        foreach (var c in contracte)
        {
            int zile = 0;
            decimal zileNorma = 0;
            foreach (var zi in perioada.Zile())
            {
                if (Norma(c, zi, calendar) is { } n && n > 0)
                {
                    zile++;
                    zileNorma += n;
                }
            }
            if (zile > 0)
            {
                randuri.Add(new RandFondHandicap(c.Marca, c.PersoanaId, c.CuHandicap, zile, zileNorma, zileNorma / zileLuna));
            }
        }

        decimal total = randuri.Sum(r => r.ZileNorma), cuHandicap = randuri.Where(r => r.CuHandicap).Sum(r => r.ZileNorma);
        decimal mediu = Doua(total / zileLuna), mediuHandicap = Doua(cuHandicap / zileLuna);
        bool subPrag = mediu < p.PragAngajati;
        // Din numărul mediu arătat (cu două zecimale), ca socoteala să se poată verifica pe hârtie.
        decimal obligatorii = subPrag ? 0 : Doua(mediu * p.ProcentAngajati / 100);
        decimal neocupate = Math.Max(0, obligatorii - mediuHandicap);
        decimal suma = Rotunjire.LaLeu(neocupate * p.SalariuMinim * p.ProcentSalariuMinim / 100);
        return new RezultatFondHandicap(perioada.DeLa, zileLuna, p, mediu, mediuHandicap, subPrag, obligatorii, neocupate, suma,
            randuri.OrderBy(r => r.Marca).ToList());
    }

    /// <summary>
    /// Norma cu care se numără contractul într-o zi (null = nu se numără). Într-o zi nelucrătoare se ia ziua lucrătoare
    /// dinainte (cu suspendările și norma de atunci), fără cei al căror contract nu mai există în ziua aceasta.
    /// </summary>
    private static decimal? Norma(ContractFondHandicap c, DateOnly zi, ICalendarLucru calendar)
    {
        bool lucratoare = calendar.EsteZiLucratoare(zi);
        // Într-o zi nelucrătoare nu se numără cei al căror contract a încetat în ziua aceea sau înainte (art. 3 alin. 3).
        if (c.DataIncetare is { } incetare && (incetare < zi || (!lucratoare && incetare == zi)))
        {
            return null;
        }
        var reper = lucratoare ? zi : ZiuaLucratoareDinainte(zi, calendar);
        if ((c.DataAngajare is { } angajare && angajare > reper) || (c.DataIncetare is { } inc && inc < reper))
        {
            return null;
        }
        if (c.Suspendari.Any(s => s.Contine(reper)))
        {
            return null;
        }
        var norma = c.Norme.Where(n => n.DeLa <= reper).MaxBy(n => n.DeLa) ?? c.Norme.MinBy(n => n.DeLa);
        return norma?.Norma ?? 1;
    }

    /// <summary>Prima zi lucrătoare dinaintea zilei (cel mult o lună înapoi; fără calendar, ziua însăși).</summary>
    private static DateOnly ZiuaLucratoareDinainte(DateOnly zi, ICalendarLucru calendar)
    {
        for (var z = zi.AddDays(-1); z >= zi.AddDays(-31); z = z.AddDays(-1))
        {
            if (calendar.EsteZiLucratoare(z))
            {
                return z;
            }
        }
        return zi;
    }

    private static decimal Doua(decimal x) => Math.Round(Math.Round(x, 9, MidpointRounding.AwayFromZero), 2, MidpointRounding.AwayFromZero);
}
