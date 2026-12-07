using Salarii.Calcul.D112;
using Salarii.Catalog;
using Salarii.Date;
using Salarii.Domeniu;

namespace Salarii.Import;

/// <param name="Ce">Ce s-a găsit (numele tabelului din noul program, ex. „persoane”, „contracte”).</param>
public sealed record RandImportDto(string Ce, int Cate);

/// <summary>Ce ar aduce importul unei arhive, arătat înainte să se scrie ceva.</summary>
/// <param name="NumeUnitate">Numele unității din programul vechi (date_soc), ca să se vadă că arhiva e a spitalului potrivit.</param>
/// <param name="CuiUnitate">CUI-ul unității din programul vechi, fără „RO”.</param>
/// <param name="Angajati">Persoanele cu un contract neîncetat în luna curentă a programului vechi.</param>
/// <param name="Observatii">Ce s-a schimbat sau s-a lăsat deoparte la import (fără date personale).</param>
/// <param name="Opresc">Motivele pentru care importul nu se poate face (spital cu date, arhiva altei unități).</param>
public sealed record VerificareImportDto(DateOnly LunaCurenta, string NumeUnitate, string CuiUnitate, int Angajati, List<RandImportDto> Gasite,
    List<string> Observatii, List<string> Opresc);

public sealed record RezultatImportDto(StareSpitalDto Spital, VerificareImportDto Import);

/// <summary>
/// Importul din programul vechi într-un spital gol, dintr-o arhivă ZIP a dosarului programului (încărcată de super-admin)
/// sau dintr-un dosar (consola). Întâi se verifică: ce s-a găsit, ce s-a schimbat la conversie și ce oprește importul;
/// la confirmare arhiva se citește din nou și, dacă nimic nu oprește, datele se scriu în baza spitalului.
/// Arhiva nu se păstrează: nu se scrie pe disc de program și se uită după cerere.
/// </summary>
public sealed class ServiciuImportVechi(ServiciuSpitale spitale, ServiciuAdministrare administrare)
{
    public VerificareImportDto Verifica(string cod, Stream arhiva)
    {
        var spital = spitale.Gaseste(cod);
        using var sursa = ArhivaDbf.Deschide(arhiva);
        return Pregateste(spital, sursa).Verificare;
    }

    public async Task<RezultatImportDto> ImportaAsync(string cod, Stream arhiva, string utilizator)
    {
        var spital = spitale.Gaseste(cod);
        VerificareImportDto verificare;
        using (var sursa = ArhivaDbf.Deschide(arhiva))
        {
            var p = Pregateste(spital, sursa);
            verificare = p.Verificare;
            if (verificare.Opresc.Count > 0)
            {
                throw new CerereInvalidaException(string.Join(" ", verificare.Opresc));
            }
            using var db = spitale.DeschideBaza(spital, utilizator);
            Scrie(db, p.Date, p.Legacy.LunaCurenta, p.Raport, utilizator);
        }
        return new RezultatImportDto(await administrare.SpitalAsync(cod), verificare);
    }

    /// <summary>
    /// Scrie datele importate într-o bază de spital (fără jurnal pe fiecare rând: un singur rând de jurnal pentru tot
    /// importul, cu ce s-a importat). Folosit și de consolă.
    /// </summary>
    public static void Scrie(SalariiDbContext db, DateSpital date, DateOnly lunaCurenta, RaportImport raport, string utilizator)
    {
        db.AuditActiv = false;
        date.ScrieIn(db);
        db.AuditActiv = true;
        db.Jurnal.Add(new JurnalAudit
        {
            Data = DateTimeOffset.UtcNow,
            Utilizator = utilizator,
            Tabel = "*",
            Cheie = $"{lunaCurenta:yyyy-MM}",
            Operatie = "Import din programul vechi",
            ValoriNoi = System.Text.Json.JsonSerializer.Serialize(raport.Importate),
        });
        db.SaveChanges();
    }

    private sealed record Pregatire(DateLegacy Legacy, DateSpital Date, RaportImport Raport, VerificareImportDto Verificare);

    private Pregatire Pregateste(Spital spital, ISursaDbf sursa)
    {
        DateLegacy legacy;
        try
        {
            legacy = DateLegacy.Incarca(sursa);
        }
        catch (FileNotFoundException e)
        {
            throw new ArhivaInvalidaException(e.Message);
        }
        catch (Dbf.DbfException e)
        {
            throw new ArhivaInvalidaException($"Un tabel al programului vechi nu se poate citi: {e.Message}");
        }
        var date = ImportEntitati.Importa(legacy, spitale.ProtectieCnp(spital), out var raport);

        var unitate = legacy.DateSoc.FirstOrDefault();
        string numeUnitate = unitate?.NUME_SOC.Trim() ?? "", cuiUnitate = VerificareD112.CuiFaraRo(unitate?.CODFISCAL ?? "");
        var opresc = new List<string>();
        if (!spital.Activ)
        {
            opresc.Add($"Spitalul „{spital.Nume}” e dezactivat.");
        }
        using (var db = spitale.DeschideBaza(spital, "import"))
        {
            if (db.ParametriLegali.Any() || db.TipuriConcediu.Any() || db.Contracte.Any())
            {
                opresc.Add($"Spitalul „{spital.Nume}” are deja date (din șablon sau dintr-un import); importul se face doar într-un spital gol.");
            }
        }
        // Un CUI valid al altei unități înseamnă aproape sigur arhiva altui spital. Unul greșit (o greșeală de tastare în
        // programul vechi) nu poate dovedi nimic: se spune doar că verificarea nu s-a putut face.
        bool cuiValid = VerificareD112.EsteCuiValid(cuiUnitate);
        if (cuiValid && spital.Cui.Length > 0 && cuiUnitate != spital.Cui)
        {
            opresc.Add($"Arhiva e a unității „{numeUnitate}” (CUI {cuiUnitate}), nu a spitalului „{spital.Nume}” (CUI {spital.Cui}). " +
                "Verificați că ați primit arhiva potrivită.");
        }
        var observatii = new List<string>(raport.Observatii);
        if (!cuiValid)
        {
            observatii.Insert(0, cuiUnitate.Length == 0
                ? "Programul vechi nu are CUI-ul unității, deci nu s-a putut verifica dacă arhiva e a acestui spital."
                : $"CUI-ul din programul vechi („{cuiUnitate}”) nu e corect (cifra de control), deci nu s-a putut verifica dacă arhiva e a acestui spital.");
        }

        var luna = legacy.LunaCurenta;
        int angajati = date.Persoane.Count(p => p.Contracte.Any(c => c.DataIncetare is null || c.DataIncetare >= luna));
        var gasite = raport.Importate.Select(kv => new RandImportDto(kv.Key, kv.Value)).ToList();
        return new Pregatire(legacy, date, raport,
            new VerificareImportDto(luna, numeUnitate, cuiUnitate, angajati, gasite, observatii, opresc));
    }
}
