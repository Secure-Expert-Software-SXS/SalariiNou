using Salarii.Servicii;

namespace Salarii.Api;

/// <param name="ConfirmCuProbleme">Închide deși luna are probleme (doar dacă spitalul are voie din administrare).</param>
public sealed record CerereInchidere(bool ConfirmCuProbleme = false);

/// <summary>
/// Calculul lunii, sub /api/spital/luna: verificarea dinainte (oricine din spital o poate vedea), calculul
/// (administratorul spitalului și salarizarea), statul de plată (oricine din spital) și închiderea lunii.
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

        // Închiderea lunii de lucru: ce o oprește (oricine din spital) și închiderea (administratorul și salarizarea).
        static ServiciuInchidere Inchidere(SpitalCurent s) => new(s.Baza, s.Spital!.InchidereLunaCuProbleme);
        spital.MapGet("/luna/inchidere", (SpitalCurent s) => Results.Ok(Inchidere(s).Verifica()));
        spital.MapPost("/luna/inchidere", (CerereInchidere? c, SpitalCurent s) => Results.Ok(Inchidere(s).Inchide(c?.ConfirmCuProbleme ?? false)))
            .RequireAuthorization(Politici.SpitalScriere);
    }
}
