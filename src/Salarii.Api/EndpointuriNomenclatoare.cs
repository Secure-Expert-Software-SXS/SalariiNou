using Salarii.Domeniu;
using Salarii.Servicii;

namespace Salarii.Api;

/// <summary>
/// Nomenclatoarele spitalului, sub /api/spital/nomenclatoare. Citirea: orice cont al spitalului. Adăugarea (POST) și
/// modificarea (PUT): administratorul spitalului și salarizarea. Nu există ștergere.
/// </summary>
public static class EndpointuriNomenclatoare
{
    public static void MapNomenclatoare(this RouteGroupBuilder spital)
    {
        var g = spital.MapGroup("/nomenclatoare");

        // Toate listele odată, pentru câmpurile de alegere din ecrane.
        g.MapGet("", (SpitalCurent s) =>
        {
            var n = new ServiciuNomenclatoare(s.Baza);
            return Results.Ok(new
            {
                functii = n.Functii(),
                locuriMunca = n.LocuriMunca(),
                sporuri = n.Sporuri(),
                tipuriRetinere = n.TipuriRetinere(),
                sindicate = n.Sindicate(),
                banci = n.Banci(),
                tipuriPrima = n.TipuriPrima(),
                regimuriLucru = n.RegimuriLucru(),
                tipuriConcediu = n.TipuriConcediu(),
                tipuriConcediuMedical = n.TipuriConcediuMedical(),
                tipuriGarda = n.TipuriGarda(),
                gradeHandicap = n.GradeHandicap(),
                gradatii = n.Gradatii(),
                grade = n.Grade(),
                // Listele oficiale ale D112 (nu se schimbă din spital).
                caseSanatate = NomenclatoareAnaf.CaseSanatate.Select(c => new { c.Cod, c.Denumire }),
                conditiiMunca = NomenclatoareAnaf.ConditiiMunca.Select(c => new { c.Cod, c.Denumire, c.Categorie }),
            });
        });

        Nomenclator<FunctieDate, FunctieDto>(g, "functii", n => n.Functii(), (n, id, d) => n.SalveazaFunctie(id, d), x => x.Id);
        Nomenclator<LocMuncaDate, LocMuncaDto>(g, "locuri-munca", n => n.LocuriMunca(), (n, id, d) => n.SalveazaLocMunca(id, d), x => x.Id);
        Nomenclator<SporDate, SporDto>(g, "sporuri", n => n.Sporuri(), (n, id, d) => n.SalveazaSpor(id, d), x => x.Id);
        Nomenclator<TipRetinereDate, TipRetinereDto>(g, "tipuri-retinere", n => n.TipuriRetinere(), (n, id, d) => n.SalveazaTipRetinere(id, d), x => x.Id);
        Nomenclator<SindicatDate, SindicatDto>(g, "sindicate", n => n.Sindicate(), (n, id, d) => n.SalveazaSindicat(id, d), x => x.Id);
        Nomenclator<BancaDate, BancaDto>(g, "banci", n => n.Banci(), (n, id, d) => n.SalveazaBanca(id, d), x => x.Id);
        Nomenclator<TipPrimaDate, TipPrimaDto>(g, "tipuri-prima", n => n.TipuriPrima(), (n, id, d) => n.SalveazaTipPrima(id, d), x => x.Id);
    }

    /// <summary>GET lista, POST rând nou, PUT {id} modificare, pentru un nomenclator configurat de spital.</summary>
    private static void Nomenclator<TDate, TDto>(RouteGroupBuilder g, string cale,
        Func<ServiciuNomenclatoare, List<TDto>> lista,
        Func<ServiciuNomenclatoare, long?, TDate, TDto> salveaza,
        Func<TDto, long> id)
    {
        // Serviciul se creează în corpul cererii: baza spitalului e disponibilă abia după filtrul de spital.
        g.MapGet($"/{cale}", (SpitalCurent s) => Results.Ok(lista(new ServiciuNomenclatoare(s.Baza))));

        g.MapPost($"/{cale}", (TDate d, SpitalCurent s) =>
        {
            var r = salveaza(new ServiciuNomenclatoare(s.Baza), null, d);
            return Results.Created($"/api/spital/nomenclatoare/{cale}/{id(r)}", r);
        }).RequireAuthorization(Politici.SpitalScriere);

        g.MapPut($"/{cale}/{{id:long}}", (long id, TDate d, SpitalCurent s) =>
            Results.Ok(salveaza(new ServiciuNomenclatoare(s.Baza), id, d))).RequireAuthorization(Politici.SpitalScriere);
    }
}
