using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Salarii.Calcul;
using Salarii.Calcul.D112;
using Salarii.Date;
using Salarii.Domeniu;

namespace Salarii.Servicii.Contabilitate;

/// <summary>
/// Partea fiecărui contract din contribuțiile spitalului (cele care nu se rețin din salariu). Totalurile sunt exact cele
/// din D112 (obligațiile 480, 481, 482, 458, 459), împărțite pe contracte după baza fiecăruia, ca să se poată aduna pe
/// locuri de muncă sau pe surse de finanțare fără diferențe de rotunjire.
/// </summary>
/// <param name="Cam">Contribuția asiguratorie pentru muncă (CAM).</param>
/// <param name="CasConditiiDeosebite">CAS-ul angajatorului pentru condiții deosebite de muncă.</param>
/// <param name="CasConditiiSpeciale">CAS-ul angajatorului pentru condiții speciale de muncă.</param>
/// <param name="CasPlatitDeSpital">CAS-ul plătit de spital în numele salariatului, până la baza minimă (salariul minim).</param>
/// <param name="CassPlatitDeSpital">CASS-ul plătit de spital în numele salariatului, până la baza minimă.</param>
/// <param name="FondHandicap">
/// Partea contractului din vărsământul pentru persoanele cu handicap neîncadrate (D100, obligația 810), după cât a contat
/// în numărul mediu de angajați.
/// </param>
public sealed record SumeAngajator(decimal Cam, decimal CasConditiiDeosebite, decimal CasConditiiSpeciale, decimal CasPlatitDeSpital,
    decimal CassPlatitDeSpital, decimal FondHandicap = 0)
{
    public static readonly SumeAngajator Zero = new(0, 0, 0, 0, 0);
    public decimal Total => Cam + CasConditiiDeosebite + CasConditiiSpeciale + CasPlatitDeSpital + CassPlatitDeSpital + FondHandicap;
}

/// <summary>Un contract calculat al lunii, cu tot ce trebuie recapitulației și notei contabile.</summary>
/// <param name="Sindicat">Numele sindicatului (gol dacă nu e membru).</param>
public sealed record ContractLuna(long Marca, long PersoanaId, string Nume, string LocMunca, string OrdineLoc, string SursaFinantare,
    string Sindicat, RezultatCalcul Rezultat, SumeAngajator Angajator);

/// <summary>Procentele lunii, pentru textele documentelor („CAS 25%”).</summary>
public sealed record ProcenteLuna(decimal Cas, decimal Cass, decimal Cam, decimal CasConditiiDeosebite, decimal CasConditiiSpeciale);

/// <summary>Sumele unei luni calculate, pe contracte, plus denumirile din nomenclatoare.</summary>
public sealed record LunaContabila(DateOnly Luna, DateTimeOffset DataCalcul, ProcenteLuna Procente, List<ContractLuna> Contracte,
    IReadOnlyDictionary<long, string> Sporuri, IReadOnlyDictionary<long, string> Retineri)
{
    /// <summary>Vărsământul lunii pentru persoanele cu handicap neîncadrate (null dacă baza nu are parametrii lui).</summary>
    public RezultatFondHandicap? FondHandicap { get; init; }

    /// <summary>
    /// Setarea lunii „indemnizația de hrană intră în venitul brut”. Când e Nu, hrana se plătește peste venitul net (e în
    /// sumele adăugate la plată), deci nu e un venit din care se adună brutul (auditul, D14).
    /// </summary>
    public bool HranaInBrut { get; init; } = true;
}

/// <summary>
/// Citește o lună calculată pentru documentele contabile, din rezultatele păstrate la ultimul ei calcul (ca statul de
/// plată), și împarte contribuțiile spitalului pe contracte.
/// </summary>
public static class SumeLuna
{
    /// <summary>Lunile calculate în acest program (rezultatele aduse din programul vechi nu au toate datele), cea mai nouă prima.</summary>
    public static List<DateOnly> LuniCalculate(SalariiDbContext db) =>
        db.Rezultate.AsNoTracking().Where(r => !r.VersiuneMotor.StartsWith(ServiciuD112.VersiuneProgramVechi))
            .Select(r => r.Luna).Distinct().OrderByDescending(l => l).ToList();

    /// <param name="ce">Documentul cerut, pentru mesajul de la o lună necalculată.</param>
    public static LunaContabila Citeste(SalariiDbContext db, ProtectieCnp protectie, DateOnly? luna, string ce = "recapitulația și nota contabilă")
    {
        var luni = LuniCalculate(db);
        if (luna is null && luni.Count == 0)
        {
            throw new CerereInvalidaException($"Nicio lună nu e calculată încă: {ce} se fac după „Calculează luna”.");
        }
        var l = luna is { } z ? LuniSpital.PrimaZiDinLuna(z) : luni[0];
        if (!luni.Contains(l))
        {
            throw new CerereInvalidaException($"Luna {l:MM.yyyy} nu e calculată în acest program: {ce} se fac după „Calculează luna”.");
        }

        // Sumele păstrate la ultimul calcul (aceleași ca statul de plată și fluturașii, chiar dacă regulile sau datele
        // s-au schimbat după aceea). Partea spitalului se socotește din ele cu regulile D112.
        var date = DateSpital.CitesteDin(db);
        var conversie = new ConversieMotor(date, l, protectie);
        var p = conversie.Parametri;
        var dupaId = date.Contracte.ToDictionary(c => c.Id);
        var pastrate = db.Rezultate.AsNoTracking().Where(r => r.Luna == l).AsEnumerable()
            .Where(r => dupaId.ContainsKey(r.ContractId))
            .Select(r => (Contract: dupaId[r.ContractId], Rezultat: JsonSerializer.Deserialize<RezultatCalcul>(r.RezultatComplet)!))
            .OrderBy(x => x.Contract.Marca).ToList();
        var contracteD112 = new List<ContractD112>();
        foreach (var (c, r) in pastrate)
        {
            try
            {
                contracteD112.Add(conversie.ContractD112(c, conversie.Intrare(c), r));
            }
            catch (Exception e) when (e is InvalidOperationException or DateInvalideException or KeyNotFoundException)
            {
                throw new CerereInvalidaException($"Marca {c.Marca}: datele contractului nu mai sunt complete pentru {l:MM.yyyy} ({e.Message}).");
            }
        }
        AngajatorD112 angajator;
        try
        {
            angajator = CalculD112.Angajator(CalculD112.Asigurati(contracteD112, p), p);
        }
        catch (InvalidOperationException e)
        {
            throw new CerereInvalidaException($"Contribuțiile spitalului nu s-au putut calcula (ca în D112): {e.Message}");
        }
        var angajatorPeMarca = ImparteContributii(contracteD112, angajator);
        var fond = conversie.FondHandicap();
        if (fond is not null)
        {
            // Vărsământul se împarte pe contractele calculate după cât a contat fiecare în numărul mediu de angajați.
            var echivalent = fond.Randuri.ToDictionary(x => x.Marca, x => x.Echivalent);
            var marci = pastrate.Select(x => x.Contract.Marca).ToList();
            var parti = Imparte(fond.Suma, marci.Select(m => echivalent.GetValueOrDefault(m)).ToList());
            for (int i = 0; i < marci.Count; i++)
            {
                angajatorPeMarca[marci[i]] = angajatorPeMarca.GetValueOrDefault(marci[i], SumeAngajator.Zero) with { FondHandicap = parti[i] };
            }
        }

        var contracte = db.Contracte.AsNoTracking().Include(c => c.Incadrari).ToDictionary(c => c.Marca);
        var persoane = db.Persoane.AsNoTracking().Select(x => new { x.Id, x.Nume, x.Prenume }).ToDictionary(x => x.Id);
        var locuri = db.LocuriMunca.AsNoTracking().ToDictionary(x => x.Id, x => (Denumire: x.Denumire.Trim(), x.Ordine));
        var sindicate = db.Sindicate.AsNoTracking().ToDictionary(x => x.Id, x => x.Denumire.Trim());
        // Sursa de finanțare și sindicatul nu au istoric: într-o lună închisă, cele de la închidere (auditul, C2).
        var deLaLuna = pastrate.ToDictionary(x => x.Contract.Marca, x => conversie.DateFaraIstoric(x.Contract));
        var lista = pastrate.Select(pr =>
        {
            var (c, r) = (contracte[pr.Contract.Marca], pr.Rezultat);
            var fara = deLaLuna[c.Marca];
            var inc = LuniSpital.IncadrareLa(c, l);
            var loc = inc?.LocMuncaId is { } idl && locuri.TryGetValue(idl, out var x) ? x : ("Fără loc de muncă", "~");
            string nume = persoane.TryGetValue(c.PersoanaId, out var pers) ? $"{pers.Nume.Trim()} {pers.Prenume.Trim()}" : "";
            string sindicat = !fara.MembruSindicat ? ""
                : fara.SindicatId is { } ids && sindicate.TryGetValue(ids, out var ds) && ds.Length > 0 ? ds : "Sindicat";
            return new ContractLuna(r.Marca, c.PersoanaId, nume, loc.Item1, loc.Item2, fara.SursaFinantare.Trim(), sindicat, r,
                angajatorPeMarca.GetValueOrDefault(r.Marca, SumeAngajator.Zero));
        }).OrderBy(x => x.OrdineLoc, StringComparer.Ordinal).ThenBy(x => x.LocMunca, StringComparer.CurrentCulture).ThenBy(x => x.Marca).ToList();

        var f = p.Fiscal;
        var dataCalcul = db.Rezultate.AsNoTracking().Where(r => r.Luna == l).Max(r => r.DataCalcul);
        return new LunaContabila(l, dataCalcul,
            new ProcenteLuna(f.ProcentCas, f.ProcentCass, f.ProcentCam, f.ProcentCasAngajatorDeosebite, f.ProcentCasAngajatorSpeciale),
            lista,
            db.Sporuri.AsNoTracking().ToDictionary(s => s.Id, s => Text.Prima(s.Denumire.Trim())),
            db.TipuriRetinere.AsNoTracking().ToDictionary(t => t.Id, t => Text.Prima(t.Denumire.Trim())))
        {
            FondHandicap = fond,
            HranaInBrut = p.Setari.NormaHranaInVenitBrut,
        };
    }

    /// <summary>Contribuțiile spitalului din D112, împărțite pe mărci după baza fiecărui contract.</summary>
    public static Dictionary<long, SumeAngajator> ImparteContributii(IReadOnlyList<ContractD112> contracte, AngajatorD112 angajator)
    {
        decimal Datorat(string cod) => angajator.A.Where(o => o.A_codOblig == cod).Sum(o => o.A_datorat);
        CategorieConditiiMunca Categorie(ContractD112 c) =>
            NomenclatoareAnaf.Conditii(c.ConditiiMunca)?.Categorie ?? CategorieConditiiMunca.Normale;
        decimal BazaCas(ContractD112 c, CategorieConditiiMunca cat) => Categorie(c) == cat
            ? c.Rezultat.Contributii.BazaCas + c.Rezultat.ConcediiMedicale.Sum(m => m.SumaIndemnizatieAngajator + m.SumaIndemnizatieBuget)
            : 0;

        var cam = Imparte(Datorat("480"), contracte.Select(c => c.Rezultat.BazaCam).ToList());
        var deosebite = Imparte(Datorat("481"), contracte.Select(c => BazaCas(c, CategorieConditiiMunca.Deosebite)).ToList());
        var speciale = Imparte(Datorat("482"), contracte.Select(c => BazaCas(c, CategorieConditiiMunca.Speciale)).ToList());
        var cas = Imparte(Datorat("458"), contracte.Select(c => c.Rezultat.Contributii.BazaCasUnitate).ToList());
        var cass = Imparte(Datorat("459"), contracte.Select(c => c.Rezultat.Contributii.BazaCassUnitate).ToList());
        return contracte.Select((c, i) => (c.Intrare.Marca, Sume: new SumeAngajator(cam[i], deosebite[i], speciale[i], cas[i], cass[i])))
            .ToDictionary(x => x.Marca, x => x.Sume);
    }

    /// <summary>
    /// Împarte o sumă în lei întregi proporțional cu ponderile; leii rămași din rotunjire merg la cele mai mari zecimale
    /// (suma părților e exact totalul). Fără ponderi, totul merge la primul.
    /// </summary>
    public static decimal[] Imparte(decimal total, IReadOnlyList<decimal> ponderi)
    {
        var parti = new decimal[ponderi.Count];
        if (total == 0 || parti.Length == 0)
        {
            return parti;
        }
        decimal suma = ponderi.Where(x => x > 0).Sum();
        if (suma == 0)
        {
            parti[0] = total;
            return parti;
        }
        var exact = ponderi.Select(x => x > 0 ? total * x / suma : 0).ToArray();
        for (int i = 0; i < parti.Length; i++)
        {
            parti[i] = decimal.Floor(exact[i]);
        }
        decimal rest = total - parti.Sum();
        foreach (int i in Enumerable.Range(0, parti.Length).Where(i => ponderi[i] > 0)
                     .OrderByDescending(i => exact[i] - parti[i]).ThenByDescending(i => ponderi[i]).Take((int)rest))
        {
            parti[i] += 1;
        }
        return parti;
    }
}

internal static class Text
{
    private static readonly System.Globalization.CultureInfo Ro = System.Globalization.CultureInfo.GetCultureInfo("ro-RO");

    /// <summary>„POPRIRE” → „Poprire”: denumirile vechi sunt cu litere mari.</summary>
    public static string Prima(string text) =>
        text.Length == 0 || text.Any(char.IsLower) ? text : text[..1] + text[1..].ToLower(Ro);
}
