using System.Security.Claims;
using Salarii.Catalog;

namespace Salarii.Api;

/// <summary>
/// Conturile spitalului (/api/spital/utilizatori), doar pentru administratorul spitalului: lista, cont nou cu parolă
/// provizorie, nume și rol, blocare, deblocare, parolă provizorie nouă. Spitalul vine din contul logat.
/// </summary>
public static class EndpointuriUtilizatori
{
    public static void MapUtilizatori(this RouteGroupBuilder spital)
    {
        var g = spital.MapGroup("/utilizatori").RequireAuthorization(Politici.SpitalAdministrator);
        static string Eu(ClaimsPrincipal u) => u.FindFirstValue(ClaimTypes.NameIdentifier)!;

        g.MapGet("", async (SpitalCurent s, ServiciuConturiSpital c, ClaimsPrincipal u) =>
            Results.Ok(await c.ListaAsync(s.Spital!, Eu(u))));
        g.MapPost("", async (ContNouDate d, SpitalCurent s, ServiciuConturiSpital c, ClaimsPrincipal u) =>
            Results.Ok(await c.AdaugaAsync(s.Spital!, Eu(u), d)));
        g.MapPut("/{id}", async (string id, ContDate d, SpitalCurent s, ServiciuConturiSpital c, ClaimsPrincipal u) =>
            Results.Ok(await c.ModificaAsync(s.Spital!, Eu(u), id, d)));
        g.MapPost("/{id}/blocare", async (string id, SpitalCurent s, ServiciuConturiSpital c, ClaimsPrincipal u) =>
            Results.Ok(await c.BlocheazaAsync(s.Spital!, Eu(u), id)));
        g.MapPost("/{id}/deblocare", async (string id, SpitalCurent s, ServiciuConturiSpital c, ClaimsPrincipal u) =>
            Results.Ok(await c.DeblocheazaAsync(s.Spital!, Eu(u), id)));
        g.MapPost("/{id}/parola-noua", async (string id, SpitalCurent s, ServiciuConturiSpital c, ClaimsPrincipal u) =>
            Results.Ok(await c.ParolaNouaAsync(s.Spital!, Eu(u), id)));
    }
}
