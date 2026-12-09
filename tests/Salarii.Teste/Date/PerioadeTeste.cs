using System.Globalization;
using Salarii.Domeniu;

namespace Salarii.Teste.Date;

/// <summary>Regulile perioadelor: o valoare nouă dintr-o lună, ce diferă între două liste și înlocuirea din prima lună deschisă.</summary>
public class PerioadeTeste
{
    private static DateOnly L(int an, int luna) => new(an, luna, 1);

    private static ParametruLegal P(DateOnly deLa, DateOnly? panaLa, decimal valoare, bool deSpital = false) =>
        new() { Cod = "SalariuMinim", ValabilDeLa = deLa, ValabilPanaLa = panaLa, Valoare = valoare, AdaugatDeSpital = deSpital };

    private static string Cheie(ParametruLegal p) => p.Valoare.ToString(CultureInfo.InvariantCulture);

    private static string Linie(IEnumerable<ParametruLegal> randuri) =>
        string.Join(" ", randuri.OrderBy(p => p.ValabilDeLa).Select(p => $"{p.ValabilDeLa:yyyy-MM}..{p.ValabilPanaLa:yyyy-MM-dd}={p.Valoare}"));

    [Fact]
    public void Valoarea_noua_tine_pana_la_urmatoarea_schimbare_programata()
    {
        var randuri = new List<ParametruLegal> { P(L(2026, 1), new DateOnly(2026, 6, 30), 4050), P(L(2026, 7), null, 4325) };
        var (noi, scoase) = Perioade.AdaugaValoare(randuri, "SalariuMinim", L(2026, 3), 4100, marcheaza: true);
        Assert.Empty(scoase);
        Assert.Equal("2026-01..2026-02-28=4050 2026-03..2026-06-30=4100 2026-07..=4325", Linie(randuri.Concat(noi)));
        Assert.True(Assert.Single(noi).AdaugatDeSpital);

        // Aceeași valoare ca înainte, din aceeași lună: perioada adăugată dispare.
        randuri.AddRange(noi);
        (noi, scoase) = Perioade.AdaugaValoare(randuri, "SalariuMinim", L(2026, 3), 4050, marcheaza: true);
        Assert.Empty(noi);
        Assert.Equal("2026-01..2026-06-30=4050 2026-07..=4325", Linie(randuri.Except(scoase)));
    }

    [Fact]
    public void Diferentele_se_vad_doar_din_luna_deschisa()
    {
        // Spitalul a pus singur 5.000 din septembrie; central e 4.325 din iulie. Iulie și august sunt închise.
        var spital = new List<ParametruLegal> { P(L(2026, 1), new DateOnly(2026, 6, 30), 4050), P(L(2026, 7), new DateOnly(2026, 8, 31), 4325),
            P(L(2026, 9), null, 5000, deSpital: true) };
        var central = new List<ParametruLegal> { P(L(2026, 1), new DateOnly(2026, 6, 30), 4050), P(L(2026, 7), null, 4325), };
        var dif = Assert.Single(Perioade.Diferente(spital, central, L(2026, 9), Cheie));
        Assert.Equal((L(2026, 9), 5000m, 4325m), (dif.DinLuna, dif.Inainte.Single().Valoare, dif.Dupa.Single().Valoare));
        Assert.DoesNotContain(Perioade.Diferente(spital, central, L(2026, 7), Cheie), d => d.DinLuna < L(2026, 9));

        var (noi, scoase) = Perioade.Inlocuieste(spital, central, L(2026, 9), p => $"{Cheie(p)}:{p.AdaugatDeSpital}",
            p => new ParametruLegal { Cod = p.Cod, Valoare = p.Valoare });
        var dupa = spital.Except(scoase).Concat(noi).ToList();
        // Lunile închise rămân; din septembrie, perioada de 4.325 continuă (aceeași valoare, nepusă de spital).
        Assert.Equal("2026-01..2026-06-30=4050 2026-07..=4325", Linie(dupa));
        Assert.DoesNotContain(dupa, p => p.AdaugatDeSpital);
        Assert.Empty(Perioade.Diferente(dupa, central, L(2026, 9), Cheie));
    }

    [Fact]
    public void O_schimbare_viitoare_centrala_ajunge_cu_perioada_ei()
    {
        var spital = new List<ParametruLegal> { P(L(2026, 1), null, 4050) };
        var central = new List<ParametruLegal> { P(L(2026, 1), new DateOnly(2027, 6, 30), 4050), P(L(2027, 7), null, 4500) };
        var dif = Assert.Single(Perioade.Diferente(spital, central, L(2026, 10), Cheie));
        Assert.Equal((L(2027, 7), 4050m, 4500m), (dif.DinLuna, dif.Inainte.Single().Valoare, dif.Dupa.Single().Valoare));

        var (noi, scoase) = Perioade.Inlocuieste(spital, central, L(2026, 10), Cheie, p => new ParametruLegal { Cod = p.Cod, Valoare = p.Valoare });
        Assert.Equal("2026-01..2027-06-30=4050 2027-07..=4500", Linie(spital.Except(scoase).Concat(noi)));
    }

    [Fact]
    public void Grila_cu_mai_multe_randuri_se_compara_intreaga()
    {
        static TransaImpozit T(decimal deLa, decimal panaLa, decimal procent, DateOnly valabil) =>
            new() { VenitDeLa = deLa, VenitPanaLa = panaLa, Procent = procent, ValabilDeLa = valabil };
        static string K(TransaImpozit t) => FormattableString.Invariant($"{t.VenitDeLa}-{t.VenitPanaLa}:{t.Procent}");
        var spital = new List<TransaImpozit> { T(0, 999_999_999, 0.10m, L(2026, 1)) };
        var central = new List<TransaImpozit> { T(0, 999_999_999, 0.10m, L(2026, 1)) };
        Assert.Empty(Perioade.Diferente(spital, central, L(2026, 9), K));

        central[0].ValabilPanaLa = new DateOnly(2026, 12, 31);
        central.Add(T(0, 5000, 0.08m, L(2027, 1)));
        central.Add(T(5000.01m, 999_999_999, 0.12m, L(2027, 1)));
        var dif = Assert.Single(Perioade.Diferente(spital, central, L(2026, 9), K));
        Assert.Equal((L(2027, 1), 1, 2), (dif.DinLuna, dif.Inainte.Count, dif.Dupa.Count));
    }
}
