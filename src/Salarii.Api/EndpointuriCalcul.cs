using Salarii.Servicii;

namespace Salarii.Api;

/// <summary>
/// Calculul lunii, sub /api/spital/luna: verificarea dinainte (oricine din spital o poate vedea), calculul
/// (administratorul spitalului și salarizarea) și statul de plată (oricine din spital).
/// </summary>
public static class EndpointuriCalcul
{
    public static void MapCalcul(this RouteGroupBuilder spital)
    {
        static ServiciuCalcul Serviciu(SpitalCurent s) => new(s.Baza, s.Cnp);

        spital.MapGet("/luna/verificare", (DateOnly? luna, SpitalCurent s) => Results.Ok(Serviciu(s).Verifica(luna)));
        spital.MapPost("/luna/calcul", (DateOnly? luna, SpitalCurent s) => Results.Ok(Serviciu(s).Calculeaza(luna)))
            .RequireAuthorization(Politici.SpitalScriere);
        spital.MapGet("/luna/stat-de-plata", (DateOnly? luna, SpitalCurent s) => Results.Ok(Serviciu(s).Stat(luna)));
    }
}
