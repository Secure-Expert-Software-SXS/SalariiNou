using System.Reflection;
using Salarii.Import;
using Salarii.Import.Dbf;
using Salarii.Import.Tabele;

namespace Salarii.Teste.Import;

/// <summary>
/// Teste pe copia pseudonimizată a datelor (DATA_DIR). Dacă datele nu sunt pe calculator
/// (de exemplu pe GitHub), testele sunt sărite, nu picate.
/// Nu scriem aici nume, CNP-uri sau sume din date: testele verifică doar structura și coerența.
/// </summary>
public class ImportDateRealeTeste
{
    private static readonly Lazy<DateLegacy?> Date = new(() =>
    {
        var dir = CaleDate.Gaseste();
        return dir is not null && Directory.Exists(dir) ? DateLegacy.Incarca(dir) : null;
    });

    private static DateLegacy DateSauSari()
    {
        var d = Date.Value;
        Livrare.SkipWhen(d is null, "Copia de date (DATA_DIR) nu e disponibilă pe acest calculator.");
        return d!;
    }

    [Fact]
    public void Luna_curenta_din_copie_este_septembrie_2026()
    {
        Assert.Equal(new DateOnly(2026, 9, 1), DateSauSari().LunaCurenta);
    }

    [Fact]
    public void Toate_tabelele_necesare_calculului_au_date()
    {
        var d = DateSauSari();
        Assert.NotEmpty(d.Fispers);
        Assert.NotEmpty(d.SalariiTarifare);
        Assert.NotEmpty(d.Spang);
        Assert.NotEmpty(d.Sporuri);
        Assert.NotEmpty(d.Sporvec);
        Assert.NotEmpty(d.OreSpeciale);
        Assert.NotEmpty(d.Concang);
        Assert.NotEmpty(d.Concmang);
        Assert.NotEmpty(d.GarziAng);
        Assert.NotEmpty(d.Retang);
        Assert.NotEmpty(d.Dedang);
        Assert.NotEmpty(d.Setari);
        Assert.NotEmpty(d.Grilaimp);
    }

    [Fact]
    public void Parametrii_lunii_sunt_un_singur_rand_cu_salariul_minim_completat()
    {
        var d = DateSauSari();
        var p = Assert.Single(d.Parlun);
        Assert.True(p.SALMIN > 0);
    }

    [Fact]
    public void Marca_identifica_unic_fiecare_fisa()
    {
        var d = DateSauSari();
        var duplicate = d.Fispers.GroupBy(f => f.MARCA).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        Assert.Empty(duplicate);
        Assert.DoesNotContain(d.Fispers, f => f.MARCA <= 0);
    }

    [Fact]
    public void Setarile_au_ID_uri_unice()
    {
        var d = DateSauSari();
        Assert.Equal(d.Setari.Count, d.Setari.Select(s => s.ID).Distinct().Count());
    }

    // Notă: SalariiTarifare are și perioade cu PANA_LA înainte de DE_LA (înregistrări vechi care nu se
    // aplică niciodată). Importul le păstrează exact; motorul de calcul trebuie să le trateze ca FoxPro.

    /// <summary>
    /// Clasele generate din legacy/schema_tabele.txt trebuie să aibă exact coloanele din fișierele reale.
    /// Dacă pică, schema s-a schimbat: rulează din nou tools/genereaza_tabele_dbf.py.
    /// </summary>
    [Theory]
    [InlineData(typeof(Fispers))]
    [InlineData(typeof(SalariiTarifare))]
    [InlineData(typeof(Spang))]
    [InlineData(typeof(Sporuri))]
    [InlineData(typeof(Sporvec))]
    [InlineData(typeof(OreSpeciale))]
    [InlineData(typeof(Concang))]
    [InlineData(typeof(Concmang))]
    [InlineData(typeof(GarziAng))]
    [InlineData(typeof(Retang))]
    [InlineData(typeof(Dedang))]
    [InlineData(typeof(Parlun))]
    [InlineData(typeof(Setari))]
    [InlineData(typeof(Grilaimp))]
    [InlineData(typeof(Inchlun))]
    [InlineData(typeof(Zile))]
    [InlineData(typeof(Concedii))]
    [InlineData(typeof(ConcediiTip))]
    [InlineData(typeof(PrimeAng))]
    [InlineData(typeof(Plafonari))]
    [InlineData(typeof(PlafonariCataloage))]
    [InlineData(typeof(SporuriConfig))]
    [InlineData(typeof(Istoric))]
    [InlineData(typeof(ConfCM))]
    [InlineData(typeof(ConcMed))]
    [InlineData(typeof(Garzi))]
    [InlineData(typeof(GarziOre))]
    [InlineData(typeof(Functii))]
    [InlineData(typeof(ParametriLunari))]
    [InlineData(typeof(HandicapGrade))]
    [InlineData(typeof(Sindicate))]
    [InlineData(typeof(Retineri))]
    [InlineData(typeof(RegLuc))]
    [InlineData(typeof(AjDeces))]
    [InlineData(typeof(BurseTip))]
    [InlineData(typeof(Prime))]
    [InlineData(typeof(Banci))]
    [InlineData(typeof(Gradatii))]
    [InlineData(typeof(Grade))]
    public void Clasele_generate_au_exact_coloanele_din_fisier(Type clasa)
    {
        var dir = CaleDate.Gaseste();
        Livrare.SkipWhen(dir is null || !Directory.Exists(dir), "Copia de date (DATA_DIR) nu e disponibilă pe acest calculator.");

        var caleRelativa = (string)clasa.GetField("CaleRelativa")!.GetValue(null)!;
        var cale = Directory.EnumerateFiles(Path.Combine(dir!, Path.GetDirectoryName(caleRelativa) ?? ""))
            .Single(f => string.Equals(Path.GetFileName(f), Path.GetFileName(caleRelativa), StringComparison.OrdinalIgnoreCase));
        var coloaneFisier = DbfTabel.Citeste(cale).Campuri.Select(c => c.Nume).ToList();
        var proprietati = clasa.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.Name != "EqualityContract")
            .Select(p => p.Name)
            .ToList();

        Assert.Equal(coloaneFisier.Order(), proprietati.Order());
    }
}
