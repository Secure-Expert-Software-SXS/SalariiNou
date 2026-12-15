using Salarii.Servicii;

namespace Salarii.Api;

/// <summary>
/// Setările spitalului (/api/spital/setari) și parametrii legali (/api/spital/parametri-legali). Citirea: orice cont al
/// spitalului. Schimbarea unei setări (PUT): administratorul spitalului și salarizarea; se aplică din luna de lucru.
/// O valoare nouă a unui parametru legal (POST): doar administratorul spitalului, când legea s-a schimbat și
/// actualizarea programului nu a sosit încă. Tot aici: zilele libere (/api/spital/calendar) și jurnalul modificărilor
/// (/api/spital/jurnal).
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

        // Zilele libere: citirea pentru orice cont; schimbarea unei zile, ca orice dată a lunii.
        spital.MapGet("/calendar", (int an, SpitalCurent s) => Results.Ok(new ServiciuCalendar(s.Baza).An(an)));

        spital.MapPut("/calendar", (SchimbareZiDate d, SpitalCurent s) =>
            Results.Ok(new ServiciuCalendar(s.Baza).SchimbaZi(d))).RequireAuthorization(Politici.SpitalScriere);

        // Jurnalul modificărilor: cine a schimbat ce. Îl văd conturile care pot modifica datele (administratorul, salarizarea).
        spital.MapGet("/jurnal", (DateOnly? deLa, DateOnly? panaLa, string? utilizator, long? marca, string? ce, long? inainte, SpitalCurent s) =>
            Results.Ok(new ServiciuJurnal(s.Baza).Lista(new FiltruJurnal(deLa, panaLa, utilizator, marca, ce, inainte))))
            .RequireAuthorization(Politici.SpitalScriere);

        // Jurnalul accesului (logări, fișe deschise, descărcări): doar administratorul spitalului, doar spitalul lui (auditul, S5).
        spital.MapGet("/jurnal-acces", async (DateOnly? deLa, DateOnly? panaLa, string? utilizator, SpitalCurent s,
            Salarii.Catalog.CatalogDbContext catalog, CancellationToken ct) =>
            Results.Ok(await Salarii.Catalog.JurnalAcces.ListaAsync(catalog, s.Spital!.Id, deLa, panaLa, utilizator, ct)))
            .RequireAuthorization(Politici.SpitalAdministrator);
    }
}
