namespace Salarii.Teste.Golden;

/// <summary>
/// Teste golden pentru concediile medicale, gărzi, OUG 63/2023, norma de hrană și venitul brut
/// (septembrie 2026, copia pseudonimizată, toți angajații activi).
/// </summary>
public class VenitBrutGoldenTeste(ITestOutputHelper iesire)
{
    [Fact]
    public void Concedii_medicale_identice_cu_programul_vechi() =>
        Golden.VerificaIdentic(iesire, (d, f, r) =>
        {
            Golden.Compara(d, f, "ORECM", f.ORECM, r.ZileCMPlatite);
            Golden.Compara(d, f, "ORECMSOC", f.ORECMSOC, r.ZileCMUnitate);
            Golden.Compara(d, f, "ORECMASIG", f.ORECMASIG, r.ZileCMAsigurari);
            Golden.Compara(d, f, "ZILECMACC", f.ZILECMACC, r.ZileCMAccident);
            Golden.Compara(d, f, "CMSOC", f.CMSOC, r.CMUnitate);
            Golden.Compara(d, f, "CMASIG", f.CMASIG, r.CMAsigurari);
            Golden.Compara(d, f, "CMACC", f.CMACC, r.CMAccident);
            Golden.Compara(d, f, "ZICM_COD10", f.ZICM_COD10, r.ZileCMCod10);
        });

    /// <summary>Rezultatul pe fiecare certificat, scris de programul vechi înapoi în CONCMANG.</summary>
    [Fact]
    public void Concedii_medicale_pe_certificat_identice_cu_programul_vechi()
    {
        var (date, _) = Golden.DateSauSari();
        string luna = $"{date.LunaCurenta:yyyyMM}";
        var vechi = date.Concmang.Where(c => c.LUNA.Trim() == luna).ToLookup(c => (c.MARCA, c.ID_CMA));
        var calcul = Golden.CalculeazaLunaSauSari();
        iesire.WriteLine($"Certificate medicale plătite în lună: {calcul.Rezultate.Sum(x => x.Rezultat.ConcediiMedicale.Count)}.");
        Golden.VerificaIdentic(iesire, (d, f, r) =>
        {
            foreach (var cm in r.ConcediiMedicale)
            {
                var c = vechi[(f.MARCA, (int)cm.IdCertificat)].Single();
                string id = $"[certificat {cm.IdCertificat}]";
                Golden.Compara(d, f, "DATAS_SUME " + id, c.DATAS_SUME?.DayNumber ?? 0, cm.DataStartSume.DayNumber);
                Golden.Compara(d, f, "ZILE_LC " + id, c.ZILE_LC, cm.ZileLc);
                Golden.Compara(d, f, "VAL_LC " + id, c.VAL_LC, cm.ValoareAsigurari);
                Golden.Compara(d, f, "ZILE_IND_A " + id, c.ZILE_IND_A, cm.ZileIndemnizatieAngajator);
                Golden.Compara(d, f, "SUMA_IND_A " + id, c.SUMA_IND_A, cm.SumaIndemnizatieAngajator);
                Golden.Compara(d, f, "ZILE_IND_B " + id, c.ZILE_IND_B, cm.ZileIndemnizatieBuget);
                Golden.Compara(d, f, "SUMA_IND_B " + id, c.SUMA_IND_B, cm.SumaIndemnizatieBuget);
                Golden.Compara(d, f, "ZILE_IND_F " + id, c.ZILE_IND_F, cm.ZileIndemnizatieFaambp);
                Golden.Compara(d, f, "SUMA_IND_F " + id, c.SUMA_IND_F, cm.SumaIndemnizatieFaambp);
            }
        });
    }

    [Fact]
    public void Garzi_si_OUG_63_identice_cu_programul_vechi() =>
        Golden.VerificaIdentic(iesire, (d, f, r) =>
        {
            Golden.Compara(d, f, "GARZI", f.GARZI, r.Garzi);
            Golden.Compara(d, f, "INDGD_O63", f.INDGD_O63, r.Oug63Garzi);
            Golden.Compara(d, f, "INDAS_O63", f.INDAS_O63, r.Oug63Asistenti);
            Golden.Compara(d, f, "INDZL_O63", f.INDZL_O63, r.Oug63ZileRepaus);
        });

    /// <summary>
    /// Norma de hrană se anulează (și se scade din venitul brut și din baza CAM) dacă salariul net depășește plafonul
    /// din setarea 149; asta se întâmplă la pasul contribuțiilor, deci testul verifică rezultatul final.
    /// </summary>
    [Fact]
    public void Norma_de_hrana_si_venitul_brut_identice_cu_programul_vechi()
    {
        var calcul = Golden.CalculeazaLunaSauSari();
        iesire.WriteLine($"Normă de hrană anulată (salariu net peste plafon): {calcul.Rezultate.Count(x => x.Rezultat.Contributii.NormaHranaAnulata)} angajați.");
        Golden.VerificaIdentic(iesire, (d, f, r) =>
        {
            Golden.Compara(d, f, "NORMAHRANA", f.NORMAHRANA, r.NormaHrana);
            Golden.Compara(d, f, "OREPEN", f.OREPEN, r.OrePenalizare);
            Golden.Compara(d, f, "SUMAPEN", f.SUMAPEN, r.SumaPenalizare);
            Golden.Compara(d, f, "VENITBRUT1", f.VENITBRUT1, r.VenitBrut1);
            Golden.Compara(d, f, "VENITBRUT", f.VENITBRUT, r.VenitBrut);
            Golden.Compara(d, f, "BAZACAM", f.BAZACAM, r.BazaCam);
        });
    }

    /// <summary>Câte cazuri nenule are copia de date: testele de mai sus au sens doar dacă există cazuri reale.</summary>
    [Fact]
    public void Datele_contin_cazuri_pentru_fiecare_suma()
    {
        var r = Golden.CalculeazaLunaSauSari().Rezultate.Select(x => x.Rezultat).ToList();
        var cazuri = new (string Ce, int Cati)[]
        {
            ("concediu medical plătit de unitate", r.Count(x => x.CMUnitate != 0)),
            ("concediu medical plătit din asigurări", r.Count(x => x.CMAsigurari != 0)),
            ("gărzi", r.Count(x => x.Garzi != 0)),
            ("OUG 63 – gărzi", r.Count(x => x.Oug63Garzi != 0)),
            ("OUG 63 – asistenți", r.Count(x => x.Oug63Asistenti != 0)),
            ("OUG 63 – zile de repaus", r.Count(x => x.Oug63ZileRepaus != 0)),
            ("normă de hrană", r.Count(x => x.NormaHrana != 0)),
            ("penalizări", r.Count(x => x.SumaPenalizare != 0)),
            ("concediu medical cod 10", r.Count(x => x.ZileCMCod10 != 0)),
            ("gărzi după o schimbare de salariu în lună (dublate de programul vechi)",
                r.Count(x => x.SubPerioade.Skip(1).Any(p => p.Garzi != 0))),
        };
        foreach (var (ce, cati) in cazuri)
        {
            iesire.WriteLine($"{ce}: {cati} angajați");
        }
        Assert.All(cazuri.Take(7), c => Assert.True(c.Cati > 0, $"Nu există niciun caz de „{c.Ce}” în date."));
    }
}
