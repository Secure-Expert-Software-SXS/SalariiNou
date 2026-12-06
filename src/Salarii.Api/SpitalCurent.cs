using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Salarii.Catalog;
using Salarii.Date;

namespace Salarii.Api;

/// <summary>Numele revendicărilor puse în cookie-ul de logare.</summary>
public static class Revendicari
{
    /// <summary>Id-ul spitalului utilizatorului (lipsește la super-admin).</summary>
    public const string Spital = "salarii:spital";
    public const string NumeComplet = "salarii:nume";
    /// <summary>„1” cât timp contul are parola provizorie: până la o parolă nouă nu se poate lucra.</summary>
    public const string AccesProvizoriu = "salarii:acces-provizoriu";
}

/// <summary>La logare, pune în cookie spitalul și numele complet, pe lângă roluri.</summary>
public sealed class FabricaRevendicari(UserManager<Utilizator> conturi, RoleManager<IdentityRole> roluri, IOptions<IdentityOptions> optiuni)
    : UserClaimsPrincipalFactory<Utilizator, IdentityRole>(conturi, roluri, optiuni)
{
    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(Utilizator u)
    {
        var id = await base.GenerateClaimsAsync(u);
        if (u.SpitalId is { } spital)
        {
            id.AddClaim(new Claim(Revendicari.Spital, spital.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        }
        id.AddClaim(new Claim(Revendicari.NumeComplet, u.NumeComplet));
        if (u.AccesProvizoriu)
        {
            id.AddClaim(new Claim(Revendicari.AccesProvizoriu, "1"));
        }
        return id;
    }
}

/// <summary>Cine face cererea, pentru jurnalul de audit (e-mailul contului).</summary>
public sealed class UtilizatorAuditHttp(IHttpContextAccessor http) : IUtilizatorAudit
{
    public string Nume => http.HttpContext?.User.Identity?.Name ?? "anonim";
}

/// <summary>
/// Spitalul utilizatorului logat, pentru cererea curentă. Spitalul vine NUMAI din contul logat (nu din adresă sau
/// din datele trimise), deci un utilizator nu poate ajunge la baza altui spital. Baza de date și cheia CNP se
/// deschid abia când sunt folosite și se închid la sfârșitul cererii.
/// </summary>
public sealed class SpitalCurent(IHttpContextAccessor http, CatalogDbContext catalog, ServiciuSpitale spitale) : IAsyncDisposable
{
    private SalariiDbContext? _baza;
    private ProtectieCnp? _cnp;

    public Spital? Spital { get; private set; }

    /// <summary>Caută spitalul contului; false dacă utilizatorul nu are spital sau spitalul nu mai e activ.</summary>
    public async Task<bool> IncarcaAsync()
    {
        var text = http.HttpContext?.User.FindFirstValue(Revendicari.Spital);
        if (!long.TryParse(text, System.Globalization.CultureInfo.InvariantCulture, out var id))
        {
            return false;
        }
        Spital = await catalog.Spitale.AsNoTracking().SingleOrDefaultAsync(s => s.Id == id && s.Activ);
        return Spital is not null;
    }

    private Spital Necesar => Spital ?? throw new InvalidOperationException("Spitalul curent nu a fost încărcat.");

    public SalariiDbContext Baza => _baza ??= spitale.DeschideBaza(Necesar, http.HttpContext?.User.Identity?.Name ?? "anonim");

    public ProtectieCnp Cnp => _cnp ??= spitale.ProtectieCnp(Necesar);

    public async ValueTask DisposeAsync()
    {
        if (_baza is not null)
        {
            await _baza.DisposeAsync();
        }
    }
}

/// <summary>Filtrul grupului /api/spital: cererea merge mai departe doar cu spitalul utilizatorului încărcat.</summary>
public sealed class FiltruSpital : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var spital = context.HttpContext.RequestServices.GetRequiredService<SpitalCurent>();
        if (!await spital.IncarcaAsync())
        {
            return Results.Problem("Contul nu are acces la datele unui spital activ.", statusCode: StatusCodes.Status403Forbidden);
        }
        return await next(context);
    }
}
