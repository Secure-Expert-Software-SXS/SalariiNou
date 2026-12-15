namespace Salarii.Domeniu;

// Datele de lucru: ce se introduce în fiecare lună (pontaj, concedii, certificate medicale, gărzi, prime, rețineri,
// sume introduse de mână). Concediile, gărzile, primele și reținerile au datele lor calendaristice; sumele manuale
// și starea contractului pe lună stau în ValoriLunaContract.

/// <summary>O lună de calcul. Lunile închise nu se mai modifică.</summary>
public class LunaCalcul
{
    public long Id { get; set; }
    /// <summary>Prima zi a lunii.</summary>
    public DateOnly Luna { get; set; }
    public bool Inchisa { get; set; }
    public DateTimeOffset? DataInchiderii { get; set; }
    /// <summary>
    /// Vărsământul pentru persoanele cu handicap neîncadrate (D100) socotit la închiderea lunii (JSON, rezultatul
    /// motorului). D100, nota contabilă și recapitulația lunii închise îl folosesc pe acesta, nu pe cel refăcut din datele
    /// de acum (auditul, D7, D12). Null în lunile deschise, în cele închise înainte de această regulă și dacă luna nu avea
    /// parametrii vărsământului.
    /// </summary>
    public string? FondHandicapLaInchidere { get; set; }
    /// <summary>
    /// Rândurile notei contabile la închiderea lunii (JSON, <see cref="RandNotaContabila"/>): nota lunii închise rămâne
    /// aceeași după o modificare a rândurilor (auditul, D12). Null dacă nota nu avea rânduri atunci (se folosesc cele de acum).
    /// </summary>
    public string? RanduriNotaLaInchidere { get; set; }
}

/// <summary>Un tip de primă (prime.dbf).</summary>
public class TipPrima
{
    public long Id { get; set; }
    public string Denumire { get; set; } = "";
    public bool SumaBruta { get; set; }
}

/// <summary>Un concediu (de odihnă, evenimente, fără plată …) al unui contract (CONCANG).</summary>
public class ConcediuContract
{
    public long Id { get; set; }
    public long ContractId { get; set; }
    public long TipConcediuId { get; set; }
    public DateOnly? DeLa { get; set; }
    public DateOnly? PanaLa { get; set; }
    public int NrZileLucratoare { get; set; }
    /// <summary>ANUL_TRECU: concediu rămas din anul trecut.</summary>
    public bool DinAnulTrecut { get; set; }
    /// <summary>MARCA_INL: marca celui care îl înlocuiește (0 = nimeni).</summary>
    public long MarcaInlocuitor { get; set; }
}

/// <summary>
/// Un certificat de concediu medical (CONCMANG). Sumele pe angajator / buget / FAAMBP sunt cele calculate în luna
/// plății și se păstrează pe certificat, pentru că lunile următoare le folosesc (bazele CAS și CASS, continuările).
/// </summary>
public class CertificatMedical
{
    public long Id { get; set; }
    /// <summary>ID_CMA din programul vechi (pentru urmărirea migrării).</summary>
    public long? IdVechi { get; set; }
    public long ContractId { get; set; }
    /// <summary>Gol = necompletat (codul 0 în programul vechi).</summary>
    public long? TipConcediuMedicalId { get; set; }
    /// <summary>LUNA: luna în care se plătește certificatul (prima zi a lunii).</summary>
    public DateOnly? LunaPlata { get; set; }

    public DateOnly? DeLa { get; set; }
    public DateOnly? PanaLa { get; set; }
    /// <summary>XDE_LA / XPANA_LA: perioada plătită în luna de calcul.</summary>
    public DateOnly? PlataDeLa { get; set; }
    public DateOnly? PlataPanaLa { get; set; }

    public string Seria { get; set; } = "";
    public string Numar { get; set; } = "";
    public long NrCertificat { get; set; }
    public DateOnly? DataCertificat { get; set; }
    public bool Initial { get; set; } = true;
    public string SerieInitial { get; set; } = "";
    public string NumarInitial { get; set; } = "";
    /// <summary>
    /// Data de început a certificatului inițial, scrisă de mână când acela nu e în program (dat înainte de trecerea pe
    /// acest program sau la alt angajator). D112 o cere (Data_CMI); când certificatul inițial e în program se ia de acolo.
    /// </summary>
    public DateOnly? DataInceputInitial { get; set; }
    public string CodIndemnizatie { get; set; } = "";
    public string CodDiagnostic { get; set; } = "";
    public string CodUrgenta { get; set; } = "";
    public string CodBoalaContagioasa { get; set; } = "";
    public bool Urgenta { get; set; }
    public bool ItmDsp { get; set; }
    /// <summary>CNP_COPIL (la îngrijirea copilului), criptat ca orice CNP.</summary>
    public byte[]? CnpCopilCriptat { get; set; }
    public int LocPrescriere { get; set; }
    /// <summary>ME_NR: numărul avizului medicului expert.</summary>
    public string NrAvizMedicExpert { get; set; } = "";
    public string NumeMedic { get; set; } = "";
    public bool PrescrisInSpital { get; set; }
    public bool PrescrisInAmbulatoriu { get; set; }
    public bool PrescrisPns { get; set; }
    public string SectieSpital { get; set; } = "";

    public int NrZile { get; set; }
    public int NrTotalZile { get; set; }
    /// <summary>ZILE_INI: zilele din certificatele anterioare, la o continuare.</summary>
    public int ZileInitiale { get; set; }
    public int ZileLucratoare { get; set; }
    public int TotalZileLucratoare { get; set; }
    public int ProcentIndemnizatie { get; set; }

    public decimal MediaBrut { get; set; }
    public decimal BazaCalcul { get; set; }
    public int ZileBazaCalcul { get; set; }
    /// <summary>
    /// Baza de calcul a fost scrisă de mână (din adeverință), nu socotită de program: la o corectare a certificatului ea
    /// rămâne, nu se socotește din nou (auditul, U3). Nu există în programul vechi (false la import).
    /// </summary>
    public bool BazaScrisaDeMana { get; set; }
    /// <summary>MED_ZI_BC: media zilnică a bazei de calcul (patru zecimale, ca în programul vechi).</summary>
    public decimal MedieZilnicaBaza { get; set; }
    /// <summary>CUANT_INDE: indemnizația pe zi (patru zecimale).</summary>
    public decimal IndemnizatieZilnica { get; set; }
    /// <summary>ACTRETZI1 / MOTNURTZI1: reținerea primei zile și motivul pentru care nu se reține.</summary>
    public int RetinerePrimaZi { get; set; }
    public string MotivNeretinereZi1 { get; set; } = "";
    /// <summary>DATAS_SUME / DATAE_SUME: prima și ultima zi plătite, salvate la calcul.</summary>
    public DateOnly? DataStartSume { get; set; }
    public DateOnly? DataSfarsitSume { get; set; }

    /// <summary>
    /// Diferența de indemnizație pentru luna anterioară (ex. recalculată la continuare), scrisă pe certificat și plătită cu
    /// el: partea spitalului și partea din FNUASS. D112: D_20a, D_21a (auditul, I17).
    /// </summary>
    public decimal DiferentaLunaAnterioaraUnitate { get; set; }
    public decimal DiferentaLunaAnterioaraAsigurari { get; set; }

    public int ZileAngajator { get; set; }
    public decimal SumaAngajator { get; set; }
    public int ZileBuget { get; set; }
    public decimal SumaBuget { get; set; }
    public int ZileFaambp { get; set; }
    public decimal SumaFaambp { get; set; }
    /// <summary>ZILEANGCM / SUMAANGLA / ZILEBUGCM / SUMABUGLA: sumele din luna anterioară.</summary>
    public int ZileAngajatorLunaAnterioara { get; set; }
    public decimal SumaAngajatorLunaAnterioara { get; set; }
    public int ZileBugetLunaAnterioara { get; set; }
    public decimal SumaBugetLunaAnterioara { get; set; }
    /// <summary>ZILE_LC / VAL_LC: zilele și valoarea din luna curentă.</summary>
    public int ZileLunaCurenta { get; set; }
    public decimal ValoareLunaCurenta { get; set; }
}

/// <summary>Ore speciale pe o perioadă (OreSpeciale): suplimentare, de noapte, absențe, penalizări.</summary>
public class OreSpecialeContract
{
    public long Id { get; set; }
    public long ContractId { get; set; }
    public int Ordine { get; set; }
    public DateOnly? DeLa { get; set; }
    public DateOnly? PanaLa { get; set; }
    public decimal Ore150 { get; set; }
    public decimal Ore200 { get; set; }
    public decimal Ore300 { get; set; }
    public decimal OreNoapte { get; set; }
    /// <summary>
    /// OREABS: zile de absență (motivate și nemotivate), scăzute din zilele lucrate. În programul vechi coloana se numea „ore”,
    /// dar fereastra și calculul o foloseau ca zile („Zile Absente”).
    /// </summary>
    public decimal ZileAbsente { get; set; }
    /// <summary>ZABSNEM: zile de absență nemotivată.</summary>
    public decimal ZileAbsenteNemotivate { get; set; }
    public decimal ZileNelucrate { get; set; }
    public decimal OrePenalizare { get; set; }
    public decimal OreDuble { get; set; }
    public decimal ZileRepaos { get; set; }
}

/// <summary>O gardă efectuată (Garzi_Ang).</summary>
public class GardaEfectuata
{
    public long Id { get; set; }
    public long ContractId { get; set; }
    public long TipGardaId { get; set; }
    /// <summary>Gol doar la unele gărzi vechi, introduse fără dată (nu intră în nicio lună).</summary>
    public DateOnly? Data { get; set; }
    public decimal NrOre { get; set; }
    /// <summary>VAL_SUPL: sumă suplimentară introdusă manual.</summary>
    public decimal ValoareSuplimentara { get; set; }
    /// <summary>NRLINIIO63: liniile de gardă pentru OUG 63/2023.</summary>
    public int NrLiniiOug63 { get; set; }
    public int SpecialitateId { get; set; }
    public int NrLinie { get; set; }
    public int SpecialitateLinieId { get; set; }
}

/// <summary>O primă acordată (primeang).</summary>
public class PrimaAcordata
{
    public long Id { get; set; }
    public long ContractId { get; set; }
    /// <summary>Gol = necompletat (codul 0 în programul vechi).</summary>
    public long? TipPrimaId { get; set; }
    public DateOnly? Data { get; set; }
    public decimal Valoare { get; set; }
    /// <summary>ID_CO / LUNA_RET: concediul și luna de care ține prima, când e cazul.</summary>
    public long IdConcediu { get; set; }
    public string LunaRetinere { get; set; } = "";
}

/// <summary>O reținere acordată pe o perioadă (retang): rată, poprire, chirie, cotizație …</summary>
public class RetinereContract
{
    public long Id { get; set; }
    public long ContractId { get; set; }
    /// <summary>Gol = necompletat (codul 0 în programul vechi).</summary>
    public long? TipRetinereId { get; set; }
    public int Ordine { get; set; }
    public DateOnly? DeLa { get; set; }
    public DateOnly? PanaLa { get; set; }
    /// <summary>ACT: actul (titlul executoriu, contractul) pe baza căruia se reține.</summary>
    public string Act { get; set; } = "";
    /// <summary>VAL1: suma sau baza reținerii.</summary>
    public decimal Valoare { get; set; }
    public decimal Comision1 { get; set; }
    public decimal Comision2 { get; set; }
    public string Destinatie { get; set; } = "";
    public string Destinatar { get; set; } = "";
    public long IdConcediu { get; set; }
    public string LunaRetinere { get; set; } = "";
    public bool MandatPostal { get; set; }
}

/// <summary>Un ajutor de deces acordat (AjDeces).</summary>
public class AjutorDeces
{
    public long Id { get; set; }
    public long ContractId { get; set; }
    public DateOnly? Data { get; set; }
    public decimal Valoare { get; set; }
    public byte[]? CnpDecedatCriptat { get; set; }
    public string NumeDecedat { get; set; } = "";
    public string NrAct { get; set; } = "";
    public DateOnly? DataAct { get; set; }
}

/// <summary>
/// O valoare de referință a contractului, folosită ca bază de calcul în setări și formule (ex. „SALT201803” =
/// salariul tarifar din martie 2018). Codul e numele câmpului din programul vechi.
/// </summary>
public class ValoareReferinta
{
    public long Id { get; set; }
    public long ContractId { get; set; }
    public string Cod { get; set; } = "";
    public decimal Valoare { get; set; }
}

/// <summary>
/// Starea unui contract într-o lună și sumele introduse de mână pentru luna aceea (în programul vechi, câmpurile
/// manuale din fispers). O linie pe contract și lună.
/// </summary>
public class ValoriLunaContract
{
    public long Id { get; set; }
    public long ContractId { get; set; }
    /// <summary>Prima zi a lunii.</summary>
    public DateOnly Luna { get; set; }

    /// <summary>Contractul se calculează în luna aceasta (stabilit la deschiderea lunii).</summary>
    public bool Activ { get; set; } = true;
    /// <summary>Vechimea în luna aceasta (VECH_ANI, VECH_LUNI).</summary>
    public int VechimeAni { get; set; }
    public int VechimeLuni { get; set; }
    /// <summary>CALCSPVECH: salariul a fost deja mărit pentru noua tranșă de vechime.</summary>
    public bool SporVechimeRecalculat { get; set; }
    /// <summary>SALINCADRA: salariul de încadrare, comparat cu salariul minim.</summary>
    public decimal SalariuIncadrare { get; set; }

    public decimal Prima2 { get; set; }
    public decimal Premii { get; set; }
    public decimal Diferente { get; set; }
    /// <summary>SPOR21: diferențe de salariu net.</summary>
    public decimal DiferenteNet { get; set; }
    public decimal DiferentaCMUnitate { get; set; }
    public decimal DiferentaCMAsigurari { get; set; }
    public decimal SumCmp1802 { get; set; }
    public decimal CoPlatit { get; set; }
    /// <summary>SP_15_PROC / SP_15_VAL1: spor suplimentar în procent sau sumă fixă.</summary>
    public decimal ProcentSporSuplimentar { get; set; }
    public decimal SporSuplimentarFix { get; set; }

    public bool NormaHranaManuala { get; set; }
    public decimal NormaHrana { get; set; }
    public bool BonuriManual { get; set; }
    public decimal NrBonuriManual { get; set; }
    public decimal DreptBonuri { get; set; }

    public decimal ImpozitDiferenta { get; set; }
    public decimal ImpozitNormaHranaSuplimentar { get; set; }
    public decimal ImpozitBonuriSuplimentar { get; set; }

    /// <summary>SUMACARD: suma pe card introdusă (folosită doar dacă setarea 102 nu o recalculează).</summary>
    public decimal SumaCard { get; set; }
    /// <summary>VALBURSA_D: diferențe la bursa de rezident.</summary>
    public decimal DiferenteBursa { get; set; }

    /// <summary>
    /// Datele contractului care nu au istoric (de la / până la), păstrate la închiderea lunii. Calculul unei luni închise
    /// (D112, D100, nota contabilă, recapitulația) le folosește pe acestea, nu pe cele de acum, ca o modificare făcută în fișă
    /// după închidere să nu schimbe declarațiile lunii (auditul, C2). Null într-o lună deschisă și în lunile aduse din
    /// programul vechi (acolo se folosesc datele de acum, ca înainte).
    /// </summary>
    public DateContractLaInchidere? DateLaInchidere { get; set; }
}

/// <summary>
/// Datele fără istoric ale unui contract, așa cum erau la închiderea lunii, deja rezolvate (casa goală = casa spitalului,
/// formula sindicatului din nomenclator sau din setări, scutirile din gradul de handicap). Numele și CNP-ul nu sunt aici:
/// ele se corectează (rectificativa D112 le ia pe cele de acum).
/// </summary>
public sealed record DateContractLaInchidere
{
    public int PersoaneIntretinere { get; init; }
    /// <summary>CNP-urile copiilor la școală, criptate ca în baza de date.</summary>
    public List<byte[]> CnpCopiiScoalaCriptate { get; init; } = [];
    public bool Pensionar { get; init; }
    public bool PensieLimitaVarsta { get; init; }
    public bool ElevStudent { get; init; }
    public long? GradHandicapId { get; init; }
    public bool ScutitCas { get; init; }
    public bool ScutitCass { get; init; }
    public bool ScutitImpozit { get; init; }
    /// <summary>Persoana cu handicap se numără la vărsământul pentru persoanele cu handicap (D100).</summary>
    public bool InclusFondHandicap { get; init; }
    public string CasaSanatate { get; init; } = "";
    public string TipLocMunca { get; init; } = "";
    public bool MembruSindicat { get; init; }
    public long? SindicatId { get; init; }
    public string FormulaSindicat { get; init; } = "";
    public decimal PlafonSindicat { get; init; }
    public string SursaFinantare { get; init; } = "";
    public bool FaraImpozit { get; init; }
    public bool VenitBrutDepasesteMinim { get; init; }
    public bool FaraBonuri { get; init; }
}
