using Microsoft.EntityFrameworkCore;
using Salarii.Calcul.D112;
using Salarii.Date;
using Salarii.Domeniu;

namespace Salarii.Catalog;

/// <summary>Datele de identificare ale spitalului (folosite și în D112): numele, CUI-ul și adresa.</summary>
public sealed record SpitalDate(string? Nume, string? Cui, string? Adresa);

public sealed record AdministratorNouDate(string? Email, string? NumeComplet);

/// <param name="DinSablon">
/// Configurarea din șablonul național (spitalele care încep cu datele introduse în program). Fără ea baza rămâne goală,
/// pentru importul din programul vechi.
/// </param>
public sealed record SpitalNouDate(string? Cod, string? Nume, string? Cui, string? Adresa, bool DinSablon, AdministratorNouDate? Administrator);

/// <param name="Configurat">Are parametrii legali și nomenclatoarele (din șablon sau din import).</param>
/// <param name="Angajati">Persoanele cu un contract neîncetat în luna de lucru (sau azi, dacă nu există încă o lună).</param>
/// <param name="ProblemaBaza">Mesajul pentru super-admin dacă baza spitalului nu se poate citi.</param>
/// <param name="DataExport">Ultimul export complet al datelor.</param>
/// <param name="DataStergere">Datele au fost șterse definitiv (rămâne doar rândul din catalog).</param>
/// <param name="StergereDe">De la ce dată se pot șterge datele (după dezactivare și export); gol = încă nu.</param>
/// <param name="ProblemaCheie">Mesajul pentru super-admin dacă cheia CNP lipsește sau nu e a spitalului.</param>
public sealed record StareSpitalDto(string Cod, string Nume, string Cui, string Adresa, bool Activ, DateTimeOffset DataCreare,
    DateTimeOffset? DataDezactivare, bool Configurat, int Angajati, DateOnly? LunaDeLucru, DateOnly? UltimaLunaInchisa, int Conturi,
    string? ProblemaBaza, DateTimeOffset? DataExport = null, DateTimeOffset? DataStergere = null, DateTimeOffset? StergereDe = null,
    string? ProblemaCheie = null)
{
    /// <summary>Datele se pot șterge acum.</summary>
    public bool PoateFiSters => StergereDe is { } de && de <= DateTimeOffset.UtcNow;
}

/// <param name="Cod">Codul spitalului, tastat din nou ca să se confirme ștergerea.</param>
public sealed record StergereDate(string? Cod);

/// <summary>Spitalul pus în funcțiune și parola provizorie a primului lui administrator, arătată o singură dată.</summary>
public sealed record SpitalPusInFunctiuneDto(StareSpitalDto Spital, ContCuParolaDto Administrator);

/// <summary>
/// Modulul de administrare (super-admin): lista spitalelor cu starea lor, punerea în funcțiune a unui spital nou dintr-un
/// singur pas (baza și cheia CNP, configurarea din șablon, primul administrator cu parolă provizorie), datele spitalului și
/// conturile lui. Conturile folosesc aceleași reguli ca la administratorul spitalului (<see cref="ServiciuConturiSpital"/>).
/// </summary>
public sealed class ServiciuAdministrare(CatalogDbContext catalog, ServiciuSpitale spitale, ServiciuConturiSpital conturi)
{
    public async Task<List<StareSpitalDto>> SpitaleAsync()
    {
        var lista = await catalog.Spitale.AsNoTracking().OrderByDescending(s => s.Activ).ThenBy(s => s.Nume).ToListAsync();
        var nrConturi = await catalog.Users.Where(u => u.SpitalId != null).GroupBy(u => u.SpitalId!.Value)
            .Select(g => new { g.Key, Nr = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Nr);
        return lista.Select(s => Stare(s, nrConturi.GetValueOrDefault(s.Id))).ToList();
    }

    public async Task<StareSpitalDto> SpitalAsync(string cod)
    {
        var s = spitale.Gaseste(cod);
        return Stare(s, await catalog.Users.CountAsync(u => u.SpitalId == s.Id));
    }

    /// <summary>
    /// Un spital nou, gata de lucru: baza lui de date (cu migrările) și cheia CNP, configurarea din șablonul național (dacă
    /// s-a cerut) și contul primului administrator, cu parolă provizorie. Toate datele se verifică înainte să se creeze ceva.
    /// </summary>
    public async Task<SpitalPusInFunctiuneDto> PuneInFunctiuneAsync(SpitalNouDate d, string idEu, string utilizator)
    {
        var v = new Validare();
        string cod = (d.Cod ?? "").Trim();
        if (cod.Length == 0)
        {
            v.Adauga("cod", "Scrieți codul spitalului (ex. sm_pitesti).");
        }
        else if (!CodSpital.EsteValid(cod))
        {
            v.Adauga("cod", cod.Contains(CodSpital.SufixRezervat, StringComparison.Ordinal)
                ? $"Codul nu poate conține „{CodSpital.SufixRezervat}” (e folosit de refacerea din copie)."
                : "Codul are 2–30 de caractere: litere mici fără diacritice, cifre și „_”, începând cu o literă.");
        }
        else if (await catalog.Spitale.AnyAsync(s => s.Cod == cod))
        {
            v.Adauga("cod", $"Există deja un spital cu codul „{cod}”. Alegeți alt cod.");
        }
        var date = await VerificaDate(v, new SpitalDate(d.Nume, d.Cui, d.Adresa), null);

        var a = d.Administrator ?? new AdministratorNouDate(null, null);
        string email = (a.Email ?? "").Trim();
        v.Verifica(email.Length > 0, "administrator.email", "Scrieți adresa de e-mail a administratorului spitalului.");
        v.Verifica(email.Length == 0 || System.Net.Mail.MailAddress.TryCreate(email, out _), "administrator.email",
            "Adresa de e-mail nu e validă.");
        v.Verifica(!string.IsNullOrWhiteSpace(a.NumeComplet), "administrator.numeComplet", "Scrieți numele și prenumele administratorului.");
        if (email.Length > 0 && await catalog.Users.AnyAsync(u => u.NormalizedEmail == email.ToUpperInvariant()))
        {
            v.Adauga("administrator.email", "Există deja un cont cu acest e-mail.");
        }
        v.AruncaDacaAreProbleme();

        var spital = spitale.Creeaza(new SpitalNou(cod, date.Nume!, date.Cui!, date.Adresa!));
        if (d.DinSablon)
        {
            spitale.AplicaSablonNational(spital, utilizator);
        }
        var admin = await conturi.AdaugaAsync(spital, idEu, new ContNouDate(email, a.NumeComplet, Roluri.AdministratorSpital));
        return new SpitalPusInFunctiuneDto(await SpitalAsync(cod), admin);
    }

    /// <summary>Numele, CUI-ul și adresa unui spital (codul nu se schimbă: e numele bazei lui de date și al cheii).</summary>
    public async Task<StareSpitalDto> ModificaAsync(string cod, SpitalDate d)
    {
        var s = Nesters(cod);
        var v = new Validare();
        var date = await VerificaDate(v, d, s.Id);
        v.AruncaDacaAreProbleme();
        s.Nume = date.Nume!;
        s.Cui = date.Cui!;
        s.Adresa = date.Adresa!;
        await catalog.SaveChangesAsync();
        return await SpitalAsync(cod);
    }

    /// <summary>Configurarea din șablon a unui spital lăsat gol (de ex. dacă nu mai vine importul din programul vechi).</summary>
    public async Task<StareSpitalDto> AplicaSablonAsync(string cod, string utilizator)
    {
        spitale.AplicaSablonNational(Nesters(cod), utilizator);
        return await SpitalAsync(cod);
    }

    /// <summary>Câte zile trec de la dezactivare până când datele se pot șterge (plasa de siguranță dacă exportul se pierde).</summary>
    public const int ZileInainteDeStergere = 30;

    /// <summary>
    /// Încetarea contractului, pasul 1: conturile spitalului nu mai pot intra, iar datele nu se mai schimbă (nici
    /// parametrii trimiși central, nici migrările). Se poate anula cu <see cref="ReactiveazaAsync"/>.
    /// </summary>
    public async Task<StareSpitalDto> DezactiveazaAsync(string cod)
    {
        var s = Nesters(cod);
        if (!s.Activ)
        {
            throw new CerereInvalidaException("Spitalul e deja dezactivat.");
        }
        s.Activ = false;
        s.DataDezactivare = DateTimeOffset.UtcNow;
        await catalog.SaveChangesAsync();
        return await SpitalAsync(cod);
    }

    /// <summary>Spitalul lucrează din nou (contractul continuă); datele lui sunt neatinse.</summary>
    public async Task<StareSpitalDto> ReactiveazaAsync(string cod)
    {
        var s = Nesters(cod);
        if (s.Activ)
        {
            throw new CerereInvalidaException("Spitalul e deja activ.");
        }
        // Cât a fost dezactivat, programul s-a putut actualiza: baza lui se aduce la zi înainte să se lucreze în ea.
        spitale.Migreaza(s);
        s.Activ = true;
        s.DataDezactivare = null;
        await catalog.SaveChangesAsync();
        return await SpitalAsync(cod);
    }

    /// <summary>Spitalul cu date, pentru export (oricând, cât datele există).</summary>
    public Spital PentruExport(string cod)
    {
        var s = Nesters(cod);
        // Exportul citește baza cu entitățile de acum: o bază rămasă în urmă se aduce întâi la zi (auditul, R10).
        spitale.Migreaza(s);
        return s;
    }

    /// <summary>Notează exportul complet al datelor (după ce arhiva s-a făcut).</summary>
    public async Task ExportFacutAsync(string cod)
    {
        var s = Nesters(cod);
        s.DataExport = DateTimeOffset.UtcNow;
        await catalog.SaveChangesAsync();
    }

    /// <summary>
    /// Încetarea contractului, pasul 3: ștergerea definitivă a bazei spitalului, a cheii lui CNP și a conturilor lui.
    /// Doar pentru un spital dezactivat de cel puțin <see cref="ZileInainteDeStergere"/> zile, cu datele exportate după
    /// dezactivare și cu codul tastat din nou. Rândul spitalului rămâne în catalog, marcat „Șters”.
    /// </summary>
    public async Task<StareSpitalDto> StergeAsync(string cod, StergereDate d)
    {
        var s = Nesters(cod);
        if (StergereDe(s) is not { } de)
        {
            throw new CerereInvalidaException(s.Activ
                ? "Dezactivați întâi spitalul și exportați-i datele."
                : "Exportați întâi datele spitalului (după dezactivare): fără export nu se șterge nimic.");
        }
        if (de > DateTimeOffset.UtcNow)
        {
            throw new CerereInvalidaException($"Datele se pot șterge din {de.ToLocalTime():dd.MM.yyyy}, la {ZileInainteDeStergere} de zile după dezactivare.");
        }
        if ((d.Cod ?? "").Trim() != s.Cod)
        {
            throw new EroareValidare([new ProblemaValidare("cod", $"Scrieți exact codul spitalului („{s.Cod}”) ca să confirmați ștergerea.")]);
        }
        spitale.StergeDatele(s);
        foreach (var u in await catalog.Users.Where(u => u.SpitalId == s.Id).ToListAsync())
        {
            catalog.Users.Remove(u);
        }
        s.DataStergere = DateTimeOffset.UtcNow;
        await catalog.SaveChangesAsync();
        return await SpitalAsync(cod);
    }

    private Spital Nesters(string cod)
    {
        var s = spitale.Gaseste(cod);
        return s.DataStergere is null ? s : throw new CerereInvalidaException("Datele acestui spital au fost șterse definitiv.");
    }

    /// <summary>De când se pot șterge datele: dezactivat și exportat după dezactivare; gol = încă nu.</summary>
    private static DateTimeOffset? StergereDe(Spital s) =>
        !s.Activ && s.DataStergere is null && s.DataDezactivare is { } dez && s.DataExport is { } exp && exp >= dez
            ? dez.AddDays(ZileInainteDeStergere)
            : null;

    /// <summary>
    /// Verifică numele, CUI-ul (cu cifra de control, fără „RO” și spații) și adresa; întoarce valorile curățate.
    /// Un CUI folosit deja de alt spital e refuzat.
    /// </summary>
    private async Task<SpitalDate> VerificaDate(Validare v, SpitalDate d, long? idSpital)
    {
        string nume = (d.Nume ?? "").Trim(), adresa = (d.Adresa ?? "").Trim();
        string cui = VerificareD112.CuiFaraRo(d.Cui ?? "");
        v.Verifica(nume.Length > 0, "nume", "Scrieți numele spitalului.");
        v.Verifica(nume.Length <= 200, "nume", "Numele poate avea cel mult 200 de litere.");
        if (cui.Length == 0)
        {
            v.Adauga("cui", "Scrieți codul fiscal (CUI) al spitalului; e nevoie de el în D112.");
        }
        else if (!VerificareD112.EsteCuiValid(cui))
        {
            v.Adauga("cui", $"CUI-ul „{cui}” nu e corect: cifra de control nu se potrivește. Verificați-l pe certificatul de înregistrare.");
        }
        else if (await catalog.Spitale.Where(s => s.Cui == cui && s.Id != (idSpital ?? 0)).Select(s => s.Nume).FirstOrDefaultAsync() is { } alt)
        {
            v.Adauga("cui", $"Spitalul „{alt}” are deja acest CUI.");
        }
        v.Verifica(adresa.Length <= 300, "adresa", "Adresa poate avea cel mult 300 de litere.");
        return new SpitalDate(nume, cui, adresa);
    }

    private StareSpitalDto Stare(Spital s, int nrConturi)
    {
        bool configurat = false;
        int angajati = 0;
        DateOnly? lunaDeLucru = null, ultimaInchisa = null;
        string? problema = null, problemaCheie = null;
        if (s.DataStergere is not null)
        {
            return new StareSpitalDto(s.Cod, s.Nume, s.Cui, s.Adresa, s.Activ, s.DataCreare, s.DataDezactivare, false, 0, null, null,
                nrConturi, null, s.DataExport, s.DataStergere);
        }
        try
        {
            using var db = spitale.DeschideBaza(s, "administrare");
            configurat = db.ParametriLegali.Any();
            lunaDeLucru = db.Luni.Where(l => !l.Inchisa).OrderBy(l => l.Luna).Select(l => (DateOnly?)l.Luna).FirstOrDefault();
            ultimaInchisa = db.Luni.Where(l => l.Inchisa).OrderByDescending(l => l.Luna).Select(l => (DateOnly?)l.Luna).FirstOrDefault();
            var deLa = lunaDeLucru ?? DateOnly.FromDateTime(DateTime.Today);
            angajati = db.Contracte.Where(c => c.DataIncetare == null || c.DataIncetare >= deLa).Select(c => c.PersoanaId).Distinct().Count();
            problemaCheie = spitale.ProblemaCheieCnp(s);
        }
        catch (Exception e) when (e is Npgsql.NpgsqlException or InvalidOperationException)
        {
            problema = "Baza de date a spitalului nu se poate citi. Verificați că serverul de baze de date merge și că programul e actualizat (comanda „migreaza”).";
        }
        return new StareSpitalDto(s.Cod, s.Nume, s.Cui, s.Adresa, s.Activ, s.DataCreare, s.DataDezactivare, configurat, angajati,
            lunaDeLucru, ultimaInchisa, nrConturi, problema, s.DataExport, null, StergereDe(s), problemaCheie);
    }
}
