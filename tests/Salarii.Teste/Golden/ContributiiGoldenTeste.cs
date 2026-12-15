namespace Salarii.Teste.Golden;

/// <summary>
/// Teste golden pentru contribuții (șomaj, CAS, CASS), venitul net, deducerea personală, sindicat și impozit
/// (septembrie 2026, copia pseudonimizată, toți angajații activi).
/// </summary>
public class ContributiiGoldenTeste(ITestOutputHelper iesire)
{
    /// <summary>
    /// Diferență explicată: din 2023, cât timp există suma netaxabilă la salariul minim, salariul minim folosit ca bază
    /// minimă de CAS/CASS scade cu acea sumă pentru toți (OUG 156/2024 art. LXVI alin. 5; în 2026, 200 de lei din
    /// iulie). Programul vechi nu o scădea, așa că punea spitalul să plătească o diferență mai mică decât suma; acum
    /// diferența nu mai există.
    /// </summary>
    [Fact]
    public void Somaj_CAS_si_CASS_identice_cu_programul_vechi()
    {
        var (_, conversie) = Golden.DateSauSari();
        var p = conversie.Parametri;
        decimal suma = p.Fiscal.DeduceriSalariuMinim.FirstOrDefault(x => p.Luna >= x.DeLa && p.Luna <= x.PanaLa)?.Suma ?? 0;
        string[] campuriBazaMinima = ["BAZACASUN", "CASUNIT", "CASSSBSMIN", "BAZACASSUN", "CASSUNIT", "CASSBSMIN"];
        var explicate = new List<Diferenta>();
        Golden.VerificaIdentic(iesire, (toate, f, r) =>
        {
            var c = r.Contributii;
            bool bazaMinimaRedusa = f.BAZACASUN is > 0 && f.BAZACASUN <= suma && c.BazaCasUnitate == 0
                && f.BAZACASSUN <= suma && c.BazaCassUnitate == 0;
            var d = new List<Diferenta>();
            Golden.Compara(d, f, "BAZASOM", f.BAZASOM, c.BazaSomaj);
            Golden.Compara(d, f, "SUMA1", f.SUMA1, c.Somaj);
            Golden.Compara(d, f, "SOMAJNH", f.SOMAJNH, c.SomajNormaHrana);
            Golden.Compara(d, f, "BAZACAS", f.BAZACAS, c.BazaCas);
            Golden.Compara(d, f, "BAZACASNP", f.BAZACASNP, c.BazaCas);
            Golden.Compara(d, f, "BAZACASCM", f.BAZACASCM, c.BazaCasCm);
            Golden.Compara(d, f, "BAZACASCMN", f.BAZACASCMN, c.BazaCasCmInitiala);
            Golden.Compara(d, f, "SUMA5", f.SUMA5, c.Cas);
            Golden.Compara(d, f, "CASANG_SAL", f.CASANG_SAL, c.CasSalariu);
            Golden.Compara(d, f, "CASANG_CM", f.CASANG_CM, c.CasCm);
            Golden.Compara(d, f, "CASANGCMNP", f.CASANGCMNP, c.CasCmInitial);
            Golden.Compara(d, f, "BAZACASUN", f.BAZACASUN, c.BazaCasUnitate);
            Golden.Compara(d, f, "CASUNIT", f.CASUNIT, c.CasUnitate);
            Golden.Compara(d, f, "CASSSBSMIN", f.CASSSBSMIN, c.CasSubSalariuMinim);
            Golden.Compara(d, f, "CASNH", f.CASNH, c.CasNormaHrana);
            Golden.Compara(d, f, "BAZACASSNP", f.BAZACASSNP, c.BazaCassFaraPlafon);
            Golden.Compara(d, f, "BAZACASS", f.BAZACASS, c.BazaCass);
            Golden.Compara(d, f, "SUMA7", f.SUMA7, c.Cass);
            Golden.Compara(d, f, "BAZACASSUN", f.BAZACASSUN, c.BazaCassUnitate);
            Golden.Compara(d, f, "CASSUNIT", f.CASSUNIT, c.CassUnitate);
            Golden.Compara(d, f, "CASSBSMIN", f.CASSBSMIN, c.CassSubSalariuMinim);
            Golden.Compara(d, f, "CASSNH", f.CASSNH, c.CassNormaHrana);
            foreach (var x in d)
            {
                (bazaMinimaRedusa && campuriBazaMinima.Contains(x.Camp) ? explicate : toate).Add(x);
            }
        });
        iesire.WriteLine($"Diferențe explicate (baza minimă scade cu suma netaxabilă de {suma} lei): {explicate.Count}");
        iesire.WriteLine(Golden.Raport(explicate, 0));
    }

    [Fact]
    public void Venit_net_deducere_si_impozit_identice_cu_programul_vechi()
    {
        var (_, conversie) = Golden.DateSauSari();
        var explicate = new List<Diferenta>();
        Golden.VerificaIdentic(iesire, (d, f, r) =>
        {
            var c = r.Contributii;
            Golden.Compara(d, f, "VENITNET", f.VENITNET, c.VenitNet);
            Golden.Compara(d, f, "DEDPERS", f.DEDPERS, c.DeducerePersonala);
            if (f.R_SINDIC != c.Sindicat && Golden.SindicatVechiDinIstoric(conversie, f, r) == f.R_SINDIC)
            {
                explicate.Add(new Diferenta(f.MARCA, "R_SINDIC", f.R_SINDIC, c.Sindicat));
            }
            else
            {
                Golden.Compara(d, f, "R_SINDIC", f.R_SINDIC, c.Sindicat);
            }
            Golden.Compara(d, f, "BAZAIMP", f.BAZAIMP, c.BazaImpozit);
            Golden.Compara(d, f, "IMPOZIT", f.IMPOZIT, c.Impozit);
            Golden.Compara(d, f, "SALNETREAL", f.SALNETREAL, c.SalariuNetReal);
            Golden.Compara(d, f, "NRBONURI", f.NRBONURI, c.NrBonuri);
            Golden.Compara(d, f, "VALBONURI", f.VALBONURI, c.ValoareBonuri);
            Golden.Compara(d, f, "IMPBONURI", f.IMPBONURI, c.ImpozitBonuri);
            Golden.Compara(d, f, "IMPNORMAHR", f.IMPNORMAHR, c.ImpozitNormaHrana);
            Golden.Compara(d, f, "IMPNHTOT", f.IMPNHTOT, c.ImpozitNormaHranaTotal);
        });
        iesire.WriteLine($"Diferențe explicate (sindicat calculat de programul vechi din salariul de acum 3 luni): {explicate.Count}");
        foreach (var x in explicate)
        {
            iesire.WriteLine($"  marca {x.Marca}: vechi {x.Vechi}, nou {x.Nou}");
        }
    }
}
