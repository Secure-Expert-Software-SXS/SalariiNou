namespace Salarii.Calcul.D112;

/// <summary>
/// Partea angajatorului din D112 (elementul <c>angajator</c>), cu cifrele care se calculează din asigurați: obligațiile de
/// plată (A), indicatorii (B), CAS-ul pe condiții de muncă (C1), indemnizațiile de concediu medical (C2), accidentele
/// de muncă (C3), CAM (C4) și impozitul pe sediul principal (F1). Datele de identificare (CUI, CAEN, adresă, casa de
/// sănătate) vin din setările spitalului la scrierea fișierului.
/// Nu se completează: C5 (facilități în construcții), D și E1–E3 (doar pentru asigurații din secțiunea C, pe care
/// spitalul nu-i are), E4 (ajutoarele de deces, desființat), F2 (sedii secundare).
/// </summary>
public sealed record AngajatorD112
{
    /// <summary>Obligațiile de plată, câte un rând pe cod (în ordinea Nomenclatorului 3); doar cele datorate.</summary>
    public required IReadOnlyList<ObligatieD112> A { get; init; }
    /// <summary>Totalul obligațiilor de plată: suma A_plata.</summary>
    public required decimal TotalPlata_A { get; init; }
    /// <summary>Datorează CAM: 1 = da, 0 = nu.</summary>
    public required int DatCAM { get; init; }
    public required AngajatorB B { get; init; }
    /// <summary>Lipsește când nu există nicio bază CAS.</summary>
    public AngajatorC1? C1 { get; init; }
    /// <summary>Doar când există certificate medicale în secțiunea D.</summary>
    public AngajatorC2? C2 { get; init; }
    /// <summary>Doar când există concedii pentru accident de muncă sau boală profesională.</summary>
    public AngajatorC3? C3 { get; init; }
    public required AngajatorC4 C4 { get; init; }
    /// <summary>Impozitul pe venit al sediului principal; lipsește când nu e impozit.</summary>
    public AngajatorF1? F1 { get; init; }
}

/// <summary>O obligație de plată (<c>angajatorA</c>): datorat − deductibil − scutit = de plată.</summary>
public sealed record ObligatieD112
{
    public required string A_codOblig { get; init; }
    public required string A_codBugetar { get; init; }
    public required decimal A_datorat { get; init; }
    public decimal A_deductibil { get; init; }
    public decimal A_scutit { get; init; }
    public decimal A_plata => A_datorat - A_deductibil - A_scutit;
}

/// <summary>Indicatorii angajatorului (<c>angajatorB</c>); numerele sunt de persoane (CNP-uri), nu de contracte.</summary>
public sealed record AngajatorB
{
    /// <summary>Asigurați la șomaj (asigSO = 1), fără pensionari.</summary>
    public required int B_cnp { get; init; }
    /// <summary>Asigurați pentru concedii și indemnizații (asigCI = 1).</summary>
    public required int B_sanatate { get; init; }
    /// <summary>Asigurați care datorează CAS (A_14 &gt; 0 sau B4_8 &gt; 0).</summary>
    public required int B_pensie { get; init; }
    /// <summary>Numărul de salariați.</summary>
    public required int B_sal { get; init; }
    /// <summary>Fondul de salarii brute: bazele CASS (A_11, B4_5) plus indemnizațiile de accident de muncă plătite de spital.</summary>
    public required decimal B_brutSalarii { get; init; }
}

/// <summary>
/// Veniturile și bazele CAS pe condiții de muncă și CAS-ul datorat de spital pentru condiții deosebite și speciale
/// (<c>angajatorC1</c>). Scutirile (C1_13, C1_23, C1_33, C1_T) și C1_5 sunt 0: motivele lor s-au desființat.
/// </summary>
public sealed record AngajatorC1
{
    /// <summary>Venitul realizat (bază CAS + suma netaxabilă) și baza CAS pe indemnizațiile de concediu medical, pe condiții.</summary>
    public required decimal C1_11 { get; init; }
    public required decimal C1_12 { get; init; }
    public required decimal C1_21 { get; init; }
    public required decimal C1_22 { get; init; }
    public required decimal C1_31 { get; init; }
    public required decimal C1_32 { get; init; }
    public decimal C1_13 => 0;
    public decimal C1_23 => 0;
    public decimal C1_33 => 0;
    public decimal C1_T1 => C1_11 + C1_21 + C1_31;
    public decimal C1_T2 => C1_12 + C1_22 + C1_32;
    public decimal C1_T => 0;
    /// <summary>CAS datorat de angajator pentru condiții deosebite și speciale (fără sumele netaxabile).</summary>
    public required decimal C1_T3 { get; init; }
    public decimal C1_5 => 0;
    /// <summary>Suma de recuperat de la casa de pensii pentru accidentele de muncă (= C3_suma).</summary>
    public decimal C1_7 { get; init; }
}

/// <summary>Un rând de concedii medicale: cazuri, zile și sume (din secțiunea D a asiguraților).</summary>
public sealed record RandConcediu
{
    public static readonly RandConcediu Gol = new();
    /// <summary>Numărul de certificate.</summary>
    public int Cazuri { get; init; }
    /// <summary>Zilele de prestații plătite (D_16), din care de angajator (D_14) și din FNUASS (D_15).</summary>
    public int Zile { get; init; }
    public int ZileAngajator { get; init; }
    public int ZileFnuass { get; init; }
    /// <summary>Sumele suportate de angajator (D_20) și din FNUASS (D_21).</summary>
    public decimal SumaAngajator { get; init; }
    public decimal SumaFnuass { get; init; }
}

/// <summary>
/// Indemnizațiile de concediu medical pe tipuri (<c>angajatorC2</c>). Rândurile și câmpurile lor:
/// Rd1 boală (C2_11–C2_16), Rd1.1 boli infectocontagioase cu izolare (C2_111–C2_116), Rd1.2–Rd1.4 boala obișnuită la
/// 55%, 65%, 75% (C2_121–126, C2_131–136, C2_141–146), Rd2 prevenire (C2_21–C2_26), Rd2.2 carantină (C2_211–C2_216),
/// Rd3 sarcină și lăuzie (C2_31, 32, 34, 36), Rd4 îngrijirea copilului bolnav (C2_41, 42, 44, 46), Rd4.1 însoțirea
/// copilului cu handicap (C2_41a, 42a, 44a, 46a), Rd5 risc maternal (C2_51, 52, 54, 56). În fiecare rând: cazuri,
/// zile, zile angajator, zile FNUASS, sumă angajator, sumă FNUASS (la Rd3–Rd5 doar cazuri, zile, zile și sumă FNUASS).
/// </summary>
public sealed record AngajatorC2
{
    public required RandConcediu Rd1 { get; init; }
    public required RandConcediu Rd1_1 { get; init; }
    public required RandConcediu Rd1_2 { get; init; }
    public required RandConcediu Rd1_3 { get; init; }
    public required RandConcediu Rd1_4 { get; init; }
    /// <summary>Diferențele recalculate pentru luna anterioară (D_20a, D_21a), din 07/2026.</summary>
    public required decimal C2_155 { get; init; }
    public required decimal C2_156 { get; init; }
    public required RandConcediu Rd2 { get; init; }
    public required RandConcediu Rd2_2 { get; init; }
    public required RandConcediu Rd3 { get; init; }
    public required RandConcediu Rd4 { get; init; }
    public required RandConcediu Rd4_1 { get; init; }
    public required RandConcediu Rd5 { get; init; }
    /// <summary>Totalul suportat din FNUASS: C2_16 + C2_26 + C2_36 + C2_46 + C2_56 + C2_46a; C2_10 și C2_140 sunt egale cu el.</summary>
    public decimal C2_T6 => Rd1.SumaFnuass + Rd2.SumaFnuass + Rd3.SumaFnuass + Rd4.SumaFnuass + Rd5.SumaFnuass + Rd4_1.SumaFnuass;
    public decimal C2_10 => C2_T6;
    public decimal C2_140 => C2_10;
}

/// <summary>Un rând de accidente de muncă: cazuri, zile, suma totală și suma suportată din bugetul de accidente (BAS).</summary>
public sealed record RandAccident
{
    public static readonly RandAccident Gol = new();
    public int Cazuri { get; init; }
    public int Zile { get; init; }
    public decimal SumaTotala { get; init; }
    public decimal SumaBas { get; init; }
}

/// <summary>
/// Indemnizațiile pentru accidente de muncă și boli profesionale (<c>angajatorC3</c>): Rd1 incapacitate temporară
/// (C3_11–C3_14); Rd2–Rd4 (trecere la alt loc de muncă, reducerea timpului de lucru, cursuri) nu apar la spital.
/// </summary>
public sealed record AngajatorC3
{
    public required RandAccident Rd1 { get; init; }
    public RandAccident Rd2 { get; init; } = RandAccident.Gol;
    public RandAccident Rd3 { get; init; } = RandAccident.Gol;
    public RandAccident Rd4 { get; init; } = RandAccident.Gol;
    public decimal C3_total => Rd1.SumaTotala + Rd2.SumaTotala + Rd3.SumaTotala + Rd4.SumaTotala;
    public decimal C3_suma => Rd1.SumaBas + Rd2.SumaBas + Rd3.SumaBas + Rd4.SumaBas;
}

/// <summary>Contribuția asiguratorie pentru muncă (<c>angajatorC4</c>).</summary>
public sealed record AngajatorC4
{
    public required decimal C4_baza { get; init; }
    public required decimal C4_ct { get; init; }
}

/// <summary>Impozitul pe venit al sediului principal (<c>angajatorF1</c>).</summary>
public sealed record AngajatorF1
{
    public required decimal F1_suma { get; init; }
    /// <summary>Suma distribuită (3,5%, formularul 230) și cea scutită (construcții, agricultură, IT): 0 la spital.</summary>
    public decimal F1_suma_ded { get; init; }
    public decimal F1_suma_scut { get; init; }
    public decimal F1_deplata => F1_suma - F1_suma_ded - F1_suma_scut;
}
