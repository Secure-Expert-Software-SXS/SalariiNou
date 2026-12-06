using System.Text;
using Salarii.Calcul;
using Salarii.Import;
using Salarii.Import.Tabele;

namespace Salarii.Teste.Golden;

/// <summary>O valoare calculată de noul motor care diferă de cea salvată de programul vechi.</summary>
public sealed record Diferenta(long Marca, string Camp, decimal Vechi, decimal Nou);

/// <summary>Rezultatele calculului lunii: perechi (fișa veche, rezultatul nou) și mărcile care n-au putut fi calculate.</summary>
public sealed record LunaCalculata(int TotalActivi, IReadOnlyList<(Fispers Fisa, RezultatCalcul Rezultat)> Rezultate,
    IReadOnlyList<string> Erori, IReadOnlyList<ProblemaCalcul> Probleme);

/// <summary>Datele comune testelor golden (copia pseudonimizată, încărcată o singură dată).</summary>
public static class Golden
{
    private static readonly Lazy<(DateLegacy Date, ConversieCalcul Conversie)?> Incarcare = new(() =>
    {
        var dir = CaleDate.Gaseste();
        if (dir is null || !Directory.Exists(dir))
        {
            return null;
        }
        var date = DateLegacy.Incarca(dir);
        return (date, new ConversieCalcul(date));
    });

    public static (DateLegacy Date, ConversieCalcul Conversie) DateSauSari()
    {
        var d = Incarcare.Value;
        Assert.SkipWhen(d is null, "Copia de date (DATA_DIR) nu e disponibilă pe acest calculator.");
        return d!.Value;
    }

    private static readonly Lazy<LunaCalculata> Calcul = new(() =>
    {
        var (date, conversie) = Incarcare.Value!.Value;
        // Programul vechi calculează doar angajații activi (bifa „DOAR Angajatii activi”, implicit pusă);
        // fișele celorlalți păstrează valori vechi și nu sunt rezultate ale lunii.
        var activi = date.Fispers.Where(f => f.ACTIV).ToList();
        // La pseudonimizare numerele de card au fost golite. Dacă nicio fișă nu mai are card, testul presupune că toți
        // angajații au card (în programul vechi restul de plată în numerar e 0 la toți, deci totul s-a plătit pe card).
        bool faraCarduri = date.Fispers.All(f => string.IsNullOrWhiteSpace(f.NRCARD));
        var intrari = activi.Select(f =>
        {
            var intrare = conversie.Intrare(f);
            return faraCarduri ? intrare with { AreCard = true } : intrare;
        });
        var luna = Salarii.Calcul.CalculLuna.Calculeaza(intrari, conversie.Parametri, conversie.CumulPeCnp);
        var fise = activi.ToDictionary(f => f.MARCA);
        var rezultate = luna.Rezultate.Select(r => (fise[r.Marca], r)).ToList();
        var erori = luna.Probleme
            .Where(p => p.Tip == Salarii.Calcul.CalculLuna.Tipuri.Necalculat)
            .Select(p => $"marca {p.Marca}: {p.Mesaj}")
            .ToList();
        return new LunaCalculata(activi.Count, rezultate, erori, luna.Probleme);
    });

    /// <summary>Rezultatele noului motor pentru toți angajații activi din copie (calculate o singură dată).</summary>
    public static LunaCalculata CalculeazaLunaSauSari()
    {
        DateSauSari();
        return Calcul.Value;
    }

    /// <summary>Compară câmpurile alese și verifică că nu sunt diferențe; raportul se scrie în ieșirea testului.</summary>
    public static void VerificaIdentic(ITestOutputHelper iesire, Action<List<Diferenta>, Fispers, RezultatCalcul> compara)
    {
        var calcul = CalculeazaLunaSauSari();
        Assert.NotEmpty(calcul.Rezultate);
        decimal procentCas = DateSauSari().Conversie.Parametri.Fiscal.ProcentCas;
        var diferente = new List<Diferenta>();
        var rotunjire = new List<Diferenta>();
        var deduceri = new List<Diferenta>();
        foreach (var (f, r) in calcul.Rezultate)
        {
            var aici = new List<Diferenta>();
            compara(aici, f, r);
            decimal dif = DiferentaRotunjireCasCm(r, procentCas);
            decimal nededuse = DeduceriInAfaraFunctieiDeBaza(r);
            foreach (var d in aici)
            {
                if (dif != 0 && CampuriRotunjireCasCm.Contains(d.Camp) && Math.Abs(d.Nou - d.Vechi) <= Math.Abs(dif))
                {
                    rotunjire.Add(d);
                }
                else if (nededuse > 0 && CampuriDeduceri.Contains(d.Camp)
                    && (d.Camp == "BAZAIMP" ? d.Nou - d.Vechi == nededuse : Math.Abs(d.Nou - d.Vechi) <= nededuse))
                {
                    deduceri.Add(d);
                }
                else
                {
                    diferente.Add(d);
                }
            }
        }
        if (rotunjire.Count > 0)
        {
            iesire.WriteLine("Diferențe explicate (CAS pe concediile medicale rotunjit o dată, pe suma lunii):");
            iesire.WriteLine(Raport(rotunjire, calcul.TotalActivi));
        }
        if (deduceri.Count > 0)
        {
            iesire.WriteLine("Diferențe explicate (sindicatul și reținerile deductibile se scad doar la funcția de bază, art. 78 CF):");
            iesire.WriteLine(Raport(deduceri, calcul.TotalActivi));
        }
        var raport = Raport(diferente, calcul.TotalActivi);
        iesire.WriteLine(raport);
        foreach (var e in calcul.Erori)
        {
            iesire.WriteLine("Necalculat: " + e);
        }
        Assert.True(diferente.Count == 0 && calcul.Erori.Count == 0,
            raport + (calcul.Erori.Count > 0
                ? $"\n{calcul.Erori.Count} angajați necalculați:\n  " + string.Join("\n  ", calcul.Erori)
                : ""));
    }

    /// <summary>Câmpurile pe care le schimbă baza impozitului.</summary>
    private static readonly HashSet<string> CampuriDeduceri =
        ["BAZAIMP", "IMPOZIT", "SALNETREAL", "DEPLATA", "SUMACARD", "RESTPLATA"];

    /// <summary>
    /// Diferență explicată: programul vechi scădea din baza impozitului sindicatul și reținerile deductibile (SMSR,
    /// FSMAPR) la orice contract; Codul fiscal (art. 78 alin. 2) le permite doar la funcția de bază. Întoarce cât a
    /// scăzut programul vechi în plus (0 la funcția de bază).
    /// </summary>
    public static decimal DeduceriInAfaraFunctieiDeBaza(RezultatCalcul r) =>
        r.Contributii.AlteDeduceri == 0 ? r.Contributii.RetinereSmsr + r.Contributii.RetinereFsmapr : 0;

    /// <summary>Câmpurile pe care le schimbă CAS-ul pe concediile medicale (și ce decurge din el: net, impozit, plată).</summary>
    private static readonly HashSet<string> CampuriRotunjireCasCm =
        ["SUMA5", "CASANG_CM", "VENITNET", "BAZAIMP", "IMPOZIT", "SALNETREAL", "DEPLATA", "SUMACARD", "RESTPLATA"];

    /// <summary>
    /// Diferență explicată: programul vechi calcula CAS-ul pe concediile medicale pe fiecare certificat, rotunjit pe
    /// certificat; legea (cota aplicată bazei lunare) și D112 (B4_8 = ROUND(B4_7 × 25%)) cer o singură rotunjire, pe
    /// suma indemnizațiilor. Întoarce cât ar fi ieșit în plus (sau în minus) cu rotunjirea veche.
    /// </summary>
    public static decimal DiferentaRotunjireCasCm(RezultatCalcul r, decimal procentCas)
    {
        var baze = r.ConcediiMedicale.Where(c => !CalculSalariu.EsteAccidentDeMunca(c.CodIndemnizatie))
            .Select(c => c.SumaIndemnizatieAngajator + c.SumaIndemnizatieBuget + c.SumaIndemnizatieFaambp).ToList();
        return baze.Sum(b => Rotunjire.LaLeu(b * procentCas / 100)) - Rotunjire.LaLeu(baze.Sum() * procentCas / 100);
    }

    /// <summary>
    /// Raport lizibil: câte diferențe are fiecare câmp și primele exemple. Conține doar mărci și sume,
    /// fără nume sau CNP-uri; nu se salvează în git.
    /// </summary>
    public static string Raport(IReadOnlyCollection<Diferenta> diferente, int totalAngajati, int exemplePeCamp = 10)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"{diferente.Select(d => d.Marca).Distinct().Count()} din {totalAngajati} angajați au diferențe.");
        foreach (var g in diferente.GroupBy(d => d.Camp))
        {
            sb.AppendLine($"  {g.Key}: {g.Count()} diferențe");
            foreach (var d in g.Take(exemplePeCamp))
            {
                sb.AppendLine($"      marca {d.Marca}: vechi {d.Vechi}, nou {d.Nou} (dif. {d.Nou - d.Vechi:+0.##;-0.##})");
            }
        }
        return sb.ToString();
    }

    public static void Compara(List<Diferenta> lista, Fispers f, string camp, decimal vechi, decimal nou)
    {
        if (vechi != nou)
        {
            lista.Add(new Diferenta(f.MARCA, camp, vechi, nou));
        }
    }

    /// <summary>
    /// Greșeală cunoscută a programului vechi: dacă angajatul are concediu de odihnă sau evenimente speciale, la
    /// calculul indemnizației din istoric variabila SalBazaZl rămâne cu salariul de acum 3 luni, iar formula
    /// sindicatului care folosește SalBazaZl îl ia pe acela. Noul program folosește salariul lunii curente; diferența
    /// apare doar dacă salariul s-a schimbat (de ex. contract încheiat în cursul lunii).
    /// </summary>
    public static bool SindicatDinIstoric(ConversieCalcul conversie, Fispers f) =>
        f.ORECO + f.ORE_CE != 0
        && conversie.Intrare(f).Sindicat.Formula.Contains("SALBAZAZL", StringComparison.OrdinalIgnoreCase);
}
