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
        var (luna, d112, angajator, peMarca, _, _) = LunaDinCopie();
        var lista = luna.Contracte;

        decimal Datorat(string cod) => angajator.A.Where(o => o.A_codOblig == cod).Sum(o => o.A_datorat);
        Assert.Equal(Datorat("480"), peMarca.Values.Sum(x => x.Cam));
        Assert.Equal(Datorat("481"), peMarca.Values.Sum(x => x.CasConditiiDeosebite));
        Assert.Equal(Datorat("482"), peMarca.Values.Sum(x => x.CasConditiiSpeciale));
        Assert.Equal(Datorat("458"), peMarca.Values.Sum(x => x.CasPlatitDeSpital));
        Assert.Equal(Datorat("459"), peMarca.Values.Sum(x => x.CassPlatitDeSpital));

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

    /// <summary>
    /// Nota contabilă din șablonul național, pe luna din copie: fiecare sumă a lunii e într-un singur rând, iar soldul
    /// conturilor 421 și 423 (ce se datorează salariaților) e exact totalul de plată al lunii.
    /// </summary>
    [Fact]
    public void Nota_contabila_din_sablon_inregistreaza_fiecare_suma_o_data()
    {
        var (luna, _, _, _, _, _) = LunaDinCopie();
        var nota = NotaContabila.Din(luna, SablonNational.Incarca().NotaContabila, luna.Contracte, "Tot spitalul");
        foreach (var l in nota.Total.Linii)
        {
            iesire.WriteLine($"{l.Nr,3} {l.Explicatie,-70} {l.ContDebit,-13} {l.ContCredit,-13} {l.ArticolBugetar,-9} {l.Suma:#,##0}");
        }
        foreach (var p in nota.Probleme)
        {
            iesire.WriteLine(p);
        }
        Assert.Empty(nota.Probleme);

        static bool Datorat(string cont) => cont.StartsWith("421", StringComparison.Ordinal) || cont.StartsWith("423", StringComparison.Ordinal);
        decimal SoldDatorat(NotaParte parte) =>
            parte.Linii.Where(l => Datorat(l.ContCredit)).Sum(l => l.Suma) - parte.Linii.Where(l => Datorat(l.ContDebit)).Sum(l => l.Suma);
        Assert.Equal(luna.Contracte.Sum(c => c.Rezultat.Plata.DePlata), SoldDatorat(nota.Total));
        // Locurile de muncă adunate dau nota spitalului, rând cu rând.
        Assert.Equal(nota.Total.Total, nota.PeLocuri.Sum(x => x.Total));
    }

    /// <summary>
    /// Rândurile notei aduse din programul vechi: sumele se traduc toate (fiecare sumă a lunii într-un singur rând), iar
    /// CAS-ul și CASS-ul, inversate în setările vechi, ajung pe conturile lor.
    /// </summary>
    [Fact]
    public void Nota_contabila_importata_din_programul_vechi_inregistreaza_fiecare_suma_o_data()
    {
        var (luna, _, _, _, date, raport) = LunaDinCopie();
        foreach (var o in raport.Observatii.Where(o => o.StartsWith("Nota contabilă", StringComparison.Ordinal)))
        {
            iesire.WriteLine(o);
        }
        var randuri = date.RanduriNotaContabila;
        Assert.NotEmpty(randuri);
        Assert.All(randuri.SelectMany(r => r.Sume), c => Assert.True(SumeNota.Exista(c, luna.Sporuri, luna.Retineri), c));
        Assert.Equal("431.02.00", Assert.Single(randuri, r => r.Sume.Contains("Cas")).ContCredit);
        Assert.Equal("431.04.00", Assert.Single(randuri, r => r.Sume.Contains("Cass")).ContCredit);

        var nota = NotaContabila.Din(luna, randuri, luna.Contracte, "Tot spitalul");
        foreach (var l in nota.Total.Linii)
        {
            iesire.WriteLine($"{l.Nr,3} {l.Explicatie,-60} {l.ContDebit,-13} {l.ContCredit,-13} {l.ArticolBugetar,-9} {l.Suma:#,##0}");
        }
        foreach (var p in nota.Probleme)
        {
            iesire.WriteLine(p);
        }
        Assert.Empty(nota.Probleme);
    }

    /// <summary>
    /// Centralizatoarele reținerilor și sporurilor pe luna din copie: totalul fiecăruia e exact cel din statul de plată
    /// (reținerile) și din recapitulație (salariile de merit și de conducere, sporul de vechime și sporurile), iar forma
    /// centralizată are aceleași totaluri pe feluri ca cea detaliată. Ieșirea are doar feluri și sume totale.
    /// </summary>
    [Fact]
    public void Centralizatoarele_retinerilor_si_sporurilor_dau_totalurile_lunii()
    {
        var (luna, _, _, _, _, _) = LunaDinCopie();
        var lista = luna.Contracte;
        static decimal Suma(RandLista r) => (decimal)r.Valori[^1]!;
        foreach (var (lunga, scurta, total) in new[]
                 {
                     (ListeLunare.CentralizatorRetineri(luna, lista, "Tot spitalul", false), ListeLunare.CentralizatorRetineri(luna, lista, "Tot spitalul", true),
                         lista.Sum(c => c.Rezultat.Plata.TotalRetineri)),
                     (ListeLunare.CentralizatorSporuri(luna, lista, "Tot spitalul", false), ListeLunare.CentralizatorSporuri(luna, lista, "Tot spitalul", true),
                         lista.Sum(c => c.Rezultat.SporVechime + c.Rezultat.Spor2 + c.Rezultat.SporCFP + c.Rezultat.SporSuplimentar
                             + Prorata(c.Rezultat.IndemnizatieConducere, c.Rezultat) + Prorata(c.Rezultat.SalariuMerit, c.Rezultat))),
                 })
        {
            foreach (var r in Assert.Single(scurta.Grupe).Randuri)
            {
                iesire.WriteLine($"{r.Valori[0],-60} {r.Valori[1],5} {r.Valori[2]:#,##0}");
            }
            Assert.Equal(total, Suma(lunga.TotalGeneral!));
            Assert.Equal(total, Suma(scurta.TotalGeneral!));
            Assert.Equal(lunga.Grupe.Select(g => (g.Titlu, Suma(g.Total!))), scurta.Grupe[0].Randuri.Select(r => ((string)r.Valori[0]!, Suma(r))));
            Assert.All(lunga.Grupe, g => Assert.Equal(Suma(g.Total!), g.Randuri.Sum(Suma)));
            Assert.True(scurta.Grupe[0].Randuri.Count > 3);
        }

        static decimal Prorata(decimal suma, RezultatCalcul r) =>
            r.ZileLucratoareLuna == 0 ? 0 : Rotunjire.LaLeu(suma / r.ZileLucratoareLuna * r.ZileLucrate);
    }

    /// <summary>
    /// Listele concediilor, gărzilor și primelor pe luna din copie: totalurile sunt cele din statul de plată, iar forma
    /// centralizată are aceleași totaluri ca cea detaliată.
    /// </summary>
    [Fact]
    public void Listele_concediilor_garzilor_si_primelor_dau_totalurile_lunii()
    {
        var (luna, _, _, _, _, _) = LunaDinCopie();
        var lista = luna.Contracte;
        var concedii = ListeLunare.ListaConcedii(luna, lista, "Tot spitalul", false, _ => []);
        var concediiScurt = ListeLunare.ListaConcedii(luna, lista, "Tot spitalul", true, _ => []);
        decimal co = lista.Sum(c => c.Rezultat.IndemnizatieCO);
        Assert.True(co > 0);
        Assert.Equal(co, (decimal)concedii.TotalGeneral!.Valori[4]!);
        Assert.Equal(co, (decimal)concediiScurt.TotalGeneral!.Valori[3]!);
        Assert.Equal((decimal)lista.Sum(c => c.Rezultat.ZileConcediuOdihna), (decimal)concedii.TotalGeneral.Valori[3]!);

        var garzi = ListeLunare.ListaGarzi(luna, lista, "Tot spitalul", false);
        var garziScurt = ListeLunare.ListaGarzi(luna, lista, "Tot spitalul", true);
        decimal totalGarzi = lista.Sum(c => c.Rezultat.Garzi);
        Assert.True(totalGarzi > 0);
        Assert.Equal(totalGarzi, (decimal)garzi.TotalGeneral!.Valori[^1]!);
        Assert.Equal(totalGarzi, (decimal)garziScurt.TotalGeneral!.Valori[^1]!);
        Assert.All(garzi.Grupe, g => Assert.Equal((decimal)g.Total!.Valori[^1]!, g.Randuri.Sum(r => (decimal)r.Valori[^1]!)));

        var prime = ListeLunare.ListaPrime(luna, lista, "Tot spitalul", true, _ => []);
        Assert.Equal(lista.Sum(c => c.Rezultat.Prime + c.Rezultat.Premii), (decimal)prime.TotalGeneral!.Valori[^1]!);
    }

    /// <summary>
    /// Lista concediilor medicale pe luna din copie: totalurile sunt indemnizațiile din statul de plată (partea spitalului,
    /// cea din FNUASS și din FAAMBP), iar forma pe coduri de indemnizație are aceleași totaluri.
    /// </summary>
    [Fact]
    public void Lista_concediilor_medicale_da_indemnizatiile_lunii()
    {
        var (luna, _, _, _, _, _) = LunaDinCopie();
        var lista = luna.Contracte;
        var lunga = ListeLunare.ListaConcediiMedicale(luna, lista, "Tot spitalul", false, (_, _) => null);
        var scurta = ListeLunare.ListaConcediiMedicale(luna, lista, "Tot spitalul", true, (_, _) => null);
        foreach (var r in scurta.Grupe[0].Randuri)
        {
            iesire.WriteLine(string.Join("  ", r.Valori));
        }
        decimal Ultima(RandLista r) => (decimal)r.Valori[^1]!;
        decimal total = lista.Sum(c => c.Rezultat.CMUnitate + c.Rezultat.CMAsigurari + c.Rezultat.CMAccident);
        Assert.True(total > 0);
        Assert.Equal(total, Ultima(lunga.TotalGeneral!));
        Assert.Equal(total, Ultima(scurta.TotalGeneral!));
        Assert.Equal(lista.Sum(c => c.Rezultat.CMUnitate), (decimal)lunga.TotalGeneral!.Valori[6]!);
        Assert.All(lunga.Grupe, g => Assert.Equal(Ultima(g.Total!), g.Randuri.Sum(Ultima)));
    }

    private static (LunaContabila Luna, List<ContractD112> D112, AngajatorD112 Angajator, Dictionary<long, SumeAngajator> PeMarca, DateSpital Date,
        RaportImport Raport) LunaDinCopie()
    {
        var (legacy, _) = Golden.DateSauSari();
        var date = ImportEntitati.Importa(legacy, Protectie, out var raport);
        var conversie = new ConversieMotor(date, legacy.LunaCurenta, Protectie);
        var contracte = conversie.ContracteActive.ToList();
        var intrari = contracte.Select(conversie.Intrare).ToList();
        var rezultate = CalculLuna.Calculeaza(intrari, conversie.Parametri, conversie.CumulPeCnp).Rezultate.ToDictionary(r => r.Marca);
        var d112 = contracte.Zip(intrari).Where(x => rezultate.ContainsKey(x.First.Marca))
            .Select(x => conversie.ContractD112(x.First, x.Second, rezultate[x.First.Marca])).ToList();
        var angajator = CalculD112.Angajator(CalculD112.Asigurati(d112, conversie.Parametri), conversie.Parametri);
        var peMarca = SumeLuna.ImparteContributii(d112, angajator);
        var locuri = date.LocuriMunca.ToDictionary(l => l.Id);
        var lista = d112.Select(c =>
        {
            var contract = contracte.Single(x => x.Marca == c.Intrare.Marca);
            string loc = locuri.TryGetValue(Salarii.Servicii.LuniSpital.IncadrareLa(contract, legacy.LunaCurenta)?.LocMuncaId ?? 0, out var l) ? l.Denumire.Trim() : "";
            return new ContractLuna(c.Intrare.Marca, 0, "", loc, loc, "", "", c.Rezultat, peMarca[c.Intrare.Marca]);
        }).ToList();
        var f = conversie.Parametri.Fiscal;
        var luna = new LunaContabila(legacy.LunaCurenta, DateTimeOffset.Now,
            new ProcenteLuna(f.ProcentCas, f.ProcentCass, f.ProcentCam, f.ProcentCasAngajatorDeosebite, f.ProcentCasAngajatorSpeciale), lista,
            date.Sporuri.ToDictionary(s => s.Id, s => s.Denumire.Trim()), date.TipuriRetinere.ToDictionary(t => t.Id, t => t.Denumire.Trim()));
        return (luna, d112, angajator, peMarca, date, raport);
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
