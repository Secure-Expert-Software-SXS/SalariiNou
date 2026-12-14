# Audit independent al programului SalariiNou (decembrie 2026)

Auditul s-a făcut pe o copie a proiectului (commit `885ed65`, 14 decembrie 2026), de cineva care nu a scris programul.
Tot ce scrie în documentația proiectului („verificat”, „gata”) a fost tratat ca neverificat până la proba contrarie.

## 1. Rezumat (pentru cine nu e programator)

### Verdictul

**Încă nu. Programul nu e pregătit să meargă la primul spital, nici măcar pentru rularea în paralel.** Nu e departe:
partea grea (calculul obișnuit al salariului) este făcută bine și e verificată serios. Dar am găsit câteva greșeli care
ar strica lucrul chiar din prima lună și pe care oamenii de la salarizare le-ar lovi singuri, fără să știe ce să facă.
După ce se repară lista scurtă de mai jos și se lămuresc câteva întrebări cu un specialist în salarizare, rularea în
paralel poate începe.

### Ce este bine (și am verificat eu, nu am luat de bun)

- Programul se construiește curat și **toate cele 506 teste automate trec** (unul singur e sărit: măsurarea vitezei, care
  se pornește separat; am pornit-o și trece).
- **Comparația cu programul vechi e adevărată**: din 295 de angajați activi (septembrie 2026, date pseudonimizate), 292 ies
  la leu ca în programul vechi, iar 3 au diferențe mici, explicate și corecte (1 leu, 6 lei și o cotizație de sindicat).
- Declarațiile **D112 și D100 trec prin programul oficial ANAF** (DUKIntegrator).
- **Un spital nu poate ajunge la datele altui spital**: am încercat pe programul pornit, cu conturi din spitale diferite,
  și toate încercările au fost refuzate. Nici un administrator de spital nu se poate face singur super-admin.
- În istoricul proiectului (toate cele 104 salvări) **nu există parole, chei sau date reale**.
- **Viteza e bună**: la un spital de 1.180 de angajați, calculul lunii durează 1,4 secunde, statul de plată în PDF 1,2
  secunde (aceleași cifre ca în documentație).
- Am stricat intenționat 17 reguli de calcul ca să văd dacă testele observă: **14 au fost prinse**, 3 nu (vezi 4.9).
- CNP-urile sunt criptate corect, copiile de siguranță sunt criptate și bine gândite, mesajele de pe ecran sunt în
  general pe înțelesul unui contabil.

### Primele 10 lucruri de reparat (în această ordine)

1. **Câmpul „Ore absente” din pontaj scade zile, nu ore.** Cine scrie 8 ore de absență (o zi) pierde 8 zile de salariu.
   Probat pe ecran: la un salariu de 6.640 lei, omul a rămas cu 3.984 lei salariu de bază în loc de 6.308 lei. (C1)
2. **Declarația D112 a unei luni închise nu se mai poate descărca dacă, după închidere, se schimbă ceva în fișa unui
   angajat** (de exemplu i se scoate un copil din întreținere). D112 se depune tocmai după închiderea lunii, deci asta
   se va întâmpla des. Probat pe programul pornit. (C2)
3. **Luna se poate închide deși calculul a semnalat o „problemă gravă”** (un medic cu gărzile ieșite 0 lei). După
   închidere nu mai e nimic de făcut: D112 a lunii rămâne blocată. Probat. (C3) Invers, **închiderea se blochează în
   fiecare lună** când cineva trece la o tranșă nouă de vechime, iar mesajul nu spune cum se repară. (C6)
4. **Pensionarii cu timp parțial**: programul vechi îi scutea de „baza minimă” de CAS/CASS, cel nou nu. La un medic
   pensionar cu jumătate de normă și 2.000 lei, spitalul ar plăti în plus 531 lei CAS și 213 lei CASS pe lună și ar
   declara greșit în D112. (C4)
5. **Impozit reținut pe indemnizații scutite prin lege**: concediul pentru copil bolnav și cel de risc maternal sunt
   impozitate (248 lei reținuți în plus la o indemnizație de 4.400 lei). Lipsesc și câteva tipuri de concediu medical,
   iar altele blochează închiderea lunii. (I1, L3)
6. **Când salariul se schimbă în cursul lunii**, pontajul introdus înainte pe toată luna (absențe, ore de noapte) e
   ignorat fără niciun mesaj; unele sume fixe intră de două ori în venit; orele de noapte ale celui angajat la mijlocul
   lunii se plătesc aproape dublu (229 lei în loc de 125). (I4, I5, I7)
7. **Două câmpuri de pe ecran nu fac nimic**: „diferența de impozit” scrisă de mână și indemnizația de conducere „în sumă
   fixă” (omul primește 0 lei, fără niciun avertisment). (I8, I9)
8. **Securitate**: un singur mesaj trimis de orice cont de salarizare oprește programul pentru toate spitalele (probat);
   un cont blocat de administrator rămâne cu sesiunea deschisă (probat: după 8 minute încă vedea datele); contul „doar
   consultare” vede CNP-uri, conturi bancare și diagnostice. (S1, S2, S3)
9. **Cheile de criptare nu sunt salvate obligatoriu în afara serverului.** Dacă discul serverului cedează și nimeni n-a
   copiat cheile pe un stick, se pierd fie toate copiile de siguranță, fie toate CNP-urile. Iar instalarea pe un server
   adevărat n-a fost încă probată niciodată de la cap la coadă. (C5, R8)
10. **De lămurit cu un specialist și cu spitalul, înainte de pornire**: la ce salariu se plătesc gărzile în 2026 și cu ce
    procente; limita legală a popririlor (azi programul nu are niciuna); dacă spitalul plătește avans (nu există stat de
    avans), dacă mai depune M500 / L153 și ce raportări lunare îi trebuie din cele care lipsesc. (cap. 6 și 3)

### Câte probleme sunt

| Gravitate | Câte | Ce înseamnă |
| --- | ---: | --- |
| Critică | 6 | Strică banii, declarația sau închiderea lunii la o folosire obișnuită, ori poate duce la pierderea datelor |
| Importantă | circa 80 | Bani greșiți în situații mai rare, o slăbiciune de securitate sau de instalare, un ecran care încurcă; plus 16 funcții lipsă față de programul vechi (cap. 3) |
| De confirmat cu specialistul | 3 | Valori din șablon pe care nu le-am putut verifica în lege; una (gărzile) e cu bani mulți |
| Minoră | circa 60 | Comoditate, formulări, cazuri foarte rare; cele mai multe sunt doar în anexe |

Multe dintre greșelile de calcul găsite **există și în programul vechi** (au fost copiate odată cu el, ca să iasă
comparația la leu). Nu sunt mai rele decât ce are spitalul azi, dar nici nu trebuie duse mai departe fără o hotărâre.

## 2. Cum s-a lucrat

| Nr. | Etapă | Cum | Stare |
| --- | --- | --- | --- |
| 0 | Construire, toate testele, testele golden, DUKIntegrator, biblioteci | rulat de audit | gata |
| 1 | Paritate cu programul vechi: 137 de opțiuni de meniu, 302 ferestre, 164 de rapoarte, 120 de setări, calculul pas cu pas | citire de cod, rând cu rând | gata |
| 2 | Legea din 2026 | citirea actelor (unde au putut fi găsite) + cod | gata, cu limite (cap. 5) |
| 3 | Cazuri-limită | 23 de teste noi, scrise de audit, rulate | gata |
| 4 | Declarații și exporturi | citire de cod + probe pe programul pornit | gata |
| 5 | Securitate | citire de cod + încercări pe programul pornit | gata |
| 6 | Instalare, actualizare, copii de siguranță | citire de cod și de scripturi (nu s-a putut instala pe un server) | gata, cu limite |
| 7 | Robustețe, lucru simultan, viteză | citire de cod; viteza măsurată | gata, cu limite |
| 8 | Calitatea testelor | 18 reguli stricate intenționat, pe rând | gata |
| 9 | Interfața | citire de cod + parcurgerea câtorva ecrane | gata, cu limite |
| 10 | Documentația față de cod | citire | gata |

**Cum citești „Verificat”** la fiecare problemă: **rulat** = am scris un test sau am rulat programul și am văzut
rezultatul; **pe viu** = încercat pe programul pornit, cu date inventate; **citit** = se vede în cod (și, unde e cazul,
în codul vechi), dar nu a fost rulat; **de confirmat** = bănuială întemeiată, care cere un răspuns din lege sau de la
specialist.

Reguli respectate: nu s-a făcut push și nu s-a atins legătura cu GitHub; nu s-a scris în bazele de dezvoltare (testele
și probele au folosit baze separate, cu numele `salarii_audit…` și `salarii_audmut…`); cheile CNP existente au fost
folosite doar la citire (probele au avut chei proprii, într-un dosar temporar); s-au folosit doar datele pseudonimizate;
datele reale nu au fost deschise. Regulile stricate intenționat au fost stricate într-o copie separată, nu în proiect.

**Ce a adăugat auditul în copia proiectului** (nimic altceva nu a fost schimbat):
- `docs/20-audit.md` (acest raport) și `docs/20-audit-anexe/` (foile de lucru, cu toate amănuntele);
- `tests/Salarii.Teste/Audit/AuditCazuriLimitaTeste.cs` și `AuditCalculTeste.cs`: 23 de teste care spun ce cere legea
  sau bunul-simț; **14 dintre ele pică** și fiecare e o problemă din raport. Se rulează cu
  `dotnet test --project tests/Salarii.Teste --filter-class "*Audit*"`. Când se repară o problemă, testul ei trebuie să treacă.
  **Atenție:** cu aceste fișiere în proiect, rularea tuturor testelor arată 14 teste picate; e voit (fără ele, toate
  cele 506 trec);
- pentru probele pe viu, o intrare „audit” în `.claude/launch.json`; a fost scoasă la sfârșit.

### Rezultatele rulărilor

| Ce | Rezultat |
| --- | --- |
| `dotnet build SalariiNou.slnx` | reușit, 0 avertismente |
| Toate testele (bază separată, cu DUKIntegrator) | 506: 505 trecute, 0 picate, 1 sărit (viteza) |
| Testele golden | 295 comparați: 292 la fel, 3 explicați, 0 de verificat; plus 6 diferențe explicate la baza minimă CAS/CASS |
| D112 și D100 prin DUKIntegrator | trec |
| Biblioteci cu vulnerabilități cunoscute (.NET și npm) | niciuna; PDFsharp e ținut la 6.2.4 din motive de licență (nu va mai primi reparații) |
| Viteza la 1.180 de angajați | calcul 1,4 s; stat PDF 1,2 s; fluturași 1,7 s; D112 0,9 s; import 34 s (`docs/20-audit-anexe/viteza-masurata.txt`) |
| Testele de audit | 23: 9 trec, 14 pică (fiecare e o problemă de mai jos) |

## 3. Matricea de paritate cu programul vechi

Matricea completă, **câte un rând pentru fiecare opțiune de meniu, fiecare fereastră și fiecare raport** (603 rânduri, cu
fișierul vechi, ce făcea, unde e în programul nou și ce lipsește), este în
[`docs/20-audit-anexe/01-paritate.md`](20-audit-anexe/01-paritate.md). Aici e rezumatul.

„Există” înseamnă că ecranul și adresa din program există în cod; corectitudinea sumelor e în capitolul 4.
„Lipsește (fără obiect)” = funcție veche legată de o lege care nu mai există, dar pentru care nu am găsit o hotărâre scrisă.

| Lista | Total | există | parțial | lipsește | lipsește (fără obiect) | scos intenționat | vechi / de test | nefolosit în programul vechi |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Opțiuni de meniu | 137 | 42 | 29 | 48 | 15 | 3 | – | – |
| Ferestre | 302 | 72 | 47 | 79 | 27 | 5 | 14 | 58 |
| Rapoarte | 164 | 21 | 16 | 46 | 13 | 1 | 2 | 65 |

Măsura reală e meniul: **din 137 de opțiuni, 71 există întreg sau în parte, 48 lipsesc și contează mai mult sau mai puțin,
15 nu mai au obiect, 3 au fost scoase cu motiv scris** (ajutorul de deces, D205, exportul FNUASS; motivele sunt bune).
Cerința „toate funcționalitățile programului vechi” **nu e îndeplinită încă**.

### Pe grupe de meniu

| Grupă | Stare | Ce lipsește mai important |
| --- | --- | --- |
| Configurare (setări, parametrii lunii, utilizatori) | există | drepturile pe meniu (înlocuite de roluri) |
| Nomenclatoare | parțial | tipurile de gărzi, concediile medicale, regimurile de lucru, tipurile de concediu, gradele de handicap se văd doar ca denumire și **nu se pot modifica**; plafonările de sporuri și grila de vechime **nu au ecran deloc**, deși calculul le folosește; sursele de finanțare sunt text liber; locul de muncă nu are ierarhie, număr de posturi, sporul secției |
| Personal (fișa, pontaj, concedii, gărzi, rețineri, calcul) | există, cu lipsuri | bursa de rezidențiat nu se poate da unui angajat nou; operațiile pentru mai mulți angajați odată (prime, sporul secției); planificarea și soldul concediilor de odihnă; studii, profesie, structura de personal |
| Tipărire (stat, fluturași, recapitulație, liste) | parțial | statul de avans; „Situația recapitulativă” pentru trezorerie (Anexa 3); listele pentru creditori (comisioane, pensii alimentare cu destinatar, mandate poștale); lista burselor; lista indemnizațiilor OUG 63/2023; statul de funcții; centralizatoarele de cheltuieli și de salarii; articolele bugetare |
| Export (bănci, declarații) | parțial | plata pe card pe surse de finanțare și pe secții; plata avansului; L153; M500 |
| Istoric | lipsește în mare parte | veniturile unui angajat pe mai multe luni (adeverințe pentru bancă, șomaj, pensie); centralizatorul pe 6 luni |
| Raportări | lipsesc | S1 lunar și trimestrial, formularul INS, situația pe articole bugetare |

### Lipsuri care pot opri lucrul (de aflat de la spital înainte de pornire)

| Ce lipsește | Când e gravă |
| --- | --- |
| Statul de avans, fluturașii de avans, fișierul de bancă pentru avans | **critică dacă spitalul plătește avans** (programul știe avansul doar ca reținere) |
| M500 și L153 | **critică dacă M500 se mai depune lunar**; nimeni nu a verificat (`docs/06-declaratii.md`: „de verificat”) |
| Bursa de rezidențiat: nu se poate pune unui angajat nou, nu apare în nicio plată și în niciun document | **critică pentru un spital cu rezidenți bursieri** (`src/Salarii.Import/ImportEntitati.cs:596` e singurul loc care o scrie) |

### Calculul, pas cu pas

Motorul nou urmează programul vechi **linie cu linie**, în aceeași ordine și cu aceleași rotunjiri (verificat prin citirea
ambelor coduri: `legacy/forms/fispers.scx.txt` 8479–10381 și `legacy/progs/proced.prg.txt` față de `src/Salarii.Calcul/`).
Tabelele pașilor sunt în [`03-calcul-brut.md`](20-audit-anexe/03-calcul-brut.md) și
[`04-calcul-contributii.md`](20-audit-anexe/04-calcul-contributii.md). Banii sunt peste tot `decimal`, rotunjirea e cea
din FoxPro. Diferențele față de vechi: cele 14 greșeli cunoscute, reparate, plus **o diferență nedeclarată** (pensionarii,
C4). Greșelile vechi copiate fără să fie în lista de greșeli cunoscute sunt în capitolul 4 (I2, I4–I10).

### Setările (120 în programul vechi)

Amănunte în [`02-setari-si-greseli.md`](20-audit-anexe/02-setari-si-greseli.md). `docs/04-setari.md` e complet față de cod.

| Soarta setării | Câte |
| --- | ---: |
| Au echivalent cu nume în programul nou și sunt folosite la fel | 42 |
| Au echivalent, dar nu sunt folosite de nimic (144, „orele unei linii de gardă”) sau au un defect (78, baza orelor duble, I19) | 2 |
| Mutate în nomenclator / parametri legali (150, 158) | 2 |
| Rămase doar în tabelul vechi importat: scoase cu motiv evident | ~30 |
| Rămase doar în tabelul vechi importat: **fără niciun motiv scris** (formate de rapoarte, exporturi, operații în masă) | ~40 |
| Lipsă cu efect pe calcul: 60 (sporuri calculate „pe gărzi”), 138 (media concediului de odihnă din istoric) | 2 |
| Moarte și în programul vechi (8, 68, 73, 141, 159) | 5 |

### Greșelile cunoscute ale programului vechi (lista din `CLAUDE.md`)

Toate cele 14 au fost **confirmate în codul vechi** și sunt **tratate în codul nou**. Observații:

| Greșeala | Reparată în nou | Test care o păzește | Observație |
| --- | --- | --- | --- |
| Grila deducerii (0,12 și 0,07) | da | unitar | în datele golden nu există niciun angajat în acele tranșe |
| Trunchierea deducerii | păstrată, voit | unitar + golden | stricată intenționat: prinsă de 20 de teste |
| Setarea 79 ca expresie FoxPro | da (nume de câmp, nu cod) | unitar | – |
| Gărzile dublate la schimbarea salariului | da | unitar | niciun caz în datele golden; **sumele fixe au rămas dublate** (I7) |
| Sindicatul la salariul de acum 3 luni | da | unitar | testul golden acceptă **orice** diferență la acești angajați (T1) |
| Parolele doar „codate” | nu se migrează | – | corect |
| Baza minimă fără suma netaxabilă | da | unitar | stricată intenționat: prinsă |
| CAS pe concedii medicale rotunjit pe certificat; codul 04 cu CAS | da | **niciun test propriu** | stricată intenționat (04 cu CAS): **neprinsă** |
| D112: prima zi neplătită ca zi lucrată | da | unitar + golden | – |
| Sindicatul scăzut din impozit la orice contract | da | unitar | stricată intenționat: prinsă de 2 teste |
| D112: `B_sanatate`, `B_brutSalarii`, suspendații | da | unitar + golden | în vechi nu erau „mereu 0”, ci 0 doar la primul export al lunii |
| Suma netaxabilă în baza CAM | da | doar testul „spital gol” | stricată intenționat: prinsă de un singur test |
| Vărsământul pentru handicap, D100 | da | unitar + comparație | suma veche și cea nouă doar se afișează, nu se compară (firesc) |
| D112 secțiunea D (`Data_CMI`, D_5) | da | unitar + golden | – |

## 4. Problemele găsite

Fiecare problemă are: unde e în cod, ce se întâmplă concret, de ce e o problemă, cum se repară și cum a fost verificată
(vezi „Cum citești «Verificat»” în capitolul 2). Amănuntele complete, cu intrările de test, sunt în anexe.

### 4.1 Critice

#### C1. „Ore absente” din pontaj scade zile întregi, nu ore
- **Zona:** pontaj, calculul salariului de bază.
- **Unde:** `src/Salarii.Calcul/CalculSalariu.cs:344` (`p.Absente = os.OreAbsente + …`, folosit apoi ca număr de zile);
  eticheta „Ore absente” în `web/src/pagini/luna/Pontaj.tsx:27` și `PontajTuturor.tsx:39`; limita de 744 în
  `src/Salarii.Servicii/ServiciuLuna.cs:74`. În programul vechi coloana se numea „Zile Absente”
  (`legacy/forms/oreabsente.scx.txt:134`).
- **Ce se întâmplă:** marca 3 din spitalul de exersare, 6.640 lei, noiembrie 2026 (20 de zile lucrătoare). Am scris 8 la
  „Ore absente” (o zi lipsă). Rezultat: 12 zile lucrate și salariu de bază 3.984 lei, în loc de 19 zile și 6.308 lei.
  Omul pierde 2.324 lei brut. Cu 30 scris în câmp, zilele lucrate ies −8 și salariul de bază −2.400 lei, fără niciun mesaj
  (programul vechi avea mesaj: `fispers.scx.txt:8903–8909`).
- **De ce e critică:** eticheta spune ore, deci orice om de la salarizare va scrie ore. Greșeala e mare și tăcută.
- **Reparație:** eticheta „Zile absente”, limita = zilele lucrătoare ale perioadei, „nemotivate” cel mult cât totalul,
  iar motorul să refuze calculul (cu mesaj pe angajat) când zilele lucrate ies sub 0.
- **Verificat:** rulat (testele `Opt_ore_absente…` și `Mai_multe_absente_decat_zilele_lunii…` din `tests/Salarii.Teste/Audit/`) și pe viu, pe ecran.

#### C2. D112 a unei luni închise nu se mai poate descărca după o modificare obișnuită în fișa unui angajat
- **Zona:** D112, luni închise.
- **Unde:** `src/Salarii.Servicii/ServiciuD112.cs:141–146, 195–198, 237–245` (declarația unei luni închise se reface din
  datele **de acum**, nu din rezultatele păstrate la închidere); datele fără istoric sunt la
  `src/Salarii.Date/ConversieMotor.cs:351–361` (persoane în întreținere, pensionar, grad de handicap, casă de sănătate,
  tipul locului de muncă, sindicat).
- **Ce se întâmplă:** am închis noiembrie 2026 și am descărcat D112 (a mers). Apoi, lucrând în decembrie, am scos un copil
  din întreținerea unui angajat. D112 pe noiembrie n-a mai putut fi descărcată: „Luna e închisă, dar calculul de acum nu
  mai dă aceleași sume ca la închidere. Anunțați administratorul programului.” Există și varianta mai rea: dacă schimbarea
  nu atinge cele 5 sume care se compară (`ServiciuCalcul.cs:267–278`), declarația iese **altfel decât luna plătită, fără
  niciun semn** (aceasta din urmă e văzută doar în cod).
- **De ce e critică:** D112 se depune până pe 25 ale lunii următoare, adică exact când se lucrează deja în luna nouă și se
  schimbă fișe. Nu există nicio ieșire din program (luna închisă nu se redeschide).
- **Reparație:** la închidere, programul să păstreze, pe lângă rezultate, și datele de intrare ale lunii (sau direct cifrele
  D112); declarația lunii închise se face din ele. Rectificativa rămâne singurul drum care folosește date noi.
- **Verificat:** pe viu (prima parte); citit (a doua parte). Aceeași slăbiciune au D100 (`ServiciuD100.cs:90–93`), nota
  contabilă și recapitulația (D12, D13).

#### C3. Luna se poate închide cu o „problemă gravă” la calcul; după aceea D112 rămâne blocată
- **Zona:** închiderea lunii.
- **Unde:** `src/Salarii.Servicii/ServiciuInchidere.cs:33–35` (lista problemelor care opresc închiderea nu cuprinde
  `BazaLipsa`), față de `src/Salarii.Servicii/ServiciuCalcul.cs:282` (unde aceeași problemă e socotită gravă).
- **Ce se întâmplă:** marca 9 din spitalul de exersare (medic cu gărzi, fără „salariul din martie 2018”). Ecranul de calcul
  spune „Unul nu se poate calcula”, dar tot acolo scrie 28 calculați, 0 necalculați; gărzile lui ies 0 lei. Verificarea
  dinaintea închiderii spune că luna se poate închide, fără nicio problemă. Am închis-o. Apoi D112 pe acea lună a fost
  refuzată („Declarația pe 11.2026 are 1 greșeală…”), iar luna nu se mai poate redeschide.
- **De ce e critică:** un medic neplătit pentru gărzi și o declarație care nu se mai poate depune, fără drum înapoi.
- **Reparație:** închiderea să oprească la orice problemă marcată gravă (o singură regulă, folosită în ambele locuri);
  mesajele de pe ecranul de calcul să spună același lucru; un drum de redeschidere a ultimei luni închise, cu drept
  special și trecut în jurnal (vezi R7).
- **Verificat:** pe viu.

#### C4. Pensionarii cu timp parțial nu mai sunt scutiți de „baza minimă” de CAS și CASS
- **Zona:** contribuțiile spitalului, D112.
- **Unde:** `src/Salarii.Date/ConversieMotor.cs:356–357` și `src/Salarii.Import/ConversieCalcul.cs:185–186` (scutirea se
  dă doar celor cu handicap); `src/Salarii.Calcul/CalculSalariu.Contributii.cs:71` (la „pensionar” se anulează doar
  șomajul). Programul vechi: `legacy/forms/fispers.scx.txt:9689–9692` (`If fp.Pensionar` → scutit de amândouă).
- **Ce se întâmplă:** pensionar cu 4 ore și 2.000 lei: programul pune pe seama spitalului 531 lei CAS și 213 lei CASS
  „la diferența până la salariul minim”. Legea îi exceptează pe pensionari (Codul fiscal art. 146 alin. 5^7); trebuia 0.
- **De ce e critică:** bani plătiți nedatorat în fiecare lună, la fiecare medic pensionar cu fracțiune de normă (situație
  obișnuită în spitale), și D112 greșită. E **singura diferență față de programul vechi care nu e trecută nicăieri** și
  testul golden n-o vede, fiindcă în datele de test nu e niciun astfel de om.
- **Reparație:** pensionarul (și celelalte excepții din lege: elevi/studenți până la 26 de ani, cei cu handicap, cei care
  cumulat trec de salariul minim) să fie exceptat de program, cu motivul corect în D112 (azi motivul e mereu „5”,
  `src/Salarii.Calcul/D112/CalculD112.cs:29, 84`). De confirmat cu specialistul care pensionari (toți sau doar limita de vârstă).
- **Verificat:** rulat (testul `Pensionarul_cu_timp_partial…`) și citit în ambele coduri.

#### C5. Cheile de criptare nu sunt salvate obligatoriu în afara serverului
- **Zona:** instalare, copii de siguranță.
- **Unde:** `tools/instalare/Instaleaza.ps1:57` (copiile stau implicit pe același disc, lângă chei);
  `src/Salarii.Catalog/ServiciuSpitale.cs:70` (cheia CNP a spitalului se creează abia la „Spital nou”, după ce mesajul
  de la instalare despre chei a trecut); `src/Salarii.Catalog/Copii/CriptareCopie.cs:31–42` (dacă lipsește cheia copiilor,
  se face una nouă, în tăcere, și copiile vechi nu se mai pot deschide).
- **Ce se întâmplă:** copiile de siguranță nu cuprind cheile (corect), dar nimic nu obligă și nu verifică salvarea cheilor
  în alt loc. Dacă discul serverului se strică și cheile erau doar acolo: fără cheia copiilor nu se mai deschide nicio
  copie; fără cheia CNP, toate CNP-urile din bază sunt de necitit, pentru totdeauna.
- **De ce e critică:** e singurul drum prin care un spital poate pierde definitiv date, și depinde de un pas pe care IT-ul
  spitalului îl poate sări ușor.
- **Reparație:** instalarea și „Spital nou” să ceară un loc din afara serverului pentru chei și să verifice că s-au copiat;
  avertisment permanent până atunci; cheia copiilor să nu se refacă niciodată singură dacă există deja copii.
- **Verificat:** citit (scripturile și codul); nu s-a putut proba pe un server.

#### C6. Închiderea lunii se blochează de fiecare dată când cineva trece la o tranșă nouă de vechime
- **Zona:** închiderea lunii, interfață.
- **Unde:** `src/Salarii.Servicii/ServiciuInchidere.cs:33–35` (problema „Gradație” oprește închiderea); mesajul la
  `src/Salarii.Calcul/CalculLuna.cs:88–97`; fișa angajatului nu are câmp pentru gradație (`web/src/pagini/fisa/campuri.tsx`).
  Recunoscut în `docs/21-test-complet.md:66–73` ca „de hotărât”.
- **Ce se întâmplă:** mesajul spune „Pentru N ani vechime, gradația ar trebui să fie X, nu Y” și luna nu se închide.
  Singura ieșire e să salvezi din nou încadrarea omului, neschimbată, de la 1 ale lunii, lucru care nu scrie nicăieri.
  La testul complet al proiectului au fost 3 oameni din circa 300 într-o singură lună; la 1.100 de angajați se întâmplă
  în fiecare lună. În plus, salariul nu crește odată cu gradația (programul vechi le făcea singur, setările 83 și 85).
- **De ce e critică:** oprește operația de la sfârșitul lunii la un om care nu are de unde ști reparația.
- **Reparație:** programul să propună singur gradația și salariul nou (cu confirmare) la închiderea lunii sau din lista
  de probleme, printr-un buton; până atunci, mesajul să spună pașii.
- **Verificat:** citit; recunoscut de documentația proiectului.

### 4.2 Calculul salariului (importante)

| Nr. | Unde | Ce se întâmplă (exemplu) | De ce e o problemă | Reparație | Verificat |
| --- | --- | --- | --- | --- | --- |
| I1 | `src/Salarii.Calcul/CalculSalariu.Contributii.cs:35–38, 189` | Doar concediul de maternitate (cod 08) e scos din baza impozitului. La codurile 09 (copil bolnav) și 15 (risc maternal), pentru o indemnizație de 4.400 lei se rețin 248 lei impozit. La fel 91 și 17. | Codul fiscal art. 62 lit. c) le scutește (de confirmat cu specialistul). Bani luați pe nedrept angajatului. | Lista codurilor scutite să fie o proprietate a tipului de concediu medical, cu perioadă. | rulat (2 teste); legea: citită în sursă secundară |
| I2 | `CalculSalariu.Contributii.cs:97–114, 143–160` | Două contracte de 1.000 lei la aceeași persoană: la al doilea, CAS-ul spitalului iese 468 lei (pe contract ar fi 781), iar CASS-ul spitalului **−568 lei**. La CAS se scade CASS-ul celuilalt contract și invers. | Sume negative și baze care nu se potrivesc între CAS și CASS ajung în D112. Copiat din programul vechi („ca în FoxPro”). | De hotărât regula cu specialistul (pe contract sau pe persoană); apoi aceeași regulă la amândouă, fără valori negative. | rulat |
| I3 | `src/Salarii.Calcul/CalculSalariu.Plata.cs:18–61` | Două popriri de 4.000 lei la un net de 3.861 lei: programul scade tot, „de plată” iese −139 lei. Nu există limita de 1/3 și 1/2 din net. | Codul de procedură civilă art. 729, Codul muncii art. 169. Omul poate rămâne fără nimic; luna se oprește abia când suma iese negativă. | Tip „poprire” la reținere, limită socotită de program, avertisment cu marca și suma. | rulat |
| I4 | `src/Salarii.Calcul/CalculSalariu.OreSiConcedii.cs:56–57, 76–81` | Angajat din 15 septembrie, 40 de ore de noapte, salariu de referință 2.200 lei: primește 229 lei în loc de 125 (salariul lunar e împărțit la zilele părții de lună, nu ale lunii). La fel la orele suplimentare și la cei care pleacă sau își schimbă salariul în cursul lunii. | Bani plătiți în plus. Greșeală veche, copiată; la orele duble vechiul avea corecția, aici nu. | Împărțire la zilele lunii când baza e o sumă lunară. | rulat |
| I5 | `src/Salarii.Calcul/CalculSalariu.cs:340–341` | Pontaj salvat pe 1–31 decembrie (3 absențe, 40 de ore de noapte), apoi salariul schimbat de la 15: rândul de pontaj rămâne, dar calculul îl ignoră cu totul: lună întreagă lucrată, 0 ore de noapte, niciun mesaj. | Se pierd în tăcere date introduse. | La schimbarea salariului, rândul de pontaj să fie împărțit sau să apară o problemă la verificare. | rulat și pe viu |
| I6 | `src/Salarii.Calcul/CalculSalariu.cs:93–96` | 30 de absențe într-o lună de 22 de zile: zile lucrate −8, salariu de bază −2.400 lei, care scade din celelalte drepturi. | Programul vechi oprea cu mesaj; cel nou nu. | Angajat necalculat, cu mesaj. | rulat |
| I7 | `src/Salarii.Calcul/CalculSalariu.GarziSiBrut.cs:135–137` | O sumă fixă de 300 lei pe fișă, la un om cu salariul schimbat în cursul lunii: în venitul brut intră 600 lei. | E aceeași greșeală ca „gărzile dublate”, reparată doar pentru gărzi. | Suma fixă adunată o singură dată pe lună. | rulat |
| I8 | `CalculSalariu.Contributii.cs:201–213` | „Diferența de impozit” de 50 lei scrisă la „Alte sume”, la un om cu un singur contract: impozitul rămâne 429 lei, cu și fără ea. | Câmpul există pe ecran, dar are efect doar la al doilea contract al unei persoane. | Să se aplice la orice contract sau să dispară de pe ecran. | rulat |
| I9 | `src/Salarii.Calcul/CalculSalariu.cs:466–479` | Indemnizație de conducere dată ca sumă fixă de 500 lei: omul primește 0 lei, fără avertisment. | Câmp de pe ecran fără efect. | Să se plătească sau să fie refuzat la salvare. | rulat |
| I10 | `CalculSalariu.GarziSiBrut.cs:135–137`; anexa 03, pct. 5 | Contract doar pentru gărzi, cu 10 ore de noapte: pe fișă apare 0, dar în venitul brut intră 31 lei. | Statul nu se mai adună la vedere. | Aceeași sumă pe fișă și în brut. | rulat |
| I11 | `CalculSalariu.Contributii.cs:456–460` | CNP care începe cu 7 sau 8 (rezident străin, de exemplu un medic rezident), născut în 2003: programul îi socotește 123 de ani și pierde deducerea suplimentară pentru tineri (562 lei în loc de cel puțin 648). `src/Salarii.Domeniu/Cnp.cs:56` tratează corect cifrele 7 și 8; motorul nu. | Impozit mai mare decât trebuie. | Motorul să folosească aceeași regulă ca `Cnp.cs`. | rulat |
| I12 | `src/Salarii.Calcul/CalculSalariu.ConcediiMedicale.cs:219–223` | Un certificat cu codul 10 șterge suma „de la buget” a celorlalte certificate din aceeași lună. | Sumă pierdută din recuperarea de la casa de sănătate. | Adunare, nu înlocuire. | citit |
| I13 | `CalculSalariu.Contributii.cs:399, 485`; anexa 03, pct. 9 | Un spor de tipul „procent din gărzi” oprește calculul angajatului („nu e încă implementat”). În programul vechi exista (setarea 60). | Un spital care are astfel de sporuri nu poate calcula acei oameni. | De implementat sau de scos din nomenclator. | citit |
| I14 | anexa 03, pct. 14 | Media pentru concediul de odihnă nu cuprinde niciodată sporurile permanente din lunile trecute (lista lor nu e completată de nimeni). | Indemnizație de concediu mai mică la cei cu sporuri. | Completarea din rezultatele lunilor păstrate. | citit |
| I15 | `src/Salarii.Calcul/ParametriLuna.cs:36–46`; `CalculSalariu.OreSiConcedii.cs:88–90`; `src/Salarii.Calcul/IntrariFiscale.cs:123–129` | Sumele din OUG 63/2023, procentele orelor suplimentare (175/200/250%, deși câmpurile se numesc „ore 150/200/300”), codurile de concediu medical cu CASS, plafonul de 12 salarii minime sunt scrise în cod. | Regula 3 din `CLAUDE.md`: o lege nouă ar trebui să ceară date noi, nu program nou. | Mutate la parametrii legali, cu perioadă. | citit |
| I16 | anexa 04, pct. 7 | Om la salariul minim, cu zile de concediu medical: suma netaxabilă se scade întreagă și baza poate ieși negativă (−200 lei). | Contribuții greșite la cei mai prost plătiți angajați. | Proporțional cu zilele (după răspunsul specialistului). | citit |
| I17 | anexa 04, pct. 9 | O „diferență de concediu medical” scrisă de mână scapă de CAS și CASS dacă în lună există și un certificat. | Contribuții nereținute. | Diferența tratată ca indemnizația. | citit |
| I18 | `CalculSalariu.OreSiConcedii.cs:121` | Setarea „baza orelor duble” e comparată literă cu literă, iar ecranul o salvează cu majuscule: corecția de la orele duble nu se mai aplică. | Aceeași greșeală ca I4, la orele duble. | Comparație fără deosebire de majuscule. | citit |
| I19 | anexa 04, pct. 6 | Prima zi neplătită la certificate „în lanț”: spitalul plătește o zi mai puțin decât la un singur certificat de aceeași lungime. | Omul pierde o zi de indemnizație. | Zilele spitalului socotite pe episodul de boală. | citit |
| I20 | `src/Salarii.Calcul/CalculSalariu.cs:612` | Sporul de vechime de pe fișă e doar al ultimei părți de lună (la schimbarea salariului). | Fișa nu se adună cu brutul. | Suma pe lună. | citit |

Minore la calcul (anexele 03 și 04): un spor cu tipul 0 e tratat drept „Covid” (`Sporuri.cs:226`); „neangajatul” primește
normă de hrană (`CalculSalariu.cs:79`); maternitatea scade din baza impozitului cu suma brută; plafonul bazei de concediu
medical folosește salariul minim de acum pentru toate cele 6 luni; două ciudățenii copiate la anularea indemnizației de hrană.

### 4.3 Legea din 2026

**Valori găsite corecte** (citite în actul oficial sau pe pagina oficială; amănunte și surse în
[`05-lege.md`](20-audit-anexe/05-lege.md)): salariul minim 4.050 lei până la 30.06.2026 și 4.325 lei de la 01.07.2026;
suma netaxabilă 300 lei (plafon 4.300) până în iunie și 200 lei (plafon 4.600) din iulie 2026, scoasă și din baza CAM;
câștigul salarial mediu 9.192 lei; schemele D112 și D100 sunt cele curente; fondul pentru handicap 4%, de la 50 de
angajați. **Din surse secundare** (site-uri de specialitate, nu textul legii): CAS 25%, CAM 2,25%, impozit 10%, grila
deducerii, sărbătorile legale 2026–2027, treptele 55/65/75% la concediul medical obișnuit. **Din memorie, neverificat la
sursă:** CASS 10%.

| Nr. | Gravitate | Unde | Ce se întâmplă | De ce / reparație | Verificat |
| --- | --- | --- | --- | --- | --- |
| L1 | importantă | `src/Salarii.Calcul/IndemnizatieConcediuMedical.cs`; `src/Salarii.Calcul/D112/CalculD112.cs` (câmpurile D_20a, D_21a, B3_7D sunt mereu 0) | Lipsește recalcularea indemnizației când boala trece de 7 sau de 14 zile (procentul crește 55 → 65 → 75%), cerută de la 1 iulie 2026. Exemplu din foaia de lucru: circa 240 lei brut neplătiți. | Omul primește mai puțin; D112 nu poate declara recalcularea. De scris regula și câmpurile. | citit; legea: sursă secundară |
| L2 | importantă | `src/Salarii.Date/Sabloane/sablon-national.json` (tipurile de concediu medical) | Excepțiile de la „prima zi neplătită” din șablon (07, 08, 15) nu se potrivesc cu ce am găsit (lipsesc accidentele de muncă 02–04, 17, 51; nu au dată de început). Regula se aplică după luna de calcul, nu după data certificatului. Posibil „prima zi lucrătoare”, nu calendaristică (sursele se contrazic). | Zile plătite sau neplătite greșit. De citit ordinul și de întrebat specialistul (întrebarea 55 din `docs/10`). | de confirmat |
| L3 | importantă | `src/Salarii.Calcul/D112/VerificareD112.cs:200, 291`; șablonul | Codurile de concediu medical 16, 17 și 92 lipsesc din șablon. Codurile 51 și 91 sunt în șablon, dar verificarea D112 le respinge, deci **un certificat de îngrijire a copilului bolnav cu boală gravă (91) blochează închiderea lunii**. | Lista codurilor să fie una singură, cea din nomenclatorul ANAF. | citit |
| L4 | importantă | `src/Salarii.Calcul/CalculSalariu.Contributii.cs:312, 400`; șablonul (valori doar de la 01.01.2026) | Nu există valorile legale din anii trecuți; pentru o lună dinainte de 2023 motorul dă eroare. | Regula 4 din `CLAUDE.md` („recalcularea unei luni vechi dă același rezultat”) nu e acoperită pentru lunile dinaintea pornirii. De hotărât dacă e nevoie; dacă da, istoricul valorilor în șablon. | citit |
| L5 | de confirmat, risc mare | șablonul (baza gărzilor: salariul din martie 2018; procente 100/125/150) | Nu am putut citi actul care îngheață baza gărzilor. O sursă spune ianuarie 2018; salariile medicilor au crescut mult la 1 martie 2018, deci diferența ar fi de zeci de procente. | Cea mai mare sumă nelămurită din program. Întrebarea 51 din `docs/10` (baza din martie 2018 e confirmată de specialist la întrebarea 9). | de confirmat |
| L6 | de confirmat | `sablon-national.json:159–160` și tipurile 04, 51, 07 | Accident de muncă (02): șablonul dă 80%, specialistul a spus 100% (`docs/10`). Boală profesională (04): 100% pe banii spitalului 31 de zile; legea pare să dea 80% cu 3 zile la angajator. Izolare (51): pusă pe seama spitalului, deși se plătește din fondul de sănătate. Carantină (07): 100% sau 75%. | Indemnizații și recuperări greșite. Întrebările 56–57 din `docs/10`. | de confirmat |
| L7 | importantă | setarea „CASS pe tichete și vouchere” (implicit „Nu”) | Din 2024 voucherele de vacanță intră în baza CASS. La un voucher de 800 lei lipsesc 80 lei CASS. | De confirmat și de schimbat valoarea implicită. | de confirmat |
| L8 | de confirmat | pragul de 6.000 lei la indemnizația de hrană (`ParametriLuna.cs:121`: valoarea din cod e 8.000) | Programul compară netul cu hrana inclusă; regula pare să fie „fără hrană”. Diferență de circa 203 lei net pe lună la cei cu net între 5.800 și 6.000 lei. | Întrebarea 58 din `docs/10`. | de confirmat |
| L9 | minoră, de urmărit | șablonul | Nimic după 31.12.2026: la 14 decembrie 2026 așa e corect (nu există încă acte pentru 2027). De urmărit până la primul calcul din ianuarie: salariul minim, suma netaxabilă, indemnizația de hrană, plafonul pentru doctorat, câștigul mediu. Plafonul pentru doctorat începe în șablon la 24.02.2026; posibil 25.02. | Altfel ianuarie 2027 se calculează cu valori vechi sau lipsă. | citit |

### 4.4 Declarații, plata pe card, documente

| Nr. | Gravitate | Unde | Ce se întâmplă | De ce / reparație | Verificat |
| --- | --- | --- | --- | --- | --- |
| D1 | importantă | `src/Salarii.Calcul/D112/CalculD112.cs:299–324` | Timp parțial sub salariul minim, cu concediu medical în lună: câmpul B4_8D (și obligația 458) iese greșit, uneori negativ. Nota ANAF din 14.08.2026 („zile lucrate + zile de concediu medical”) nu e aplicată. | Declarație respinsă sau greșită; niciun test, niciun caz în datele de probă. | citit |
| D2 | importantă | `CalculD112.cs:29, 84` | Excepția de la baza minimă e doar o bifă pusă de om, cu motivul mereu „5” (vezi C4). | Motivul greșit în D112. | citit |
| D3 | importantă | `src/Salarii.Calcul/D112/RectificativaD112.cs` | Rectificativa: lipsește tipul 2 (hotărâri judecătorești, venituri din alte perioade); nu se poate face pentru lunile dinaintea programului; pornește de la ultima declarație descărcată, nu de la cea depusă. | De hotărât ce e necesar la primul spital. | citit |
| D4 | importantă | `src/Salarii.Calcul/D112/VerificareD112.cs`; `AbateriSchema` | Verificarea internă repetă formulele calculului (nu poate prinde o greșeală de calcul), iar excepțiile de la schemă acceptă orice valoare în câmpurile respective. Multe reguli ANAF le prinde doar DUKIntegrator. | DUKIntegrator trebuie rulat de om la fiecare lună, până se adună încredere. | citit |
| D5 | importantă | D112, sedii secundare | Tot impozitul se declară la sediul principal; specialistul a spus că se declară pe fiecare sediu secundar (`docs/10`). | De lămurit dacă primul spital are sedii secundare. | citit |
| D6 | minoră | `CalculD112.cs` (datele contractului) | Data angajării și data încetării la contractele suspendate. | De comparat cu o D112 acceptată. | citit |
| D7 | importantă | `src/Salarii.Servicii/ServiciuD100.cs:90–93` | Suma din D100 a unei luni închise se reface din datele de acum, fără nicio verificare. Rectificativa (formularul 710) nu se poate face. | Suma declarată poate diferi de cea din nota contabilă a lunii. Vezi C2. | citit |
| D8 | importantă | `src/Salarii.Servicii/ServiciuPlataCard.cs:38, 140, 146` | Fișierul BCR e un format nou, care nu exista în programul vechi și nu a fost verificat de bancă; moneda e scrisă „ROL”; testul compară fișierul cu el însuși. | O plată respinsă de bancă în ziua de salarii. De trimis un fișier de probă la bancă înainte de pornire. | citit |
| D9 | importantă | `ServiciuPlataCard.cs`; anexa 08 | Plata pe card nu se poate împărți pe surse de finanțare; nu există plată separată pentru avans sau prime; restul în numerar și reținerile către terți nu au document de plată. | Trezoreria cere plăți pe surse. Recunoscut în `docs/21`. | citit |
| D10 | importantă | `src/Salarii.Calcul/CalculSalariu.Plata.cs:78, 95–96` | Bursa de rezidențiat se calculează, dar nu apare în nicio plată și în niciun document. | Rezidentul bursier nu-și primește bursa prin program. | citit |
| D11 | importantă | `src/Salarii.Servicii/ServiciuDocumente.cs:47–71` | Fluturașul unei luni aduse din programul vechi dă „eroare de program” (în fișa angajatului lunile vechi apar în listă, dar la apăsare vine eroarea 500). Statul de plată al aceleiași luni merge. | Am probat pe spitalul importat din copie, pe o lună adusă din programul vechi. | pe viu |
| D12 | importantă | `src/Salarii.Servicii/Contabilitate/SumeLuna.cs:105–116, 126–128` | Nota contabilă și recapitulația unei luni închise nu sunt „înghețate”: sursa de finanțare, sindicatul, rândurile notei și vărsământul pentru handicap sunt cele de acum. | Contabilitatea poate scoate mâine altă notă pentru aceeași lună. | citit |
| D13 | importantă | `src/Salarii.Servicii/ServiciuCalcul.cs:323–336`; `Documente/StatPlataPdf.cs:18–29`; `Documente/Fluturas.cs:34–50, 63–90` | Statul de plată are mult mai puține coloane decât cel vechi (lipsesc orele, venitul net, baza impozitului, reținerile pe feluri, filtrul pe secție sau sursă); rândul nu se închide la vedere când există diferențe de net. Pe fluturaș, sporurile sunt într-un singur rând, la fel concediile medicale. | Omul de la salarizare nu poate verifica un rând cu creionul. De arătat statul nou unui contabil înainte de pornire. | citit |
| D14 | minoră | anexa 08, DOC-6…8 | Recapitulația când hrana nu e în brut; ce nu se poate exprima în nota contabilă; amănunte la listele lunare. | – | citit |

Documentele și declarațiile care lipsesc cu totul sunt în capitolul 3. **Ce e solid aici:** D112 are un asigurat pe CNP,
totalurile angajatorului se adună din aceleași cifre, D112 și D100 trec prin DUKIntegrator; plata pe card adună pe CNP,
verifică IBAN-ul și dă exact totalul statului; statul, fluturașii, recapitulația, nota și listele citesc aceleași
rezultate păstrate.

### 4.5 Securitate și protecția datelor

Niciuna critică pentru instalarea la un singur spital. Amănunte, cu 19 constatări minore, în
[`06-securitate.md`](20-audit-anexe/06-securitate.md).

| Nr. | Gravitate | Unde | Ce se întâmplă | De ce / reparație | Verificat |
| --- | --- | --- | --- | --- | --- |
| S1 | importantă (critică în varianta cloud) | `src/Salarii.Calcul/FormulaSimpla.cs:36–125` (formula se citește fără limită de adâncime); intră prin `POST /api/spital/nomenclatoare/sindicate` (`src/Salarii.Servicii/ServiciuNomenclatoare.cs:208–211`) și prin setări | Cu un cont obișnuit de salarizare am trimis o „formulă de sindicat” cu 200.000 de paranteze: **programul s-a oprit cu totul**, pentru toate spitalele, și a trebuit repornit. | Un singur om (sau un cont furat) oprește salarizarea tuturor spitalelor. Reparație: limită de lungime (de exemplu 200 de caractere) și de adâncime la formulă. La instalarea locală serviciul repornește singur după un minut (`tools/instalare/Instaleaza.ps1:270`). | pe viu |
| S2 | importantă | `src/Salarii.Api/Program.cs:62–69` (setarea evenimentelor cookie-ului înlocuiește verificarea periodică a contului) | Un cont blocat de administrator rămâne înăuntru cu sesiunea deja deschisă: la 8 minute după blocare încă citea fișe de angajați (sesiunea ține 8 ore și se prelungește). La fel după schimbarea rolului sau a parolei. Intrarea din nou e refuzată corect. | Un om plecat din spital mai vede date până la 8 ore. Reparație: verificarea contului la fiecare cerere sau la câteva minute. | pe viu |
| S3 | importantă | `GET /api/spital/angajati/{marca}`, `…/certificate-d112`, `…/comparare/excel` (politica „Spital”, de citire) | Contul „Consultare” și cel de „Contabilitate” primesc CNP-ul întreg, contul bancar, CNP-urile copiilor, codurile de diagnostic (de exemplu J06) și pot descărca Excelul de comparare. | GDPR: fiecare rol să vadă doar ce-i trebuie. Reparație: CNP mascat și fără diagnostic pentru aceste roluri. | pe viu |
| S4 | importantă | `src/Salarii.Servicii/PrimaLuna/ServiciuComparare.cs:361` | Un fișier Excel încărcat se despachetează în memorie fără limită. | Un fișier „bombă” poate opri programul. Limită de mărime. | citit |
| S5 | importantă | `src/Salarii.Api/Endpointuri.cs` (logarea) | Nu se ține minte nicăieri cine a intrat, cine a greșit parola, cine a citit sau a descărcat date (doar modificările intră în jurnal). | ISO 27001 și GDPR cer urma accesului la date personale. | citit |
| S6 | importantă | `src/Salarii.Catalog/ServiciuAdministrare.cs` (`StergeAsync`); copiile de siguranță | Un spital „șters definitiv” rămâne în copiile de siguranță până la 12 luni și în jurnalul catalogului. | Promisiunea GDPR de ștergere la încetarea contractului nu e ținută întocmai. De scris termenul în contract sau de refăcut copiile. | citit |
| S7 | importantă pentru cloud | `src/Salarii.Catalog` (`CheiCnpInFisiere` e singura variantă) | În varianta cloud: un singur utilizator PostgreSQL și un singur proces pentru toate spitalele; seiful de chei din `CLAUDE.md` nu există. | Separarea dintre spitale ține doar de program. De făcut înainte de cloud, nu înainte de primul spital local. | citit |
| S8 | importantă | `src/Salarii.Api/Endpointuri.cs:68–80`; conturi | Super-adminul intră doar cu parolă (fără al doilea factor); nu există limită de încercări pe adresă; parola provizorie nu expiră; contul poate fi ținut blocat din afară. Mesajul de la logare spune dacă un e-mail are cont (blocat: 403; inexistent: 401). | Contul cu acces la toate spitalele e cel mai slab păzit. | citit și pe viu (mesajele) |
| S9 | minoră | `Program.cs:85–91`; `Interfata.cs` | Lipsesc antetele de siguranță ale paginilor (HSTS, CSP, X-Frame-Options, nosniff); o cerere cu `Origin` străin e acceptată (protecția e doar `SameSite=Strict`); răspunsurile cu date personale nu au `no-store`. | Un mic strat de antete; verificarea `Origin`. | pe viu |
| S10 | minoră | `src/Salarii.Servicii/ExportSpital.cs:174–175`; `tools/instalare/Instaleaza.ps1:200, 274`; `Endpointuri.cs:234` | Exportul CSV nu neutralizează celulele care încep cu `=`; drepturile pe dosarul cu parole se restrâng abia la sfârșitul instalării; „export făcut” se notează înainte ca arhiva să fie trimisă (și deschide drumul spre ștergerea definitivă). | – | citit |
| S11 | minoră | `src/Salarii.Servicii/ServiciuPersonal.cs:387` | O cerere fără obiectul „incadrare” dă eroare de program (500), nu mesaj. | Robustețe. | pe viu |

**Ce e solid** (verificat): un spital nu ajunge la datele altuia, în niciun sens (super-adminul nu intră pe adresele
spitalelor, administratorul unui spital nu intră la administrare și nu poate atinge conturile altui spital, nu-și poate
da rol de super-admin; „Consultare” nu poate calcula, nu poate descărca D112, fișierul băncii, jurnalul, conturile);
CNP-urile sunt criptate cu AES-256-GCM, cu cheie pe spital; copiile sunt criptate; nu se construiesc comenzi SQL din
date tastate; arhiva de import se citește în memorie, fără despachetare pe disc; istoricul git e curat. **De verificat
de Andrei:** depozitul de pe GitHub să fie privat.

### 4.6 Lucrul a doi oameni în același timp, robustețe

Programul nu are nicio protecție la lucrul simultan (nicio blocare, nicio versiune de rând). La un spital cu 2–3 oameni
la salarizare, următoarele se pot întâmpla; toate sunt văzute în cod, **nu reproduse pe viu** (cer sincronizare la
secundă). Amănunte în [`07-instalare-robustete.md`](20-audit-anexe/07-instalare-robustete.md), partea B.

| Nr. | Gravitate | Unde | Ce se întâmplă | De ce / reparație |
| --- | --- | --- | --- | --- |
| R1 | importantă (rară, urmare gravă și tăcută) | `src/Salarii.Servicii/ServiciuCalcul.cs:55–141`; `ServiciuInchidere.cs:45–74` | Dacă un coleg salvează ceva **în timp ce** altul calculează luna (1–2 secunde la un spital mare), modificarea nu intră în calcul, dar nici verificarea „datele s-au schimbat după calcul” n-o vede (rândul calculului se scrie în jurnal după ea). Luna se poate închide cu un stat care nu se potrivește cu datele. | Semnul calculului să fie luat la începutul citirii datelor, nu la sfârșit. |
| R2 | importantă (rară) | `ServiciuInchidere.cs:98–141` | Închiderea pornită de două ori în același timp poate crește vechimea tuturor de două ori. | O blocare pe spital la închidere, calcul, indexare (`pg_advisory_xact_lock`). |
| R3 | importantă | `ServiciuCalcul.cs:182–192` | Un calcul pornit chiar înaintea închiderii poate rescrie rezultatele lunii după ce a fost închisă. | Aceeași blocare. |
| R4 | importantă | `src/Salarii.Servicii/ServiciuPersonal.cs:149–186` | Doi oameni pe aceeași fișă: ultimul care salvează câștigă, cu tot formularul, fără niciun semn. | Versiune de rând (`xmin`) și mesaj „între timp altcineva a modificat”. |
| R5 | importantă | `ServiciuPersonal.cs:226`; `ServiciuIndexare.cs:98–117` | Aceeași salvare trimisă de două ori poate lăsa rânduri duble (lipsesc indexuri unice la încadrări, salarii, ore speciale); indexarea aplicată de doi oameni poate crește salariile de două ori. | Indexuri unice. |
| R6 | minoră–importantă | anexa 07, B11–B12 | Câțiva pași nu sunt într-o singură tranzacție (o bază rămasă orfană la crearea spitalului; `import --reface` fără confirmare); la fiecare calcul și la fiecare D112 se încarcă toată baza în memorie. | – |
| R7 | importantă | `ServiciuInchidere.cs` (nu există redeschidere) | O lună închisă nu se poate redeschide și nici recalcula. Orice greșeală de mai sus (C2, C3, R1–R3) rămâne fără ieșire din program. | Redeschiderea ultimei luni închise, cu drept special și jurnal. |

**Ce e solid:** închiderea lunii, calculul, indexarea și importul din Excel sunt fiecare o singură tranzacție: dacă se
întrerup la mijloc, nu rămâne nimic pe jumătate. **Viteza** măsurată de audit e cea din `docs/17-viteza.md`, dar e pentru
un singur om și fără istoric de mai multe luni.

### 4.7 Instalare, actualizare, copii de siguranță

Toate sunt văzute în scripturi și în cod. **Nimic din ele n-a putut fi probat pe un server**, iar proiectul însuși n-a
făcut niciodată o instalare completă pe un server adevărat (R8).

| Nr. | Gravitate | Unde | Ce se întâmplă | Reparație |
| --- | --- | --- | --- | --- |
| R8 | importantă | `docs/19-instalare-spital.md`; anexa 07, A19 | Nu au rulat niciodată pe un server: serviciul Windows, sarcinile programate (copia de noapte, proba lunară), instalarea completă, `Reface.ps1`, `Dezinstaleaza.ps1`, PostgreSQL 16–18 (dezvoltarea e pe 19). | O instalare de probă pe un calculator curat, cu tot cu refacere din copie, înainte de spital. |
| R9 | importantă | `tools/instalare/Actualizeaza.ps1:177–180` | O actualizare întreruptă lasă copia de noapte oprită definitiv; întreruptă între copierea programului nou și migrare, programul nou pornește peste baze vechi, `/stare` spune că e bine, iar scriptul refuză să mai ruleze. | Actualizarea să poată fi reluată; sarcinile repornite într-un bloc „la final, orice ar fi”. |
| R10 | importantă | `src/Salarii.Catalog/ServiciuSpitale.cs:146` | Migrarea sare peste spitalele dezactivate; la reactivare sau la export, baza lor e rămasă în urmă. | Migrare și la reactivare/export. |
| R11 | importantă | `src/Salarii.Catalog/Copii/ServiciuCopii.cs:294–301`; `tools/instalare/Reface.ps1:94–98, 112` | Refacerea din copie nu e „totul sau nimic” între catalog și bazele spitalelor, iar mesajul „datele de dinainte au rămas cum erau” apare și când nu e adevărat. | Mesaj cinstit și pași de ieșire. |
| R12 | importantă | `Salarii.Catalog/Copii` (`RegulileCopiilor`) | Nimeni nu e anunțat activ că o copie de noapte n-a reușit: avertismentul se vede doar dacă cineva deschide pagina, și doar dacă `COPII_DIR` e în setări. | E-mail sau semn în jurnalul Windows. |
| R13 | importantă | `src/Salarii.Date/ProtectieCnp.cs:54–87` | O cheie CNP greșită pusă pe server nu e observată: programul scrie CNP-urile noi cu ea și amestecă chei. | Verificarea cheii la pornire, pe un CNP cunoscut. |
| R14 | importantă | `tools/instalare/Instaleaza.ps1:151–274` | O instalare căzută la mijloc lasă parolele și cheile citibile de orice utilizator al serverului și nu se poate relua. | Drepturile puse la crearea dosarului; reluare. |
| R15 | importantă | `Instaleaza.ps1` (certificatul) | Certificatul https făcut la instalare expiră fără avertisment; nu există procedură de înlocuire. | Avertisment cu 30 de zile înainte; pași în ghid. |
| R16 | minoră | anexa 07, A9, A10 | Un spital cu codul terminat în `_refacere` ar putea fi șters de proba lunară; o copie nereușită rămâne în dosar cu nume de copie bună. | Cod de spital refuzat; curățenie. |

**Ce e solid:** copiile sunt criptate fără nimic necriptat pe disc; refacerea trece prin baze de probă verificate înainte
să înlocuiască ceva; o copie stricată sau tăiată e recunoscută; actualizarea păstrează programul vechi și se întoarce la el.

### 4.8 Interfața (poate un contabil să lucreze singur?)

În general da: mesajele sunt în română, lista de probleme dinaintea calculului e clară, fluxurile sunt pas cu pas.
Excepțiile, văzute în cod (de confirmat cu un om la tastatură: 15 scenarii de mână sunt în
[`09-interfata-documentatie.md`](20-audit-anexe/09-interfata-documentatie.md), A.5):

| Nr. | Gravitate | Unde | Ce se întâmplă | Reparație |
| --- | --- | --- | --- | --- |
| U1 | importantă | `web/src/components/ui/tabs.tsx:71–79` | Datele tastate și nesalvate se pierd fără nicio întrebare la schimbarea secțiunii, a angajatului (Alt+săgeți) sau la F5. | Întrebarea „aveți date nesalvate” peste tot. |
| U2 | importantă | `web/src/lib/formular.ts:99–110` | Punctul și virgula: „2.125” se citește 2125, „0.500” devine 500, „1,500” devine 1,5. Trece nevăzut acolo unde serverul primește zecimale (suma unei rețineri, ore, procente, **valoarea unui parametru legal**). | După ieșirea din câmp, numărul rescris românește („2.125,00”), ca omul să vadă ce a înțeles programul. |
| U3 | importantă | `web/src/pagini/luna/ConcediiMedicale.tsx:179–181`; `src/Salarii.Servicii/ServiciuLuna.ConcediiMedicale.cs:255–277` | Un certificat medical introdus cu baza scrisă de mână (din adeverință): dacă îl redeschizi doar ca să corectezi diagnosticul și salvezi, baza se recalculează din program. Indemnizația se schimbă fără ca omul s-o fi atins. | Formularul să pornească cu baza salvată. |
| U4 | importantă | `web/src/lib/formular.ts:71–74` | Enter sau Ctrl+S apăsate de două ori pot salva de două ori (vezi R5). | Butonul oprit cât durează salvarea. |
| U5 | importantă | `web/src/pagini/Angajare.tsx:162–166, 229–242` | După „Continuă”, „Modifică”, „Salvează”, „Șterge” cursorul se pierde; la angajare, de șase ori. Ajutorul (F1) promite lucru fără mouse. | Cursorul pus în primul câmp. |
| U6 | importantă | `src/Salarii.Date/ConversieMotor.cs:549`; `DeducereDinParametri.cs:31, 59`; mesajele calculului | Mesaje care nu sunt pentru un contabil: „nu e încă implementat”, „A apărut o problemă în program” când de fapt lipsește un parametru legal, „Failed to fetch” la descărcări; pe ecranul de calcul, „nu se poate calcula” lângă „0 necalculați” (C3). | Mesaj cu ce lipsește și unde se completează. |
| U7 | importantă | `web/src/pagini/luna/PontajTuturor.tsx` | „Pontajul tuturor”: greșelile apar fără marcă și nume; Enter în căsuța de căutare salvează; la 1.100 de oameni desenează circa 11.000 de căsuțe deodată. | Marca în mesaj; listă desenată pe bucăți. |
| U8 | importantă | `web/src/pagini/Luna.tsx:63–69, 82–95`; `src/Salarii.Servicii/ServiciuLuna.cs:35` | Prima lună a spitalului pornește fără confirmare și nu se mai poate schimba. | Întrebare de confirmare. |
| U9 | minoră | anexa 09, A12–A22 | Căutarea nu merge după CNP; „98” scris ca an devine 2098; valori scrise greșit care se pierd fără mesaj („123/2026”, marca „12a”); luna unui angajat se vede doar pentru luna de lucru; indexarea nu are „anulează”; scris de 13 px; la 800 px lățime, secțiunile din „Luna de lucru” se rup urât. | – |

### 4.9 Calitatea testelor

Testele sunt multe și bune pentru calculul obișnuit. Am stricat pe rând 18 reguli (una nu s-a putut aplica), într-o copie
separată, și am rulat de fiecare dată cele 498 de teste fără interfață. Tabelul complet:
[`mutatii-rezultat.md`](20-audit-anexe/mutatii-rezultat.md).

| Regula stricată | Teste care au picat |
| --- | ---: |
| Rotunjirea „bancară” în locul celei din FoxPro | 18 |
| CASS 9% în loc de 10% (în șablon) | 3 |
| CAS-ul de la primul contract nescăzut la cumul | 2 |
| Deducerea rotunjită în loc de trunchiată | 20 |
| Sindicatul scăzut din impozit la orice contract | 2 |
| Prima zi de concediu medical plătită mereu | 19 |
| Suma netaxabilă lăsată în baza CAM | 1 (doar „spital gol”) |
| Baza minimă fără suma netaxabilă | 3 |
| Vechimea crescută cu 13 luni pe an | 3 |
| Sporul de noapte la jumătate | 1 |
| Rețineri scăzute și când nu e net | 1 |
| CAM din D112 trunchiat | 7 |
| Impozit 16% în loc de 10% (în șablon) | 4 |
| Concediul de odihnă nu mai scade zilele lucrate | 21 |
| **Boala profesională (04) are din nou CAS** | **0 – neprinsă** |
| **Maternitatea (08) impozitată** | **0 – neprinsă** |
| **Al treilea contract al unei persoane nu vede primul** | **0 – neprinsă** |

| Nr. | Gravitate | Unde | Ce am găsit | Reparație |
| --- | --- | --- | --- | --- |
| T1 | importantă | `tests/Salarii.Teste/Golden/Golden.cs:176–178` și `:88–92` | Testul golden acceptă **orice** diferență la sindicat pentru angajații cu concediu de odihnă și o toleranță cât toată reținerea la SMSR/FSMAPR. Explicațiile din `src/Salarii.Calcul/DiferenteProgramVechi.cs` sunt mai largi decât greșelile pe care le explică. | Toleranța egală cu suma socotită exact. |
| T2 | importantă | cele 3 reguli neprinse de mai sus | Concediile medicale fără CAS, impozitul la maternitate și cumulul cu trei contracte nu au niciun test. | Câte un test unitar pentru fiecare (două sunt deja în `Audit/`). |
| T3 | importantă | `tests/Salarii.Teste/Golden/D112GoldenTeste.cs:521–531`; `RecapitulatieGoldenTeste` | Totalurile angajatorului din D112 se verifică față de ele însele; testul „golden” al recapitulației nu compară nimic cu programul vechi; în D112, 39 din 295 de diferențe sunt „explicate”, obligațiile 458/459 nu sunt comparate niciodată. Nu există nicio comparație cu o D112 **acceptată de ANAF**. | O D112 depusă și acceptată, ca reper. |
| T4 | importantă | `tests/Salarii.Teste/SpitalGol/SpitalGolTeste.cs:485, 539` | Testul „spital gol” sare în tăcere peste DUKIntegrator dacă lipsește, iar fără bază de date se sare cu totul. Nu există nicio rulare automată a testelor la livrare: `tools/pachet.ps1` face pachetul fără să ruleze vreun test. | Pachetul să refuze dacă testele n-au rulat și trecut. |
| T5 | importantă | datele golden | O singură lună (septembrie 2026), un singur spital. Nu apar niciodată în datele de probă: suma netaxabilă la salariul minim, hrana în afara brutului, CASS pe tichete, plafonările de sporuri, sporul suplimentar, pensionarii cu timp parțial, tranșele greșite ale deducerii. | Mai multe luni (istoricul, setarea 138) și al doilea spital. |
| T6 | minoră | testul „spital gol” | Leagă statul, recapitulația, nota, D112 și listele cu cifre socotite de mână, dar numai pe 4 angajați. | Câțiva angajați cu situații grele. |

### 4.10 Documentația față de cod

Numele din documentație sunt la zi: toate căile de fișiere există, toate cele 468 de nume și adrese din `CLAUDE.md`
există în cod, toate comenzile există. Problemele sunt la afirmații:

| Nr. | Gravitate | Unde | Ce scrie și ce e de fapt |
| --- | --- | --- | --- |
| N1 | importantă | `CLAUDE.md`, „Testul «spital gol»” | „Rulează la fiecare build… înainte de orice livrare”: nu există nicio rulare automată; fără bază de date testul se sare (T4). |
| N2 | importantă | `CLAUDE.md`, regula 4 | „Recalcularea unei luni vechi dă același rezultat”: motorul refuză lunile dinainte de 2023, șablonul are valori doar din 2026 (L4), iar o lună închisă nu se poate recalcula deloc (R7). |
| N3 | importantă | `CLAUDE.md`, „Ce construim” | „Toate funcționalitățile programului vechi”: vezi capitolul 3. |
| N4 | importantă | `CLAUDE.md`, „Găzduire” | Seiful de chei pentru cloud nu există (S7). |
| N5 | importantă | `src/Salarii.Date/Sabloane/sablon-national.json`; `docs/10-intrebari-pentru-specialist.md` | „VERIFICAT?” apare în 5 locuri din șablon (9 grupe de valori); 7 au primit răspuns în `docs/10`, dar semnele n-au fost scoase, iar la accidentul de muncă șablonul contrazice răspunsul (L6). **30 din 49 de întrebări pentru specialist nu sunt închise**; întrebările 43–49 n-au fost trimise niciodată. |
| N6 | importantă | `docs/18-test-cu-utilizator.md` | Nu există nicio urmă că testul cu un om de la salarizare s-a făcut. Tot proiectul are 104 salvări în 10 zile (4–14 decembrie 2026): „verificat” din documente înseamnă „verificat de cel care a scris”. |
| N7 | minoră | `CLAUDE.md` (începutul), `README.md`, `.env.example`, `docs/05`, `docs/07` | Părți rămase din prima zi (Docker, 4 proiecte în loc de 8, „etapa 1”); `.env.example` descrie 5 chei, codul citește încă vreo 10 (inclusiv `COPII_DIR`, fără de care avertismentele despre copii nu apar); 4 din 6 hotărâri din `docs/07` sunt nebifate; comanda de măsurare a vitezei e scrisă pentru alt fel de terminal decât PowerShell. |

## 5. Ce nu am putut verifica și de ce

| Ce | De ce | Ce ar trebui făcut |
| --- | --- | --- |
| Instalarea pe un server de spital (serviciul Windows, sarcinile programate, `Instaleaza.ps1`, `Actualizeaza.ps1`, `Reface.ps1`, `Dezinstaleaza.ps1`) | Cer drepturi de administrator pe un calculator curat; auditul nu avea voie să schimbe sistemul. Scripturile au fost doar citite. | O instalare de probă completă, cu refacere din copie (R8). |
| Refacerea din copia de siguranță, pe viu | Ar fi scris în bazele comune cu proiectul original. Testele automate ale copiilor trec. | La instalarea de probă. |
| Alte luni decât septembrie 2026; alt spital | În copia pseudonimizată există o singură lună; dosarul de istoric (setarea 138) nu e în copie. | Istoricul de la Andrei; rularea în paralel. |
| Datele reale | Interzis prin regulile auditului (corect). Numerele de card sunt goale în copie, deci plata pe card s-a verificat doar pe date inventate. | La spital. |
| Legea, la sursa oficială, pentru: CASS 10%, procentele concediilor medicale 07 și 15, plătitorul la 06, 10, 11, bursa rezidenților, sumele OUG 63/2023, voucherele de vacanță 2026, baza și procentele gărzilor, regula „primei zile” (calendaristică sau lucrătoare), data de început a plafonului de doctorat | Căutările au dat doar surse secundare sau contradictorii; două cercetări au fost întrerupte. O parte din Codul fiscal a fost citită pe un site de specialitate, nu pe portalul oficial. Legile din 2026 sunt de după perioada din care auditorul are cunoștințe proprii, deci se sprijină numai pe ce a găsit. | Specialistul în salarizare (cap. 6). |
| Cursele între doi utilizatori (R1–R5) | Cer sincronizare la fracțiuni de secundă; sunt arătate în cod, nu reproduse. | Un test automat cu două cereri simultane, după reparație. |
| A doua parte a lui C2 (declarație schimbată în tăcere) | Am reprodus blocarea, nu și schimbarea tăcută. | Test după reparație. |
| Fișierul BCR la bancă; D112 depusă efectiv la ANAF | Auditul nu depune nimic. DUKIntegrator validează forma, nu și potrivirea cu evidența ANAF. | Fișier de probă la bancă; prima D112 depusă în paralel cu cea veche. |
| Varianta cloud (mai multe spitale pe un server, seif de chei, proxy) | Nu există încă (S7). | – |
| Interfața cu un om real la tastatură; cititoare de ecran | Am parcurs doar câteva ecrane; restul e din cod. | Testul din `docs/18`, cu un om de la salarizare. |
| Viteza cu mai mulți oameni deodată și cu ani de istoric | Măsurarea existentă e pentru un om și o lună. | O măsurare cu 3–5 cereri simultane și 24 de luni. |
| Dacă depozitul GitHub e privat | Auditul nu a atins legătura cu GitHub. | De verificat de Andrei. |
| Citirea rând cu rând a documentelor `docs/01, 03, 04, 05, 11, 12, 14, 20-fond-handicap` | Li s-au verificat doar trimiterile la cod. | – |

## 6. Întrebări pentru specialistul în salarizare

Mutate pe 14 decembrie 2026 în `docs/10-intrebari-pentru-specialist.md`, „Runda 3” (întrebările 50–64 pentru specialist,
65–70 pentru spital), pe înțelesul unui contabil. Cele la care specialistul răspunsese deja nu s-au mai pus: baza gărzilor
(întrebarea 9), trecerea la o tranșă nouă de vechime (21), sediile secundare (25 și 38); trunchierea deducerii e acceptată
(23). Planul reparațiilor: `docs/22-plan-reparatii-audit.md`.

## 7. Ce a lăsat auditul în urmă

- În proiect: acest raport, dosarul `docs/20-audit-anexe/`, cele două fișiere de teste din `tests/Salarii.Teste/Audit/`.
  Nimic din codul programului nu a fost schimbat (`git status` arată doar aceste fișiere noi).
- Pe serverul PostgreSQL comun: baze cu numele `salarii_audit…` și `salarii_audmut…`, făcute de teste și de probele pe
  viu. Conțin doar date inventate și copia pseudonimizată. Nu ating bazele de dezvoltare și se pot șterge oricând.
- Nu s-a făcut niciun commit și niciun push.

