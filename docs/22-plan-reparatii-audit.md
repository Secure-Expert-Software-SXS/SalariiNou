# Planul reparațiilor după auditul independent (decembrie 2026)

Pornește de la `docs/20-audit.md`. Ordinea: întâi cele 6 probleme critice, apoi securitatea (S1–S3), apoi problemele
importante care schimbă bani. Fiecare reparație: testul de audit al ei trece, toate celelalte teste rămân verzi, un commit.
Coloana **Hotărâre** spune dacă e nevoie de un răspuns înainte: **Andrei**, **specialist** sau **—** (se poate face direct).

Stare: aprobat de Andrei pe 14 decembrie 2026. Reparate: problemele critice (C1–C6), securitatea (S1–S3), partea 3a (în afară
de I4 + I18, care așteaptă confirmarea specialistului) și, din afara planului inițial, D11 și D8 (secțiunea 3d). Ce rămâne
așteaptă răspunsurile specialistului (3b) sau datele spitalului (3c), apoi secțiunea 4. Pe 15 decembrie s-a făcut și restul
auditului care se putea face aici (secțiunea 5); ce rămâne, cu motivul, e în secțiunea 6.

## 0. Pregătire (înainte de prima reparație)

- Raportul de audit și testele lui intră în git, ca reparațiile să aibă de ce să se lege. Întâi scot din raport și din anexe
  mărcile și sumele din copia spitalului (regula proiectului). Raportul are 3 trimiteri la mărci, iar anexele încă 9.
- Ca „toate testele verzi” să rămână adevărat, testele de audit care încă pică primesc `Skip = "Audit C4: de reparat"`.
  La fiecare reparație dispare un `Skip`, iar testul trebuie să treacă.
- Două teste de audit cer altceva decât ce cred eu că e corect (C1 și I5, mai jos). Le schimb doar dacă Andrei e de acord.

## 1. Probleme critice

| Nr. | Ce repar | Cum | Hotărâre |
| --- | --- | --- | --- |
| C1 + I6 | „Ore absente” din pontaj e de fapt un număr de **zile** | Eticheta devine „Zile absente” peste tot: pontajul unui angajat, pontajul tuturor, mesajele, jurnalul. Limita: cel mult zilele lucrătoare ale perioadei, nu 744. „Nemotivate” trebuie să fie cel mult câte absențe sunt în total. Dacă zilele lucrate ies sub 0, motorul nu calculează angajatul și dă un mesaj cu marca. În bază coloana își păstrează numele vechi. | Andrei: sunt **împotriva testului** de audit (vezi mai jos) |
| C3 | Luna se închide deși există o „problemă gravă” | O singură regulă pentru ce oprește închiderea, folosită de ecranul de calcul, de verificarea dinaintea închiderii și de D112. „Baza lipsă” (gărzi fără salariul din martie 2018) oprește închiderea. Ecranul de calcul numără angajații necalculați la fel ca lista de probleme. | — |
| C6 | Gradația la trecerea într-o tranșă nouă oprește închiderea, fără să spună ce e de făcut | Specialistul a cerut pe 9 decembrie (întrebarea 21) ca programul **să nu schimbe singur** sumele. De aceea propun un buton în lista de probleme: „Pune gradația nouă de la 1 [luna]”. Arată lista oamenilor și cere confirmare. Salariul nou al funcției la noua gradație se pune doar la o bifă separată, nebifată la început. Mesajul spune și drumul de mână. Problema oprește în continuare închiderea, altfel omul rămâne plătit pe gradația veche. | Andrei: confirmă butonul |
| C2 | D112 a unei luni închise se reface din datele de acum | La închidere, programul păstrează pentru fiecare contract datele care nu au istoric: persoanele în întreținere, pensionar, handicap, casa de sănătate, tipul locului de muncă, sindicatul, sursa de finanțare. D112, D100, nota contabilă și recapitulația unei luni închise le folosesc pe acestea. Rectificativa rămâne singurul drum care ia datele de acum. Verificarea „nu mai dă aceleași sume” rămâne ca plasă de siguranță. Corectarea datelor certificatelor medicale în luna închisă merge și după aceea. | **Andrei**: varianta (A) sau (B), mai jos |
| C4 + D2 | Pensionarii cu timp parțial plătesc baza minimă de CAS/CASS | Documentul ANAF al D112 (motivExc) dă motivele de excepție: 1 elevi și studenți sub 26 de ani, 2 ucenici sub 18 ani, 3 persoane cu handicap, 4 **pensionari pentru limită de vârstă**, 5 mai multe contracte care ating salariul minim. În fișă, „Pensionar: Da/Nu” devine „Nu / Pentru limită de vârstă / Alt fel de pensie”. Doar limita de vârstă scutește. Importul din programul vechi pune „Da” ca limită de vârstă (așa îi trata programul vechi). D112 scrie motivul potrivit (azi e mereu 5), inclusiv 3 pentru handicap. Elevii și studenții (motivul 1) primesc o bifă nouă în fișă. | specialist: întrebarea 50 (se poate face înainte de răspuns, după textul ANAF) |
| C5 | Cheile se pot pierde | 1) Cheia copiilor de siguranță nu se mai creează singură dacă există deja copii; programul se oprește cu un mesaj clar. 2) Setare nouă, `CHEI_REZERVA_DIR`: un al doilea loc pentru chei, în afara serverului (stick sau dosar pe altă mașină). Instalarea îl cere. Programul copiază acolo cheia copiilor și fiecare cheie CNP nouă, la „Spital nou”, și verifică copia. 3) Avertisment permanent pentru administrator și super-admin cât timp locul de rezervă lipsește sau are alte chei. 4) La pornire, cheia CNP a fiecărui spital se verifică pe un CNP din bază (R13). | Andrei: OK pe idee; locul îl alege IT-ul spitalului |

**Unde nu sunt de acord cu auditul**

- **C1, testul `Opt_ore_absente_inseamna_o_zi_nu_opt_zile`:**
  - Testul cere ca 8 scris în câmp să însemne 8 ore, adică o zi.
  - Câmpul a fost întotdeauna în **zile**:
    - programul vechi îl numea „Zile Absente” (`legacy/forms/oreabsente.scx.txt:134`);
    - mesajele lui vorbesc de „zile de absențe” (`fispers.scx.txt:8424`);
    - formula vechii lucrează cu el ca zile (`fispers.scx.txt:8903`).
  - Datele importate sunt în zile; dacă le-am trata ca ore, s-ar strica.
  - Raportul de audit însuși propune ca reparație eticheta „Zile absente”. Greșeala e eticheta, nu calculul.
  - Testul devine: „o zi absentă = 21 de zile lucrate, 6.300 lei”, plus un test că 30 de zile absente sunt refuzate.
- **I5, testul `Pontajul_pe_toata_luna_nu_se_pierde…`:**
  - Exemplul testului: pontaj pe 1–30 cu 3 absențe, iar salariul se schimbă pe 15. Testul cere 19 zile lucrate și orele de noapte plătite.
  - Programul nu are de unde ști în care jumătate de lună au fost absențele, iar salariul diferă între jumătăți (6.600 / 7.000). Orice împărțire ar fi o ghicire.
  - Propun ca angajatul să nu se calculeze. Mesajul ar fi: „Marca X: pontajul de pe 1–30 cuprinde schimbarea de salariu din 15; împărțiți-l pe cele două perioade”. Același mesaj apare și la verificarea dinaintea calculului.
  - Testul s-ar schimba: cere mesajul, nu 19 zile. Pierderea în tăcere, care e problema reală, dispare oricum.
- **C2, „critică”:** de acord.
- **R7, redeschiderea lunii:** auditul o cere. Ea contrazice hotărârea din decembrie („o lună închisă nu se redeschide”). Nu o fac fără o hotărâre nouă. Cu C2 și C3 reparate, nevoia scade mult.

**C2, cele două variante**

- **(A) Recomandat.** Datele de mai sus se păstrează la închidere, pentru fiecare contract (un tabel nou, scris o dată
  pe lună). E puțin de lucru, iar pentru utilizatori nu se schimbă nimic.
- **(B)** Aceste date primesc istoric, cu „de la / până la”, ca salariul. E mai corect pe termen lung, dar cere
  ecrane noi în fișă, iar fiecare modificare pune întrebarea „de la ce dată?”.

## 2. Securitate

| Nr. | Ce repar | Cum | Hotărâre |
| --- | --- | --- | --- |
| S1 | O formulă de sindicat cu 200.000 de paranteze oprește programul pentru toți | Formula poate avea cel mult 300 de caractere și 20 de niveluri de paranteze, verificate la salvare (nomenclator, setări) și la citire în motor. Test: formula „bombă” primește un mesaj, nu oprește programul. | — |
| S2 | Un cont blocat rămâne logat până la 8 ore | Sesiunile deschise se verifică din nou la cel mult un minut. Azi verificarea nu rulează deloc, pentru că setarea pentru răspunsurile 401 și 403 o înlocuiește din greșeală (`Program.cs:62`). Blocarea, schimbarea rolului și parola nouă invalidează sesiunile deschise. Test: un cont blocat primește 401 la cererea următoare. | — |
| S3 | „Consultare” și „Contabilitate” văd CNP-uri, conturi bancare și diagnostice | Pentru aceste roluri: CNP-ul arătat ca `1******1234`, contul bancar doar cu ultimele 4 cifre, fără codul de diagnostic, fără CNP-urile copiilor. Excelul de comparare doar pentru salarizare și administrator. Plata pe card (fișierul băncii) rămâne la contabilitate, cum e azi. Test pe fiecare rol. | **Andrei**: care roluri văd datele întregi (propun: administratorul spitalului și salarizarea) |

## 3. Probleme importante care schimbă bani

### 3a. Greșeli clare, de reparat direct

Câteva dintre ele vin din programul vechi. Diferențele apar în comparația cu el, cu explicație
(`DiferenteProgramVechi`), ca la celelalte greșeli cunoscute, și se trec în `CLAUDE.md`.

| Nr. | Ce repar | Cum | Hotărâre |
| --- | --- | --- | --- |
| I7 | O sumă fixă de pe fișă intră de două ori când salariul se schimbă în lună | Se adună o singură dată, pe prima perioadă, ca premiile. | — |
| I11 | CNP-urile care încep cu 7 sau 8 (rezidenți străini) dau vârstă greșită, deci se pierde deducerea pentru tineri | Motorul folosește aceeași regulă ca `Cnp.cs`. | — |
| I12 | Un certificat cu cod 10 șterge suma de recuperat de la buget a celorlalte certificate din lună | Sumele se adună, nu se înlocuiesc. | — |
| I10 | La contractul doar pentru gărzi, orele de noapte apar 0 pe fișă, dar intră în brut | Aceeași regulă pe fișă și în brut: la contractul de gărzi nu se plătesc. | — |
| I5 | Pontajul pe toată luna se pierde în tăcere la o schimbare de salariu | Vezi mai sus: angajatul nu se calculează și primește un mesaj. | Andrei (testul) |
| I4 + I18 | Orele de noapte și suplimentare ale celui venit sau plecat în cursul lunii se plătesc aproape dublu; corecția de la orele duble nu se aplică din cauza literelor mari | Tariful orar se socotește din zilele lucrătoare ale lunii întregi, când baza e o sumă lunară. Comparația setării nu mai ține cont de literele mari. | specialist: întrebarea 60, doar confirmare |
| I17 | O diferență de concediu medical scrisă de mână scapă de CAS și CASS când în lună există și un certificat | **Reparat (14.12.2026).** DUKIntegrator nu primește diferența ca sumă separată: ANAF o vrea pe certificatul ei (D_20a/D_21a, cuprinse în D_20/D_21). Diferența se scrie acum pe certificat (partea spitalului și partea din FNUASS), intră în sumele lui, deci în CAS, CASS și D112 (B3_7D); câmpurile din „Alte sume” au ieșit din ecran (rămân doar pentru sumele aduse din programul vechi; în copia de date nu le folosește nimeni). Teste: `CalculD112Teste.Diferenta_pentru_luna_anterioara_se_declara_pe_certificat` (cu DUKIntegrator), `ApiConcediiMedicaleTeste.Diferenta_pentru_luna_trecuta_se_scrie_pe_certificat`. | Andrei (aprobat) |
| I20 | Sporul de vechime de pe fișă e doar al ultimei părți de lună | Pe fișă apare suma pe toată luna (cea din brut e deja corectă). | — |
| D1 | Timp parțial sub salariul minim, cu concediu medical: câmpul B4_8D din D112 (și obligația 458) iese greșit, uneori negativ | Regula din nota ANAF din 14.08.2026 („zile lucrate + zile de concediu medical”), cu test. | — |
| L3 | Certificatul cu cod 91 (copil cu boală gravă) oprește închiderea; codurile 16, 17 și 92 lipsesc | O singură listă de coduri, cea din nomenclatorul ANAF, folosită de șablon și de verificarea D112. Codurile lipsă intră în șablon, cu plătitorul și procentul de la specialist. | specialist: întrebarea 57, pentru procente |

### 3b. Cer întâi răspunsul specialistului

Partea de program se pregătește ca **date** (o bifă pe tipul de concediu, un parametru legal), ca răspunsul să schimbe o
valoare, nu programul.

| Nr. | Ce e greșit | Ce fac după răspuns | Întrebarea |
| --- | --- | --- | --- |
| I1 | Impozit pe indemnizațiile pentru copilul bolnav (09, 91), risc maternal (15) și, poate, 17 | **Pregătit (14.12.2026):** regula legală `ConcediiMedicaleFaraImpozit` (cod + de la ce lună), azi doar 08, ca în programul vechi. După răspuns se adaugă codurile cu data lor, iar cele două teste de audit pornesc. | 53 |
| I2 | Două contracte sub salariul minim la aceeași persoană: CASS-ul spitalului iese negativ | Aceeași regulă la CAS și CASS, fără sume negative; pe contract sau pe persoană, după răspuns. Testul de audit cere „pe contract” și se schimbă dacă răspunsul e altul. | 52 |
| I3 | Popririle nu au limita de 1/3 sau 1/2 din salariul net | Reținerea de tip poprire primește felul ei („pensie de întreținere” sau „alte datorii”). Limita o socotește programul, cu avertisment cu marca și suma. Rămâne de lămurit ordinea reținerilor și dacă programul limitează singur. | 54 |
| I8, I9 (I8 reparat 14.12.2026: diferența se adaugă la orice contract, cum spune ecranul; I9, măsura de până la răspuns, 14.12.2026: indemnizația de conducere în sumă fixă nu se mai primește la Nomenclatoare și nu se mai acordă în fișă, cu mesaj) | „Diferența de impozit” scrisă de mână nu are efect la un singur contract; indemnizația de conducere în sumă fixă iese 0 | Le fac să meargă sau le scot de pe ecran, după răspuns. Până atunci, la salvare apare un mesaj că nu au efect. | 61 |
| I16 | Om la salariul minim cu concediu medical: baza CAS/CASS poate ieși negativă | Suma netaxabilă se dă proporțional sau întreagă, după răspuns; oricum, fără bază negativă. | 59 |
| I19, L2 | Prima zi neplătită: la certificatele în lanț, calendaristică sau lucrătoare, ce coduri, după ce dată | După răspuns. | 55 |
| L1 | Recalcularea indemnizației la 7 și la 14 zile de boală (din iulie 2026) lipsește | Regula și câmpurile D112 (D_20a, D_21a, B3_7D). | 56 |
| L6 | Procente și plătitor la 02, 04, 07, 51 | Doar valori în șablon. La 02 specialistul a confirmat 80%, cât are șablonul (15.12.2026, întrebarea 37). | 57 |
| L7 | CASS pe vouchere de vacanță | Schimb valoarea implicită a setării, după răspuns. | 62 |
| L5 | Gărzile: procentele (100/125/150% sau tarif + 75% / + 100%) și actul care îngheață baza la martie 2018 | Doar valori în șablon, dacă diferă. Cea mai mare sumă nelămurită. | 51 |
| L8 | Pragul de 6.000 lei la indemnizația de hrană: netul cu sau fără hrană | Regula și valoarea din cod, mutate la parametri legali. | 58 |

### 3c. Depind de spital, nu de specialist

- **D10, bursa de rezidențiat:** contează doar dacă spitalul are rezidenți cu bursă.
- **I13, sporul „procent din gărzi”:** contează doar dacă spitalul are un astfel de spor. Până atunci, nomenclatorul îl
  refuză la salvare cu un mesaj clar, în loc să oprească calculul.
- **I14, media sporurilor la concediul de odihnă:** cere istoricul lunilor, deci se face odată cu copiile lunare din programul
  vechi (întrebarea 26).

### 3d. Din raportul de audit, adăugate după aprobarea planului

| Nr. | Ce era greșit | Ce s-a făcut |
| --- | --- | --- |
| D11 | Fluturașul unei luni aduse din programul vechi dădea „eroare de program” | **Reparat (14.12.2026).** Fluturașul se face din sumele statului de plată, care citește acum și sumele vechi (vechime, ore, concedii, prime); totalul de plată, care lipsește din istoric, e cardul plus restul de plată (în copia de date, la 99% din rânduri exact netul minus impozitul și reținerile). Test: `ApiCalculTeste.Fluturasul_unei_luni_din_programul_vechi`. |
| D7, D12 | D100, nota contabilă și recapitulația unei luni închise se refăceau cu vărsământul și rândurile notei de acum | **Reparat (15.12.2026).** La închidere se păstrează pe lună vărsământul pentru handicap și rândurile notei; luna închisă le folosește pe acestea (sursa de finanțare și sindicatul erau deja păstrate, de la C2). Ecranul notei spune când folosește rândurile de la închidere. Test: `ApiInchidereTeste.Dupa_inchidere_nota_si_D100_lunii_inchise_raman_cele_de_la_inchidere`. Rămâne D100 rectificativă (formularul 710), dacă e nevoie. |
| D8 | Fișierul BCR scrie valuta „ROL” | **Pregătit (14.12.2026).** Instrucțiunile BCR cer „moneda contului plătitor”, dar singurul lor exemplu are „ROL”; nu e sigur că „RON” e corect. Valuta e acum o setare a băncii (goală = ROL), ca și convenția. Rămâne de trimis un fișier de probă la BCR înainte de prima plată (spitalul). |

D5 (impozitul pe sedii secundare) s-a închis: spitalul nu are sedii secundare (specialistul, 15.12.2026, întrebarea 38).

D9, D13, D14, R6 și I15 sunt în secțiunea 5; D3, D6 și L4, în secțiunea 6 (ce nu se face și de ce).

## 4. După acestea (nu fac parte din cererea de acum)

Lucrul simultan (R1–R5, cu o blocare pe spital la calcul și închidere), instalarea de probă pe un calculator curat (R8),
ecranele (U1–U8), restul de la instalare (R9–R16), calitatea testelor (T1–T5) și documentația (N1–N7). Le pun în ordine
după ce se termină lista de mai sus.

## 5. Restul auditului (cererea lui Andrei din 15.12.2026: „tot ce e în audit”)

| Nr. | Ce era | Ce s-a făcut |
| --- | --- | --- |
| R1–R5, U4 | Doi oameni care lucrau deodată se puteau încurca: o salvare în timpul calculului scăpa nevăzută, două închideri deodată creșteau vechimea de două ori, aceeași salvare trimisă de două ori lăsa două rânduri, o fișă salvată peste modificarea altcuiva o ștergea | **Reparat (15.12.2026).** Calculul, închiderea, indexarea, încadrarea, pornirea lunii, gradațiile și importul iau blocarea întregului spital (PostgreSQL, `SalariiDbContext.Blocare.cs`); orice altă salvare ia blocarea comună. Un rând nou identic cu unul salvat între timp se oprește cu mesaj. Fișa poartă versiunea rândului: salvarea peste modificarea altcuiva spune cine și când a modificat. Formularele nu trimit de două ori la dublu clic. Teste: `ApiLucruSimultanTeste`. |
| S4 | Un Excel „bombă” (foarte mare după despachetare) putea opri programul | **Reparat.** Înainte de deschidere: cel mult 2.000 de părți și 200 MB despachetat (`ExcelPrimit`). |
| S5 | Nu se ținea minte cine a intrat și cine a citit sau a descărcat date personale | **Reparat.** Jurnalul accesului (`jurnal_acces` în catalog, 12 luni): logările reușite și nereușite (cu motivul), ieșirile, fișele deschise, plata pe card, certificatele pentru D112, căutarea după CNP și orice fișier descărcat (stat, fluturași, declarații, fișierul băncii, exportul). Îl văd administratorul spitalului (meniul „Jurnalul accesului”) și super-adminul (fișa spitalului). Test: `ApiSigurantaTeste`. |
| S8, M-1 | Fără limită de încercări pe adresă; parola provizorie nu expira; mesajul de logare spunea dacă un e-mail are cont | **Reparat.** Cel mult 10 logări pe minut de la același calculator (429, cu mesaj); parola provizorie e bună 7 zile; întâi se verifică parola, abia apoi se spune „cont blocat” sau „spital inactiv”, iar un e-mail fără cont răspunde la fel și în același timp. În spatele unui proxy (cloud), adresa vine din `X-Forwarded-For` doar de la proxy-urile din `ADRESE_PROXY` (și M-16, partea de proxy). **Rămâne:** al doilea factor la logarea super-adminului (cere o hotărâre: aplicația de pe telefon și dacă se adaugă o bibliotecă pentru codul QR). |
| S9, M-2, M-3, M-4, M-14 | Fără antete de siguranță; cererile de pe alt site erau primite; datele personale puteau rămâne în cache; `/stare` dădea versiunea oricui | **Reparat** (`Siguranta.cs`). HSTS, CSP, `X-Frame-Options`, `nosniff`, `Referrer-Policy`, fără antetul `Server`; `no-store` pe tot `/api`; o cerere care schimbă date venită de pe alt site primește 403; versiunea doar pe serverul însuși. |
| M-5 | Sesiunea ținea 8 ore glisante, fără ieșire la inactivitate | **Reparat.** O oră fără nicio cerere închide sesiunea; oricum, după 12 ore de la logare se intră din nou. |
| S10, M-6, M-8, M-9, M-11 | CSV-urile exportului puteau porni formule în Excel; convenția BCR nefiltrată; exportul se nota înainte să ajungă; fișierul temporar putea rămâne; drepturile pe dosarul cu parole se puneau abia la sfârșitul instalării | **Reparat.** Textele care încep cu `= + - @` primesc un apostrof; convenția trece prin filtrul de caractere BCR; exportul se notează când ecranul confirmă că a primit arhiva; fișierul temporar se șterge singur și la o cădere; dosarul setărilor și cel de rezervă al cheilor sunt închise încă de la pasul 2 al instalării. |
| M-7 | Jurnalul modificărilor păstra codurile de diagnostic și contul bancar întreg | **Reparat.** Diagnosticele apar ca „[date medicale]”, contul doar cu ultimele 4 caractere, cheile conturilor ca „[secret]”. |
| M-10 | Un DBF cu antet fals putea cere gigaocteți de memorie | **Reparat.** Numărul de înregistrări din antet se verifică față de mărimea fișierului; arhiva are cel mult 50.000 de fișiere. |
| M-13 | Administratorul spitalului vedea textul greșelilor copiilor (căi, alte spitale) | **Reparat.** Primește doar felul avertismentului. |
| S11 | O angajare fără „încadrare” dădea eroare de program | **Reparat.** Mesaj pe câmp pentru fiecare parte lipsă. |
| R9 | O actualizare întreruptă lăsa copia de noapte oprită pentru totdeauna, iar programul nou putea porni peste baze vechi | **Reparat.** Cât durează actualizarea, serviciul nu pornește singur (nici după o repornire a serverului); sarcinile și pornirea serviciului revin și la Ctrl+C. Scriptul ține minte ce a făcut (`actualizare-in-curs.json`): rulat din nou din același pachet, reia de unde a rămas, cu copia și programul de dinainte păstrate prima dată. |
| R10 | Migrarea sărea peste spitalele dezactivate | **Reparat.** `migreaza` aduce la zi toate bazele neșterse; reactivarea și exportul aduc întâi baza la zi. |
| R11 | Refacerea din copie nu era „totul sau nimic”, iar mesajul „datele au rămas cum erau” apărea și când nu era adevărat | **Reparat.** Bazele de acum se mută deoparte, cele refăcute le iau locul, iar la o greșeală totul se pune la loc (mesajul spune ce s-a întâmplat); cele vechi se șterg doar la sfârșit. `Reface.ps1` deosebește „nu s-a refăcut” de „refăcut, dar neadus la versiunea programului”. |
| R12 | O copie de noapte nereușită se vedea doar dacă cineva deschidea pagina | **Reparat.** Se scrie și în jurnalul Windows (Application, sursa „Salarii.Api”, eroarea 1001), unde o vede IT-ul sau programul lui de supraveghere. Un e-mail ar cere setările serverului de e-mail al spitalului: de făcut la nevoie. |
| R13 | O cheie CNP greșită nu era observată | Reparat la C5 (verificarea cheii pe un CNP din bază). |
| R14 | Instalarea lăsa parolele citibile până la sfârșit | **Reparat** odată cu M-11. |
| R15 | Certificatul https expira fără avertisment | **Reparat.** Cu 30 de zile înainte: avertisment pentru super-admin și administratorul spitalului, și în jurnalul Windows la pornire; pașii de înlocuire în `tools/instalare/CITESTE.md`. |
| R16 | Un spital cu codul terminat în `_refacere` putea fi șters de proba lunară | **Reparat.** Codurile cu `_refacere` nu se mai primesc. Copia nereușită nu rămânea oricum cu nume de copie bună (se scrie întâi ca `.partial`). |
| U1, U2 | Datele tastate se pierdeau fără întrebare; „2.125” se citea 2125 | **Reparat.** O singură întrebare „Plecați fără să salvați?” pentru toată aplicația (`lib/nesalvat.ts`, `GardaNesalvate`); la ieșirea din câmp numărul se rescrie românește, ca omul să vadă ce a înțeles programul (`lib/numere.ts`). |
| U3 | Baza scrisă de mână a unui certificat medical se recalcula la o corectare | **Reparat.** Certificatul ține minte că baza e din adeverință, iar formularul de corectare pornește cu ea. |
| U5 | Cursorul se pierdea după „Continuă”, „Modifică”, „Salvează” | **Reparat.** Cursorul trece în primul câmp și se întoarce pe butonul care a deschis formularul. |
| U6 | Mesaje de programator („nu e încă implementat”, „Failed to fetch”) | **Reparat.** Parametrul legal lipsă spune ce valoare, pentru ce lună și unde se completează; descărcările spun că serverul nu răspunde. |
| U7 | „Pontajul tuturor”: greșeli fără marcă, Enter salva, 11.000 de căsuțe deodată | **Reparat.** Rândurile se desenează pe bucăți, Enter în căutare duce la angajat, greșelile au marca, numele și coloana. |
| U8 | Prima lună pornea fără confirmare | **Reparat.** Întrebare cu luna aleasă și ce înseamnă. |
| U9 | Căutare fără CNP, „98” devenea 2098, valori greșite pierdute, luna angajatului doar pentru luna de lucru, indexarea fără „anulează” | **Reparat.** Căutarea după CNP (trecută în jurnalul accesului), anii scriși scurt, mesaje la marca sau numărul greșit, luna unui angajat și pentru lunile trecute (doar de citit), anularea ultimei indexări cât luna e deschisă. |
| R6 | Pași lăsați pe jumătate | **Reparat.** O bază goală rămasă de la o punere în funcțiune întreruptă se face din nou; trimiterea parametrilor centrali nu se oprește la un spital căzut; `import --reface` cere confirmare. |
| T1, T2 | Diferențele față de programul vechi erau „explicate” cu toleranțe largi | **Reparat.** Fiecare diferență se explică doar cu suma ei exactă, cu semn (`DiferenteProgramVechi`, cu teste). |
| T4 | Testele se puteau sări în tăcere chiar la livrare | **Reparat.** Modul livrare (`SALARII_LIVRARE=1`, `Livrare.cs`): un test care s-ar sări pică; `tools/pachet.ps1` nu face pachetul dacă ceva nu trece. Rulat: 0 picate. |
| T6 | Testul „spital gol” avea doar 4 angajați simpli | **Reparat.** A doua poveste, `SpitalGolCazuriGreleTeste`: salariul schimbat prin indexare în mijlocul lunii și o diferență de net, cu sumele socotite de mână. |
| N1, N5, N7 | Documentația de la început rămăsese în urmă | **Reparat.** `.env.example` cu toate setările, `CLAUDE.md` la zi, semnele „VERIFICAT?” din șablon scoase unde există răspuns. |
| I15 | Valori legale scrise în program (orele suplimentare, plafonul concediului medical, sumele din OUG 63/2023) | **Reparat.** Parametri legali cu perioadă; un spital vechi folosește valoarea de azi până primește parametrii centrali. |
| D9 | Plata pe card nu se putea face pe surse de finanțare; numerarul nu avea document | **Reparat.** Plata pe card (ecranul, lista Excel, fișierul BCR) se poate face pe o sursă de finanțare; lista lunară nouă „Plata în numerar”, cu semnătura de primire. Avansul (BANCA-3) nu e nevoie: spitalul nu folosește statul de avansuri (specialistul, întrebarea 42). Bursa (BANCA-4) e D10. |
| D13 | Statul de plată nu se închidea la vedere; fluturașul avea sporurile și concediile medicale într-un rând | **Reparat.** Statul are venitul net, baza de impozit, reținerile pe feluri și sumele adăugate (rândul se verifică cu creionul) și se poate face pe loc de muncă sau pe sursă; fluturașul are fiecare spor, fiecare certificat medical și hrana cu suma ei. Pe datele de probă, toate cele 294 de rânduri și fluturași se închid. |
| D14 | Hrana în afara brutului în recapitulație și notă; certificate confundate în lista concediilor medicale | **Reparat.** Hrana în afara brutului apare la sumele adăugate (recapitulație) și o singură dată în notă; certificatele noi au în calcul număr cu minus, deci nu se mai confundă cu cele importate. Lista pe feluri de concediu exista deja (lista centralizată, pe coduri). Nota nu are plata netului (421 = 5121): nici programul vechi n-o avea, se înregistrează din extras. |

## 6. Ce rămâne din audit și de ce (15.12.2026)

**Cer o hotărâre a lui Andrei**

- **R7, redeschiderea unei luni închise.** Contrazice hotărârea din decembrie („o lună închisă nu se redeschide”). Cu C2, C3,
  D7, D12 și R1–R5 reparate, motivele auditului au scăzut mult: greșelile de date fără bani se corectează și în luna închisă
  (certificatele pentru D112), banii greșiți se corectează în luna de lucru. Dacă se vrea totuși: doar ultima lună închisă,
  doar administratorul spitalului, cu motiv scris în jurnal, și numai cât nu s-a descărcat D112 a lunii următoare.
- **Al doilea factor la logarea super-adminului** (S8, partea rămasă; restul e reparat): codul de 6 cifre dintr-o aplicație de pe telefon (Google
  Authenticator, Microsoft Authenticator). Cere o bibliotecă mică pentru codul QR. Contează mai ales în cloud.

**Nu sunt de acord să le fac acum (argumentat)**

- **D3, rectificativa.** Tipurile de rectificativă lipsă (2, 4, 5, 7, 8 din schemă) sunt hotărâri judecătorești, AJOFM și
  anularea rezervei verificării: nu țin de un spital (`docs/09-d112.md`, „D112 rectificativă”); 3 și 9 se pot alege.
  O rectificativă pentru o lună dinaintea programului nu se poate face din program, pentru că lunile acelea nu au fost
  calculate aici: se face din programul vechi, păstrat doar pentru citire. „Pornește de la ultima descărcată, nu de la
  cea depusă”: programul nu poate ști ce s-a depus la ANAF; regula de lucru e să se depună fișierul descărcat (ecranul
  spune când a fost descărcat ultimul și de cine). De revăzut doar dacă spitalul a avut astfel de cazuri.
- **L4 și N2, valorile legale dinainte de 2026.** Regula 4 din `CLAUDE.md` („recalcularea unei luni vechi dă același
  rezultat”) e pentru lunile calculate de acest program: fiecare are parametrii ei cu perioadă și rezultatele păstrate.
  Lunile dinaintea pornirii sunt istoric adus din programul vechi (pentru medii, baze de concediu medical, fluturași), nu se
  recalculează. A introduce toată legislația din anii trecuți ar fi multă muncă pentru ceva ce nu se folosește. Regula
  din `CLAUDE.md` spune acum asta limpede.

**Nu se pot face pe acest calculator sau fără date din afară**

- **D6 și T3:** comparația cu o D112 **acceptată** de ANAF. *Început 16.12:* D112 depusă pe septembrie, comparată pe sume
  (`docs/09-d112.md`, „Comparația cu D112 depusă de spital”): calculul e același, diferențele vin din datele schimbate după
  copie. Mai trebuie: o copie nouă a datelor (comparația la leu) și răspunsurile la întrebările 72–73.
- **D4:** DUKIntegrator se rulează de om la fiecare lună, până se adună încredere (testele îl rulează deja pe datele de probă).
- **D8:** un fișier BCR de probă trimis la bancă înainte de prima plată (spitalul).
- **R8:** instalarea de probă pe un calculator curat, cu refacere din copie.
- **T5:** mai multe luni și al doilea spital în testele golden, când vine istoricul lunar (setarea 138).
- **N6:** testul cu un om de la salarizare (`docs/18-test-cu-utilizator.md`) nu s-a făcut încă.
- **3b, 3c:** răspunsurile specialistului (întrebările 43–71) și datele spitalului (D10 bursa, I13, I14).

**De ținut minte**

- **L9:** înainte de primul calcul din ianuarie 2027, valorile legale noi (salariul minim, suma netaxabilă, hrana, plafonul
  doctoratului, câștigul mediu), adăugate de super-admin în parametrii centrali.
- **S6:** un spital șters definitiv rămâne în copiile de siguranță până se rotesc (cel mult 12 luni). Se scrie în contract
  (termenul de păstrare a copiilor), ca promisiunea de ștergere să fie cinstită.
- **S7, N4:** în cloud, cheile CNP într-un seif de chei și utilizatori PostgreSQL separați pe spital. Înainte de cloud, nu
  înainte de primul spital local.
- **Capitolul 3 al auditului și N3 (paritatea cu programul vechi):** rapoartele lipsă, în ordinea din răspunsul specialistului
  (întrebarea 42): raportul pe articole bugetare, lista indemnizațiilor după OG 42/2023, centralizatorul salariilor,
  centralizatoarele pe mai multe luni, lista de personal pe grupe de vârstă, S1 și S2, L153 anual, fișele de evaluare; plus
  situația recapitulativă pentru trezorerie (DOC-3, de confirmat cu contabilul șef) și cererea de recuperare din FNUASS.
  Sunt funcții noi, nu reparații: etapa următoare.
