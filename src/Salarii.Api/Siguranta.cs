using Microsoft.Net.Http.Headers;

namespace Salarii.Api;

/// <summary>
/// Antetele de siguranță ale paginilor și verificarea că o cerere care schimbă date vine din aplicație (auditul, S9).
/// </summary>
public static class Siguranta
{
    /// <summary>
    /// Ce poate încărca pagina: doar fișierele programului (interfața nu folosește nimic din afară); nu poate fi pusă într-o
    /// pagină străină (frame-ancestors).
    /// </summary>
    private const string PoliticaContinut = "default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'; " +
        "img-src 'self' data: blob:; font-src 'self' data:; connect-src 'self'; object-src 'none'; base-uri 'self'; " +
        "form-action 'self'; frame-ancestors 'none'";

    public static void UseSiguranta(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment())
        {
            // Browserul ține minte că programul se deschide doar prin https.
            app.UseHsts();
        }
        app.Use(async (ctx, next) =>
        {
            var h = ctx.Response.Headers;
            h[HeaderNames.XContentTypeOptions] = "nosniff";
            h[HeaderNames.XFrameOptions] = "DENY";
            h["Referrer-Policy"] = "no-referrer";
            h[HeaderNames.ContentSecurityPolicy] = PoliticaContinut;
            bool api = ctx.Request.Path.StartsWithSegments("/api");
            if (api)
            {
                // Fișele, statele și fișierele băncii nu rămân în memoria browserului unui calculator folosit de mai mulți.
                ctx.Response.OnStarting(() =>
                {
                    ctx.Response.Headers[HeaderNames.CacheControl] = "no-store";
                    return Task.CompletedTask;
                });
            }
            if (api && !HttpMethods.IsGet(ctx.Request.Method) && !HttpMethods.IsHead(ctx.Request.Method) && !DinAplicatie(ctx.Request))
            {
                ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
                await ctx.Response.WriteAsJsonAsync(new { title = "Cererea nu vine din programul Salarii.", status = 403 });
                return;
            }
            await next();
        });
    }

    /// <summary>
    /// O cerere care schimbă date trebuie să vină din paginile programului, nu de pe alt site unde utilizatorul e logat
    /// în același timp (protecția cookie-ului, SameSite, nu acoperă un site de pe același domeniu sau un browser vechi).
    /// Browserele trimit <c>Sec-Fetch-Site</c>; cele vechi doar <c>Origin</c>. Scripturile și testele nu trimit niciunul.
    /// </summary>
    public static bool DinAplicatie(HttpRequest r)
    {
        string? site = r.Headers["Sec-Fetch-Site"];
        if (!string.IsNullOrEmpty(site))
        {
            return site is "same-origin" or "none";
        }
        string? origine = r.Headers[HeaderNames.Origin];
        if (string.IsNullOrEmpty(origine) || origine == "null")
        {
            return string.IsNullOrEmpty(origine);
        }
        return Uri.TryCreate(origine, UriKind.Absolute, out var u)
            && string.Equals(u.Authority, r.Host.Value, StringComparison.OrdinalIgnoreCase);
    }
}
