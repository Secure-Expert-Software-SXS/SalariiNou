using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.Net.Http.Headers;
using Salarii.Catalog;

namespace Salarii.Api;

/// <summary>
/// Ce citiri intră în jurnalul accesului (<see cref="JurnalAcces"/>; auditul, S5): orice fișier descărcat (stat, fluturași,
/// declarații, fișierul băncii, liste, exportul unui spital) și ecranele cu date personale întregi (fișa angajatului, lista
/// pentru plata pe card, datele de declarat ale certificatelor medicale, căutarea după CNP).
/// </summary>
public static partial class JurnalAccesApi
{
    [GeneratedRegex(@"^/api/spital/angajati/(\d+)$")]
    private static partial Regex Fisa();

    private static readonly (string Cale, string Ce)[] CuDatePersonale =
    [
        ("/api/spital/plata-card", "Plata pe card"),
        ("/api/spital/luna/certificate-d112", "Certificatele medicale pentru D112"),
        ("/api/spital/persoane/cauta-cnp", "Căutare după CNP"),
    ];

    public static void UseJurnalAcces(this WebApplication app)
    {
        app.Use(async (ctx, next) =>
        {
            await next();
            if (ctx.Response.StatusCode != StatusCodes.Status200OK || ctx.User.Identity?.IsAuthenticated != true
                || !ctx.Request.Path.StartsWithSegments("/api", out var rest) || rest.StartsWithSegments("/autentificare"))
            {
                return;
            }
            string cale = ctx.Request.Path.Value ?? "";
            string? actiune = null, detalii = null;
            if (ContentDispositionHeaderValue.TryParse(ctx.Response.Headers[HeaderNames.ContentDisposition].ToString(), out var cd)
                && cd.DispositionType.Equals("attachment", StringComparison.OrdinalIgnoreCase))
            {
                actiune = cale.Contains("/export", StringComparison.Ordinal) ? JurnalAcces.Export : JurnalAcces.Descarcare;
                detalii = (cd.FileNameStar.Value ?? cd.FileName.Value ?? cale).Trim('"');
            }
            else if (HttpMethods.IsGet(ctx.Request.Method) && Fisa().Match(cale) is { Success: true } m)
            {
                (actiune, detalii) = (JurnalAcces.Citire, $"Fișa mărcii {m.Groups[1].Value}");
            }
            else if (CuDatePersonale.FirstOrDefault(x => cale == x.Cale) is { Ce: { } ce })
            {
                (actiune, detalii) = (JurnalAcces.Citire, ce + (ctx.Request.QueryString.HasValue ? $" ({ctx.Request.QueryString.Value!.TrimStart('?')})" : ""));
            }
            if (actiune is null)
            {
                return;
            }
            var catalog = ctx.RequestServices.GetRequiredService<CatalogDbContext>();
            long? spital = Endpointuri.SpitalDin(ctx.User);
            if (spital is null && cale.StartsWith("/api/admin/spitale/", StringComparison.Ordinal))
            {
                string cod = cale["/api/admin/spitale/".Length..].Split('/')[0];
                spital = catalog.Spitale.Where(s => s.Cod == cod).Select(s => (long?)s.Id).FirstOrDefault();
            }
            await JurnalAcces.ScrieAsync(catalog, ctx.User.Identity.Name ?? "", spital, Endpointuri.AdresaClient(ctx), actiune, detalii ?? "");
        });
    }
}
