using Salarii.Calcul;
using Salarii.Calcul.D112;
using Salarii.Date;
using Salarii.Import;
using Salarii.Import.Dbf;

namespace Salarii.Teste.Golden;

/// <summary>
/// D112 noului program comparată cu D112 făcută de programul vechi pentru luna din copie (<c>Data/D112</c>). Programul
/// vechi e doar al doilea martor: regulile vin din structura ANAF, iar diferențele se explică aici. Raportul conține
/// doar mărci și sume (fără nume sau CNP-uri) și nu se salvează în git.
/// </summary>
public class D112GoldenTeste(ITestOutputHelper iesire)
{
    private static readonly ProtectieCnp Protectie = new(ProtectieCnp.DinText(ProtectieCnp.CheieNoua()));

    private static readonly Lazy<(IReadOnlyList<AsiguratD112> Asigurati, ParametriLuna Parametri, string Dosar)> Calcul = new(() =>
    {
        var (legacy, _) = Golden.DateSauSari();
        var date = ImportEntitati.Importa(legacy, Protectie, out _);
        var conversie = new ConversieMotor(date, legacy.LunaCurenta, Protectie);
        var contracte = conversie.ContracteActive.ToList();
        var intrari = contracte.Select(conversie.Intrare).ToList();
        var rezultate = CalculLuna.Calculeaza(intrari, conversie.Parametri, conversie.CumulPeCnp).Rezultate.ToDictionary(r => r.Marca);
        var d112 = contracte.Zip(intrari)
            .Where(x => rezultate.ContainsKey(x.First.Marca))
            .Select(x => conversie.ContractD112(x.First, x.Second, rezultate[x.First.Marca]));
        return (CalculD112.Asigurati(d112, conversie.Parametri), conversie.Parametri, Path.Combine(CaleDate.Gaseste()!, "Data", "D112"));
    });

    /// <summary>Un număr din D112 veche: câmpurile sunt fie numerice, fie întregi.</summary>
    private static decimal N(DbfRand r, string coloana)
    {
        try
        {
            return r.Numar(coloana);
        }
        catch (DbfException)
        {
            return r.Intreg(coloana);
        }
    }

    [Fact]
    public void Asiguratii_si_sectiunea_A_ca_in_D112_veche()
    {
        Golden.DateSauSari();
        var (asigurati, parametri, dosar) = Calcul.Value;
        var vechi = DbfTabel.Citeste(Path.Combine(dosar, "ASIGURAT.DBF")).Randuri.ToDictionary(r => N(r, "ASIG_ID"));
        var vechiA = DbfTabel.Citeste(Path.Combine(dosar, "ASIGURATA.DBF")).Randuri.ToDictionary(r => N(r, "ASIG_ID"));
        var dupaMarca = vechi.Values.ToDictionary(r => (long)N(r, "IDASIG"));
        var noi = asigurati.ToDictionary(a => a.Marci[0]);

        var diferente = new List<Diferenta>();
        void Compara(long marca, string camp, decimal v, decimal n)
        {
            if (v != n)
            {
                diferente.Add(new Diferenta(marca, camp, v, n));
            }
        }
        foreach (var marca in dupaMarca.Keys.Except(noi.Keys))
        {
            diferente.Add(new Diferenta(marca, "lipsește în D112 nouă", 1, 0));
        }
        foreach (var marca in noi.Keys.Except(dupaMarca.Keys))
        {
            diferente.Add(new Diferenta(marca, "în plus în D112 nouă", 0, 1));
        }
        foreach (var (marca, n) in noi)
        {
            if (!dupaMarca.TryGetValue(marca, out var v))
            {
                continue;
            }
            Compara(marca, "casaSn (_B=1)", v.Text("CASASN").Trim() == "_B" ? 1 : 0, n.CasaSn == "_B" ? 1 : 0);
            Compara(marca, "asigSO", N(v, "ASIGSO"), n.AsigSO);
            Compara(marca, "asigScu", N(v, "ASIGSCU"), n.AsigScu);
            Compara(marca, "asigExc", N(v, "ASIGEXC"), n.AsigExc);
            Compara(marca, "dataSf (zi)", v.Data("DATASF")?.DayNumber ?? 0, n.DataSf?.DayNumber ?? 0);
            bool aVechi = v.Text("SECTIUNE").Trim() == "A";
            Compara(marca, "secțiunea A", aVechi ? 1 : 0, n.A is null ? 0 : 1);
            if (!aVechi || n.A is not { } a || !vechiA.TryGetValue(N(v, "ASIG_ID"), out var va))
            {
                continue;
            }
            Compara(marca, "A_1", N(va, "A_1"), a.A_1);
            Compara(marca, "A_sal1", N(va, "A_SAL1"), a.A_sal1);
            Compara(marca, "A_2", N(va, "A_2"), a.A_2);
            Compara(marca, "A_3 (N=1)", va.Text("A_3").Trim() == "N" ? 1 : 0, a.A_3 == "N" ? 1 : 0);
            Compara(marca, "A_4", N(va, "A_4"), a.A_4);
            Compara(marca, "A_5", N(va, "A_5"), a.A_5);
            Compara(marca, "A_6", N(va, "A_6"), a.A_6);
            Compara(marca, "A_7", N(va, "A_7"), a.A_7);
            Compara(marca, "A_8", N(va, "A_8"), a.A_8);
            Compara(marca, "A_9", N(va, "A_9"), a.A_9);
            Compara(marca, "A_11", N(va, "A_11"), a.A_11);
            Compara(marca, "A_12", N(va, "A_12"), a.A_12);
            Compara(marca, "A_13", N(va, "A_13"), a.A_13);
            Compara(marca, "A_14", N(va, "A_14"), a.A_14);
            Compara(marca, "A_13P", N(va, "A_13P"), a.A_13P);
            Compara(marca, "A_11P", N(va, "A_11P"), a.A_11P);
            Compara(marca, "A_13C", N(va, "A_13C"), a.A_13C);
        }
        // Diferențele explicate (programul nou urmează structura ANAF, cel vechi nu):
        // - cei cu contractul suspendat toată luna, fără venit: programul vechi nu-i declara; ANAF cere să fie declarați
        //   în continuare (cu perioada de suspendare, în secțiunea B);
        // - cei cu venit, dar fără nicio oră lucrată (ex. doar diferențe pentru lunile trecute): programul vechi le
        //   punea o oră lucrată inventată (și una suspendată mai puțin), ca să treacă o avertizare ANAF;
        // - cei angajați sau plecați în timpul lunii: orele dinainte de angajare sau de după plecare nu sunt ore
        //   suspendate (programul vechi le număra ca suspendate).
        // - cei fără nicio zi și niciun venit în lună (contract suspendat): programul vechi îi punea în secțiunea A cu
        //   0 ore; aici merg în secțiunea B, unde se declară perioada de suspendare;
        // - cel în concediu medical toată luna rămâne asigurat la șomaj (perioada de concediu medical e stagiu de
        //   cotizare); programul vechi punea „neasigurat” oricui nu avea ore lucrate;
        // - baza minimă de CAS/CASS (A_13P, A_11P): calculul salariului a pus spitalul să plătească diferența până la
        //   salariul minim, iar D112 veche n-a declarat-o; aici declarația arată ce s-a plătit.
        var oraInventata = diferente.Where(d => d is { Camp: "A_6", Vechi: 1, Nou: 0 }).Select(d => d.Marca).ToHashSet();
        bool Explicata(Diferenta d) => d.Camp switch
        {
            "în plus în D112 nouă" => noi[d.Marca].MotiveB.Contains(MotivSectiuneB.SuspendatToataLuna),
            "secțiunea A" => noi[d.Marca].MotiveB.Contains(MotivSectiuneB.SuspendatToataLuna),
            "asigSO" => d is { Vechi: 2, Nou: 1 } && noi[d.Marca].MotiveB.Contains(MotivSectiuneB.ConcediuMedical),
            "A_13P" or "A_11P" => d.Vechi == 0 && noi[d.Marca].A is { A_14D: > 0 } or { A_12D: > 0 },
            "A_6" => oraInventata.Contains(d.Marca),
            "A_7" => oraInventata.Contains(d.Marca) && d.Nou == d.Vechi + 1
                || noi[d.Marca].DataAng > parametri.Luna || noi[d.Marca].DataSf is not null,
            _ => false,
        };
        var explicate = diferente.Where(Explicata).ToList();
        var neexplicate = diferente.Except(explicate).ToList();
        iesire.WriteLine("Diferențe explicate:");
        iesire.WriteLine(Golden.Raport(explicate, noi.Count));
        iesire.WriteLine("Diferențe neexplicate:");
        iesire.WriteLine(Golden.Raport(neexplicate, noi.Count));
        Assert.Empty(neexplicate);
    }

    [Fact]
    public void Cifrele_trec_verificarile_ANAF()
    {
        Golden.DateSauSari();
        var (asigurati, parametri, _) = Calcul.Value;
        var greseli = asigurati.SelectMany(a => VerificareD112.Verifica(a, parametri)).ToList();
        greseli.ForEach(iesire.WriteLine);
        Assert.Empty(greseli);
    }
}
