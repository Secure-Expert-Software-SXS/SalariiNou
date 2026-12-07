using Salarii.Domeniu;
using Salarii.Import;

namespace Salarii.Teste.Date;

/// <summary>Banca recunoscută după nume (import) și din IBAN, coloanele listei din expresiile programului vechi.</summary>
public sealed class CoduriBanciTeste
{
    [Theory]
    [InlineData("BCR", "RNCB")]
    [InlineData("ING BANK", "INGB")]
    [InlineData("TRANSILVANIA", "BTRL")]
    [InlineData("Banca Românească", "BRMA")]
    [InlineData("CEC BANK", "CECE")]
    [InlineData("UNICREDIT BANK", "BACX")]
    [InlineData("COOPERATISTA RECORD CALARASI", "")]
    [InlineData("INGINERIA", "")]
    public void Codul_din_IBAN_dupa_numele_bancii(string nume, string cod) => Assert.Equal(cod, CoduriBanci.DupaNume(nume));

    [Fact]
    public void Codul_bancii_din_IBAN() =>
        Assert.Equal(("RNCB", ""), (CoduriBanci.DinIban("RO49RNCB0001000000000001"), CoduriBanci.DinIban("4000123412349999")));

    [Theory]
    [InlineData("NrCard", CampListaBanca.Iban)]
    [InlineData("Suma", CampListaBanca.Suma)]
    [InlineData("alltrim(str(cnp,13,0))", CampListaBanca.Cnp)]
    [InlineData("Nume", CampListaBanca.Nume)]
    [InlineData("Prenume", CampListaBanca.Prenume)]
    [InlineData("ALLTRIM(NUME) + \" \" + ALLTRIM(PRENUME)", CampListaBanca.NumeComplet)]
    [InlineData("RECNO()", CampListaBanca.NrCrt)]
    [InlineData("marca", CampListaBanca.Marca)]
    public void Coloanele_listei_din_programul_vechi(string expresie, CampListaBanca camp) =>
        Assert.Equal(camp, ImportEntitati.CampDinExpresie(expresie));

    [Fact]
    public void Constantele_vechiului_fisier_BCR_nu_devin_coloane() => Assert.Null(ImportEntitati.CampDinExpresie("\"C\""));
}
