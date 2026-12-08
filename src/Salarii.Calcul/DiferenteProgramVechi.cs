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
/// O greșeală cunoscută a programului vechi, corectată după lege, care explică o diferență: ce sume schimbă și cu cât
/// cel mult (în lei, în plus sau în minus).
/// </summary>
public sealed record ExplicatieDiferenta(string Text, decimal Marja, IReadOnlySet<SumaComparata> Sume);

/// <summary>Ce mai trebuie, în afara rezultatului nou, ca să se recunoască greșelile programului vechi.</summary>
/// <param name="SindicatVechi">Cotizația de sindicat calculată de programul vechi (R_SINDIC).</param>
/// <param name="DeducereVeche">Deducerea personală calculată de programul vechi (DEDPERS).</param>
/// <param name="FormulaSindicatCuSalariulZilelor">Formula sindicatului angajatului folosește SalBazaZl.</param>
public sealed record DateProgramVechi(decimal? SindicatVechi, decimal? DeducereVeche, bool FormulaSindicatCuSalariulZilelor);

/// <summary>
/// Diferențele explicate dintre programul vechi și cel nou: locurile unde programul vechi greșea față de lege (lista din
/// CLAUDE.md, „Greșeli cunoscute în programul vechi”), recunoscute pe angajat din rezultatul calculului nou. Folosite de
/// raportul primei luni și de testele golden.
/// </summary>
public static class DiferenteProgramVechi
{
    private static readonly HashSet<SumaComparata> Impozitul = [SumaComparata.Impozit, SumaComparata.DePlata];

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
    public static List<ExplicatieDiferenta> Explicatii(RezultatCalcul r, decimal procentCas, decimal salariuMinim, DateProgramVechi vechi)
    {
        var lista = new List<ExplicatieDiferenta>();
        decimal casCm = Math.Abs(RotunjireCasCm(r, procentCas));
        if (casCm != 0)
        {
            lista.Add(new(TextCasCm, casCm, new HashSet<SumaComparata> { SumaComparata.Cas, SumaComparata.Impozit, SumaComparata.DePlata }));
        }
        decimal nededuse = DeduceriInAfaraFunctieiDeBaza(r);
        if (nededuse != 0)
        {
            lista.Add(new(TextDeduceri, nededuse, Impozitul));
        }
        if (vechi.SindicatVechi is { } sv && sv != r.Contributii.Sindicat && SindicatDinIstoric(r, vechi.FormulaSindicatCuSalariulZilelor))
        {
            lista.Add(new(TextSindicat, Math.Abs(sv - r.Contributii.Sindicat),
                new HashSet<SumaComparata> { SumaComparata.Retineri, SumaComparata.DePlata }));
        }
        if (vechi.DeducereVeche is { } dv && dv < r.Contributii.DeducerePersonala && InTransaGresita(r.VenitBrut, salariuMinim))
        {
            lista.Add(new(TextDeducere, r.Contributii.DeducerePersonala - dv, Impozitul));
        }
        decimal garzi = GarziDublate(r);
        if (garzi != 0)
        {
            lista.Add(new(TextGarzi, Math.Abs(garzi), new HashSet<SumaComparata>
            {
                SumaComparata.VenitBrut, SumaComparata.Cas, SumaComparata.Cass, SumaComparata.Impozit, SumaComparata.DePlata,
            }));
        }
        return lista;
    }

    /// <summary>
    /// Explicațiile care acoperă diferența unei sume: cele care schimbă suma, dacă împreună pot da cel puțin diferența
    /// (altfel lista e goală și diferența rămâne neexplicată).
    /// </summary>
    public static List<ExplicatieDiferenta> Acopera(IEnumerable<ExplicatieDiferenta> explicatii, SumaComparata suma, decimal diferenta)
    {
        var potrivite = explicatii.Where(e => e.Sume.Contains(suma)).ToList();
        return potrivite.Sum(e => e.Marja) >= Math.Abs(diferenta) ? potrivite : [];
    }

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

    /// <summary>Tranșele grilei unde programul vechi greșea procentul pentru o persoană în întreținere (SM+1251 – SM+1300, SM+1751 – SM+1800).</summary>
    public static bool InTransaGresita(decimal venitBrut, decimal salariuMinim) =>
        (venitBrut >= salariuMinim + 1251 && venitBrut <= salariuMinim + 1300)
        || (venitBrut >= salariuMinim + 1751 && venitBrut <= salariuMinim + 1800);

    /// <summary>
    /// La o schimbare de salariu în timpul lunii, programul vechi scria totalul gărzilor și pe prima perioadă, deci gărzile
    /// de după schimbare intrau de două ori în venitul brut. Întoarce cât adăuga în plus.
    /// </summary>
    public static decimal GarziDublate(RezultatCalcul r) => r.SubPerioade.Skip(1).Sum(p => p.Garzi);
}
