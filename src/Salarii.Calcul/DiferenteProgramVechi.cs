namespace Salarii.Calcul;

/// <summary>Sumele unui angajat comparate la prima lună de verificare (ce s-a plătit înainte, față de calculul nou).</summary>
public enum SumaComparata
{
    VenitBrut,
    Cas,
    Cass,
    Impozit,
    Retineri,
    DePlata,
}

/// <summary>
/// O greșeală cunoscută a programului vechi, corectată după lege, care explică o diferență: cu cât schimbă fiecare sumă
/// (acum − înainte, cu semn), cu o toleranță de rotunjire în lei.
/// </summary>
public sealed record ExplicatieDiferenta(string Text, IReadOnlyDictionary<SumaComparata, decimal> Efect, decimal Toleranta = 1)
{
    public IEnumerable<SumaComparata> Sume => Efect.Keys;
}

/// <summary>Ce mai trebuie, în afara rezultatului nou, ca să se recunoască greșelile programului vechi.</summary>
/// <param name="SindicatVechi">Cotizația de sindicat calculată de programul vechi (R_SINDIC).</param>
/// <param name="DeducereVeche">Deducerea personală calculată de programul vechi (DEDPERS).</param>
/// <param name="FormulaSindicatCuSalariulZilelor">Formula sindicatului angajatului folosește SalBazaZl.</param>
/// <param name="PersoaneIntretinere">Persoanele în întreținere (greșeala grilei era doar la una), dacă se știu.</param>
public sealed record DateProgramVechi(decimal? SindicatVechi, decimal? DeducereVeche, bool FormulaSindicatCuSalariulZilelor,
    int? PersoaneIntretinere = null);

/// <summary>
/// Diferențele explicate dintre programul vechi și cel nou: locurile unde programul vechi greșea față de lege (lista din
/// CLAUDE.md, „Greșeli cunoscute în programul vechi”), recunoscute pe angajat din rezultatul calculului nou. Folosite de
/// raportul primei luni și de testele golden. Fiecare explicație spune diferența AȘTEPTATĂ, cu semn, pe fiecare sumă; o
/// diferență se socotește explicată doar dacă e aceea, cu cel mult rotunjirile (auditul, T1 și anexa 02, constatarea 6).
/// </summary>
public static class DiferenteProgramVechi
{
    public const string TextCasCm = "CAS-ul pe concediile medicale: programul vechi îl rotunjea pe fiecare certificat; legea cere o singură " +
        "rotunjire, pe suma lunii.";
    public const string TextDeduceri = "Cotizația de sindicat și reținerile deductibile se scad din baza impozitului doar la funcția de bază " +
        "(art. 78 alin. 2 din Codul fiscal); programul vechi le scădea la orice contract.";
    public const string TextSindicat = "Cotizația de sindicat: la angajații cu concediu de odihnă, programul vechi o calcula din salariul de " +
        "acum 3 luni; programul nou folosește salariul lunii.";
    public const string TextDeducere = "Deducerea personală: grila programului vechi avea o valoare greșită pentru o persoană în întreținere " +
        "(0,12% în loc de 12% și 0,07% în loc de 7% din salariul minim); programul nou folosește valorile din lege.";
    public const string TextGarzi = "Gărzile: la o schimbare de salariu în timpul lunii, programul vechi le aduna de două ori în venitul " +
        "brut; programul nou le numără o singură dată.";

    /// <summary>Greșelile programului vechi care se recunosc la acest angajat (lista goală = niciuna).</summary>
    public static List<ExplicatieDiferenta> Explicatii(RezultatCalcul r, ParametriFiscali fisc, DateProgramVechi vechi)
    {
        var lista = new List<ExplicatieDiferenta>();
        decimal cota = fisc.GrilaImpozit.Count == 0 ? 0 : fisc.GrilaImpozit.Max(t => t.Procent);
        decimal Impozit(decimal baza) => Rotunjire.LaLeu(baza * cota);

        // CAS-ul pe concediile medicale: programul vechi lua `dif` în plus (sau în minus); baza impozitului crește cu el.
        decimal dif = RotunjireCasCm(r, fisc.ProcentCas);
        if (dif != 0)
        {
            lista.Add(new(TextCasCm, new Dictionary<SumaComparata, decimal>
            {
                [SumaComparata.Cas] = -dif, [SumaComparata.Impozit] = Impozit(dif), [SumaComparata.DePlata] = dif - Impozit(dif),
            }));
        }
        // Deducerile scăzute în plus de programul vechi: baza impozitului e acum mai mare cu ele.
        decimal nededuse = DeduceriInAfaraFunctieiDeBaza(r);
        if (nededuse != 0)
        {
            lista.Add(new(TextDeduceri, new Dictionary<SumaComparata, decimal>
            {
                [SumaComparata.Impozit] = Impozit(nededuse), [SumaComparata.DePlata] = -Impozit(nededuse),
            }));
        }
        if (vechi.SindicatVechi is { } sv && sv != r.Contributii.Sindicat && SindicatDinIstoric(r, vechi.FormulaSindicatCuSalariulZilelor))
        {
            decimal d = r.Contributii.Sindicat - sv;
            lista.Add(new(TextSindicat, new Dictionary<SumaComparata, decimal>
            {
                [SumaComparata.Retineri] = d, [SumaComparata.DePlata] = -d,
            }, 0));
        }
        // Grila deducerii: la o persoană în întreținere, 0,12% în loc de 12% (sau 0,07% în loc de 7%) din salariul minim. Se
        // recunoaște după diferența exactă de deducere, nu după tranșa venitului (venitul grilei poate cuprinde hrana).
        if (vechi.DeducereVeche is { } dv && vechi.PersoaneIntretinere is null or 1
            && r.Contributii.DeducerePersonala - dv is var dd && dd > 0 && GreselileGrilei(fisc.SalariuMinim).Contains(dd))
        {
            lista.Add(new(TextDeducere, new Dictionary<SumaComparata, decimal>
            {
                [SumaComparata.Impozit] = -Impozit(dd), [SumaComparata.DePlata] = Impozit(dd),
            }));
        }
        // Gărzile numărate de două ori: brutul vechi avea `g` în plus, deci și contribuțiile și impozitul pe ele.
        decimal g = GarziDublate(r);
        if (g != 0)
        {
            decimal cas = Rotunjire.LaLeu(g * fisc.ProcentCas / 100), cass = Rotunjire.LaLeu(g * fisc.ProcentCass / 100);
            decimal imp = Impozit(g - cas - cass);
            lista.Add(new(TextGarzi, new Dictionary<SumaComparata, decimal>
            {
                [SumaComparata.VenitBrut] = -g, [SumaComparata.Cas] = -cas, [SumaComparata.Cass] = -cass,
                [SumaComparata.Impozit] = -imp, [SumaComparata.DePlata] = -(g - cas - cass - imp),
            }, 3));
        }
        return lista;
    }

    /// <summary>
    /// Explicațiile care acoperă diferența unei sume (acum − înainte): cele care schimbă suma, dacă împreună dau chiar
    /// diferența, cu semn, cel mult cu rotunjirile lor (altfel lista e goală și diferența rămâne neexplicată).
    /// </summary>
    public static List<ExplicatieDiferenta> Acopera(IEnumerable<ExplicatieDiferenta> explicatii, SumaComparata suma, decimal diferenta)
    {
        var potrivite = explicatii.Where(e => e.Efect.ContainsKey(suma)).ToList();
        if (potrivite.Count == 0)
        {
            return [];
        }
        decimal asteptat = potrivite.Sum(e => e.Efect[suma]);
        return Math.Abs(diferenta - asteptat) <= potrivite.Sum(e => e.Toleranta) ? potrivite : [];
    }

    /// <summary>Cu cât era mai mică deducerea veche în cele două tranșe greșite (12% față de 0,12%, 7% față de 0,07%).</summary>
    private static decimal[] GreselileGrilei(decimal salariuMinim) =>
    [
        decimal.Truncate(salariuMinim * 12 / 100) - decimal.Truncate(salariuMinim * 0.12m / 100),
        decimal.Truncate(salariuMinim * 7 / 100) - decimal.Truncate(salariuMinim * 0.07m / 100),
    ];

    /// <summary>
    /// Programul vechi calcula CAS-ul pe concediile medicale pe fiecare certificat, rotunjit pe certificat; legea (cota
    /// aplicată bazei lunare) și D112 (B4_8 = ROUND(B4_7 × 25%)) cer o singură rotunjire, pe suma indemnizațiilor. Întoarce
    /// cât ar fi ieșit în plus (sau în minus) cu rotunjirea veche.
    /// </summary>
    public static decimal RotunjireCasCm(RezultatCalcul r, decimal procentCas)
    {
        var baze = r.ConcediiMedicale.Where(c => !CalculSalariu.EsteAccidentDeMunca(c.CodIndemnizatie))
            .Select(c => c.SumaIndemnizatieAngajator + c.SumaIndemnizatieBuget + c.SumaIndemnizatieFaambp).ToList();
        return baze.Sum(b => Rotunjire.LaLeu(b * procentCas / 100)) - Rotunjire.LaLeu(baze.Sum() * procentCas / 100);
    }

    /// <summary>
    /// Programul vechi scădea din baza impozitului sindicatul și reținerile deductibile (SMSR, FSMAPR) la orice contract;
    /// Codul fiscal (art. 78 alin. 2) le permite doar la funcția de bază. Întoarce cât a scăzut programul vechi în plus
    /// (0 la funcția de bază).
    /// </summary>
    public static decimal DeduceriInAfaraFunctieiDeBaza(RezultatCalcul r) =>
        r.Contributii.AlteDeduceri == 0 ? r.Contributii.RetinereSmsr + r.Contributii.RetinereFsmapr : 0;

    /// <summary>
    /// La angajații cu concediu de odihnă sau evenimente, programul vechi lăsa în SalBazaZl salariul de acum 3 luni (de la
    /// media concediului), iar formula sindicatului care folosește SalBazaZl îl lua pe acela.
    /// </summary>
    public static bool SindicatDinIstoric(RezultatCalcul r, bool formulaCuSalariulZilelor) =>
        formulaCuSalariulZilelor && r.ZileConcediuOdihna + r.ZileEvenimente != 0;

    /// <summary>
    /// La o schimbare de salariu în timpul lunii, programul vechi scria totalul gărzilor și pe prima perioadă, deci gărzile
    /// de după schimbare intrau de două ori în venitul brut. Întoarce cât adăuga în plus.
    /// </summary>
    public static decimal GarziDublate(RezultatCalcul r) => r.SubPerioade.Skip(1).Sum(p => p.Garzi);
}
