using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration.Memory;
using Salarii.Api;
using Salarii.Catalog;
using Salarii.Domeniu;

// API-ul web: logarea, spitalul utilizatorului și administrarea spitalelor (super-admin).
// Configurarea: variabile de mediu, appsettings sau fișierul de setări (.env.local la dezvoltare,
// %ProgramData%\Salarii\setari.env pe serverul unui spital; vezi ConfigurareLocala): DB_CONEXIUNE, CHEI_CNP_DIR,
// opțional CATALOG_BAZA, PREFIX_BAZE_SPITALE, CHEI_SESIUNI_DIR și adresele (Kestrel__Endpoints__...).
// Aceeași configurare în cloud și la instalarea locală.
var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    // Ca serviciu Windows, dosarul curent e System32: fișierele programului (wwwroot) se caută lângă el.
    ContentRootPath = Microsoft.Extensions.Hosting.WindowsServices.WindowsServiceHelpers.IsWindowsService() ? AppContext.BaseDirectory : null,
});
// Pe serverul unui spital programul rulează ca serviciu Windows (pornește odată cu serverul); altfel nu schimbă nimic.
builder.Host.UseWindowsService(o => o.ServiceName = "Salarii");

// .env.local are prioritatea cea mai mică: orice variabilă de mediu sau setare din appsettings o înlocuiește.
builder.Configuration.Sources.Insert(0, new MemoryConfigurationSource
{
    InitialData = ConfigurareLocala.ToateDinFisierEnv(Directory.GetCurrentDirectory()),
});

// Cheile care semnează sesiunile (cookie-ul de logare): într-un dosar, ca o repornire să nu scoată pe toți din cont.
if (builder.Configuration["CHEI_SESIUNI_DIR"] is { Length: > 0 } cheiSesiuni)
{
    var protectie = builder.Services.AddDataProtection()
        .SetApplicationName("Salarii")
        .PersistKeysToFileSystem(new DirectoryInfo(cheiSesiuni));
    if (OperatingSystem.IsWindows())
    {
        protectie.ProtectKeysWithDpapi();
    }
}

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IUtilizatorAudit, UtilizatorAuditHttp>();
builder.Services
    .AdaugaCatalog(sp => cheie => sp.GetRequiredService<IConfiguration>()[cheie])
    .AddSignInManager()
    .AddClaimsPrincipalFactory<FabricaRevendicari>();
builder.Services.AddScoped<SpitalCurent>();
builder.Services.AddScoped<Salarii.Import.ServiciuImportVechi>();
builder.Services.AddScoped<Salarii.Import.ServiciuImportExcel>();

builder.Services.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies();
builder.Services.ConfigureApplicationCookie(o =>
{
    o.Cookie.Name = "salarii.sesiune";
    o.Cookie.HttpOnly = true;
    o.Cookie.SameSite = SameSiteMode.Strict;
    o.Cookie.SecurePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
    o.ExpireTimeSpan = TimeSpan.FromHours(8);
    o.SlidingExpiration = true;
    // Un API nu redirecționează spre o pagină de logare: răspunde 401 (nelogat) sau 403 (fără drept).
    o.Events = new CookieAuthenticationEvents
    {
        // Verificarea sesiunilor deschise (cont blocat, alt rol, parolă nouă). Evenimentele de aici le înlocuiesc pe cele
        // puse de Identity, deci fără această linie verificarea nu mai rula deloc (auditul, S2).
        OnValidatePrincipal = SecurityStampValidator.ValidatePrincipalAsync,
        OnRedirectToLogin = c => { c.Response.StatusCode = StatusCodes.Status401Unauthorized; return Task.CompletedTask; },
        OnRedirectToAccessDenied = c => { c.Response.StatusCode = StatusCodes.Status403Forbidden; return Task.CompletedTask; },
    };
});
// Contul blocat, rolul schimbat sau parola nouă închid și sesiunile deschise, în cel mult un minut.
builder.Services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.FromMinutes(1));

builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())
    .AddPolicy(Politici.SuperAdmin, p => FaraAccesProvizoriu(p).RequireRole(Roluri.SuperAdmin))
    .AddPolicy(Politici.Spital, p => FaraAccesProvizoriu(p).RequireRole(Roluri.DeSpital).RequireClaim(Revendicari.Spital))
    .AddPolicy(Politici.SpitalScriere, p => FaraAccesProvizoriu(p).RequireRole(Roluri.AdministratorSpital, Roluri.Salarizare).RequireClaim(Revendicari.Spital))
    .AddPolicy(Politici.SpitalAdministrator, p => FaraAccesProvizoriu(p).RequireRole(Roluri.AdministratorSpital).RequireClaim(Revendicari.Spital))
    .AddPolicy(Politici.SpitalDeclaratii, p => FaraAccesProvizoriu(p)
        .RequireRole(Roluri.AdministratorSpital, Roluri.Salarizare, Roluri.Contabilitate).RequireClaim(Revendicari.Spital))
    .AddPolicy(Politici.SpitalContabilitate, p => FaraAccesProvizoriu(p)
        .RequireRole(Roluri.AdministratorSpital, Roluri.Salarizare, Roluri.Contabilitate).RequireClaim(Revendicari.Spital));
builder.Services.AddProblemDetails();
// Alegerile din liste (felul sporului, modul de calcul...) circulă ca text („SumaFixa”), nu ca numere.
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter()));

var app = builder.Build();

app.UseExceptionHandler();
app.UseHttpsRedirection();
app.UseInterfata();
app.UseAuthentication();
app.UseAuthorization();

// Starea programului, pentru instalare și actualizare (și pentru un monitor al IT-ului): versiunea care rulează și dacă
// ajunge la catalog, adus la versiunea programului. Altfel 503, ca scripturile să știe că ceva nu e în ordine.
var versiune = VersiuneProgram.Citeste();
app.MapGet("/stare", async (CatalogDbContext catalog, CancellationToken ct) =>
{
    try
    {
        if ((await catalog.Database.GetPendingMigrationsAsync(ct)).Any())
        {
            return Results.Json(new { stare = "catalogul nu e adus la versiunea programului", versiune }, statusCode: StatusCodes.Status503ServiceUnavailable);
        }
    }
    catch (Exception e) when (e is Npgsql.NpgsqlException or InvalidOperationException)
    {
        return Results.Json(new { stare = "baza de date nu răspunde", versiune }, statusCode: StatusCodes.Status503ServiceUnavailable);
    }
    return Results.Ok(new { stare = "ok", versiune });
}).AllowAnonymous();
app.MapAutentificare();
app.MapAdministrare();
app.MapSpital();
app.MapInterfata();

app.Run();

// Cu parola provizorie, contul poate doar să-și aleagă o parolă nouă (și să vadă cine e, /api/eu).
static Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder FaraAccesProvizoriu(Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder p) =>
    p.RequireAssertion(c => !c.User.HasClaim(Revendicari.AccesProvizoriu, "1"));

public partial class Program;
