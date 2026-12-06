using Microsoft.EntityFrameworkCore;
using Salarii.Date;
using Salarii.Domeniu;

namespace Salarii.Servicii;

// Setările spitalului și parametrii legali, pentru ecranul de setări. O setare schimbată se aplică din luna de lucru
// înainte: lunile închise păstrează valoarea de atunci (o lună recalculată dă același rezultat).

public sealed record PerioadaValoareDto(DateOnly ValabilDeLa, DateOnly? ValabilPanaLa, string Valoare);

/// <param name="Valoare">Valoarea din luna de lucru, în formatul fix al setărilor (1/0, numere cu punct, date aaaa-ll-zz).</param>
/// <param name="Implicita">Spitalul nu a dat o valoare: se folosește cea implicită.</param>
/// <param name="Istoric">Toate perioadele, cea mai nouă prima.</param>
public sealed record SetareDto(string Cod, string Denumire, TipSetare Tip, string Explicatie, string Valoare, bool Implicita,
    List<PerioadaValoareDto> Istoric);

public sealed record GrupaSetariDto(string Titlu, List<SetareDto> Setari);

/// <param name="BazeCalcul">Ce se poate alege la setările „baza de calcul” (cod și denumire).</param>
public sealed record SetariDto(DateOnly Luna, List<GrupaSetariDto> Grupe, List<ElementCodDto> BazeCalcul);

public sealed record ElementCodDto(string Cod, string Denumire);

public sealed record SetareDate(string Valoare);

/// <param name="AdaugatDeSpital">Valoarea a adăugat-o administratorul spitalului, nu vine din actualizarea programului.</param>
public sealed record PerioadaParametruDto(DateOnly ValabilDeLa, DateOnly? ValabilPanaLa, decimal Valoare, bool AdaugatDeSpital);

/// <param name="Valoare">Valoarea din luna de lucru; gol = nu se aplică în luna de lucru.</param>
public sealed record ParametruDto(string Cod, string Denumire, string Unitate, decimal? Valoare, List<PerioadaParametruDto> Istoric);

/// <param name="Valoare">Numărul, ca text („4.325”, „2,25”); pentru da/nu: 1 sau 0.</param>
/// <param name="DinLuna">Prima zi a lunii de la care se aplică: luna de lucru sau una de după ea.</param>
public sealed record ParametruNouDate(string? Valoare, DateOnly? DinLuna);

public sealed record GrupaParametriDto(string Titlu, List<ParametruDto> Parametri);

/// <param name="Procent">În procente (10 = 10%).</param>
public sealed record TransaImpozitDto(decimal VenitDeLa, decimal VenitPanaLa, decimal Procent);

/// <param name="Procent">În procente (55 = 55%).</param>
public sealed record ProcentConcediuMedicalDto(string CodIndemnizatie, int ZileDeLa, int ZilePanaLa, decimal Procent);

public sealed record ParametriLegaliDto(DateOnly Luna, List<GrupaParametriDto> Grupe, List<TransaImpozitDto> Impozit,
    List<ProcentConcediuMedicalDto> ProcenteConcediuMedical);

public sealed class ServiciuSetari(SalariiDbContext db)
{
    // ------------------------------------------------------------------ setările spitalului

    public SetariDto Setari()
    {
        var luna = new LuniSpital(db).LunaDeLucru();
        var toate = db.Setari.AsNoTracking().ToList();
        var peCod = toate.ToLookup(s => s.Cod);
        var setariLuna = new SetariLuna(toate, luna);

        SetareDto dto(string cod)
        {
            var d = SetariSpital.Definitie(cod);
            var randuri = peCod[cod].OrderByDescending(s => s.ValabilDeLa).ToList();
            bool areValoare = randuri.Any(s => ValabilaIn(s, luna));
            return new SetareDto(cod, d.Denumire, d.Tip, d.Explicatie, setariLuna.Text(cod), !areValoare,
                randuri.Select(s => new PerioadaValoareDto(s.ValabilDeLa, s.ValabilPanaLa, s.Valoare.Trim())).ToList());
        }

        return new SetariDto(luna,
            SetariSpital.Grupe.Select(g => new GrupaSetariDto(g.Titlu, g.Coduri.Select(dto).ToList())).ToList(),
            BazeCalcul());
    }

    /// <summary>Bazele de calcul cunoscute și câmpurile importate din fișa veche (doar la spitalele importate).</summary>
    private List<ElementCodDto> BazeCalcul()
    {
        var cunoscute = SetariSpital.BazeCalcul.Select(b => new ElementCodDto(b.Cod, b.Denumire)).ToList();
        var importate = db.ValoriReferinta.AsNoTracking().Select(v => v.Cod).Distinct().AsEnumerable()
            .Select(c => c.Trim().ToUpperInvariant())
            .Where(c => c.Length > 0 && cunoscute.All(b => b.Cod != c))
            .Distinct().Order()
            .Select(c => new ElementCodDto(c, $"Câmpul {c} din fișa veche"));
        return [.. cunoscute, .. importate];
    }

    /// <summary>
    /// Schimbă o setare din luna de lucru înainte. Perioada care era în vigoare se încheie la sfârșitul lunii
    /// dinainte; dacă ea începea chiar în luna de lucru, doar i se schimbă valoarea.
    /// </summary>
    public SetareDto SalveazaSetare(string cod, SetareDate d)
    {
        if (!SetariSpital.Exista(cod))
        {
            throw new CerereInvalidaException("Setarea nu există. Reîncărcați pagina.");
        }
        var def = SetariSpital.Definitie(cod);
        string valoare = Normalizeaza(def, d.Valoare ?? "");

        var v = new Validare();
        if (SetariSpital.Verifica(cod, valoare) is { } eroare)
        {
            v.Adauga("valoare", eroare);
        }
        else if (VerificaLegaturi(def, valoare) is { } eroare2)
        {
            v.Adauga("valoare", eroare2);
        }
        v.AruncaDacaAreProbleme();

        var luna = new LuniSpital(db).LunaDeLucru();
        var randuri = db.Setari.Where(s => s.Cod == cod).OrderBy(s => s.ValabilDeLa).ToList();
        var curenta = randuri.LastOrDefault(s => ValabilaIn(s, luna));
        string actuala = curenta?.Valoare.Trim() ?? def.ValoareImplicita;
        if (actuala != valoare)
        {
            if (curenta is not null && curenta.ValabilDeLa >= luna)
            {
                // Înapoi la valoarea lunii dinainte: perioada din luna de lucru dispare, cea veche continuă.
                var dinainte = randuri.LastOrDefault(s => s.ValabilPanaLa == luna.AddDays(-1));
                if (dinainte is not null && dinainte.Valoare.Trim() == valoare)
                {
                    dinainte.ValabilPanaLa = curenta.ValabilPanaLa;
                    db.Setari.Remove(curenta);
                }
                else
                {
                    curenta.Valoare = valoare;
                }
            }
            else
            {
                // Până unde ține valoarea nouă: cât ținea cea veche sau, fără ea, până la următoarea perioadă stabilită.
                DateOnly? panaLa = curenta is not null
                    ? curenta.ValabilPanaLa
                    : randuri.FirstOrDefault(s => s.ValabilDeLa > luna)?.ValabilDeLa.AddDays(-1);
                if (curenta is not null)
                {
                    curenta.ValabilPanaLa = luna.AddDays(-1);
                }
                db.Setari.Add(new Setare { Cod = cod, ValabilDeLa = luna, ValabilPanaLa = panaLa, Valoare = valoare });
            }
            db.SaveChanges();
        }
        return Setari().Grupe.SelectMany(g => g.Setari).Single(s => s.Cod == cod);
    }

    private static bool ValabilaIn(Setare s, DateOnly luna) =>
        s.ValabilDeLa <= LuniSpital.Sfarsit(luna) && (s.ValabilPanaLa is null || s.ValabilPanaLa >= luna);

    private static string Normalizeaza(DefinitieSetare d, string valoare)
    {
        string v = valoare.Trim();
        return d.Tip switch
        {
            TipSetare.Numar or TipSetare.Suma or TipSetare.Procent => v.Replace(',', '.'),
            TipSetare.BazaCalcul or TipSetare.CasaSanatate => v.ToUpperInvariant(),
            TipSetare.TipRetinere or TipSetare.TipSpor when v.Length == 0 => "0",
            TipSetare.ListaTipuriGarda => string.Join(",", v.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(x => long.TryParse(x, out var id) ? id.ToString(System.Globalization.CultureInfo.InvariantCulture) : x).Distinct().Order()),
            _ => v,
        };
    }

    /// <summary>Ce nu se vede din valoarea singură: tipurile alese există, formula și baza de calcul sunt cunoscute.</summary>
    private string? VerificaLegaturi(DefinitieSetare d, string valoare)
    {
        switch (d.Tip)
        {
            case TipSetare.TipRetinere when valoare != "0" && db.TipuriRetinere.Find(long.Parse(valoare)) is null:
            case TipSetare.TipSpor when valoare != "0" && db.Sporuri.Find(long.Parse(valoare)) is null:
                return $"„{d.Denumire}”: alegeți din listă (cea aleasă nu mai există).";
            case TipSetare.ListaTipuriGarda:
                var tipuri = db.TipuriGarda.Select(t => t.Id).ToHashSet();
                return valoare.Split(',', StringSplitOptions.RemoveEmptyEntries).Any(x => !tipuri.Contains(long.Parse(x)))
                    ? $"„{d.Denumire}”: alegeți tipurile de gardă din listă." : null;
            case TipSetare.Formula:
                return Salarii.Calcul.CalculSalariu.VerificaFormulaSindicat(valoare);
            case TipSetare.BazaCalcul when valoare.Length > 0 && valoare != "SALBAZARLZ" && BazeCalcul().All(b => b.Cod != valoare):
                return $"„{d.Denumire}”: alegeți baza de calcul din listă.";
            default:
                return null;
        }
    }

    // ------------------------------------------------------------------ parametrii legali

    public ParametriLegaliDto ParametriLegali()
    {
        var luna = new LuniSpital(db).LunaDeLucru();
        var sfarsit = LuniSpital.Sfarsit(luna);
        bool inLuna(DateOnly deLa, DateOnly? panaLa) => deLa <= sfarsit && (panaLa is null || panaLa >= luna);

        var parametri = db.ParametriLegali.AsNoTracking().ToList().ToLookup(p => p.Cod);
        ParametruDto dto(DefinitieParametru d)
        {
            var randuri = parametri[d.Cod].OrderByDescending(p => p.ValabilDeLa).ToList();
            var curent = randuri.FirstOrDefault(p => inLuna(p.ValabilDeLa, p.ValabilPanaLa));
            return new ParametruDto(d.Cod, d.Denumire, d.Unitate, curent?.Valoare,
                randuri.Select(p => new PerioadaParametruDto(p.ValabilDeLa, p.ValabilPanaLa, p.Valoare, p.AdaugatDeSpital)).ToList());
        }

        var impozit = db.GrilaImpozit.AsNoTracking().ToList()
            .Where(t => inLuna(t.ValabilDeLa, t.ValabilPanaLa)).OrderBy(t => t.VenitDeLa)
            .Select(t => new TransaImpozitDto(t.VenitDeLa, t.VenitPanaLa, t.Procent * 100)).ToList();
        var procenteCm = db.ProcenteConcediuMedical.AsNoTracking().ToList()
            .Where(p => inLuna(p.ValabilDeLa, p.ValabilPanaLa)).OrderBy(p => p.CodIndemnizatie).ThenBy(p => p.ZileDeLa)
            .Select(p => new ProcentConcediuMedicalDto(p.CodIndemnizatie.Trim(), p.ZileDeLa, p.ZilePanaLa, p.Procent * 100)).ToList();

        return new ParametriLegaliDto(luna,
            DefinitiiParametri.Grupe.Select(g => new GrupaParametriDto(g.Titlu, g.Parametri.Select(dto).ToList())).ToList(),
            impozit, procenteCm);
    }

    /// <summary>
    /// Valoarea nouă a unui parametru legal, adăugată de administratorul spitalului când legea s-a schimbat și
    /// actualizarea programului nu a sosit încă. Se aplică dintr-o lună deschisă (luna de lucru sau una de după ea):
    /// perioada în vigoare atunci se încheie cu o zi înainte, iar valoarea nouă ține cât ținea ea. Lunile închise nu
    /// se schimbă. Dacă valoarea nouă e aceeași cu cea de dinainte, perioada adăugată dispare.
    /// </summary>
    public ParametruDto AdaugaValoareParametru(string cod, ParametruNouDate d)
    {
        var def = DefinitiiParametri.Grupe.SelectMany(g => g.Parametri).FirstOrDefault(p => p.Cod == cod)
            ?? throw new CerereInvalidaException("Parametrul nu există. Reîncărcați pagina.");
        var lunaDeLucru = new LuniSpital(db).LunaDeLucru();

        var v = new Validare();
        decimal valoare = 0;
        if (CitesteNumar(d.Valoare) is not { } numar)
        {
            v.Adauga("valoare", def.Unitate == DefinitiiParametri.DaNu ? "Alegeți Da sau Nu." : "Scrieți un număr.");
        }
        else if (VerificaValoareParametru(def, numar) is { } eroare)
        {
            v.Adauga("valoare", eroare);
        }
        else
        {
            valoare = numar;
        }
        if (d.DinLuna is not { } dinLuna)
        {
            v.Adauga("dinLuna", "Alegeți luna de la care se aplică.");
        }
        else if (dinLuna.Day != 1 || dinLuna < lunaDeLucru)
        {
            v.Adauga("dinLuna", "Alegeți luna de lucru sau o lună de după ea: lunile închise nu se schimbă.");
        }
        v.AruncaDacaAreProbleme();
        var deLa = d.DinLuna!.Value;

        var randuri = db.ParametriLegali.Where(p => p.Cod == cod).OrderBy(p => p.ValabilDeLa).ToList();
        var curent = randuri.LastOrDefault(p => p.ValabilDeLa <= deLa && (p.ValabilPanaLa is null || p.ValabilPanaLa >= deLa));
        if (curent is null || curent.Valoare != valoare)
        {
            if (curent is not null && curent.ValabilDeLa == deLa)
            {
                // Perioada începe chiar din luna aleasă: i se schimbă valoarea sau, dacă revine la valoarea de dinainte,
                // dispare și perioada de dinainte continuă.
                var dinainte = randuri.LastOrDefault(p => p.ValabilPanaLa == deLa.AddDays(-1));
                if (dinainte is not null && dinainte.Valoare == valoare)
                {
                    dinainte.ValabilPanaLa = curent.ValabilPanaLa;
                    db.ParametriLegali.Remove(curent);
                }
                else
                {
                    curent.Valoare = valoare;
                    curent.AdaugatDeSpital = true;
                }
            }
            else
            {
                DateOnly? panaLa = curent is not null
                    ? curent.ValabilPanaLa
                    : randuri.FirstOrDefault(p => p.ValabilDeLa > deLa)?.ValabilDeLa.AddDays(-1);
                if (curent is not null)
                {
                    curent.ValabilPanaLa = deLa.AddDays(-1);
                }
                db.ParametriLegali.Add(new ParametruLegal
                {
                    Cod = cod, ValabilDeLa = deLa, ValabilPanaLa = panaLa, Valoare = valoare, AdaugatDeSpital = true,
                });
            }
            db.SaveChanges();
        }
        return ParametriLegali().Grupe.SelectMany(g => g.Parametri).Single(p => p.Cod == cod);
    }

    /// <summary>„4.325”, „4325”, „2,25”, „2.25” → număr; „4.325” cu exact trei cifre după punct înseamnă mii.</summary>
    private static decimal? CitesteNumar(string? text)
    {
        string t = (text ?? "").Trim().Replace(" ", "");
        if (t.Length == 0)
        {
            return null;
        }
        if (System.Text.RegularExpressions.Regex.IsMatch(t, @"^\d{1,3}(\.\d{3})+(,\d+)?$"))
        {
            t = t.Replace(".", "");
        }
        t = t.Replace(',', '.');
        return decimal.TryParse(t, System.Globalization.NumberStyles.AllowDecimalPoint,
            System.Globalization.CultureInfo.InvariantCulture, out var n) ? n : null;
    }

    private static string? VerificaValoareParametru(DefinitieParametru d, decimal n)
    {
        bool intreg = n == decimal.Truncate(n);
        return d.Unitate switch
        {
            DefinitiiParametri.DaNu when n is not (0 or 1) => "Alegeți Da sau Nu.",
            "lei" when n < 0 || n > 1_000_000 => "Scrieți o sumă între 0 și 1.000.000 de lei.",
            "lei" when decimal.Round(n, 2) != n => "Scrieți suma cu cel mult două zecimale.",
            "ore" when n <= 0 || n > 24 => "Scrieți un număr de ore între 1 și 24.",
            "ani" when !intreg || n < 0 || n > 100 => "Scrieți numărul de ani, fără zecimale.",
            "%" or "% din salariul minim" or "puncte procentuale" when n < 0 || n > 100 => "Scrieți un procent între 0 și 100.",
            _ when decimal.Round(n, 4) != n => "Scrieți numărul cu cel mult patru zecimale.",
            _ => null,
        };
    }
}
