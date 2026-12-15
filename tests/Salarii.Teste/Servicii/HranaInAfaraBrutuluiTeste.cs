using Salarii.Calcul;
using Salarii.Servicii.Contabilitate;
using Salarii.Servicii.Documente;

namespace Salarii.Teste.Servicii;

/// <summary>
/// Auditul, D14 (DOC-6): când setarea „indemnizația de hrană intră în venitul brut” e Nu, hrana se plătește peste venitul
/// net. Recapitulația și nota contabilă nu mai arată „Alte venituri” cu minus hrana și nici hrana de două ori.
/// Un contract inventat, calculat de motor: salariul 5.000, hrana lunară 347 în afara brutului, septembrie 2026.
/// </summary>
public class HranaInAfaraBrutuluiTeste
{
    private sealed class CalendarLuniVineri : ICalendarLucru
    {
        public bool EsteZiLucratoare(DateOnly zi) => zi.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday);
    }

    private static (LunaContabila Luna, ContractLuna Contract) Luna()
    {
        var r = CalculSalariu.Calculeaza(new IntrareAngajat
        {
            Marca = 1,
            TipContract = "CONTRACT DE MUNCA",
            Salariu8Ore = true,
            VechimeAni = 0,
            SalariiTarifare = [new SalariuTarifar(new DateOnly(2024, 1, 1), null, 5000)],
            SalariuIncadrare = 5000,
            AreCard = true,
        }, new ParametriLuna
        {
            Luna = new DateOnly(2026, 9, 1),
            Calendar = new CalendarLuniVineri(),
            Setari = new SetariCalcul { NormaHranaLunara = 347, NormaHranaInVenitBrut = false, PlafonAnulareNormaHrana = 8000 },
            Fiscal = new ParametriFiscali
            {
                SalariuMinim = 4000,
                SalariuMinimStudiiSuperioare = 4000,
                ProcentCas = 25,
                ProcentCass = 10,
                GrilaImpozit = [new TransaImpozit(0, 999_999_999, 0.10m)],
                DeducerePersonala = Salarii.Teste.Calcul.LegeTest.Deducere,
            },
        });
        // Hrana e peste net: brutul e doar salariul, iar de plată = net − impozit + hrana.
        Assert.Equal((347m, 5000m), (r.NormaHrana, r.VenitBrut));
        Assert.Equal(r.Contributii.VenitNet - r.Contributii.Impozit - r.Plata.TotalRetineri + 347, r.Plata.DePlata);
        var c = new ContractLuna(1, 1, "POPESCU Ion", "Secția Interne", "1", "", "", r, SumeAngajator.Zero);
        var luna = new LunaContabila(new DateOnly(2026, 9, 1), DateTimeOffset.Now, new ProcenteLuna(25, 10, 2.25m, 4, 8), [c],
            new Dictionary<long, string>(), new Dictionary<long, string>())
        {
            HranaInBrut = false,
        };
        return (luna, c);
    }

    [Fact]
    public void Nota_contabila_trece_hrana_o_singura_data_fara_alte_venituri_negative()
    {
        var (_, c) = Luna();
        var sume = SumeNota.PeContract(c, hranaInBrut: false);
        Assert.Equal(347m, sume["IndemnizatieHrana"]);
        Assert.False(sume.ContainsKey("AlteVenituri"));
        Assert.False(sume.ContainsKey("SumeAdaugate"));
        // Fără setarea pe Nu, aceleași sume dădeau „Alte venituri” −347 și sume adăugate +347 (ce a găsit auditul).
        var gresit = SumeNota.PeContract(c, hranaInBrut: true);
        Assert.Equal((-347m, 347m), (gresit["AlteVenituri"], gresit["SumeAdaugate"]));
    }

    [Fact]
    public void Recapitulatia_arata_hrana_la_sumele_adaugate()
    {
        var (luna, c) = Luna();
        var randuri = Recapitulatie.Din(luna, [c], "Tot spitalul").Randuri;
        Assert.DoesNotContain(randuri, x => x.Explicatie == "Indemnizația de hrană");
        Assert.DoesNotContain(randuri, x => x.Explicatie == "Alte venituri");
        Assert.Equal(5000m, randuri.Single(x => x.Explicatie == "TOTAL VENIT BRUT").Suma);
        int i = randuri.FindIndex(x => x.Explicatie == "Sume adăugate la plată (neimpozabile)");
        Assert.Equal(347m, randuri[i].Suma);
        Assert.Equal(("indemnizația de hrană", 347m, true), (randuri[i + 1].Explicatie, randuri[i + 1].Suma!.Value, randuri[i + 1].Detaliu));
        Assert.Equal(c.Rezultat.Plata.DePlata, randuri.Single(x => x.Explicatie == "TOTAL DE PLATĂ").Suma);
    }
}
