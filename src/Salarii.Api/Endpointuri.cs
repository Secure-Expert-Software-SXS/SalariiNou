using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Salarii.Catalog;
using Salarii.Domeniu;
using Salarii.Import;
using Salarii.Servicii;
using Salarii.Servicii.ImportExcel;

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
    /// <summary>
    /// Cine poate descărca declarațiile și fișierele pentru bănci (au CNP-urile și conturile tuturor): administratorul,
    /// salarizarea și contabilitatea.
    /// </summary>
    public const string SpitalDeclaratii = "SpitalDeclaratii";
    /// <summary>Cine poate modifica rândurile notei contabile: administratorul, salarizarea și contabilitatea.</summary>
    public const string SpitalContabilitate = "SpitalContabilitate";
}

public sealed record CerereLogare(string Email, string Parola);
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
        // Un parametru legal fără valoare în lună: mesajul spune care și unde se completează (auditul, U6).
        catch (ParametruLegalLipsaException e)
        {
            return Results.Problem(e.Message, statusCode: StatusCodes.Status409Conflict);
        }
        // Doar ArgumentException „simplu” (ex. cod de spital greșit); subclasele lui sunt greșeli de program (500).
        catch (Exception e) when (e is CerereInvalidaException || e.GetType() == typeof(ArgumentException))
        {
            return Results.Problem(e.Message, statusCode: StatusCodes.Status400BadRequest);
        }
        // Doi oameni pe aceleași date (auditul, R4, R5): versiunea rândului s-a schimbat sau același rând a fost salvat de două ori.
        catch (ModificatIntreTimpException e)
        {
            return Results.Problem(e.Message, statusCode: StatusCodes.Status409Conflict);
        }
        catch (Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException)
        {
            return Results.Problem(ModificatIntreTimpException.MesajImplicit, statusCode: StatusCodes.Status409Conflict);
        }
        catch (Microsoft.EntityFrameworkCore.DbUpdateException e) when (e.InnerException is Npgsql.PostgresException { SqlState: "23505" })
        {
            return Results.Problem(ModificatIntreTimpException.MesajImplicit, statusCode: StatusCodes.Status409Conflict);
        }
    }
}

public static class Endpointuri
{
    /// <summary>Limita încercărilor de logare de la aceeași adresă (auditul, S8).</summary>
    public const string LimitaLogare = "logare";

    public static string AdresaClient(HttpContext ctx) => ctx.Connection.RemoteIpAddress?.ToString() ?? "";

    public static long? SpitalDin(ClaimsPrincipal user) =>
        long.TryParse(user.FindFirstValue(Revendicari.Spital), out var id) ? id : null;

    public static void MapAutentificare(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/autentificare");

        g.MapPost("/logare", async (CerereLogare c, HttpContext ctx, UserManager<Utilizator> conturi, SignInManager<Utilizator> logare,
            CatalogDbContext catalog, LogareSupabase supabase) =>
        {
            string email = (c.Email ?? "").Trim();
            string adresa = AdresaClient(ctx);
            async Task<IResult> Refuz(string motiv, string mesaj, long? spital = null, int status = StatusCodes.Status401Unauthorized)
            {
                await JurnalAcces.ScrieAsync(catalog, email, spital, adresa, JurnalAcces.LogareNereusita, motiv);
                return Results.Problem(mesaj, statusCode: status);
            }
            const string Gresit = "E-mail sau parolă greșită.";

            // A doua cale (cloud): contul din Supabase cu același e-mail. Supabase verifică parola; rolul și spitalul sunt ale
            // contului din program. Se încearcă doar după ce parola programului nu s-a potrivit.
            async Task<IResult?> CuSupabase(Utilizator? cont)
            {
                if (!supabase.Activa)
                {
                    return null;
                }
                var rs = await supabase.VerificaAsync(email, c.Parola ?? "", ctx.RequestAborted);
                if (rs.EmailNeconfirmat)
                {
                    return await Refuz("Supabase: e-mail neconfirmat", "Contul Supabase nu e încă confirmat: deschideți mesajul primit de la " +
                        "Supabase și confirmați adresa de e-mail, apoi intrați din nou.", cont?.SpitalId);
                }
                if (rs.Email is null)
                {
                    return null;
                }
                if (cont is null)
                {
                    return await Refuz("Supabase: fără cont în program", $"Contul Supabase {rs.Email} nu are încă acces în program. Cereți " +
                        "administratorului să vă facă un cont cu acest e-mail, cu rolul și spitalul potrivite.", null, StatusCodes.Status403Forbidden);
                }
                if (ServiciuConturiSpital.EsteBlocatDeAdministrator(cont))
                {
                    return await Refuz("Supabase: cont blocat de administrator", "Contul a fost blocat de administratorul spitalului.",
                        cont.SpitalId, StatusCodes.Status403Forbidden);
                }
                if (cont.SpitalId is { } sp && !await catalog.Spitale.AnyAsync(s => s.Id == sp && s.Activ))
                {
                    return await Refuz("Supabase: spitalul nu mai e activ", "Spitalul acestui cont nu mai este activ.", cont.SpitalId,
                        StatusCodes.Status403Forbidden);
                }
                // Încercarea cu parola programului nu se socotește greșeală; o parolă provizorie nefolosită nu mai rămâne valabilă.
                await conturi.ResetAccessFailedCountAsync(cont);
                await conturi.SetLockoutEndDateAsync(cont, null);
                if (cont.AccesProvizoriu)
                {
                    await conturi.RemovePasswordAsync(cont);
                    cont.AccesProvizoriu = false;
                    cont.ParolaProvizorieDeLa = null;
                    await conturi.UpdateAsync(cont);
                }
                await logare.SignInAsync(cont, isPersistent: false);
                await JurnalAcces.ScrieAsync(catalog, email, cont.SpitalId, adresa, JurnalAcces.Logare, "cu contul Supabase");
                await JurnalAcces.CurataAsync(catalog);
                return Results.NoContent();
            }

            var u = await conturi.FindByEmailAsync(email);
            if (u is null)
            {
                if (await CuSupabase(null) is { } raspunsSupabase)
                {
                    return raspunsSupabase;
                }
                // Același timp de răspuns ca la un cont existent: nu se poate afla din viteză dacă un e-mail are cont (auditul, S8).
                conturi.PasswordHasher.HashPassword(new Utilizator(), c.Parola ?? "");
                return await Refuz("cont inexistent", Gresit);
            }
            // Întâi parola, apoi motivele contului: cine nu știe parola nu află nimic despre cont (blocat, spital inactiv).
            var r = await logare.CheckPasswordSignInAsync(u, c.Parola ?? "", lockoutOnFailure: true);
            if (!r.Succeeded && await CuSupabase(u) is { } intratCuSupabase)
            {
                return intratCuSupabase;
            }
            if (r.IsLockedOut)
            {
                // Doar cine știe parola află de ce nu poate intra.
                if (!await conturi.CheckPasswordAsync(u, c.Parola ?? ""))
                {
                    return await Refuz("parolă greșită, cont blocat", Gresit, u.SpitalId);
                }
                return ServiciuConturiSpital.EsteBlocatDeAdministrator(u)
                    ? await Refuz("cont blocat de administrator", "Contul a fost blocat de administratorul spitalului.", u.SpitalId, StatusCodes.Status403Forbidden)
                    : await Refuz("blocat temporar", $"Contul e blocat temporar după {ServiciiCatalog.IncercariGresitePanaLaBlocare} încercări greșite. " +
                        $"Încercați din nou peste {ServiciiCatalog.DurataBlocare.TotalMinutes:0} minute.", u.SpitalId);
            }
            if (!r.Succeeded)
            {
                return await Refuz("parolă greșită", Gresit, u.SpitalId);
            }
            if (u.SpitalId is { } id && !await catalog.Spitale.AnyAsync(s => s.Id == id && s.Activ))
            {
                return await Refuz("spitalul nu mai e activ", "Spitalul acestui cont nu mai este activ.", u.SpitalId, StatusCodes.Status403Forbidden);
            }
            if (ServiciuConturiSpital.ParolaProvizorieExpirata(u))
            {
                return await Refuz("parola provizorie a expirat",
                    $"Parola provizorie a expirat (e bună {ServiciuConturiSpital.ValabilitateParolaProvizorie.TotalDays:0} zile). " +
                    "Cereți administratorului spitalului o parolă nouă.", u.SpitalId);
            }
            await logare.SignInAsync(u, isPersistent: false);
            await JurnalAcces.ScrieAsync(catalog, email, u.SpitalId, adresa, JurnalAcces.Logare, "");
            await JurnalAcces.CurataAsync(catalog);
            return Results.NoContent();
        }).AllowAnonymous().RequireRateLimiting(LimitaLogare);

        g.MapPost("/iesire", async (HttpContext ctx, ClaimsPrincipal user, SignInManager<Utilizator> logare, CatalogDbContext catalog) =>
        {
            await JurnalAcces.ScrieAsync(catalog, user.Identity?.Name ?? "", SpitalDin(user), AdresaClient(ctx), JurnalAcces.Iesire, "");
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

    /// <summary>
    /// Modulul de administrare (super-admin): spitalele cu starea lor, punerea în funcțiune a unui spital nou (cu șablonul și
    /// primul administrator), datele spitalului și conturile lui (aceleași operații ca la administratorul spitalului).
    /// </summary>
    public static void MapAdministrare(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/admin").RequireAuthorization(Politici.SuperAdmin).AddEndpointFilter<FiltruCerereInvalida>();
        static string Eu(ClaimsPrincipal u) => u.FindFirstValue(ClaimTypes.NameIdentifier)!;

        g.MapGet("/spitale", async (ServiciuAdministrare a) => Results.Ok(await a.SpitaleAsync()));

        // Starea copiilor de siguranță (ultima copie bună, ultima probă, ce nu e în ordine), din jurnalul din catalog.
        g.MapGet("/copii", async (Salarii.Catalog.Copii.ServiciuCopii c, CancellationToken ct) =>
            Results.Ok(await c.StareAsync(DateTimeOffset.UtcNow, ct)));

        // Parametrii legali centrali: valorile (șablonul cu cele adăugate aici), o valoare nouă, ce s-ar schimba în
        // spitale și trimiterea la toate spitalele.
        g.MapGet("/parametri", (ServiciuParametriCentrali p) => Results.Ok(p.Parametri()));
        g.MapPost("/parametri/{cod}", (string cod, ParametruCentralNouDate d, ServiciuParametriCentrali p, ClaimsPrincipal u) =>
            Results.Ok(p.AdaugaValoare(cod, d, u.Identity!.Name!)));
        g.MapGet("/parametri/trimitere", (ServiciuParametriCentrali p) => Results.Ok(p.Verifica()));
        g.MapPost("/parametri/trimitere", (ServiciuParametriCentrali p, ClaimsPrincipal u) => Results.Ok(p.Trimite(u.Identity!.Name!)));
        g.MapPost("/spitale", async (SpitalNouDate d, ServiciuAdministrare a, ClaimsPrincipal u) =>
        {
            var r = await a.PuneInFunctiuneAsync(d, Eu(u), u.Identity!.Name!);
            return Results.Created($"/api/admin/spitale/{r.Spital.Cod}", r);
        });
        g.MapGet("/spitale/{cod}", async (string cod, ServiciuAdministrare a) => Results.Ok(await a.SpitalAsync(cod)));
        g.MapPut("/spitale/{cod}", async (string cod, SpitalDate d, ServiciuAdministrare a) => Results.Ok(await a.ModificaAsync(cod, d)));
        g.MapPost("/spitale/{cod}/sablon", async (string cod, ServiciuAdministrare a, ClaimsPrincipal u) =>
            Results.Ok(await a.AplicaSablonAsync(cod, u.Identity!.Name!)));

        // Importul din programul vechi: arhiva ZIP a dosarului programului, trimisă ca atare (application/zip). Întâi
        // verificarea (nu scrie nimic), apoi importul, cu aceeași arhivă.
        g.MapPost("/spitale/{cod}/import/verificare", async (string cod, HttpContext ctx, ServiciuImportVechi s) =>
        {
            await using var arhiva = await ArhivaImport.DinCerereAsync(ctx);
            return Results.Ok(ArhivaImport.Ruleaza(() => s.Verifica(cod, arhiva)));
        });
        g.MapPost("/spitale/{cod}/import", async (string cod, HttpContext ctx, ServiciuImportVechi s, ClaimsPrincipal u) =>
        {
            await using var arhiva = await ArhivaImport.DinCerereAsync(ctx);
            return Results.Ok(await ArhivaImport.RuleazaAsync(() => s.ImportaAsync(cod, arhiva, u.Identity!.Name!)));
        });

        // Importul angajaților din Excel (spital configurat din șablon, fără angajați): modelul cu listele spitalului, apoi
        // fișierul completat, trimis ca atare; întâi verificarea (nu păstrează nimic), apoi importul.
        g.MapGet("/spitale/{cod}/import-excel/model", (string cod, ServiciuImportExcel s, ClaimsPrincipal u) =>
        {
            var (continut, nume) = s.Model(cod, u.Identity!.Name!);
            return Results.File(continut, ImportDinExcel.TipContinut, nume);
        });
        static DateOnly Luna(DateOnly? luna) => luna ?? throw new CerereInvalidaException("Alegeți prima lună de lucru în program.");
        g.MapPost("/spitale/{cod}/import-excel/verificare", async (string cod, DateOnly? luna, HttpContext ctx, ServiciuImportExcel s, ClaimsPrincipal u) =>
        {
            await using var fisier = await ArhivaImport.ExcelDinCerereAsync(ctx);
            return Results.Ok(ArhivaImport.Ruleaza(() => s.Verifica(cod, fisier, Luna(luna), u.Identity!.Name!)));
        });
        g.MapPost("/spitale/{cod}/import-excel", async (string cod, DateOnly? luna, HttpContext ctx, ServiciuImportExcel s, ClaimsPrincipal u) =>
        {
            await using var fisier = await ArhivaImport.ExcelDinCerereAsync(ctx);
            return Results.Ok(await ArhivaImport.RuleazaAsync(() => s.ImportaAsync(cod, fisier, Luna(luna), u.Identity!.Name!)));
        });

        // Încetarea contractului: dezactivarea (se poate anula), exportul complet al datelor (arhiva ZIP, nepăstrată la noi)
        // și ștergerea definitivă, la cel puțin 30 de zile după dezactivare și după export.
        g.MapPost("/spitale/{cod}/dezactivare", async (string cod, ServiciuAdministrare a) => Results.Ok(await a.DezactiveazaAsync(cod)));
        g.MapPost("/spitale/{cod}/reactivare", async (string cod, ServiciuAdministrare a) => Results.Ok(await a.ReactiveazaAsync(cod)));
        g.MapGet("/spitale/{cod}/export", async (string cod, ServiciuAdministrare a, ServiciuSpitale spitale, ClaimsPrincipal u) =>
        {
            var s = a.PentruExport(cod);
            // Fișierul temporar (are CNP-urile în clar) e deschis de la început cu ștergere la închidere: nu rămâne pe disc nici
            // dacă programul cade în timpul scrierii (auditul, M-8).
            string cale = Path.Combine(Path.GetTempPath(), $"salarii_export_{Guid.NewGuid():N}.zip");
            var flux = new FileStream(cale, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, 81920, FileOptions.DeleteOnClose);
            try
            {
                await using (var db = spitale.DeschideBaza(s, u.Identity!.Name!))
                {
                    new ExportSpital(db, spitale.ProtectieCnp(s), new SpitalCatalogD112(s.Cui, s.Nume, s.Adresa)).Scrie(flux);
                }
                flux.Position = 0;
            }
            catch
            {
                await flux.DisposeAsync();
                throw;
            }
            // Exportul se notează abia când ecranul confirmă că a primit toată arhiva (/export/primit), nu la pornirea
            // trimiterii: o descărcare căzută nu deschide drumul spre ștergerea definitivă (auditul, M-9).
            return Results.File(flux, "application/zip", $"Export_{cod}_{DateTime.Now:yyyy_MM_dd}.zip");
        });
        // „Migrare Postgre”: toate bazele de pe serverul principal (Supabase), copiate pe PostgreSQL-ul din DB_CONEXIUNE_POSTGRES.
        g.MapGet("/migrare-postgres", (Salarii.Catalog.Copii.ServiciuMigrarePostgres m) => Results.Ok(m.Stare()));
        g.MapPost("/migrare-postgres", async (Salarii.Catalog.Copii.ServiciuMigrarePostgres m) => Results.Ok(await Task.Run(m.Migreaza)));
        g.MapGet("/certificat", (IConfiguration config) => Results.Ok(new { stare = CertificatHttps.Stare(config, DateTimeOffset.UtcNow) }));

        // Jurnalul accesului: al unui spital (cod) sau tot (logările super-adminului, încercările fără cont), auditul S5.
        g.MapGet("/jurnal-acces", async (string? spital, DateOnly? deLa, DateOnly? panaLa, string? utilizator, ServiciuSpitale s,
            CatalogDbContext catalog, CancellationToken ct) =>
            Results.Ok(await JurnalAcces.ListaAsync(catalog, string.IsNullOrEmpty(spital) ? null : s.Gaseste(spital).Id, deLa, panaLa, utilizator, ct)));
        g.MapPost("/spitale/{cod}/export/primit", async (string cod, ServiciuAdministrare a) =>
        {
            await a.ExportFacutAsync(cod);
            return Results.NoContent();
        });
        g.MapPost("/spitale/{cod}/stergere", async (string cod, StergereDate d, ServiciuAdministrare a) => Results.Ok(await a.StergeAsync(cod, d)));

        var c = g.MapGroup("/spitale/{cod}/utilizatori");
        c.MapGet("", async (string cod, ServiciuSpitale s, ServiciuConturiSpital c, ClaimsPrincipal u) =>
            Results.Ok(await c.ListaAsync(s.Gaseste(cod), Eu(u))));
        c.MapPost("", async (string cod, ContNouDate d, ServiciuSpitale s, ServiciuConturiSpital c, ClaimsPrincipal u) =>
            Results.Ok(await c.AdaugaAsync(s.Gaseste(cod), Eu(u), d)));
        c.MapPut("/{id}", async (string cod, string id, ContDate d, ServiciuSpitale s, ServiciuConturiSpital c, ClaimsPrincipal u) =>
            Results.Ok(await c.ModificaAsync(s.Gaseste(cod), Eu(u), id, d)));
        c.MapPost("/{id}/blocare", async (string cod, string id, ServiciuSpitale s, ServiciuConturiSpital c, ClaimsPrincipal u) =>
            Results.Ok(await c.BlocheazaAsync(s.Gaseste(cod), Eu(u), id)));
        c.MapPost("/{id}/deblocare", async (string cod, string id, ServiciuSpitale s, ServiciuConturiSpital c, ClaimsPrincipal u) =>
            Results.Ok(await c.DeblocheazaAsync(s.Gaseste(cod), Eu(u), id)));
        c.MapPost("/{id}/parola-noua", async (string cod, string id, ServiciuSpitale s, ServiciuConturiSpital c, ClaimsPrincipal u) =>
            Results.Ok(await c.ParolaNouaAsync(s.Gaseste(cod), Eu(u), id)));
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
                // Nicio lună închisă în programul nou (cele din programul vechi nu au data închiderii): meniul arată
                // compararea cu plata de dinainte.
                primaLuna = !await db.Luni.AnyAsync(l => l.DataInchiderii != null),
            });
        });

        // Administratorul spitalului vede și el dacă copiile de siguranță nu sunt în ordine (la instalarea pe serverul
        // spitalului copiile sunt ale tuturor datelor programului; omul de IT e al spitalului).
        // Certificatul https expiră curând (null = în ordine sau nu e al programului).
        g.MapGet("/certificat", (IConfiguration config) => Results.Ok(new { stare = CertificatHttps.Stare(config, DateTimeOffset.UtcNow) }))
            .RequireAuthorization(Politici.SpitalAdministrator);

        // Fără textul greșelii (căi de pe server, mesaje PostgreSQL, codurile altor spitale): doar felul avertismentului (auditul, M-13).
        g.MapGet("/copii", async (Salarii.Catalog.Copii.ServiciuCopii c, CancellationToken ct) =>
        {
            var stare = await c.StareAsync(DateTimeOffset.UtcNow, ct);
            return Results.Ok(stare with { Avertismente = stare.Avertismente.Select(a => a with { Mesaj = null }).ToList() });
        }).RequireAuthorization(Politici.SpitalAdministrator);

        g.MapNomenclatoare();
        g.MapPersonal();
        g.MapLuna();
        g.MapCalcul();
        g.MapSetari();
        g.MapUtilizatori();
    }
}
