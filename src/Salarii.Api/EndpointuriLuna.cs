using System.Security.Claims;
using Salarii.Servicii;

namespace Salarii.Api;

public sealed record CererePornireLuna(DateOnly Luna);

/// <summary>
/// Luna de lucru și datele lunare ale angajaților, sub /api/spital. Citirea: orice cont al spitalului; scrierea:
/// administratorul spitalului și salarizarea.
/// </summary>
public static class EndpointuriLuna
{
    public static void MapLuna(this RouteGroupBuilder spital)
    {
        static ServiciuLuna Serviciu(SpitalCurent s) => new(s.Baza, s.Cnp);

        spital.MapGet("/luna", (SpitalCurent s) => Results.Ok(Serviciu(s).Stare()));
        spital.MapPost("/luna/pornire", (CererePornireLuna c, SpitalCurent s) => Results.Ok(Serviciu(s).PornestePrimaLuna(c.Luna)))
            .RequireAuthorization(Politici.SpitalScriere);
        // Pontajul tuturor angajaților (orele în plus și absențele), ca într-o foaie de calcul.
        spital.MapGet("/luna/pontaj", (DateOnly? luna, SpitalCurent s) => Results.Ok(Serviciu(s).Pontaj(luna)));
        spital.MapPut("/luna/pontaj", (PontajDate d, SpitalCurent s) => Results.Ok(Serviciu(s).SalveazaPontaj(d)))
            .RequireAuthorization(Politici.SpitalScriere);

        // Certificatele medicale plătite într-o lună, cu datele care se declară în D112, și corectarea acestor date (și într-o
        // lună închisă: nu schimbă banii), pentru D112 rectificativă.
        spital.MapGet("/luna/certificate-d112", (DateOnly luna, SpitalCurent s, ClaimsPrincipal u) =>
            Results.Ok(DatePersonaleProtejate.Certificate(Serviciu(s).CertificateD112(luna), u)));
        spital.MapPut("/luna/certificate-d112/{id:long}", (long id, DateDeclarareCertificat d, SpitalCurent s) =>
            Results.Ok(Serviciu(s).CorecteazaCertificatD112(id, d))).RequireAuthorization(Politici.SpitalScriere);

        var a = spital.MapGroup("/angajati/{marca:long}");
        a.MapGet("/luna", (long marca, DateOnly? luna, SpitalCurent s, ClaimsPrincipal u) =>
            Results.Ok(DatePersonaleProtejate.Luna(Serviciu(s).LunaAngajat(marca, luna), u)));

        var w = a.MapGroup("").RequireAuthorization(Politici.SpitalScriere);
        w.MapPut("/ore-speciale", (long marca, OreSpecialeDate d, SpitalCurent s) => Results.Ok(Serviciu(s).SalveazaOreSpeciale(marca, d)));
        w.MapDelete("/ore-speciale/{id:long}", (long marca, long id, SpitalCurent s) => Results.Ok(Serviciu(s).StergeOreSpeciale(marca, id)));

        // Sumele lunii scrise de mână (premii, diferențe, spor suplimentar, corecții): un singur formular pe lună.
        w.MapPut("/sume-luna", (long marca, SumeLunaDate d, SpitalCurent s) => Results.Ok(Serviciu(s).SalveazaSumeLuna(marca, d)));

        Date<ConcediuDate>(w, "concedii", (s, m, id, d) => s.SalveazaConcediu(m, id, d), (s, m, id) => s.StergeConcediu(m, id));
        Date<ConcediuMedicalDate>(w, "concedii-medicale", (s, m, id, d) => s.SalveazaConcediuMedical(m, id, d), (s, m, id) => s.StergeConcediuMedical(m, id));
        // Baza, procentul și indemnizația pe zi, înainte de salvare (fără să se scrie nimic).
        a.MapPost("/concedii-medicale/calcul", (long marca, long? id, ConcediuMedicalDate d, SpitalCurent s) =>
            Results.Ok(Serviciu(s).CalculeazaConcediuMedical(marca, id, d)));
        Date<GardaDate>(w, "garzi", (s, m, id, d) => s.SalveazaGarda(m, id, d), (s, m, id) => s.StergeGarda(m, id));
        Date<RetinereDate>(w, "retineri", (s, m, id, d) => s.SalveazaRetinere(m, id, d), (s, m, id) => s.StergeRetinere(m, id));
        Date<PrimaDate>(w, "prime", (s, m, id, d) => s.SalveazaPrima(m, id, d), (s, m, id) => s.StergePrima(m, id));

        // Răspunsul fiecărei scrieri e luna angajatului, actualizată (ecranul nu mai trebuie să o ceară separat).
        static void Date<T>(RouteGroupBuilder w, string cale,
            Func<ServiciuLuna, long, long?, T, LunaAngajat> salveaza, Func<ServiciuLuna, long, long, LunaAngajat> sterge)
        {
            w.MapPost($"/{cale}", (long marca, T d, SpitalCurent s) => Results.Ok(salveaza(Serviciu(s), marca, null, d)));
            w.MapPut($"/{cale}/{{id:long}}", (long marca, long id, T d, SpitalCurent s) => Results.Ok(salveaza(Serviciu(s), marca, id, d)));
            w.MapDelete($"/{cale}/{{id:long}}", (long marca, long id, SpitalCurent s) => Results.Ok(sterge(Serviciu(s), marca, id)));
        }
    }
}
