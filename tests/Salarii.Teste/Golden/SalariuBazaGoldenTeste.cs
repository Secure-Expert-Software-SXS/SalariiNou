namespace Salarii.Teste.Golden;

/// <summary>
/// Teste golden: rezultatele noului motor trebuie să fie identice cu cele salvate de programul vechi în
/// fispers.dbf (septembrie 2026, copia pseudonimizată), pentru toți angajații activi.
/// </summary>
public class SalariuBazaGoldenTeste(ITestOutputHelper iesire)
{
    [Fact]
    public void Salariu_de_baza_si_spor_de_vechime_identice_cu_programul_vechi() =>
        Golden.VerificaIdentic(iesire, (d, f, r) =>
        {
            Golden.Compara(d, f, "ZILELUCRAT", f.ZILELUCRAT, r.ZileLucratoareLuna);
            Golden.Compara(d, f, "SALTARIFAR", f.SALTARIFAR, r.SalariuTarifarFisa);
            Golden.Compara(d, f, "ORELUCRATE", f.ORELUCRATE, r.ZileLucrate);
            Golden.Compara(d, f, "INDCOND", f.INDCOND, r.IndemnizatieConducere);
            Golden.Compara(d, f, "SALMERIT", f.SALMERIT, r.SalariuMerit);
            Golden.Compara(d, f, "SALBAZARLZ", f.SALBAZARLZ, r.SalariuBazaRealizabil);
            Golden.Compara(d, f, "SALBAZA", f.SALBAZA, r.SalariuBaza);
            Golden.Compara(d, f, "SPVPROC", f.SPVPROC, r.ProcentVechime);
            Golden.Compara(d, f, "SPORVEC", f.SPORVEC, r.SporVechime);
        });

    [Fact]
    public void Zile_de_concediu_si_absente_identice_cu_programul_vechi() =>
        Golden.VerificaIdentic(iesire, (d, f, r) =>
        {
            Golden.Compara(d, f, "ORECO", f.ORECO, r.ZileConcediuOdihna);
            Golden.Compara(d, f, "ORE_CE", f.ORE_CE, r.ZileEvenimente);
            Golden.Compara(d, f, "ORE_COZLCS", f.ORE_COZLCS, r.ZileLibereCopii);
            Golden.Compara(d, f, "ORE_CMFP", f.ORE_CMFP, r.ZileFaraPlata);
            // ORECM nu se compară aici: procedura ConcediiMedicale (FoxPro ~776) îl rescrie cu zilele plătite
            // (OreCMSoc + OreCmAsig + ZileCmAcc). Zilele de CM folosite la zilele lucrate sunt verificate prin ORELUCRATE.
            Golden.Compara(d, f, "OREABS", f.OREABS, r.Absente);
        });

    [Fact]
    public void Sporuri_si_ore_identice_cu_programul_vechi() =>
        Golden.VerificaIdentic(iesire, (d, f, r) =>
        {
            Golden.Compara(d, f, "SPOR2", f.SPOR2, r.Spor2);
            Golden.Compara(d, f, "ALTESP", f.ALTESP, r.Spor2);
            Golden.Compara(d, f, "SPORCFP", f.SPORCFP, r.SporCFP);
            Golden.Compara(d, f, "SP_15_VAL", f.SP_15_VAL, r.SporSuplimentar);
            Golden.Compara(d, f, "ORENOAPTE", f.ORENOAPTE, r.OreNoapte);
            Golden.Compara(d, f, "SUMANOAPTE", f.SUMANOAPTE, r.SumaNoapte);
            Golden.Compara(d, f, "ORE150", f.ORE150, r.Ore150);
            Golden.Compara(d, f, "ORE200", f.ORE200, r.Ore200);
            Golden.Compara(d, f, "ORE300", f.ORE300, r.Ore300);
            Golden.Compara(d, f, "VALORE150", f.VALORE150, r.ValoareOre150);
            Golden.Compara(d, f, "VALORE200", f.VALORE200, r.ValoareOre200);
            Golden.Compara(d, f, "VALORE300", f.VALORE300, r.ValoareOre300);
            Golden.Compara(d, f, "ORES100", f.ORES100, r.OreSuplimentare);
            Golden.Compara(d, f, "SUMORESUP", f.SUMORESUP, r.SumaOreSuplimentare);
            Golden.Compara(d, f, "OREDUBLE", f.OREDUBLE, r.OreDuble);
            Golden.Compara(d, f, "VALDUBLE", f.VALDUBLE, r.ValoareOreDuble);
            Golden.Compara(d, f, "ZILEREPAOS", f.ZILEREPAOS, r.ZileRepaos);
        });

    [Fact]
    public void Concedii_platite_din_salariu_si_prime_identice_cu_programul_vechi()
    {
        var calcul = Golden.CalculeazaLunaSauSari();
        iesire.WriteLine($"Concediu de odihnă plătit cu media din istoric: {calcul.Rezultate.Count(x => x.Rezultat.IndemnizatieCODinIstoric)} angajați.");
        Golden.VerificaIdentic(iesire, (d, f, r) =>
        {
            Golden.Compara(d, f, "INDCO", f.INDCO, r.IndemnizatieCO);
            Golden.Compara(d, f, "VAL_CE", f.VAL_CE, r.ValoareEvenimente);
            Golden.Compara(d, f, "VAL_COZLCS", f.VAL_COZLCS, r.ValoareZileLibereCopii);
            Golden.Compara(d, f, "PRIME", f.PRIME, r.Prime);
            Golden.Compara(d, f, "PREMII", f.PREMII, r.Premii);
            Golden.Compara(d, f, "DIFERENTE", f.DIFERENTE, r.Diferente);
        });
    }
}
