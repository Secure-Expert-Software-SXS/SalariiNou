using Microsoft.AspNetCore.Authentication;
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
// Fără antetul „Server: Kestrel” (nu spune nimănui pe ce rulează programul).
builder.WebHost.ConfigureKestrel(o => o.AddServerHeader = false);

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
// A doua cale de intrare (cloud): conturile din Supabase, cu SUPABASE_URL și SUPABASE_CHEIE_PUBLICA.
builder.Services.AddHttpClient<LogareSupabase>(h => h.Timeout = TimeSpan.FromSeconds(15));
builder.Services.AddScoped<Salarii.Import.ServiciuImportVechi>();
builder.Services.AddScoped<Salarii.Import.ServiciuImportExcel>();

builder.Services.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies();
builder.Services.ConfigureApplicationCookie(o =>
{
    o.Cookie.Name = "salarii.sesiune";
    o.Cookie.HttpOnly = true;
    o.Cookie.SameSite = SameSiteMode.Strict;
    o.Cookie.SecurePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
    // O oră fără nicio cerere închide sesiunea (calculatoarele de la salarizare sunt folosite de mai mulți); oricum, după
    // 12 ore de la logare se intră din nou (auditul, M-5).
    o.ExpireTimeSpan = TimeSpan.FromHours(1);
    o.SlidingExpiration = true;
    // Un API nu redirecționează spre o pagină de logare: răspunde 401 (nelogat) sau 403 (fără drept).
    o.Events = new CookieAuthenticationEvents
    {
        // Verificarea sesiunilor deschise (cont blocat, alt rol, parolă nouă). Evenimentele de aici le înlocuiesc pe cele
        // puse de Identity, deci fără această linie verificarea nu mai rula deloc (auditul, S2).
        OnValidatePrincipal = async c =>
        {
            await SecurityStampValidator.ValidatePrincipalAsync(c);
            if (c.Principal is not null && c.Properties.Items.TryGetValue(LogatLa, out var la)
                && DateTimeOffset.TryParse(la, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var t)
                && DateTimeOffset.UtcNow - t > DurataMaximaSesiune)
            {
                c.RejectPrincipal();
                await c.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
            }
        },
        // Ora logării rămâne în sesiune și când cookie-ul se reînnoiește (pentru durata maximă).
        OnSigningIn = c =>
        {
            c.Properties.Items.TryAdd(LogatLa, DateTimeOffset.UtcNow.ToString("O", System.Globalization.CultureInfo.InvariantCulture));
            return Task.CompletedTask;
        },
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
// Cel mult 10 încercări de logare pe minut de la aceeași adresă (auditul, S8): ghicirea parolelor pe multe conturi se oprește.
builder.Services.AddRateLimiter(o =>
{
    o.AddPolicy(Endpointuri.LimitaLogare, ctx => ctx.Connection.RemoteIpAddress is { } ip
        ? System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(ip.ToString(), _ => new System.Threading.RateLimiting.FixedWindowRateLimiterOptions
        {
            PermitLimit = 10,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
        })
        : System.Threading.RateLimiting.RateLimitPartition.GetNoLimiter(""));
    o.OnRejected = async (c, ct) =>
    {
        c.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        var catalog = c.HttpContext.RequestServices.GetRequiredService<CatalogDbContext>();
        await JurnalAcces.ScrieAsync(catalog, "", null, Endpointuri.AdresaClient(c.HttpContext), JurnalAcces.LogareNereusita,
            "prea multe încercări de la această adresă", ct);
        await c.HttpContext.Response.WriteAsJsonAsync(new
        {
            title = "Prea multe încercări de logare de la acest calculator. Așteptați un minut și încercați din nou.",
            status = StatusCodes.Status429TooManyRequests,
        }, ct);
    };
});
// Alegerile din liste (felul sporului, modul de calcul...) circulă ca text („SumaFixa”), nu ca numere.
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter()));

var app = builder.Build();

// În spatele unui proxy (cloud), adresa calculatorului vine din antetul X-Forwarded-For, dar numai de la proxy-urile din
// ADRESE_PROXY (adrese IP despărțite prin virgulă). Fără ea, limita logărilor și jurnalul accesului ar vedea doar proxy-ul.
if (builder.Configuration["ADRESE_PROXY"] is { Length: > 0 } adreseProxy)
{
    var optiuniProxy = new Microsoft.AspNetCore.Builder.ForwardedHeadersOptions
    {
        ForwardedHeaders = Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedFor | Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedProto,
    };
    optiuniProxy.KnownProxies.Clear();
    optiuniProxy.KnownIPNetworks.Clear();
    foreach (var a in adreseProxy.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
    {
        optiuniProxy.KnownProxies.Add(System.Net.IPAddress.Parse(a));
    }
    app.UseForwardedHeaders(optiuniProxy);
}

app.UseExceptionHandler();
app.UseSiguranta();
app.UseHttpsRedirection();
app.UseInterfata();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.UseJurnalAcces();

// Starea programului, pentru instalare și actualizare (și pentru un monitor al IT-ului): versiunea care rulează și dacă
// ajunge la catalog, adus la versiunea programului. Altfel 503, ca scripturile să știe că ceva nu e în ordine.
var versiuneProgram = VersiuneProgram.Citeste();
app.MapGet("/stare", async (CatalogDbContext catalog, HttpContext ctx, CancellationToken ct) =>
{
    // Versiunea exactă doar pe serverul însuși (scripturile de instalare și actualizare) sau în procesul de test (fără adresă), nu oricui din rețea.
    var versiune = ctx.Connection.RemoteIpAddress is not { } ip || System.Net.IPAddress.IsLoopback(ip) ? versiuneProgram : null;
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

CertificatHttps.VerificaLaPornire(app);
app.Run();

// Cu parola provizorie, contul poate doar să-și aleagă o parolă nouă (și să vadă cine e, /api/eu).
static Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder FaraAccesProvizoriu(Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder p) =>
    p.RequireAssertion(c => !c.User.HasClaim(Revendicari.AccesProvizoriu, "1"));

public partial class Program
{
    /// <summary>Cheia din sesiune cu ora logării.</summary>
    private const string LogatLa = "salarii:logat-la";

    /// <summary>După atâtea ore de la logare sesiunea se închide, oricât s-ar lucra.</summary>
    private static readonly TimeSpan DurataMaximaSesiune = TimeSpan.FromHours(12);
}
