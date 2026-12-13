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
    /// <summary>Certificatele medicale plătite în lună, cu datele de pe ele (secțiunea D).</summary>
    public IReadOnlyList<CertificatD112> Certificate { get; init; } = [];
}

/// <summary>Datele de pe un certificat medical care nu intră în calculul sumelor, dar se declară în secțiunea D.</summary>
public sealed record CertificatD112
{
    /// <summary>Același identificator ca în rezultatul calculului (<see cref="RezultatConcediuMedical.IdCertificat"/>).</summary>
    public required long IdCertificat { get; init; }
    public required string Seria { get; init; }
    public required string Numar { get; init; }
    /// <summary>Seria și numărul certificatului inițial, la o continuare (gol la un certificat inițial).</summary>
    public string SerieInitial { get; init; } = "";
    public string NumarInitial { get; init; } = "";
    /// <summary>Data de început a certificatului inițial, la o continuare (Data_CMI).</summary>
    public DateOnly? DataInceputInitial { get; init; }
    public DateOnly? DataAcordarii { get; init; }
    public DateOnly? DeLa { get; init; }
    public DateOnly? PanaLa { get; init; }
    /// <summary>CNP-ul copilului (codurile 09, 91, 92) sau al pacientului oncologic îngrijit (codul 17).</summary>
    public string CnpCopil { get; init; } = "";
    public required string CodIndemnizatie { get; init; }
    /// <summary>Prescris unui pacient dintr-un program național de sănătate.</summary>
    public bool ProgramNational { get; init; }
    /// <summary>Locul prescrierii (Nomenclatorul 8): 1 medic de familie, 2 spital, 3 ambulatoriu, 4 CAS.</summary>
    public int LocPrescriere { get; init; }
    public string CodUrgenta { get; init; } = "";
    public string CodBoalaContagioasa { get; init; } = "";
    public string NrAvizMedicExpert { get; init; } = "";
    public string CodDiagnostic { get; init; } = "";
    /// <summary>Suma veniturilor din ultimele 6 luni și zilele lor (baza de calcul a indemnizației).</summary>
    public decimal BazaCalcul { get; init; }
    public int ZileBazaCalcul { get; init; }
    /// <summary>Procentul aplicat bazei (55, 65, 75 la codul 01; 0 dacă nu e trecut).</summary>
    public int ProcentIndemnizatie { get; init; }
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
    /// <summary>Doar în rectificativă: CNP-ul, numele sau prenumele declarate greșit înainte (gol când nu s-au schimbat).</summary>
    public string CnpAnt { get; init; } = "";
    public string NumeAnt { get; init; } = "";
    public string PrenAnt { get; init; } = "";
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
    /// <summary>Secțiunea B (pe contracte, condiții de muncă, concedii medicale și totaluri), sau null.</summary>
    public SectiuneB? B { get; init; }
    /// <summary>Secțiunea D: câte un rând pentru fiecare certificat medical de boală plătit în lună (cel mult 10).</summary>
    public IReadOnlyList<SectiuneD> D { get; init; } = [];
    /// <summary>Impozitul pe venit: E3 detaliat (cel puțin un rând), E1 pentru funcția de bază, E2 pentru celelalte.</summary>
    public IReadOnlyList<SectiuneE3> E3 { get; init; } = [];
    public SectiuneE1? E1 { get; init; }
    public SectiuneE2? E2 { get; init; }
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

/// <summary>
/// Secțiunea B a asiguratului: un rând B1 pentru fiecare contract (cel mult 5), B2 cu zilele și bazele CAS pe condiții
/// de muncă, B3 cu concediile medicale și B4 cu totalurile persoanei.
/// </summary>
public sealed record SectiuneB
{
    public required IReadOnlyList<SectiuneB1> B1 { get; init; }
    /// <summary>Lipsește când persoana n-a lucrat nicio zi și n-are bază CAS din salariu.</summary>
    public SectiuneB2? B2 { get; init; }
    /// <summary>Doar când persoana are concediu medical în lună.</summary>
    public SectiuneB3? B3 { get; init; }
    public required SectiuneB4 B4 { get; init; }
}

/// <summary>Un contract al asiguratului (<c>asiguratB1</c>).</summary>
public sealed record SectiuneB1
{
    /// <summary>Marca contractului (nu se scrie în declarație; spune de unde vine rândul).</summary>
    public required long Marca { get; init; }
    /// <summary>Tipul de asigurat (Nomenclatorul 5): 1 sau 51 (cu suma netaxabilă la salariul minim).</summary>
    public required int B1_1 { get; init; }
    /// <summary>Salariul de bază lunar brut din contract.</summary>
    public required decimal B1_sal1 { get; init; }
    /// <summary>Venitul brut din salarii realizat în baza contractului.</summary>
    public required decimal B1_sal2 { get; init; }
    public required int B1_2 { get; init; }
    public required string B1_3 { get; init; }
    public required int B1_4 { get; init; }
    /// <summary>Baza CAM.</summary>
    public required decimal B1_5 { get; init; }
    /// <summary>Ore lucrate efectiv în lună.</summary>
    public required int B1_6 { get; init; }
    /// <summary>Ore suspendate în lună.</summary>
    public required int B1_7 { get; init; }
    /// <summary>Ore și zile suspendate după legile din pandemie (doar tipurile 31 și 42): 0.</summary>
    public int B1_8 { get; init; }
    public int B1_9 { get; init; }
    /// <summary>Baza de calcul a indemnizației de șomaj.</summary>
    public required decimal B1_10 { get; init; }
    /// <summary>Total zile lucrate.</summary>
    public required int B1_15 { get; init; }
    /// <summary>Bazele indemnizațiilor după Legea 19/2020 (doar tipurile 31 și 42): 0.</summary>
    public decimal B1_16 { get; init; }
    public decimal B1_17 { get; init; }
}

/// <summary>Zilele lucrate și bazele CAS din salariu, pe condiții de muncă (<c>asiguratB2</c>).</summary>
public sealed record SectiuneB2
{
    /// <summary>Indicativul condițiilor deosebite sau speciale (Nomenclatorul 7); null în condiții normale.</summary>
    public int? B2_1 { get; init; }
    public required int B2_2 { get; init; }   // zile lucrate în condiții normale
    public required int B2_3 { get; init; }   // ... deosebite
    public required int B2_4 { get; init; }   // ... speciale
    public required decimal B2_5 { get; init; }   // baza CAS în condiții normale
    public required decimal B2_6 { get; init; }   // ... deosebite
    public required decimal B2_7 { get; init; }   // ... speciale
    /// <summary>Baza minimă de CAS (art. 146 alin. 5^6), pe condiții; 0 când baza nu e sub minim.</summary>
    public required decimal B2_5P { get; init; }
    public required decimal B2_6P { get; init; }
    public required decimal B2_7P { get; init; }
    /// <summary>Suma netaxabilă la salariul minim (doar la tipul 51) și câștigul brut realizat (baza + suma).</summary>
    public required decimal B2_5S { get; init; }
    public required decimal B2_5C { get; init; }
    public required decimal B2_6S { get; init; }
    public required decimal B2_6C { get; init; }
    public required decimal B2_7S { get; init; }
    public required decimal B2_7C { get; init; }
}

/// <summary>Concediile medicale ale lunii (<c>asiguratB3</c>).</summary>
public sealed record SectiuneB3
{
    /// <summary>Zilele de indemnizație plătite, pe condițiile de muncă ale contractului.</summary>
    public required int B3_1 { get; init; }
    public required int B3_2 { get; init; }
    public required int B3_3 { get; init; }
    /// <summary>Zile de indemnizație plătite din fondul de accidente de muncă (FAAMBP).</summary>
    public required int B3_4 { get; init; }
    /// <summary>Zile de concediu fără plată pentru creșterea copilului după primele 3 nașteri: 0.</summary>
    public int B3_5 { get; init; }
    /// <summary>Total zile lucrătoare de concediu medical (OUG 158/2005), cu prima zi neplătită.</summary>
    public required int B3_6 { get; init; }
    /// <summary>Baza CAS pe indemnizații: B3_12 + B3_13 − B3_7S.</summary>
    public required decimal B3_7 { get; init; }
    /// <summary>Din care diferența de indemnizație pentru luna anterioară (din 07/2026): 0 deocamdată.</summary>
    public decimal B3_7D { get; init; }
    public decimal B3_7S { get; init; }
    public decimal B3_7C { get; init; }
    /// <summary>Zile lucrătoare de concediu medical pentru accident de muncă sau boală profesională.</summary>
    public required int B3_8 { get; init; }
    /// <summary>Indemnizațiile de accident de muncă plătite din FAAMBP.</summary>
    public required decimal B3_9 { get; init; }
    /// <summary>Câte certificate de accident de muncă sau boală profesională (nu se scrie; e pentru C3_11 al angajatorului).</summary>
    public int CazuriAccident { get; init; }
    /// <summary>Indemnizațiile de accident de muncă plătite de angajator (primele 3 zile, Legea 346/2002).</summary>
    public required decimal B3_10 { get; init; }
    /// <summary>B3_9 + B3_10.</summary>
    public required decimal B3_11 { get; init; }
    /// <summary>Indemnizația de sănătate suportată de angajator (D_20).</summary>
    public required decimal B3_12 { get; init; }
    /// <summary>Indemnizația de sănătate suportată din FNUASS (D_21).</summary>
    public required decimal B3_13 { get; init; }
}

/// <summary>Totalurile asiguratului (<c>asiguratB4</c>).</summary>
public sealed record SectiuneB4
{
    /// <summary>Total zile lucrate: B2_2 + B2_3 + B2_4.</summary>
    public required int B4_1 { get; init; }
    public int B4_2 { get; init; }
    /// <summary>Baza pentru indemnizația de șomaj (suma B1_10).</summary>
    public required decimal B4_3 { get; init; }
    public required decimal B4_5 { get; init; }   // baza CASS
    public required decimal B4_6 { get; init; }   // CASS
    /// <summary>Baza CAS: B2_5 + B2_6 + B2_7 + B3_7.</summary>
    public required decimal B4_7 { get; init; }
    public required decimal B4_8 { get; init; }   // CAS
    /// <summary>Baza minimă de CAS (suma B2_5P + B2_6P + B2_7P) și CAS-ul pe ea.</summary>
    public required decimal B4_7P { get; init; }
    public required decimal B4_8P { get; init; }
    /// <summary>Baza și CAS pe indemnizațiile după Legea 19/2020 (doar tipul 31): 0.</summary>
    public decimal B4_18 { get; init; }
    public decimal B4_20 { get; init; }
    /// <summary>Baza minimă de CASS (art. 168 alin. 6^1) și CASS-ul pe ea.</summary>
    public required decimal B4_5P { get; init; }
    public required decimal B4_6P { get; init; }
    /// <summary>Suma netaxabilă (B2_5S + B2_6S + B2_7S + B3_7S) și câștigul brut realizat (B4_7 + B4_7S).</summary>
    public required decimal B4_7S { get; init; }
    public required decimal B4_7C { get; init; }
    /// <summary>CAS și CASS suportate de angajator (diferența până la baza minimă).</summary>
    public required decimal B4_8D { get; init; }
    public required decimal B4_6D { get; init; }
    /// <summary>Baza CAM (suma B1_5).</summary>
    public required decimal B4_14 { get; init; }
}

/// <summary>
/// Un certificat de concediu medical în secțiunea D (<c>asiguratD</c>). Certificatele pentru accident de muncă și boală
/// profesională (02, 03, 04) nu se declară aici: le decontează casa de pensii.
/// </summary>
public sealed record SectiuneD
{
    /// <summary>Data de început a certificatului inițial, la o continuare.</summary>
    public DateOnly? Data_CMI { get; init; }
    public required string D_1 { get; init; }   // seria
    public required string D_2 { get; init; }   // numărul
    public string D_3 { get; init; } = "";      // seria certificatului inițial
    public string D_4 { get; init; } = "";      // numărul certificatului inițial
    /// <summary>Data acordării.</summary>
    public DateOnly? D_5 { get; init; }
    /// <summary>Începutul și sfârșitul valabilității.</summary>
    public DateOnly? D_6 { get; init; }
    public DateOnly? D_7 { get; init; }
    /// <summary>CNP copil (codurile 09, 91, 92).</summary>
    public string D_8 { get; init; } = "";
    /// <summary>CNP pacient cu afecțiuni oncologice (codul 17).</summary>
    public string D_8a { get; init; } = "";
    /// <summary>Codul indemnizației.</summary>
    public required string D_9 { get; init; }
    /// <summary>1 = pacient dintr-un program național de sănătate.</summary>
    public int D_9a { get; init; }
    /// <summary>1 = indemnizația s-a diminuat cu o zi lucrătoare (prima zi neplătită, OUG 91/2025).</summary>
    public int D_9b { get; init; }
    /// <summary>Locul prescrierii.</summary>
    public required int D_10 { get; init; }
    public string D_11 { get; init; } = "";     // cod urgență medico-chirurgicală
    public string D_12 { get; init; } = "";     // cod boală infecto-contagioasă
    public string D_13 { get; init; } = "";     // numărul avizului medicului expert
    /// <summary>Zile lucrătoare suportate de angajator și din care plătite.</summary>
    public required int D_14a { get; init; }
    public required int D_14 { get; init; }
    /// <summary>Zile lucrătoare suportate din FNUASS și din care plătite.</summary>
    public required int D_15a { get; init; }
    public required int D_15 { get; init; }
    /// <summary>Total zile (D_14a + D_15a) și din care plătite (D_14 + D_15).</summary>
    public required int D_16a { get; init; }
    public required int D_16 { get; init; }
    /// <summary>Suma veniturilor din ultimele 6 luni, zilele lor și media zilnică (rotunjită la 2 zecimale).</summary>
    public required decimal D_17 { get; init; }
    public required int D_18 { get; init; }
    public required decimal D_19 { get; init; }
    /// <summary>Indemnizația suportată de angajator și diferența recalculată pentru luna anterioară (CM în continuare).</summary>
    public required decimal D_20 { get; init; }
    public decimal D_20a { get; init; }
    /// <summary>Indemnizația suportată din FNUASS și diferența recalculată pentru luna anterioară.</summary>
    public required decimal D_21 { get; init; }
    public decimal D_21a { get; init; }
    /// <summary>Codul de boală (diagnosticul); „RM” la riscul maternal (15).</summary>
    public required string D_23 { get; init; }
    /// <summary>Procentul aplicat bazei (55, 65, 75), doar la codul 01.</summary>
    public int? D_28 { get; init; }
}

/// <summary>
/// Un rând din secțiunea E3 (impozitul pe venit, detaliat): veniturile persoanei de același tip de asigurat, la funcția
/// de bază (E3_3 = 1) sau în afara ei (2), din luna declarației (E3_4 = „P”).
/// </summary>
public sealed record SectiuneE3
{
    /// <summary>Secțiunea asiguratului: „A” sau „B”.</summary>
    public required string E3_1 { get; init; }
    /// <summary>Tipul de asigurat, același ca în A_1 / B1_1.</summary>
    public required int E3_2 { get; init; }
    /// <summary>1 = funcția de bază, 2 = venit în afara funcției de bază.</summary>
    public required int E3_3 { get; init; }
    /// <summary>„P” = venit din luna declarației, „A” = din altă perioadă (cu E3_5, E3_6, E3_7).</summary>
    public string E3_4 { get; init; } = "P";
    public string E3_5 { get; init; } = "";
    public string E3_6 { get; init; } = "";
    public int E3_7 { get; init; }
    /// <summary>Venitul brut, cu tichetele de masă.</summary>
    public required decimal E3_8 { get; init; }
    /// <summary>Din care prime și stimulente (prime și premii).</summary>
    public decimal E3_61 { get; init; }
    /// <summary>Din care venituri asimilate salariilor (0 la spital).</summary>
    public decimal E3_59 { get; init; }
    /// <summary>Din care avantaje în bani și în natură (aici doar tichetele de masă, E3_10).</summary>
    public decimal E3_60 { get; init; }
    public decimal E3_10 { get; init; }
    /// <summary>Din care venituri neimpozabile (art. 76 alin. 4 și 4^1): 0 la spital.</summary>
    public decimal E3_69 { get; init; }
    public decimal E3_90 { get; init; }
    /// <summary>Contribuțiile sociale obligatorii reținute: șomaj, CAS, CASS.</summary>
    public required decimal E3_9 { get; init; }
    /// <summary>Venitul și impozitul scutite pentru persoanele cu handicap grav sau accentuat (art. 60 pct. 1).</summary>
    public decimal E3_23 { get; init; }
    public decimal E3_24 { get; init; }
    /// <summary>Persoanele în întreținere (doar la funcția de bază).</summary>
    public int E3_11 { get; init; }
    /// <summary>Deducerea personală = de bază (E3_121) + suplimentară (E3_122 = tânăr E3_1221 + copii în școală E3_1222).</summary>
    public decimal E3_12 { get; init; }
    public decimal E3_121 { get; init; }
    public decimal E3_122 { get; init; }
    public decimal E3_1221 { get; init; }
    public decimal E3_1222 { get; init; }
    /// <summary>Alte deduceri: cotizația de sindicat și reținerile deductibile.</summary>
    public decimal E3_13 { get; init; }
    /// <summary>Venitul bază de calcul al impozitului.</summary>
    public required decimal E3_14 { get; init; }
    /// <summary>Impozitul reținut (pe salariu, pe tichete și pe norma de hrană).</summary>
    public required decimal E3_15 { get; init; }
    /// <summary>Suma încasată: venitul brut fără contribuții și impozit.</summary>
    public required decimal E3_16 { get; init; }
}

/// <summary>Veniturile de la funcția de bază (asiguratE1): totalurile rândurilor E3 cu E3_3 = 1.</summary>
public sealed record SectiuneE1
{
    public required decimal E1_1 { get; init; }   // venit brut
    public required decimal E1_2 { get; init; }   // contribuții
    public required int E1_3 { get; init; }       // persoane în întreținere
    public required decimal E1_4 { get; init; }   // deducerea personală = E1_41 + E1_42
    public required decimal E1_41 { get; init; }
    public required decimal E1_42 { get; init; }  // = E1_421 + E1_422
    public required decimal E1_421 { get; init; }
    public required decimal E1_422 { get; init; }
    public required decimal E1_5 { get; init; }   // alte deduceri
    public required decimal E1_6 { get; init; }   // baza impozitului
    public required decimal E1_7 { get; init; }   // impozit
}

/// <summary>Veniturile în afara funcției de bază (asiguratE2): totalurile rândurilor E3 cu E3_3 = 2.</summary>
public sealed record SectiuneE2
{
    public required decimal E2_1 { get; init; }   // venit brut
    public required decimal E2_2 { get; init; }   // contribuții
    public required decimal E2_3 { get; init; }   // baza impozitului
    public required decimal E2_4 { get; init; }   // impozit
}
