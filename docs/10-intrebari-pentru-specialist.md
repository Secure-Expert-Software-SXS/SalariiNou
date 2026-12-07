# Întrebări pentru un specialist în salarizare

Lista întrebărilor la care programul are nevoie de răspuns de la cineva care a lucrat la salarizarea unui spital.
Răspunsurile se trec aici, sub fiecare întrebare, cu data; apoi se modifică programul și se taie întrebarea.
Ultima actualizare: 7 decembrie 2026.

## A. Valori din lege (de confirmat)

1. ~~**CAM:** spitalul plătește 2,25%?~~ Lămurit (7 decembrie 2026): da, 2,25% (structura D112 a ANAF); programul vechi
   îl avea în `PR_CAMUNIT`, iar D112 veche are aceeași sumă ca programul nou.
2. **Suma netaxabilă la salariul minim:** din iulie 2026 sunt 200 de lei, pentru cine are salariul de bază egal cu
   salariul minim (4.325 lei), normă întreagă, funcția de bază și venit brut de cel mult 4.600 de lei. Venitul se
   compară fără indemnizația de hrană. E corect? Câți salariați cu salariul minim are spitalul?
3. **Prima zi de concediu medical neplătită:** se aplică de la 1 februarie 2026 până la 31 decembrie 2027? Ce
   excepții folosiți în practică (spitalizare, urgențe, programe naționale, altele)?
4. **Indemnizația de hrană:** 347 de lei pe lună și se anulează dacă salariul net trece de 6.000 de lei. E corect?
5. **Sporul pentru titlul de doctor:** plafonat la 500 de lei între 24 februarie și 31 decembrie 2026?
6. **Bursa rezidenților:** 670 de lei, cu plafonul de 7.100 de lei?
7. **Concediile medicale – cine plătește primele zile** la codurile 06 (urgență), 11 și 51: angajatorul sau FNUASS?
8. **Procentele la accident de muncă și boală profesională:** la codurile 02 și 03 se plătește 80% sau 100%? La codul
   04 (boală profesională): 100% în primele 30 de zile, apoi 80%?
9. **Gărzile:** se calculează la salariul de bază de acum sau la cel din martie 2018, ca în programul vechi?
10. **Orele suplimentare și orele de noapte:** baza de calcul e salariul de bază al lunii?

## B. Cum se lucrează la spital (cazuri practice)

11. **Condiții deosebite sau speciale:** ce secții sau posturi le au (ex. radiologie, ATI) și ce indicativ folosiți
    în D112 (19, 11, 02, 03...)? Programul vechi ținea doar „deosebite / speciale”, fără indicativ.
12. **Detașări:** aveți salariați detașați la alt angajator sau de la alt angajator?
13. **Contractele doar pentru gărzi** (medici din afară): cum le declarați în D112 (normă, ore)?
14. **Concediul pentru creșterea copilului** (și alte contracte suspendate toată luna): îi declarați în fiecare lună
    în D112? Programul nou îi declară, cu orele suspendate, cum cere ANAF.
15. **Concediu medical toată luna:** ce tip de asigurat folosiți, 1 sau 16/23 („raport de muncă suspendat”)?
16. **Concedii medicale în continuare, recalculate** (diferență de indemnizație pentru luna trecută, câmp nou din iulie
    2026): cât de des apar și cum le lucrați?
17. **Timp parțial cu concediu medical:** ANAF a scris în august 2026 că, la timp parțial, baza minimă de CAS se
    calculează pentru zilele lucrate plus zilele de concediu medical. Programul vechi nu punea zilele de concediu
    medical. Ați avut erori sau avertismente ANAF la astfel de cazuri?
18. **Cumulul de funcții:** câți salariați au două sau mai multe contracte la spital? Cum aflați că cineva are venit
    peste salariul minim de la alt angajator (declarație pe propria răspundere)?
19. **Tichete de masă și vouchere de vacanță:** spitalul le dă? (Contează la plafonul sumei netaxabile și la CASS.)
20. **Handicap:** scutirea de impozit se aplică doar pentru handicap grav și accentuat? Mai sunt alte scutiri?

28. **D112, zilele de concediu medical din iulie 2026:** ANAF a adăugat „zile de prestații” (D_14a, D_15a, D_16a) pe lângă
    „din care plătite” (D_14, D_15, D_16). Prima zi neplătită intră la „zile de prestații” sau nu? Programul vechi și
    cel nou pun aceleași zile în ambele (angajatorul are cel mult 5, cum cere ANAF). Aveți o D112 din 2026 acceptată,
    cu un concediu medical, ca să vedem cum le-ați completat?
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

21. **Trecerea într-o nouă tranșă de vechime:** programul vechi schimba singur gradația și salariul în fișă. Cel nou
    doar arată lista celor care trec în altă tranșă, iar omul de la salarizare face schimbarea. E bine așa sau vreți
    să o facă singur?
22. **Cotizația de sindicat:** se calculează din salariul lunii curente? Programul vechi folosea, la cei cu concediu de
    odihnă, salariul de acum 3 luni (pare o greșeală).
23. **Deducerea personală:** se trunchiază la leu (fără zecimale, în jos), ca în programul vechi, sau se rotunjește?
24. **Verificarea salariului de încadrare:** mai e nevoie de verificarea față de anexele OUG 20/2016 și față de
    salariul maxim pe funcție din spital (programul vechi o avea)?
25. **D112:** spitalul depune o singură declarație sau și pentru sucursale? Cine e declarantul (nume, funcție)? Cât de
    des depuneți rectificative?

34. **Plata pe card:** la ce bănci plătește spitalul salariile și în ce fel (lista Excel trimisă băncii, fișierul de
    salarii BCR, altceva)? Pentru fiecare bancă cu listă: ce coloane cere (modelul ei, dacă îl aveți)? Programul nou
    recunoaște banca după contul IBAN; în programul vechi banca se alegea din fișă (detalii: `11-plata-card.md`).
35. **Fișierul BCR:** ce convenție și ce valută cere BCR în primul rând al fișierului (exemplul BCR are „OPM” și „ROL”)?
    Spitalul plătește salariile din trezorerie sau dintr-un cont BCR („cont curent de virare salarii”)?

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
- Grila deducerii personale avea două valori greșite (0,12 în loc de 12 și 0,07 în loc de 7).
- Gărzile de după o schimbare de salariu în timpul lunii intrau de două ori în venitul brut.
