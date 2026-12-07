using Salarii.Servicii;

namespace Salarii.Api;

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
        spital.MapGet("/luna/inchidere", (SpitalCurent s) => Results.Ok(new ServiciuInchidere(s.Baza).Verifica()));
        spital.MapPost("/luna/inchidere", (SpitalCurent s) => Results.Ok(new ServiciuInchidere(s.Baza).Inchide()))
            .RequireAuthorization(Politici.SpitalScriere);

        // D112 a unei luni calculate: rezumatul și problemele (oricine din spital), fișierul pentru ANAF (cu CNP-urile).
        static ServiciuD112 D112(SpitalCurent s) =>
            new(s.Baza, s.Cnp, new SpitalCatalogD112(s.Spital!.Cui, s.Spital.Nume, s.Spital.Adresa));
        spital.MapGet("/declaratii/d112", (DateOnly? luna, SpitalCurent s) => Results.Ok(D112(s).Rezumat(luna)));
        spital.MapGet("/declaratii/d112/fisier", (DateOnly? luna, SpitalCurent s) =>
        {
            var (nume, continut) = D112(s).Fisier(luna);
            return Results.File(continut, "application/xml", nume);
        }).RequireAuthorization(Politici.SpitalDeclaratii);
    }
}
