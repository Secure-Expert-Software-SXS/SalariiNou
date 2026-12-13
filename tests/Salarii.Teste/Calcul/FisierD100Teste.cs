using Salarii.Calcul.D100;

namespace Salarii.Teste.Calcul;

/// <summary>Fișierul D100 pentru vărsământul pentru persoanele cu handicap (obligația 810), verificat cu schema ANAF.</summary>
public class FisierD100Teste
{
    private static readonly DateOnly Septembrie = new(2026, 9, 1);

    private static DeclaratieD100 Declaratie(decimal suma = 30318) => new()
    {
        Luna = Septembrie,
        NumeDeclar = "Popescu",
        PrenumeDeclar = "Ana",
        FunctieDeclar = "Director financiar-contabil",
        Cui = "4316422",
        Den = "Spitalul de probă",
        Adresa = "Str. Exemplu nr. 1, Iași",
        Telefon = "0232123456",
        Obligatii = [ObligatieD100.FondHandicap(Septembrie, suma)],
    };

    [Fact]
    public void Numarul_de_evidenta_are_23_de_cifre_cu_suma_de_control()
    {
        // 10 | 810 | 01 | 0926 (luna) | 251026 (scadența) | 0 | 0 | 00 | 44 = 1+8+1+1+9+2+6+2+5+1+2+6.
        var o = ObligatieD100.FondHandicap(Septembrie, 100);

        Assert.Equal(new DateOnly(2026, 10, 25), o.Scadenta);
        Assert.Equal("10810010926251026000044", o.NrEvid);
        // Decembrie: scadența e în ianuarie, anul următor.
        Assert.Equal("10810011226250127000039", ObligatieD100.FondHandicap(new DateOnly(2026, 12, 1), 100).NrEvid);
    }

    [Fact]
    public void Exemplul_din_structura_ANAF_dupa_regula_ei()
    {
        // Exemplul din structură e 10602010611250711000035, dar suma primelor 21 de cifre e 34, nu 35. Se urmează regula
        // scrisă (și programul vechi); DUKIntegrator primește numărul calculat așa (testul de mai jos).
        Assert.Equal("10602010611250711000034", FisierD100.NumarEvidenta("602", new DateOnly(2011, 6, 1), new DateOnly(2011, 7, 25)));
    }

    [Fact]
    public void Fisierul_trece_de_schema_ANAF()
    {
        var doc = FisierD100.Scrie(Declaratie());

        Assert.Empty(FisierD100.VerificaSchema(doc));
        Assert.Empty(FisierD100.Probleme(Declaratie()));
        var r = doc.Root!;
        Assert.Equal(FisierD100.SpatiuNume, r.Name.NamespaceName);
        Assert.Equal("9", r.Attribute("luna")!.Value);
        Assert.Equal("2026", r.Attribute("an")!.Value);
        // Suma de control: datorat + deduceri + de plată + rest = 30.318 + 0 + 30.318 + 0.
        Assert.Equal("60636", r.Attribute("totalPlata_A")!.Value);
        var o = Assert.Single(r.Elements());
        Assert.Equal("810", o.Attribute("cod_oblig")!.Value);
        Assert.Equal("5503XXXXXX", o.Attribute("cod_bugetar")!.Value);
        Assert.Equal("25.10.2026", o.Attribute("scadenta")!.Value);
        Assert.Equal("30318", o.Attribute("suma_dat")!.Value);
        Assert.Equal("0", o.Attribute("suma_ded")!.Value);
        Assert.Equal("30318", o.Attribute("suma_plata")!.Value);
        Assert.Equal("0", o.Attribute("suma_rest")!.Value);
        // Câmpurile scoase din schemă (programul vechi le scria) nu apar.
        Assert.Null(o.Attribute("suma_spons"));
        Assert.Null(r.Attribute("fax"));
    }

    [Fact]
    public void Fisierul_trece_de_DUKIntegrator_programul_ANAF() =>
        Assert.Empty(DukIntegrator.Verifica("D100", FisierD100.Scrie(Declaratie())));

    [Fact]
    public void Datele_lipsa_ale_spitalului_se_spun_pe_intelesul_contabilului()
    {
        var d = Declaratie() with { Cui = "4316423", FunctieDeclar = "", Telefon = "0232 123 456 interior 12" };

        var probleme = FisierD100.Probleme(d);

        Assert.Contains(probleme, m => m.Contains("cifra de control", StringComparison.Ordinal));
        Assert.Contains(probleme, m => m.Contains("Funcția celui care semnează", StringComparison.Ordinal));
        Assert.Contains(probleme, m => m.Contains("telefon", StringComparison.Ordinal) && m.Contains("15 caractere", StringComparison.Ordinal));
        // Mesajul despre CUI apare o singură dată.
        Assert.Single(probleme, m => m.Contains("(cui)", StringComparison.Ordinal) || m.Contains("câmpul cui", StringComparison.Ordinal));
    }
}
