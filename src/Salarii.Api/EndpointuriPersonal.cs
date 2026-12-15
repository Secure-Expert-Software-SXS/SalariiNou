using Salarii.Servicii;

namespace Salarii.Api;

public sealed record CerereCnp(string Cnp);
public sealed record CerereSchimbareIncadrare(DateOnly DeLa, DateIncadrare Incadrare);
public sealed record CerereIncetare(DateOnly? Data);

/// <summary>
/// Persoanele și angajații spitalului, sub /api/spital. Citirea: orice cont al spitalului; modificările: administratorul
/// spitalului și salarizarea. CNP-ul se trimite doar în corpul cererii, niciodată în adresă.
/// </summary>
public static class EndpointuriPersonal
{
    public static void MapPersonal(this RouteGroupBuilder spital)
    {
        static ServiciuPersonal Serviciu(SpitalCurent s) => new(s.Baza, s.Cnp);

        // Căutarea după CNP e o citire, dar CNP-ul nu are voie în adresă (ar rămâne în jurnalele serverelor). Se folosește la
        // angajare și întoarce datele personale întregi, deci doar pentru cine angajează (auditul, S3).
        spital.MapPost("/persoane/cauta-cnp", (CerereCnp c, SpitalCurent s) => Results.Ok(new { persoana = Serviciu(s).CautaCnp(c.Cnp) }))
            .RequireAuthorization(Politici.SpitalScriere);

        spital.MapPut("/persoane/{id:long}", (long id, DatePersonale d, SpitalCurent s) => Results.Ok(Serviciu(s).ModificaPersoana(id, d)))
            .RequireAuthorization(Politici.SpitalScriere);

        // Indexarea salariilor tarifare: întâi lista (cine, cât avea, cât va avea), apoi aplicarea pentru cei aleși.
        spital.MapPost("/indexare/previzualizare", (IndexareDate d, SpitalCurent s) => Results.Ok(new ServiciuIndexare(s.Baza).Previzualizare(d)))
            .RequireAuthorization(Politici.SpitalScriere);
        spital.MapPost("/indexare", (IndexareAplicare a, SpitalCurent s) => Results.Ok(new ServiciuIndexare(s.Baza).Aplica(a)))
            .RequireAuthorization(Politici.SpitalScriere);
        // Ultima indexare și anularea ei (auditul, U9): salariile revin la cele de dinainte, cât luna e deschisă.
        spital.MapGet("/indexare/ultima", (SpitalCurent s) => Results.Ok(new { indexare = new ServiciuIndexare(s.Baza).Ultima() }))
            .RequireAuthorization(Politici.SpitalScriere);
        spital.MapPost("/indexare/{id:long}/anulare", (long id, SpitalCurent s) =>
        {
            new ServiciuIndexare(s.Baza).Anuleaza(id);
            return Results.NoContent();
        }).RequireAuthorization(Politici.SpitalScriere);

        // Verificarea încadrării: salariul fiecăruia față de cel stabilit pentru funcția și gradația lui; apoi, pentru cei
        // aleși, salariul funcției de la data verificării.
        spital.MapPost("/incadrare/verificare", (IncadrareFiltru f, SpitalCurent s) => Results.Ok(new ServiciuIncadrare(s.Baza).Verifica(f)))
            .RequireAuthorization(Politici.SpitalScriere);
        spital.MapPost("/incadrare", (IncadrareAplicare a, SpitalCurent s) => Results.Ok(new ServiciuIncadrare(s.Baza).Aplica(a)))
            .RequireAuthorization(Politici.SpitalScriere);

        var g = spital.MapGroup("/angajati");

        g.MapGet("", (bool? activi, SpitalCurent s) => Results.Ok(Serviciu(s).Lista(activi ?? true)));
        g.MapGet("/{marca:long}", (long marca, SpitalCurent s, System.Security.Claims.ClaimsPrincipal u) =>
            Results.Ok(DatePersonaleProtejate.Fisa(Serviciu(s).Fisa(marca), u)));

        var scriere = g.MapGroup("").RequireAuthorization(Politici.SpitalScriere);
        scriere.MapPost("", (DateAngajare d, SpitalCurent s) =>
        {
            var fisa = Serviciu(s).Angajeaza(d);
            return Results.Created($"/api/spital/angajati/{fisa.Marca}", fisa);
        });
        scriere.MapPut("/{marca:long}/contract", (long marca, DateContract d, SpitalCurent s) => Results.Ok(Serviciu(s).ModificaContract(marca, d)));
        scriere.MapPut("/{marca:long}/vechime", (long marca, VechimeDate d, SpitalCurent s) => Results.Ok(Serviciu(s).CorecteazaVechimea(marca, d)));
        scriere.MapPost("/{marca:long}/incadrari", (long marca, CerereSchimbareIncadrare c, SpitalCurent s) =>
            Results.Ok(Serviciu(s).SchimbaIncadrarea(marca, c.DeLa, c.Incadrare)));
        scriere.MapPost("/{marca:long}/sporuri", (long marca, SporAcordatDate d, SpitalCurent s) => Results.Ok(Serviciu(s).AcordaSpor(marca, d)));
        scriere.MapPut("/{marca:long}/sporuri/{id:long}", (long marca, long id, SporAcordatDate d, SpitalCurent s) =>
            Results.Ok(Serviciu(s).ModificaSporAcordat(marca, id, d)));
        scriere.MapPost("/{marca:long}/incetare", (long marca, CerereIncetare c, SpitalCurent s) => Results.Ok(Serviciu(s).Inceteaza(marca, c.Data)));
    }
}
