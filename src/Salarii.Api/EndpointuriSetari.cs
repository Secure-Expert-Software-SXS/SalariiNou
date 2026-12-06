using Salarii.Servicii;

namespace Salarii.Api;

/// <summary>
/// Setările spitalului (/api/spital/setari) și parametrii legali (/api/spital/parametri-legali). Citirea: orice cont al
/// spitalului. Schimbarea unei setări (PUT): administratorul spitalului și salarizarea; se aplică din luna de lucru.
/// O valoare nouă a unui parametru legal (POST): doar administratorul spitalului, când legea s-a schimbat și
/// actualizarea programului nu a sosit încă.
/// </summary>
public static class EndpointuriSetari
{
    public static void MapSetari(this RouteGroupBuilder spital)
    {
        spital.MapGet("/setari", (SpitalCurent s) => Results.Ok(new ServiciuSetari(s.Baza).Setari()));

        spital.MapPut("/setari/{cod}", (string cod, SetareDate d, SpitalCurent s) =>
            Results.Ok(new ServiciuSetari(s.Baza).SalveazaSetare(cod, d))).RequireAuthorization(Politici.SpitalScriere);

        spital.MapGet("/parametri-legali", (SpitalCurent s) => Results.Ok(new ServiciuSetari(s.Baza).ParametriLegali()));

        spital.MapPost("/parametri-legali/{cod}", (string cod, ParametruNouDate d, SpitalCurent s) =>
            Results.Ok(new ServiciuSetari(s.Baza).AdaugaValoareParametru(cod, d))).RequireAuthorization(Politici.SpitalAdministrator);
    }
}
