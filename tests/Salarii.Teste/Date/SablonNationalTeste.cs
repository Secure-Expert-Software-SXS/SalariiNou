using Salarii.Date;
using Salarii.Domeniu;
using Salarii.Import;
using Salarii.Teste.Golden;
using G = Salarii.Teste.Golden.Golden;

namespace Salarii.Teste.Date;

/// <summary>
/// Șablonul național: e complet și coerent, iar valorile lui legale sunt aceleași cu ale programului vechi pentru
/// luna din copie (cu diferențele cunoscute, explicate mai jos).
/// </summary>
public class SablonNationalTeste(ITestOutputHelper iesire)
{
    [Theory]
    [InlineData(2018, 4, 8)]
    [InlineData(2024, 5, 5)]
    [InlineData(2025, 4, 20)]
    [InlineData(2026, 4, 12)]
    [InlineData(2027, 5, 2)]
    public void Pastele_ortodox(int an, int luna, int zi) =>
        Assert.Equal(new DateOnly(an, luna, zi), SarbatoriLegale.PasteOrtodox(an));

    [Fact]
    public void Sarbatorile_legale_din_2026()
    {
        var nelucratoare = SarbatoriLegale.Lista(2026).Order().Select(z => z.ToString("dd.MM")).ToList();
        Assert.Equal(
            ["01.01", "02.01", "06.01", "07.01", "24.01", "10.04", "12.04", "13.04", "01.05", "31.05", "01.06", "15.08", "30.11", "01.12", "25.12", "26.12"],
            nelucratoare);
    }

    [Fact]
    public void Sablonul_e_complet_si_coerent()
    {
        var s = SablonNational.Incarca();

        // Toți parametrii legali ceruți de calcul. Un cod poate avea mai multe perioade (ex. suma neimpozabilă din 2024),
        // dar perioadele lui nu se suprapun; cei fără dată proprie încep la data șablonului.
        var coduri = typeof(CoduriParametri).GetFields().Select(f => (string)f.GetValue(null)!).Order().ToList();
        Assert.Equal(coduri, s.ParametriLegali.Select(p => p.Cod).Distinct().Order().ToList());
        foreach (var g in s.ParametriLegali.GroupBy(p => p.Cod))
        {
            var perioade = g.OrderBy(p => p.ValabilDeLa).ToList();
            for (int i = 1; i < perioade.Count; i++)
            {
                Assert.True(perioade[i - 1].ValabilPanaLa is { } pana && pana < perioade[i].ValabilDeLa, $"{g.Key}: perioade suprapuse");
            }
        }
        // Parametrii pe care îi are și programul vechi sunt valabili fără goluri din data șablonului încolo (ultima perioadă
        // nu are sfârșit), ca orice lună de după ea să aibă toate valorile.
        foreach (var g in s.ParametriLegali.Where(p => !ImportEntitati.EsteParametruDoarInSablon(p)).GroupBy(p => p.Cod))
        {
            var perioade = g.OrderBy(p => p.ValabilDeLa).ToList();
            Assert.Equal(s.ValabilDeLa, perioade[0].ValabilDeLa);
            Assert.Null(perioade[^1].ValabilPanaLa);
            for (int i = 1; i < perioade.Count; i++)
            {
                Assert.Equal(perioade[i - 1].ValabilPanaLa!.Value.AddDays(1), perioade[i].ValabilDeLa);
            }
        }

        // Fiecare tip de concediu medical are tranșe care încep din prima zi și nu se suprapun.
        var tipuri = s.TipuriConcediuMedical.ToDictionary(t => t.Id);
        Assert.Equal(tipuri.Count, s.TipuriConcediuMedical.Select(t => t.CodIndemnizatie).Distinct().Count());
        // Codurile sunt din nomenclatorul ANAF, aceeași listă cu care se verifică D112 (auditul, L3: 51 și 91 opreau închiderea).
        Assert.All(s.TipuriConcediuMedical, t => Assert.Contains(t.CodIndemnizatie, NomenclatoareAnaf.CoduriIndemnizatieConcediuMedical));
        Assert.All(s.TranseConcediuMedical, t => Assert.Contains(t.TipConcediuMedicalId, tipuri.Keys));
        foreach (var tip in tipuri.Values)
        {
            var transe = s.TranseConcediuMedical.Where(t => t.TipConcediuMedicalId == tip.Id).OrderBy(t => t.ZiDeLa).ToList();
            Assert.True(transe.Count > 0 && transe[0].ZiDeLa == 0, $"Tipul {tip.CodIndemnizatie} nu are tranșă din prima zi.");
            for (int i = 1; i < transe.Count; i++)
            {
                Assert.Equal(transe[i - 1].ZiPanaLa + 1, transe[i].ZiDeLa);
            }
        }

        // Grila de vechime trimite la gradații și grade existente; categoriile de concediu sunt toate acoperite.
        Assert.All(s.GrilaVechime, v => Assert.Contains(s.Gradatii, g => g.Id == v.GradatieId));
        Assert.All(s.GrilaVechime, v => Assert.Contains(s.Grade, g => g.Id == v.GradId));
        Assert.Equal(
            Enum.GetValues<CategorieConcediu>().Where(c => c != CategorieConcediu.Altul).Order(),
            s.TipuriConcediu.Select(t => t.Categorie).Distinct().Order());

        // Calendarul are fiecare zi o singură dată, până în 2099.
        var calendar = s.Calendar();
        Assert.Equal(calendar.Count, calendar.Select(z => z.Data).Distinct().Count());
        Assert.Equal(new DateOnly(SablonNational.UltimulAnCalendar, 12, 31), calendar[^1].Data);
    }

    [Fact]
    public void Setarile_au_nume_unice_si_valori_implicite_corecte()
    {
        var toate = SetariSpital.Toate;
        Assert.Equal(toate.Count, toate.Select(d => d.Cod).Distinct().Count());
        // Numărul din programul vechi e unic; setările noi (ex. datele spitalului pentru D112) nu au număr.
        var vechi = toate.Where(d => d.NumarVechi is not null).ToList();
        Assert.Equal(vechi.Count, vechi.Select(d => d.NumarVechi).Distinct().Count());
        Assert.All(toate, d => Assert.Null(SetariSpital.Verifica(d.Cod, d.ValoareImplicita)));
        Assert.All(toate, d => Assert.False(string.IsNullOrWhiteSpace(d.Denumire)));
        // Toate constantele (și semnăturile statului, numerotate) au definiție, și nimic altceva.
        var constante = typeof(SetariSpital).GetFields().Where(f => f.IsLiteral).Select(f => (string)f.GetValue(null)!)
            .Concat(SetariSpital.SemnaturiStat.SelectMany(x => new[] { x.Functie, x.Nume }));
        Assert.Equal(constante.Order(), toate.Select(d => d.Cod).Order());

        Assert.NotNull(SetariSpital.Verifica(SetariSpital.CumulPeCnp, "da"));
        Assert.NotNull(SetariSpital.Verifica(SetariSpital.ValoareTichet, "12,5"));
        Assert.NotNull(SetariSpital.Verifica(SetariSpital.NeplataZi1DeLa, "01.02.2026"));
        Assert.Null(SetariSpital.Verifica(SetariSpital.ValoareTichet, "12.5"));
    }

    [Fact]
    public void Un_spital_configurat_doar_din_sablon_are_parametrii_lunii()
    {
        var s = SablonNational.Incarca();
        var date = new DateSpital();
        s.AdaugaIn(date);
        var luna = new DateOnly(2026, 12, 1);
        var p = new ConversieMotor(date, luna, new ProtectieCnp(ProtectieCnp.DinText(ProtectieCnp.CheieNoua()))).Parametri;

        Assert.Equal(25m, p.Fiscal.ProcentCas);
        Assert.Equal(10m, p.Fiscal.ProcentCass);
        Assert.Equal(0.10m, Assert.Single(p.Fiscal.GrilaImpozit).Procent);
        Assert.Equal(4325m, p.Fiscal.SalariuMinim);
        // Suma netaxabilă la salariul minim în a doua jumătate a lui 2026: 200 de lei, venit brut până la 4.600 de lei.
        var suma = Assert.Single(p.Fiscal.DeduceriSalariuMinim);
        Assert.Equal((200m, 4600m, true), (suma.Suma, suma.PlafonVenitBrut, suma.VenitFaraNormaHrana));
        Assert.Equal(6, p.GrilaVechime.Count);
        Assert.True(new ConversieMotor(date, luna, new ProtectieCnp(ProtectieCnp.DinText(ProtectieCnp.CheieNoua()))).CumulPeCnp);
        Assert.True(p.Setari.SumaCardEgalaCuDePlata);
        // Orele (duble, de noapte, suplimentare) și gărzile se calculează la salariul din martie 2018.
        Assert.Equal(["SalT201803", "SalT201803", "SalT201803"],
            new[] { p.Setari.BazaOreDuble, p.Setari.BazaOreNoapte, p.Setari.BazaOreSuplimentare }.Select(b => b?.NumeCamp));
        Assert.All(p.TipuriGarda.Values, t => Assert.Equal("SalT201803", t.Formula.NumeCamp));
        Assert.Equal(347m, p.Setari.NormaHranaLunara);
        // Valorile care erau scrise în cod (auditul, I15) vin acum din șablon.
        Assert.Equal(new Salarii.Calcul.ProcenteOreSuplimentare(175, 200, 250), p.OreSuplimentare);
        Assert.Equal(new Salarii.Calcul.SumeOug63(), p.Setari.SumeOug63);
        Assert.Equal(new DateOnly(2026, 2, 1), p.Setari.NeplataZi1DeLa);
        // Decembrie 2026: 23 de zile între luni și vineri, minus 1, 25 decembrie (30 noiembrie e în altă lună).
        Assert.Equal(21, Enumerable.Range(0, 31).Count(i => p.Calendar.EsteZiLucratoare(luna.AddDays(i))));
    }

    /// <summary>
    /// Nota contabilă din șablon: fiecare sumă a lunii e într-un singur rând (altfel s-ar înregistra de două ori sau
    /// deloc), toate codurile există, iar conturile CAS și CASS ale salariaților nu sunt inversate (ca în setările vechi).
    /// </summary>
    [Fact]
    public void Nota_contabila_din_sablon_acopera_fiecare_suma_o_data()
    {
        var randuri = SablonNational.Incarca().NotaContabila;
        Assert.NotEmpty(randuri);
        Assert.Equal(randuri.Count, randuri.Select(r => r.Id).Distinct().Count());
        Assert.All(randuri, r => Assert.True(r.Explicatie.Length > 0 && r.ContDebit.Length > 0 && r.ContCredit.Length > 0, r.Explicatie));
        var fara = new Dictionary<long, string>();
        Assert.All(randuri.SelectMany(r => r.Sume), c => Assert.True(Salarii.Servicii.Contabilitate.SumeNota.Exista(c, fara, fara), c));
        foreach (var s in Salarii.Servicii.Contabilitate.SumeNota.Fixe.Where(s => s.Cod is not ("Somaj" or "AlteSumeScazute")))
        {
            Assert.True(randuri.Count(r => r.Sume.Contains(s.Cod)) == 1, $"„{s.Denumire}” trebuie să fie într-un singur rând.");
        }
        Assert.Equal("431.02.00", Assert.Single(randuri, r => r.Sume.Contains("Cas")).ContCredit);
        Assert.Equal("431.04.00", Assert.Single(randuri, r => r.Sume.Contains("Cass")).ContCredit);
        Assert.Equal(("645.07.00", "431.06.00"), randuri.Single(r => r.Sume.Contains("Cam")) is var cam ? (cam.ContDebit, cam.ContCredit) : default);
    }

    /// <summary>
    /// Valorile legale din șablon = cele din programul vechi pentru luna curentă din copie. Diferențe cunoscute:
    /// procentul CAM (programul vechi avea 0 în parametrii lunii, nefolosit; legea spune 2,25%).
    /// </summary>
    [Fact]
    public void Valorile_legale_sunt_cele_din_programul_vechi()
    {
        var (legacy, _) = G.DateSauSari();
        var copie = ImportEntitati.Importa(legacy, new ProtectieCnp(ProtectieCnp.DinText(ProtectieCnp.CheieNoua())), out _);
        var s = SablonNational.Incarca();
        var luna = legacy.LunaCurenta;
        Assert.True(luna >= s.ValabilDeLa);

        var diferenteCunoscute = new Dictionary<string, decimal>();
        // Deducerea, suma neimpozabilă și CAS-ul angajatorului pe condiții nu sunt în tabelele vechi: importul le ia tot din
        // șablon, iar calculul lor e verificat de testele golden.
        var vechi = DeducereDinParametri.ValabiliLa(copie.ParametriLegali.Where(p => !ImportEntitati.EsteParametruDoarInSablon(p)), luna);
        var nou = DeducereDinParametri.ValabiliLa(s.ParametriLegali.Where(p => !ImportEntitati.EsteParametruDoarInSablon(p)), luna);
        Assert.Equal(nou.Keys.Order(), vechi.Keys.Order());
        foreach (var (cod, valoare) in nou)
        {
            Assert.True(
                vechi[cod] == valoare || diferenteCunoscute.GetValueOrDefault(cod, -1) == vechi[cod],
                $"{cod}: șablon {valoare}, program vechi {vechi[cod]}");
        }

        Assert.Equal(Cheie(copie.GrilaImpozit, g => (g.VenitDeLa, g.VenitPanaLa, g.Procent)), Cheie(s.GrilaImpozit, g => (g.VenitDeLa, g.VenitPanaLa, g.Procent)));
        Assert.Equal(
            Cheie(copie.GrilaVechime, v => (v.Ordine, v.AniDeLa, v.AniPanaLa, v.Procent, v.ProcentInclusInSalariu, v.GradatieId, v.GradId)),
            Cheie(s.GrilaVechime, v => (v.Ordine, v.AniDeLa, v.AniPanaLa, v.Procent, v.ProcentInclusInSalariu, v.GradatieId, v.GradId)));
        Assert.Equal(Cheie(copie.OreLunareGarda, o => (o.OrePeZi, o.OreLuna)), Cheie(s.OreLunareGarda, o => (o.OrePeZi, o.OreLuna)));
        Assert.Equal(
            Cheie(copie.GradeHandicap, h => (h.Id, h.InclusFondHandicap, h.ScutitImpozit, h.ScutitCas, h.ScutitCass)),
            Cheie(s.GradeHandicap, h => (h.Id, h.InclusFondHandicap, h.ScutitImpozit, h.ScutitCas, h.ScutitCass)));

        // Concediile medicale, după codul de indemnizație (Id-urile diferă): cine plătește și tranșele.
        var coduriVechi = copie.TipuriConcediuMedical.Where(t => t.CodIndemnizatie.Trim().Length > 0).ToDictionary(t => t.Id, t => t.CodIndemnizatie.Trim());
        var coduriNoi = s.TipuriConcediuMedical.ToDictionary(t => t.Id, t => t.CodIndemnizatie);
        Assert.Equal(coduriVechi.Values.Order(), coduriNoi.Values.Order());
        Assert.Equal(
            Cheie(copie.TipuriConcediuMedical.Where(t => coduriVechi.ContainsKey(t.Id)), t => (coduriVechi[t.Id], t.Bass, t.Faambp)),
            Cheie(s.TipuriConcediuMedical, t => (t.CodIndemnizatie, t.Bass, t.Faambp)));
        Assert.Equal(
            Cheie(copie.TranseConcediuMedical.Where(t => coduriVechi.ContainsKey(t.TipConcediuMedicalId)), t => (coduriVechi[t.TipConcediuMedicalId], t.ZiDeLa, t.ZiPanaLa, t.TipZile, t.PlatitDe)),
            Cheie(s.TranseConcediuMedical, t => (coduriNoi[t.TipConcediuMedicalId], t.ZiDeLa, t.ZiPanaLa, t.TipZile, t.PlatitDe)));

        // Setările legale din șablon = cele traduse din programul vechi.
        foreach (var (cod, valoare) in s.Setari)
        {
            Assert.Equal((cod, copie.Setari.Single(x => x.Cod == cod).Valoare), (cod, valoare));
        }

        // Calendarul calculat = zilele marcate de spital în programul vechi, din 2025 până la sfârșitul lunii curente.
        var lucratoareVechi = copie.Calendar.Where(z => z.Lucratoare).Select(z => z.Data).ToHashSet();
        var diferente = new List<string>();
        for (var zi = new DateOnly(2025, 1, 1); zi < legacy.LunaCurenta.AddMonths(1); zi = zi.AddDays(1))
        {
            if (lucratoareVechi.Contains(zi) != SarbatoriLegale.EsteZiLucratoare(zi))
            {
                diferente.Add($"{zi:dd.MM.yyyy} ({(lucratoareVechi.Contains(zi) ? "lucrătoare" : "liberă")} în programul vechi)");
            }
        }
        iesire.WriteLine(diferente.Count == 0 ? "Calendarul e identic." : "Diferențe de calendar: " + string.Join(", ", diferente));
        Assert.Empty(diferente);
    }

    /// <summary>Rândurile ca text, sortate; numerele fără zerourile de la final (baza scrie 3.0, șablonul 3).</summary>
    private static List<string> Cheie<T, K>(IEnumerable<T> randuri, Func<T, K> cheie) =>
        randuri.Select(r => FaraZerouri(cheie(r)!.ToString()!)).Order(StringComparer.Ordinal).ToList();

    private static string FaraZerouri(string text) =>
        System.Text.RegularExpressions.Regex.Replace(
            System.Text.RegularExpressions.Regex.Replace(text, @"(\.\d*?[1-9])0+(?!\d)", "$1"), @"(?<=\d)\.0+(?!\d)", "");
}
