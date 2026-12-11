# Etapa „Finisare interfață”

Se face după rapoarte și declarații, înainte de rularea în paralel. Nu se aplică până nu o cere Andrei explicit
(„Treci la etapa Finisare interfață din plan”). Stilul vizual rămâne „Farmacie”; nu se folosește identitatea SXS.

Utilizatorii vin dintr-un program FoxPro, lucrează ore în șir și aproape doar cu tastatura. Prioritatea e
lizibilitatea și viteza de lucru, nu efectul vizual.

## Lucrul de la tastatură (obligatoriu)
- Enter trece la câmpul următor în formulare și în grila de pontaj.
- Săgețile navighează în grile și tabele.
- Scurtături pentru acțiunile frecvente (salvare, căutare angajat, luna următoare/anterioară), afișate în tooltip
  și într-un ecran de ajutor (F1).
- Niciun flux de lucru zilnic nu cere mouse-ul.

## Tabele și pontaj
- Tabele dense (rânduri de 36–40px), antet fix la derulare, separatoare orizontale, filtrare și sortare pe
  coloane, total pe ultimul rând.
- Cifrele din tabele: `font-variant-numeric: tabular-nums`, aliniate la dreapta, ca sumele să se alinieze pe coloană.
- Pontajul: grilă de tip foaie de calcul; weekendurile și sărbătorile legale marcate; celula activă cu contur clar.

## Formatare românească
- Sume: 12.345,67 lei (`Intl.NumberFormat('ro-RO')`). Date: zz.ll.aaaa. Câmpurile numerice acceptă virgula.
- Luna de lucru și starea ei (deschisă / închisă) se văd permanent în bara de sus.
- Diacriticele corecte (ș, ț cu virgulă) se afișează peste tot.

## Formulare și mesaje
- Etichete deasupra câmpurilor, erorile sub câmp, în text clar („CNP-ul are 12 cifre, trebuie să aibă 13”).
- Acțiunile distructive (ștergere, închidere de lună, recalculare) cer confirmare și spun exact ce se va întâmpla.
- Stări goale: o frază despre ce are de făcut utilizatorul și un buton.
- Focus vizibil pe orice element.

## Fonturi și accesibilitate
- Fonturile incluse în aplicație (pachete npm), nu încărcate de pe internet: aplicația rulează și pe servere de
  spital fără internet.
- Text de bază 14–15px, nimic sub 12px. Contrast minim WCAG AA.
- Fără gradiente, strălucire, umbre mari, animații la încărcare; animații doar ca răspuns la o acțiune, cu
  respectarea `prefers-reduced-motion`.

## Verificare
Capturi la 1366×768 (cel mai frecvent ecran în spitale) și 1920×1080 pentru fiecare ecran principal, arătate lui
Andrei înainte de commit-ul final al etapei.

## Ce s-a făcut (11 decembrie 2026)

- **Tastatura** (`web/src/lib/tastatura.ts`, pusă o dată în `Cadru`): Enter trece la câmpul următor (Shift+Enter înapoi),
  pe ultimul câmp salvează; Ctrl+S salvează formularul; Esc apasă „Renunță”; F3 / Ctrl+K duc la căutarea angajatului;
  Alt+A, Alt+L, Alt+C, Alt+S deschid Angajați, Luna de lucru, Calculul, Statul de plată; în luna de lucru Alt+↓ / Alt+↑
  trec la angajatul următor; în lista angajaților săgețile mută rândul, Enter deschide fișa. AltGr (diacriticele) nu
  pornește scurtăturile. F1 sau butonul din bara de sus arată lista (`components/Ajutor.tsx`).
- **Bara de sus**: luna de lucru și starea ei, pe orice ecran al spitalului.
- **Datele** (`components/data.tsx`, `lib/data.ts`): câmpurile de dată sunt text în formatul zz.ll.aaaa și primesc și
  forme scurte (150926, 15.9.26, 15.09); luna se alege în română (lista lunilor, anul, săgeți). Câmpurile native ale
  browserului arătau formatul și lunile în limba browserului („October 2026”).
- **Tabele**: `Table lunga` derulează în interior, cu antetul și totalul fixe (angajați, nota contabilă, diferențele
  primei luni); rândurile statului de plată au o singură linie (funcția apare la trecerea cu mouse-ul).
- **Pontajul tuturor** (`pagini/luna/PontajTuturor.tsx`, API `/api/spital/luna/pontaj`): foaie de calcul cu toți
  angajații lunii, Enter / săgeți ca în Excel, totaluri, salvare odată (un rând greșit oprește tot și se arată la celula
  lui), avertisment la plecarea de pe ecran cu modificări nesalvate. Zilele lucrătoare și sărbătorile lunii apar deasupra.
  Pontajul e pe excepții, ca în programul vechi (nu pe zile), deci nu are coloane de zile cu weekendurile marcate.
- **Confirmări**: calculul din nou al unei luni spune ce se înlocuiește (ștergerea și închiderea aveau deja).
- **Pozele**: testul `SpitalGolInterfataTeste` le face la 1366×768 și 1920×1080 când e dată variabila `CAPTURI_DIR`
  (datele inventate ale testului).
- Fonturile erau deja incluse în aplicație (pachetele `@fontsource-variable`), deci programul merge și fără internet.

## Ecranele care lipseau (11 decembrie 2026)

- **Zile libere** (`/zile-libere`): calendarul anului, cu sărbătorile legale numite. O zi se face liberă sau lucrătoare
  dintr-un clic, cu confirmare; lunile închise nu se schimbă. Concediile și certificatele medicale care cuprind ziua își
  refac zilele lucrătoare (le păstrează de la introducere), iar luna cere un calcul nou, ca după orice modificare.
- **Jurnalul modificărilor** (`/jurnal`, administratorul spitalului și salarizarea): cine, când, ce, valorile de dinainte
  și de după, cu filtre (perioada, cine, ce, marca). Din fișa angajatului, „Istoricul modificărilor” deschide jurnalul lui.
- **Fluturașii în fișa angajatului** (secțiunea „Fluturași”): lunile calculate ale angajatului, fluturașul pe ecran și în PDF.

## Indexarea salariilor (11 decembrie 2026)

- Din pagina Angajați, „Indexare salarii” (`/angajati/indexare`): data, procentul sau suma fixă, opțional un loc de muncă sau
  o funcție; lista arată salariul de acum și cel nou pentru fiecare, cu bife; „Indexează” cere confirmare.
- Ca în programul vechi (`indexari.scx`): salariul nou = salariul vechi plus procentul, rotunjit la bani și apoi în sus la leu
  întreg (în favoarea angajatului); fiecare primește o perioadă nouă de salariu de la dată. Cine are deja un salariu de la o dată
  ulterioară nu se poate indexa. Cei în concediu fără plată, cu contractul suspendat sau în concediu de creștere a copilului la
  acea dată apar nebifați (programul vechi îi scotea de tot); se pot bifa.
- Bifa „Indexează și salariile funcțiilor din nomenclator” (adăugată după verificarea încadrării): aceeași creștere, cu aceeași
  rotunjire, și pentru salariile pe gradații ale funcțiilor (toate sau doar funcția aleasă; cele necompletate rămân 0). Lista
  le arată înainte, iar indexarea se poate face și doar pentru funcții, fără niciun angajat bifat. Salariile funcțiilor nu au
  dată: valorile noi se folosesc de acum. Programul vechi nu le schimba la indexare, de aceea în copie au rămas în urmă.
- Nu s-au făcut încă: lista indexărilor (raportul vechi `rap_indexari`), până la răspunsul la întrebarea 42.

## De urmărit

- Testul prin interfață (`SpitalGolInterfataTeste`) s-a oprit de două ori, în aproximativ 20 de rulări, la verificarea lunii
  octombrie („Se verifică datele lunii…” peste un minut), imediat după o reconstruire; în 11 rulări la rând nu s-a mai repetat.
  Data viitoare se păstrează tot ce scrie testul (și mesajele serverului) ca să se vadă unde stă cererea.

## Verificarea încadrării (11 decembrie 2026)

- Funcțiile au acum salariul de bază pe gradații (bază, 1–5; la conducere pe gradul I și II), la normă întreagă, în lei
  întregi: se completează la Nomenclatoare, Funcții și se importă din programul vechi (`SALGR0`–`SALGR5`).
- Din pagina Angajați, „Verificarea încadrării” (`/angajati/incadrare`), ca fereastra veche „Generare salarii încadrare
  angajați conform sumelor aferente funcției”: la o dată, salariul fiecăruia față de cel al funcției, la gradația lui (la
  jumătate pentru salariul de 4 ore). Cei cu salariul mai mic sunt bifați; cei cu salariul mai mare nu (poate fi voit),
  dar se pot bifa; cine nu are gradația sau salariul funcției completat apare cu motivul. Pentru cei bifați, salariul devine
  cel al funcției de la acea dată (o perioadă nouă sau, dacă una începe chiar atunci, i se schimbă suma).
- În copia de date, salariile funcțiilor din programul vechi sunt rămase în urmă: din 295 de angajați care se pot compara,
  251 au salariul mai mare decât al funcției. Înainte de folosire, spitalul trebuie să le actualizeze.
- Indexarea nu schimbă salariile funcțiilor (nici programul vechi nu le schimba).
