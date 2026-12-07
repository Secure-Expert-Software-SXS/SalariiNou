using Salarii.Calcul;
using Salarii.Calcul.D112;
using Salarii.Date;
using Salarii.Import;
using Salarii.Servicii.Contabilitate;
using Salarii.Servicii.Documente;

namespace Salarii.Teste.Golden;

/// <summary>
/// Recapitulația pe luna din copie (toți angajații activi, toate sporurile și reținerile spitalului): capitolele se adună
/// exact, iar contribuțiile spitalului împărțite pe contracte dau înapoi totalurile din D112. Ieșirea testului are doar
/// sume totale și denumiri din nomenclatoare (fără nume sau CNP-uri) și nu se salvează în git.
/// </summary>
public class RecapitulatieGoldenTeste(ITestOutputHelper iesire)
{
    private static readonly ProtectieCnp Protectie = new(ProtectieCnp.DinText(ProtectieCnp.CheieNoua()));

    [Fact]
    public void Capitolele_se_aduna_si_contributiile_spitalului_sunt_cele_din_D112()
    {
        var (legacy, _) = Golden.DateSauSari();
        var date = ImportEntitati.Importa(legacy, Protectie, out _);
        var conversie = new ConversieMotor(date, legacy.LunaCurenta, Protectie);
        var contracte = conversie.ContracteActive.ToList();
        var intrari = contracte.Select(conversie.Intrare).ToList();
        var rezultate = CalculLuna.Calculeaza(intrari, conversie.Parametri, conversie.CumulPeCnp).Rezultate.ToDictionary(r => r.Marca);
        var d112 = contracte.Zip(intrari).Where(x => rezultate.ContainsKey(x.First.Marca))
            .Select(x => conversie.ContractD112(x.First, x.Second, rezultate[x.First.Marca])).ToList();
        var angajator = CalculD112.Angajator(CalculD112.Asigurati(d112, conversie.Parametri), conversie.Parametri);
        var peMarca = SumeLuna.ImparteContributii(d112, angajator);

        decimal Datorat(string cod) => angajator.A.Where(o => o.A_codOblig == cod).Sum(o => o.A_datorat);
        Assert.Equal(Datorat("480"), peMarca.Values.Sum(x => x.Cam));
        Assert.Equal(Datorat("481"), peMarca.Values.Sum(x => x.CasConditiiDeosebite));
        Assert.Equal(Datorat("482"), peMarca.Values.Sum(x => x.CasConditiiSpeciale));
        Assert.Equal(Datorat("458"), peMarca.Values.Sum(x => x.CasPlatitDeSpital));
        Assert.Equal(Datorat("459"), peMarca.Values.Sum(x => x.CassPlatitDeSpital));

        var lista = d112.Select(c => new ContractLuna(c.Intrare.Marca, 0, "", "", "", "", "", c.Rezultat, peMarca[c.Intrare.Marca])).ToList();
        var f = conversie.Parametri.Fiscal;
        var luna = new LunaContabila(legacy.LunaCurenta, DateTimeOffset.Now,
            new ProcenteLuna(f.ProcentCas, f.ProcentCass, f.ProcentCam, f.ProcentCasAngajatorDeosebite, f.ProcentCasAngajatorSpeciale), lista,
            date.Sporuri.ToDictionary(s => s.Id, s => s.Denumire.Trim()), date.TipuriRetinere.ToDictionary(t => t.Id, t => t.Denumire.Trim()));
        var rec = Recapitulatie.Din(luna, lista, "Tot spitalul");
        foreach (var r in rec.Randuri)
        {
            iesire.WriteLine($"{r.Nr,3} {(r.Detaliu ? "    " : "")}{r.Explicatie,-70} {r.Suma:#,##0}");
        }

        // Capitolele: rândurile principale de dinaintea fiecărui total se adună la el.
        List<RandRecapitulatie> Principale(string dupa, string panaLa)
        {
            int i = dupa.Length == 0 ? 0 : rec.Randuri.FindIndex(x => x.Explicatie == dupa) + 1;
            int j = rec.Randuri.FindIndex(x => x.Explicatie == panaLa);
            return rec.Randuri.GetRange(i, j - i).Where(x => x.Nr.Length > 0).ToList();
        }
        decimal Suma(string explicatie) => rec.Randuri.Single(x => x.Explicatie == explicatie).Suma!.Value;
        decimal brut = lista.Sum(c => c.Rezultat.VenitBrut);
        Assert.Equal(brut, Suma("TOTAL VENIT BRUT"));
        Assert.Equal(Suma("TOTAL SALARII BRUTE (fără concediile medicale)"),
            Principale("", "TOTAL SALARII BRUTE (fără concediile medicale)").Sum(x => x.Suma!.Value));
        Assert.Equal(Suma("TOTAL CONTRIBUȚII, IMPOZIT ȘI REȚINERI"),
            Principale("Contribuții, impozit și rețineri", "TOTAL CONTRIBUȚII, IMPOZIT ȘI REȚINERI").Sum(x => x.Suma!.Value));
        decimal sumeAdaugate = rec.Randuri.SingleOrDefault(x => x.Explicatie.StartsWith("Sume adăugate", StringComparison.Ordinal))?.Suma ?? 0;
        Assert.Equal(lista.Sum(c => c.Rezultat.Plata.DePlata), brut - Suma("TOTAL CONTRIBUȚII, IMPOZIT ȘI REȚINERI") + sumeAdaugate);
        decimal Defalcare(string explicatie) => rec.Randuri.SingleOrDefault(x => x.Detaliu && x.Explicatie == explicatie)?.Suma ?? 0;
        Assert.Equal(Suma("TOTAL DE PLATĂ"), Defalcare("pe card") + Defalcare("în numerar"));
        Assert.Equal(Suma("TOTAL CONTRIBUȚII ALE SPITALULUI"), peMarca.Values.Sum(x => x.Total));
        // Sporurile apar pe numele lor (spitalul are sporuri pentru condiții, ture etc.).
        Assert.True(rec.Randuri.Count(x => x.Detaliu) > 5);
    }

    [Theory]
    [InlineData(100, new double[] { 1, 1, 1 }, new double[] { 34, 33, 33 })]
    // CAM-ul din testul „spital gol”: 507 × 6847 / 22543 = 153,99 → 154; 100,58 → 100; 151,68 → 152; 100,76 → 101
    // (din rotunjirea în jos rămân 3 lei, care merg la cele mai mari zecimale).
    [InlineData(507, new double[] { 6847, 4472, 6744, 4480 }, new double[] { 154, 100, 152, 101 })]
    [InlineData(10, new double[] { 0, 0 }, new double[] { 10, 0 })]
    [InlineData(0, new double[] { 5, 5 }, new double[] { 0, 0 })]
    public void Impartirea_unei_sume_pe_contracte_da_exact_totalul(double total, double[] ponderi, double[] asteptat)
    {
        var parti = SumeLuna.Imparte((decimal)total, ponderi.Select(x => (decimal)x).ToList());
        Assert.Equal(asteptat.Select(x => (decimal)x), parti);
        Assert.Equal((decimal)total, parti.Sum());
    }
}
