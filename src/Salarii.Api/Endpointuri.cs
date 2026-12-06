using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Salarii.Catalog;
using Salarii.Domeniu;

namespace Salarii.Api;

public static class Politici
{
    public const string SuperAdmin = "SuperAdmin";
    /// <summary>Orice cont al unui spital: poate citi datele spitalului.</summary>
    public const string Spital = "Spital";
    /// <summary>Conturile care pot modifica datele spitalului: administratorul spitalului și salarizarea.</summary>
    public const string SpitalScriere = "SpitalScriere";
    /// <summary>Doar administratorul spitalului (ex. o valoare nouă a unui parametru legal).</summary>
    public const string SpitalAdministrator = "SpitalAdministrator";
}

public sealed record CerereLogare(string Email, string Parola);
public sealed record CerereSpitalNou(string Cod, string Nume, string? Cui, string? Adresa);
/// <param name="InchidereLunaCuProbleme">Spitalul poate închide luna și cu probleme, după o confirmare.</param>
public sealed record CerereSetariSpital(bool InchidereLunaCuProbleme);
public sealed record CerereContNou(string Email, string NumeComplet, string Parola, string Rol);
public sealed record CerereParolaNoua(string? ParolaVeche, string? ParolaNoua);

/// <summary>
/// Greșelile utilizatorului devin 400 cu mesajul lor: o cerere imposibilă (cod existent, parolă scurtă...) ca mesaj
/// simplu, iar datele unui formular greșit ca listă de probleme pe câmpuri, ca ecranul să le arate lângă câmp.
/// </summary>
public sealed class FiltruCerereInvalida : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        try
        {
            return await next(context);
        }
        catch (EroareValidare e)
        {
            return Results.ValidationProblem(
                e.Probleme.GroupBy(p => p.Camp).ToDictionary(g => g.Key, g => g.Select(p => p.Mesaj).ToArray()),
                detail: e.Message,
                title: "Datele nu sunt complete sau corecte.");
        }
        // Doar ArgumentException „simplu” (ex. cod de spital greșit); subclasele lui sunt greșeli de program (500).
        catch (Exception e) when (e is CerereInvalidaException || e.GetType() == typeof(ArgumentException))
        {
            return Results.Problem(e.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }
}

public static class Endpointuri
{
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
            if (ServiciuConturiSpital.EsteBlocatDeAdministrator(u))
            {
                return Results.Problem("Contul a fost blocat de administratorul spitalului.", statusCode: StatusCodes.Status403Forbidden);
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

        // Parola mea: oricine e logat (și cu parola provizorie, care altfel nu poate lucra).
        g.MapPost("/parola", async (CerereParolaNoua c, ClaimsPrincipal user, UserManager<Utilizator> conturi, SignInManager<Utilizator> logare) =>
        {
            var u = await conturi.GetUserAsync(user) ?? throw new CerereInvalidaException("Contul nu mai există. Intrați din nou.");
            var v = new Validare();
            v.Verifica(!string.IsNullOrEmpty(c.ParolaVeche), "parolaVeche", "Scrieți parola de acum.");
            v.Verifica(!string.IsNullOrEmpty(c.ParolaNoua), "parolaNoua", "Scrieți parola nouă.");
            v.AruncaDacaAreProbleme();
            if (!await conturi.CheckPasswordAsync(u, c.ParolaVeche!))
            {
                v.Adauga("parolaVeche", "Parola de acum nu e corectă.");
            }
            else if (c.ParolaNoua == c.ParolaVeche)
            {
                v.Adauga("parolaNoua", "Parola nouă trebuie să fie alta decât cea de acum.");
            }
            else
            {
                foreach (var validator in conturi.PasswordValidators)
                {
                    var r = await validator.ValidateAsync(conturi, u, c.ParolaNoua!);
                    foreach (var e in r.Errors)
                    {
                        v.Adauga("parolaNoua", ServiciiCatalog.TraducereEroare(e));
                    }
                }
            }
            v.AruncaDacaAreProbleme();

            var schimbare = await conturi.ChangePasswordAsync(u, c.ParolaVeche!, c.ParolaNoua!);
            if (!schimbare.Succeeded)
            {
                throw new CerereInvalidaException(string.Join(" ", schimbare.Errors.Select(ServiciiCatalog.TraducereEroare)));
            }
            u.AccesProvizoriu = false;
            await conturi.UpdateAsync(u);
            // Sesiunea de acum primește datele noi (fără parola provizorie); celelalte sesiuni se închid.
            await logare.RefreshSignInAsync(u);
            return Results.NoContent();
        }).AddEndpointFilter<FiltruCerereInvalida>();

        app.MapGet("/api/eu", async (ClaimsPrincipal user, CatalogDbContext catalog) =>
        {
            var spitalId = long.TryParse(user.FindFirstValue(Revendicari.Spital), out var id) ? id : (long?)null;
            var spital = spitalId is null ? null : await catalog.Spitale.AsNoTracking().SingleOrDefaultAsync(s => s.Id == spitalId);
            return Results.Ok(new
            {
                email = user.Identity!.Name,
                numeComplet = user.FindFirstValue(Revendicari.NumeComplet),
                roluri = user.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList(),
                accesProvizoriu = user.HasClaim(Revendicari.AccesProvizoriu, "1"),
                spital = spital is null ? null : new { spital.Cod, spital.Nume },
            });
        });
    }

    public static void MapAdministrare(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/admin").RequireAuthorization(Politici.SuperAdmin).AddEndpointFilter<FiltruCerereInvalida>();

        g.MapGet("/spitale", async (CatalogDbContext catalog) =>
            Results.Ok(await catalog.Spitale.AsNoTracking().OrderBy(s => s.Cod)
                .Select(s => new { s.Cod, s.Nume, s.Cui, s.Adresa, s.Activ, s.DataCreare, s.InchidereLunaCuProbleme })
                .ToListAsync()));

        // Ce are voie spitalul, hotărât de super-admin (deocamdată: închiderea lunii cu probleme).
        g.MapPut("/spitale/{cod}/setari", async (string cod, CerereSetariSpital c, CatalogDbContext catalog) =>
        {
            var s = await catalog.Spitale.SingleOrDefaultAsync(x => x.Cod == cod)
                ?? throw new CerereInvalidaException($"Spitalul „{cod}” nu există.");
            s.InchidereLunaCuProbleme = c.InchidereLunaCuProbleme;
            await catalog.SaveChangesAsync();
            return Results.Ok(new { s.Cod, s.InchidereLunaCuProbleme });
        });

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
        var g = app.MapGroup("/api/spital").RequireAuthorization(Politici.Spital)
            .AddEndpointFilter<FiltruSpital>().AddEndpointFilter<FiltruCerereInvalida>();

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

        g.MapNomenclatoare();
        g.MapPersonal();
        g.MapLuna();
        g.MapCalcul();
        g.MapSetari();
        g.MapUtilizatori();
    }
}
