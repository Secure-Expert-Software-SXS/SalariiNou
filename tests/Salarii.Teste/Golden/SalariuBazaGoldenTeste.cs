using Salarii.Calcul;
using Salarii.Calcul.SalariuBaza;

namespace Salarii.Teste.Golden;

/// <summary>
/// Test golden: salariul de bază și sporul de vechime calculate de noul motor trebuie să fie identice cu
/// rezultatele salvate de programul vechi în fispers.dbf (septembrie 2026, copia pseudonimizată).
/// </summary>
public class SalariuBazaGoldenTeste(ITestOutputHelper iesire)
{
    [Fact]
    public void Salariu_de_baza_si_spor_de_vechime_identice_cu_programul_vechi()
    {
        var (date, conversie) = Golden.DateSauSari();
        var diferente = new List<Diferenta>();
        var dateInvalide = new List<string>();

        // Programul vechi calculează doar angajații activi (bifa „DOAR Angajatii activi”, implicit pusă);
        // fișele celorlalți păstrează valori vechi și nu sunt rezultate ale lunii.
        var activi = date.Fispers.Where(f => f.ACTIV).ToList();
        Assert.NotEmpty(activi);

        foreach (var f in activi)
        {
            RezultatSalariuBaza r;
            try
            {
                r = CalculSalariuBaza.Calculeaza(conversie.IntrareSalariuBaza(f), date.LunaCurenta,
                    conversie.Calendar, conversie.GrilaVechime);
            }
            catch (DateInvalideException ex)
            {
                dateInvalide.Add(ex.Message);
                continue;
            }

            Golden.Compara(diferente, f, "ZILELUCRAT", f.ZILELUCRAT, r.ZileLucratoareLuna);
            Golden.Compara(diferente, f, "SALTARIFAR", f.SALTARIFAR, r.SalariuTarifarFisa);
            Golden.Compara(diferente, f, "ORELUCRATE", f.ORELUCRATE, r.ZileLucrate);
            Golden.Compara(diferente, f, "INDCOND", f.INDCOND, r.IndemnizatieConducere);
            Golden.Compara(diferente, f, "SALMERIT", f.SALMERIT, r.SalariuMerit);
            Golden.Compara(diferente, f, "SALBAZARLZ", f.SALBAZARLZ, r.SalariuBazaRealizabil);
            Golden.Compara(diferente, f, "SALBAZA", f.SALBAZA, r.SalariuBaza);
            Golden.Compara(diferente, f, "SPVPROC", f.SPVPROC, r.ProcentVechime);
            Golden.Compara(diferente, f, "SPORVEC", f.SPORVEC, r.SporVechime);
        }

        var raport = Golden.Raport(diferente, activi.Count);
        iesire.WriteLine(raport);
        foreach (var m in dateInvalide)
        {
            iesire.WriteLine("Date invalide: " + m);
        }

        Assert.True(diferente.Count == 0 && dateInvalide.Count == 0,
            raport + (dateInvalide.Count > 0 ? $"\n{dateInvalide.Count} angajați cu date invalide:\n  " + string.Join("\n  ", dateInvalide) : ""));
    }
}
