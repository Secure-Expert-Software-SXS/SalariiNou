# Calculul salariului lunar – specificație extrasă din programul vechi

Sursa: `legacy/forms/fispers.scx.txt`, metoda `Pagini.CalculSalariu.btnCalculPag.Click` (liniile ~8479–10381),
plus metodele ajutătoare din același fișier și din `legacy/progs/proced.prg.txt`. Numerele de linie din
paranteze se referă la `fispers.scx.txt` dacă nu se spune altfel.

Acest document descrie **ce face programul vechi**, nu neapărat ce spune legea. Unde cele două diferă, se
notează explicit; decizia finală o ia Andrei împreună cu un specialist în salarizare.

## Concepte

- **Marca**: identificatorul angajatului într-un contract. O persoană (CNP) poate avea mai multe mărci
  (cumul de funcții, gărzi pe contract separat).
- **Sub-perioade** (`cFisPers`): luna se împarte în perioade în care salariul tarifar, funcția sau locul de muncă
  sunt constante. Majoritatea pașilor se calculează pe fiecare sub-perioadă și apoi se însumează.
- **ZileLunaL**: zilele lucrătoare din lună (din calendarul cu zile libere).
- **Ore regim (OreRegLuc)**: orele normei zilnice (de obicei 8; 7 sau 6 pentru unele locuri de muncă).
- **Parametrii lunii** (`parlun`): salariu minim (SM), salariu mediu, procente contribuții, spor de noapte etc.
- **Setări** (`setari`, citite cu `Get_Setare_Id(n)`): vezi `04-setari.md`.

## Pași, în ordinea din cod

### A. Pregătire (~8542–8670)
1. Zile lucrătoare în lună; condiții de rulare; salariu tarifar special pentru persoane cu handicap.
2. Verificarea tipului de contract (contract de muncă, cumul funcții, timp parțial, gărzi).
3. Verificarea și corectarea concediilor: suprapuneri între concedii, CM corecte.

### B. Calculul propriu-zis
4. **Activ sau nu** (~8675): activ dacă perioada contractului (data angajării – data încetării) atinge luna.
5. **Zile neangajat** (~8723) = ZileLunaL − zile lucrate în sub-perioade.
6. **Persoane în întreținere** (~8735): numărul din `dedang` cu `Pi = adevărat`.
7. **Salariu tarifar** (~8742) = Σ (SalTarifar / ZileLunaL × ZileLuc) pe sub-perioade, rotunjit.
8. **Ore speciale** (~8759) din `OreSpeciale`: ore la 150/200/300%, noapte, absențe, absențe nemotivate,
   zile nelucrate, ore de penalizare, ore duble, zile de repaus. Dacă setarea 101 = 1, gărzile neefectuate
   (setarea 100) scad din orele de penalizare.
9. **Concedii** (~8802): ore CO, evenimente speciale (CE), zile libere copii școală (CoZLCS), CM.
10. **Zile CM** (~8854) și **ture de 12 ore** (~8921).
11. **Indemnizația de conducere și salariul de merit** (~8940–9094): sporuri de tip 4 (conducere) și 6 (merit)
    din `spang`, proporțional cu zilele de valabilitate; baza pe zi = SalTarifar/ZileLunaL (sau dublu dacă nu e
    „salariu pe 8 ore”). Nu se aplică pe contractele de tip „GARZI”.
12. **Salariul de bază** (~9095), pe sub-perioadă:
    - `SalBazaRlz` = tarifar/ZileLunaL × ZileLuc + IndCond + SalMerit
    - `SalBaza` = rotunjit(tarifar propor./ZileLuc × OreLucrate) + rotunjit(IndCond/ZileLuc × OreLucrate)
      + rotunjit(SalMerit/ZileLuc × OreLucrate)
13. **Sporul de vechime** (~9127): procentul din `sporvec` pentru anii de vechime (dacă anii = limita
    superioară, se ia tranșa următoare). Spor = rotunjit(SalBazaRlz/ZileLuc × OreLucrate × procent/100).
14. **Celelalte sporuri** (~9155, `sporuriangajat_calcul` ~3167): sporuri procentuale sau valori fixe, cu
    plafonări (spor doctorat: setările 153–155; plafonare sporuri; anulări de sporul COVID).
15. **Spor suplimentar / tură** (~9158): `Sp_15_Proc` × bază; setarea 63 decide dacă se aplică și la CO.
16. **Ore de noapte** (~9182) = rotunjit(bază / ZileLuc / OreRegLuc × SporNoapte% × OreNoapte).
    Baza poate fi suprascrisă de setarea 79. Zero pe contractele „GARZI”.
17. **Ore suplimentare** (~9214) la 150/200/300%, bază din setarea 80. **Ore duble** (~9278), procent din
    setarea 128, bază din setarea 78.
18. **Concediu de odihnă** (~9323) din media istoricului (`setvaloaresalariupentrucoistoric` ~3012);
    **evenimente speciale** (~9350); **zile libere copil școală** (~9371).
19. **Concedii medicale** (~9406): `CmSoc` (plătit de unitate) + `CmAsig` (FNUASS) + diferențe; baza de calcul
    pe ultimele 6 luni (`bazacalculcm` ~521, `concediimedicale` ~606, cod 10 în `calcul_cm_cod_10` ~2009).
    Neplata primei zile de CM: setările 156–159.
20. **Alte sporuri manuale** (~9417), **prime** (~9426), **gărzi** (~9442, `garzi_normal` ~1573),
    **CO din istoric** (~9455), **indemnizații OG 42/2023 și OUG 63/2023** (~9461, `calculsume_oug632023` ~3890),
    **norma de hrană** (~9471, valoare din setarea 127).
21. **Venit brut** (~9490):
    - `VenitBrut1` = SalBaza + SumOreSup + SumaNoapte + ValDuble + SporVec + SporCFP + Sp_15_Val + Spor2
      + Premii + Diferente + IndCO + Val_CE + Val_CoZLCS + Prime + Garzi + SumCmp1802 + IndGd_O63 + IndAs_O63
      + IndZl_O63
    - `VenitBrut` = VenitBrut1 + CmSoc + CmAsig + CmAcc
22. **Ore de penalizare** (~9526), **tichete de masă** (~9596): număr = zile lucrate; valoarea unui tichet din
    setarea 77. **Număr de clase** (~9630).
23. **Suma neimpozabilă pentru salariul minim** (~9635): dacă salariul de încadrare = SM, se calculează
    `DeducereSalMin` (200/300 lei, conform legii din acea perioadă); scade din baza CAS/CASS și din impozit.

### C. Contribuții și impozit (~9647–10183)
Totul rulează într-o buclă: dacă netul depășește plafonul din setarea 149, norma de hrană se anulează și
contribuțiile se recalculează.

24. **Cumul de funcții** (~9650): se adună bazele și contribuțiile deja calculate pe celelalte mărci ale
    aceluiași CNP (`loContributiiAngajat`), ca suma pe CNP să nu aibă diferențe de rotunjire.
25. **Șomaj** (~9703): bază = VenitBrut − Prima2 − CmAsig − CmAcc − DeducereSalMin (+ norma de hrană, după
    setări; + Prima2 dacă setarea 67 = 1). Pensionarii nu plătesc. Procent din `parlun.SomajSal` (0% acum).
    Dacă baza > 0 și rezultatul rotunjit e 0, se pune 1 leu.
26. **CAS 25%** (~9725):
    - bază salariu = VenitBrut − CmSoc − CmAsig − CmAcc − DeducereSalMin (+ norma de hrană, după setări)
    - bază CM = max(CmSoc + CmAsig − partea de accident de muncă, 0)
    - plafonare opțională la N salarii medii (setarea 124), pe CNP
    - CAS pe CNP calculat pe totalul bazelor, din care se scade CAS-ul deja reținut pe celelalte mărci
    - **CAS la nivelul salariului minim**: dacă baza totală e sub SM proporțional cu timpul lucrat
      (ore lucrate + CO + CE + zile gardă), diferența de CAS e suportată de unitate (`CasUnit`), cu excepțiile
      prevăzute (scutiți, `VBr_DepMin`, venit brut 0).
27. **CASS 10%** (~9808): aceeași logică; din 2024 baza include și CM, mai puțin codurile din setarea 150;
    opțional CASS și pe tichete de vacanță (setarea 152); plafonare la N salarii medii (setarea 125);
    diferența până la SM suportată de unitate (`CassUnit`).
28. **Venit net** (~9876) = VenitBrut − Șomaj − CAS − CASS.
29. **Baza de impozitare** (~10069) = VenitNet − deducere personală − CM cod 08 (maternitate) − sindicat (dacă e
    membru) − SMSR − FSMAPR (setările 87, 92), rotunjit; zero dacă angajatul e scutit (handicap, setarea 53,
    sau marcat fără impozit).
30. **Impozit 10%** (~10074–10117) = rotunjit((baza − DeducereSalMin) × cota din `grilaimp`), cu impozitul pe
    norma de hrană separat; la cumul de funcții se calculează pe CNP și se scade impozitul deja reținut.
31. **Impozit pe tichete de masă și pe norma de hrană** (~10118–10180), doar pentru plătitorii de impozit.

### D. Rețineri și rest de plată (~10187–10301) – detalii în secțiunea de implementare de mai jos
32. Rețineri din `retang` pentru luna curentă: avans, avans CO, sindicat, popriri, chirii, garanții,
    comision CEC, CAR, rate, OAMR, Colegiul Medicilor etc. Dacă brutul e format numai din prime, nu se rețin.
    Dacă netul real ≤ 0, toate reținerile lunii se anulează.
33. **Rest de plată** = VenitNet − Impozit − Rețineri + Spor21 (+ norma de hrană dacă nu e inclusă în brut).
    Suma pe card = restul de plată (setarea 102).

### E. Verificări finale (~10302–10381)
34. Salariul de încadrare conform OUG 20/2016 (`verificasalincadrare_oug20_2016` ~2372).
35. Salariu sub salariul minim (cu salariul minim pentru studii superioare și peste 1 an vechime).
36. Ajutor de deces; burse pentru rezidenți (setările 103–105).
37. La calculul pentru toți: listă de probleme (rest de plată negativ, spor de vechime schimbat, grade/gradații
    eronate, salariu nediminuat conform Legii 118/2010).

## Deducerea personală (din 2023) – `setdeducerepersonala_2023` (~3725)

Se acordă doar pentru contractul de muncă de bază (`TipContractM = "CONTRACT DE MUNCA"` și
`TipLocM = "PRINCIPAL"`), în funcție de venitul brut lunar și de numărul de persoane în întreținere (maxim 4).

| Venit brut | 0 pers. | 1 pers. | 2 pers. | 3 pers. | 4+ pers. |
| --- | --- | --- | --- | --- | --- |
| 1 – SM | 20% | 25% | 30% | 35% | 45% |
| fiecare tranșă de 50 lei peste SM | −0,5 pp | −0,5 pp | −0,5 pp | −0,5 pp | −0,5 pp |
| SM+1951 – SM+2000 | 0% | 5% | 10% | 15% | 25% |
| peste SM+2000 | 0 | 0 | 0 | 0 | 0 |

Deducere = trunchiat(SM × procent / 100). În noul program procentele, pasul de 50 lei, scăderea de 0,5 pp, plafonul
de 2.000 lei, deducerea pentru tineri și pentru copii sunt parametri legali cu perioadă (`Deducere…`), nu cod. **Greșeli în programul vechi:** tranșa SM+1251–1300 are 0,12% în loc
de 12% la o persoană, iar tranșa SM+1751–1800 are 0,07% în loc de 7%. Noul program folosește valorile din lege
(procentul se calculează din formulă, nu dintr-un tabel scris de mână). Peste deducerea de bază se adaugă deducerea
suplimentară (`setdeduceresuplimentara` ~3829): 15% din SM (trunchiat) pentru tinerii sub 26 de ani cu venit brut până
la SM+2.000, plus 100 lei pentru fiecare copil sub 18 ani înscris la școală (din `dedang`). Vârsta se
ia din CNP (`AniFromCNP`): în luna nașterii persoana e socotită încă cu vârsta anterioară.

## Contribuțiile unității

Calculate separat în `legacy/progs/proced.prg.txt`, `SumeUnitate` (~1367; varianta veche `SumeUnitate2017`
~1705): CAM, fond handicap, CAS/CASS suportate de unitate la nivelul salariului minim etc. Trebuie documentate
în detaliu înainte de etapa de rapoarte și note contabile.

## Detalii descoperite la implementare (pașii 4–13)

Cod: `src/Salarii.Calcul/CalculSalariu.cs` (intrare: `IntrareAngajat` + `ParametriLuna`, ieșire: `RezultatCalcul`).
Teste: `tests/Salarii.Teste/Calcul` și `Golden`.

- **Câmpurile „Ore…” numără zile**: `OreLucrate`, `OreCO`, `OreCM`, `OreAbs` sunt zile lucrătoare.
- **Numele coloanelor**: în cod apar numele lungi din `luna.dbc` (`DataContractM`, `DataIncetare`, `TipContractM`,
  `Pers_Intretinere`), în fișierul DBF sunt tăiate la 10 caractere (`DATACONTRA`, `DATAINCETA`, `TIPCONTRAC`).
- **Doar angajații activi sunt calculați** (bifa „DOAR Angajatii activi”, implicit pusă). Fișele celorlalți păstrează
  valori vechi, deci testul golden compară doar fișele cu `ACTIV = adevărat`.
- **Sub-perioade** (`creare_cursor`): rândurile din `SalariiTarifare` ordonate după `DE_LA`; doar primul e tăiat la
  începutul lunii și doar ultimul la sfârșit; apoi toate sunt tăiate la data angajării / încetării.
- **Concediile medicale** luate în calcul sunt cele cu `LUNA` = luna de calcul (filtrul din procedura `filtre`).
  Codul de indemnizație 10 nu scade zile lucrate.
- **Salariul tarifar de pe fișă**: calculul folosește valoarea proporțională, dar la final (~10272) fișa primește
  salariul întreg dacă luna are o singură sub-perioadă (ultimul rând din tabel început până la sfârșitul lunii).
- **Ciudățenii păstrate intenționat** (de discutat cu un specialist):
  - sporul de vechime de pe fișă e cel al **ultimei** sub-perioade, nu suma pe sub-perioade;
  - la salariul de merit procentul e cel găsit în **ultima zi lucrătoare** a sub-perioadei (0 dacă atunci nu e merit),
    iar valorile fixe de merit se adună pe fiecare sub-perioadă;
  - la indemnizația de conducere se adună procentul chiar și la modul „Suma fixa”;
  - sporul de vechime: dacă anii sunt egali cu limita de sus a tranșei se ia tranșa următoare (deci practic
    „de la ≤ ani < până la”); la limita de sus a ultimei tranșe (70 de ani) procentul devine 0.
- **Rotunjirea**: `Rotunjire.LaLeu` rotunjește întâi la 9 zecimale, ca resturile împărțirii în `decimal` să nu mute
  o valoare exactă de x,5 sub jumătate.

### Ce verifică testul golden pe septembrie 2026

Toți cei 295 de angajați activi au valori identice cu programul vechi pentru `ZileLucrat`, `SalTarifar`, `OreLucrate`,
`IndCond`, `SalMerit`, `SalBazaRlz`, `SalBaza`, `SpvProc`, `SporVec`. Datele lunii acoperă concedii și absențe,
contracte de gărzi, angajări și încetări în cursul lunii. **Nu** acoperă: spor de vechime nenul (grila are procente 0
din 2017), indemnizație de conducere, merit, două salarii tarifare în aceeași lună. Acestea sunt verificate doar cu
teste construite după codul vechi; trebuie confirmate pe lunile istorice (setarea 138).

## Detalii descoperite la implementare (pașii 14–20)

Cod: `src/Salarii.Calcul/CalculSalariu.Sporuri.cs` (sporuri) și `CalculSalariu.OreSiConcedii.cs` (ore, concedii
plătite din salariu, prime, media din istoric). Setările folosite se citesc în `src/Salarii.Import/ConversieCalcul.cs`.

- **Tipul concediului** vine din `concang.ID → concedii.TIP → concedii_tip.TIP`: Odihna, Evenimente, FaraPlata,
  ZiLiberCopilSc. Orice alt tip (sau fără rând în nomenclator) contează ca **absență** (`OreAbs`). Câmpul
  `concedii.PLATIT` = fals marchează zilele de odihnă neplătite.
- **Sporuri** (`sporuriangajat_calcul`): toate în afară de tipurile 4/6 și de cele „incluse în salariul de bază”.
  - Suma fixă se împarte la zilele lucrătoare ale lunii; procentul se aplică la salariul de bază realizabil pe zi.
  - Zilele plătite sunt zilele lucrătoare din perioadă **fără niciun concediu sau concediu medical** (inclusiv cod 10,
    inclusiv concedii din alte luni), în perioada contractului.
  - Tipul ≥ 50 se plătește și în zilele de concediu de odihnă (intră în `IndCO`) și de evenimente (`Val_CE`).
  - Tipul 12 merge în `SporCFP` (pe zilele lucrate din sub-perioadă) și tot în concediu.
  - **Sporul Covid** (tipurile din setările 136 și 137; în date: 26 și 27) se plătește pe ore (`spang.NrOre`) și,
    dacă e mai mare, scade sporurile marcate în `Sporuri_Config` „SporAnulatBySporCovid” pentru acele ore.
    Când sporul Covid e mai mic, programul vechi îl scoate doar din `spang.Val_lc`, nu și din `Spor2` (păstrat).
  - **Plafonări**: `Plafonari` + `Plafonari_Cataloage` (cea mai mică sumă valabilă în lună); doctoratul separat,
    cu setările 153–155 (în 2026: maximum 500 lei).
  - La contractele cu „GARZI” toate sporurile de pe fișă sunt 0.
- **Ore de noapte / suplimentare / duble**: baza de calcul vine din setările 79 / 80 / 78; în date toate sunt câmpul
  `SalT201803` de pe fișă. La orele duble, cu altă bază decât salariul de bază, se împarte la zilele lucrătoare ale
  **lunii**, nu ale sub-perioadei. Orele suplimentare se plătesc cu 175%, 200%, 250% (scris în cod).
- **Concediul de odihnă**: salariul de bază realizabil × (1 + procent vechime) / zile lucrătoare × zile plătite, plus
  partea din sporuri și `Co_Platit`; pe fișă se rotunjește o singură dată, la final. Apoi, dacă media din **ultimele 3
  luni din istoric** (salariu de bază + sporuri permanente, pe zi lucrată) dă mai mult, se plătește media.
- **Zilele libere pentru copii** (școala online): 75% din salariul de bază pe zi, plafonat la 75% din salariul mediu.
- **Primele**: suma din `PrimeAng` cu data în luna de calcul, plus `Prima2` de pe fișă.
- **Diferențe intenționate față de programul vechi**:
  - un spor fără dată de sfârșit e considerat „fără sfârșit” (FoxPro îl sărea, din cauza comparației cu data goală;
    în date nu există astfel de rânduri);
  - media din istoric folosește doar lunile **dinaintea** lunii de calcul (FoxPro lua ultimele 3 din tabel), ca
    recalcularea unei luni vechi să dea același rezultat;
  - o setare 78–80 cu un nume de câmp necunoscut oprește calculul cu un mesaj (FoxPro folosea 0 fără să spună);
  - excepția scrisă de mână pentru marca 52 în decembrie 2020 (ore duble) nu e preluată.
- **Neverificat pe date** (în copie nu apare): sporul suplimentar (`Sp_15`, toate procentele sunt 0) și partea lui din
  concediu – programul vechi folosește acolo valori rămase de la ultima sub-perioadă, am presupus la fel; sporurile
  „pe gărzi” (mod de calcul cu „garzi”) – deocamdată calculul se oprește cu mesaj; **sporurile permanente din istoric**
  (`ValSpi`, din `State_Plata.dbf` al fiecărei luni din dosarul de istoric, setarea 138) – fără dosar se folosește 0.
- `OreCM` de pe fișă e rescris de pasul concediilor medicale (zilele plătite); se compară acolo.

### Ce verifică testul golden (pașii 14–20)

Toți cei 295 de angajați activi au valori identice pentru `OreCO`, `Ore_CE`, `Ore_CoZLCS`, `Ore_CMFP`, `OreAbs`,
`Spor2`, `AlteSp`, `SporCFP`, `Sp_15_Val`, `OreNoapte`, `SumaNoapte`, `Ore150/200/300`, `ValOre150/200/300`,
`Ores100`, `SumOreSup`, `OreDuble`, `ValDuble`, `ZileRepaos`, `IndCO`, `Val_CE`, `Val_CoZLCS`, `Prime`, `Premii`,
`Diferente`. În date apar: 172 de angajați cu sporuri, 140 cu concediu de odihnă, 11 cu evenimente, 107 cu ore duble,
sporul Covid pe ore, plafonarea doctoratului, 14 sporuri plafonate (`Plafonari`, 300 lei) și 43 de angajați cu
concediul de odihnă plătit din media pe 3 luni din istoric (cu sporurile permanente din istoric = 0, rezultatul e
identic, deci nici programul vechi nu le-a găsit). Nu apar (verificate doar cu teste construite): ore de noapte și
suplimentare, zile libere pentru copii, prime, spor CFP, spor suplimentar.

## Detalii descoperite la implementare (concedii medicale, gărzi, OUG 63, normă de hrană, venit brut)

Cod: `src/Salarii.Calcul/CalculSalariu.ConcediiMedicale.cs` și `CalculSalariu.GarziSiBrut.cs`. Ordinea pașilor în
`CalculSalariu.Calculeaza`: … zile libere copii → **concedii medicale** → prime → **gărzi** → CO din istoric →
**OUG 63** → **normă de hrană** → **cod 10** → **venit brut și penalizări**.

- **Concedii medicale** (`concediimedicale` ~606):
  - Se plătesc certificatele din `concmang` cu `LUNA` = luna de calcul, în ordinea datei de început.
  - Indemnizația pe zi (`CUANT_INDE`) e cea salvată pe certificat; baza de calcul (`bazacalculcm`) nu se recalculează
    lunar, ci la introducerea certificatului (`IndemnizatieConcediuMedical`, vezi docs/08, „API pentru concediile
    medicale”; verificat pe copie: media și indemnizația pe zi identice la toate certificatele din 2025–2026, baza din
    istoric identică la 107 din 110 certificate cu istoric complet, 3 fiind corectate de mână în programul vechi).
  - **Prima zi neplătită** (setările 156–157, perioada în care se aplică): plata începe a doua zi la certificatele
    inițiale fără motiv de neplată (`MOTNURTZI1`). În afara perioadei se folosește data salvată (`DATAS_SUME`).
  - **Cine plătește**: zilele certificatului se numără de la 0 (plus zilele certificatului inițial la continuări și
    zilele din lunile anterioare); tranșele din `CONFCM` spun ce zile plătește unitatea („Societate”) și ce zile
    asigurările. Zilele se numără calendaristic sau lucrător, după prima tranșă a tipului; se plătesc doar zilele
    lucrătoare, cu indemnizația pe zi rotunjită la 8 zecimale; suma se rotunjește la leu la final.
  - Zilele (nu și sumele) se trec pe fișă doar dacă luna lui `DATAS_SUME` = luna lui `XDE_LA` (ca în FoxPro).
  - `concmed.BASS` / `FAAMBP` decid dacă partea asigurărilor e din bugetul asigurărilor sau accident de muncă
    (`CmAcc`, `ZileCmAcc`). Pe fișă nu intră tipul 6 și codul 10.
  - `CmSoc` / `CmAsig` primesc și diferențele introduse manual (`DifCmSoc`, `DifCmAsig`).
- **Cod 10** (reducerea timpului de lucru cu 1/4, `calcul_cm_cod_10` ~2009): în zilele certificatului salariul de bază
  e 3/4, iar 1/4 e indemnizație (cel mult 25% din media zilnică × zile). Ca în FoxPro: la `OreCM` se adună suma de
  accident de muncă, nu zilele, și o valoare rămasă din iterația anterioară se poate aduna la alt certificat.
  **Neverificat pe date**: în copie nu există certificate cu cod 10.
- **Gărzi** (`garzi_normal` ~1573): valoare = rotunjit(bază / ore lunare × ore gardă × procent / 100) + `VAL_SUPL`.
  - Baza e formula tipului de gardă (`garzi.FORMULA`, în date `SalT201803`), din perioada de salariu în care cade garda.
  - Ore lunare: `garzi_ore` (după orele pe zi) dacă tipul are „NrMediuOreLucratoare”, altfel ore pe zi × zile
    lucrătoare ale lunii.
  - Gărzile nu se plătesc deloc dacă angajatul nu are zile lucrătoare, nu are regim de ore sau e toată luna fără plată.
  - **Gărzi neplătite** (setările 100–101): tipurile din setarea 100 nu se plătesc, iar orele lor se scad din orele de
    penalizare (garda „acoperă” orele datorate).
  - **Greșeală în programul vechi**: dacă salariul se schimbă în timpul lunii, totalul gărzilor se scrie și pe prima
    perioadă, deci gărzile de după schimbare intră **de două ori** în venitul brut. **Corectat** în noul program
    (decizia lui Andrei, decembrie 2026): fiecare perioadă își păstrează gărzile ei. În septembrie 2026 nu apare;
    într-o lună în care apare, testul golden va avea o diferență explicabilă la `VenitBrut1`/`VenitBrut`.
- **OUG 63/2023** (`calculsume_oug632023` ~3890; în FoxPro „OG 42/2023”): categoria angajatului (`TIPANG_O63`, sau
  din nomenclatorul de funcții dacă e „ConformFunctie”).
  - Medici primari/specialiști: 500 lei la o linie de gardă, 1.000 la două; rezidenți 250 / 500; biologi 500 la două.
    Numărul de linii = Σ `NRLINIIO63` pe gărzile lunii. Cu setarea 147, medicii primari și biologii fără alt contract
    în unitate (alt contract cu același CNP, care nu e de gărzi) nu primesc suma.
  - Asistenți/tehnicieni: 500 lei; cu setarea 146, proporțional cu zilele lucrate (+ CO și evenimente, setarea 148).
  - Asistenți și „Altul”: 100 lei pe zi de repaus lucrată, cel mult 300.
- **Norma de hrană** (~9472): setarea 127 × zile lucrate / zile lucrătoare (sau valoarea manuală; 0 la „fără bonuri”).
  Intră în venitul brut (setarea 131) și/sau în baza CAM (setarea 133). **Programul vechi o anulează** (și o scade din
  `VenitBrut1`, `VenitBrut`, `BazaCam`) dacă salariul net depășește setarea 149 (6.000 lei); vezi pasul
  contribuțiilor.
- **Venitul brut** (~9489) se adună pe perioadele de salariu; prima perioadă primește și sumele care există doar pe
  fișă (CO, premii, diferențe, prime fără `Prima2`, OUG 63, concedii medicale). `SumCmp1802` se adună pe fiecare
  perioadă (ca în FoxPro). La contractele de gărzi sumele de pe perioade nu se anulează.
- **Penalizări** (~9526): pe fiecare perioadă, (venit brut 1 − ore suplimentare − noapte) / (zile lucrate + CO + CE +
  zile libere copii) / ore pe zi × ore de penalizare; suma se rotunjește o singură dată. Ora e dublă la funcțiile UMF
  fără „salariu pe 8 ore”. Venitul brut nu scade sub 0. `BazaCam` = venit brut 1 + CM plătit de unitate.

### Ce verifică testul golden (concedii medicale … venit brut)

Toți cei 295 de angajați activi au valori identice pentru `OreCM`, `OreCMSoc`, `OreCmAsig`, `ZileCmAcc`, `CmSoc`,
`CmAsig`, `CmAcc`, `ZiCm_Cod10`, `Garzi`, `IndGd_O63`, `IndAs_O63`, `IndZl_O63`, `NormaHrana`, `OrePen`, `SumaPen`,
`VenitBrut1`, `VenitBrut`, `BazaCam`, iar cele 5 certificate medicale ale lunii au aceleași valori în `concmang`
(`DATAS_SUME`, `ZILE_LC`, `VAL_LC`, zilele și sumele pe plătitor). La 24 de angajați programul vechi a anulat norma de
hrană (net peste 6.000 lei); de la pasul contribuțiilor anularea e calculată de motor, iar testul compară direct.
În date apar: 20 de angajați cu gărzi, 17 cu OUG 63 pentru gărzi, 105 asistenți, 101 cu zile de repaus, 193 cu normă de
hrană, 1 cu penalizare, 2 cu CM plătit de unitate și 2 din asigurări. Nu apar (verificate doar cu teste construite):
cod 10, accident de muncă, neplata primei zile, gărzi neplătite, gărzi pe două perioade de salariu.

## Detalii descoperite la implementare (contribuții, deducere, sindicat, impozit)

Codul e în `src/Salarii.Calcul/CalculSalariu.Contributii.cs`, parametrii în `IntrariFiscale.cs`.

- **Bucla normei de hrană** (~9699): șomaj → CAS → CASS → venit net → rețineri → deducere → sindicat → SMSR/FSMAPR →
  impozit → tichete → impozit pe norma de hrană. Dacă norma ≠ 0 și (VenitBrut − CASS − CAS − șomaj − impozit −
  impozit NH − impozit tichete) > setarea 149, norma devine 0, se scade din `VenitBrut1`, `VenitBrut`, `BazaCam` și
  bucla se reia.
- **Cumulul pe CNP** (setarea 91): se adună valorile deja salvate pe mărcile mai mici ale aceluiași CNP; la CAS intră
  `BazaCasCmN` și `CasAngCmNp` (valorile dinaintea recalculării pe certificate). Testul golden calculează angajații în
  ordinea mărcilor. În copia de date nu există niciun CNP cu două contracte active.
- **Ciudățenii păstrate**: la CAS suportat de unitate se scade `CassUnit` de pe celelalte contracte, iar la CASS
  suportat de unitate se scade `CasUnit` (invers). Nu contează cât timp nu există cumul de funcții sub salariul minim.
- **CAS pe concediile medicale, pe certificat** (`PlafonareCas_201801_201806` ~2578): deși numele spune 2018, rutina
  rulează în orice lună în care angajatul are certificate plătite: baza CAS pe CM devine suma indemnizațiilor
  certificatelor (codurile 02 și 03 fără CAS), iar CAS-ul se rotunjește pe fiecare certificat. Plafonarea propriu-zisă
  din 2018 (35% din salariul minim de atunci) atinge doar certificatele începute în 2018 și nu e implementată.
- **Câmpuri întregi**: `BazaCasUn`, `BazaCassUn` și altele sunt de tip întreg în tabelul vechi; valoarea se rotunjește
  la salvare (cu datele de acum nu se poate distinge rotunjirea de trunchiere).
- **Sindicatul**: formula (nomenclatorul de sindicate pentru membri, setarea 51 / 52 altfel) se evaluează în FoxPro ca
  cod (`&`); noul program acceptă doar aritmetică simplă (`FormulaSimpla`). Numele din formulă sunt variabilele
  calculului: `VenitBrut1` e cel dinaintea anulării normei de hrană, `SalBazaZl` e salariul de bază calculat acum.
  Cu setarea 66 ≠ 1, `VenitBrut1` devine `(VenitBrut1 − Prima2)`. Regula FoxPro „între 0 și 1 leu devine 1” vine după
  rotunjire, deci nu se aplică niciodată. Rețineri SMSR (setările 87, 3, 86) și FSMAPR (92, 12, 93): deductibile din
  baza de impozit și, la nevoie, anulează cotizația de sindicat.
  - **Greșeală în programul vechi (corectată)**: când angajatul are concediu de odihnă sau evenimente speciale,
    `SetValoareSalariuPentruCoIstoric` (~3012) citește istoricul ultimelor 3 luni cu `Scatter Memvar`, iar variabila
    `SalBazaZl` rămâne cu salariul de acum 3 luni. Noul program folosește salariul lunii. În septembrie 2026 apare la
    un singur angajat (contract încheiat la jumătatea lunii: programul vechi a calculat cotizația pe luna întreagă);
    fiind nemembru, nu schimbă impozitul, dar cotizația intră în rețineri, deci suma de plată e mai mare cu diferența.
- **Deducerea pentru salariul minim** (`getsumadeduceresuplimentarasalminim` ~4206): 200 lei (ian.–iun. 2024) și
  300 lei (iul.–dec. 2024), doar pentru salariul de încadrare = SM și venit brut ≤ 4.000 lei; în 2026 nu se aplică.
  În noul program: parametrii `SumaNeimpozabila…`, cu perioadă (pentru 2025 trebuie verificat cu legea și adăugat).
- **CASS pe concedii medicale** (din 2024, `getbazacasscm` ~4087): codurile excluse/incluse sunt scrise în cod (setarea
  150 nu e folosită); s-au păstrat așa, ca parametri.
- **Impozitul** se ia din `grilaimp` (o singură tranșă de 10%); cu norma de hrană în brut, impozitul pe normă se
  calculează separat (`Imp_BM`) și se scade din impozitul pe salariu.
- **Tichete**: numărul se stabilește înainte de buclă; programul vechi folosea la prima trecere valoarea tichetelor
  salvată anterior pe fișă (pentru CASS pe tichete, setarea 152), noul program pe cea calculată acum. În copie nu
  există tichete.
- **Lunile dinainte de 2023** nu sunt suportate: deducerea personală veche nu e implementată (motorul refuză calculul).

### Ce verifică testul golden (contribuții … impozit)

Toți cei 295 de angajați activi au valori identice pentru `BazaSom`, `Suma1`, `SomajNh`, `BazaCas`, `BazaCasNp`,
`BazaCasCm`, `BazaCasCmN`, `Suma5`, `CasAng_Sal`, `CasAng_Cm`, `CasAngCmNp`, `BazaCasUn`, `CasUnit`, `CassSbSMin`,
`CasNh`, `BazaCassNp`, `BazaCass`, `Suma7`, `BazaCassUn`, `CassUnit`, `CasSbSMin`, `CassNh`, `VenitNet`, `DedPers`,
`BazaImp`, `Impozit`, `SalNetReal`, `NrBonuri`, `ValBonuri`, `ImpBonuri`, `ImpNormaHr`, `ImpNhTot` și `R_Sindic`,
cu o singură diferență explicată (`R_Sindic` la un angajat, vezi mai sus). Norma de hrană anulată: 24 de angajați,
identic cu programul vechi.

## Detalii descoperite la implementare (rețineri, rest de plată, final)

Codul e în `src/Salarii.Calcul/CalculSalariu.Plata.cs`.

- **Reținerile** se valorizează în bucla contribuțiilor (suma fixă = Val1 + comisioane, rotunjit; procentele din
  nomenclator), apoi (~10190) se împart în avans (`Retineri.Avans`), avans de concediu (`AvansCO`) și restul.
  `Retineri` de pe fișă = restul + avansuri + sindicat + impozit pe tichete + `ImpBMSupl` + impozit pe norma de hrană.
- **Salariu net ≤ 0** (`SalNetReal` = venit net − impozit): sindicatul, avansurile, totalul reținerilor și valorile
  din `retang` ale lunii devin 0.
- **De plată** (`DePlata`) = venit net − impozit − rețineri + `Spor21` (diferențe de net), plus norma de hrană dacă
  nu e inclusă în venitul brut (setarea 131).
- **Suma pe card**: cu setarea 102 = 1 e mereu egală cu suma de plată (dacă angajatul are număr de card); fără setare,
  o sumă deja scrisă pe fișă se păstrează (plată parțială pe card). `RestPlata` = de plată − suma pe card. Ramura
  pentru „salariul 13” (`lSal13`) nu e implementată.
- **Defalcarea reținerilor** (chirii, garanții, popriri, comision CEC, alte) e doar afișată pe fișă; tipul se compară
  ca în FoxPro (începutul textului), iar defalcarea se face doar dacă „netul” de la ~10115 e pozitiv.
- **Salariul de încadrare** (~10286) = salariul tarifar × norma zilnică (`RegLuc.Norma`, altfel `parlun.OreLucZi`,
  altfel 8) / orele zilnice ale angajatului, dacă regimul are `SalIntDubl`; altfel salariul tarifar. Se calculează la
  final, deci în aceeași lună calculul folosește valoarea salvată anterior (la deducerea pentru salariul minim).
- **Avertisment** (~10310): salariul de încadrare (dublat la cei fără „salariu pe 8 ore”) sub salariul minim (cel
  pentru studii superioare de la 2019, după vechime și funcție), dacă angajatul nu are toată luna fără plată. În
  programul vechi era mesaj sau rând în lista de probleme; aici e în `Plata.Avertismente`.
- **Ajutorul de deces** (`AjDeces`, după dată în lună) se scrie pe fișă și face fișa activă.
- **Bursa rezidenților** (`calcul_bursa_rezident` ~2135): tipul din `BurseRezidenti_TipBurse` (doar cu `UniqueId`);
  valoare și plafon din tip sau din setările 103/104; 0 dacă venitul brut fără gărzi depășește plafonul;
  proporțional cu zilele lucrate. `ValBursa` = bursa calculată + diferențele `ValBursa_D`.
- **Numerele de card** au fost golite la pseudonimizare; testul golden presupune card la toți (în programul vechi
  restul în numerar e 0 la toți). Scriptul `tools/anonimizare.py` pune acum cifre false în loc să le golească; la
  următoarea regenerare a copiei presupunerea nu mai e necesară.

### Ce verifică testul golden (rețineri … final)

Toți cei 295 de angajați activi au valori identice pentru `Avans`, `AvansCO`, `R_Sindic` (final), `Retineri`,
`DePlata`, `SumaCard`, `RestPlata`, `SalIncadra`, `Deces`, `ValBursa_C`, `ValBursa`, iar cele 212 rânduri de rețineri
ale lunii au aceeași valoare în `retang`. Singura diferență e cea explicată la sindicat (un angajat: 35 lei mai puțin
reținut, deci 35 lei mai mult de plată). În date: 238 de angajați cu rețineri, 266 cu sumă pe card, 29 cu salariu net
≤ 0. Nu apar (verificate doar cu teste construite): avans, avans de concediu, ajutor de deces, bursă, `Spor21`.

## Calculul pentru toți angajații (`btnCalculTotal` ~5282, `btnCalcul` ~5391)

Codul e în `src/Salarii.Calcul/CalculLuna.cs` (`CalculLuna.Calculeaza(angajați, parametri, cumulPeCnp)`).

- Angajații se calculează în ordinea mărcilor; la cumulul de funcții (setarea 91) sumele contractelor deja
  calculate ale aceluiași CNP intră în calculul următoarelor. Un angajat cu date greșite nu oprește calculul: apare
  în lista de probleme („nu au putut fi calculați”).
- Lista de probleme (în programul vechi `crsProbleme`, salvată ca fișier text) conține acum: rest de plată negativ,
  salariu de încadrare sub salariul minim, trecerea într-o nouă tranșă de vechime (luni de vechime = 0, ani = începutul
  unei tranșe, procentele din `sporvec.Proc2009`) și gradul / gradația care nu corespunde vechimii (setarea 84).
- **Diferență de comportament (de confirmat)**: programul vechi, cu setarea 85, **corecta singur** gradația în fișă
  înainte de calcul, iar cu setarea 83 mărea singur salariul tarifar la trecerea într-o nouă tranșă de vechime.
  Noul program doar semnalează; corectarea rămâne o acțiune a utilizatorului (de făcut în interfață, etapa 3).
- Contractele doar pentru gărzi **nu** mai apar în lista „sub salariul minim” (decembrie 2026): salariul lor tarifar e
  doar baza gărzilor (salariul din martie 2018), iar în noul program avertismentul oprește închiderea lunii. Programul
  vechi le semnala și pe ele, doar ca listă (testul complet, `docs/21-test-complet.md`).
- **Neimplementat încă**: verificarea salariului de încadrare față de anexele OUG 20/2016 și față de maximul pe
  funcție din unitate (`verificasalincadrare_oug20_2016` ~2372, setările 117–118), avertismentul de configurare pentru
  setările 124/125 lipsă, ramura „salariul 13”.
- Contribuțiile unității pe total (`SumeUnitate` din `proced.prg` ~1367): CAM-ul e în D112 (`CalculD112.Angajator`), iar
  vărsământul pentru persoanele cu handicap în `FondHandicap.cs` (`docs/20-fond-handicap-d100.md`).

În septembrie 2026: 0 gradații greșite (programul vechi le corectase deja), 1 angajat cu tranșă nouă de vechime,
14 contracte de gărzi sub salariul minim (nu mai apar în listă, vezi mai sus), 0 resturi de plată negative, 0 angajați necalculați.

## Date introduse în noul program (decembrie 2026)

- Un spor acordat fără dată de început sau de sfârșit (ex. „de la angajare”, „fără sfârșit”) acoperă toată luna de
  calcul. Programul vechi punea mereu date (31.12.2099 sau 2999 pentru „fără sfârșit”), deci rezultatele pe datele
  vechi nu se schimbă (golden 295/295).
- La angajare, încadrarea ia orele pe zi și „salariul pentru 8 ore” din regimul de lucru ales, iar gradația (și
  gradul) din grila de vechime, după vechimea din luna de lucru. Încadrarea folosită de calcul e cea valabilă la
  începutul lunii (ca în programul vechi); salariul se ia pe zile, cu schimbările din timpul lunii.

## Ce înseamnă „gata” pentru motorul de calcul

Pentru fiecare angajat din `fispers.dbf` (luna septembrie 2026, copia anonimizată), noul motor produce aceleași
valori ca programul vechi pentru: `SalBaza`, `SporVec`, `VenitBrut1`, `VenitBrut`, `Suma1` (șomaj),
`Suma5` (CAS), `Suma7` (CASS), `VenitNet`, `BazaImp`, `Impozit`, `Retineri`, `RestPlata`. Orice diferență e
fie corectată, fie explicată și aprobată (ex. greșelile de mai sus).
