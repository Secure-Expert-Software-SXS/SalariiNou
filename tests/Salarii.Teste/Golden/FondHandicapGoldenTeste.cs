using Salarii.Calcul;
using Salarii.Date;
using Salarii.Import;
using Salarii.Import.Dbf;

namespace Salarii.Teste.Golden;

/// <summary>
/// Vărsământul pentru persoanele cu handicap, comparat cu programul vechi pe luna din copie: zilele numărate ale fiecărui
/// contract (tabelul <c>ZileCalendaristiceLucrate</c>, făcut de <c>SetNumarZileCalendaristiceLucrate</c>) și suma din
/// <c>SumeUnitate</c>. Diferențele vin din lege (Ordinul ANPDPD 1001/2022) și sunt explicate aici:
/// <list type="bullet">
/// <item>programul vechi nu număra ziua angajării și ultima zi de contract (restul programului le numără);</item>
/// <item>contractele doar pentru gărzi erau mereu pe jumătate de normă; acum, după orele de gardă ale lunii;</item>
/// <item>orice alt contract care nu era „de 8 ore” era pe jumătate; acum, orele zilei față de orele normei întregi;</item>
/// <item>locurile obligatorii erau rotunjite la număr întreg; acum au două zecimale, iar angajații cu handicap se numără
/// pe zile și normă, nu câte o dată fiecare persoană.</item>
/// </list>
/// Raportul are doar mărci și numere, fără nume sau CNP-uri, și nu se salvează în git.
/// </summary>
public class FondHandicapGoldenTeste(ITestOutputHelper iesire)
{
    private static readonly ProtectieCnp Protectie = new(ProtectieCnp.DinText(ProtectieCnp.CheieNoua()));

    [Fact]
    public void Zilele_si_norma_ca_in_programul_vechi_cu_diferentele_legii()
    {
        var (legacy, _) = Golden.DateSauSari();
        var date = ImportEntitati.Importa(legacy, Protectie, out _);
        var luna = legacy.LunaCurenta;
        var fond = new ConversieMotor(date, luna, Protectie).FondHandicap();
        Assert.NotNull(fond);

        var vechi = DbfTabel.Citeste(Path.Combine(CaleDate.Gaseste()!, "Data", "Model", "ZILECALENDARISTICELUCRATE.DBF")).Randuri
            .Where(r => r.Text("LUNA").Trim() == $"{luna:yyyyMM}")
            .ToDictionary(r => (long)r.Intreg("MARCA"), r => (Norma: r.Numar("NORMA"), Zile: r.Intreg("ZILELUCRAT")));
        Assert.NotEmpty(vechi);
        var noi = fond.Randuri.ToDictionary(r => r.Marca);
        var contracte = date.Contracte.ToDictionary(c => c.Marca);
        var sfarsit = luna.AddMonths(1).AddDays(-1);

        var neexplicate = new List<string>();
        int garzi = 0, capete = 0;
        foreach (var m in vechi.Keys.Union(noi.Keys).Order())
        {
            var v = vechi.GetValueOrDefault(m, (Norma: 0m, Zile: 0));
            var n = noi.GetValueOrDefault(m);
            int zileNoi = n?.Zile ?? 0;
            decimal normaNoua = zileNoi == 0 ? 0 : n!.ZileNorma / zileNoi;
            var c = contracte[m];
            if (c.TipContract.Contains("GARZI", StringComparison.Ordinal))
            {
                // Gărzi: vechi mereu 0,5 pe toată luna; nou după orele de gardă (fără gărzi nu se numără).
                if ((v.Zile > 0 && v.Norma != 0.5m) || (zileNoi != 0 && zileNoi != v.Zile))
                {
                    neexplicate.Add($"Marca {m} (gărzi): vechi {v.Zile} zile × {v.Norma}, nou {zileNoi} zile × {normaNoua:0.####}");
                }
                garzi += v.Norma * v.Zile != (n?.ZileNorma ?? 0) ? 1 : 0;
                continue;
            }
            // Ziua angajării și ultima zi de contract, din lună: programul vechi nu le număra.
            int zileCapete = (c.DataAngajare is { } a && a > luna && a <= sfarsit ? 1 : 0)
                + (c.DataIncetare is { } i && i >= luna && i < sfarsit ? 1 : 0);
            capete += zileNoi != v.Zile ? 1 : 0;
            bool zileBune = zileNoi == v.Zile || (v.Zile > 0 && zileNoi == v.Zile + zileCapete);
            // Norma: vechi 1 sau 0,5 (orice contract care nu e „de 8 ore”); nou 1 la normă întreagă, altfel proporțional.
            bool normaBuna = zileNoi == 0 || normaNoua == v.Norma || (v.Norma == 0.5m && normaNoua < 1);
            if (!zileBune || !normaBuna)
            {
                neexplicate.Add($"Marca {m}: vechi {v.Zile} zile × {v.Norma}, nou {zileNoi} zile × {normaNoua:0.####}");
            }
        }

        // Suma programului vechi (SumeUnitate): locurile rotunjite la întreg, persoanele cu handicap numărate o dată.
        var parlun = legacy.Parlun.Last();
        var grade = legacy.HandicapGrade.Where(g => g.INCLUS_FH).Select(g => (int)g.IID).ToHashSet();
        int persoaneHandicap = legacy.Fispers.Where(f => f.ACTIV && grade.Contains(f.HANDICAPID)).Select(f => f.CNP).Distinct().Count();
        decimal mediuVechi = Math.Round(vechi.Values.Sum(x => x.Norma * x.Zile) / fond.ZileLuna, 2);
        decimal sumaVeche = Math.Max(0, Rotunjire.LaLeu(mediuVechi * parlun.HANDSOC / 100) - persoaneHandicap) * parlun.SALMIN;

        iesire.WriteLine($"Numărul mediu: vechi {mediuVechi}, nou {fond.NumarMediuAngajati}; cu handicap: vechi {persoaneHandicap} persoane, " +
            $"nou {fond.NumarMediuCuHandicap}");
        iesire.WriteLine($"Locuri obligatorii nou {fond.LocuriObligatorii}, neocupate {fond.LocuriNeocupate}; suma vechi {sumaVeche}, nou {fond.Suma}");
        iesire.WriteLine($"Contracte de gărzi cu altă normă: {garzi}; contracte cu ziua angajării sau a plecării în lună: {capete}");
        foreach (var x in neexplicate)
        {
            iesire.WriteLine(x);
        }
        Assert.Empty(neexplicate);
        Assert.Equal(parlun.HANDSOC, fond.Parametri.ProcentAngajati);
        Assert.Equal(parlun.SALMIN, fond.Parametri.SalariuMinim);
    }
}
