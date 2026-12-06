using Microsoft.Extensions.FileProviders;
using Microsoft.Net.Http.Headers;

namespace Salarii.Api;

/// <summary>
/// Interfața web (fișierele construite din <c>web/</c> cu <c>npm run build</c>) servită de API, la aceeași adresă: la
/// fel în cloud și la instalarea locală. Dosarul: setarea <c>INTERFATA_DIR</c> sau, fără ea, <c>wwwroot</c> de lângă API.
/// Fără dosar (în dezvoltare, cu <c>npm run dev</c>), API-ul răspunde doar la /api.
/// </summary>
public static class Interfata
{
    private static PhysicalFileProvider? Fisiere(WebApplication app)
    {
        string? dir = app.Configuration["INTERFATA_DIR"];
        dir = string.IsNullOrWhiteSpace(dir) ? app.Environment.WebRootPath : Path.GetFullPath(dir);
        return dir is not null && File.Exists(Path.Combine(dir, "index.html")) ? new PhysicalFileProvider(dir) : null;
    }

    /// <summary>Fișierele interfeței (scripturi, stiluri, fonturi), fără logare. Se pune înaintea autentificării.</summary>
    public static void UseInterfata(this WebApplication app)
    {
        if (Fisiere(app) is not { } fisiere)
        {
            return;
        }
        app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = fisiere,
            // Fișierele din assets au amprenta conținutului în nume: nu se schimbă niciodată.
            OnPrepareResponse = c => c.Context.Response.Headers[HeaderNames.CacheControl] =
                c.Context.Request.Path.StartsWithSegments("/assets") ? "public, max-age=31536000, immutable" : "no-cache",
        });
    }

    /// <summary>
    /// Orice adresă a interfeței (/angajati, /setari?grupa=...) primește pagina interfeței, care alege singură ecranul;
    /// o adresă /api necunoscută rămâne 404.
    /// </summary>
    public static void MapInterfata(this WebApplication app)
    {
        if (Fisiere(app) is not { } fisiere)
        {
            return;
        }
        app.MapFallback("/api/{**rest}", () => Results.NotFound());
        app.MapFallbackToFile("{*ruta:nonfile}", "index.html", new StaticFileOptions
        {
            FileProvider = fisiere,
            OnPrepareResponse = c => c.Context.Response.Headers[HeaderNames.CacheControl] = "no-cache",
        }).AllowAnonymous();
    }
}
