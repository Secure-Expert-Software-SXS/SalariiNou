using Salarii.Catalog;
using Salarii.Domeniu;
using Salarii.Servicii.ImportExcel;

namespace Salarii.Import;

/// <summary>Ce a găsit verificarea fișierului Excel și ce trebuie corectat în el.</summary>
/// <param name="Luna">Prima lună de lucru în program.</param>
/// <param name="Probleme">Greșelile din fișier (cel mult <see cref="ServiciuImportExcel.ProblemeAfisate"/>), pe foaie, rând și coloană.</param>
/// <param name="TotalProbleme">Câte greșeli sunt în total.</param>
/// <param name="Opresc">Ce oprește importul în afara fișierului (spital neconfigurat, cu angajați, dezactivat).</param>
public sealed record VerificareImportExcelDto(DateOnly Luna, int Angajati, List<RandImportDto> Gasite, List<ProblemaImportExcel> Probleme,
    int TotalProbleme, List<string> Observatii, List<string> Opresc);

public sealed record RezultatImportExcelDto(StareSpitalDto Spital, VerificareImportExcelDto Import);

/// <summary>
/// Importul angajaților unui spital nou dintr-un fișier Excel (pentru spitalele care nu vin din programul vechi): modelul
/// descărcabil, cu listele spitalului, verificarea fișierului completat și importul. Spitalul trebuie să fie configurat
/// din șablonul național și să nu aibă angajați. Fișierul nu se păstrează.
/// </summary>
public sealed class ServiciuImportExcel(ServiciuSpitale spitale, ServiciuAdministrare administrare)
{
    public const int ProblemeAfisate = 300;

    public (byte[] Continut, string Nume) Model(string cod, string utilizator)
    {
        var spital = spitale.Gaseste(cod);
        using var db = spitale.DeschideBaza(spital, utilizator);
        return (ImportDinExcel.Model(db), $"Model_import_angajati_{spital.Cod}.xlsx");
    }

    public VerificareImportExcelDto Verifica(string cod, Stream fisier, DateOnly luna, string utilizator) =>
        Ruleaza(spitale.Gaseste(cod), fisier, luna, scrie: false, utilizator);

    public async Task<RezultatImportExcelDto> ImportaAsync(string cod, Stream fisier, DateOnly luna, string utilizator)
    {
        var spital = spitale.Gaseste(cod);
        var v = Ruleaza(spital, fisier, luna, scrie: true, utilizator);
        if (v.Opresc.Count > 0)
        {
            throw new CerereInvalidaException(string.Join(" ", v.Opresc));
        }
        if (v.TotalProbleme > 0)
        {
            throw new CerereInvalidaException($"Fișierul are {v.TotalProbleme} {(v.TotalProbleme == 1 ? "greșeală" : "greșeli")}; " +
                "verificați-l, corectați-l și încercați din nou. Nu s-a importat nimic.");
        }
        return new RezultatImportExcelDto(await administrare.SpitalAsync(cod), v);
    }

    private VerificareImportExcelDto Ruleaza(Spital spital, Stream fisier, DateOnly luna, bool scrie, string utilizator)
    {
        using var db = spitale.DeschideBaza(spital, utilizator);
        var opresc = new List<string>();
        if (!spital.Activ)
        {
            opresc.Add($"Spitalul „{spital.Nume}” e dezactivat.");
        }
        if (!db.ParametriLegali.Any())
        {
            opresc.Add($"Spitalul „{spital.Nume}” nu e configurat: configurați-l întâi din șablonul național (butonul din fișa lui).");
        }
        if (db.Contracte.Any())
        {
            opresc.Add($"Spitalul „{spital.Nume}” are deja angajați; importul din Excel se face doar într-un spital fără angajați.");
        }
        if (opresc.Count > 0)
        {
            return new VerificareImportExcelDto(luna, 0, [], [], 0, [], opresc);
        }
        var r = new ImportDinExcel(db, spitale.ProtectieCnp(spital)).Ruleaza(fisier, luna, scrie, utilizator);
        return new VerificareImportExcelDto(r.Luna, r.Angajati, r.Gasite.Select(g => new RandImportDto(g.Ce, g.Cate)).ToList(),
            r.Probleme.Take(ProblemeAfisate).ToList(), r.Probleme.Count, r.Observatii, []);
    }
}
