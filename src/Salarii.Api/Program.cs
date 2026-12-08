using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration.Memory;
using Salarii.Api;
using Salarii.Catalog;
using Salarii.Domeniu;

// API-ul web: logarea, spitalul utilizatorului și administrarea spitalelor (super-admin).
// Configurarea: variabile de mediu, appsettings sau .env.local (DB_CONEXIUNE, CHEI_CNP_DIR, opțional CATALOG_BAZA și
// PREFIX_BAZE_SPITALE). Aceeași configurare în cloud și la instalarea locală.
var builder = WebApplication.CreateBuilder(args);

// .env.local are prioritatea cea mai mică: orice variabilă de mediu sau setare din appsettings o înlocuiește.
builder.Configuration.Sources.Insert(0, new MemoryConfigurationSource
{
    InitialData = ConfigurareLocala.ToateDinFisierEnv(Directory.GetCurrentDirectory()),
});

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
        OnRedirectToLogin = c => { c.Response.StatusCode = StatusCodes.Status401Unauthorized; return Task.CompletedTask; },
        OnRedirectToAccessDenied = c => { c.Response.StatusCode = StatusCodes.Status403Forbidden; return Task.CompletedTask; },
    };
});
// Parola schimbată sau contul blocat se aplică și sesiunilor deschise, în cel mult 5 minute.
builder.Services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.FromMinutes(5));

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

app.MapGet("/stare", () => Results.Ok(new { stare = "ok" })).AllowAnonymous();
app.MapAutentificare();
app.MapAdministrare();
app.MapSpital();
app.MapInterfata();

app.Run();

// Cu parola provizorie, contul poate doar să-și aleagă o parolă nouă (și să vadă cine e, /api/eu).
static Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder FaraAccesProvizoriu(Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder p) =>
    p.RequireAssertion(c => !c.User.HasClaim(Revendicari.AccesProvizoriu, "1"));

public partial class Program;
