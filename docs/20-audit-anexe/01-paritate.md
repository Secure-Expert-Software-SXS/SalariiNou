# 01 – Matricea de paritate: programul vechi (Visual FoxPro) → programul nou (SalariiNou)

Audit independent, 14 decembrie 2026. Făcut numai prin citirea surselor (fără rulare, fără teste, fără bază de date).

## Cum s-a lucrat și ce înseamnă coloanele

- **Programul vechi:** `legacy/menus/main.mnx.txt` (137 de opțiuni de meniu, citite cu comanda fiecăreia),
  `legacy/forms/` (302 ferestre), `legacy/reports/` (164 de rapoarte), `legacy/progs/`.
  Pentru fiecare fereastră am scos titlul, butoanele, coloanele tabelelor și rapoartele pe care le tipărește;
  apelurile `DO FORM` / `REPORT FORM` / `LABEL FORM` au fost căutate în toate sursele, ca să se știe cine deschide ce.
- **Programul nou:** rutele din `web/src/App.tsx`, meniul din `web/src/components/Cadru.tsx`, ecranele din
  `web/src/pagini/**`, adresele din `src/Salarii.Api/Endpointuri*.cs`, serviciile din `src/Salarii.Servicii/**`,
  listele lunare din `src/Salarii.Servicii/ServiciuDocumente.Liste.cs` și `Documente/ListeLunare.cs`.
- **Stări:** `există` (am găsit ecranul / adresa în cod; fișierul e dat) · `parțial` (spun ce lipsește) ·
  `lipsește` · `scos intenționat` (numai unde există un motiv scris; dau fișierul și rândul).
  „Lipsește (fără obiect)” = lipsește, dar funcția veche ține de o lege sau de o tehnică ce nu mai există; nu am găsit
  însă o hotărâre scrisă, deci nu am trecut-o la „scos intenționat”.
- **Gravitate** (pentru un birou de salarizare al unui spital public care rulează în paralel cele două programe):
  **critică** = fără ea luna nu se poate lucra / plăti / declara; **importantă** = luna se poate lucra, dar un
  document cerut lunar sau o operație frecventă trebuie făcută de mână sau în programul vechi; **minoră** = rar,
  comoditate sau funcție istorică.
- **Cât de adânc am verificat:** „există” înseamnă că ecranul și adresa din API sunt în cod; **nu** am verificat că
  sumele sunt corecte (asta e treaba altui capitol al auditului). Unde am citit doar pe sărite, scrie „(pe sărite)”.

## Rezumat în cifre

| | există | parțial | lipsește | lipsește (fără obiect) | scos intenționat | total |
| --- | --- | --- | --- | --- | --- | --- |
| Opțiuni de meniu | 42 | 29 | 48 | 15 | 3 | 137 |
| Ferestre (`legacy/forms`) | 72 | 47 | 79 | 27 | 5 | 302 (din care 14 vechi / de test și 58 nefolosite în programul vechi) |
| Rapoarte (`legacy/reports`) | 21 | 16 | 46 | 13 | 1 | 164 (din care 2 vechi și 65 netipărite / nefolosite în programul vechi) |

La ferestre și rapoarte numărul mare de „lipsește” vine din ferestrele ajutătoare și din formatele multiple ale aceluiași document; măsura corectă a lipsurilor e tabelul meniului.

---

## 1. Meniul vechi, opțiune cu opțiune

Ordinea este cea din `legacy/menus/main.mnx.txt`. „Fereastra” = ce deschide comanda din meniu
(`legacy/forms/<nume>.scx.txt`).

### 1.1 Configurare

| # | Opțiunea veche | Fereastra | Ce făcea (văzut în cod) | În programul nou | Stare | Gravitate și motiv |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | Utilizatori | `utilizatori` (+`utilizatori_edit`) | Listă utilizatori: nume, grupă; adăugare, modificare, ștergere | `/utilizatori` – `web/src/pagini/Utilizatori.tsx`, `src/Salarii.Api/EndpointuriUtilizatori.cs`, `Salarii.Catalog/ServiciuConturiSpital.cs` (cont nou cu parolă provizorie, blocare; nu se șterge) | există | – |
| 2 | Grupe utilizatori | `utilizatori_grupe` (+`_edit`) | Grupe definite de spital, cu bifa „Administratori” | 4 roluri fixe: administrator spital, salarizare, contabilitate, consultare (`web/src/lib/sesiune.ts`) | parțial – nu se pot defini grupe proprii | minoră – cele 4 roluri acoperă un birou obișnuit |
| 3 | Drepturi utilizatori | `utilizatori_drepturi` | Pentru fiecare grupă, lista opțiunilor de meniu la care are voie | Nu există drepturi pe ecrane; doar rolurile fixe | lipsește | minoră – recunoscut în `docs/21-test-complet.md` (pct. 6) |
| 4 | Schimbare parolă | `utilizatori_schimbare_parola` | Parola veche / nouă | `/parola` – `web/src/pagini/ParolaMea.tsx`, `POST /api/autentificare/parola` | există | – |
| 5 | Inițializare program | `perlucr` | Trecerea la luna următoare: copiază luna în dosarul „Istoric”, curăță tabelele lunii, crește vechimea, scrie `InchLun` | `/inchidere` – `web/src/pagini/Inchidere.tsx`, `Salarii.Servicii/ServiciuInchidere.cs` (nu închide cu probleme; vechimea în `Salarii.Calcul/VechimeLunara.cs`) | există | – |
| 6 | Structura societăți | `struct` (+`struct_edit`) | Arbore secții / subsecții; pe fiecare: denumire, normă, **sporul secției**, **număr de posturi**, **zile CO suplimentar**, **sursa de finanțare**, poziția în statul de funcții | `/nomenclatoare?lista=locuri-munca` – `web/src/pagini/nomenclatoare/Liste.tsx`; `LocMuncaDate` are doar **denumire și ordine** (`Salarii.Servicii/ServiciuNomenclatoare.cs` r. 18–19) | parțial – lipsesc ierarhia, numărul de posturi, sporul secției, CO suplimentar, sursa secției | importantă – fără posturi nu se poate face statul de funcții; sursa de finanțare a secției se scrie de mână la fiecare angajat |
| 7 | Grupe secții | `grupe_sectii` (+`_config`, `_edit`) | Grupe de secții, folosite ca filtru în rapoarte (ex. `rap_fondhandicap`) | – | lipsește | minoră – doar filtru de rapoarte |
| 8 | Grupe funcții | `grupe_functii` (+`_config`, `_edit`) | Grupe de funcții (pentru „Centralizator salarii nete / grupe de funcții”) | – | lipsește | minoră |
| 9 | Zile libere | `calendar_all` | Calendarul lunii: zile lucrătoare / libere | `/zile-libere` – `web/src/pagini/ZileLibere.tsx`, `Salarii.Servicii/ServiciuCalendar.cs`, `/api/spital/calendar` | există | – |
| 10 | Setări | `setari` | Tabel cu peste 120 de setări numerotate (până la nr. 141; valoare text / număr) | `/setari` – `web/src/pagini/Setari.tsx`; 63 de setări cu nume, pe grupe (`Salarii.Domeniu/SetariSpital.cs`) | există (pe sărite: nu am verificat fiecare setare veche că are pereche) | – |
| 11 | Curățare state plată | `curatarestateplata` | Golește tabelul tehnic `State_Plata` | – (rezultatele calculului se păstrează în bază; nu e nimic de curățat) | lipsește (fără obiect) | – |
| 12 | Ieșire | `DO Iesire` | Închide programul | „Ieșire din cont” – `web/src/components/Cadru.tsx` | există | – |

### 1.2 Nomenclatoare

| # | Opțiunea veche | Fereastra | Ce făcea | În programul nou | Stare | Gravitate și motiv |
| --- | --- | --- | --- | --- | --- | --- |
| 13 | Concedii medicale | `confcm` | Tipurile de concediu medical: cod indemnizație, BASS / FAAMBP / FNUASS, tranșe de zile, procent, „suportat de”; grila de vechime CM. **Se puteau modifica** | `/nomenclatoare?lista=tipuri-concediu-medical` arată **doar denumirea**; procentele se văd (doar citire) la `/setari` → Parametri legali (`web/src/pagini/setari/ParametriLegali.tsx` r. 144–160). Nu există adresă de modificare (`EndpointuriNomenclatoare.cs` are scriere doar pentru 7 liste) | parțial – nu se poate schimba nimic din ecran (nici de spital, nici de super-admin); o schimbare = șablon nou / intervenție în bază | importantă – întrebările 8 și 37 pentru specialist (cod 02: 80% sau 100%) arată că valorile sunt încă în discuție; regula „lege nouă = date noi, nu cod nou” nu e îndeplinită aici |
| 14 | Concedii | `grconcedii` (+`_edit`) | Tipuri de concediu: scade vechimea, scade CO, zile, plătit, tip raport M500 / L153; editabil | `/nomenclatoare?lista=tipuri-concediu` – doar denumirea, doar citire | parțial – nu se poate adăuga / modifica un tip de concediu | minoră – tipurile vin din șablon sau din import; se schimbă rar |
| 15 | Deduceri | `deduceri` | Nomenclator deduceri (procent din sumă) | `/setari` → Parametri legali, grupa „Deducerea personală” (`Salarii.Domeniu/Parametri.cs`, `DefinitiiParametri`) | există (altfel: parametri cu perioadă) | – |
| 16 | Sporuri | `sporuri` (+`sporuri_edit`) | Catalog sporuri: mod de calcul, procent, valoare, tip, abreviere, tip venit L153 / M500, clase suplimentare, procent declarat | `/nomenclatoare?lista=sporuri` – `nomenclatoare/Liste.tsx`, `SporDate` (denumire, fel, mod de calcul, procent, valoare, se plătește în concediu, intră în salariul de bază, temei legal) | există (fără câmpurile L153 / M500 / clase) | – |
| 17 | Grila spor vechime | `grsporvec` (+`_edit`) | Tranșe de vechime: de la / până la, procent, gradație, grad, clase | Tabelul `GrilaVechime` există și e folosit (`ServiciuPersonal.cs` r. 583, lista „vechime”), dar **nu are ecran și nici adresă în API** | parțial – se aplică, nu se vede și nu se poate corecta | minoră – tranșele (3/5/10/15/20 ani) sunt în lege și nu s-au schimbat; recunoscut în `docs/21` (pct. 4) |
| 18 | Rețineri | `grretin` (+`_edit`) | Tipuri de rețineri: mod de calcul, procent, plată, avans, avans CO | `/nomenclatoare?lista=tipuri-retinere` – `TipRetinereDate` | există | – |
| 19 | Prime | `grprime` (+`_edit`) | Tipuri de prime: denumire, brut / net | `/nomenclatoare?lista=tipuri-prima` | există | – |
| 20 | Grila impozitare | `grimp` (+`_edit`) | Tranșe de impozit (de la, până la, sumă fixă, procent) | `/setari` → Parametri legali (grila de impozit, `ServiciuSetari.cs` r. 202); valorile noi le pune super-adminul (`/administrare/parametri`) | există | – |
| 21 | Configurare structură unitate (secții) | `structconfig` (+`_edit`) | Pe fiecare secție: structura aprobată și specialitatea pentru L153 și M500 | – | lipsește | ține de L153 / M500 (vezi #111, #113) |
| 22 | Lista sporuri de condiții SARS-CoV-2 | `sporuriconfig_spcovid` | Bifează care sporuri sunt „spor COVID” | Fără ecran; felurile vechi rămân ca „DinProgramulVechi” (`Salarii.Servicii/Vocabular.cs` r. 15–16), setările `TipSporCovidZile/Garzi` | lipsește (fără obiect) | minoră – sporul COVID nu se mai acordă |
| 23 | Lista sporuri anulate de sporul SARS-CoV-2 | `sporuriconfig_spanulez` | Bifează sporurile anulate de sporul COVID | Fără ecran (`Spor.AnulatDeSporCovid` vine doar din import) | lipsește (fără obiect) | minoră |
| 24 | Parametri lunari | `parametriluna` (+`_edit`) | Salariu minim, mediu, procente CAS / CASS / șomaj / CAM etc., pe lună | `/setari` → Parametri legali (`web/src/pagini/setari/ParametriLegali.tsx`, `/api/spital/parametri-legali`); central: `/administrare/parametri` | există | – |
| 25 | Regim de lucru | `regluc` | Regimuri: denumire, ore, zi întreagă; editabil | `/nomenclatoare?lista=regimuri-lucru` – doar denumirea, doar citire | parțial – nu se poate adăuga un regim de lucru | minoră – dar un spital cu un program neprevăzut în șablon (ex. 6 ore la radiologie) nu îl poate adăuga singur |
| 26 | Funcții | `functii` (+`functii_edit`, `functii_angajati`, `cor_caut`, `functii_seekfunctiel153`) | Funcții cu: cod COR, salariu minim / maxim, conducere, UMF, salariile pe gradații, funcția L153 / M500, tip personal OG 42/2023, linia de gardă implicită; butonul „Angajați” (cine are funcția) | `/nomenclatoare?lista=functii` – `FunctieDate`: denumire, conducere, studii superioare, categoria OUG 63, UMF, salariile pe 6 gradații | parțial – lipsesc codul COR, salariul minim / maxim, legăturile L153 / M500, lista angajaților funcției | minoră – codul COR nu intră în D112; lista angajaților se obține din statul de plată |
| 27 | Studii | `studii` | Nomenclator studii (denumire, tip) | Doar bifa „studii superioare” la funcție | lipsește | minoră |
| 28 | Profesii | `profesii` (+`_edit`) | Nomenclator profesii | – | lipsește | minoră – `docs/21` îl trece la „de confirmat că nu mai trebuie” |
| 29 | Specialități | `specialitati` (+`_edit`) | Catalog specialități, cu perechea L153 / M500 | „Specialitatea” e text liber la încadrare (`web/src/pagini/fisa/campuri.tsx`) | parțial – fără listă | minoră |
| 30 | Motive suspendare | `motive_s` | Titlul ferestrei: „Motive suspendare **dosare**” – ține de modulul de dosare ale însoțitorilor (primării), nu de contractele de muncă | – | lipsește (fără obiect) | – |
| 31 | Date societate | `date_soc` | Nume, cod fiscal, sediu, registrul comerțului, 4 semnături, date L153 | `/setari` (grupele „Datele spitalului pentru declarații”, „Semnăturile de pe statul de plată”) + fișa spitalului la super-admin (`web/src/pagini/administrare/Spital.tsx`) | există | – (două adrese pentru același lucru: observat și în `docs/21`) |
| 32 | Gărzi | `grgarzi` (+`_edit`) | Tipuri de gărzi: **procent**, **formula de calcul**, tip, ore de bază; editabil | `/nomenclatoare?lista=tipuri-garda` – doar denumirea, doar citire | parțial – procentul și formula nu se văd și nu se pot schimba; nu se poate adăuga un tip de gardă | importantă – tipurile și procentele gărzilor diferă de la spital la spital și se schimbă prin lege; azi cer intervenție în bază |
| 33 | Ore gărzi | `grgarzi_ore` (+`_edit`) | Tabel ore pe zi → ore de gardă | Tabelul `OreLunareGarda` există, fără ecran | parțial | minoră |
| 34 | Surse de finanțare | `surse_finantare` (+`_edit`) | Lista surselor (de ales în fișă) | Text liber în contract (`Contract.SursaFinantare`); filtrele din recapitulație / notă se fac după textul scris | parțial – fără listă de ales | importantă – două scrieri diferite ale aceleiași surse despart totalurile din recapitulație și din nota contabilă (recunoscut în `docs/21` pct. 2) |
| 35 | Sindicate | `sindicate` (+`_edit`) | Sindicate cu formula cotizației și plafon | `/nomenclatoare?lista=sindicate` (formula alcătuită din procent / bază, `web/src/lib/formulaSindicat.ts`) | există | – |
| 36 | Raport S1 (configurare) | `rap_s1_config` (+`_edit`) | Rândurile raportului lunar S1 | – | lipsește | vezi #129 |
| 37 | Raport trimestrial S1 (configurare) | `rap_s1_trim_config` | Rândurile raportului trimestrial | – | lipsește | vezi #130 |
| 38 | Articole bugetare | `articole_bugetare` (+`_edit`, `_edit_formula`) | Articole bugetare cu **formulă** din sumele fișei (ex. 10.01.01 = salarii de bază) | Articolul e un câmp al rândului de notă contabilă (`Salarii.Domeniu/NotaContabila.cs`, `ArticolBugetar`); nu există nomenclator separat | parțial | vezi #133 |
| 39 | Configurare gestiuni – secții | `articole_bugetare_gestiuni` | Fiecare secție → o gestiune (pentru rapoartele pe gestiuni) | – | lipsește | minoră / importantă, după cum lucrează contabilitatea spitalului (de întrebat) |
| 40 | Bănci | `banci` (+`banci_edit`, `banci_cfg`, `banci_cfg_edit`) | Bănci, fișierul de export și coloanele listei Excel pentru fiecare bancă | `/nomenclatoare?lista=banci` – `BancaDate` (cod IBAN, format fișier, cont plătitor, convenție, coloanele listei) | există | – |
| 41 | Grade handicap | `handicap_grade` (+`_edit`) | Grade: inclus la fondul de handicap, scutit de impozit; editabil | `/nomenclatoare?lista=grade-handicap` – doar denumirea, doar citire | parțial – bifele nu se văd, nu se pot schimba | minoră – vin din lege |
| 42 | Ore concediu obligatoriu | `oreconcobligatoriu` (+`_edit`) | Ore de „concediu obligatoriu” pe regim de lucru (zilele libere fără plată din 2009–2010) | – | lipsește (fără obiect) | minoră – `docs/21`: „de confirmat” |
| 43 | Plafonare sporuri | `plafonaresporuri` (+`_edit`) | Liste de sporuri plafonate, cu perioadă | Tabelul `PlafonareSpor` se importă și se aplică în calcul; **fără ecran și fără adresă în API** | parțial – nu se vede, nu se poate adăuga / prelungi o plafonare | importantă – plafonările au perioadă (ex. sporul de doctorat, 500 lei până la 31.12.2026, întrebarea 5); dacă legea prelungește sau schimbă un plafon, nu are cine să-l pună din ecran |
| 44 | Configurare reducere drepturi salariale | `adm_reduceredrepturisalariale` | Procentul de reducere după Legea 118/2010 | – | lipsește (fără obiect) | minoră – lege ieșită din aplicare; `docs/21`: „de confirmat” |
| 45 | Contabilitate → Definire note contabile | `notecontabile_definire` (+`_edit`, `_edit_getformula`) | Rândurile notei: cont debit, cont credit, articol, explicație, formulă, ordine; listare | `/nota-contabila` (rândurile) – `web/src/pagini/NotaContabila.tsx`, `Salarii.Servicii/ServiciuNotaContabila.cs`, `/api/spital/nota-contabila/randuri` | există | – |
| 46 | Contabilitate → Configurare surse finanțare & programe secții | `notecontabile_sectii` (+`_edit`) | Pe fiecare secție: **bugetul (sursa)** și **programul** (ex. program național de sănătate), folosite la nota contabilă | Nota se poate filtra după locul de muncă și sursa din contract (`?loc=&sursa=`); **„programul” nu există** | parțial – lipsește programul pe secție | importantă pentru contabilitate, dacă spitalul ține cheltuielile de personal pe programe (de întrebat) |
| 47 | Contabilitate → Nota contabilă lunară | `notecontabile_valori` | Generează nota lunii pe secții, cu buget și program; ștergere, afișare | `/nota-contabila` – `Salarii.Servicii/Contabilitate/NotaContabila.cs`, `/api/spital/luna/nota-contabila` | există | – |
| 48 | Contabilitate → Listare notă contabilă lunară | `notecontabile_valori_listare` | Listare / Excel cu filtre: secție, articol, sursă, program, format, „doar cheltuieli” | PDF și Excel (`/api/spital/luna/nota-contabila/pdf`, `/excel`), filtre: loc de muncă, sursă | există (fără filtrele pe articol și program) | – |
| 49 | Contabilitate → Recapitulație salarii – contabilitate | `notecontabile_recapitulatie` | Tabel: descriere, valoare angajat, valoare angajator, total; Excel | `/recapitulatie` – `web/src/pagini/Recapitulatie.tsx`, `Salarii.Servicii/Documente/Recapitulatie.cs` (PDF, Excel) | există (pe sărite: nu am comparat rând cu rând) | – |

### 1.3 Personal

| # | Opțiunea veche | Fereastra | Ce făcea | În programul nou | Stare | Gravitate și motiv |
| --- | --- | --- | --- | --- | --- | --- |
| 50 | Fișe personal | `fispers` (11 pagini, ~12.500 de rânduri) | Tot: datele angajatului, încadrarea, sporurile, concediile, pontajul, gărzile, reținerile, calculul unuia sau al tuturor, plus listele „Operații” și „Listări” | `/angajati`, `/angajati/nou`, `/angajati/:marca` (`FisaAngajat.tsx`, `pagini/fisa/*`), `/luna` (`pagini/luna/*`), `/calcul` | parțial – vezi tabelul 1.6 (ce lipsește din fișă) | importantă – cele mai grele lipsuri: bursa de rezidențiat nu se poate pune unui angajat nou, operațiile în masă, studiile |
| 51 | Generare state plată | `generare_state_plata` | Copiază rezultatele lunii în `State_Plata` (pentru rapoarte) | Calculul lunii păstrează rezultatele (`Salarii.Servicii/ServiciuCalcul.cs`, `POST /api/spital/luna/calcul`) | există | – |
| 52 | Generare număr zile calendaristice lucrate – fond handicap | `generare_numarzilecalendaristicelucrate_fondhandicap` | Socotește zilele pentru vărsământul la fondul de handicap | Automat la calcul (`Salarii.Calcul/FondHandicap.cs`) | există | – |
| 53 | Import conturi IBAN | `imp_banca` | Citește fișierul primit de la bancă (nume, CNP, IBAN) și scrie conturile în fișe | – (IBAN-ul se scrie de mână în fișă; la pornire vine din import) | lipsește | minoră – folosit rar; recunoscut în `docs/21` pct. 3 |
| 54 | Prime angajați | `prime` | Primă **pentru mai mulți angajați odată**: procent din venitul brut I pe o perioadă, rotunjire, bifare angajați, calcul, salvare | Doar primă cu primă, pe angajat (`web/src/pagini/luna/Prime.tsx`) | lipsește (operația în masă) | importantă dacă spitalul dă prime / stimulente tuturor (sute de introduceri de mână); altfel minoră – de întrebat |
| 55 | Generare salarii încadrare conform sumelor funcției | `generare_salarii_angajati_cffunctie` | Compară salariul fiecăruia cu al funcției la gradația lui și îl pune celor aleși | `/angajati/incadrare` – `web/src/pagini/Incadrare.tsx`, `Salarii.Servicii/ServiciuIncadrare.cs` | există | – |
| 56 | Inițializare al 13-lea salariu | `sal13` | Calculează al 13-lea salariu pe an | – | lipsește (fără obiect) | minoră – nu se mai acordă în sectorul public; `docs/21`: „de confirmat” |
| 57 | Export listă carduri | `expcard` | Fișier text: nume, CNP, număr card, sumă | `/plata-card` – lista Excel pe bancă (`Salarii.Servicii/ServiciuPlataCard.cs`) | există | – |
| 58 | Indexare salarii tarifare | `indexari` | Procent, rotunjire, dată, alegerea angajaților | `/angajati/indexare` – `web/src/pagini/Indexare.tsx`, `ServiciuIndexare.cs` | există | – |
| 59 | Ajutor deces | `ajutordeces` (+`_edit`, `ajdeces_r`) | Evidența ajutoarelor de deces (angajat, dată, valoare, persoana decedată, certificat) și lista lor | Fără ecran; rândurile vechi se importă (`ImportEntitati.cs` r. 485) | scos intenționat – `docs/10-intrebari-pentru-specialist.md` r. 159–163 (întrebarea 43) și `CLAUDE.md` („din 2018 îl plătește casa de pensii”) | motivul e convingător pentru ajutorul legal; rămâne deschis dacă spitalul plătește vreun ajutor din contractul colectiv (întrebarea nu are încă răspuns) |
| 60 | Sume compensatorii (feb. 2018) → Generare simulare | `sumecompensatorii_export` | Operație făcută o singură dată în 2018 | – (suma rămâne un câmp: `ValoriLunaContract.SumCmp1802`) | lipsește (fără obiect) | minoră |
| 61 | Sume compensatorii → Generare din simulare | `sumecompensatorii_import` | idem | – | lipsește (fără obiect) | minoră |
| 62 | Planificare CO → Raport planificare concedii de odihnă | `planificareconcedii_raport` | Zilele de CO cuvenite fiecăruia (după vechime, handicap, secție, sporuri), efectuate și rămase la o dată; listare, Excel | – (nu există sold de zile de concediu) | lipsește | importantă – soldul de CO se cere la fiecare plecare (compensare) și la planificarea anuală; așteaptă întrebarea 42 |
| 63 | Planificare CO – zile după vechime | `planificareconcedii_zilecovechimemunca` (+`_edit`) | Tabel vechime → zile de CO | – | lipsește | merge cu #62 |
| 64 | Planificare CO – zile suplimentare după gradul de handicap | `planificareconcedii_zilecogradehandicap` (+`_edit`) | idem | – | lipsește | merge cu #62 |
| 65 | Planificare CO – zile suplimentare după locul de muncă | `planificareconcedii_zilecosectii` (+`_edit`) | idem | – | lipsește | merge cu #62 |
| 66 | Planificare CO – zile suplimentare după sporuri | `planificareconcedii_zilecosporuri` (+`_edit`) | idem | – | lipsește | merge cu #62 |
| 67 | Vizualizare rețineri | `retineri` | Pe un fel de reținere și o lună: nume, valoare, comision 1, comision 2, total; Excel; buton „Pensii alimentare” (listă separată cu destinatarii) | `/liste?lista=retineri` (centralizatorul reținerilor, cu angajații fiecărui fel; PDF, Excel) | parțial – fără comisioane pe coloane, fără lista pensiilor alimentare cu destinatarul | importantă – listele pentru creditori (popriri, pensii alimentare, CAR) se trimit lunar; așteaptă întrebarea 41 |
| 68 | Vizualizare sporuri | `sporuri_vizualizare` | Pe un spor: angajații și valoarea; Excel | `/liste?lista=sporuri` | există | – |
| 69 | Bonuri de masă | `bonuri_masa` (+`_edit`, `_export`, `_import`, `_import_selectsheet`) | Tichete: zile lucrate, drept, număr; modificare de mână; export / import Excel; liste | Calculul știe de tichete, dar numărul scris de mână nu are ecran (`ValoriLunaContract.NrBonuriManual` vine doar din import) | lipsește | minoră la spital – specialistul: „tichete de masă nu se dau” (întrebarea 19); contează pentru alt fel de unitate |
| 70 | Normă hrană | `rap_normahranaangajati` | Lista pe angajați: zile lucrătoare, lucrate, drept, valoarea indemnizației de hrană; Excel | Indemnizația apare în stat și pe fluturaș; se poate scrie de mână la „Alte sume”; **nu există listă** | parțial | minoră |
| 71 | Concedii | `fp_co_all` | Toate concediile pe un an, cu filtru pe angajat / tip; ștergere; listare | `/liste?lista=concedii` (pe lună) și fila „Concedii” din `/luna` | parțial – fără vederea pe an | minoră |
| 72 | Salarii decembrie 2009 | `sal2009` (+`fp_sal2009`, `fp_sal2009_sumeinitiale`) | Salariile de referință din 2009 (reîncadrări) | – | lipsește (fără obiect) | minoră – `docs/21`: „de confirmat” |

### 1.4 Tipărire

| # | Opțiunea veche | Fereastra | Ce făcea | În programul nou | Stare | Gravitate și motiv |
| --- | --- | --- | --- | --- | --- | --- |
| 73 | State plată | `rap_state` | Statul pe secțiile alese („File” / „Toate”), 4 formate după setarea 62, **stat separat pentru plata în numerar**, export Excel | `/stat-de-plata` – `web/src/pagini/StatPlata.tsx`; PDF și Excel (`/api/spital/luna/stat-de-plata/pdf`, `/excel`) **numai pentru tot spitalul** (adresa primește doar luna); pe ecran se poate filtra un loc de muncă | parțial – nu se tipărește doar o secție; fără stat de numerar | minoră – PDF-ul e grupat pe locuri de muncă, cu totaluri |
| 74 | State plată istoric | `rap_state_multilunar` | Statul pe o perioadă de mai multe luni | `/stat-de-plata?luna=…` – orice lună calculată în programul nou, câte una | parțial – nu pe perioadă; lunile dinaintea trecerii nu au stat | minoră |
| 75 | Fluturași angajați | `rap_fluturasi` | Fluturași pe secțiile alese, doar activi, ordinea aleasă | `/api/spital/luna/fluturasi` (toți sau `?marca=`), `Salarii.Servicii/Documente/Fluturas.cs`; în fișă: `pagini/fisa/Fluturasi.tsx` | parțial – fără alegerea secțiilor și a ordinii | minoră |
| 76 | Recapitulație salarii | `rap_recapitulatie` | Două documente, după „tipul listării”: (1) recapitulația pe secții / sursă, cu Excel; (2) **„Situație recapitulativă privind plata salariilor” – Anexa nr. 3, pentru trezorerie** (raportul `Recapitulatie_Trezorerie`, rândurile în tabelul `Recapitulatie_Trezorerie`; `rap_recapitulatie.scx.txt` r. 1746, 2817, 2911) | `/recapitulatie` (`?luna=&loc=&sursa=`; PDF, Excel) – `Salarii.Servicii/Documente/Recapitulatie.cs`. Situația pentru trezorerie nu există (nicio urmă în `src/`, `web/src/` sau `docs/`) | parțial – lipsește situația recapitulativă pentru trezorerie | **importantă** – documentul se depune la trezorerie odată cu plata salariilor; se poate completa de mână din recapitulație, dar în fiecare lună. Nu apare în niciun document al proiectului |
| 77 | Recapitulație rețineri | `rap_rec_retineri` | Rețineri pe feluri (explicație, sumă), pe secții, defalcat pe surse | `/liste?lista=retineri&centralizat=true` (+ filtru loc / sursă) | există | – |
| 78 | Centralizator cheltuieli | `rap_cheltuieli` | Pe **structura de personal** (medici, asistente…): nr. persoane, salarii de bază, merit, conducere, sporuri, ore, gărzi, prime, CO, CM, total | – (programul nou nu are „structura de personal”) | lipsește | importantă – situație cerută de conducere / DSP; așteaptă întrebarea 42 |
| 79 | Centralizator salarii | `rap_centralizator_salarii` (din 2018) / `rap_centralizator_salarii_2017` | Toate coloanele statului pe secții sau pe angajați, defalcat pe gestiuni / surse, Excel | Cel mai apropiat: Excelul statului de plată și recapitulația | lipsește | importantă – așteaptă întrebarea 42 |
| 80 | Lista burse de rezidențiat | `rap_burserezidentiat` | Rezidenții cu bursă: cod rezident, specialitate, an de studiu, salariu brut, regularizări, suma; Excel (pentru Ministerul Sănătății) | – | lipsește | importantă pentru spitalele cu rezidenți (decontarea burselor); recunoscut în `docs/21` pct. 5 |
| 81 | Centralizator institut | `rap_centralizator_salarii_conta` | Sumele de plată pe secții | – | lipsește | minoră |
| 82 | Borderou mandate poștă | `rap_borderoumandateposta` | Borderoul reținerilor trimise prin mandat poștal (pe reținere / angajat, perioadă) | – (bifa „mandat poștal” se importă – `ImportEntitati.cs` r. 480 – dar nu se folosește și nu se poate pune din ecran) | lipsește | importantă dacă spitalul trimite popriri / pensii alimentare prin poștă; așteaptă întrebarea 41 |
| 83 | Detaliere sume angajați pe articole bugetare | `rap_retineridetaliatepearticolebugetare` | Pe o secție: denumire, procent, valoare pe articole | – | lipsește | importantă pentru contabilitate (vezi #133) |
| 84 | Lista angajaților cu CAS / CASS de unitate la salariul minim | `rap_listaangajati_sumecascassunitatecalculatesalminim` | Cine are baza de CAS / CASS ridicată la salariul minim și cât plătește unitatea | Calculul și D112 le tratează; **lista nu există** | lipsește | minoră – listă de control |
| 85 | Influențe financiare | `rap_influentefinanciare` | Raportul influențelor financiare ale majorărilor (pe luni, cu „persoana similară”) | – | lipsește | minoră – raportare ocazională |
| 86 | Lista indemnizații cf. OG 42/2023 | `rap_sumeangajatiog63_2023` | Indemnizațiile din OUG 63/2023 (gărzi, asistenți, zile libere) pe tip de persoană, sursă, cu totaluri; Excel | Calculul le face (motorul are sumele OUG 63/2023: `Salarii.Calcul/CalculSalariu.GarziSiBrut.cs`); **lista pentru decontare nu există** | lipsește | importantă – sumele se cer lunar la decontare; recunoscut în `docs/21` pct. 5 |
| 87 | Stat funcții – Macheta 1 | `rap_statfunctii_m1` | Funcția, specialitatea, studii, cuantum post, grad / gradație, salariu de bază, nume | – | lipsește | importantă – statul de funcții se cere la fiecare modificare de structură; așteaptă întrebarea 42 |
| 88 | Stat funcții – Macheta 2 | `rap_statfunctii_m2` | Pe funcții: nr. angajați, posturi, fond de salarii pe componente | – | lipsește | idem |
| 89 | Stat funcții – Macheta 3 | `rap_statfunctii_m3` | Pe angajați și secții, fond de salarii pe componente | – | lipsește | idem |
| 90 | Cercetare statistică S2 – Cap. 1 | `rap_cercetarestatistica_s2_cap1` (+`_intervale`, `_intervale_edit`) | Salariați pe grupe de salarii | – | lipsește | minoră – anuală |
| 91 | Cercetare statistică S2 – Cap. 2 (v1) | `rap_cercetarestatistica_s2_cap2` | Pe ocupații | – | lipsește | minoră |
| 92 | Cercetare statistică S2 – Cap. 2 (v2) | `rap_cercetarestatistica_s2_cap2_v2` | Pe ocupații și sex: sume brute, timp lucrat | – | lipsește | minoră |
| 93 | Lista persoane cu handicap | `rap_handicap_lista` | Pe grad / secție | `/liste?lista=handicap` | există | – |
| 94 | Lista număr angajați / secții | `rap_angajati_sectii` | Secție, număr angajați; Excel | `/liste?lista=personal` (și centralizat) | există | – |
| 95 | Personal angajat / plecat în perioadă | `rap_personalangajatplecatperioada` | Pe o **perioadă oarecare**: marcă, nume, CNP, funcție, secție, grad, date | `/liste?lista=angajati-plecati` – doar pe o lună, fără CNP | parțial | minoră – recunoscut în `docs/16` și `docs/21` |
| 96 | Lista categorii personal pe grupe de vârstă | `rap_personal_grupevarsta` | Categorii de personal × grupe de vârstă; Excel | – | lipsește | minoră |
| 97 | Pontaj | `pontaj` | Formularul de pontaj al secției (de completat) | `/liste?lista=prezenta` – `Salarii.Servicii/Documente/FoaiePrezenta.cs` | există | – |
| 98 | Centralizator rețineri | `centralizatorretineri` | Centralizat / detaliat | `/liste?lista=retineri` | există | – |
| 99 | Centralizator sporuri | `centralizatorsporuri` | Centralizat / detaliat | `/liste?lista=sporuri` | există | – |
| 100 | Rețineri CCM / sindicat | `retineri_sindicat_paul` | Lista cotizațiilor pe secție, grupat pe gestiuni; Excel | `/liste?lista=retineri` (cotizația pe fiecare sindicat, cu angajații) | există (fără gruparea pe gestiuni) | – |
| 101 | Concedii medicale → Concedii medicale | `rap_cm` | Desfășurătorul certificatelor pe secții, pe feluri | `/liste?lista=concedii-medicale` | există | – |
| 102 | Concedii medicale → Concedii medicale – sume | `rap_cm_sume` | Sumele pe o perioadă | Aceeași listă, pe lună | parțial – fără perioadă de mai multe luni | minoră |
| 103 | Concedii | `rap_co` | Situația concediilor pe perioadă / tip | `/liste?lista=concedii` (pe lună) | există | – |
| 104 | Stat avansuri & CO | `statavans` | **Statul de avans** al lunii (nume, sumă, semnătură) și statul de avans pentru concediul de odihnă | – (avansul există doar ca fel de reținere: `TipRetinere.EsteAvans`, setarea `TipRetinereAvans`) | lipsește | **critică dacă spitalul plătește avans** (nu există document de plată a avansului, nici fișier de bancă pentru el); minoră dacă plătește o dată pe lună – de aflat înainte de rularea în paralel |
| 105 | Angajați care au schimbat sporul de vechime | `rap_sp_vechime` | Pe perioadă | `/liste?lista=vechime` (pe lună) | există | – |
| 106 | Gărzi angajați | `rap_garziangajati` | Gărzile pe zile, perioadă, secție; Excel | `/liste?lista=garzi` (pe lună: număr, ore, sumă pe angajat) | există (fără detaliul pe zile) | – |
| 107 | Fluturași avans | `fluturasiavans` | Fluturașii de avans | – | lipsește | merge cu #104 |

### 1.5 Export salarii, Istoric, Raportări

| # | Opțiunea veche | Fereastra | Ce făcea | În programul nou | Stare | Gravitate și motiv |
| --- | --- | --- | --- | --- | --- | --- |
| 108 | Transparența veniturilor salariale | `exp_transparentaveniturisalariale` | Excel cu câte un rând pe angajat | `/liste?lista=transparenta` – `Salarii.Servicii/ServiciuDocumente.Transparenta.cs` (pe funcții, fără nume) | există | – |
| 109 | Export D112 | `expd112` | Generare, export XML, validare, rectificativă | `/declaratii/d112` – `web/src/pagini/D112.tsx`, `Salarii.Servicii/ServiciuD112.cs`, `Salarii.Calcul/D112/*` | există | – |
| 110 | Export D100 | `expd100` | Generare, export XML | `/declaratii/d100` – `web/src/pagini/D100.tsx`, `ServiciuD100.cs` (obligația 810, fondul de handicap) | există | – |
| 111 | Export L153 | `expl153` | Raportarea salarizării din sectorul public (XML) | – | lipsește | importantă – dacă raportarea se mai cere (necunoscut; `docs/06-declaratii.md`: „de verificat”); așteaptă întrebarea 42 |
| 112 | Export D205 | `expd205` | Declarația informativă anuală (XML) | – | scos intenționat – `docs/06-declaratii.md` r. 26–29 | motivul (salariile se declară nominal în D112) e convingător; anul exact din document (2016) nu l-am putut verifica din cod |
| 113 | Export M500 | `expm500` | Raportarea personalului plătit din fonduri publice (XML) | – | lipsește | importantă – **devine critică dacă M500 se depune încă lunar**; nimeni nu a verificat (`docs/06`: „de verificat dacă și în ce format se mai cer”) |
| 114 | Salarii nete – MS | `rap_salariinetems` | Pentru Ministerul Sănătății: funcție, grad, venit net, rețineri, CAR, salariu net, hrană; Excel | – | lipsește | minoră / importantă (de întrebat); recunoscut în `docs/21` pct. 5 |
| 115 | Export salarii bancă | `expbanca` | Pe bancă, **pe sursă de finanțare** și cu filtru de secții: Excel, Excel BCR, fișier DBF | `/plata-card` – `web/src/pagini/PlataCard.tsx`, `ServiciuPlataCard.cs` (Excel pe bancă, fișierul BCR) | parțial – fără împărțirea pe surse de finanțare și fără filtrul pe secții | importantă – spitalele plătesc din conturi diferite pe surse; recunoscut în `docs/21` pct. 1 |
| 116 | Export date în fișe fiscale | `expffis` (+`expffis_e`, `expffis_p`) | Fișele fiscale anuale | – | lipsește (fără obiect) | – fișele fiscale nu mai există; `docs/21`: „de confirmat” |
| 117 | Export date în CAS | `expcas` | Declarația lunară către casa de pensii (A11, A12) | – | lipsește (fără obiect) | – înlocuită de D112 |
| 118 | Export date șomaj | `expsomaj` | Declarația lunară de șomaj | – | lipsește (fără obiect) | – înlocuită de D112 |
| 119 | Export date FNUASS | `exp_fnuass` | Anexele 3a, A2, 3B către casele de sănătate | – | scos intenționat – `docs/06-declaratii.md` r. 30–33 | convingător pentru declarație; **cererea de recuperare a indemnizațiilor din FNUASS** (centralizatorul certificatelor) rămâne de făcut de mână – documentul o recunoaște („eventual, mai târziu, un raport”) |
| 120 | Lista prime | `lista_premii` | Lista premiilor, grupat pe secții | `/liste?lista=prime` | există | – |
| 121 | Prime angajați | `lista_prime` | Lista pe o primă | `/liste?lista=prime` | există | – |
| 122 | Lista al 13-lea salariu | `lista_sal13` | – | – | lipsește (fără obiect) | – |
| 123 | Lista indexări salarii tarifare | `rap_indexari` | Lista unei indexări (pe dată) | Doar previzualizarea dinaintea indexării (`/api/spital/indexare/previzualizare`) și jurnalul modificărilor | lipsește (ca listă tipărită) | minoră |
| 124 | Planificare concedii | `planificare_concedii` | Lista planificării pe secții | – | lipsește | merge cu #62 |
| 125 | Istoric → Centralizator salarii angajați – istoric | `rap_centralizatorsalarii_istoric` | Un angajat (după CNP) sau toți, de la o lună la alta, Excel | – | lipsește | importantă – vezi #127 |
| 126 | Istoric → Centralizator 6 luni | `centralizator` | Veniturile pe o perioadă (6 luni), pe angajat / secție; Excel | – | lipsește | importantă – vezi #127 |
| 127 | Istoric → Istoric salarii pentru bancă | `rap_istoricbanca` | Un angajat, o perioadă: pe luni venit brut, net, deduceri, impozit, de plată; Excel (**adeverința de venit**) | Fluturașii pe luni din fișa angajatului (`web/src/pagini/fisa/Fluturasi.tsx`), câte o lună, numai pentru lunile calculate în programul nou | parțial – fără tabelul pe mai multe luni; lunile dinaintea trecerii nu se văd deși istoricul se importă | importantă – adeverințele de venit (bancă, șomaj, pensie) se cer săptămânal; în paralel se pot face din programul vechi, după aceea nu |
| 128 | Istoric → Centralizator salarii nete angajați | `rap_salariinete` | Salarii nete pe grupe de funcții, perioadă | – | lipsește | minoră |
| 129 | Raportări S1 → Raport lunar S1 | `rap_s1` (+`rap_s1_angajati`, `_edit`) | Pe categorii de personal: posturi ocupate, în plată, fond de salarii, hrană | – | lipsește | importantă – raportare lunară (statistică / minister); așteaptă întrebarea 42 |
| 130 | Raportări S1 → Raport trimestrial S1 | `rap_s1_trim` (+`rap_s1_trim_angajati`, `_edit`) | Trimestrial, pe categorii | – | lipsește | importantă |
| 131 | Raportări S1 → Cercetare statistică S1 – lunar | `rap_cercetarestatistica_s1` | Rândurile formularului INS S1; liste de angajați; Excel | – | lipsește | importantă – formularul INS S1 e obligatoriu lunar pentru unitățile din eșantion |
| 132 | Raportări S1 → Raport lunar – Contabilitate tip S1 | `rap_contabilitate_s1` | Indicator, nr. posturi, fond de salarii, câștig mediu brut | – | lipsește | importantă |
| 133 | Articole bugetare → Raport articole bugetare | `articole_bugetare_sume` (+`articole_bugetare_raport`) | Fondul de salarii pe articole bugetare și gestiuni; Excel | Parțial prin nota contabilă (fiecare rând are articol bugetar) | parțial – nu există situația pe articole ca document | importantă pentru contabilitate (execuția bugetară); așteaptă întrebarea 42 |
| 134 | Articole bugetare → Raport articole bugetare / secții | `rap_articole_bugetare` | Pe o secție | Nota contabilă filtrată pe loc de muncă | parțial | idem |
| 135 | Ore concediu obligatoriu | `rap_oreconcobligatoriu` | Situația orelor de concediu obligatoriu | – | lipsește (fără obiect) | – |
| 136 | Lista număr zile calendaristice lucrate – fond handicap | `rap_fondhandicap` | Pe angajat: zile, normă, suspendări | `/liste?lista=fond-handicap` | există | – |
| 137 | Fișe evaluare | `rap_fise_evaluare` | Tipărește fișele de evaluare (conducere / execuție) pentru angajații aleși | – | lipsește | minoră – resurse umane, nu salarizare; `docs/21`: „de confirmat” |

### 1.6 Ce făcea „Fișa personală” veche și nu face programul nou (detaliu pentru #50)

Fișa veche avea 11 pagini și două liste cu butonul „Execută” („Operații”, „Listări”, definite în
`legacy/forms/fispers.scx.txt` r. 4861–4887). Mai jos, numai ce **nu** am găsit în programul nou.

| Ce era în fișa veche | Unde (pagina / butonul) | În programul nou | Gravitate |
| --- | --- | --- | --- |
| Tipul bursei de rezidențiat, codul de rezident, anul de studiu | pagina „Funcție, deduceri, vechime” | Câmpurile există în bază (`Contract.TipBursaId`, `CodRezident`, `AnStudiu`), dar se completează **numai la import** (`ImportEntitati.cs` r. 596); niciun ecran și niciun serviciu nu le scrie. „Alte sume” acceptă diferențe de bursă doar la cine are deja bursă (`ServiciuLuna.Sume.cs` r. 53) | **importantă** (critică pentru un spital cu rezidenți bursieri: unui rezident nou nu i se poate da bursa) – nu apare în niciun document |
| Operații pentru toți: „Asociere spor secție – toți salariații”, „Asociere surse de finanțare – toți angajații”, „Anulare tichete – toți”, „Anulare normă hrană – toți”, „CARD = 0 toți salariații” | lista „Operații”, butoane | Nu există (doar indexarea și verificarea încadrării) | importantă – recunoscut în `docs/21` pct. 3 |
| „Acordare prime de stabilitate”, „prime 2%”, „al 13-lea salariu”, „spor de prevenție 11%” și borderourile lor | „Operații” / „Listări” | Nu există | minoră – drepturi care nu se mai acordă |
| „Verificare rețineri colegii (medici, dentiști, biochimiști, OAMR)” | „Operații” | Nu există | minoră |
| „Afișare număr salariați și număr de ore” (+Excel, „neplătiți”) | „Listări” → `fp_nrsalariati` | Nu există ca atare (numărul de angajați apare la calcul și în listele de personal) | minoră |
| „Cerere de concediu” tipărită (cu înlocuitor, zile rămase) | „Listări” → `concediu` | Nu există | minoră |
| „Export baza de date salariați în Excel” | „Listări” | Excelul statului de plată; export complet doar la super-admin (`ExportSpital.cs`) | minoră |
| Contractul de muncă tipărit | `contract_munca` | Nu există | minoră – recunoscut în `docs/21` pct. 7 |
| Studiile angajatului (nivel, an absolvire, diplomă, școală) | pagina „Date profesionale” | Nu există | minoră |
| Structura de personal (categoria: medici, asistente …), profesia, poziția în statul de funcții | pagina „Funcție…” | Nu există | importantă numai prin rapoartele care depind de ele (#78, #87–89, #129–132) |
| Datele pentru M500 și L153 (tip raport, grad profesional, bază legală) | pagina „Declarații” | Nu există | merge cu #111, #113 |
| Influențe financiare pe angajat | pagina „Influențe financiare” | Nu există | minoră |
| Reținere: comision 2, „sumă trimisă prin mandat poștal”, destinație | `Retinere` | Există comision (unul), act, destinatar; fără mandat poștal | merge cu #82 |
| Numărul de tichete scris de mână / „fără calcul automat” | pagina „Pontaj, calcul” | Nu există ecran | minoră (vezi #69) |
| „Calcul rectificativ”, bifa „Rectificativ” | butoane | Înlocuit de rectificativa D112 pe date + corecții în luna de lucru (`docs/09-d112.md`, pasul 7) | – (schimbare de mod de lucru, de explicat utilizatorilor; întrebarea 48 fără răspuns) |
| „Ștergere” fișă | buton | Nu se șterge nimic (regulă de produs) | – |
| Bife: „Plătește CAS”, „Fără CASS”, „Cadru universitar”, „Efectuează ture / nr. ture”, „Vechime aferentă funcției” | pagina „Date personale” | Nu le-am găsit în fișa nouă (există „Scutiri”: fără impozit, fără tichete) (pe sărite) | de verificat cu specialistul dacă vreuna se folosea |


---

## 2. Toate ferestrele din `legacy/forms/` (302 fișiere)

Un rând pe fișier, în ordine alfabetică. „meniu → #N” = fereastra se deschide din meniu și e judecată la rândul N din secțiunea 1; „→ #N” = fereastră ajutătoare a opțiunii N. „Nefolosit în programul vechi” = nicio comandă `DO FORM` din meniu, din alte ferestre sau din programe nu o deschide (ori o deschide doar o fereastră la rândul ei nefolosită); nu se cere în programul nou.

| Fișier (`.scx.txt`) | Ce face | Stare | Unde în programul nou / cine o deschide |
| --- | --- | --- | --- |
| `adm_reduceredrepturisalariale` | Reducere L118/2010 | lipsește (fără obiect) | meniu → #44 |
| `ajdeces` | Ajutoare deces (variantă veche) | nefolosit în programul vechi | fără apelant |
| `ajdeces_r` | Lista ajutoarelor de deces | scos intenționat | din `ajutordeces` → #59 |
| `ajutordeces` | Evidența ajutoarelor de deces | scos intenționat | meniu → #59 |
| `ajutordeces_edit` | Editare ajutor de deces | scos intenționat | din `ajutordeces` → #59 |
| `articole_bugetare` | Articole bugetare cu formule | parțial | meniu → #38 |
| `articole_bugetare_edit` | Editare articol bugetar | parțial | → #38 |
| `articole_bugetare_edit_formula` | Formula articolului | parțial | → #38 |
| `articole_bugetare_gestiuni` | Secții → gestiuni | lipsește | meniu → #39 |
| `articole_bugetare_raport` | Nivel de detaliere raport | parțial | din `articole_bugetare_sume` → #133 |
| `articole_bugetare_sume` | Fond salarii pe articole | parțial | meniu → #133 |
| `articole_bugetare_sume_new` | Copie a `articole_bugetare_sume` | vechi / de test (ignorat) | – |
| `avansuri` | Introducere avansuri (procent) | nefolosit în programul vechi | fără apelant; ține de #104 |
| `avertizare` | „Rest de plată în roșu” | există | din `fispers`; nou: problema „Rest de plată negativ” (`Salarii.Calcul/CalculLuna.cs`) |
| `banci` | Lista băncilor | există | meniu → #40 |
| `banci_cfg` | Coloanele listei băncii | există | → #40 |
| `banci_cfg_edit` | Editare coloană listă | există | → #40 |
| `banci_edit` | Editare bancă | există | → #40 |
| `bolnavi` | Nomenclator bolnavi (dosare) | nefolosit în programul vechi | doar din `sel_bolnav` (modulul de dosare) |
| `bonuri_masa` | Tichete de masă | lipsește | meniu → #69 |
| `bonuri_masa_edit` | Număr tichete de mână | lipsește | din `bonuri_masa`, `fispers` → #69 |
| `bonuri_masa_export` | Export tichete Excel | lipsește | → #69 |
| `bonuri_masa_import` | Import tichete Excel | lipsește | → #69 |
| `bonuri_masa_import_selectsheet` | Alegerea foii Excel | lipsește | → #69 |
| `borderou` | Borderou ordine de plată | nefolosit în programul vechi | fără apelant |
| `borderou_pa` | Borderou pensii alimentare | nefolosit în programul vechi | fără apelant; ține de #67 |
| `calendar` | Calendarul lunii | există | din `fispers`; nou `/zile-libere` |
| `calendar_all` | Zilele libere ale lunii | există | meniu → #9 |
| `catimp` | Categorii de impozitare | nefolosit în programul vechi | fără apelant |
| `centralizator` | Centralizator 6 luni | lipsește | meniu → #126 |
| `centralizatorretineri` | Centralizator rețineri | există | meniu → #98 |
| `centralizatorsporuri` | Centralizator sporuri | există | meniu → #99 |
| `certificate` | Certificate medicale (dosare) | nefolosit în programul vechi | doar din `sel_certificat` |
| `concedii` | Nomenclator concedii vechi | nefolosit în programul vechi | fără apelant (înlocuit de `grconcedii`) |
| `concediu` | Cerere de concediu tipărită | lipsește | din `fispers` (Listări) → 1.6 |
| `confcm` | Tipuri și procente concedii medicale | parțial | meniu → #13 |
| `configzile` | Ore suplimentare pe zile | nefolosit în programul vechi | fără apelant |
| `confst` | Confirmare ștergere | există | din `fispers`; nou: confirmările din ecrane (`components/ui/alert-dialog.tsx`) |
| `contract_munca` | Contract de muncă tipărit | lipsește | din `fispers` → 1.6 |
| `cor_caut` | Căutare cod COR | lipsește | din `functii_edit` → #26 |
| `curatarestateplata` | Golește tabelul de state | lipsește (fără obiect) | meniu → #11 |
| `date_soc` | Datele unității, semnături | există | meniu → #31 |
| `datefispers` | Date pentru fișe fiscale | lipsește (fără obiect) | din `fispers` → #116 |
| `deduceri` | Nomenclator deduceri | există | meniu → #15 |
| `documente` | Listare documente | nefolosit în programul vechi | fără apelant |
| `dosare` | Dosare însoțitori (primării) | nefolosit în programul vechi | fără apelant |
| `dosare_edit` | Editare dosar | nefolosit în programul vechi | doar din `dosare` |
| `dosare_sistare` | Sistare dosar | nefolosit în programul vechi | doar din `dosare` |
| `exp_atlas` | Export „Atlas” | nefolosit în programul vechi | fără apelant |
| `exp_fnuass` | Anexe FNUASS vechi | scos intenționat | meniu → #119 |
| `exp_handi` | Export șomaj (variantă) | nefolosit în programul vechi | fără apelant |
| `exp_transparentaveniturisalariale` | Transparența veniturilor | există | meniu → #108 |
| `expbanca` | Fișiere pentru bănci | parțial | meniu → #115 |
| `expbanca_20080603` | Copie veche export bancă | vechi / de test (ignorat) | – |
| `expbanca_old` | Copie veche export bancă | vechi / de test (ignorat) | – |
| `expbancaavans` | Export bancă pentru avans | nefolosit în programul vechi | fără apelant; ține de #104 |
| `expcard` | Fișier listă carduri | există | meniu → #57 |
| `expcas` | Declarația CAS veche | lipsește (fără obiect) | meniu → #117 |
| `expd100` | Declarația D100 | există | meniu → #110 |
| `expd112` | Declarația D112 | există | meniu → #109 |
| `expd112_andrei` | D112, varianta 2014 | vechi / de test (ignorat) | – |
| `expd112_Ok` | Copie veche D112 | vechi / de test (ignorat) | – |
| `expd112_old` | Copie veche D112 | vechi / de test (ignorat) | – |
| `expd205` | Declarația D205 | scos intenționat | meniu → #112 |
| `ExpD205_Ok` | Copie veche D205 | vechi / de test (ignorat) | – |
| `expffis` | Fișe fiscale (meniu) | lipsește (fără obiect) | meniu → #116 |
| `expffis_e` | Export fișe fiscale | lipsește (fără obiect) | din `expffis` → #116 |
| `expffis_p` | Pregătire fișe fiscale | lipsește (fără obiect) | din `expffis` → #116 |
| `expl153` | Declarația L153 | lipsește | meniu → #111 |
| `expm500` | Declarația M500 | lipsește | meniu → #113 |
| `expsomaj` | Declarația șomaj veche | lipsește (fără obiect) | meniu → #118 |
| `fisanoua` | Fișă nouă (angajare) | există | din `fispers`; nou `/angajati/nou` (`pagini/Angajare.tsx`) |
| `fispers` | Fișa personală + calculul | parțial | meniu → #50 |
| `fluturasiavans` | Fluturași de avans | lipsește | meniu → #107 |
| `fp_cautangajat` | Căutare angajat | există | din `fispers`; nou: căutarea din `/angajati` |
| `fp_cm` | Certificat medical | există | din `fispers`; nou `pagini/luna/ConcediiMedicale.tsx` |
| `fp_co` | Concediu + avans de CO | parțial | din `fispers`; nou `pagini/luna/Concedii.tsx`, fără avansul de CO (#104) |
| `fp_co_all` | Concediile tuturor pe an | parțial | meniu → #71 |
| `fp_garzi` | Gardă a angajatului | există | din `fispers`; nou `pagini/luna/Garzi.tsx` |
| `fp_influentefinanciare` | Influență financiară angajat | lipsește | din `fispers` → #85 |
| `fp_nrsalariati` | Număr salariați și ore | lipsește | din `fispers` (Listări) → 1.6 |
| `fp_pi` | Persoane în întreținere | există | din `fispers`; nou `pagini/fisa/campuri.tsx` |
| `fp_prime` | „Plecări” (perioadă) | nefolosit în programul vechi | fără apelant |
| `fp_sal2009` | Salarii dec. 2009, angajat | lipsește (fără obiect) | din `fispers`, `sal2009` → #72 |
| `fp_sal2009_sumeinitiale` | Sume inițiale 2009 | lipsește (fără obiect) | din `fispers` → #72 |
| `fp_spor` | Spor al angajatului | există | din `fispers`; nou `pagini/fisa/SporuriFisa.tsx` |
| `fp_sporcovid` | Spor COVID al angajatului | lipsește (fără obiect) | din `fispers` → #22 |
| `functii` | Nomenclator funcții | parțial | meniu → #26 |
| `functii_angajati` | Angajații unei funcții | lipsește | din `functii` → #26 |
| `functii_edit` | Editare funcție | parțial | din `functii` → #26 |
| `functii_seekfunctiel153` | Alegere funcție L153 | lipsește | din `functii_edit` → #111 |
| `garzi` | Pontaj vechi cu mouse-ul | nefolosit în programul vechi | fără apelant |
| `generare_numarzilecalendaristicelucrate_fondhandicap` | Zile pentru fondul de handicap | există | meniu → #52 |
| `generare_salarii_angajati_cffunctie` | Salarii după funcție | există | meniu → #55 |
| `generare_state_plata` | Generează statele lunii | există | meniu → #51 |
| `get_string` | Text: baza legală M500 | lipsește | din `fispers` → #113 |
| `grajsoc` | Grila ajutoarelor sociale | nefolosit în programul vechi | fără apelant |
| `grconcedii` | Tipuri de concedii | parțial | meniu → #14 |
| `grconcedii_edit` | Editare tip concediu | parțial | → #14 |
| `grgarzi` | Tipuri de gărzi | parțial | meniu → #32 |
| `grgarzi_edit` | Editare tip gardă | parțial | → #32 |
| `grgarzi_ore` | Ore zi → ore gardă | parțial | meniu → #33 |
| `grgarzi_ore_edit` | Editare ore gărzi | parțial | → #33 |
| `grimp` | Grila de impozit | există | meniu → #20 |
| `grimp_20090730` | Copie veche grilă impozit | vechi / de test (ignorat) | – |
| `grimp_edit` | Editare tranșă impozit | există | → #20 |
| `grprime` | Tipuri de prime | există | meniu → #19 |
| `grprime_20090730` | Copie veche grilă prime | vechi / de test (ignorat) | – |
| `grprime_edit` | Editare tip primă | există | → #19 |
| `grretin` | Tipuri de rețineri | există | meniu → #18 |
| `grretin_edit` | Editare tip reținere | există | → #18 |
| `grsporuri` | Catalog vechi de sporuri | nefolosit în programul vechi | fără apelant (înlocuit de `sporuri`) |
| `grsporuri_edit` | Editare spor (vechi) | nefolosit în programul vechi | doar din `grsporuri` |
| `grsporvec` | Grila sporului de vechime | parțial | meniu → #17 |
| `grsporvec_edit` | Editare tranșă vechime | parțial | → #17 |
| `grupe_functii` | Grupe de funcții | lipsește | meniu → #8 |
| `grupe_functii_config` | Funcțiile unei grupe | lipsește | → #8 |
| `grupe_functii_edit` | Editare grupă funcții | lipsește | → #8 |
| `grupe_sectii` | Grupe de secții | lipsește | meniu → #7 |
| `grupe_sectii_config` | Secțiile unei grupe | lipsește | → #7 |
| `grupe_sectii_edit` | Editare grupă secții | lipsește | → #7 |
| `handicap_grade` | Grade de handicap | parțial | meniu → #41 |
| `handicap_grade_edit` | Editare grad handicap | parțial | → #41 |
| `imp_banca` | Import conturi IBAN | lipsește | meniu → #53 |
| `import_access` | Import din Access | nefolosit în programul vechi | fără apelant |
| `indexari` | Indexarea salariilor | există | meniu → #58 |
| `insotitori` | Lista însoțitorilor | nefolosit în programul vechi | fără apelant |
| `istoric` | Istoric salariu | nefolosit în programul vechi | apelul din `fispers` e comentat |
| `list_pers` | Listare personal (filtre, Excel) | parțial | din `fispers` (Listări); nou `/liste?lista=personal`, fără filtrul pe funcție |
| `list_pers_grupe_varsta` | Personal pe grupe de vârstă | lipsește | din `fispers` (Listări) → #96 |
| `list_prima` | Borderou primă de stabilitate | lipsește (fără obiect) | din `fispers` → 1.6 |
| `list_prima_2_la_suta` | Borderou primă 2% | lipsește (fără obiect) | din `fispers` → 1.6 |
| `list_sal13` | Borderou al 13-lea salariu | lipsește (fără obiect) | din `fispers` → 1.6 |
| `lista_premii` | Lista premiilor | există | meniu → #120 |
| `lista_prime` | Lista unei prime | există | meniu → #121 |
| `lista_sal13` | Lista al 13-lea salariu | lipsește (fără obiect) | meniu → #122 |
| `login` | Intrarea în program | există | din `main.prg`; nou `pagini/Logare.tsx` |
| `login_20090924` | Copie veche logare | vechi / de test (ignorat) | – |
| `mainform` | Fereastra principală | există | din `init.prg`; nou `components/Cadru.tsx` |
| `modificare_sectie` | Modificare secție (veche) | nefolosit în programul vechi | fără apelant |
| `modsaltarifar` | Salariu tarifar de la o dată | există | din `fispers`; nou `pagini/fisa/SchimbareIncadrare.tsx` |
| `motive_s` | Motive suspendare dosare | lipsește (fără obiect) | meniu → #30 |
| `notecontabile_definire` | Rândurile notei contabile | există | meniu → #45 |
| `notecontabile_definire_edit` | Editare rând notă | există | → #45 |
| `notecontabile_definire_edit_getformula` | Sumele unui rând | există | → #45 |
| `notecontabile_recapitulatie` | Recapitulație pentru contabilitate | există | meniu → #49 |
| `notecontabile_sectii` | Buget și program pe secții | parțial | meniu → #46 |
| `notecontabile_sectii_edit` | Buget / program secție | parțial | → #46 |
| `notecontabile_valori` | Nota contabilă a lunii | există | meniu → #47 |
| `notecontabile_valori_listare` | Listarea notei contabile | există | meniu → #48 |
| `oreabsente` | Zile de absență | există | din `fispers`; nou `pagini/luna/Pontaj.tsx` |
| `oreconcobligatoriu` | Ore concediu obligatoriu | lipsește (fără obiect) | meniu → #42 |
| `oreconcobligatoriu_edit` | Editare ore concediu obligatoriu | lipsește (fără obiect) | → #42 |
| `oreduble` | Ore duble | există | din `fispers`; nou `pagini/luna/Pontaj.tsx` |
| `orenoapte` | Ore de noapte | există | din `fispers`; nou `pagini/luna/Pontaj.tsx` |
| `orepenalizare` | Ore de penalizare | există | din `fispers`; nou `pagini/luna/Pontaj.tsx` |
| `orespeciale` | Toate orele speciale | există | din `fispers`; nou `pagini/luna/Pontaj.tsx`, `PontajTuturor.tsx` |
| `oresuplimentare` | Ore suplimentare | există | din `fispers`; nou `pagini/luna/Pontaj.tsx` |
| `parametriluna` | Parametrii lunari | există | meniu → #24 |
| `parametriluna_edit` | Editare parametru lunar | există | → #24 |
| `parlun` | Parametri lunari (fereastră veche) | nefolosit în programul vechi | fără apelant |
| `perlucr` | Trecerea la luna următoare | există | meniu → #5 |
| `plafonaresporuri` | Plafonări de sporuri | parțial | meniu → #43 |
| `plafonaresporuri_edit` | Sporurile unei plafonări | parțial | → #43 |
| `planificare_concedii` | Lista planificării CO | lipsește | meniu → #124 |
| `planificareconcedii_raport` | Raport planificare CO, sold | lipsește | meniu → #62 |
| `planificareconcedii_zilecogradehandicap` | Zile CO după handicap | lipsește | meniu → #64 |
| `planificareconcedii_zilecogradehandicap_edit` | Editare zile CO | lipsește | → #64 |
| `planificareconcedii_zilecosectii` | Zile CO după secție | lipsește | meniu → #65 |
| `planificareconcedii_zilecosectii_edit` | Editare zile CO | lipsește | → #65 |
| `planificareconcedii_zilecosporuri` | Zile CO după sporuri | lipsește | meniu → #66 |
| `planificareconcedii_zilecosporuri_edit` | Editare zile CO | lipsește | → #66 |
| `planificareconcedii_zilecovechimemunca` | Zile CO după vechime | lipsește | meniu → #63 |
| `planificareconcedii_zilecovechimemunca_edit` | Editare zile CO | lipsește | → #63 |
| `plecari_persoane` | Lista plecărilor pe lună | nefolosit în programul vechi | fără apelant |
| `pontaj` | Formular de pontaj | există | meniu → #97 |
| `prezenta_rezidenti` | Prezența rezidenților | nefolosit în programul vechi | fără apelant |
| `prime` | Prime în masă (procent) | lipsește | meniu → #54 |
| `prime_stabilitate` | Prime de stabilitate | lipsește (fără obiect) | din `fispers` → 1.6 |
| `profesii` | Nomenclator profesii | lipsește | meniu → #28 |
| `profesii_edit` | Editare profesie | lipsește | → #28 |
| `profesii_old` | Copie veche profesii | vechi / de test (ignorat) | – |
| `rap_angajati_sectii` | Număr angajați pe secții | există | meniu → #94 |
| `rap_articole_bugetare` | Articole bugetare pe secții | parțial | meniu → #134 |
| `rap_borderou_plata` | Borderou plată (dosare) | nefolosit în programul vechi | doar din `rap_dosare` |
| `rap_borderou_posta` | Borderou poștă | nefolosit în programul vechi | doar din `rap_posta`; ține de #82 |
| `rap_borderoumandateposta` | Borderou mandate poștale | lipsește | meniu → #82 |
| `rap_burserezidentiat` | Lista burselor de rezidențiat | lipsește | meniu → #80 |
| `rap_centralizator_salarii` | Centralizator salarii (2018+) | lipsește | meniu → #79 |
| `rap_centralizator_salarii_2017` | Centralizator salarii (până în 2017) | lipsește | meniu → #79 |
| `rap_centralizator_salarii_conta` | Sume de plată pe secții | lipsește | meniu → #81 |
| `rap_centralizatorsalarii_istoric` | Istoric salarii pe luni | lipsește | meniu → #125 |
| `rap_cercetarestatistica_s1` | Formular INS S1 lunar | lipsește | meniu → #131 |
| `rap_cercetarestatistica_s2_cap1` | Statistică S2, cap. 1 | lipsește | meniu → #90 |
| `rap_cercetarestatistica_s2_cap2` | Statistică S2, cap. 2 v1 | lipsește | meniu → #91 |
| `rap_cercetarestatistica_s2_cap2_v2` | Statistică S2, cap. 2 v2 | lipsește | meniu → #92 |
| `rap_cercetarestatistica_s2_intervale` | Intervale de salarii S2 | lipsește | din S2 cap. 1 → #90 |
| `rap_cercetarestatistica_s2_intervale_edit` | Editare interval S2 | lipsește | → #90 |
| `rap_cheltuieli` | Centralizator cheltuieli | lipsește | meniu → #78 |
| `rap_cm` | Desfășurător concedii medicale | există | meniu → #101 |
| `rap_cm_sume` | Sume concedii medicale | parțial | meniu → #102 |
| `rap_co` | Situația concediilor | există | meniu → #103 |
| `rap_contabilitate_s1` | Situație contabilitate tip S1 | lipsește | meniu → #132 |
| `rap_dosare` | Rapoarte dosare | nefolosit în programul vechi | fără apelant |
| `rap_dosare_expira` | Dosare care expiră | nefolosit în programul vechi | doar din `rap_dosare` |
| `rap_dosare_noi` | Dosare noi | nefolosit în programul vechi | doar din `rap_dosare` |
| `rap_dosare_prelungite` | Dosare prelungite | nefolosit în programul vechi | doar din `rap_dosare` |
| `rap_fise_evaluare` | Fișe de evaluare | lipsește | meniu → #137 |
| `rap_fluturasi` | Tipărirea fluturașilor | parțial | meniu → #75 |
| `rap_fondhandicap` | Zile pentru fondul de handicap | există | meniu → #136 |
| `rap_garziangajati` | Gărzile angajaților | există | meniu → #106 |
| `rap_handicap_lista` | Persoane cu handicap | există | meniu → #93 |
| `rap_indexari` | Lista unei indexări | lipsește | meniu → #123 |
| `rap_influentefinanciare` | Influențe financiare | lipsește | meniu → #85 |
| `rap_istoricbanca` | Istoric angajat pentru bancă | parțial | meniu → #127 |
| `rap_listaangajati_sumecascassunitatecalculatesalminim` | CAS/CASS la salariul minim | lipsește | meniu → #84 |
| `rap_mandat_posta` | Mandate poștale | nefolosit în programul vechi | doar din `rap_posta`; ține de #82 |
| `rap_normahranaangajati` | Lista normei de hrană | parțial | meniu → #70 |
| `rap_oreconcobligatoriu` | Ore concediu obligatoriu | lipsește (fără obiect) | meniu → #135 |
| `rap_personal_grupevarsta` | Personal pe grupe de vârstă | lipsește | meniu → #96 |
| `rap_personalangajatplecatperioada` | Angajați / plecați în perioadă | parțial | meniu → #95 |
| `rap_posta` | Situații poștă (meniu) | nefolosit în programul vechi | fără apelant |
| `rap_rec_retineri` | Recapitulația reținerilor | există | meniu → #77 |
| `rap_recap_posta` | Recapitulație poștă | nefolosit în programul vechi | doar din `rap_posta` |
| `rap_recapitulatie` | Recapitulația + situația pentru trezorerie | parțial | meniu → #76 |
| `rap_retineridetaliatepearticolebugetare` | Sume pe articole bugetare | lipsește | meniu → #83 |
| `rap_s1` | Raport lunar S1 | lipsește | meniu → #129 |
| `rap_s1_angajati` | Angajații pe rândurile S1 | lipsește | din `rap_s1` → #129 |
| `rap_s1_angajati_edit` | Poziția angajatului în S1 | lipsește | → #129 |
| `rap_s1_config` | Rândurile raportului S1 | lipsește | meniu → #36 |
| `rap_s1_config_edit` | Editare rând S1 | lipsește | → #36, #37 |
| `rap_s1_trim` | Raport trimestrial S1 | lipsește | meniu → #130 |
| `rap_s1_trim_angajati` | Angajații în S1 trimestrial | lipsește | din `rap_s1_trim` → #130 |
| `rap_s1_trim_angajati_edit` | Poziția în S1 trimestrial | lipsește | → #130 |
| `rap_s1_trim_config` | Rândurile S1 trimestrial | lipsește | meniu → #37 |
| `rap_salariinete` | Salarii nete pe grupe funcții | lipsește | meniu → #128 |
| `rap_salariinetems` | Salarii nete pentru MS | lipsește | meniu → #114 |
| `rap_sp_vechime` | Schimbări spor vechime | există | meniu → #105 |
| `rap_sporuri` | Export sporuri angajați | nefolosit în programul vechi | fără apelant |
| `rap_state` | Tipărirea statelor | parțial | meniu → #73 |
| `rap_state_multilunar` | State pe mai multe luni | parțial | meniu → #74 |
| `rap_statfunctii_diminuat25%` | Stat funcții „diminuat 25%” | nefolosit în programul vechi | fără apelant |
| `rap_statfunctii_m1` | Stat de funcții, macheta 1 | lipsește | meniu → #87 |
| `rap_statfunctii_m2` | Stat de funcții, macheta 2 | lipsește | meniu → #88 |
| `rap_statfunctii_m3` | Stat de funcții, macheta 3 | lipsește | meniu → #89 |
| `rap_sumeangajatiog63_2023` | Indemnizații OG 42/2023 | lipsește | meniu → #86 |
| `raport` | Generare raport pontaj | nefolosit în programul vechi | fără apelant |
| `regluc` | Regimuri de lucru | parțial | meniu → #25 |
| `restplata` | Listare rest de plată | nefolosit în programul vechi | doar din `seltip` |
| `Retinere` | Reținere a angajatului | parțial | din `fispers`; nou `pagini/luna/Retineri.tsx`, fără mandat poștal și comision 2 |
| `retineri` | Rețineri pe fel, cu comisioane | parțial | meniu → #67 |
| `retineri_car` | Rețineri CAR pe secție | nefolosit în programul vechi | fără apelant; ține de #67 |
| `retineri_colegii` | Rețineri colegii profesionale | nefolosit în programul vechi | fără apelant |
| `retineri_sindicat` | Rețineri sindicat (vechi) | nefolosit în programul vechi | fără apelant (înlocuit de `retineri_sindicat_paul`) |
| `retineri_sindicat_paul` | Cotizații sindicat / CCM | există | meniu → #100 |
| `sal13` | Al 13-lea salariu | lipsește (fără obiect) | meniu → #56 |
| `sal2009` | Salariile din dec. 2009 | lipsește (fără obiect) | meniu → #72 |
| `sectii_bugete_programe` | Surse și programe pe secții (vechi) | nefolosit în programul vechi | fără apelant (înlocuit de `notecontabile_sectii`) |
| `sel_angajat` | Alegere angajat | lipsește (fără obiect) | din `sal2009`, `dosare` → #72 |
| `sel_bolnav` | Alegere bolnav | nefolosit în programul vechi | doar din modulul de dosare |
| `sel_certificat` | Alegere certificat | nefolosit în programul vechi | doar din `dosare` |
| `sel_dosar` | Alegere dosar | nefolosit în programul vechi | doar din `dosare` |
| `sellocm` | Alegerea locului de muncă | există | din `fispers`, `fisanoua`; nou: câmpul „Loc de muncă” (`pagini/fisa/campuri.tsx`) |
| `seltip` | Tipărire state (variantă primărie) | nefolosit în programul vechi | fără apelant |
| `setari` | Setările programului | există | meniu → #10 |
| `setari1` | Fereastră de probă | nefolosit în programul vechi | fără apelant |
| `setari_Edit` | Editare setare | nefolosit în programul vechi | doar din `setari1` |
| `sindicate` | Sindicate și formule | există | meniu → #35 |
| `sindicate_edit` | Editare sindicat | există | → #35 |
| `situatie_concedii` | Situația concediilor efectuate | nefolosit în programul vechi | fără apelant |
| `spec` | Specialități (vechi) | nefolosit în programul vechi | fără apelant |
| `specialitati` | Catalog specialități | parțial | meniu → #29 |
| `specialitati_20161216` | Copie veche specialități | vechi / de test (ignorat) | – |
| `specialitati_edit` | Editare specialitate | parțial | → #29 |
| `specialitati_edit_20161216` | Copie veche | vechi / de test (ignorat) | – |
| `sporuri` | Catalogul sporurilor | există | meniu → #16 |
| `sporuri_20161219` | Copie veche sporuri | vechi / de test (ignorat) | – |
| `sporuri_edit` | Editare spor | există | → #16 |
| `sporuri_vizualizare` | Sporuri pe fel | există | meniu → #68 |
| `sporuriconfig_spanulez` | Sporuri anulate de COVID | lipsește (fără obiect) | meniu → #23 |
| `sporuriconfig_spcovid` | Sporuri COVID | lipsește (fără obiect) | meniu → #22 |
| `stat_plata` | Stat de plată (dosare) | nefolosit în programul vechi | doar din `seltip` |
| `statavans` | Stat de avans și avans CO | lipsește | meniu → #104 |
| `statsalcent` | Centralizator state de plată | nefolosit în programul vechi | fără apelant |
| `stguser` | Ștergere utilizator | nefolosit în programul vechi | fără apelant |
| `struct` | Arborele secțiilor | parțial | meniu → #6 |
| `struct_edit` | Editare secție | parțial | → #6 |
| `structconfig` | Secții: structura L153 / M500 | lipsește | meniu → #21 |
| `structconfig_edit` | Secție: L153 / M500 | lipsește | → #21 |
| `studii` | Nomenclator studii | lipsește | meniu → #27 |
| `sumecompensatorii_export` | Simulare sume compensatorii 2018 | lipsește (fără obiect) | meniu → #60 |
| `sumecompensatorii_import` | Preluare sume compensatorii 2018 | lipsește (fără obiect) | meniu → #61 |
| `surse_finantare` | Surse de finanțare | parțial | meniu → #34 |
| `surse_finantare_edit` | Editare sursă de finanțare | parțial | → #34 |
| `tichete_masa` | Tichete de masă (vechi) | nefolosit în programul vechi | fără apelant (înlocuit de `bonuri_masa`) |
| `totded` | Total deduceri suplimentare | nefolosit în programul vechi | fără apelant |
| `utilizatori` | Lista utilizatorilor | există | meniu → #1 |
| `utilizatori_drepturi` | Drepturi pe meniu, pe grupe | lipsește | meniu → #3 |
| `utilizatori_edit` | Editare utilizator | există | → #1 |
| `utilizatori_grupe` | Grupe de utilizatori | parțial | meniu → #2 |
| `utilizatori_grupe_edit` | Editare grupă utilizatori | parțial | → #2 |
| `utilizatori_schimbare_parola` | Schimbarea parolei | există | meniu → #4 |

**Numărătoare ferestre (302):** există 72, parțial 47, lipsește 79, lipsește (fără obiect) 27, scos intenționat 5, vechi / de test (ignorat) 14, nefolosit în programul vechi 58.


---

## 3. Toate rapoartele din `legacy/reports/` (164 de fișiere)

Un rând pe fișier (`.frx.txt`; etichetele au `.lbx`). „Cine îl tipărește” = fereastra care are `REPORT FORM` / `LABEL FORM` cu acest nume (sau îi alcătuiește numele în cod). Starea e a documentului în programul nou; multe rapoarte sunt formate diferite ale aceluiași document (pe spitale: Gomoiu, Burghele, Paulescu, Floreasca), iar programul nou are un singur format.

| Fișier | Ce este | Stare | Cine îl tipărește → unde e judecat / unde e în programul nou |
| --- | --- | --- | --- |
| `AjDeces` | Lista ajutoarelor de deces | scos intenționat | `ajdeces_r` → #59 |
| `Articole_Bugetare_c` | Articole bugetare, centralizat | parțial | `articole_bugetare_sume` → #133 |
| `Articole_Bugetare_d` | Articole bugetare, detaliat | parțial | `articole_bugetare_sume` → #133 |
| `Articole_Bugetare_r` | Articole bugetare pe secții | parțial | `rap_articole_bugetare` → #134 |
| `avansuri.lbx` | Fluturași de avans | lipsește | `fluturasiavans` → #107 |
| `avansuri_complet` | Avansuri, listă completă | lipsește | `fluturasiavans`, `statavans` → #104, #107 |
| `avansuri_complet1` | Avansuri (variantă) | nefolosit în programul vechi | netipărit de nicio fereastră |
| `bolnavi` | Lista bolnavilor (dosare) | nefolosit în programul vechi | doar `bolnavi` (nefolosită) |
| `bonuri_masa_c` | Tichete, centralizat | lipsește | `bonuri_masa` → #69 |
| `bonuri_masa_d` | Tichete, detaliat | lipsește | `bonuri_masa` → #69 |
| `borderou` | Borderou | nefolosit în programul vechi | netipărit de nicio fereastră |
| `Borderou_Mandate_Posta` | Borderou mandate poștale | lipsește | `rap_borderoumandateposta` → #82 |
| `borderou_pa` | Borderou pensii alimentare | nefolosit în programul vechi | doar `borderou_pa` (nefolosită); ține de #67 |
| `borderou_plata` | Borderou de plată (dosare) | nefolosit în programul vechi | doar `rap_borderou_plata` (nefolosită) |
| `borderou_plata_p` | Borderou de plată, pensionari | nefolosit în programul vechi | doar `rap_borderou_plata` (nefolosită) |
| `borderou_posta` | Borderou poștă | nefolosit în programul vechi | doar `rap_borderou_posta` (nefolosită) |
| `Centralizator_Salarii` | Centralizator salarii pe secții | lipsește | `rap_centralizator_salarii` → #79 |
| `Centralizator_Salarii_2017` | Centralizator salarii (2017) | lipsește | `rap_centralizator_salarii_2017` → #79 |
| `Centralizator_Salarii_75` | Centralizator, variantă | nefolosit în programul vechi | netipărit de nicio fereastră |
| `Centralizator_Salarii_751` | Centralizator, variantă | nefolosit în programul vechi | netipărit de nicio fereastră |
| `Centralizator_Salarii_75_P1` | Centralizator, pagina 1 | lipsește | `rap_centralizator_salarii` → #79 |
| `Centralizator_Salarii_75_P2` | Centralizator, pagina 2 | lipsește | `rap_centralizator_salarii` → #79 |
| `Centralizator_Salarii_d_Ang` | Centralizator pe angajați | lipsește | `rap_centralizator_salarii` → #79 |
| `Centralizator_Salarii_d_Sectii` | Centralizator detaliat pe secții | lipsește | `rap_centralizator_salarii` → #79 |
| `Centralizator_Salarii_Nou` | Centralizator, format nou | lipsește | `rap_centralizator_salarii` → #79 |
| `centralizator_salarii_salvare_burghele` | Copie de lucru | nefolosit în programul vechi | netipărit de nicio fereastră |
| `Centralizator_Salarii_Sectii.LBX` | Sume de plată pe secții | lipsește | `rap_centralizator_salarii_conta` → #81 |
| `Centralizator_Salarii_Sectii_75.LBX` | Sume de plată pe secții (variantă) | lipsește | `rap_centralizator_salarii_conta` → #81 |
| `CentralizatorSalarii_Istoric_c` | Istoric salarii, centralizat | lipsește | `rap_centralizatorsalarii_istoric` → #125 |
| `CentralizatorSalarii_Istoric_d` | Istoric salarii, detaliat | lipsește | `rap_centralizatorsalarii_istoric` → #125 |
| `centrstat` | Centralizator state | nefolosit în programul vechi | netipărit de nicio fereastră |
| `certificate` | Certificate (dosare) | nefolosit în programul vechi | doar `certificate` (nefolosită) |
| `cheltsectii` | Cheltuieli pe secții (vechi) | nefolosit în programul vechi | netipărit de nicio fereastră |
| `cheltuieli_c` | Centralizator cheltuieli | lipsește | `rap_cheltuieli` → #78 |
| `Cheltuieli_ds` | Cheltuieli pe secții | lipsește | `rap_cheltuieli` → #78 |
| `Conc_Med` | Lista concediilor medicale | există | `rap_cm` → #101; nou `/liste?lista=concedii-medicale` |
| `Conc_Med_Sume` | Sume concedii medicale pe perioadă | parțial | `rap_cm_sume` → #102 |
| `Concedii` | Situația concediilor | există | `rap_co` → #103; nou `/liste?lista=concedii` |
| `Concedii_All` | Concediile pe an | parțial | `fp_co_all` → #71 |
| `ConcediiMedicale_Desfasurator` | Desfășurător concedii medicale | există | `rap_cm` → #101 |
| `concediu` | Cerere de concediu | lipsește | `concediu` (din `fispers`) → 1.6 |
| `ConcediuObligatoriu` | Ore concediu obligatoriu | lipsește (fără obiect) | `rap_oreconcobligatoriu` → #135 |
| `contract_m_fata` | Contract de muncă, fața | lipsește | `contract_munca` → 1.6 |
| `contract_m_fata_pag2` | Contract de muncă, verso | lipsește | `contract_munca` → 1.6 |
| `dosare` | Dosare (însoțitori) | nefolosit în programul vechi | doar `dosare` (nefolosită) |
| `dosare_date_angajati` | Dosare, date angajări | nefolosit în programul vechi | doar `dosare` (nefolosită) |
| `dosare_expira` | Dosare care expiră | nefolosit în programul vechi | doar `dosare` (nefolosită) |
| `dosare_expira_luna` | Dosare pe lună | nefolosit în programul vechi | doar `rap_dosare_*` (nefolosite) |
| `fa_stat1` | Stat vechi | nefolosit în programul vechi | netipărit de nicio fereastră |
| `fa_stat2` | Stat vechi | nefolosit în programul vechi | netipărit de nicio fereastră |
| `FISA_EVALUARE` | Fișă de evaluare | lipsește | `rap_fise_evaluare` → #137 |
| `FISA_EVALUARE_Fc_Conducere` | Fișă evaluare, conducere | lipsește | `rap_fise_evaluare` → #137 |
| `FISA_EVALUARE_Fc_Executie` | Fișă evaluare, execuție | lipsește | `rap_fise_evaluare` → #137 |
| `fluturasi.LBX` | Fluturași (tipăriți din state) | parțial | `rap_state` → #73, #75 |
| `fluturasi_gomoiu.LBX` | Fluturași, formatul altui spital | parțial | `rap_state` → #73, #75 |
| `fluturasi_gomoiu_sporuri.lbx` | Fluturași cu sporuri (variantă) | nefolosit în programul vechi | netipărit de nicio fereastră |
| `Fluturasi_Lista.LBX` | Fluturașii de salariu | parțial | `rap_fluturasi` → #75; nou `Documente/Fluturas.cs` |
| `fluturasi_primarie.lbx` | Fluturași (primărie) | nefolosit în programul vechi | doar `seltip` (nefolosită) |
| `fluturasi_primarie_ROL.lbx` | Fluturași în ROL | nefolosit în programul vechi | netipărit de nicio fereastră |
| `fp_stat1` | Stat vechi | nefolosit în programul vechi | netipărit de nicio fereastră |
| `fp_stat2` | Stat vechi | nefolosit în programul vechi | netipărit de nicio fereastră |
| `handicap_grade` | Persoane cu handicap pe grade | există | `rap_handicap_lista` → #93; nou `/liste?lista=handicap` |
| `handicapati` | Lista persoanelor cu handicap | există | `fispers` (Listări); nou `/liste?lista=handicap` |
| `imp_banca` | Lista conturilor importate | lipsește | `imp_banca` → #53 |
| `list_pers` | Lista personalului | parțial | `list_pers` (din `fispers`); nou `/liste?lista=personal` |
| `list_pers_floreasca` | Lista personalului, alt format | parțial | `list_pers`; nou `/liste?lista=personal` |
| `list_pers_grupe_varsta` | Personal pe grupe de vârstă | lipsește | `list_pers_grupe_varsta` → #96 |
| `lista` | Listă generică | nefolosit în programul vechi | netipărit de nicio fereastră |
| `lista_cass` | Listă CASS | nefolosit în programul vechi | netipărit de nicio fereastră |
| `lista_premii` | Lista premiilor | există | `lista_premii` → #120; nou `/liste?lista=prime` |
| `lista_premii_g` | Lista premiilor pe secții | există | `lista_premii` → #120 |
| `lista_prime` | Lista unei prime | există | `lista_prime` → #121; nou `/liste?lista=prime` |
| `lista_salariu13` | Lista al 13-lea salariu | lipsește (fără obiect) | `lista_sal13` → #122 |
| `ListaNoteContabile` | Lista rândurilor notei | există | `notecontabile_definire` → #45 (pe ecran) |
| `Listare_PensiiAlimentare` | Lista pensiilor alimentare | lipsește | `retineri` → #67 (lista cu destinatari lipsește) |
| `Listare_Retineri` | Lista unei rețineri / unui spor | parțial | `retineri`, `sporuri_vizualizare` → #67, #68 |
| `Mandat_Posta` | Mandat poștal | nefolosit în programul vechi | doar `rap_mandat_posta` (nefolosită); ține de #82 |
| `Modificat_Sp_Vechime` | Schimbări spor vechime | există | `rap_sp_vechime` → #105; nou `/liste?lista=vechime` |
| `NotaContabila_Valori` | Nota contabilă a lunii | există | `notecontabile_valori_listare` → #48; nou PDF / Excel notă |
| `persoane_plecari` | Lista plecărilor | nefolosit în programul vechi | doar `plecari_persoane` (nefolosită) |
| `planificare_concedii` | Planificarea concediilor | lipsește | `planificare_concedii` → #124 |
| `PlanificareConcediiOdihna` | Planificarea CO | lipsește | `planificareconcedii_raport` → #62 |
| `pontaj` | Formularul de pontaj | există | `pontaj` → #97; nou `Documente/FoaiePrezenta.cs` |
| `prezenta_rezidenti` | Prezența rezidenților | nefolosit în programul vechi | doar `prezenta_rezidenti` (nefolosită) |
| `prima_2lasuta` | Borderou primă 2% | lipsește (fără obiect) | `list_prima_2_la_suta` → 1.6 |
| `prima_2lasuta_gomoiu` | Borderou primă 2% (alt format) | lipsește (fără obiect) | `list_prima_2_la_suta` → 1.6 |
| `prima_sal13` | Borderou al 13-lea salariu | lipsește (fără obiect) | `list_sal13` → 1.6 |
| `prima_sal13_gomoiu` | Borderou al 13-lea salariu (alt format) | lipsește (fără obiect) | `list_sal13` → 1.6 |
| `prima_stabilitate` | Borderou primă de stabilitate | lipsește (fără obiect) | `list_prima` → 1.6 |
| `prima_stabilitate_gomoiu` | Primă de stabilitate (alt format) | lipsește (fără obiect) | `list_prima` → 1.6 |
| `prima_stabilitate_gomoiu_c` | Primă de stabilitate, centralizat | lipsește (fără obiect) | `list_prima` → 1.6 |
| `prima_stabilitate_gomoiu_c_sf` | idem, pe surse | lipsește (fără obiect) | `list_prima` (nume alcătuit în cod; nesigur) → 1.6 |
| `prima_stabilitate_gomoiu_sf` | idem, pe surse | lipsește (fără obiect) | `list_prima` (nesigur) → 1.6 |
| `prima_stabilitate_gomoiu_sfpg` | idem, pagină nouă | lipsește (fără obiect) | `list_prima` (nesigur) → 1.6 |
| `prima_stabilitate_gomoiupg` | idem, pagină nouă | lipsește (fără obiect) | `list_prima` (nesigur) → 1.6 |
| `rap_indexari` | Lista unei indexări | lipsește | `rap_indexari` → #123 |
| `rap_indexari_1` | Lista indexării (variantă) | nefolosit în programul vechi | netipărit de nicio fereastră |
| `Raport_S1` | Raport lunar S1 | lipsește | `rap_s1` → #129 |
| `Raport_S1_Trim` | Raport trimestrial S1 | lipsește | `rap_s1_trim` → #130 |
| `Raport_S1_Trim_Angajati` | Angajații din S1 | lipsește | `rap_s1_angajati`, `rap_s1_trim_angajati` → #129, #130 |
| `Rec_Retineri` | Recapitulația reținerilor | există | `rap_rec_retineri` → #77; nou `/liste?lista=retineri&centralizat=true` |
| `recap_posta` | Recapitulație poștă | nefolosit în programul vechi | doar `rap_recap_posta` (nefolosită) |
| `recapit` | Recapitulație veche | nefolosit în programul vechi | netipărit de nicio fereastră |
| `recapit1` | Recapitulație veche | nefolosit în programul vechi | netipărit de nicio fereastră |
| `Recapitulatie` | Recapitulația salariilor | există | `rap_recapitulatie` → #76; nou `Documente/Recapitulatie.cs` |
| `Recapitulatie_Gomoiu` | Recapitulația, formatul altui spital | există | `rap_recapitulatie`, `rap_rec_retineri` → #76 |
| `Recapitulatie_Trezorerie` | Situație recapitulativă, Anexa 3 (trezorerie) | lipsește | `rap_recapitulatie` → #76 – **lipsește, importantă** |
| `recbanca` | Recapitulație bancă (primărie) | nefolosit în programul vechi | doar `seltip` (nefolosită) |
| `recbanca1` | Recapitulație bancă (variantă) | nefolosit în programul vechi | netipărit de nicio fereastră |
| `recbanca_old20050208` | Copie veche | vechi / de test (ignorat) | – |
| `recbanca_rol` | Recapitulație bancă ROL | nefolosit în programul vechi | doar `seltip` (nefolosită) |
| `recbanca_RON` | Recapitulație bancă RON | nefolosit în programul vechi | netipărit de nicio fereastră |
| `restplata` | Rest de plată | nefolosit în programul vechi | netipărit de nicio fereastră |
| `restplata1` | Rest de plată (variantă) | nefolosit în programul vechi | netipărit de nicio fereastră |
| `restplatac` | Rest de plată, centralizat | nefolosit în programul vechi | doar `restplata` (nefolosită) |
| `restplatac_rol` | Rest de plată ROL | nefolosit în programul vechi | netipărit de nicio fereastră |
| `restplatad` | Rest de plată, detaliat | nefolosit în programul vechi | doar `restplata` (nefolosită) |
| `restplatad_rol` | Rest de plată ROL | nefolosit în programul vechi | netipărit de nicio fereastră |
| `retinere_dentisti` | Rețineri colegii | nefolosit în programul vechi | doar `retineri_colegii` (nefolosită) |
| `retineri` | Rețineri (vechi) | nefolosit în programul vechi | netipărit de nicio fereastră |
| `retineri2` | Rețineri (vechi) | nefolosit în programul vechi | netipărit de nicio fereastră |
| `retineri3` | Rețineri (primărie) | nefolosit în programul vechi | doar `seltip` (nefolosită) |
| `retineri_car` | Rețineri CAR pe secție | nefolosit în programul vechi | doar `retineri_car` (nefolosită); ține de #67 |
| `Retineri_Sindicat` | Rețineri sindicat (vechi) | nefolosit în programul vechi | doar `retineri_sindicat` (nefolosită) |
| `retineri_sindicat_g` | Cotizații sindicat pe gestiuni | există | `retineri_sindicat_paul` → #100 |
| `retineric` | Centralizator rețineri | există | `centralizatorretineri` → #98 |
| `retineriD` | Rețineri detaliat | există | `centralizatorretineri` → #98; nou `/liste?lista=retineri` |
| `Sectii_Angajati` | Număr angajați pe secții | există | `rap_angajati_sectii` → #94; nou `/liste?lista=personal` |
| `Sectii_Bugete_Programe` | Bugete și programe pe secții | parțial | `notecontabile_sectii` → #46 |
| `situatie_concedii` | Situația concediilor efectuate | nefolosit în programul vechi | doar `situatie_concedii` (nefolosită) |
| `SporuriC` | Centralizator sporuri | există | `centralizatorsporuri` → #99; nou `/liste?lista=sporuri` |
| `Sporurid` | Sporuri detaliat | există | `centralizatorsporuri` → #99 |
| `stat1` | Stat vechi | nefolosit în programul vechi | netipărit de nicio fereastră |
| `stat1_a3` | Stat vechi A3 | nefolosit în programul vechi | netipărit de nicio fereastră |
| `stat2_a3` | Stat vechi A3 | nefolosit în programul vechi | netipărit de nicio fereastră |
| `stat3_a3` | Stat vechi A3 | nefolosit în programul vechi | netipărit de nicio fereastră |
| `Stat_Functii_M1` | Stat de funcții M1 | lipsește | `rap_statfunctii_m1` → #87 |
| `Stat_Functii_M2` | Stat de funcții M2 | lipsește | `rap_statfunctii_m2` → #88 |
| `Stat_Functii_M3` | Stat de funcții M3 | lipsește | `rap_statfunctii_m3` → #89 |
| `Stat_Salarii` | Stat de salarii (variantă) | nefolosit în programul vechi | netipărit de nicio fereastră |
| `stat_salarii_a4` | Statul de plată (format 1) | parțial | `rap_state` → #73; nou `Documente/StatPlataPdf.cs` |
| `Stat_Salarii_burghele` | Stat de plată, format 3 | parțial | `rap_state` → #73 |
| `Stat_Salarii_gomoiu` | Stat de plată, format 2 | parțial | `rap_state` → #73 |
| `stat_salarii_numerar` | Stat pentru plata în numerar | lipsește | `rap_state` → #73 (statul de numerar lipsește) |
| `Stat_Salarii_Paulescu` | Stat de plată, format 4 | parțial | `rap_state`, `rap_state_multilunar` → #73, #74 |
| `statavans` | Stat de avans | lipsește | `statavans` → #104 |
| `statavansco` | Stat de avans CO | lipsește | `statavans` → #104 |
| `StatIstoricC` | Centralizator 6 luni | lipsește | `centralizator` → #126 |
| `StatIstoricCS` | Centralizator 6 luni pe secții | lipsește | `centralizator` → #126 |
| `StatIstoricD` | Centralizator 6 luni detaliat | lipsește | `centralizator` → #126 |
| `statmic1` | Stat mic (vechi) | nefolosit în programul vechi | netipărit de nicio fereastră |
| `statmic2` | Stat mic (vechi) | nefolosit în programul vechi | netipărit de nicio fereastră |
| `statprimarie` | Stat (primărie) | nefolosit în programul vechi | doar `stat_plata` (nefolosită) |
| `statprimarie_old` | Copie veche | vechi / de test (ignorat) | – |
| `statprimarie_rol` | Stat în ROL | nefolosit în programul vechi | netipărit de nicio fereastră |
| `statprimariep` | Stat pensionari (primărie) | nefolosit în programul vechi | doar `stat_plata` (nefolosită) |
| `SumeAngajatiOg63_2023_a` | Indemnizații OG 42/2023 pe angajați | lipsește | `rap_sumeangajatiog63_2023` → #86 |
| `SumeAngajatiOg63_2023_c` | Indemnizații OG 42/2023 centralizat | lipsește | `rap_sumeangajatiog63_2023` → #86 |
| `SumeAngajatiOg63_2023_d` | Indemnizații OG 42/2023 detaliat | lipsește | `rap_sumeangajatiog63_2023` → #86 |
| `tichete_masa` | Tichete (vechi) | nefolosit în programul vechi | doar `tichete_masa` (nefolosită) |
| `tichete_masa_centralizat` | Tichete centralizat (vechi) | nefolosit în programul vechi | doar `tichete_masa` (nefolosită) |
| `tichete_masa_detaliat` | Tichete detaliat (vechi) | nefolosit în programul vechi | doar `tichete_masa` (nefolosită) |
| `tichete_masa_detaliat_sectie` | Tichete pe secție (vechi) | nefolosit în programul vechi | doar `tichete_masa` (nefolosită) |
| `vechimi` | Vechimi | nefolosit în programul vechi | netipărit de nicio fereastră |

**Numărătoare rapoarte (164):** există 21, parțial 16, lipsește 46, lipsește (fără obiect) 13, scos intenționat 1, vechi / de test (ignorat) 2, nefolosit în programul vechi 65.

---

## 4. Lipsește și contează (gravitate importantă sau critică)

Numerele sunt rândurile din secțiunea 1. Ordinea: întâi ce poate opri o lună, apoi ce se face lunar de mână.

| Nr. | Ce lipsește | Rânduri | Gravitate | De ce / ce trebuie aflat |
| --- | --- | --- | --- | --- |
| 1 | Statul de avans, fluturașii de avans, fișierul de bancă pentru avans, avansul de concediu de odihnă | #104, #107, `fp_co`, `expbancaavans` | **critică dacă spitalul plătește avans**; altfel minoră | Programul nou știe avansul doar ca reținere; nu are documentul de plată. De aflat de la spital înainte de rularea în paralel |
| 2 | Declarația M500 (și L153) | #113, #111, #21 | importantă; **critică dacă M500 se depune încă lunar** | Nimeni nu a verificat dacă se mai cer (`docs/06-declaratii.md`: „de verificat”) |
| 3 | Bursa de rezidențiat: nu se poate da unui angajat nou; lista burselor pentru minister | 1.6, #80 | **critică pentru un spital cu rezidenți bursieri**; altfel fără efect | Câmpurile există în bază, dar le scrie numai importul. **Nu apare în niciun document** |
| 4 | „Situație recapitulativă privind plata salariilor” (Anexa nr. 3, pentru trezorerie) | #76 | importantă | Se depune la trezorerie la fiecare plată; azi s-ar completa de mână. **Nu apare în niciun document** |
| 5 | Nomenclatoare care nu se pot modifica din ecran: tipurile de gărzi (procent, formulă), concediile medicale (procente, cine plătește), plafonările de sporuri, regimurile de lucru, tipurile de concediu | #32, #13, #43, #25, #14 | importantă | O lege nouă sau un spital cu alte procente cere intervenție în bază / șablon nou. `docs/21` pomenește doar grila de vechime și plafonările |
| 6 | Plata pe card împărțită pe surse de finanțare; sursa de finanțare ca listă | #115, #34 | importantă | Recunoscut în `docs/21` (pct. 1–2) |
| 7 | Listele pentru creditori: rețineri cu comisioane, pensii alimentare cu destinatar, borderoul mandatelor poștale, CAR | #67, #82 | importantă | Se trimit lunar; așteaptă întrebarea 41 |
| 8 | Veniturile unui angajat pe mai multe luni (adeverințe pentru bancă, șomaj, pensie); centralizatorul pe 6 luni | #125–#127 | importantă | Cerute des; în paralel se pot scoate din programul vechi, după aceea nu. Lunile importate nu se pot vedea ca fluturași |
| 9 | Lista indemnizațiilor din OUG 63/2023 (OG 42/2023) pentru decontare | #86 | importantă | Calculul există, documentul nu; recunoscut în `docs/21` (pct. 5) |
| 10 | Statul de funcții (3 machete) și numărul de posturi pe secție; structura de personal | #87–#89, #6 | importantă | Așteaptă întrebarea 42 |
| 11 | Centralizatorul de cheltuieli și centralizatorul de salarii | #78, #79 | importantă | Așteaptă întrebarea 42 |
| 12 | Raportările S1 (lunar, trimestrial, formularul INS, „contabilitate tip S1”) | #129–#132, #36–#37 | importantă | Raportări lunare; așteaptă întrebarea 42 |
| 13 | Situația pe articole bugetare; programul (bugetar) pe secție | #133–#134, #83, #46, #38–#39 | importantă pentru contabilitate | Nota contabilă are articolul pe rând, dar nu există situația ca document |
| 14 | Planificarea concediilor de odihnă și soldul de zile | #62–#66, #124 | importantă | Soldul se cere la compensarea CO la plecare; așteaptă întrebarea 42 |
| 15 | Operațiile pentru mai mulți angajați odată (primă ca procent, sporul secției, sursa de finanțare, anulări) | #54, 1.6 | importantă (dacă se folosesc) | Recunoscut în `docs/21` (pct. 3) |
| 16 | Datele locului de muncă: ierarhie, spor, CO suplimentar | #6 | importantă | Parțial recunoscut în `docs/21` (pct. 2) |

Lipsuri minore (fără efect asupra plății și declarațiilor): drepturi pe meniu, grupe de secții / funcții, studii, profesii, lista pe grupe
de vârstă, fișele de evaluare, contractul tipărit, cererea de concediu, lista indexărilor, lista normei de hrană, tichetele,
tipărirea statului și a fluturașilor doar pe o secție, statul pentru plata în numerar, S2, „salarii nete MS”, influențele financiare.

## 5. Documentele proiectului față de cod

### 5.1 Ce spun `docs/05` și `docs/21` că există – și am găsit în cod

- `docs/05-meniu-si-ecrane.md` nu spune nimic despre programul nou: e doar lista meniului vechi. Are însă **greșeli de
  structură**: titlurile de submeniu („Configurare sporuri SARS-CoV-2”, „Plafonări”, „Sume compensatorii”, „Planificare
  concedii odihnă”, „Stat funcții”, „Concedii medicale” ș.a.) apar ca meniuri principale și „înghit” opțiunile care urmează
  (ex. „Parametri lunari … Ore concediu obligatoriu” apar sub „Configurare sporuri SARS-CoV-2”); la „Centralizator salarii”
  scrie `If Year(dDataInceput) >= 2018` în loc de cele două ferestre. Nu se poate folosi ca hartă a meniului fără originalul.
- `docs/21-test-complet.md`, „Toate documentele lunii se fac”: stat de plată (PDF, Excel), fluturași, recapitulație, notă
  contabilă, liste lunare (13 liste, toate în `ListeLunare.Tipuri`), D112, D100, plata pe card – **toate au ecran și adresă
  în cod**. Nu am găsit nicio afirmație de existență falsă în cele două documente.
- Afirmațiile din `docs/21` despre lipsuri pe care le-am verificat și sunt adevărate: mandatul poștal se importă și nu se
  folosește; grila de vechime și plafonările nu au ecran; există doar 4 roluri fixe; din operațiile în masă există doar
  indexarea și verificarea încadrării; sursa de finanțare e text liber.

### 5.2 Ce nu se poate verifica prin citirea codului

- Cifrele din `docs/21` (292 din 295 de angajați identici, import în 15 secunde, D112 trecută prin DUKIntegrator) – cer rulare.
- `docs/06-declaratii.md`: „programul vechi a făcut D205 ultima dată pentru 2015” – ține de date, nu de cod.

### 5.3 Lipsuri pe care niciun document nu le pomenește

1. **Situația recapitulativă pentru trezorerie (Anexa nr. 3)** – a doua formă de listare din recapitulația veche (#76).
2. **Bursa de rezidențiat nu se poate atribui din ecran** (tipul bursei, codul de rezident, anul de studiu) – `docs/21` cere
   doar „lista bursierilor”.
3. **Tipurile de gărzi, concediile medicale, regimurile de lucru, tipurile de concediu și gradele de handicap sunt doar de
   citit** (și arată numai denumirea) – `docs/21` pct. 4 vorbește doar de grila de vechime și de plafonări.
4. Programul bugetar pe secție din nota contabilă veche (`notecontabile_sectii`, #46) și gestiunile pe secții (#39).
5. Numărul de posturi, ierarhia secțiilor și zilele de CO suplimentar ale secției (#6) – `docs/21` pct. 2 numește doar sporul
   secției, gestiunea și sursa.
6. Statul și fluturașii nu se pot tipări pe o singură secție; nu există stat pentru plata în numerar (#73, #75).
7. Listele mărunte: CAS / CASS de unitate la salariul minim (#84), centralizatorul pe secții „institut” (#81), influențele
   financiare (#85), norma de hrană (#70), lista indexărilor (#123), concediile pe an (#71), cererea de concediu, numărul de
   salariați și de ore, studiile angajatului, structura de personal.
8. Comisionul al doilea și lista pensiilor alimentare cu destinatarul (#67).

### 5.4 Documente rămase în urmă

- `docs/10-intrebari-pentru-specialist.md`, întrebarea 24: scrie că verificarea salariului de încadrare „nu e încă în
  programul nou”; între timp există `/angajati/incadrare` (față de salariul funcției pe gradații; nu și față de salariul
  maxim al funcției, care nu are câmp).
- `docs/21`, „Cum s-a testat”: „lista meniului vechi, intrare cu intrare” – lista de lipsuri care urmează nu acoperă toate
  intrările (vezi 5.3); e un rezumat, nu o matrice.
- `docs/21`, „De confirmat că nu mai trebuie”: „motivele de suspendare” din meniu sunt de fapt „motive de suspendare a
  dosarelor” (modulul de dosare ale însoțitorilor, nefolosit la spital) – concluzia e bună, dar nu are legătură cu
  suspendarea contractelor de muncă.

## 6. Rezumat în cifre

| Lista | Total | există | parțial | lipsește | lipsește (fără obiect) | scos intenționat | vechi / de test | nefolosit în programul vechi |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Opțiuni de meniu | 137 | 42 | 29 | 48 | 15 | 3 | – | – |
| Ferestre | 302 | 72 | 47 | 79 | 27 | 5 | 14 | 58 |
| Rapoarte | 164 | 21 | 16 | 46 | 13 | 1 | 2 | 65 |

- Din cele 48 de opțiuni de meniu care lipsesc cu totul, aproximativ 30 sunt rapoarte și raportări (stat de funcții, S1, S2,
  centralizatoare, istoric, articole bugetare, planificarea concediilor), 2 sunt declarații (L153, M500), iar restul sunt
  nomenclatoare mărunte și operații în masă.
- Din cele 29 „parțial”, aproximativ 9 sunt nomenclatoare care se văd, dar nu se pot schimba, sau care nu au ecran deși calculul le
  folosește.
- „Scos intenționat” cu motiv scris: ajutorul de deces (`docs/10`, întrebarea 43), D205 și exportul FNUASS (`docs/06`).
  Celelalte 15 opțiuni fără obiect (al 13-lea salariu, sumele compensatorii 2018, salariile din 2009, Legea 118/2010, fișele
  fiscale, exporturile CAS și șomaj, orele de concediu obligatoriu, sporurile COVID) **nu au o hotărâre scrisă**; `docs/21`
  le ține la „de confirmat că nu mai trebuie”.

## 7. Limitele acestei verificări

- Numai citire de cod; nimic rulat. „Există” = ecran + adresă în API găsite, nu „dă aceleași sume”.
- Cine deschide fiecare fereastră veche a fost stabilit prin căutarea `DO FORM` / `REPORT FORM` / `LABEL FORM`; ferestrele
  deschise printr-un nume alcătuit în cod au fost urmărite unde le-am văzut (`rap_posta`, `fispers` „Operații” / „Listări”),
  dar pot exista și altele. La rapoartele „Gomoiu” ale primei de stabilitate numele e alcătuit în cod și atribuirea e nesigură.
- Pe sărite: perechea fiecărei setări vechi (#10), conținutul rând cu rând al recapitulației și al notei contabile (#49, #76),
  bifele din fișa veche fără pereche evidentă (1.6, ultimul rând).
- Dacă un raport vechi „se mai folosește” la spital nu se poate afla din cod: gravitățile de la rapoarte presupun că da, până
  la răspunsul la întrebările 41–42.
