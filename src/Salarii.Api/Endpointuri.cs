using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Salarii.Catalog;

namespace Salarii.Api;

public static class Politici
{
    public const string SuperAdmin = "SuperAdmin";
    public const string Spital = "Spital";
}

public sealed record CerereLogare(string Email, string Parola);
public sealed record CerereSpitalNou(string Cod, string Nume, string? Cui, string? Adresa);
public sealed record CerereContNou(string Email, string NumeComplet, string Parola, string Rol);

public static class Endpointuri
{
    /// <summary>Greșelile utilizatorului (cod existent, parolă scurtă...) devin 400 cu mesajul lor.</summary>
    private sealed class FiltruCerereInvalida : IEndpointFilter
    {
        public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
        {
            try
            {
                return await next(context);
            }
            catch (Exception e) when (e is CerereInvalidaException or ArgumentException)
            {
                return Results.Problem(e.Message, statusCode: StatusCodes.Status400BadRequest);
            }
        }
    }

    public static void MapAutentificare(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/autentificare");

        g.MapPost("/logare", async (CerereLogare c, UserManager<Utilizator> conturi, SignInManager<Utilizator> logare, CatalogDbContext catalog) =>
        {
            var u = await conturi.FindByEmailAsync(c.Email.Trim());
            if (u is null)
            {
                return Results.Problem("E-mail sau parolă greșită.", statusCode: StatusCodes.Status401Unauthorized);
            }
            if (u.SpitalId is { } id && !await catalog.Spitale.AnyAsync(s => s.Id == id && s.Activ))
            {
                return Results.Problem("Spitalul acestui cont nu mai este activ.", statusCode: StatusCodes.Status403Forbidden);
            }
            var r = await logare.PasswordSignInAsync(u, c.Parola, isPersistent: false, lockoutOnFailure: true);
            if (r.IsLockedOut)
            {
                return Results.Problem(
                    $"Contul e blocat temporar după {ServiciiCatalog.IncercariGresitePanaLaBlocare} încercări greșite. Încearcă din nou peste {ServiciiCatalog.DurataBlocare.TotalMinutes:0} minute.",
                    statusCode: StatusCodes.Status401Unauthorized);
            }
            return r.Succeeded
                ? Results.NoContent()
                : Results.Problem("E-mail sau parolă greșită.", statusCode: StatusCodes.Status401Unauthorized);
        }).AllowAnonymous();

        g.MapPost("/iesire", async (SignInManager<Utilizator> logare) =>
        {
            await logare.SignOutAsync();
            return Results.NoContent();
        });

        app.MapGet("/api/eu", async (ClaimsPrincipal user, CatalogDbContext catalog) =>
        {
            var spitalId = long.TryParse(user.FindFirstValue(Revendicari.Spital), out var id) ? id : (long?)null;
            var spital = spitalId is null ? null : await catalog.Spitale.AsNoTracking().SingleOrDefaultAsync(s => s.Id == spitalId);
            return Results.Ok(new
            {
                email = user.Identity!.Name,
                numeComplet = user.FindFirstValue(Revendicari.NumeComplet),
                roluri = user.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList(),
                spital = spital is null ? null : new { spital.Cod, spital.Nume },
            });
        });
    }

    public static void MapAdministrare(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/admin").RequireAuthorization(Politici.SuperAdmin).AddEndpointFilter<FiltruCerereInvalida>();

        g.MapGet("/spitale", async (CatalogDbContext catalog) =>
            Results.Ok(await catalog.Spitale.AsNoTracking().OrderBy(s => s.Cod)
                .Select(s => new { s.Cod, s.Nume, s.Cui, s.Adresa, s.Activ, s.DataCreare })
                .ToListAsync()));

        g.MapPost("/spitale", (CerereSpitalNou c, ServiciuSpitale spitale) =>
        {
            var s = spitale.Creeaza(new SpitalNou(c.Cod, c.Nume, c.Cui ?? "", c.Adresa ?? ""));
            return Results.Created($"/api/admin/spitale/{s.Cod}", new { s.Cod, s.Nume, s.Cui, s.Adresa, s.Activ, s.DataCreare });
        });

        g.MapPost("/spitale/{cod}/sablon", (string cod, ServiciuSpitale spitale, ClaimsPrincipal user) =>
        {
            spitale.AplicaSablonNational(spitale.Gaseste(cod), user.Identity!.Name!);
            return Results.NoContent();
        });

        g.MapPost("/spitale/{cod}/utilizatori", async (string cod, CerereContNou c, ServiciuSpitale spitale, UserManager<Utilizator> conturi) =>
        {
            if (c.Rol == Roluri.SuperAdmin)
            {
                throw new CerereInvalidaException("Super-adminul nu se creează dintr-un spital.");
            }
            var u = await conturi.CreeazaContAsync(c.Email, c.NumeComplet, c.Parola, c.Rol, spitale.Gaseste(cod));
            return Results.Created($"/api/admin/spitale/{cod}/utilizatori/{u.Id}", new { u.Email, u.NumeComplet, c.Rol });
        });
    }

    public static void MapSpital(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/spital").RequireAuthorization(Politici.Spital).AddEndpointFilter<FiltruSpital>();

        // Primul ecran de lucru: ce spital e și câte date are. Restul ecranelor vin în etapa 3.
        g.MapGet("/rezumat", async (SpitalCurent spital) =>
        {
            var db = spital.Baza;
            var luna = await db.Luni.Where(l => !l.Inchisa).OrderBy(l => l.Luna).Select(l => (DateOnly?)l.Luna).FirstOrDefaultAsync();
            return Results.Ok(new
            {
                spital = new { spital.Spital!.Cod, spital.Spital.Nume },
                persoane = await db.Persoane.CountAsync(),
                contracte = await db.Contracte.CountAsync(),
                lunaCurenta = luna,
            });
        });
    }
}
