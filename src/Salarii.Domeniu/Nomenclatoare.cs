namespace Salarii.Domeniu;

// Nomenclatoarele spitalului. Codurile (Id) din programul vechi se păstrează la migrare, pentru că setările le
// folosesc (ex. setarea 3 = codul reținerii SMSR, setarea 100 = codurile gărzilor neplătite).

/// <summary>Un spor din nomenclator (sporuri.dbf).</summary>
public class Spor
{
    public long Id { get; set; }
    public string Denumire { get; set; } = "";
    public string Abreviere { get; set; } = "";
    /// <summary>Tipul de spor din programul vechi (4 = indemnizație de conducere, 6 = salariu de merit, 12 = CFP …).</summary>
    public int Tip { get; set; }
    /// <summary>„Suma fixa”, „Procent Salar” …, ca în programul vechi.</summary>
    public string ModCalcul { get; set; } = "";
    public decimal Procent { get; set; }
    public decimal Valoare { get; set; }
    /// <summary>INTRASALBZ: sporul intră în salariul de bază.</summary>
    public bool IntraInSalariulDeBaza { get; set; }
    /// <summary>Sporuri_Config: sporul nu se acordă când angajatul are sporul Covid.</summary>
    public bool AnulatDeSporCovid { get; set; }
    /// <summary>Temeiul legal al sporului (ex. „art. 7 din anexa nr. II la Legea-cadru nr. 153/2017”), pentru transparența veniturilor.</summary>
    public string TemeiLegal { get; set; } = "";
}

/// <summary>O plafonare a sumei brute a unui spor pe o perioadă (Plafonari + Plafonari_Cataloage).</summary>
public class PlafonareSpor
{
    public long Id { get; set; }
    public long SporId { get; set; }
    public DateOnly? ValabilDeLa { get; set; }
    public DateOnly? ValabilPanaLa { get; set; }
    public decimal SumaBruta { get; set; }
}

/// <summary>O funcție (Functii.dbf).</summary>
public class Functie
{
    public long Id { get; set; }
    public string Denumire { get; set; } = "";
    public bool Conducere { get; set; }
    /// <summary>Funcție din învățământul medical universitar (UMF).</summary>
    public bool Umf { get; set; }
    /// <summary>Nivelul de studii (NIVSTID_M5): 1, 2, 6 = studii superioare.</summary>
    public int NivelStudii { get; set; }
    /// <summary>Categoria pentru OUG 63/2023 (TIPANG_O63).</summary>
    public string TipAngajatOug63 { get; set; } = "";

    // Salariul de bază al funcției pe gradații, la normă întreagă, în lei întregi (SALGR0–SALGR5); 0 = nestabilit.
    // La funcțiile de execuție poziția e numărul gradației (0 = bază, 1–5); la cele de conducere, numărul gradului
    // (1 = gradul I, 2 = gradul II). Folosite la verificarea încadrării (ServiciuIncadrare).
    public decimal SalariuGradatie0 { get; set; }
    public decimal SalariuGradatie1 { get; set; }
    public decimal SalariuGradatie2 { get; set; }
    public decimal SalariuGradatie3 { get; set; }
    public decimal SalariuGradatie4 { get; set; }
    public decimal SalariuGradatie5 { get; set; }

    /// <summary>Salariile pe gradații, în ordine (0–5).</summary>
    public decimal[] SalariiPeGradatii
    {
        get => [SalariuGradatie0, SalariuGradatie1, SalariuGradatie2, SalariuGradatie3, SalariuGradatie4, SalariuGradatie5];
        set => (SalariuGradatie0, SalariuGradatie1, SalariuGradatie2, SalariuGradatie3, SalariuGradatie4, SalariuGradatie5) =
            (value[0], value[1], value[2], value[3], value[4], value[5]);
    }
}

/// <summary>Un regim de lucru (regluc.dbf).</summary>
public class RegimLucru
{
    public long Id { get; set; }
    public string Descriere { get; set; } = "";
    public decimal OrePeZi { get; set; }
    public bool Salariu8Ore { get; set; }
    /// <summary>Orele pe zi ale normei întregi.</summary>
    public decimal Norma { get; set; }
    /// <summary>SALINTDUBL: la timp parțial, salariul de încadrare se aduce la norma întreagă.</summary>
    public bool SalariuIntregLaTimpPartial { get; set; } = true;
}

public enum CategorieConcediu
{
    Altul = 0,
    Odihna = 1,
    Evenimente = 2,
    FaraPlata = 3,
    ZiLiberCopilScoala = 4,
}

/// <summary>Un tip de concediu (concedii.dbf + concedii_tip.dbf).</summary>
public class TipConcediu
{
    public long Id { get; set; }
    public string Denumire { get; set; } = "";
    public CategorieConcediu Categorie { get; set; }
    /// <summary>Null = nespecificat în programul vechi.</summary>
    public bool? Platit { get; set; }
    /// <summary>
    /// Zilele concediului se socotesc la vechimea în muncă (în programul vechi bifa SCADE_VECH, cu sensul invers
    /// numelui). Nu intră: concediul fără plată și contractul suspendat.
    /// </summary>
    public bool IntraInVechime { get; set; } = true;
}

/// <summary>Un tip de concediu medical (concmed.dbf).</summary>
public class TipConcediuMedical
{
    public long Id { get; set; }
    public string Denumire { get; set; } = "";
    public string CodIndemnizatie { get; set; } = "";
    public bool Bass { get; set; }
    public bool Faambp { get; set; }
    /// <summary>LUNI_BC: câte luni dinaintea certificatului intră în baza de calcul.</summary>
    public int LuniBazaCalcul { get; set; } = 6;
    /// <summary>
    /// UNIQUEID: felul concediului (ex. „IngrijireCopilBolnav”, „IncapacitateTemporaraMunca_Urgenta”). Spune ce date
    /// mai cere certificatul: CNP-ul copilului, codul de urgență, codul bolii infectocontagioase.
    /// </summary>
    public string Categorie { get; set; } = "";
    /// <summary>Tipurile inactive rămân pe certificatele vechi, dar nu se mai aleg la certificate noi.</summary>
    public bool Activ { get; set; } = true;
    /// <summary>
    /// Tip exceptat de lege de la neplata primei zile (ex. 07 carantină, 08 sarcină și lăuzie, 15 risc maternal): prima
    /// zi se plătește și cât neplata e în vigoare. În programul vechi, lista din setarea 158.
    /// </summary>
    public bool ScutitNeplataPrimaZi { get; set; }

    /// <summary>Codurile exceptate de la neplata primei zile când spitalul nu are altă listă.</summary>
    public static readonly IReadOnlyList<string> CoduriScutiteNeplataPrimaZi = ["07", "08", "15"];
}

/// <summary>
/// Cine plătește zilele unui tip de concediu medical, pe tranșe (CONFCM.DBF), și procentul indemnizației pentru
/// certificatele ale căror zile anterioare (la continuare) cad în tranșă.
/// </summary>
public class TransaConcediuMedical
{
    public long Id { get; set; }
    public long TipConcediuMedicalId { get; set; }
    public int ZiDeLa { get; set; }
    public int ZiPanaLa { get; set; }
    /// <summary>„Calendaristice” sau „Lucratoare”.</summary>
    public string TipZile { get; set; } = "";
    /// <summary>„Societate” sau „Asigurari”.</summary>
    public string PlatitDe { get; set; } = "";
    /// <summary>Procentul indemnizației, ca fracție (0,75 = 75%).</summary>
    public decimal Procent { get; set; }
}

/// <summary>Un tip de gardă (garzi.dbf).</summary>
public class TipGarda
{
    public long Id { get; set; }
    public string Denumire { get; set; } = "";
    public decimal Procent { get; set; }
    /// <summary>Câmpul folosit ca bază de calcul (ex. „SalTarifar”, „SalT201803”).</summary>
    public string FormulaBaza { get; set; } = "";
    /// <summary>„NrMediuOreLucratoare” sau „OreRegLuc”.</summary>
    public string OreBaza { get; set; } = "";
}

/// <summary>Numărul mediu lunar de ore pentru un regim zilnic, la gărzi (garzi_ore.dbf).</summary>
public class OreLunareGarda
{
    public long Id { get; set; }
    public decimal OrePeZi { get; set; }
    public decimal OreLuna { get; set; }
}

/// <summary>Un tip de reținere (retineri.dbf).</summary>
public class TipRetinere
{
    public long Id { get; set; }
    public string Denumire { get; set; } = "";
    public string ModCalcul { get; set; } = "";
    /// <summary>Procentul ca fracție (0,01 = 1%).</summary>
    public decimal Procent { get; set; }
    public bool Avans { get; set; }
    public bool AvansConcediu { get; set; }
    /// <summary>CHIRII, POPRIRI, COMISION CEC, ALTE …</summary>
    public string Tip { get; set; } = "";
}

/// <summary>Un sindicat (Sindicate.dbf).</summary>
public class Sindicat
{
    public long Id { get; set; }
    public string Denumire { get; set; } = "";
    public string Formula { get; set; } = "";
    public decimal Plafon { get; set; }
}

/// <summary>Un grad de handicap și scutirile lui (handicap_grade.dbf).</summary>
public class GradHandicap
{
    public long Id { get; set; }
    public string Denumire { get; set; } = "";
    public bool InclusFondHandicap { get; set; }
    public bool ScutitImpozit { get; set; }
    public bool ScutitCas { get; set; }
    public bool ScutitCass { get; set; }
}

/// <summary>Un tip de bursă pentru medicii rezidenți (BurseRezidenti_TipBurse.dbf).</summary>
public class TipBursa
{
    public long Id { get; set; }
    public string Denumire { get; set; } = "";
    /// <summary>UNIQUEID: codul tipului de bursă; fără cod, bursa nu se calculează (ca în programul vechi).</summary>
    public string Cod { get; set; } = "";
    public bool ValoriPrestabilite { get; set; }
    public decimal Valoare { get; set; }
    public decimal Plafon { get; set; }
    public bool SeAcorda { get; set; }
}

/// <summary>Un loc de muncă (secție, compartiment): IDLOCM / DENLOCM din fișă.</summary>
public class LocMunca
{
    public long Id { get; set; }
    public string Denumire { get; set; } = "";
    /// <summary>ORDLOCM: ordinea locului de muncă în state și liste.</summary>
    public string Ordine { get; set; } = "";
}

/// <summary>O bancă (banci.dbf), pentru plata pe card.</summary>
public class Banca
{
    public long Id { get; set; }
    public string Nume { get; set; } = "";
    public bool Card { get; set; }
    /// <summary>
    /// Codul băncii din IBAN (caracterele 5–8, ex. RNCB = BCR): după el se recunoaște banca unui cont. Gol: banca se ia
    /// doar din fișa angajatului.
    /// </summary>
    public string CodIban { get; set; } = "";
    /// <summary>Fișierul cu plățile salariilor trimis băncii.</summary>
    public FormatFisierBanca FormatFisier { get; set; }
    /// <summary>Contul (IBAN) spitalului la această bancă, din care se plătesc salariile (cerut de fișierul BCR).</summary>
    public string ContPlatitor { get; set; } = "";
    /// <summary>Numele convenției de plată a salariilor încheiate cu banca (primul câmp al fișierului BCR, ex. „OPM”).</summary>
    public string Conventie { get; set; } = "";
    /// <summary>
    /// Valuta contului plătitor în fișierul BCR („moneda contului plătitor”, 3 litere). Goală = „ROL”, ca în singurul exemplu
    /// din instrucțiunile BCR; dacă banca cere „RON”, se schimbă aici, fără program nou (auditul, D8).
    /// </summary>
    public string ValutaCont { get; set; } = "";
    /// <summary>Coloanele listei Excel, în ordine (banci_cfg.dbf).</summary>
    public List<ColoanaListaBanca> ColoaneLista { get; set; } = ColoanaListaBanca.Implicite();
}

/// <summary>Fișierul trimis băncii pentru plata salariilor.</summary>
public enum FormatFisierBanca
{
    /// <summary>Listă Excel cu coloanele alese (merge la orice bancă).</summary>
    ListaExcel = 0,
    /// <summary>Fișierul de plăți salarii BCR (text cu „|”, primul rând cu contul spitalului și data).</summary>
    Bcr = 1,
}

/// <summary>Ce se scrie într-o coloană a listei pentru bancă.</summary>
public enum CampListaBanca
{
    Iban,
    Nume,
    Prenume,
    /// <summary>Numele și prenumele, într-o singură coloană.</summary>
    NumeComplet,
    Cnp,
    Suma,
    Marca,
    /// <summary>Numărul curent al rândului (1, 2, 3 ...).</summary>
    NrCrt,
}

/// <summary>O coloană a listei Excel pentru bancă: titlul din capul tabelului și ce conține.</summary>
public sealed record ColoanaListaBanca(string Titlu, CampListaBanca Camp)
{
    /// <summary>Lista folosită de cele mai multe bănci în programul vechi.</summary>
    public static List<ColoanaListaBanca> Implicite() =>
    [
        new("Cont IBAN", CampListaBanca.Iban),
        new("Nume", CampListaBanca.Nume),
        new("Prenume", CampListaBanca.Prenume),
        new("CNP", CampListaBanca.Cnp),
        new("Suma", CampListaBanca.Suma),
    ];
}

/// <summary>O gradație (gradatii.dbf), pentru funcțiile de execuție.</summary>
public class Gradatie
{
    public long Id { get; set; }
    public string Denumire { get; set; } = "";
    public int Tip { get; set; }
    public int Numar { get; set; }
}

/// <summary>Un grad (grade.DBF), pentru funcțiile de conducere.</summary>
public class Grad
{
    public long Id { get; set; }
    public string Denumire { get; set; } = "";
    public int Tip { get; set; }
    public int Numar { get; set; }
}
