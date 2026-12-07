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
public sealed record StareSpitalDto(string Cod, string Nume, string Cui, string Adresa, bool Activ, DateTimeOffset DataCreare,
    DateTimeOffset? DataDezactivare, bool Configurat, int Angajati, DateOnly? LunaDeLucru, DateOnly? UltimaLunaInchisa, int Conturi,
    string? ProblemaBaza);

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
            v.Adauga("cod", "Codul are 2–30 de caractere: litere mici fără diacritice, cifre și „_”, începând cu o literă.");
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
        var s = spitale.Gaseste(cod);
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
        spitale.AplicaSablonNational(spitale.Gaseste(cod), utilizator);
        return await SpitalAsync(cod);
    }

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
        string? problema = null;
        try
        {
            using var db = spitale.DeschideBaza(s, "administrare");
            configurat = db.ParametriLegali.Any();
            lunaDeLucru = db.Luni.Where(l => !l.Inchisa).OrderBy(l => l.Luna).Select(l => (DateOnly?)l.Luna).FirstOrDefault();
            ultimaInchisa = db.Luni.Where(l => l.Inchisa).OrderByDescending(l => l.Luna).Select(l => (DateOnly?)l.Luna).FirstOrDefault();
            var deLa = lunaDeLucru ?? DateOnly.FromDateTime(DateTime.Today);
            angajati = db.Contracte.Where(c => c.DataIncetare == null || c.DataIncetare >= deLa).Select(c => c.PersoanaId).Distinct().Count();
        }
        catch (Exception e) when (e is Npgsql.NpgsqlException or InvalidOperationException)
        {
            problema = "Baza de date a spitalului nu se poate citi. Verificați că serverul de baze de date merge și că programul e actualizat (comanda „migreaza”).";
        }
        return new StareSpitalDto(s.Cod, s.Nume, s.Cui, s.Adresa, s.Activ, s.DataCreare, s.DataDezactivare, configurat, angajati,
            lunaDeLucru, ultimaInchisa, nrConturi, problema);
    }
}
