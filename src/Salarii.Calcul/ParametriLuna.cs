namespace Salarii.Calcul;

/// <summary>O tranșă din grila sporului de vechime (sporvec), în ordinea din tabel.</summary>
public sealed record TransaVechime(int AniDeLa, int AniPanaLa, decimal Procent)
{
    /// <summary>PROC2009: procentul din grila 2009, inclus în salariul de bază (folosit la avertismentul de vechime).</summary>
    public decimal ProcentInclusInSalariu { get; init; }
    /// <summary>Gradația (funcții de execuție) și gradul (funcții de conducere) corespunzătoare tranșei.</summary>
    public int GradatieId { get; init; }
    public int GradId { get; init; }
}

/// <summary>Plafonarea unui spor (Plafonari + Plafonari_Cataloage): suma maximă pe perioada dată.</summary>
public sealed record PlafonareSpor(long SporId, DateOnly? DeLa, DateOnly? PanaLa, decimal SumaBruta);

/// <summary>Plafonarea sporului de doctorat (setările 153–155).</summary>
public sealed record PlafonareDoctorat(DateOnly DeLa, DateOnly PanaLa, decimal Valoare);

/// <summary>Un rând din CONFCM: cine plătește ziua a N-a a unui concediu medical de tipul dat.</summary>
/// <param name="TipZile">„Lucratoare” sau „Calendaristice” (contează prima literă).</param>
/// <param name="PlatitDe">„Asigurari” sau „Societate” (contează prima literă).</param>
public sealed record TransaConcediuMedical(long TipId, int ZiDeLa, int ZiPanaLa, string TipZile, string PlatitDe);

/// <summary>Din concmed: cine suportă partea de asigurări (BASS = bugetul asigurărilor, FAAMBP = accidente de muncă).</summary>
/// <param name="ScutitNeplataPrimaZi">Tip exceptat de lege de la neplata primei zile (se plătește și prima zi).</param>
public sealed record TipConcediuMedical(bool Bass, bool Faambp, bool ScutitNeplataPrimaZi = false);

/// <summary>Un tip de gardă (garzi.dbf).</summary>
/// <param name="OreBaza">„NrMediuOreLucratoare” = numărul mediu de ore din garzi_ore; altfel orele lucrătoare ale lunii.</param>
public sealed record TipGarda(decimal Procent, ExpresieBaza Formula, string OreBaza);

/// <summary>
/// Cât se plătesc orele din coloanele „150%”, „200%” și „300%” ale pontajului, în % din tariful orar. Numele coloanelor vin
/// din programul vechi; plata e 175%, 200% și 250% (valorile implicite, ca acolo). La un spital vin din parametrii legali.
/// </summary>
public sealed record ProcenteOreSuplimentare(decimal Ore150 = 175, decimal Ore200 = 200, decimal Ore300 = 250);

/// <summary>garzi_ore.dbf: numărul mediu lunar de ore pentru un regim de lucru.</summary>
public sealed record OreLunareGarda(decimal OrePeZi, decimal OreLuna);

/// <summary>
/// Sumele din OUG 63/2023 (în programul vechi scrise în cod). Valorile implicite sunt cele de azi; la un spital vin din
/// parametrii legali, cu perioadă (auditul, I15).
/// </summary>
public sealed record SumeOug63
{
    public decimal MediciPrimariSpecialisti1Garda { get; init; } = 500;
    public decimal MediciPrimariSpecialisti2Garzi { get; init; } = 1000;
    public decimal MediciRezidenti1Garda { get; init; } = 250;
    public decimal MediciRezidenti2Garzi { get; init; } = 500;
    public decimal Biologi2Garzi { get; init; } = 500;
    public decimal AsistentiTehnicieni { get; init; } = 500;
    public decimal AltPersonalPeZiRepaus { get; init; } = 100;
    public decimal AltPersonalMaxim { get; init; } = 300;
}

/// <summary>
/// Baza de calcul dată de o setare ca nume de câmp (setările 78, 79, 80; în FoxPro evaluate cu macro <c>&amp;</c>).
/// Se acceptă doar un nume de câmp al fișei, nu cod.
/// </summary>
public sealed record ExpresieBaza(string NumeCamp)
{
    /// <summary>
    /// Salariul tarifar din martie 2018 (câmpul SALT201803 al fișei vechi): baza gărzilor și a orelor suplimentare, de
    /// noapte și duble. În noul program e o valoare a încadrării.
    /// </summary>
    public const string SalariuMartie2018 = "SALT201803";

    public override string ToString() => NumeCamp;
}

/// <summary>Setările programului vechi folosite în calcul, deja interpretate.</summary>
public sealed record SetariCalcul
{
    /// <summary>Setarea 63: sporul de noapte (spor suplimentar) se calculează și la concediul de odihnă.</summary>
    public bool SporNoapteSiLaCO { get; init; }
    /// <summary>Setarea 64 = 1: orele suplimentare au ca bază salariul de bază realizabil.</summary>
    public bool OreSuplimentareLaSalariuBaza { get; init; }
    /// <summary>Setarea 78: baza orelor duble (null = salariul de bază realizabil).</summary>
    public ExpresieBaza? BazaOreDuble { get; init; }
    /// <summary>Setarea 79: baza orelor de noapte (null = salariul de bază realizabil).</summary>
    public ExpresieBaza? BazaOreNoapte { get; init; }
    /// <summary>Setarea 80: baza orelor suplimentare (null = setarea 64).</summary>
    public ExpresieBaza? BazaOreSuplimentare { get; init; }
    /// <summary>Setarea 128: procentul orelor duble (0 înseamnă 100).</summary>
    public decimal ProcentOreDuble { get; init; } = 100;
    /// <summary>Setările 136, 137: tipurile sporului Covid (zile lucrate, gărzi).</summary>
    public int TipSporCovidZile { get; init; }
    public int TipSporCovidGarzi { get; init; }
    /// <summary>Setările 153–155; null dacă plafonarea nu e configurată.</summary>
    public PlafonareDoctorat? PlafonareDoctorat { get; init; }
    /// <summary>
    /// Zilele libere pentru copii (școala online): procentul din salariul de bază și plafonul, ca procent din
    /// salariul mediu brut. În programul vechi: proprietăți opționale ale lunii, implicit 75 și 75.
    /// </summary>
    public decimal ProcentZileLibereCopii { get; init; } = 75;
    public decimal ProcentPlafonZileLibereCopii { get; init; } = 75;

    /// <summary>Setările 156–157: perioada în care prima zi de concediu medical nu se plătește.</summary>
    public DateOnly? NeplataZi1DeLa { get; init; }
    public DateOnly? NeplataZi1PanaLa { get; init; }

    /// <summary>Setarea 100: tipurile de gărzi neplătite (neefectuate).</summary>
    public IReadOnlySet<long> GarziNeplatite { get; init; } = new HashSet<long>();
    /// <summary>Setarea 101 = 1: orele gărzilor neplătite intră la penalizare, iar garda nu se plătește.</summary>
    public bool GarziNeplatiteSuntOrePenalizare { get; init; }

    /// <summary>Setarea 127: norma de hrană lunară (pentru o lună lucrată integral).</summary>
    public decimal NormaHranaLunara { get; init; }
    /// <summary>Setarea 131: norma de hrană intră în venitul brut.</summary>
    public bool NormaHranaInVenitBrut { get; init; }
    /// <summary>Setarea 133: norma de hrană intră în baza CAM.</summary>
    public bool NormaHranaInBazaCam { get; init; }

    /// <summary>Setarea 144: orele unei linii de gardă (implicit 18).</summary>
    public decimal Oug63OreLinieGarda { get; init; } = 18;
    /// <summary>Setarea 146: suma pentru asistenți se dă proporțional cu zilele lucrate.</summary>
    public bool Oug63AsistentiProportional { get; init; }
    /// <summary>Setarea 147: medicii / biologii primesc suma pe gărzi doar dacă au și contract de bază în unitate.</summary>
    public bool Oug63GarziDoarPersonalUnitate { get; init; }
    /// <summary>Setarea 148: zilele de concediu de odihnă și evenimente se socotesc lucrate (implicit da).</summary>
    public bool Oug63ZileCOSuntLucrate { get; init; } = true;
    public SumeOug63 SumeOug63 { get; init; } = new();

    /// <summary>Setarea 132: norma de hrană se adaugă la bazele contribuțiilor (doar dacă nu e deja în venitul brut).</summary>
    public bool NormaHranaInContributii { get; init; }
    /// <summary>Setarea 67 = 1: Prima2 intră în baza șomajului.</summary>
    public bool Prima2InBazaSomaj { get; init; }
    /// <summary>Setarea 149: peste acest salariu net norma de hrană se anulează (implicit 8.000).</summary>
    public decimal PlafonAnulareNormaHrana { get; init; } = 8000;
    /// <summary>Setarea 152 = 1: se reține CASS și pe tichetele de masă.</summary>
    public bool CassPeTichete { get; init; }
    /// <summary>Setarea 77: valoarea unui tichet de masă.</summary>
    public decimal ValoareTichet { get; init; }
    /// <summary>Setarea 66 ≠ 1: în formula sindicatului, VenitBrut1 devine (VenitBrut1 − Prima2).</summary>
    public bool SindicatFaraPrima2 { get; init; }
    /// <summary>Setările 87 / 3: reținerea SMSR (cu ID-ul dat) e deductibilă la impozit ca sindicatul.</summary>
    public bool SmsrDeductibil { get; init; }
    public long IdRetinereSmsr { get; init; }
    /// <summary>Setarea 86: cine are reținerea SMSR nu mai plătește sindicatul.</summary>
    public bool SmsrAnuleazaSindicat { get; init; }
    /// <summary>Setările 92 / 12: reținerea FSMAPR e deductibilă la impozit.</summary>
    public bool FsmaprDeductibil { get; init; }
    public long IdRetinereFsmapr { get; init; }
    /// <summary>Setarea 93: cine are reținerea FSMAPR nu mai plătește sindicatul.</summary>
    public bool FsmaprAnuleazaSindicat { get; init; }
    /// <summary>Setarea 81: ID-ul reținerii de avans (singura păstrată la cei neangajați în lună).</summary>
    public long IdRetinereAvans { get; init; }
    /// <summary>Setarea 102: suma pe card se recalculează mereu (= suma de plată), nu se păstrează cea de pe fișă.</summary>
    public bool SumaCardEgalaCuDePlata { get; init; } = true;
    /// <summary>Setarea 84: la calcul se semnalează gradul / gradația care nu corespunde vechimii.</summary>
    public bool AvertizareGradatieEronata { get; init; } = true;
    /// <summary>Setările 103, 104: valoarea și plafonul de venit brut pentru bursa medicilor rezidenți.</summary>
    public decimal ValoareBursaRezident { get; init; }
    public decimal PlafonBursaRezident { get; init; }
}

/// <summary>Ce e comun tuturor angajaților într-o lună de calcul.</summary>
public sealed record ParametriLuna
{
    /// <summary>Prima zi a lunii de calcul.</summary>
    public required DateOnly Luna { get; init; }
    public required ICalendarLucru Calendar { get; init; }
    public IReadOnlyList<TransaVechime> GrilaVechime { get; init; } = [];
    /// <summary>parlun.SPORNOAPTE (%).</summary>
    public decimal ProcentSporNoapte { get; init; }
    /// <summary>Cât se plătesc orele suplimentare din fiecare coloană a pontajului.</summary>
    public ProcenteOreSuplimentare OreSuplimentare { get; init; } = new();
    /// <summary>parlun.SALMED: salariul mediu brut pe economie.</summary>
    public decimal SalariuMediu { get; init; }
    public SetariCalcul Setari { get; init; } = new();
    public IReadOnlyList<PlafonareSpor> PlafonariSporuri { get; init; } = [];
    /// <summary>CONFCM, în ordinea din tabel.</summary>
    public IReadOnlyList<TransaConcediuMedical> ConfigurareConcediiMedicale { get; init; } = [];
    public IReadOnlyDictionary<long, TipConcediuMedical> TipuriConcediiMedicale { get; init; } = new Dictionary<long, TipConcediuMedical>();
    public IReadOnlyDictionary<long, TipGarda> TipuriGarda { get; init; } = new Dictionary<long, TipGarda>();
    /// <summary>garzi_ore, în ordinea din tabel.</summary>
    public IReadOnlyList<OreLunareGarda> OreLunareGarda { get; init; } = [];
    public ParametriFiscali Fiscal { get; init; } = new();

    /// <summary>
    /// Sporurile permanente dintr-o lună din istoric (în programul vechi: din State_Plata.dbf al lunii, aflat în
    /// dosarul de istoric, setarea 138). Fără dosar, programul vechi folosea 0; la fel și aici, când e null.
    /// Parametri: marca, anul, luna.
    /// </summary>
    public Func<long, int, int, decimal>? SporuriPermanenteIstoric { get; init; }
}
