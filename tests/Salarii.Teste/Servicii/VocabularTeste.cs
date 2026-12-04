using Salarii.Date;
using Salarii.Domeniu;
using Salarii.Import;
using Salarii.Servicii;
using G = Salarii.Teste.Golden.Golden;

namespace Salarii.Teste.Servicii;

/// <summary>
/// Vocabularul ecranelor traduce corect codurile din programul vechi: un nomenclator importat, citit și salvat
/// înapoi neschimbat prin ecran, rămâne exact cum era (deci calculul nu se schimbă).
/// </summary>
public class VocabularTeste(ITestOutputHelper iesire)
{
    [Theory]
    [InlineData(FelSpor.Obisnuit, false, 1)]
    [InlineData(FelSpor.Obisnuit, true, 50)]
    [InlineData(FelSpor.IndemnizatieConducere, false, 4)]
    [InlineData(FelSpor.SalariuMerit, false, 6)]
    [InlineData(FelSpor.ControlFinanciarPreventiv, false, 12)]
    [InlineData(FelSpor.Doctorat, false, 83)]
    public void Un_spor_nou_primeste_tipul_folosit_de_calcul(FelSpor fel, bool platitSiInConcediu, int tip) =>
        Assert.Equal(tip, Vocabular.Tip(fel, platitSiInConcediu, null, null));

    [Fact]
    public void Un_spor_existent_isi_pastreaza_tipul_daca_nu_i_se_schimba_felul()
    {
        var covid = new HashSet<int>();
        Assert.Equal(81, Vocabular.Tip(FelSpor.Obisnuit, true, 81, Vocabular.Fel(81, "SpCond", covid)));
        Assert.Equal(44, Vocabular.Tip(FelSpor.Obisnuit, false, 44, Vocabular.Fel(44, "SpDetasare", covid)));
        Assert.Equal(83, Vocabular.Tip(FelSpor.Doctorat, true, 83, Vocabular.Fel(83, Vocabular.AbreviereDoctorat, covid)));
        // Bifa „se plătește și în concediu” schimbată: tipul trece de cealaltă parte a pragului 50.
        Assert.Equal(50, Vocabular.Tip(FelSpor.Obisnuit, true, 44, FelSpor.Obisnuit));
        Assert.Equal(1, Vocabular.Tip(FelSpor.Obisnuit, false, 85, FelSpor.Obisnuit));
        // Felul schimbat: tipul felului nou.
        Assert.Equal(4, Vocabular.Tip(FelSpor.IndemnizatieConducere, false, 81, FelSpor.Obisnuit));
    }

    [Fact]
    public void Textele_vechi_se_traduc_in_ambele_sensuri()
    {
        foreach (var mod in Enum.GetValues<ModCalculSpor>().Where(m => m != ModCalculSpor.DinProgramulVechi))
        {
            Assert.Equal(mod, Vocabular.ModSpor(Vocabular.TextModSpor(mod)));
        }
        foreach (var mod in Enum.GetValues<ModCalculRetinere>().Where(m => m != ModCalculRetinere.DinProgramulVechi))
        {
            Assert.Equal(mod, Vocabular.ModRetinere(Vocabular.TextModRetinere(mod)));
        }
        foreach (var c in Enum.GetValues<CategorieRetinere>())
        {
            Assert.Equal(c, Vocabular.CategorieRetinere(Vocabular.TextCategorieRetinere(c)));
        }
        foreach (var c in Enum.GetValues<CategorieOug63>())
        {
            Assert.Equal(c, Vocabular.CategorieOug63(Vocabular.TextCategorieOug63(c)));
        }
        Assert.Equal(ModCalculSpor.ProcentDinSalariu, Vocabular.ModSpor(" procent salar "));
        Assert.Equal(ModCalculRetinere.DinProgramulVechi, Vocabular.ModRetinere("Formula ciudata"));
    }

    /// <summary>Pe nomenclatoarele din copie: fiecare rând își recunoaște felul și și-ar păstra codul la salvare.</summary>
    [Fact]
    public void Nomenclatoarele_importate_se_pastreaza_la_salvare()
    {
        var (legacy, _) = G.DateSauSari();
        var copie = ImportEntitati.Importa(legacy, new ProtectieCnp(ProtectieCnp.DinText(ProtectieCnp.CheieNoua())), out _);
        var setari = new SetariLuna(copie.Setari, legacy.LunaCurenta);
        var covid = new[] { setari.Id(SetariSpital.TipSporCovidZile), setari.Id(SetariSpital.TipSporCovidGarzi) }
            .Where(t => t != 0).Select(t => (int)t).ToHashSet();

        foreach (var s in copie.Sporuri)
        {
            var fel = Vocabular.Fel(s.Tip, s.Abreviere, covid);
            Assert.Equal(s.Tip, Vocabular.Tip(fel, s.Tip >= Vocabular.TipPlatitSiInConcediu, s.Tip, fel));
            var mod = Vocabular.ModSpor(s.ModCalcul);
            if (mod != ModCalculSpor.DinProgramulVechi)
            {
                Assert.Equal(s.ModCalcul.Trim(), Vocabular.TextModSpor(mod), StringComparer.OrdinalIgnoreCase);
            }
        }
        foreach (var r in copie.TipuriRetinere)
        {
            var mod = Vocabular.ModRetinere(r.ModCalcul);
            if (mod != ModCalculRetinere.DinProgramulVechi)
            {
                Assert.Equal(r.ModCalcul.Trim(), Vocabular.TextModRetinere(mod), StringComparer.OrdinalIgnoreCase);
            }
        }
        foreach (var f in copie.Functii)
        {
            var text = Vocabular.TextCategorieOug63(Vocabular.CategorieOug63(f.TipAngajatOug63));
            Assert.True(text == f.TipAngajatOug63.Trim() || f.TipAngajatOug63.Trim() == "ConformFunctie" && text == "",
                $"Funcția {f.Id}: categoria OUG 63 „{f.TipAngajatOug63.Trim()}” nu e recunoscută.");
        }

        // Doar numărători (fără date): câte rânduri au moduri pe care ecranul le arată ca „din programul vechi”.
        iesire.WriteLine($"Sporuri: {copie.Sporuri.Count}, din care cu mod necunoscut: {copie.Sporuri.Count(s => Vocabular.ModSpor(s.ModCalcul) == ModCalculSpor.DinProgramulVechi)}; " +
            $"feluri: {string.Join(", ", copie.Sporuri.GroupBy(s => Vocabular.Fel(s.Tip, s.Abreviere, covid)).Select(g => $"{g.Key} {g.Count()}"))}");
        iesire.WriteLine($"Tipuri de reținere: {copie.TipuriRetinere.Count}, din care cu mod necunoscut: {copie.TipuriRetinere.Count(r => Vocabular.ModRetinere(r.ModCalcul) == ModCalculRetinere.DinProgramulVechi)}");
    }
}
