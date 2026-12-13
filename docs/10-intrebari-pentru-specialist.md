# Întrebări pentru un specialist în salarizare

Lista întrebărilor la care programul are nevoie de răspuns de la cineva care a lucrat la salarizarea unui spital.
Răspunsurile se trec aici, sub fiecare întrebare, cu data; apoi se modifică programul și se taie întrebarea.
Ultima actualizare: 11 decembrie 2026. Întrebările încă deschise (și cele noi, 40–42) au plecat la specialist în
„Intrebari salarii - runda 2.txt” (în acest dosar).

Cum se citește: **Răspuns** = ce a spus specialistul; **Program** = ce face programul nou și ce rămâne de făcut.

## A. Valori din lege (de confirmat)

1. ~~**CAM:** spitalul plătește 2,25%?~~ Lămurit (7 și 9 decembrie 2026).
   - **Răspuns:** 2,25% din brut, fără concediile medicale plătite din FNUASS; baza se păstrează pe fiecare angajat.
   - **Program:** la fel (`SumeUnitate`, D112).
2. **Suma netaxabilă la salariul minim (200 de lei din iulie 2026):** condițiile sunt corecte? Câți salariați cu
   salariul minim are spitalul?
   - **Răspuns (9 dec.):** specialistul a descris deducerea personală, nu suma netaxabilă:
     - deducerea de bază după grila din lege, care se actualizează cu salariul minim;
     - 15% în plus pentru cei sub 26 de ani cu venit sub salariul minim + 2.000 de lei;
     - 100 de lei pentru fiecare copil sub 18 ani aflat la școală.
   - **Program:** deducerea e așa (`DeducerePersonala`, grila din parametri). **Rămâne deschisă** întrebarea despre
     cei 200 de lei.
3. ~~**Prima zi de concediu medical neplătită**~~ Lămurit (9 dec.).
   - **Răspuns:** prima zi neplătită până la 31.12.2027, doar la certificatul inițial. Nu se reține pentru:
     - codurile 07, 08, 15;
     - certificatele date în spital (spitalizare);
     - bolnavii din programele naționale de sănătate.

     Programul lor propune singur motivul la introducerea certificatului, iar omul îl poate alege și de mână.
   - **Program (făcut, 9 dec.):** codurile 07, 08 și 15 își plătesc singure prima zi, iar ecranul propune motivul
     după cod, spitalizare și programul național.
     - De verificat în lege: concediile pentru accident de muncă și boală profesională (02, 03, 04) sunt plătite după
       Legea 346/2002, căreia neplata primei zile pare să nu i se aplice.
4. ~~**Indemnizația de hrană**~~ Lămurit (9 dec.).
   - **Răspuns:** 347 de lei. La spital intră în venitul brut și în baza CAM, dar nu în CAS, CASS și deducerea
     personală. Se anulează dacă salariul net (brut − CAS − CASS − impozit) trece de 6.000 de lei.
   - **Program:** valorile și setările sunt aceleași (șablonul are 347 și 6.000).
   - **Diferență de lămurit:** la stabilirea deducerii personale, programul vechi (și cel nou, după el) compară venitul
     brut **cu** indemnizația de hrană; specialistul spune fără ea. Contează la cei aflați aproape de o treaptă a grilei.
     De verificat în Codul fiscal (art. 77, „venitul lunar brut”) înainte de orice schimbare.
5. ~~**Sporul pentru titlul de doctor:** plafonat la 500 de lei între 24 februarie și 31 decembrie 2026?~~ Da (9 dec.).
6. ~~**Bursa rezidenților:** 670 de lei, cu plafonul de 7.100 de lei?~~ Da (9 dec.).
7. ~~**Cine plătește primele zile la codurile 06, 11 și 51**~~ Lămurit (9 dec.).
   - **Răspuns:** la 06, primele 5 zile calendaristice le plătește unitatea, restul FNUASS; 11 și 51 le plătește
     integral unitatea.
   - **Program:** șablonul are exact așa.
8. **Procentele la accident de muncă și boală profesională**
   - **Răspuns (9 dec.):** la 02 se plătește 100%, la 03 80%; la 04, 100% în primele 30 de zile, de unitate, restul
     din FNUASS.
   - **Program:** 03 și 04 sunt ca în răspuns.
   - **De lămurit:** la 02 copia programului vechi al spitalului (CONFCM) are tot 80%, nu 100%. De verificat în Legea
     346/2002 (art. 32–35) și pe un certificat cu cod 02 plătit de spital. Valoarea e o dată în șablon, se schimbă fără
     cod.
9. ~~**Gărzile:** salariul de acum sau cel din martie 2018?~~ Lămurit (9 dec.): salariul de bază din **martie 2018**
   (în răspuns scrie „2028”, greșeală de tastare).
   - **Program (făcut, 9 dec.):** salariul din martie 2018 e un câmp al încadrării (angajare, fișă, Excel, import), iar
     șablonul calculează gărzile cu el. Dacă lipsește la cineva cu gărzi, apare o problemă gravă înainte de calcul.
10. ~~**Orele suplimentare și orele de noapte**~~ Lămurit (9 dec.).
    - **Răspuns:** orele suplimentare, dublele și orele de noapte au ca bază salariul tarifar din martie 2018.
    - **Program (făcut, 9 dec.):** șablonul pune salariul din martie 2018 ca bază pentru toate trei; un spital le poate
      schimba la Setări.

## B. Cum se lucrează la spital (cazuri practice)

11. ~~**Condiții deosebite sau speciale**~~ Lămurit (9 dec.).
    - **Răspuns:** 3 angajați cu condiții deosebite, la anatomie patologică; se ține doar „deosebite / speciale”, fără
      alt indicativ.
    - **Program:** la fel.
12. ~~**Detașări**~~ Nu există (9 dec.). Programul nu le tratează.
13. ~~**Contractele doar pentru gărzi**~~ Lămurit (9 dec.).
    - **Răspuns:** se declară în D112 cu norma din fișă (de obicei normă întreagă, 7 ore pe zi).
    - **Program:** la fel, norma vine din contract.
14. **Contractele suspendate toată luna** (concediu pentru creșterea copilului etc.).
    - **Răspuns (9 dec.):** nu sunt declarați în D112.
    - **Program:** îi declară, pentru că instrucțiunile ANAF cer declararea oricărui contract activ, cu perioada de
      suspendare (`09-d112.md`). Rămâne așa; e o diferență față de cum lucrau, de spus utilizatorilor.
15. ~~**Concediu medical toată luna:** tipul de asigurat?~~ Lămurit (9 dec.): toți au tipul 1. Programul folosește tot 1.
16. **Concedii medicale în continuare, recalculate** (câmp nou din iulie 2026).
    - **Răspuns (9 dec.):** nu au avut până acum; programul lor nu e încă actualizat. Rămâne de tratat când apare un caz.
17. ~~**Timp parțial cu concediu medical**~~ Lămurit (9 dec.): n-au avut nici erori, nici avertismente ANAF.
18. ~~**Cumulul de funcții**~~ Lămurit (9 dec.).
    - **Răspuns:** după declarația pe propria răspundere, cu o bifă pe angajat.
    - **Program:** la fel.
19. ~~**Tichete de masă și vouchere de vacanță**~~ Lămurit (9 dec.).
    - **Răspuns:** tichete de masă nu se dau (le-a înlocuit indemnizația de hrană). Voucherele de vacanță nu intră în
      venitul brut; se reține doar impozitul pe ele.
    - **Program:** la fel (impozitul pe tichete și vouchere, setarea „Se reține CASS și pe tichete”).
20. ~~**Handicap**~~ Lămurit (9 dec.).
    - **Răspuns:** scutire de impozit doar pentru handicap grav și accentuat.
    - **Program:** la fel; plus „deficiența funcțională gravă”, asimilată prin lege.

28. **D112, zilele de concediu medical din iulie 2026:** ANAF a adăugat „zile de prestații” (D_14a, D_15a, D_16a) pe lângă
    „din care plătite” (D_14, D_15, D_16). Prima zi neplătită intră la „zile de prestații” sau nu? Programul vechi și
    cel nou pun aceleași zile în ambele (angajatorul are cel mult 5, cum cere ANAF). Aveți o D112 din 2026 acceptată,
    cu un concediu medical, ca să vedem cum le-ați completat?
    - **Aflat între timp (DUKIntegrator, decembrie 2026):** programul ANAF primește așa D_14a–D_16a, iar totalul zilelor
      de concediu medical din B3 (B3_6) trebuie să fie zilele plătite, fără prima zi (programul s-a schimbat). Rămâne
      întrebarea dacă ziua neplătită trebuie trecută la „zile de prestații”.
29. **Certificatele în continuare al căror certificat inițial e dinainte de program** (ex. început în luna trecută, la
    alt angajator): D112 cere data de început a certificatului inițial. O treceți de pe certificat?

30. **Diferențele de salariu pentru lunile trecute** (restanțe, hotărâri judecătorești): în D112 le declarați separat, în
    secțiunea E3 ca „venit din altă perioadă”, cu lunile la care se referă? Programul vechi le punea la luna curentă.
31. **Reținerile SMSR și FSMAPR:** ce sunt exact? Le scădeați din baza de impozit ca sindicatul; după lege, asta se face
    doar la funcția de bază, nu și la contractele secundare.
32. **CAS și CASS plătite de spital până la salariul minim** (la timp parțial, fără excepție): în D112 le declarați pe
    rânduri separate, cu codurile 458 și 459 („suportat de angajator”)? Structura ANAF le cere, dar schema XSD nu le are
    încă. Ați avut astfel de cazuri în 2025–2026?
33. **Accidentele de muncă:** suma de recuperat de la casa de pensii (C1_7) o completați cu indemnizațiile plătite din
    bugetul de accidente? Câte accidente de muncă are spitalul pe an?

## C. Cum preferați să lucreze programul

21. ~~**Trecerea într-o nouă tranșă de vechime**~~ Lămurit (9 dec.).
    - **Răspuns:** programul să nu schimbe singur sumele angajatului; doar avertizare, iar schimbarea, dacă e, cu
      confirmare. Și confirmarea e riscantă: unii utilizatori apasă „Da” fără să citească.
    - **Program:** exact așa: arată lista, iar omul face schimbarea în fișă.
22. ~~**Cotizația de sindicat**~~ Lămurit (9 dec.).
    - **Răspuns:** baza e dată de formulă: la membri, venitul brut 1 (fără concediile medicale FNUASS); la nemembri,
      salariul de bază al zilelor lucrate.
    - **Program:** formula membrilor e în lista de sindicate, iar a nemembrilor în setări. Se folosește salariul lunii,
      nu cel de acum 3 luni.
23. ~~**Deducerea personală:** trunchiere sau rotunjire?~~ Lămurit (9 dec.): se ia partea întreagă. Programul face la fel.
24. **Verificarea salariului de încadrare** față de anexele OUG 20/2016 și față de salariul maxim pe funcție.
    - **Răspuns (9 dec.):** nu știe să se fi schimbat ceva. Deci verificarea rămâne utilă; nu e încă în programul nou.
25. ~~**D112: sucursale, declarant, rectificative**~~ Lămurit în parte (9 dec.).
    - **Răspuns:** fără sucursale, o singură declarație. Impozitul se declară însă **separat pe sediul principal și pe
      sediile secundare**.
    - **Program:** pune tot impozitul la sediul principal (F1); secțiunea F2, a sediilor secundare, nu se folosește.
    - **De făcut:** sediile secundare ale spitalului (CIF-ul fiecăruia) și împărțirea impozitului pe ele. Trebuie aflat
      de la spital ce sedii secundare are și după ce se știe unde lucrează fiecare angajat (loc de muncă, secție).
    - Declarantul și rectificativele: fără răspuns.

34. **Plata pe card:** la ce bănci plătește spitalul salariile și în ce fel (lista Excel trimisă băncii, fișierul de
    salarii BCR, altceva)? Pentru fiecare bancă cu listă: ce coloane cere (modelul ei, dacă îl aveți)? Programul nou
    recunoaște banca după contul IBAN; în programul vechi banca se alegea din fișă (detalii: `11-plata-card.md`).
35. **Fișierul BCR:** ce convenție și ce valută cere BCR în primul rând al fișierului (exemplul BCR are „OPM” și „ROL”)?
    Spitalul plătește salariile din trezorerie sau dintr-un cont BCR („cont curent de virare salarii”)?

## Întrebări noi, din răspunsurile de pe 9 decembrie

36. **Indemnizația de hrană și deducerea personală:** spuneți că hrana nu intră în calculul deducerii. Programul vechi
    o adăuga la venitul brut când alegea treapta din grilă. Care e corect (un exemplu de fluturaș ar lămuri)?
37. **Concediul medical cu cod 02:** spuneți 100%, dar în programul vechi al spitalului (CONFCM) e 80%. Care e corect?
38. **Sediile secundare:** ce sedii secundare are spitalul (denumire, CIF) și cum se știe care angajat ține de fiecare?
39. **Neplata primei zile la accidentele de muncă și bolile profesionale (02, 03, 04):** se reține prima zi și la ele?

## Întrebări noi, 11 decembrie (pentru ce urmează de făcut)

40. **Contribuția pentru persoanele cu handicap neîncadrate** (D100, codul 810): o plătește spitalul lunar, câți
    angajați cu handicap are și se socotește tot din zilele calendaristice lucrate, ca în programul vechi?
41. **Listele de rețineri** trimise lunar creditorilor (sindicat, CAR, popriri): care sunt și în ce formă?
42. **Rapoartele folosite efectiv** din programul vechi (transparența veniturilor, S1, S2, L153, M500, statul de funcții,
    articolele bugetare, istoricul, indexarea salariilor, planificarea concediilor, listele de personal, statul de
    avansuri): după răspuns se stabilește ordinea în care se fac.

## Întrebări noi, 12 decembrie

43. **Ajutorul de deces.** Programul vechi îl plătea angajatului și îl scădea din CAS-ul datorat, ca înainte de 2018. De
    atunci îl plătește casa de pensii (în D112, secțiunea G o folosesc doar AJOFM-urile; angajatorii au putut-o folosi doar
    în octombrie–decembrie 2017), deci nu l-am pus în program. Mai plătește spitalul vreun ajutor la decesul unui angajat
    sau al unei rude (de exemplu din contractul colectiv)? Dacă da, din ce sumă, cu ce impozit și contribuții, și pe ce
    stat?

## Întrebări noi, 13 decembrie (vărsământul pentru persoanele cu handicap, D100)

Programul socotește acum vărsământul după Legea 448/2006 și Ordinul ANPDPD 1001/2022 (răspunde în mare la întrebarea 40).
Rămân de lămurit (detalii în `docs/20-fond-handicap-d100.md`):

44. **Concediul medical** în numărul mediu de angajați: l-am numărat, ca programul vechi. Codul muncii (art. 50) îl
    socotește însă suspendare a contractului, iar ordinul scoate din socoteală contractele suspendate. Îl numărăm sau nu?
45. **Contractele doar pentru gărzi:** programul vechi le număra mereu pe jumătate de normă, toată luna. Acum se numără după
    orele de gardă din lună față de programul lunii la normă întreagă (de exemplu 24 de ore din 168 = 0,14), iar fără gărzi
    nu se numără. E bine așa?
46. **Angajații cu handicap** se scad acum din locurile obligatorii pe zile și normă, ca ceilalți (cine a venit la jumătatea
    lunii contează pe jumătate). Programul vechi număra fiecare persoană întreagă. E bine așa?
47. **Articolul bugetar** al rândului din nota contabilă pentru vărsământ: am pus 59.40 („Sume aferente persoanelor cu
    handicap neîncadrate”). E cel folosit de spital?

## Întrebare nouă, 13 decembrie (D112 rectificativă)

48. **Sumele plătite greșit într-o lună închisă:** programul face rectificativa D112 doar pentru datele declarate greșit
    (CNP, nume, casa de sănătate, condiții de muncă, datele certificatelor medicale), cu sumele plătite atunci. O sumă
    plătită greșit se corectează în luna de lucru, prin diferențe la „Alte sume” (diferență de salariu, de concediu medical,
    corecție de impozit), și intră în D112 a lunii de lucru. Așa lucrați și acum, sau depuneți rectificativă cu sumele
    recalculate pe luna veche?

## Întrebare nouă, 13 decembrie (transparența veniturilor salariale)

49. **Temeiurile legale din lista pentru transparență** (art. 33 din Legea 153/2017): programul propune textele din
    programul vechi, pe care le puteți schimba la Setări: gărzile „cap. II art. 3 alin. (2) și (3) din anexa nr. II la
    Legea-cadru nr. 153/2017”, munca în zilele de repaus și sărbătoare „cap. II art. 2 alin. (1) din anexa nr. II”,
    sumele din OUG 63/2023 „art. 3^1 din OG nr. 42/2023”, indemnizația de hrană „art. 18 alin. (5) din Legea-cadru nr.
    153/2017”, limitarea „art. 25 din Legea-cadru nr. 153/2017 (30%)”. Sunt cele corecte acum? Care e temeiul pentru munca
    de noapte și orele suplimentare și ce scrieți la voucherele de vacanță? Din ce lună luați valorile pentru 31 martie și
    30 septembrie?

## D. Ce ar trebui adus de la spital

26. **Copiile lunare din programul vechi** (dosarul de istoric, setarea 138), măcar pentru 2025 și 2026: cu ele se
    verifică programul nou pe mai multe luni, nu doar pe septembrie 2026.
27. **O D112 depusă și acceptată de ANAF** pe o lună recentă (fișierul XML sau PDF-ul), dacă există, pentru comparație.

## E. Ce am corectat față de programul vechi (doar de știut; spuneți dacă nu sunteți de acord)

- Baza minimă de CAS/CASS scade cu suma netaxabilă la toți cei care o au, cum scrie în OUG 156/2024 (programul vechi
  nu o scădea).
- CAS-ul pe concediile medicale se calculează o singură dată, pe totalul lunii, nu pe fiecare certificat (diferență de
  1 leu, pe care ANAF ar fi respins-o).
- Concediile pentru boală profesională (cod 04) nu au CAS, ca accidentele de muncă (02, 03).
- În D112, prima zi de concediu medical neplătită e zi de concediu medical, nu zi lucrată.
- Cotizația de sindicat (și SMSR, FSMAPR) nu mai scade baza de impozit la contractele din afara funcției de bază (Codul
  fiscal, art. 78 alin. 2); la funcția de bază se scade ca înainte.
- În D112, la certificatele în continuare se trece data de început a certificatului inițial (programul vechi trecea
  data acordării lui) și data acordării reală (programul vechi o muta în prima zi a certificatului).
- În D112, numărul asiguraților pentru concedii și indemnizații (B_sanatate) și fondul de salarii brute (B_brutSalarii)
  se completează (programul vechi le lăsa 0); salariații cu contractul suspendat toată luna se numără și ei.
- Salariații cu contractul suspendat toată luna (ex. concediu pentru creșterea copilului) se declară în D112, cu
  perioada de suspendare, cum cer instrucțiunile ANAF (programul vechi nu-i declara).
- Grila deducerii personale avea două valori greșite (0,12 în loc de 12 și 0,07 în loc de 7).
- Gărzile de după o schimbare de salariu în timpul lunii intrau de două ori în venitul brut.
- Vărsământul pentru persoanele cu handicap: locurile obligatorii au două zecimale (nu se rotunjesc la loc întreg), sub 50
  de angajați nu se plătește nimic, iar ziua angajării și ultima zi de contract se numără (Ordinul ANPDPD 1001/2022).
