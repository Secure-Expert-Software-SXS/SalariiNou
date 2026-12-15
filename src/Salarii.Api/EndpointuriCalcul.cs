using Salarii.Servicii;
using Salarii.Servicii.ImportExcel;
using Salarii.Servicii.PrimaLuna;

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
        spital.MapGet("/luna/stat-de-plata", (DateOnly? luna, string? loc, string? sursa, SpitalCurent s) =>
            Results.Ok(Serviciu(s).Stat(luna, loc, sursa)));

        // Documentele lunii calculate (aceleași sume ca statul de pe ecran, fără CNP-uri): oricine din spital.
        static ServiciuDocumente Documente(SpitalCurent s) =>
            new(s.Baza, s.Cnp, new SpitalCatalogD112(s.Spital!.Cui, s.Spital.Nume, s.Spital.Adresa));
        spital.MapGet("/luna/stat-de-plata/pdf", (DateOnly? luna, string? loc, string? sursa, SpitalCurent s) =>
        {
            var (nume, continut) = Documente(s).StatPdf(luna, loc, sursa);
            return Results.File(continut, "application/pdf", nume);
        });
        spital.MapGet("/luna/stat-de-plata/excel", (DateOnly? luna, string? loc, string? sursa, SpitalCurent s) =>
        {
            var (nume, continut) = Documente(s).StatExcel(luna, loc, sursa);
            return Results.File(continut, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", nume);
        });
        spital.MapGet("/luna/fluturasi/luni", (long marca, SpitalCurent s) => Results.Ok(Documente(s).LuniCalculate(marca)));
        spital.MapGet("/luna/fluturasi/date", (DateOnly? luna, long? marca, SpitalCurent s) =>
            Results.Ok(Documente(s).Fluturasi(luna, marca)));
        spital.MapGet("/luna/fluturasi", (DateOnly? luna, long? marca, SpitalCurent s) =>
        {
            var (nume, continut) = Documente(s).FluturasiPdf(luna, marca);
            return Results.File(continut, "application/pdf", nume);
        });

        // Recapitulația unei luni calculate: tot spitalul, un loc de muncă sau o sursă de finanțare (fără CNP-uri).
        spital.MapGet("/luna/recapitulatie", (DateOnly? luna, string? loc, string? sursa, SpitalCurent s) =>
            Results.Ok(Documente(s).Recapitulatie(luna, loc, sursa)));
        spital.MapGet("/luna/recapitulatie/pdf", (DateOnly? luna, string? loc, string? sursa, SpitalCurent s) =>
        {
            var (nume, continut) = Documente(s).RecapitulatiePdf(luna, loc, sursa);
            return Results.File(continut, "application/pdf", nume);
        });
        spital.MapGet("/luna/recapitulatie/excel", (DateOnly? luna, string? loc, string? sursa, SpitalCurent s) =>
        {
            var (nume, continut) = Documente(s).RecapitulatieExcel(luna, loc, sursa);
            return Results.File(continut, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", nume);
        });

        // Listele lunare (centralizatoarele reținerilor și sporurilor ...), din aceleași sume (fără CNP-uri).
        spital.MapGet("/liste", () => Results.Ok(Salarii.Servicii.Documente.ListeLunare.Tipuri));
        spital.MapGet("/luna/liste/{cod}", (string cod, DateOnly? luna, string? loc, string? sursa, bool? centralizat, SpitalCurent s) =>
            Results.Ok(Documente(s).Lista(cod, luna, loc, sursa, centralizat == true)));
        spital.MapGet("/luna/liste/{cod}/pdf", (string cod, DateOnly? luna, string? loc, string? sursa, bool? centralizat, SpitalCurent s) =>
        {
            var (nume, continut) = Documente(s).ListaPdf(cod, luna, loc, sursa, centralizat == true);
            return Results.File(continut, "application/pdf", nume);
        });
        spital.MapGet("/luna/liste/{cod}/excel", (string cod, DateOnly? luna, string? loc, string? sursa, bool? centralizat, SpitalCurent s) =>
        {
            var (nume, continut) = Documente(s).ListaExcel(cod, luna, loc, sursa, centralizat == true);
            return Results.File(continut, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", nume);
        });

        // Nota contabilă de salarii a unei luni calculate (fără CNP-uri): oricine din spital.
        spital.MapGet("/luna/nota-contabila", (DateOnly? luna, string? loc, string? sursa, SpitalCurent s) =>
            Results.Ok(Documente(s).NotaContabila(luna, loc, sursa)));
        spital.MapGet("/luna/nota-contabila/pdf", (DateOnly? luna, string? loc, string? sursa, SpitalCurent s) =>
        {
            var (nume, continut) = Documente(s).NotaContabilaPdf(luna, loc, sursa);
            return Results.File(continut, "application/pdf", nume);
        });
        spital.MapGet("/luna/nota-contabila/excel", (DateOnly? luna, string? loc, string? sursa, SpitalCurent s) =>
        {
            var (nume, continut) = Documente(s).NotaContabilaExcel(luna, loc, sursa);
            return Results.File(continut, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", nume);
        });

        // Rândurile notei (conturile și sumele adunate): le vede oricine din spital, le modifică administratorul,
        // salarizarea și contabilitatea.
        static ServiciuNotaContabila Nota(SpitalCurent s) => new(s.Baza);
        spital.MapGet("/nota-contabila/randuri", (SpitalCurent s) => Results.Ok(Nota(s).Definitie()));
        spital.MapPost("/nota-contabila/randuri", (RandNotaDate d, SpitalCurent s) => Results.Ok(Nota(s).Salveaza(null, d)))
            .RequireAuthorization(Politici.SpitalContabilitate);
        spital.MapPut("/nota-contabila/randuri/{id:long}", (long id, RandNotaDate d, SpitalCurent s) => Results.Ok(Nota(s).Salveaza(id, d)))
            .RequireAuthorization(Politici.SpitalContabilitate);
        spital.MapPost("/nota-contabila/randuri/{id:long}/muta", (long id, bool sus, SpitalCurent s) => Results.Ok(Nota(s).Muta(id, sus)))
            .RequireAuthorization(Politici.SpitalContabilitate);
        spital.MapPost("/nota-contabila/sablon", (SpitalCurent s) => Results.Ok(Nota(s).PornesteDinSablon()))
            .RequireAuthorization(Politici.SpitalContabilitate);

        // Gradațiile din grila de vechime, pentru cei trecuți într-o tranșă nouă (problema care oprește închiderea): lista
        // (oricine din spital) și punerea lor, cu confirmare pe ecran (administratorul și salarizarea).
        spital.MapGet("/luna/gradatii", (SpitalCurent s) => Results.Ok(new ServiciuPersonal(s.Baza, s.Cnp).GradatiiDePus()));
        spital.MapPost("/luna/gradatii", (CerereGradatiiNoi c, SpitalCurent s) => Results.Ok(new ServiciuPersonal(s.Baza, s.Cnp).PuneGradatiileNoi(c)))
            .RequireAuthorization(Politici.SpitalScriere);

        // Închiderea lunii de lucru: ce o oprește (oricine din spital) și închiderea (administratorul și salarizarea).
        spital.MapGet("/luna/inchidere", (SpitalCurent s) => Results.Ok(new ServiciuInchidere(s.Baza).Verifica()));
        spital.MapPost("/luna/inchidere", (SpitalCurent s) => Results.Ok(new ServiciuInchidere(s.Baza).Inchide(s.Cnp)))
            .RequireAuthorization(Politici.SpitalScriere);

        // D112 a unei luni calculate: rezumatul și problemele (oricine din spital), fișierul pentru ANAF (cu CNP-urile).
        static ServiciuD112 D112(SpitalCurent s) =>
            new(s.Baza, s.Cnp, new SpitalCatalogD112(s.Spital!.Cui, s.Spital.Nume, s.Spital.Adresa));
        // Fără „rectificativa”: rectificativă dacă luna are deja o D112 descărcată; „tip” = motivul rectificativei.
        spital.MapGet("/declaratii/d112", (DateOnly? luna, bool? rectificativa, int? tip, SpitalCurent s) =>
            Results.Ok(D112(s).Rezumat(luna, rectificativa, tip)));
        spital.MapGet("/declaratii/d112/fisier", (DateOnly? luna, bool? rectificativa, int? tip, SpitalCurent s) =>
        {
            var (nume, continut) = D112(s).Fisier(luna, rectificativa, tip);
            return Results.File(continut, "application/xml", nume);
        }).RequireAuthorization(Politici.SpitalDeclaratii);

        // D100 a unei luni calculate (vărsământul pentru persoanele cu handicap): rezumatul (oricine din spital) și fișierul.
        static ServiciuD100 D100(SpitalCurent s) =>
            new(s.Baza, s.Cnp, new SpitalCatalogD112(s.Spital!.Cui, s.Spital.Nume, s.Spital.Adresa));
        spital.MapGet("/declaratii/d100", (DateOnly? luna, SpitalCurent s) => Results.Ok(D100(s).Rezumat(luna)));
        spital.MapGet("/declaratii/d100/fisier", (DateOnly? luna, SpitalCurent s) =>
        {
            var (nume, continut) = D100(s).Fisier(luna);
            return Results.File(continut, "application/xml", nume);
        }).RequireAuthorization(Politici.SpitalDeclaratii);

        // Plata pe card a unei luni calculate: pe bănci (oricine din spital); fișierele, cu IBAN-urile și CNP-urile, doar
        // pentru cei care fac și declarațiile.
        spital.MapGet("/plata-card", (DateOnly? luna, string? sursa, SpitalCurent s) =>
            Results.Ok(new ServiciuPlataCard(s.Baza, s.Cnp).Rezumat(luna, sursa)));
        spital.MapGet("/plata-card/lista", (DateOnly luna, long banca, string? sursa, SpitalCurent s) =>
        {
            var (nume, continut) = new ServiciuPlataCard(s.Baza, s.Cnp).ListaExcel(luna, banca, sursa);
            return Results.File(continut, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", nume);
        }).RequireAuthorization(Politici.SpitalDeclaratii);
        spital.MapGet("/plata-card/bcr", (DateOnly luna, long banca, DateOnly dataPlata, string? detalii, string? sursa, SpitalCurent s) =>
        {
            var (nume, continut) = new ServiciuPlataCard(s.Baza, s.Cnp)
                .FisierBcr(luna, banca, new FisierBcrDate(dataPlata, detalii ?? ""), DateTime.Now, sursa);
            return Results.File(continut, "text/csv", nume);
        }).RequireAuthorization(Politici.SpitalDeclaratii);

        // Prima lună de verificare: comparația cu sumele plătite înainte (oricine din spital, pe ecran); Excelul raportului, cu
        // datele angajaților, și sumele din Excel doar administratorul spitalului sau salarizarea (auditul, S3).
        static ServiciuComparare Comparare(SpitalCurent s) => new(s.Baza, s.Cnp);
        spital.MapGet("/luna/comparare", (DateOnly? luna, SpitalCurent s) => Results.Ok(Comparare(s).Raport(luna)));
        spital.MapGet("/luna/comparare/excel", (DateOnly? luna, SpitalCurent s) =>
        {
            var (continut, nume) = Comparare(s).RaportExcel(s.Spital!.Nume, luna);
            return Results.File(continut, ImportDinExcel.TipContinut, nume);
        }).RequireAuthorization(Politici.SpitalScriere);
        spital.MapGet("/luna/comparare/model", (SpitalCurent s) =>
        {
            var (continut, nume) = Comparare(s).ModelSumeExcel();
            return Results.File(continut, ImportDinExcel.TipContinut, nume);
        }).RequireAuthorization(Politici.SpitalScriere);
        spital.MapPost("/luna/comparare/sume", async (HttpContext ctx, SpitalCurent s) =>
        {
            await using var fisier = await ArhivaImport.ExcelDinCerereAsync(ctx);
            return Results.Ok(ArhivaImport.Ruleaza(() => Comparare(s).IncarcaSume(fisier)));
        }).RequireAuthorization(Politici.SpitalScriere);
    }
}
