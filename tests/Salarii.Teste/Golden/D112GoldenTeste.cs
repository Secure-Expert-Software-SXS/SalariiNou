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
        Rezultate = rezultate;
        return (CalculD112.Asigurati(d112, conversie.Parametri), conversie.Parametri, Path.Combine(CaleDate.Gaseste()!, "Data", "D112"));
    });

    /// <summary>Rezultatele calculului pe mărci, completate odată cu <see cref="Calcul"/>.</summary>
    private static IReadOnlyDictionary<long, RezultatCalcul> Rezultate = new Dictionary<long, RezultatCalcul>();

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
        //   salariul minim, iar D112 veche n-a declarat-o; aici declarația arată ce s-a plătit;
        // - asigExc = 2 („neexceptat”) la timp parțial sub salariul minim: programul vechi punea 0, DUKIntegrator îl respinge
        //   (regula S9c3.1).
        var oraInventata = diferente.Where(d => d is { Camp: "A_6", Vechi: 1, Nou: 0 }).Select(d => d.Marca).ToHashSet();
        bool Explicata(Diferenta d) => d.Camp switch
        {
            "în plus în D112 nouă" => noi[d.Marca].MotiveB.Contains(MotivSectiuneB.SuspendatToataLuna),
            "secțiunea A" => noi[d.Marca].MotiveB.Contains(MotivSectiuneB.SuspendatToataLuna),
            "asigExc" => d is { Vechi: 0, Nou: 2 },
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
    public void Sectiunea_B_ca_in_D112_veche()
    {
        Golden.DateSauSari();
        var (asigurati, parametri, dosar) = Calcul.Value;
        var vechi = DbfTabel.Citeste(Path.Combine(dosar, "ASIGURAT.DBF")).Randuri.ToDictionary(r => (long)N(r, "IDASIG"), r => N(r, "ASIG_ID"));
        List<DbfRand> Tabel(string nume) => DbfTabel.Citeste(Path.Combine(dosar, nume)).Randuri.ToList();
        var b1 = Tabel("ASIGURATB1.DBF").ToLookup(r => N(r, "ASIG_ID"));
        var b2 = Tabel("ASIGURATB2.DBF").ToDictionary(r => N(r, "ASIG_ID"));
        var b3 = Tabel("ASIGURATB3.DBF").ToDictionary(r => N(r, "ASIG_ID"));
        var b4 = Tabel("ASIGURATB4.DBF").ToDictionary(r => N(r, "ASIG_ID"));

        var diferente = new List<Diferenta>();
        int comparati = 0;
        void Compara(long marca, string camp, decimal v, decimal n)
        {
            if (v != n)
            {
                diferente.Add(new Diferenta(marca, camp, v, n));
            }
        }
        foreach (var a in asigurati.Where(a => a.B is not null))
        {
            long marca = a.Marci[0];
            if (!vechi.TryGetValue(marca, out var id) || !b4.ContainsKey(id))
            {
                continue;
            }
            comparati++;
            var b = a.B!;
            var randuri = b1[id].OrderBy(r => N(r, "ASIGB1_ID")).ToList();
            Compara(marca, "B1 rânduri", randuri.Count, b.B1.Count);
            foreach (var (v, n) in randuri.Zip(b.B1))
            {
                Compara(n.Marca, "B1_1", N(v, "B1_1"), n.B1_1);
                Compara(n.Marca, "B1_sal1", N(v, "B1_SAL1"), n.B1_sal1);
                Compara(n.Marca, "B1_sal2", N(v, "B1_SAL2"), n.B1_sal2);
                Compara(n.Marca, "B1_2", N(v, "B1_2"), n.B1_2);
                Compara(n.Marca, "B1_4", N(v, "B1_4"), n.B1_4);
                Compara(n.Marca, "B1_5", N(v, "B1_5"), n.B1_5);
                Compara(n.Marca, "B1_6", N(v, "B1_6"), n.B1_6);
                Compara(n.Marca, "B1_7", N(v, "B1_7"), n.B1_7);
                Compara(n.Marca, "B1_10", N(v, "B1_10"), n.B1_10);
                Compara(n.Marca, "B1_15", N(v, "B1_15"), n.B1_15);
            }
            if (b2.TryGetValue(id, out var v2))
            {
                var n2 = b.B2;
                foreach (var camp in new[] { "B2_2", "B2_3", "B2_4", "B2_5", "B2_6", "B2_7", "B2_5S", "B2_5C" })
                {
                    Compara(marca, camp, N(v2, camp), n2 is null ? 0 : Convert.ToDecimal(typeof(SectiuneB2).GetProperty(camp)!.GetValue(n2)));
                }
            }
            if (b3.TryGetValue(id, out var v3))
            {
                var n3 = b.B3;
                foreach (var camp in new[] { "B3_1", "B3_2", "B3_3", "B3_4", "B3_6", "B3_7", "B3_8", "B3_9", "B3_10", "B3_11", "B3_12", "B3_13" })
                {
                    Compara(marca, camp, N(v3, camp), n3 is null ? 0 : Convert.ToDecimal(typeof(SectiuneB3).GetProperty(camp)!.GetValue(n3)));
                }
            }
            var v4 = b4[id];
            foreach (var camp in new[] { "B4_1", "B4_3", "B4_5", "B4_6", "B4_7", "B4_8", "B4_14", "B4_7S", "B4_7C", "B4_7P", "B4_5P" })
            {
                Compara(marca, camp, N(v4, camp), Convert.ToDecimal(typeof(SectiuneB4).GetProperty(camp)!.GetValue(b.B4)));
            }
        }
        // Diferențe explicate:
        // - prima zi de concediu medical, neplătită din februarie 2026: programul vechi o număra ca zi (și ore) lucrată;
        //   ANAF n-o mai numără nici lucrată, nici la zilele de concediu medical (B3_6 = D_16, zilele plătite; DUKIntegrator);
        // - CAS-ul (B4_8) la cine are mai multe certificate: programul vechi rotunjea pe fiecare certificat; ANAF cere
        //   B4_8 = ROUND(B4_7 × 25%), iar programul nou respectă regula.
        var dupaMarca = asigurati.Where(a => a.B is not null).SelectMany(a => a.B!.B1.Select(r => (r.Marca, Asigurat: a, Rand: r)))
            .ToDictionary(x => x.Marca);
        bool Explicata(Diferenta d)
        {
            var (_, a, rand) = dupaMarca[d.Marca];
            var b3 = a.B!.B3;
            // O zi neplătită pe fiecare certificat diminuat (D_9b = 1).
            int neplatite = a.D.Count(x => x.D_9b == 1);
            int ore = rand.B1_3 == "N" ? rand.B1_4 : int.Parse(rand.B1_3.AsSpan(1), System.Globalization.CultureInfo.InvariantCulture);
            return d.Camp switch
            {
                "B1_15" => neplatite > 0 && d.Vechi - d.Nou == neplatite,
                "B1_6" => neplatite > 0 && d.Vechi - d.Nou == neplatite * ore,
                "B1_7" => neplatite > 0 && d.Nou - d.Vechi == neplatite * ore,
                "B3_1" or "B3_2" or "B3_3" => neplatite > 0 && d.Vechi - d.Nou == neplatite,
                "B4_8" => b3 is not null && Math.Abs(d.Nou - d.Vechi) == 1
                    && d.Nou == Rotunjire.LaLeu(a.B.B4.B4_7 * parametri.Fiscal.ProcentCas / 100),
                _ => false,
            };
        }
        var explicate = diferente.Where(Explicata).ToList();
        var neexplicate = diferente.Except(explicate).ToList();
        iesire.WriteLine($"Asigurați cu secțiunea B în ambele declarații: {comparati}");
        iesire.WriteLine("Diferențe explicate:");
        iesire.WriteLine(Golden.Raport(explicate, comparati));
        iesire.WriteLine("Diferențe neexplicate:");
        iesire.WriteLine(Golden.Raport(neexplicate, comparati));
        Assert.True(comparati > 0);
        Assert.Empty(neexplicate);
    }

    [Fact]
    public void Sectiunea_D_ca_in_D112_veche()
    {
        Golden.DateSauSari();
        var (asigurati, _, dosar) = Calcul.Value;
        var marcaDupaId = DbfTabel.Citeste(Path.Combine(dosar, "ASIGURAT.DBF")).Randuri.ToDictionary(r => N(r, "ASIG_ID"), r => (long)N(r, "IDASIG"));
        // Seria și numărul certificatelor sunt schimbate de pseudonimizare altfel în CONCMANG decât în D112 veche, așa că
        // certificatele se potrivesc după marcă și prima zi.
        var vechi = DbfTabel.Citeste(Path.Combine(dosar, "ASIGURATD.DBF")).Randuri
            .ToDictionary(r => (marcaDupaId[N(r, "ASIG_ID")], r.Data("D_6")));
        var noi = asigurati.SelectMany(a => a.D.Select(d => (Cheie: (a.Marci[0], d.D_6), D: d))).ToDictionary(x => x.Cheie, x => x.D);

        var diferente = new List<Diferenta>();
        void Compara(long marca, string camp, decimal v, decimal n)
        {
            if (v != n)
            {
                diferente.Add(new Diferenta(marca, camp, v, n));
            }
        }
        static decimal Zi(DateOnly? d) => d is { } x ? x.Year * 10000 + x.Month * 100 + x.Day : 0;
        foreach (var cheie in vechi.Keys.Except(noi.Keys))
        {
            diferente.Add(new Diferenta(cheie.Item1, "certificat lipsă în D112 nouă", 1, 0));
        }
        foreach (var cheie in noi.Keys.Except(vechi.Keys))
        {
            diferente.Add(new Diferenta(cheie.Item1, "certificat în plus în D112 nouă", 0, 1));
        }
        foreach (var (cheie, n) in noi)
        {
            if (!vechi.TryGetValue(cheie, out var v))
            {
                continue;
            }
            long marca = cheie.Item1;
            // Textele (inclusiv CNP-ul copilului) se compară fără să apară în raport: 1 = la fel, 0 = diferit.
            void Text(string camp, string valoareNoua) => Compara(marca, camp + " la fel", 1, v.Text(camp).Trim() == valoareNoua ? 1 : 0);
            Compara(marca, "D_3/D_4 completate", v.Text("D_4").Trim() != "" ? 1 : 0, n.D_4 != "" ? 1 : 0);
            Compara(marca, "D_8 completat", N(v, "D_8") != 0 ? 1 : 0, n.D_8 != "" ? 1 : 0);
            Text("D_9", n.D_9);
            Text("D_11", n.D_11);
            Text("D_12", n.D_12);
            Text("D_13", n.D_13);
            Text("D_23", n.D_23);
            Compara(marca, "Data_CMI", Zi(v.Data("DATA_CMI")), Zi(n.Data_CMI));
            Compara(marca, "D_5", Zi(v.Data("D_5")), Zi(n.D_5));
            Compara(marca, "D_6", Zi(v.Data("D_6")), Zi(n.D_6));
            Compara(marca, "D_7", Zi(v.Data("D_7")), Zi(n.D_7));
            foreach (var camp in new[] { "D_9a", "D_9b", "D_10", "D_14a", "D_14", "D_15a", "D_15", "D_16a", "D_16", "D_17", "D_18",
                "D_19", "D_20", "D_20a", "D_21", "D_21a" })
            {
                Compara(marca, camp, N(v, camp.ToUpperInvariant()), Convert.ToDecimal(typeof(SectiuneD).GetProperty(camp)!.GetValue(n)));
            }
            Compara(marca, "D_28", N(v, "D_28"), n.D_28 ?? 0);
        }
        // Diferențe explicate:
        // - Data_CMI: pseudonimizarea a înlocuit seria și numărul fiecărui certificat cu cifre luate la întâmplare, deci
        //   continuarea nu-și mai găsește certificatul inițial în copie (programul vechi trecea în plus data acordării
        //   lui, iar ANAF cere data de început);
        // - D_5 la un certificat în continuare: programul vechi muta data acordării în prima zi sau a doua zi a
        //   certificatului; ANAF primește la continuări o dată acordată înainte de prima zi, deci se trece cea reală;
        // - D_8 la codul 09: în datele vechi CNP-ul copilului nu era un CNP (D112 veche îl lăsa gol, iar ANAF ar fi
        //   respins-o); pseudonimizarea l-a făcut 13 cifre la întâmplare, pe care verificarea nouă le arată ca greșite.
        var certificate = asigurati.SelectMany(a => a.D.Select(d => (a.Marci[0], d))).ToLookup(x => x.Item1, x => x.d);
        bool Explicata(Diferenta d) => d.Camp switch
        {
            "Data_CMI" => d.Nou == 0 && certificate[d.Marca].Any(c => c.D_4 != "" && c.Data_CMI is null),
            "D_5" => certificate[d.Marca].Any(c => c.D_4 != "" && Zi(c.D_5) == d.Nou && c.D_6 is { } de
                && d.Vechi == Zi(c.D_5 < de ? de : c.D_5 > de.AddDays(1) ? de.AddDays(1) : c.D_5)),
            "D_8 completat" => d.Vechi == 0 && certificate[d.Marca].Any(c => c.D_8 != "" && Salarii.Domeniu.Cnp.Verifica(c.D_8) is not null),
            _ => false,
        };
        var explicate = diferente.Where(Explicata).ToList();
        var neexplicate = diferente.Except(explicate).ToList();
        iesire.WriteLine($"Certificate în D112 veche: {vechi.Count}, în D112 nouă: {noi.Count}");
        iesire.WriteLine("Diferențe explicate:");
        iesire.WriteLine(Golden.Raport(explicate, noi.Count));
        iesire.WriteLine("Diferențe neexplicate:");
        iesire.WriteLine(Golden.Raport(neexplicate, noi.Count));
        Assert.True(noi.Count > 0);
        Assert.Empty(neexplicate);
    }

    [Fact]
    public void Sectiunea_E_ca_in_D112_veche()
    {
        Golden.DateSauSari();
        var (asigurati, _, dosar) = Calcul.Value;
        var idDupaMarca = DbfTabel.Citeste(Path.Combine(dosar, "ASIGURAT.DBF")).Randuri.ToDictionary(r => (long)N(r, "IDASIG"), r => N(r, "ASIG_ID"));
        List<DbfRand> Tabel(string nume) => DbfTabel.Citeste(Path.Combine(dosar, nume)).Randuri.ToList();
        var e3 = Tabel("ASIGURATE3.DBF").ToLookup(r => N(r, "ASIG_ID"));
        var e1 = Tabel("ASIGURATE1.DBF").ToLookup(r => N(r, "ASIG_ID"));
        var e2 = Tabel("ASIGURATE2.DBF").ToLookup(r => N(r, "ASIG_ID"));

        var diferente = new List<Diferenta>();
        int comparati = 0;
        void Compara(long marca, string camp, decimal v, decimal n)
        {
            if (v != n)
            {
                diferente.Add(new Diferenta(marca, camp, v, n));
            }
        }
        var campuri = new[] { "E3_8", "E3_9", "E3_10", "E3_11", "E3_12", "E3_121", "E3_122", "E3_1221", "E3_1222", "E3_13", "E3_14",
            "E3_15", "E3_16" };
        foreach (var a in asigurati)
        {
            long marca = a.Marci[0];
            if (!idDupaMarca.TryGetValue(marca, out var id))
            {
                continue;
            }
            comparati++;
            // Programul vechi scria un rând E3 pe contract; programul nou un rând pe fel de venit (funcția de bază sau nu).
            foreach (int functie in new[] { 1, 2 })
            {
                var vechi = e3[id].Where(r => N(r, "E3_3") == functie).ToList();
                var noi = a.E3.Where(e => e.E3_3 == functie).ToList();
                Compara(marca, $"E3 cu E3_3={functie} există", vechi.Count > 0 ? 1 : 0, noi.Count > 0 ? 1 : 0);
                if (vechi.Count == 0 || noi.Count == 0)
                {
                    continue;
                }
                Compara(marca, "E3_1 = A", vechi[0].Text("E3_1").Trim() == "A" ? 1 : 0, noi[0].E3_1 == "A" ? 1 : 0);
                Compara(marca, "E3_2", N(vechi[0], "E3_2"), noi[0].E3_2);
                foreach (var camp in campuri)
                {
                    decimal v = camp == "E3_11" ? vechi.Max(r => N(r, camp)) : vechi.Sum(r => N(r, camp));
                    Compara(marca, camp, v, noi.Sum(e => Convert.ToDecimal(typeof(SectiuneE3).GetProperty(camp)!.GetValue(e))));
                }
                // Venitul scutit (handicap): programul vechi îl trecea în E3_18, câmp scos din 01/2025; acum E3_23.
                Compara(marca, "E3_18 vechi / E3_23", vechi.Sum(r => N(r, "E3_18")), noi.Sum(e => e.E3_23));
            }
            Compara(marca, "E1 rânduri", e1[id].Count(), a.E1 is null ? 0 : 1);
            if (e1[id].FirstOrDefault() is { } v1 && a.E1 is { } n1)
            {
                foreach (var camp in new[] { "E1_1", "E1_2", "E1_3", "E1_4", "E1_41", "E1_42", "E1_421", "E1_422", "E1_5", "E1_6", "E1_7" })
                {
                    Compara(marca, camp, N(v1, camp), Convert.ToDecimal(typeof(SectiuneE1).GetProperty(camp)!.GetValue(n1)));
                }
            }
            Compara(marca, "E2 rânduri", e2[id].Count(), a.E2 is null ? 0 : 1);
            if (e2[id].FirstOrDefault() is { } v2 && a.E2 is { } n2)
            {
                foreach (var camp in new[] { "E2_1", "E2_2", "E2_3", "E2_4" })
                {
                    Compara(marca, camp, N(v2, camp), Convert.ToDecimal(typeof(SectiuneE2).GetProperty(camp)!.GetValue(n2)));
                }
            }
        }
        // Diferențe explicate:
        // - E3_1: asigurații pe care programul nou îi pune în secțiunea B (concediu medical, condiții deosebite, contract
        //   suspendat; explicat la secțiunea A), iar cel vechi în A;
        // - E3_13 (alte deduceri): reținerile deductibile din setări (SMSR, FSMAPR) scad baza impozitului în ambele
        //   programe, dar programul vechi trecea în E3_13 doar sindicatul;
        // - ±1 leu la contribuții, bază și sumă încasată: CAS-ul pe concediile medicale, rotunjit acum o singură dată;
        // - baza și impozitul în afara funcției de bază: reținerile deductibile se scad doar la funcția de bază (art. 78 CF).
        var vechiA = Tabel("ASIGURATA.DBF").Select(r => N(r, "ASIG_ID")).ToHashSet();
        var dupaMarca = asigurati.ToDictionary(a => a.Marci[0]);
        decimal cotaImpozit = Golden.DateSauSari().Conversie.Parametri.Fiscal.GrilaImpozit.Max(t => t.Procent);
        bool ImpozitDinDeduceri(AsiguratD112 a, decimal dImpozit)
        {
            decimal nededuse = a.Marci.Sum(m => Golden.DeduceriInAfaraFunctieiDeBaza(Rezultate[m]));
            return nededuse > 0 && dImpozit >= 0 && Math.Abs(dImpozit - nededuse * cotaImpozit) < 1;
        }
        bool Explicata(Diferenta d)
        {
            var a = dupaMarca[d.Marca];
            decimal deductibile = a.Marci.Sum(m => Rezultate[m].Contributii.RetinereSmsr + Rezultate[m].Contributii.RetinereFsmapr);
            return d.Camp switch
            {
                "E3_1 = A" => d.Vechi == 1 && a.A is null && vechiA.Contains(idDupaMarca[d.Marca]),
                "E3_13" or "E1_5" => deductibile > 0 && d.Nou - d.Vechi == deductibile,
                "E3_9" or "E1_2" => a.B?.B3 is not null && d.Nou - d.Vechi == -1,
                "E3_14" or "E3_16" or "E1_6" when a.B?.B3 is not null && d.Nou - d.Vechi == 1 => true,
                "E3_14" or "E2_3" => d.Nou - d.Vechi == a.Marci.Sum(m => Golden.DeduceriInAfaraFunctieiDeBaza(Rezultate[m])) && d.Nou > d.Vechi,
                // Auditul, T1: impozitul crește cu baza în plus înmulțită cu cota (±1 leu din rotunjire), iar suma încasată
                // scade exact cu cât a crescut impozitul; nu „orice diferență cel mult cât toată reținerea”.
                "E3_15" or "E2_4" => ImpozitDinDeduceri(a, d.Nou - d.Vechi),
                "E3_16" => diferente.Where(x => x.Marca == d.Marca && x.Camp == "E3_15").Sum(x => x.Nou - x.Vechi) is var dImp
                    && ImpozitDinDeduceri(a, dImp) && d.Nou - d.Vechi == -dImp,
                _ => false,
            };
        }
        var explicate = diferente.Where(Explicata).ToList();
        var neexplicate = diferente.Except(explicate).ToList();
        iesire.WriteLine($"Asigurați comparați: {comparati}");
        iesire.WriteLine("Diferențe explicate:");
        iesire.WriteLine(Golden.Raport(explicate, comparati));
        iesire.WriteLine("Diferențe neexplicate:");
        iesire.WriteLine(Golden.Raport(neexplicate, comparati));
        Assert.True(comparati > 0);
        Assert.Empty(neexplicate);
    }

    [Fact]
    public void Partea_angajatorului_ca_in_D112_veche()
    {
        Golden.DateSauSari();
        var (asigurati, parametri, dosar) = Calcul.Value;
        var ang = CalculD112.Angajator(asigurati, parametri);
        DbfRand? Rand(string nume) => File.Exists(Path.Combine(dosar, nume)) ? DbfTabel.Citeste(Path.Combine(dosar, nume)).Randuri.FirstOrDefault() : null;
        var vechi = new Dictionary<string, decimal>();
        foreach (var r in DbfTabel.Citeste(Path.Combine(dosar, "ANGAJATORA.DBF")).Randuri)
        {
            vechi[$"A_datorat {N(r, "A_CODOBLIG")}"] = N(r, "A_DATORAT");
        }
        vechi["totalPlata_A"] = N(Rand("ANGAJATOR.DBF")!, "TOTALPLATA");
        foreach (var (tabel, campuri) in new[]
        {
            ("ANGAJATORB.DBF", new[] { "B_CNP", "B_SANATATE", "B_PENSIE", "B_SAL", "B_BRUTSALA" }),
            ("ANGAJATORC1.DBF", new[] { "C1_11", "C1_12", "C1_21", "C1_22", "C1_31", "C1_32", "C1_T1", "C1_T2", "C1_T3", "C1_7" }),
            ("ANGAJATORC2.DBF", new[] { "C2_11", "C2_12", "C2_13", "C2_14", "C2_15", "C2_16", "C2_111", "C2_121", "C2_131", "C2_141",
                "C2_142", "C2_143", "C2_144", "C2_145", "C2_146", "C2_21", "C2_31", "C2_41", "C2_42", "C2_44", "C2_46", "C2_51", "C2_T6", "C2_10", "C2_140" }),
            ("ANGAJATORC3.DBF", new[] { "C3_11", "C3_12", "C3_13", "C3_14", "C3_TOTAL", "C3_SUMA" }),
            ("ANGAJATORC4.DBF", new[] { "C4_BAZA", "C4_CT" }),
            ("ANGAJATORF1.DBF", new[] { "F1_SUMA", "F1_DEPLATA" }),
        })
        {
            var r = Rand(tabel);
            foreach (var c in campuri)
            {
                vechi[c] = r is null ? 0 : N(r, c);
            }
        }
        var c2 = ang.C2;
        var c3 = ang.C3;
        var nou = new Dictionary<string, decimal>
        {
            ["totalPlata_A"] = ang.TotalPlata_A,
            ["B_CNP"] = ang.B.B_cnp, ["B_SANATATE"] = ang.B.B_sanatate, ["B_PENSIE"] = ang.B.B_pensie, ["B_SAL"] = ang.B.B_sal,
            ["B_BRUTSALA"] = ang.B.B_brutSalarii,
            ["C1_11"] = ang.C1?.C1_11 ?? 0, ["C1_12"] = ang.C1?.C1_12 ?? 0, ["C1_21"] = ang.C1?.C1_21 ?? 0, ["C1_22"] = ang.C1?.C1_22 ?? 0,
            ["C1_31"] = ang.C1?.C1_31 ?? 0, ["C1_32"] = ang.C1?.C1_32 ?? 0, ["C1_T1"] = ang.C1?.C1_T1 ?? 0, ["C1_T2"] = ang.C1?.C1_T2 ?? 0,
            ["C1_T3"] = ang.C1?.C1_T3 ?? 0, ["C1_7"] = ang.C1?.C1_7 ?? 0,
            ["C2_11"] = c2?.Rd1.Cazuri ?? 0, ["C2_12"] = c2?.Rd1.Zile ?? 0, ["C2_13"] = c2?.Rd1.ZileAngajator ?? 0, ["C2_14"] = c2?.Rd1.ZileFnuass ?? 0,
            ["C2_15"] = c2?.Rd1.SumaAngajator ?? 0, ["C2_16"] = c2?.Rd1.SumaFnuass ?? 0, ["C2_111"] = c2?.Rd1_1.Cazuri ?? 0,
            ["C2_121"] = c2?.Rd1_2.Cazuri ?? 0, ["C2_131"] = c2?.Rd1_3.Cazuri ?? 0, ["C2_141"] = c2?.Rd1_4.Cazuri ?? 0,
            ["C2_142"] = c2?.Rd1_4.Zile ?? 0, ["C2_143"] = c2?.Rd1_4.ZileAngajator ?? 0, ["C2_144"] = c2?.Rd1_4.ZileFnuass ?? 0,
            ["C2_145"] = c2?.Rd1_4.SumaAngajator ?? 0, ["C2_146"] = c2?.Rd1_4.SumaFnuass ?? 0,
            ["C2_21"] = c2?.Rd2.Cazuri ?? 0, ["C2_31"] = c2?.Rd3.Cazuri ?? 0, ["C2_41"] = c2?.Rd4.Cazuri ?? 0, ["C2_42"] = c2?.Rd4.Zile ?? 0,
            ["C2_44"] = c2?.Rd4.ZileFnuass ?? 0, ["C2_46"] = c2?.Rd4.SumaFnuass ?? 0, ["C2_51"] = c2?.Rd5.Cazuri ?? 0,
            ["C2_T6"] = c2?.C2_T6 ?? 0, ["C2_10"] = c2?.C2_10 ?? 0, ["C2_140"] = c2?.C2_140 ?? 0,
            ["C3_11"] = c3?.Rd1.Cazuri ?? 0, ["C3_12"] = c3?.Rd1.Zile ?? 0, ["C3_13"] = c3?.Rd1.SumaTotala ?? 0, ["C3_14"] = c3?.Rd1.SumaBas ?? 0,
            ["C3_TOTAL"] = c3?.C3_total ?? 0, ["C3_SUMA"] = c3?.C3_suma ?? 0,
            ["C4_BAZA"] = ang.C4.C4_baza, ["C4_CT"] = ang.C4.C4_ct,
            ["F1_SUMA"] = ang.F1?.F1_suma ?? 0, ["F1_DEPLATA"] = ang.F1?.F1_deplata ?? 0,
        };
        foreach (var o in ang.A)
        {
            nou[$"A_datorat {o.A_codOblig}"] = o.A_datorat;
        }
        var diferente = vechi.Keys.Union(nou.Keys)
            .Select(camp => new Diferenta(0, camp, vechi.GetValueOrDefault(camp), nou.GetValueOrDefault(camp)))
            .Where(d => d.Vechi != d.Nou)
            .ToList();

        // Diferențele asiguraților care ajung în totaluri (fiecare e explicată la secțiunea ei):
        // - impozitul: reținerile deductibile (SMSR, FSMAPR) se scad doar la funcția de bază (art. 78 CF);
        // - CAS-ul asiguraților: CAS-ul pe concediile medicale, rotunjit acum o singură dată (±1 leu de persoană);
        // - asigurați la șomaj: cel în concediu medical toată luna rămâne asigurat;
        // - salariați: cei cu contractul suspendat toată luna se declară în continuare (programul vechi nu-i declara).
        // Câmpuri pe care programul vechi nu le completa (0): B_sanatate (toți salariații sunt asigurați pentru concedii)
        // și B_brutSalarii (fondul de salarii brute).
        List<DbfRand> Tabel(string nume) => DbfTabel.Citeste(Path.Combine(dosar, nume)).Randuri.ToList();
        var idDupaMarca = Tabel("ASIGURAT.DBF").ToDictionary(r => (long)N(r, "IDASIG"), r => N(r, "ASIG_ID"));
        var impozitVechi = Tabel("ASIGURATE3.DBF").GroupBy(r => N(r, "ASIG_ID")).ToDictionary(g => g.Key, g => g.Sum(r => N(r, "E3_15")));
        var casVechi = Tabel("ASIGURATA.DBF").Select(r => (Id: N(r, "ASIG_ID"), Cas: N(r, "A_14")))
            .Concat(Tabel("ASIGURATB4.DBF").Select(r => (Id: N(r, "ASIG_ID"), Cas: N(r, "B4_8"))))
            .ToDictionary(x => x.Id, x => x.Cas);
        var somajVechi = Tabel("ASIGURAT.DBF").ToDictionary(r => N(r, "ASIG_ID"), r => N(r, "ASIGSO"));
        decimal DeLa(Func<AsiguratD112, bool> cine, Func<AsiguratD112, decimal, decimal> diferenta) => asigurati
            .Where(a => idDupaMarca.ContainsKey(a.Marci[0]) && cine(a))
            .Sum(a => diferenta(a, idDupaMarca[a.Marci[0]]));
        decimal dImpozit = DeLa(a => a.Marci.Sum(m => Golden.DeduceriInAfaraFunctieiDeBaza(Rezultate[m])) > 0,
            (a, id) => a.E3.Sum(e => e.E3_15) - impozitVechi.GetValueOrDefault(id));
        decimal dCas = DeLa(a => a.B?.B3 is not null, (a, id) => (a.A?.A_14 ?? a.B!.B4.B4_8) - casVechi.GetValueOrDefault(id));
        decimal dSomaj = DeLa(a => a.MotiveB.Contains(MotivSectiuneB.ConcediuMedical),
            (a, id) => (a.AsigSO == 1 ? 1 : 0) - (somajVechi[id] == 1 ? 1 : 0));
        int suspendatiInPlus = asigurati.Count(a => !idDupaMarca.ContainsKey(a.Marci[0]) && a.MotiveB.Contains(MotivSectiuneB.SuspendatToataLuna));
        bool Explicata(Diferenta d) => d.Camp switch
        {
            "A_datorat 602" or "F1_SUMA" or "F1_DEPLATA" => dImpozit != 0 && d.Nou - d.Vechi == dImpozit,
            "A_datorat 412" => dCas != 0 && d.Nou - d.Vechi == dCas,
            "totalPlata_A" => d.Nou - d.Vechi == dImpozit + dCas,
            "B_CNP" => dSomaj != 0 && d.Nou - d.Vechi == dSomaj,
            "B_SAL" => d.Nou - d.Vechi == suspendatiInPlus,
            "B_SANATATE" => d.Vechi == 0 && d.Nou == asigurati.Count,
            "B_BRUTSALA" => d.Vechi == 0 && d.Nou > 0,
            _ => false,
        };
        var explicate = diferente.Where(Explicata).ToList();
        var neexplicate = diferente.Except(explicate).ToList();
        iesire.WriteLine($"Câmpuri comparate: {vechi.Keys.Union(nou.Keys).Count()}");
        iesire.WriteLine("Diferențe explicate:");
        explicate.ForEach(d => iesire.WriteLine($"  {d.Camp}: vechi {d.Vechi}, nou {d.Nou}"));
        iesire.WriteLine("Diferențe neexplicate:");
        neexplicate.ForEach(d => iesire.WriteLine($"  {d.Camp}: vechi {d.Vechi}, nou {d.Nou}"));
        Assert.Empty(neexplicate);
    }

    [Fact]
    public void Fisierul_XML_trece_schema_ANAF()
    {
        Golden.DateSauSari();
        var (asigurati, parametri, _) = Calcul.Value;
        var declaratie = new DeclaratieD112
        {
            Luna = parametri.Luna,
            NumeDeclar = "POPESCU",
            PrenumeDeclar = "ION",
            FunctieDeclar = "MANAGER",
            Identitate = new IdentitateAngajator { Cif = "4221306", Den = "SPITAL DE TEST", Caen = "8610", CasaAng = "IS", AdrSoc = "Str. Spitalului 1" },
            Angajator = CalculD112.Angajator(asigurati, parametri),
            Asigurati = asigurati,
        };
        var xml = FisierD112.Scrie(declaratie);
        // Pentru verificarea cu programul ANAF (DUKIntegrator): FISIER_D112_GOLDEN = un fișier în afara proiectului.
        if (Environment.GetEnvironmentVariable("FISIER_D112_GOLDEN") is { Length: > 0 } fisier)
        {
            xml.Save(fisier);
        }
        var probleme = FisierD112.VerificaSchema(xml, asigurati);
        foreach (var g in probleme.GroupBy(p => (p.Element, p.Camp, p.AbatereSchema)))
        {
            iesire.WriteLine($"{g.Key.Element}.{g.Key.Camp} (abatere a schemei: {g.Key.AbatereSchema}): {g.Count()}, ex. {g.First()}");
        }
        // CNP-ul copilului din copia pseudonimizată nu e un CNP (vezi Sectiunea_D_ca_in_D112_veche).
        Assert.DoesNotContain(probleme, p => !p.AbatereSchema && !(p.Element == "asiguratD" && p.Camp == "D_8"));
    }

    [Fact]
    public void Cifrele_trec_verificarile_ANAF()
    {
        Golden.DateSauSari();
        var (asigurati, parametri, _) = Calcul.Value;
        var greseli = asigurati.SelectMany(a => VerificareD112.Verifica(a, parametri))
            .Concat(VerificareD112.VerificaAngajator(CalculD112.Angajator(asigurati, parametri), asigurati, parametri)).ToList();
        greseli.ForEach(iesire.WriteLine);
        // Explicate de copia pseudonimizată (vezi Sectiunea_D_ca_in_D112_veche): continuările fără certificatul inițial
        // și CNP-ul copilului, care nici în datele vechi nu era un CNP.
        greseli.RemoveAll(g => g.Contains("(Data_CMI)", StringComparison.Ordinal) || g.Contains("CNP-ul corect al copilului", StringComparison.Ordinal));
        Assert.Empty(greseli);
    }
}
