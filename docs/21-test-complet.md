# Testul complet al aplicației, față de programul vechi (decembrie 2026)

Cerut de Andrei înainte de pașii următori: „un test în tot ce înseamnă aplicația, ca super-admin și ca administrator de
spital, cu o comparație cu aplicația veche”.

## Cum s-a testat

- Un mediu de probă separat (catalogul `salarii_proba_catalog`, bazele `salarii_proba_*`, cheile în dosarul temporar),
  cu API-ul care servește interfața construită, ca la spital. Spitalele de dezvoltare nu au fost atinse.
- **Super-admin:** spital nou pas cu pas („Spitalul Județean de Probă”, cu datele din programul vechi), verificarea și
  importul arhivei ZIP a copiei pseudonimizate (prin aceeași adresă a programului ca butonul din fișa spitalului;
  browserul de test nu poate atașa fișiere), parametrii legali și trimiterea lor la spitale.
- **Administratorul spitalului:** prima intrare cu parola provizorie, calculul lunii septembrie 2026, compararea cu
  plata din programul vechi, statul de plată, fluturașii, recapitulația, nota contabilă, listele lunare, plata pe card,
  D112, D100, setările, fișa angajatului, luna de lucru, închiderea lunii.
- Lista meniului vechi, intrare cu intrare, față de ecranele noi (din `legacy/menus/main.mnx.txt` și
  `docs/05-meniu-si-ecrane.md`); lipsurile importante au fost verificate în cod.
- Drumul unui spital nou fără program vechi (din șablon, angajați introduși în program, calcul, închidere, luna
  următoare) e acoperit de testele automate „spital gol” (prin API și prin ecrane) și de repetiția celor 14 sarcini din
  ghidul testului cu utilizatorul; toate trec.

## Ce merge

- Spitalul nou se pune în funcțiune din ecrane, cu verificarea CUI-ului (cifra de control, mesaj pe înțeles).
- Verificarea arhivei: 3 secunde, cu ce s-a găsit și observațiile pentru contabil; importul: 15 secunde (295 de angajați
  activi, 1.125 de fișe, tot istoricul). Luna de lucru: septembrie 2026, ca în programul vechi.
- Calculul lunii: 295 de angajați. **Comparația cu plata din programul vechi: 292 ies exact la fel, 3 au diferențe
  explicate** (greșeli cunoscute ale programului vechi: CAS pe concediile medicale, sindicatul la concediul de odihnă,
  deducerea sindicatului la funcția de bază). Venitul brut total e identic; suma de plată totală diferă cu câteva zeci
  de lei, toți explicați.
- Toate documentele lunii se fac: stat de plată (PDF, Excel), fluturași, recapitulație, notă contabilă, liste lunare,
  D112 și D100 (după completarea datelor spitalului în Setări). D112 și D100 trec de DUKIntegrator (`docs/09-d112.md`).

## Greșeli găsite

### Care opresc lucrul (reparate pe 14.12.2026)

1. **Luna nu se poate închide din cauza medicilor rezidenți cu contract doar pentru gărzi (14 contracte).** Avertismentul
   „salariul de încadrare sub salariul minim” se dă și la contractele de gărzi, unde „salariul” e baza gărzilor (salariul
   din martie 2018), nu un salariu lunar. Pe ecranul de calcul apare ca „nu oprește calculul; verificați că e corect
   așa”, dar la închidere oprește luna (`ServiciuInchidere`, tipul `SalariuSubMinim`). În programul vechi era doar un
   avertisment. **Reparat:** avertismentul nu se mai dă la contractele doar pentru gărzi; la celelalte contracte
   rămâne și oprește închiderea (plata sub salariul minim e o greșeală de date).
2. **Certificatul medical „în continuare” al cărui certificat inițial nu e în program** (dat înainte de trecerea pe
   programul nou sau la alt angajator): D112 cere data de început a certificatului inițial (Data_CMI), programul o caută
   doar printre certificatele lui și nu are unde să fie scrisă de mână. Declarația nu se poate descărca, deci luna nu se
   închide. În copie certificatul inițial nu e nici în datele programului vechi. Se va întâmpla la fiecare spital în
   prima lună; mai mult, un certificat în continuarea unuia care nu e în program nici nu se putea introduce ca
   continuare (deci i se reținea greșit prima zi). **Reparat:** la certificat se poate alege „Da, al unui certificat
   care nu e în program”, cu seria, numărul și prima zi a celui inițial (zilele anterioare se socotesc de la ea); la
   certificatele deja introduse sau importate, data se scrie la corectarea din ecranul D112, și într-o lună închisă
   (`docs/09-d112.md`, Data_CMI).

### După reparații: septembrie închis, octombrie lucrat

- Cu cele două reparații, D112 din septembrie s-a făcut complet din ecrane: data certificatului inițial scrisă o dată la
  corectarea din ecranul D112 (a trecut pe ambele certificate în continuare), CNP-ul copilului corectat. Luna s-a
  recalculat (aceleași sume) și s-a închis; vechimea a crescut, s-a deschis octombrie.
- Octombrie: o angajare pas cu pas (cu bancă și IBAN), un concediu de odihnă și un certificat în continuarea unuia de la
  angajatorul anterior (noua alegere din formular; procentul socotit cu zilele de dinainte, prima zi nereținută).
  Calculul: sub o secundă; sumele angajatei noi verificate de mână (salariu pe 12 zile, concediu de odihnă, concediu
  medical împărțit între spital și buget, CAS, CASS, impozit, contribuția la sindicat pentru nemembri din setări).
- D112 și D100 din septembrie și din octombrie trec prin DUKIntegrator; singurele greșeli sunt CNP-urile false ale
  copiei (persoana angajată în octombrie, cu CNP valid, nu are niciuna).

**De hotărât: gradația la trecerea într-o tranșă nouă de vechime.** După închiderea lui septembrie, 3 angajați au
trecut într-o tranșă nouă și octombrie nu se putea închide („gradația ar trebui să fie 3, nu 2”). În fișă gradația nu are
câmp: se pune singură la o încadrare nouă, deci contabilul trebuie să știe să salveze încadrarea neschimbată de la 1 a
lunii (mesajul nu spune asta). Salariul de încadrare nu crește odată cu gradația. Programul vechi le făcea singur, cu
setările 85 (gradația) și 83 (salariul) (`02-calcul-salariu.md`, „Diferență de comportament”). Variante: (a) la
închiderea lunii programul pune singur gradația nouă (și, la cerere, salariul funcției la noua gradație, din
`Functie.SalariuGradatie0–5`); (b) un buton „Pune gradația nouă” în lista de probleme; (c) rămâne de mână, cu mesajul
care spune ce e de făcut.

### Mărunte

- O cerere fără un parametru obligatoriu (ex. lista băncii fără bancă) primește „eroare a serverului” (500) în loc de un
  mesaj; ecranele trimit mereu parametrul, deci utilizatorul nu o vede.
- Prima intrare a primului administrator spune „parolă provizorie, primită de la administratorul spitalului”; el o
  primește de la furnizorul programului.
- Adresa scrisă de super-admin la spitalul nou nu e cea din declarații: după import, D112 și D100 folosesc setarea
  „Adresa sediului” venită din programul vechi. Două adrese pentru același lucru pot ajunge să difere.
- În panoul îngust (sub 1.000 de pixeli), tabelul certificatelor din ecranul D112 taie prima coloană (marca).
- Ecranul D112: „Declarația are o greșeală; fișierul se poate descărca după ce le reparați” („o repărați”).
- Încadrările importate fără dată de început apar „de la 01.01.0001” în fișă.
- Pe fluturaș, contribuția la sindicat a celor care nu sunt membri se numește tot „Cotizația de sindicat”.
- Statul de plată al lui octombrie nu se poate verifica cu programul vechi (copia are doar septembrie); pentru rularea
  în paralel e nevoie de lunile următoare din programul vechi (întrebarea 26).

### Din datele copiei, nu din program

- Niciun angajat nu are cont bancar (copia are numerele de card goale), deci plata pe card e 0.
- CNP-ul copilului la un certificat cod 09 e fals (pseudonimizare); CAEN-ul și declarantul lipsesc (golite în copie).

## Ce lipsește față de programul vechi

Din compararea meniului vechi, intrare cu intrare, cu ecranele noi (14.12.2026). Întrebările sunt cele din
`10-intrebari-pentru-specialist.md`.

### Așteaptă răspunsul specialistului (întrebările 41–42)

Statul de avansuri și concediile de odihnă plătite înainte (cu fluturașii de avans), listele pentru creditori și
borderoul mandatelor poștale (popriri, CAR, sindicat; câmpul „mandat poștal” se importă, dar nu se folosește),
planificarea concediilor de odihnă (și soldul anual de zile), statul de funcții, sumele pe articole bugetare,
centralizatoarele de cheltuieli / salarii, L153, M500, S1/S2, istoricul veniturilor unui angajat (adeverințele pentru
bănci).

### De făcut, nu depind de nimeni

1. Plata pe card împărțită pe surse de finanțare și fișierul de bancă standard (CSV, pain.001) (`11-plata-card.md`).
2. Sursa de finanțare ca listă de ales (acum e text liber în contract, deci recapitulația și nota pot avea variante
   scrise diferit) și datele locului de muncă din programul vechi (sporul secției, gestiunea, sursa).
3. Operațiile în masă din fișa veche: o primă ca procent pentru mai mulți angajați, sporul unei secții pentru toți,
   sursa de finanțare pentru toți, importul conturilor IBAN dintr-un fișier, anularea tichetelor sau a normei de hrană
   pentru toți. Acum există doar indexarea și verificarea încadrării.
4. Ecrane pentru ce calculul folosește, dar nu se vede: grila sporului de vechime și plafonările sporurilor (se importă
   și se aplică, nu se pot vedea sau corecta), numărul de tichete scris de mână.
5. Lista bursierilor rezidenți, lista OUG 63/2023, „salarii nete MS” (documentele pentru decontarea de la minister).
6. Drepturi pe fiecare meniu: acum sunt 4 roluri fixe (salarizare, contabilitate, consultare, administrator).
7. Contractul de muncă tipărit din fișă; lista pe grupe de vârstă; lista angajaților plecați pe o perioadă oarecare.

### De confirmat că nu mai trebuie (ca să nu mai apară ca lipsuri)

Al 13-lea salariu, sumele compensatorii din februarie 2018, salariile din decembrie 2009, reducerea drepturilor după
Legea 118/2010, fișele fiscale și exporturile CAS / șomaj (înlocuite de D112), grupele de secții și de funcții,
profesiile și motivele de suspendare, orele de concediu obligatoriu, fișele de evaluare.
