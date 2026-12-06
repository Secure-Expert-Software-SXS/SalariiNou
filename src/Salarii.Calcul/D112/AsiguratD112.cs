namespace Salarii.Calcul.D112;

/// <summary>
/// Un contract al lunii, cu ce îi trebuie declarației D112: intrarea și rezultatul calculului, plus datele pe care
/// calculul salariului nu le folosește (numele, casa de sănătate, condițiile de muncă, norma întreagă).
/// </summary>
public sealed record ContractD112(IntrareAngajat Intrare, RezultatCalcul Rezultat)
{
    public required string Nume { get; init; }
    public required string Prenume { get; init; }
    /// <summary>Codul casei de sănătate din D112 („_B”, „IS” ...).</summary>
    public string CasaSanatate { get; init; } = "";
    /// <summary>Indicativul condițiilor de muncă (Nomenclatorul 7); 0 = normale.</summary>
    public int ConditiiMunca { get; init; }
    /// <summary>Orele pe zi ale normei întregi a locului de muncă (A_4 la timp parțial).</summary>
    public decimal OreNormaIntreaga { get; init; } = 8;
}

/// <summary>De ce un asigurat se declară în secțiunea B (pe bucăți), nu în A.</summary>
public enum MotivSectiuneB
{
    MaiMulteContracte,
    ConcediuMedical,
    ConditiiDeosebiteSauSpeciale,
    /// <summary>
    /// Contract suspendat toată luna (fără nicio zi plătită și fără venit, ex. concediu fără plată sau pentru creșterea
    /// copilului): ANAF cere să fie declarat în continuare, cu perioada de suspendare (B1.1).
    /// </summary>
    SuspendatToataLuna,
}

/// <summary>
/// Un asigurat din D112 (elementul <c>asigurat</c>, unul pe CNP). Numele câmpurilor sunt cele din structura ANAF,
/// ca fiecare să se poată căuta în documentație.
/// </summary>
public sealed record AsiguratD112
{
    public required string CnpAsig { get; init; }
    public required string NumeAsig { get; init; }
    public required string PrenAsig { get; init; }
    /// <summary>Data intrării în categoria de asigurat (data angajării).</summary>
    public required DateOnly DataAng { get; init; }
    /// <summary>Data ieșirii, doar dacă e în luna declarației sau înainte.</summary>
    public DateOnly? DataSf { get; init; }
    public required string CasaSn { get; init; }
    /// <summary>Asigurat pentru concedii și indemnizații: 1 = da (toți salariații).</summary>
    public int AsigCI { get; init; } = 1;
    /// <summary>Asigurat în sistemul de șomaj: 1 = da, 2 = nu (pensionarii și cei suspendați toată luna, fără venit).</summary>
    public required int AsigSO { get; init; }
    /// <summary>Motivul scutirii de impozit (1 = handicap grav sau accentuat); 0 = nu e scutit.</summary>
    public int AsigScu { get; init; }
    /// <summary>1 = exceptat de la CAS și CASS la nivelul salariului minim; 0 = nu.</summary>
    public int AsigExc { get; init; }
    /// <summary>Motivul excepției (art. 146 alin. 5^7 din Codul fiscal); 0 când nu e exceptat.</summary>
    public int MotivExc { get; init; }

    /// <summary>Mărcile (contractele) persoanei, în ordinea lor.</summary>
    public required IReadOnlyList<long> Marci { get; init; }
    /// <summary>Secțiunea A (un singur contract, fără concedii medicale și în condiții normale), sau null.</summary>
    public SectiuneA? A { get; init; }
    /// <summary>De ce se declară în secțiunea B; null când are secțiunea A.</summary>
    public IReadOnlyList<MotivSectiuneB> MotiveB { get; init; } = [];
}

/// <summary>Secțiunea A a asiguratului (<c>asiguratA</c>): un contract fără schimbări în lună.</summary>
public sealed record SectiuneA
{
    /// <summary>Tipul de asigurat (Nomenclatorul 5): 1 = salariat, 51 = salariat cu suma netaxabilă la salariul minim.</summary>
    public required int A_1 { get; init; }
    /// <summary>Salariul de bază lunar brut din contractul individual de muncă.</summary>
    public required decimal A_sal1 { get; init; }
    /// <summary>Salariul de bază din raport de serviciu / statut special (0 la contractele de muncă).</summary>
    public decimal A_sal2 { get; init; }
    /// <summary>Pensionar: 1 sau 0.</summary>
    public required int A_2 { get; init; }
    /// <summary>Contract de muncă: „N” = normă întreagă, „P1”–„P7” = timp parțial (ore pe zi).</summary>
    public required string A_3 { get; init; }
    /// <summary>Orele pe zi ale normei (6, 7 sau 8).</summary>
    public required int A_4 { get; init; }
    /// <summary>Baza CAM.</summary>
    public required decimal A_5 { get; init; }
    /// <summary>Ore lucrate efectiv în lună.</summary>
    public required int A_6 { get; init; }
    /// <summary>Ore suspendate în lună.</summary>
    public required int A_7 { get; init; }
    /// <summary>Total zile lucrate.</summary>
    public required int A_8 { get; init; }
    /// <summary>Baza de calcul a indemnizației de șomaj (0 pentru cei neasigurați la șomaj).</summary>
    public required decimal A_9 { get; init; }
    public required decimal A_11 { get; init; }   // baza CASS
    public required decimal A_12 { get; init; }   // CASS
    public required decimal A_13 { get; init; }   // baza CAS
    public required decimal A_14 { get; init; }   // CAS
    /// <summary>
    /// Suma până la care se calculează CAS la nivelul salariului minim (art. 146 alin. 5^6); 0 dacă nu e cazul. E baza
    /// folosită de calculul salariului (baza CAS + diferența suportată de spital), ca declarația să arate ce s-a plătit.
    /// </summary>
    public required decimal A_13P { get; init; }
    public required decimal A_14P { get; init; }
    /// <summary>Suma până la care se calculează CASS la nivelul salariului minim (art. 168 alin. 6^1); 0 dacă nu e cazul.</summary>
    public required decimal A_11P { get; init; }
    public required decimal A_12P { get; init; }
    /// <summary>CAS suportată de angajator (diferența până la salariul minim).</summary>
    public required decimal A_14D { get; init; }
    /// <summary>CASS suportată de angajator (diferența până la salariul minim).</summary>
    public required decimal A_12D { get; init; }
    /// <summary>Suma netaxabilă la salariul minim (doar la tipul 51).</summary>
    public required decimal A_13S { get; init; }
    /// <summary>Câștigul brut realizat (A_13 + A_13S) când există suma netaxabilă; altfel 0.</summary>
    public required decimal A_13C { get; init; }
}
