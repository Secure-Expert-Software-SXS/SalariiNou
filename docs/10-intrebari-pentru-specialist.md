# Întrebări pentru un specialist în salarizare

Lista întrebărilor la care programul are nevoie de răspuns de la cineva care a lucrat la salarizarea unui spital.
Răspunsurile se trec aici, sub fiecare întrebare, cu data; apoi se modifică programul și se taie întrebarea.
Ultima actualizare: 15 decembrie 2026. Întrebările încă deschise (și cele noi, 40–42) au plecat la specialist în
„Intrebari salarii - runda 2.txt” (în acest dosar); răspunsurile au venit pe 15 decembrie și sunt trecute mai jos. Întrebările 43–49 nu au fost trimise încă; runda 3 (50–64, după
auditul independent, `docs/20-audit.md`) se trimite împreună cu ele.

Cum se citește: **Răspuns** = ce a spus specialistul; **Program** = ce face programul nou și ce rămâne de făcut.

## A. Valori din lege (de confirmat)

1. ~~**CAM:** spitalul plătește 2,25%?~~ Lămurit (7 și 9 decembrie 2026).
   - **Răspuns:** 2,25% din brut, fără concediile medicale plătite din FNUASS; baza se păstrează pe fiecare angajat.
   - **Program:** la fel (`SumeUnitate`, D112).
2. ~~**Suma netaxabilă la salariul minim (200 de lei din iulie 2026):** condițiile sunt corecte? Câți salariați cu
   salariul minim are spitalul?~~ Lămurit (15 dec.).
   - **Răspuns (9 dec.):** specialistul a descris deducerea personală, nu suma netaxabilă:
     - deducerea de bază după grila din lege, care se actualizează cu salariul minim;
     - 15% în plus pentru cei sub 26 de ani cu venit sub salariul minim + 2.000 de lei;
     - 100 de lei pentru fiecare copil sub 18 ani aflat la școală.
   - **Program:** deducerea e așa (`DeducerePersonala`, grila din parametri).
   - **Răspuns (15 dec.):** suma netaxabilă a fost pusă în programul vechi doar pentru 2024. De cea din 2025
     (OUG 156/2024) și din 2026 (OUG 89/2025) nu știau, deci la spital nu s-a aplicat.
   - **Program:** o aplică după lege, cu suma și plafonul fiecărei perioade din șablon. De spus spitalului: salariații
     cu salariul minim din 2025–2026 au plătit CAS, CASS și impozit și pe această sumă; dacă se corectează lunile trecute
     (rectificative) hotărăște spitalul.
3. ~~**Prima zi de concediu medical neplătită**~~ Lămurit (9 dec.).
   - **Răspuns:** prima zi neplătită până la 31.12.2027, doar la certificatul inițial. Nu se reține pentru:
     - codurile 07, 08, 15;
     - certificatele date în spital (spitalizare);
     - bolnavii din programele naționale de sănătate.

     Programul lor propune singur motivul la introducerea certificatului, iar omul îl poate alege și de mână.
   - **Program (făcut, 9 dec.):** codurile 07, 08 și 15 își plătesc singure prima zi, iar ecranul propune motivul
     după cod, spitalizare și programul național.
     - De verificat în lege: concediile pentru accident de muncă și boală profesională (02, 03, 04) sunt plătite după
       Legea 346/2002, căreia neplata primei zile pare să nu i se aplice. Spitalul le tratează ca pe celelalte
       (întrebarea 39); programul face la fel până la o lămurire din lege.
4. ~~**Indemnizația de hrană**~~ Lămurit (9 dec.).
   - **Răspuns:** 347 de lei. Se anulează dacă salariul net (brut − CAS − CASS − impozit) trece de 6.000 de lei.
   - **Corectat de specialist (15 dec., întrebarea 36):** indemnizația de hrană intră în venitul brut, în calculul
     deducerii personale și în baza CAS, CASS și a impozitului (și în CAM); pe fluturaș apare separat de salariu.
     Răspunsul din 9 decembrie („nu în CAS, CASS și deducere”) era despre o formă mai veche a programului vechi.
   - **Program:** exact așa (setarea „Indemnizația de hrană intră în venitul brut”, implicit Da; șablonul are 347 și
     6.000). La suma netaxabilă pentru salariul minim (întrebarea 2), venitul se compară fără hrană, cum scrie în
     OUG 156/2024 (parametrul `SumaNeimpozabilaFaraNormaHrana`).
5. ~~**Sporul pentru titlul de doctor:** plafonat la 500 de lei între 24 februarie și 31 decembrie 2026?~~ Da (9 dec.).
6. ~~**Bursa rezidenților:** 670 de lei, cu plafonul de 7.100 de lei?~~ Da (9 dec.).
7. ~~**Cine plătește primele zile la codurile 06, 11 și 51**~~ Lămurit (9 dec.).
   - **Răspuns:** la 06, primele 5 zile calendaristice le plătește unitatea, restul FNUASS; 11 și 51 le plătește
     integral unitatea.
   - **Program:** șablonul are exact așa.
8. ~~**Procentele la accident de muncă și boală profesională**~~ Lămurit (15 dec.).
   - **Răspuns (9 dec.):** la 02 se plătește 100%, la 03 80%; la 04, 100% în primele 30 de zile, de unitate, restul
     din FNUASS.
   - **Program:** 03 și 04 sunt ca în răspuns.
   - **Lămurit (15 dec., întrebarea 37):** la 02 se plătește 80%. Valoarea de 100% venea dintr-un fișier de configurare
     (`Indemnizatii`) care nu mai e folosit. În ultimii ani n-au fost cazuri.
   - **Program:** șablonul are 80% la 02, ca în CONFCM. Procentul la 04 rămâne de lămurit cu legea (întrebarea 57).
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
    - **Răspuns (15 dec.):** nu știau că trebuie declarați; n-au avut observații nici de la ANAF, nici de la spital.
      Rămâne cum face programul.
15. ~~**Concediu medical toată luna:** tipul de asigurat?~~ Lămurit (9 dec.): toți au tipul 1. Programul folosește tot 1.
16. **Concedii medicale în continuare, recalculate** (câmp nou din iulie 2026).
    - **Răspuns (9 dec.):** nu au avut până acum; programul lor nu e încă actualizat. Rămâne de tratat când apare un caz.
    - **Program (14 dec.):** diferența se scrie pe certificatul plătit în lună și se declară în D_20a/D_21a (verificat cu
      DUKIntegrator). ANAF primește doar diferențe pozitive; o sumă plătită în plus (cu minus) rămâne de lămurit când apare.
    - **Runda 2 (15 dec.):** fără răspuns nou; specialistul ne spune când apare primul caz.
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
    - **Răspuns (15 dec.):** programul lor trece în ambele (D_14 și D_14a, D_15 și D_15a) toate zilele certificatului,
      fără să țină seama de prima zi neplătită; validarea ANAF n-a dat eroare.
    - **Program:** trece zilele plătite în ambele, fără prima zi neplătită, pentru că altfel nu se mai potrivește
      verificarea ANAF a totalurilor din B3 (B3_6 = zilele plătite; verificat cu DUKIntegrator). Programul lor număra
      prima zi ca zi lucrată (greșeală corectată, secțiunea E), de aceea la ei totalurile ieșeau. Rămâne așa.
29. **Certificatele în continuare al căror certificat inițial e dinainte de program** (ex. început în luna trecută, la
    alt angajator): D112 cere data de început a certificatului inițial. O treceți de pe certificat?
    - **Răspuns (15 dec.):** pe certificatul în continuare se trec seria și numărul celui inițial; la D112 data se ia de
      pe certificatul inițial din program.
    - **Program:** la fel; dacă certificatul inițial nu e în program, data lui de început se scrie pe certificatul în
      continuare („în continuarea unui certificat care nu e în program”).

30. **Diferențele de salariu pentru lunile trecute** (restanțe, hotărâri judecătorești): în D112 le declarați separat, în
    secțiunea E3 ca „venit din altă perioadă”, cu lunile la care se referă? Programul vechi le punea la luna curentă.
    - **Răspuns (15 dec.):** programul vechi nu face nicio deosebire pentru astfel de sume.
    - **Program:** la fel, deocamdată: diferențele intră în luna în care se plătesc. Declararea pe lunile la care se
      referă rămâne de făcut dacă spitalul are astfel de plăți (hotărâri judecătorești).
31. **Reținerile SMSR și FSMAPR:** ce sunt exact? Le scădeați din baza de impozit ca sindicatul; după lege, asta se face
    doar la funcția de bază, nu și la contractele secundare.
    - **Răspuns (15 dec.):** sunt tratate ca sindicatul, la cererea spitalului. La al doilea contract nu există această
      reținere („ar trebui”).
    - **Program:** ca sindicatul: se pot reține la orice contract, dar scad baza impozitului doar la funcția de bază
      (Codul fiscal, art. 78 alin. 2). De lămurit ce înseamnă „ar trebui” (să se rețină și la al doilea contract?).
32. **CAS și CASS plătite de spital până la salariul minim** (la timp parțial, fără excepție): în D112 le declarați pe
    rânduri separate, cu codurile 458 și 459 („suportat de angajator”)? Structura ANAF le cere, dar schema XSD nu le are
    încă. Ați avut astfel de cazuri în 2025–2026?
    - **Răspuns (15 dec.):** n-au avut cazuri în ultima vreme; probabil nu se declarau separat.
    - **Program:** rămâne cum e (schema XSD nu are încă rândurile 458 și 459); se reia când ANAF le pune în schemă.
33. **Accidentele de muncă:** suma de recuperat de la casa de pensii (C1_7) o completați cu indemnizațiile plătite din
    bugetul de accidente? Câte accidente de muncă are spitalul pe an?
    - **Răspuns (15 dec.):** n-au fost astfel de concedii în ultimii ani; programul lor nu le tratează.
    - **Program:** completează suma de recuperat din indemnizațiile pentru accidente de muncă; fără cazuri, rămâne 0.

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
    - **Răspuns (15 dec.):** programul vechi verifică dacă salariul de încadrare e sub salariul minim pe economie, sub
      salariul funcției sau sub salariul în plată în spital pentru aceeași funcție:
      - salariul funcției pe grad și gradație e în `Functii_Anexe` (legătura: `Functii.Anexa20Id = Functii_Anexe.IID`, cu
        perioadă de valabilitate);
      - salariul în plată e salariul de încadrare al celorlalți angajați activi cu aceeași funcție.
    - **Program:** „Verificarea încadrării” (pagina Angajați) compară acum doar cu salariul funcției pe gradații
      (`Functie.SalariuGradatie0–5`, din `SALGR0–5`). **De făcut:** grila din `Functii_Anexe` (import, cu perioade), salariul
      minim pe economie și salariul în plată pentru aceeași funcție.
25. ~~**D112: sucursale, declarant, rectificative**~~ Lămurit (9 și 15 dec.).
    - **Răspuns:** fără sucursale, o singură declarație. Impozitul se declară însă **separat pe sediul principal și pe
      sediile secundare**.
    - **Program:** pune tot impozitul la sediul principal (F1); secțiunea F2, a sediilor secundare, nu se folosește.
    - **Răspuns (15 dec., întrebarea 38):** spitalul nu are sedii secundare; programul vechi nu tratează situația.
      Deci F2 rămâne nefolosită (auditul, D5: nu e nimic de făcut pentru acest spital; un spital cu sedii secundare
      ar cere-o).
    - **Răspuns (15 dec.):** semnează cel din `Date_Soc` (`SNume`, `SPrenume`, `SFunctie`). Rectificative în 2026: pentru
      ianuarie, mai și iunie, în anii trecuți mai des; cel mai des pentru concedii medicale aduse târziu.
    - **Program:** declarantul se importă din aceleași câmpuri (Setări, „Cel care semnează declarațiile”). Rectificativa
      e pe ecranul D112; un certificat medical adus târziu se plătește însă în luna de lucru și se declară acolo (pasul 7
      din `09-d112.md`), deci rectificativele ar trebui să fie mai rare.

34. **Plata pe card:** la ce bănci plătește spitalul salariile și în ce fel (lista Excel trimisă băncii, fișierul de
    salarii BCR, altceva)? Pentru fiecare bancă cu listă: ce coloane cere (modelul ei, dacă îl aveți)? Programul nou
    recunoaște banca după contul IBAN; în programul vechi banca se alegea din fișă (detalii: `11-plata-card.md`).
    - **Răspuns (15 dec.):** coloanele fiecărei liste Excel sunt în `Banci_cfg` (numele coloanelor și sumele din fiecare).
    - **Program:** importul le aduce din `Banci_cfg` în „Coloanele listei” ale fiecărei bănci. Băncile spitalului se văd
      la import.
35. **Fișierul BCR:** ce convenție și ce valută cere BCR în primul rând al fișierului (exemplul BCR are „OPM” și „ROL”)?
    Spitalul plătește salariile din trezorerie sau dintr-un cont BCR („cont curent de virare salarii”)?
    - **Răspuns (15 dec.):** programul face fișierele după machetă; altceva nu știe. Banii trec din trezorerie în contul
      spitalului de la bancă, iar banca face plățile către angajați pe baza fișierului.
    - **Program:** convenția și valuta sunt setări ale băncii (valuta goală = „ROL”, ca în exemplul BCR). Rămâne ca
      spitalul să trimită un fișier de probă la BCR înainte de prima plată.

## Întrebări noi, din răspunsurile de pe 9 decembrie

36. ~~**Indemnizația de hrană și deducerea personală**~~ Lămurit (15 dec.): intră în venitul brut, în deducere, în CAS,
    CASS și impozit, cum face programul (vezi întrebarea 4).
37. ~~**Concediul medical cu cod 02:** 100% sau 80%?~~ Lămurit (15 dec.): 80%, cum are programul (vezi întrebarea 8).
38. ~~**Sediile secundare**~~ Lămurit (15 dec.): spitalul nu are (vezi întrebarea 25).
39. **Neplata primei zile la accidentele de muncă și bolile profesionale (02, 03, 04):** se reține prima zi și la ele?
    - **Răspuns (15 dec.):** programul lor le tratează ca pe celelalte concedii medicale; n-au fost cazuri în ultimii ani.
    - **Program:** la fel (prima zi se reține). Rămâne de verificat în Legea 346/2002 dacă neplata primei zile li se
      aplică; se schimbă cu o bifă pe tipul de concediu (`ScutitNeplataPrimaZi`), fără cod.

## Întrebări noi, 11 decembrie (pentru ce urmează de făcut)

40. **Contribuția pentru persoanele cu handicap neîncadrate** (D100, codul 810): o plătește spitalul lunar, câți
    angajați cu handicap are și se socotește tot din zilele calendaristice lucrate, ca în programul vechi?
    - **Răspuns (15 dec.):** nu știe dacă se plătește lunar; la un moment dat spitalul cumpăra de la anumite firme (unități
      protejate), nu știe dacă mai e așa. Spitalul are acum 3 angajați cu handicap. Se calculează la fel.
    - **Program:** socotește vărsământul lunar, din zilele calendaristice (`20-fond-handicap-d100.md`). Achizițiile de la
      unități protejate (întrebarea 71) sunt de aflat de la spital.
41. **Listele de rețineri** trimise lunar creditorilor (sindicat, CAR, popriri): care sunt și în ce formă?
    - **Răspuns (15 dec.):** la bănci se trimit fișierele Excel; pentru restul, probabil pe hârtie. Doar câteva rapoarte se
      exportă în Excel.
    - **Program:** centralizatorul reținerilor (pe fiecare fel de reținere, cu angajații) se scoate în PDF și Excel.
42. **Rapoartele folosite efectiv** din programul vechi (transparența veniturilor, S1, S2, L153, M500, statul de funcții,
    articolele bugetare, istoricul, indexarea salariilor, planificarea concediilor, listele de personal, statul de
    avansuri): după răspuns se stabilește ordinea în care se fac.
    - **Răspuns (15 dec.):** folosite: statistica INS S1 și S2, raportarea L153 (anual), raportul pe articole bugetare,
      centralizatoarele pe mai multe luni (istoric), listele de personal (pe secții, cu handicap, angajați / plecați, pe
      grupe de vârstă); lunar și statele de plată, fluturașii, centralizatorul salariilor, recapitulația, lista
      indemnizațiilor după OG 42/2023, reținerile CCM / sindicat, concediile medicale, concediile, gărzile, rețineri și
      sporuri; anual, fișele de evaluare. Nefolosite: transparența, M500, indexarea, planificarea concediilor, statul de
      avansuri. Statul de funcții: nesigur.
    - **Program:** are statul de plată, fluturașii, recapitulația, centralizatoarele reținerilor și sporurilor, listele
      de concedii, concedii medicale, gărzi și o parte din listele de personal (`16-liste-lunare.md`). **Lipsesc,** în
      ordinea propusă: raportul pe articole bugetare, lista indemnizațiilor după OG 42/2023, centralizatorul salariilor,
      centralizatoarele pe mai multe luni, lista de personal pe grupe de vârstă, S1 și S2, L153 anual, fișele de evaluare.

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

## Runda 3, 14 decembrie (după auditul independent)

Un auditor din afară a verificat programul (`docs/20-audit.md`, capitolul 6). Întrebările lui sunt aici, în ordinea
banilor, fără cele la care ați răspuns deja (gărzile la salariul din martie 2018: întrebarea 9; trecerea la o tranșă nouă
de vechime: 21; sediile secundare: 25 și 38). În paranteză, problema din raportul de audit.

50. **Pensionarii cu fracțiune de normă și baza minimă de CAS/CASS** (C4). Un medic pensionar lucrează 4 ore pe zi pentru
    2.000 de lei. Programul vechi nu-i socotea CAS și CASS „până la salariul minim” (bifa „Pensionar”). Instrucțiunile
    D112 spun că scutirea e doar pentru „pensionarii pentru limită de vârstă”.
    - Ce faceți la cei cu pensie anticipată, de invaliditate sau de urmaș?
    - Aveți salariați elevi sau studenți sub 26 de ani, cu fracțiune de normă? Și ei sunt scutiți.
    - Ce motiv treceți în D112 la acești oameni?
51. **Gărzile: procentele** (L5). Știm de la dumneavoastră că se plătesc la salariul din martie 2018 (întrebarea 9).
    Procentele sunt 100% în zilele lucrătoare, 125% sâmbăta și duminica și 150% de sărbători, cum are programul? Sau tariful
    orar plus 75% și plus 100%? În ce act scrie (lege, ordin, contract colectiv)?
52. **Același om cu două contracte la spital, amândouă sub salariul minim** (I2). Exemplu: două contracte de câte 1.000 de
    lei, 2 ore pe zi fiecare. Spitalul plătește CAS și CASS până la salariul minim pe fiecare contract sau o singură dată,
    pe om? Ați avut astfel de cazuri și cum le-ați declarat?
53. **Impozitul pe indemnizațiile de concediu medical** (I1). Programul nu reține impozit doar la maternitate (08). Se reține
    impozit la îngrijirea copilului bolnav (09), la copilul cu boală gravă (91), la risc maternal (15) și la codul 17? Când
    se scade din impozit, se scade indemnizația întreagă sau cea rămasă după CAS?
54. **Popririle** (I3). Un angajat cu 3.861 lei net are două popriri de câte 2.000 de lei. Programul le reține pe amândouă,
    iar de plată iese minus. Legea spune cel mult o treime din net pentru o datorie, jumătate pentru mai multe.
    - Cine socotește limita: executorul, prin adresă, sau salarizarea?
    - Programul să rețină singur cât e voie, sau doar să avertizeze?
    - În ce ordine se rețin: pensia de întreținere, popririle, CAR-ul, ratele, sindicatul?
55. **Prima zi neplătită de concediu medical** (I19, L2). Ați răspuns că se reține doar la certificatul inițial, cu
    excepțiile 07, 08, 15 (întrebarea 3), iar la 02, 03 și 04 ca la celelalte (întrebarea 39). Mai rămân:
    - Un certificat care începe sâmbăta: se reține sâmbăta sau prima zi lucrătoare, luni?
    - La certificatele în continuare, spitalul plătește zilele 2–5 ale bolii, socotite de la certificatul inițial, sau
      ale fiecărui certificat?
    - Un certificat din decembrie 2027 plătit în ianuarie 2028: contează data certificatului sau luna plății?
56. **Recalcularea indemnizației la 7 și la 14 zile de boală** (L1). Din iulie 2026 procentul crește de la 55% la 65% și la
    75% când boala durează mai mult. Ați spus că n-ați avut cazuri (întrebarea 16). Când apare unul, cum se face: se
    plătește diferența în luna următoare, pe același certificat? Cum o declarați în D112?
57. **Procente și cine plătește** (L6, L3). La 02 ați confirmat 80% (întrebarea 37). În plus:
    - Boala profesională (04): procentul și câte zile plătește spitalul? Ați spus 100% în primele 30 de zile; legea pare
      să spună 80%, cu 3 zile la angajator.
    - Izolarea (51): ați spus că o plătește integral spitalul; legea pare să spună din fondul de sănătate.
    - Carantina (07): 75% sau 100%?
    - CASS se reține doar la codurile 01, 07 și 10?
    - Pentru codurile 16, 17 și 92 (lipsesc din program): procentul și cine plătește.
58. **Indemnizația de hrană** (L8). Se anulează când salariul net trece de 6.000 de lei (întrebarea 4). Netul acesta se
    socotește cu indemnizația de hrană inclusă sau fără ea? Pentru un om cu 5.900 lei net fără hrană, diferența e cam 200
    de lei pe lună. La fracțiune de normă, indemnizația se dă întreagă?
59. **Suma netaxabilă de 200 de lei la salariul minim, într-o lună cu concediu medical** (I16). Un om la salariul minim e
    10 zile în concediu medical. Cei 200 de lei se dau întregi sau doar pentru zilele lucrate? Plafonul de 4.600 de lei se
    compară cu salariul fără indemnizația de hrană și fără indemnizațiile de concediu medical?
60. **Orele de noapte și suplimentare ale celui venit sau plecat în cursul lunii** (I4). Un asistent angajat pe 15
    septembrie face 40 de ore de noapte, cu baza de 2.200 de lei (salariul din martie 2018). Tariful orar se socotește din
    zilele întregii luni (2.200 / 22 / 8 = 12,50 lei, spor 125 de lei) sau doar din zilele de la angajare (programul vechi
    dădea 229 de lei)? Procentele orelor suplimentare sunt 175%, 200% și 250%?
61. **Două câmpuri din programul vechi** (I8, I9): „diferența de impozit” scrisă de mână și indemnizația de conducere dată
    ca sumă fixă, nu ca procent. Le-ați folosit vreodată? Dacă nu, le scoatem.
62. **Voucherele de vacanță** (L7). Ați spus că se reține doar impozitul (întrebarea 19). Din 2024 legea pare să ceară și
    CASS pe ele (la un voucher de 800 de lei, 80 de lei). Ce rețineți acum? Se dau vouchere în 2026?
63. **Plafonul de 30% al sporurilor** (Legea 153/2017 art. 25). Îl urmăriți la salarizare? Programul să avertizeze când
    sporurile unui om trec de plafon?
64. **Deducerea personală și concediul medical** (completează întrebarea 36). Când alegeți treapta din grilă, venitul
    brut cuprinde și indemnizațiile de concediu medical?

65. **Salariul minim la timp parțial, când angajatul are și concediu medical** (D1). Spitalul plătește CAS-ul până la
    salariul minim pe „zilele în care contractul a fost activ” (art. 146 alin. 5^6 CF). O notă ANAF din 14.08.2026 cere
    în D112 „zile lucrate + zile de concediu medical”. Exemplu: 4 ore, 2.000 lei, 12 zile lucrate și 10 zile de concediu
    medical (indemnizație 600 lei). Programul socotește acum salariul minim doar pe zilele lucrate: spitalul plătește 290 lei. După nota ANAF
    ar plăti 608 lei. Care e corect? Dacă e nota ANAF, se aplică și celor cu normă întreagă la salariul minim care au
    concediu medical, sau doar la timp parțial?

### Pentru spital (nu pentru specialist)

66. **Avansul:** plătiți avans de salariu la jumătatea lunii? Dacă da, programul are nevoie de stat de avans, fluturași și
    fișier pentru bancă (azi îl știe doar ca reținere).
67. **Declarațiile M500 și L153:** le mai depuneți lunar?
68. **Medicii rezidenți cu bursă** (nu cu contract de muncă): aveți? Programul nu plătește încă bursa prin card.
69. **Raportările lunare:** ce trimiteți la trezorerie (Anexa 3), la direcția de sănătate publică și la statistică (S1,
    situația pe articole bugetare)?
70. **Plata pe card pe surse de finanțare:** trezoreria cere fișiere sau liste separate pe fiecare sursă (venituri proprii,
    buget de stat)?
71. **Fondul pentru persoanele cu handicap:** cumpărați produse sau servicii de la unități protejate, ca să scădeți suma?

## Întrebări noi, 16 decembrie (după D112 depusă pe septembrie)

72. **Angajații cu contractul suspendat toată luna** (de exemplu în concediu pentru creșterea copilului): D112 depusă pe
    septembrie nu îi are. Instrucțiunile ANAF cer să fie declarați (cu perioada suspendării, fără sume), iar programul nou îi
    declară. Îi declarați altfel sau știți de ce lipsesc?
73. **Diferențele de salariu plătite cuiva suspendat toată luna** (atenționarea de la D112 pe septembrie): sunt pentru luni
    trecute? Dacă da, ANAF le poate primi ca venit „din altă perioadă” (E3_4 = A, cu luna lor), iar atenționarea dispare.
    Programul spitalului pune o oră lucrată; programul nou pune zero ore, ca în pontaj. Cum preferați?

## D. Ce ar trebui adus de la spital

26. **Copiile lunare din programul vechi** (dosarul de istoric, setarea 138), măcar pentru 2025 și 2026: cu ele se
    verifică programul nou pe mai multe luni, nu doar pe septembrie 2026.
27. **O D112 depusă și acceptată de ANAF** pe o lună recentă (fișierul XML sau PDF-ul), dacă există, pentru comparație.
    - **Primită (16 dec.):** septembrie 2026; comparația în `09-d112.md`, „Comparația cu D112 depusă de spital”. Pentru o
      comparație la leu mai trebuie o copie nouă a datelor, făcută după depunere.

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
