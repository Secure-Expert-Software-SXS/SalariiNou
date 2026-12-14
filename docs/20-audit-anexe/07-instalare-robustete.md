# 07 — Instalare, actualizare, copii de siguranță (Partea A) și robustețe / lucru simultan (Partea B)

Audit independent, doar prin citirea codului (nimic rulat, nimic modificat). Căile sunt relative la rădăcina proiectului.
„VERIFICAT” = se vede direct în cod. „DE PROBAT” = pistă care trebuie confirmată pe viu (cu modul exact de reproducere).
Gravitate: **critică** (se pot pierde date sau bani greșiți fără ca cineva să afle), **importantă** (blocaj, stare
inconsistentă sau mesaj fals, dar recuperabil), **minoră**.

## Rezumatul Părții A

Proiectarea copiilor de siguranță e bună (criptare autentificată, scriere sub `.partial`, refacere prin baze temporare,
probă lunară). Problemele reale sunt în jurul lor: **cheile** (nimic nu obligă și nu verifică salvarea lor în afara
serverului; cheia copiilor se reface singură, în tăcere, dacă lipsește), **scriptul de actualizare întrerupt** (lasă
copia de noapte oprită definitiv și programul nou peste baze vechi, iar a doua rulare nu repară nimic), **mesaje false**
(„datele de dinainte au rămas cum erau” când nu au rămas) și faptul că **nimic din toate acestea nu a rulat vreodată pe
un server adevărat** (serviciul Windows, sarcinile programate, instalarea de la cap la coadă, `Reface.ps1`,
`Dezinstaleaza.ps1`), lucru recunoscut și în `docs/19-instalare-spital.md:54-56, 93-94, 142, 173-177`.

---

## A. Constatări

### A1. [critică] Cheile nu sunt salvate obligatoriu în afara serverului; copiile stau implicit pe același disc
- **Zona:** instalare, chei CNP, cheia copiilor.
- **Unde:** `tools/instalare/Instaleaza.ps1:57` (dosarul implicit al copiilor = `%ProgramData%\Salarii\copii`, același
  disc), `:300-308` (doar un avertisment galben și o frază la sfârșit); `src/Salarii.Catalog/ServiciuSpitale.cs:70`
  (cheia CNP a spitalului se face abia când super-adminul creează spitalul din pagina web, deci *după* mesajul de la
  sfârșitul instalării); `web/src/pagini/administrare/` (nicio mențiune „cheie”/„stick” în ecranele „Spital nou” și
  fișa spitalului; căutat); `src/Salarii.Catalog/Copii/ServiciuCopii.cs:26-28` (cheile nu sunt în copie, prin proiectare).
- **Ce se întâmplă:** omul de IT instalează, vede la sfârșit „copiați dosarul chei pe un stick”, îl copiază (în acel
  moment conține doar `copii-de-siguranta.cheie`), apoi super-adminul creează spitalul din browser: apare
  `<cod>.cheie`, despre care nu mai amintește nimeni nimic. Discul serverului cedează peste un an: copiile (chiar și
  cele de pe NAS) se decriptează doar cu cheia copiilor, iar CNP-urile din ele doar cu `<cod>.cheie`. Fără stick la zi:
  fie nicio copie nu se poate citi, fie toate CNP-urile sunt pierdute (D112, fișe fiscale, plăți pe card imposibile).
  Cu instalarea implicită (fără `-DosarCopii`), și copiile dispar odată cu discul.
- **De ce e o problemă:** e singurul scenariu în care spitalul pierde TOT, iar apărarea e o frază într-un ghid.
  Programul nu știe și nu întreabă niciodată dacă există o copie a cheilor.
- **Cum s-ar repara:** (1) instalarea să ceară un loc pentru copia cheilor (stick/alt disc), să le copieze ea și să
  verifice copia (comparare); (2) la fiecare spital nou, ecranul să spună explicit „copiați acum `<cod>.cheie`” și
  super-adminul să bifeze „am salvat cheile”; până atunci, avertisment permanent pe pagina de administrare (lângă
  starea copiilor); (3) instalarea să refuze `COPII_DIR` pe același volum cu datele PostgreSQL fără un parametru
  explicit (`-CopiiPeAcelasiDisc`), iar `RegulileCopiilor` să dea avertisment cât timp e așa.
- **Stare:** VERIFICAT în cod (lipsa oricărei verificări). 

### A2. [importantă] Cheia copiilor se reface singură, în tăcere, dacă fișierul lipsește
- **Unde:** `src/Salarii.Catalog/Copii/CriptareCopie.cs:31-42` (`CitesteSauCreeaza`), apelat la orice copie din
  `ServiciuCopii.cs:116`; mesajul „s-a făcut cheia copiilor” apare doar pe consolă (`src/Salarii.Administrare/Program.cs:306-311`),
  nu în `jurnal-copii.txt` și nu în catalog (`Noteaza`, `ServiciuCopii.cs:49`).
- **Scenariu:** cineva mută dosarul cheilor, schimbă `CHEI_CNP_DIR`, șterge din greșeală fișierul sau îl înlocuiește
  greșit de pe stick. Copia de la 02:00 (sub contul SYSTEM, fără nimeni în fața ecranului) face o cheie nouă și merge
  mai departe „cu succes”. De atunci toate copiile sunt criptate cu o cheie care nu e pe niciun stick; copiile vechi nu
  se mai pot verifica (proba lunară va cădea pe cele vechi, dar pe cea nouă trece). Programul arată „copie bună”.
- **Reparație:** cheia să se creeze doar la instalare (un parametru explicit, de ex. `copie --prima`); altfel copia să
  se oprească cu „lipsește cheia copiilor”; crearea unei chei să fie eveniment în `jurnal_copii` și avertisment în program.
- **Stare:** VERIFICAT. Probă pe viu: mutați `copii-de-siguranta.cheie`, rulați `Salarii.Administrare copie` pe o
  bază de test: copia reușește, apare o cheie nouă, jurnalul spune „copie bună”.

### A3. [importantă] Actualizare întreruptă: copia de noapte rămâne oprită definitiv, iar a doua rulare nu o repornește
- **Unde:** `tools/instalare/Actualizeaza.ps1:177-180` (sarcinile se dezactivează și se țin minte doar în memoria
  scriptului), `:48-51` (`Iesire` le repornește doar pe cele ținute minte), `:179` (o sarcină găsită deja `Disabled`
  nu intră în listă).
- **Scenariu:** pană de curent, fereastra PowerShell închisă, Ctrl+C sau o eroare neprinsă (de ex. `& $consola copie`
  la `:189` nu are `catch`) oriunde după linia 180. La repornire: serviciul pornește singur, dar sarcinile „Salarii -
  copie de siguranta” și „Salarii - proba de refacere” rămân dezactivate. Omul de IT rulează din nou
  `Actualizeaza.ps1`: reușește, dar sarcinile erau deja `Disabled`, deci nu sunt în `$sarciniOprite` și rămân oprite
  pentru totdeauna. Nicio copie de noapte de atunci încolo.
- **Cine află:** după 26 de ore programul arată „copie veche” (`StareCopii.cs:84`), dar numai super-adminului și
  administratorului spitalului, numai dacă intră în program (vezi A12). Jurnalul `jurnal-copii.txt` pur și simplu nu
  mai primește linii.
- **Reparație:** la sfârșit (și la început) scriptul să activeze necondiționat ambele sarcini; sau să scrie un fișier
  „actualizare-in-curs” cu ce a oprit și să-l citească la rularea următoare; `try/finally` în jurul întregului script.
- **Stare:** VERIFICAT.

### A4. [importantă] Actualizare întreruptă între copierea programului nou și sfârșitul lui `migreaza`: programul nou pornește singur peste baze vechi și scriptul nu mai poate fi reluat
Pe etape, ce se întâmplă la o pană de curent (serviciul are `StartupType Automatic`, `Instaleaza.ps1:266-267`, și
scriptul nu îl trece pe `Disabled` cât lucrează):

| Momentul întreruperii | Starea după repornirea serverului | A doua rulare a scriptului |
| --- | --- | --- |
| după oprirea serviciului, în timpul copiei (`:187-189`) | programul vechi pornește, date întregi; rămâne un fișier `.partial` în dosarul copiilor (nu se șterge niciodată, `ServiciuCopii.cs:127-147`) | merge (plus A3) |
| în timpul păstrării în `anterior` (`:206-208`) | programul vechi pornește; `anterior` e incomplet | merge: `anterior` se șterge și se reface |
| în timpul copierii programului nou (`:222`, robocopy pe `program`, apoi `consola`) | serviciul pornește cu un **amestec de fișiere vechi și noi** peste baze nemigrate; `versiune.txt` e încă cel vechi (se copiază ultimul, `:91-94`) | pornește, dar la pasul 4 **șterge `anterior` (singura copie bună a programului vechi) și păstrează amestecul ca „versiunea de dinainte”** (`:206-208`); o întoarcere ulterioară ar pune la loc amestecul |
| după copiere, în timpul `migreaza` (`:227`) | programul **nou** pornește; catalogul e migrat (primul), o parte din spitale migrate, restul nu (fiecare bază e o tranzacție, vezi A5); `/stare` răspunde „ok” fiindcă verifică doar catalogul (`src/Salarii.Api/Program.cs:96-110`); pentru spitalele nemigrate cererile dau erori de bază de date (nimic nu verifică migrările bazei spitalului la deschidere, `src/Salarii.Api/SpitalCurent.cs:72`) | **refuză: „Versiunea aceasta e deja instalată. Nu am schimbat nimic.”** (`:150`), fiindcă `versiune.txt` e deja cel nou. Bazele rămân nemigrate până rulează cineva de mână `Salarii.Administrare.exe migreaza` (nu scrie nicăieri în `CITESTE.md`) |
| după `migreaza`, înainte de verificarea `/stare` (`:231-236`) | programul nou, baze migrate: bine; lipsește doar linia din `jurnal-actualizari.txt` | refuză (aceeași versiune), fără urmări |

- **Se pierd date?** Nu direct: copia de la pasul 3 există și e verificată. Dar nimeni nu primește niciun mesaj
  (calculatorul doar a repornit), iar utilizatorii pot lucra ore întregi pe o stare amestecată.
- **Reparație:** serviciul pe `Disabled` (sau `Manual`) de la oprire până la reușită; un fișier-martor
  „actualizare-in-curs” (cu calea copiei și etapa) pe care scriptul îl găsește la a doua rulare și propune întoarcerea
  din copie; `versiune.txt` copiat abia după `migreaza` reușit; `anterior` să nu fie șters dacă martorul există; `/stare`
  și deschiderea bazei unui spital să verifice migrările bazei spitalului (503 / mesaj clar în loc de erori).
- **Stare:** VERIFICAT prin citire. Probă pe viu: într-o instalare de probă, omorâți PowerShell (`Stop-Process`) în
  timpul pasului „Aduc bazele de date la versiunea nouă”, apoi rulați din nou scriptul.

### A5. [minoră, de știut] `migreaza`: o tranzacție pe bază, se oprește la prima bază care nu merge
- **Unde:** `src/Salarii.Catalog/ServiciuSpitale.cs:142-154` (catalogul, apoi spitalele active, în ordinea codului, fără
  `try` pe spital); `src/Salarii.Administrare/Program.cs:185-191, 245-250`.
- **Ce se întâmplă la „baza 3 din 7 nu merge”:** EF Core 10 aplică migrările lipsă ale unei baze într-o singură
  tranzacție (DDL-ul PostgreSQL e tranzacțional), deci baza 3 rămâne întreagă pe versiunea veche; catalogul și bazele
  1–2 sunt deja pe versiunea nouă; 4–7 neatinse; consola iese cu cod diferit de 0. În `Actualizeaza.ps1` asta duce la
  întoarcere completă din copie (`:228`, `:260-264`): corect. Rulat de mână (cloud, dezvoltare) rămâne o stare
  amestecată, reparabilă prin a doua rulare. Afirmația „o tranzacție pe bază” e comportamentul EF Core 9+; nu am
  verificat fiecare migrare pentru operații care ies din tranzacție: DE PROBAT (căutați `suppressTransaction` în `Migrari/`).

### A6. [importantă] `migreaza` sare peste spitalele dezactivate; reactivarea și exportul nu migrează
- **Unde:** `ServiciuSpitale.cs:146` (`Where(s => s.Activ)`), `src/Salarii.Catalog/ServiciuAdministrare.cs:145-156`
  (`ReactiveazaAsync` doar schimbă semnul), `:208-211` (ștergerea cere export făcut *după* dezactivare).
- **Scenariu:** spitalul X e dezactivat (încetare de contract, 30 de zile de așteptare). Între timp se instalează o
  versiune nouă cu o migrare. Exportul complet cerut de GDPR (sau reactivarea, dacă spitalul se răzgândește) se face cu
  programul nou pe o bază rămasă la schema veche: erori. Fișa spitalului spune „verificați... comanda migreaza”
  (`ServiciuAdministrare.cs:261`), dar `migreaza` nu atinge spitalele dezactivate. Ieșirea: reactivare, `migreaza` din
  consolă pe server, dezactivare din nou (termenul de 30 de zile repornește), export.
- **Reparație:** `MigreazaToate` pentru toate spitalele neșterse (`DataStergere == null`), sau migrare la reactivare și
  înaintea exportului.
- **Stare:** VERIFICAT.

### A7. [importantă] `Reface.ps1` și ghidul spun „datele de dinainte au rămas cum erau” și când nu e adevărat
- **Unde:** `tools/instalare/Reface.ps1:94-98, 112`; `tools/instalare/CITESTE.md:103-104`; `ServiciuCopii.cs:296-301`.
- **Scenarii:** (a) `reface` reușește (bazele au fost înlocuite cu cele din copie), dar `migreaza` de după nu merge:
  `$reusit` rămâne fals și scriptul afișează „Refacerea nu a reușit... Datele de dinainte au rămas cum erau” — fals,
  datele sunt deja cele din copie, nemigrate. (b) `reface` cade în faza de înlocuire (A8): același mesaj, deși o parte
  din baze au fost înlocuite.
- **De ce contează:** omul de IT crede că nu s-a schimbat nimic și lasă spitalul să lucreze pe date de acum o săptămână,
  sau încearcă altă copie peste o stare pe jumătate refăcută.
- **Reparație:** mesaje separate pentru „nu am început”, „refăcut, dar nemigrat” și „întrerupt în timpul înlocuirii”
  (consola să întoarcă coduri de ieșire diferite); `Stop-Service` fără `-ErrorAction SilentlyContinue` și cu verificare
  (`:86`).
- **Stare:** VERIFICAT.

### A8. [importantă] Refacerea nu e atomică între baze (catalog + spitale)
- **Unde:** `ServiciuCopii.cs:294-301`: pentru fiecare bază, `drop database <baza> with (force)` apoi
  `alter database <baza>_refacere rename to <baza>`, fără nimic în jur (`catch`-ul de la `:280-284` acoperă doar faza
  de pregătire).
- **Scenariu „cade după 2 din 5”:** catalogul (primul din listă) și primul spital sunt cele din copie; celelalte trei
  sunt încă cele de azi, iar bazele lor `_refacere` rămân pe server. Între `drop` și `rename` (pană de curent,
  PostgreSQL oprit) o bază nu mai există deloc sub numele ei; datele ei sunt doar în `<baza>_refacere`.
- **Recuperare:** a doua rulare a aceleiași comenzi cu același fișier reface tot (la `:267` șterge întâi orice
  `_refacere` rămasă, apoi le reface din copie). Nu se pierde nimic cât timp fișierul copiei există, dar operatorul
  vede doar excepția brută și mesajul fals din A7; nicăieri nu scrie „rulați din nou”.
- **Reparație:** înlocuirea în doi pași care se pot relua (redenumire `<baza>` → `<baza>_veche`, apoi `_refacere` →
  `<baza>`, apoi ștergerea celor `_veche` doar la sfârșit), un fișier/tabel de stare și mesaj „refacerea a rămas la
  jumătate: rulați din nou aceeași comandă”.
- **Stare:** VERIFICAT. Probă pe viu: pe bazele de test, opriți PostgreSQL în timpul fazei de înlocuire.

### A9. [minoră ca probabilitate, gravă ca urmare] Un spital cu codul terminat în `_refacere` poate fi șters de proba lunară
- **Unde:** `src/Salarii.Date/CheiCnp.cs:31` (codul acceptă orice `[a-z][a-z0-9_]{1,29}`), `ServiciuCopii.cs:32, 266-267`.
- **Scenariu:** există spitalele `sj` și `sj_refacere` (bazele `salarii_sj` și `salarii_sj_refacere`). Proba lunară
  (sau orice refacere) a spitalului `sj` execută `drop database if exists "salarii_sj_refacere" with (force)`: șterge
  baza vie a celuilalt spital.
- **Reparație:** `CodSpital` să refuze sufixul `_refacere` (și `catalog`), sau bazele temporare să aibă un nume care nu
  poate fi al unui spital (alt prefix decât `PREFIX_BAZE_SPITALE`).
- **Stare:** VERIFICAT prin citire (nume improbabil, dar nimic nu-l oprește).

### A10. [minoră] O copie care nu trece verificarea rămâne în dosar cu nume de copie bună; fișierele `.partial` nu se curăță
- **Unde:** `ServiciuCopii.cs:141` (redenumirea din `.partial`) e înaintea verificării de la `:149`, care nu mai e în
  `try`. O copie scrisă pe un disc cu probleme rămâne `salarii-copie-....copie`, apare în lista `copii` și e aleasă de
  `verifica-copie --ultima` (`Program.cs:330`). Jurnalul spune corect „COPIA NU S-A FĂCUT”. Un `.partial` rămas după o
  pană de curent nu e șters de nimeni (ocupă loc cât o copie).
- **Reparație:** verificarea înainte de redenumire (sau redenumire în `.stricata`); ștergerea fișierelor `.partial` mai
  vechi de o zi la începutul fiecărei copii.

### A11. [bine făcut, cu două observații] Copia stricată / tăiată / de 0 octeți; păstrarea copiilor vechi
- **Solid:** un fișier de 0 octeți sau tăiat nu poate trece drept copie: antet obligatoriu, fiecare bloc autentificat
  (AES-GCM, numărul blocului în nonce), semn de „ultimul bloc”, date după sfârșit refuzate
  (`CriptareCopie.cs:184-260`); cheie greșită spusă ca atare (`:194-197`); după scriere, toată copia e recitită și
  fiecare export trece prin `pg_restore --list` (`ServiciuCopii.cs:162-176`); eșecul lui `pg_dump` (cod de ieșire) șterge
  `.partial` (`UneltePostgres.cs:155-159`, `ServiciuCopii.cs:143-147`).
- **Adâncimea lui `verifica-copie` simplu:** integritate criptografică completă + cuprinsul fiecărui export; NU
  dovedește că datele se pot reface (asta face doar `--complet`, proba lunară).
- **Păstrarea** (`ContinutCopie.cs:213-233`): toate din ultimele 30 de zile, prima din fiecare lună pe 12 luni, plus
  cea mai nouă. Dosarul nu crește la nesfârșit (≈ 42 de fișiere). Ștergerea se face doar după o copie nouă reușită și
  verificată (`ServiciuCopii.cs:149-154`), deci nu poate șterge singura copie bună. Observații: (1) cu discul plin,
  copia nouă nu reușește, deci nici curățarea nu mai rulează: blocaj până eliberează cineva loc de mână; (2) regula
  folosește ceasul serverului: un ceas dat greșit înainte cu un an, la o copie reușită, șterge tot ce e mai vechi de 30
  de zile față de data greșită (rămâne doar copia nouă). DE PROBAT doar dacă vă interesează cazul.
- **Proba lunară** (`ServiciuCopii.cs:63-77, 231-292`): reface în `<baza>_refacere` pe același server PostgreSQL,
  verifică și șterge; bazele vii nu sunt atinse (excepție: A9). Dacă `<baza>_refacere` există deja (rămasă de la o
  probă întreruptă), e ștearsă cu `force` și refăcută: corect. Are nevoie, pe discul PostgreSQL, de loc cât toate
  bazele încă o dată; nimic nu verifică locul liber dinainte.
- **Un spital din catalog fără bază pe server** e sărit din copie fără niciun avertisment (`ServiciuCopii.cs:372-374`).

### A12. [importantă] Cine află că o copie de noapte nu s-a făcut
- **Unde:** `Program.cs:289-319, 364-375` (`jurnal-copii.txt`), `ServiciuCopii.cs:89-110` (`jurnal_copii` în catalog),
  `StareCopii.cs:61-108`, `docs/19-instalare-spital.md:163-166`.
- **Ce există:** o linie cu majuscule într-un fișier text din dosarul copiilor; „Last Run Result” în Task Scheduler;
  avertisment în program pentru super-admin și pentru administratorul spitalului.
- **Ce lipsește:** nimeni nu e anunțat activ (niciun e-mail, nicio intrare de eroare în Event Log); utilizatorii de la
  salarizare (cei care intră zilnic) nu văd avertismentul; super-adminul (Andrei) nu intră zilnic pe serverul fiecărui
  spital; sarcina nu are reîncercare (`Instaleaza.ps1:253`, fără `-RestartCount`). Dacă sarcina nu pornește deloc (A3,
  sau contul SYSTEM fără drept pe NAS), singurul semn e „copie veche” după 26 de ore.
- **Capcană la instalare:** prima copie și proba se fac sub contul administratorului care rulează scriptul
  (`Instaleaza.ps1:244-247`), nu sub SYSTEM. Cu `-DosarCopii \\nas\...`, instalarea reușește (administratorul are
  drept pe NAS), iar copia de noapte, sub contul calculatorului (`NUMESERVER$`), poate cădea în fiecare noapte.
  Documentația recunoaște că nu s-a probat (`docs/19:93-94`).
- **Reparație:** după înregistrarea sarcinii, scriptul s-o pornească o dată (`Start-ScheduledTask`) și să verifice
  rezultatul; eșecul copiei să scrie o eroare în Event Log (sursa există deja); avertismentul să apară tuturor celor cu
  drept de scriere; opțional e-mail.

### A13. [importantă] Cheie CNP greșită pusă pe server: programul nu observă și amestecă chei
- **Unde:** `src/Salarii.Date/ProtectieCnp.cs:54-87` (nicio valoare de control a cheii păstrată în bază),
  `CheiCnp.cs:48-56`; singura verificare „cheia se potrivește cu datele” e la refacere (`ServiciuCopii.cs:326-351`).
- **Scenariu:** după o defecțiune se pune de pe stick un `<cod>.cheie` greșit (alt spital, o versiune veche). Programul
  pornește; citirea CNP-urilor existente dă `CheieCnpException` (ecranele cu CNP și calculul cad), dar o angajare nouă
  **reușește**: CNP-ul nou e criptat cu cheia greșită, iar amprenta lui (HMAC, folosită la „CNP deja existent”,
  `SalariiDbContext.cs:172`) e calculată cu altă cheie, deci dublurile nu se mai văd. După ce se pune cheia bună,
  rândurile adăugate între timp nu se mai pot citi.
- **Cheia CNP pierdută de tot:** baza rămâne întreagă, dar niciun CNP nu se mai poate citi; nu există procedură de
  reintroducere a CNP-urilor. Cheia copiilor pierdută: toate copiile existente devin inutile; copia următoare face o
  cheie nouă (A2), deci de atunci încolo există din nou copii, dar istoricul lor e pierdut.
- **Reparație:** la crearea spitalului, o valoare de control a cheii (de ex. HMAC al unui text fix) scrisă în baza
  spitalului sau în catalog și verificată la deschiderea bazei; mesaj clar „cheia CNP nu e a acestui spital”.
- **Stare:** VERIFICAT prin citire; DE PROBAT pe o bază de test (înlocuiți `<cod>.cheie` cu altă cheie validă și
  angajați pe cineva).

### A14. [importantă] O instalare căzută la mijloc lasă parolele și cheile cu drepturi largi și nu se poate relua
- **Unde:** `Instaleaza.ps1:155` (dosarele), `:200` (`setari.env` cu parola bazei și a certificatului), `:244`
  (cheia copiilor), dar drepturile se pun abia la `:274`; verificarea „deja instalat” la `:107`.
- **Scenariu:** `migreaza` (`:220`), prima copie (`:245`) sau proba (`:247`) nu reușește: scriptul se oprește cu
  `Opreste`. `setari.env`, `certificat.pfx` și dosarul `chei` rămân cu drepturile moștenite de la `C:\ProgramData`
  (utilizatorii obișnuiți ai serverului pot citi). A doua rulare a `Instaleaza.ps1` refuză: „Programul e deja instalat
  (`setari.env` există)”. Ieșirea (`Dezinstaleaza.ps1 -StergeDatele`, apoi din nou) nu e scrisă în `CITESTE.md`.
  Chiar și la o instalare reușită, fișierele stau cu drepturi largi câteva minute (pașii 5–6).
- **Reparație:** drepturile pe `%ProgramData%\Salarii` imediat după crearea dosarului (înainte de a scrie ceva în el);
  la eșec, scriptul să spună exact cum se reia (sau să curețe singur ce a făcut).
- **Stare:** VERIFICAT ordinea liniilor; DE PROBAT drepturile efective (`icacls C:\ProgramData\Salarii\setari.env`
  după o instalare adevărată: nu trebuie să apară `BUILTIN\Users`).

### A15. [minoră] Drepturile serviciului și ale fișierelor, după instalare
- `%ProgramData%\Salarii`: administratorii și SYSTEM control total, `NT SERVICE\Salarii` „Modify”, moștenirea tăiată
  (`Instaleaza.ps1:274`). Deci parola bazei, parola certificatului, cheile CNP și cheia copiilor le pot citi:
  administratorii locali, SYSTEM și procesul web. Procesul web poate și **modifica/șterge** `setari.env`, certificatul
  și toate cheile, deși are nevoie doar să citească setările și să creeze chei CNP noi; cheia copiilor nu îi trebuie
  deloc. Un atacator care preia procesul web poate șterge cheile. Reparație: citire pe `setari.env`/`certificat.pfx`,
  scriere doar în `chei` (creare, fără ștergere), cheia copiilor în alt dosar.
- Dosarul copiilor local: doar administratorii și SYSTEM (`:240`): bine. Pe NAS: depinde de partajare.
- `sc.exe config ... obj=` și `sc.exe failure` (`:269-270`) nu au verificarea codului de ieșire: dacă schimbarea
  contului nu reușește, serviciul rămâne sub LocalSystem (drepturi maxime) fără niciun mesaj.
- Repornirea la cădere e configurată (`:270`, repornire după un minut). DE PROBAT că se aplică și când programul se
  oprește singur cu eroare la pornire (certificat lipsă, port ocupat); `sc failureflag` nu e setat.
- Serviciul nu depinde de serviciul PostgreSQL (`New-Service` fără `-DependsOn`, `:266`): după repornirea serverului,
  primele cereri pot da eroare până pornește PostgreSQL; programul nu atinge baza la pornire, deci nu cade.
- `ConfigurareLocala.Fisier` (`src/Salarii.Domeniu/ConfigurareLocala.cs:77-85`) caută întâi `.env.local` în dosarul
  curent și în toți părinții lui, și pe server (pentru serviciu: `C:\Windows\System32`, `C:\Windows`, `C:\`). Un
  fișier `C:\.env.local` ar înlocui setările programului. Doar administratorii pot scrie acolo în mod normal, dar pe
  server căutarea ar trebui oprită.
- `Dezinstaleaza.ps1:57` șterge recursiv dosarul dat cu `-Dosar` fără să verifice că e dosarul programului (de ex.
  că are `program\Salarii.Api.exe`): un `-Dosar D:\` greșit șterge discul.

### A16. [importantă] Certificatul https: expiră fără niciun avertisment și nu există procedură de înlocuire
- **Cum e configurat:** fără `-Certificat`, scriptul face un certificat propriu (self-signed), valabil 5 ani, pentru
  numele serverului, numele complet și `localhost` (`Instaleaza.ps1:168-181`), îl exportă cu parolă generată în
  `certificat.pfx`, pune parola în `setari.env` (`:196-197`) și certificatul public în „Trusted Root” al serverului
  (`:178`); calculatoarele îl primesc de mână sau prin GPO (`CITESTE.md:51-60`). Cu `-Certificat`, se copiază .pfx-ul
  spitalului (de obicei valabil 1 an).
- **Probleme:** (1) nimic din program sau din scripturi nu verifică data de expirare (căutat `NotAfter`/„expir” în
  `src/`: nimic); în ziua expirării toate browserele arată „conexiunea nu e privată”, iar `CITESTE.md` nu are niciun
  capitol despre înlocuirea certificatului; (2) dacă `certificat.pfx` lipsește sau parola din `setari.env` nu se
  potrivește, serviciul nu pornește (mesaj doar în Event Viewer); (3) parola .pfx-ului spitalului, tastată de om, e
  scrisă brut în `setari.env` (`:197`), iar cititorul de setări taie spațiile și ghilimelele de la capete
  (`ConfigurareLocala.cs:96`): o parolă care începe sau se termină cu `"` ori spațiu nu mai e aceeași (DE PROBAT);
  (4) numele serverului schimbat sau acces prin adresă IP: certificatul nu se potrivește.
- **Verificarea certificatului în scripturi (`PregatesteVerificarea`):** NU dezactivează verificarea în general;
  acceptă un certificat cu probleme doar pentru cereri către adresa locală (`IsLoopback`), în `Instaleaza.ps1:75-94`,
  `Actualizeaza.ps1:56-75`, `Reface.ps1:34-53`. Solid.
- **Port ocupat:** verificat doar la instalare (`Instaleaza.ps1:109-113`), cu mesaj clar. Dacă mai târziu alt program
  ocupă portul, serviciul nu pornește: Event Viewer.
- **Reparație:** `/stare` și pagina super-adminului să arate data expirării și să avertizeze cu 60 de zile înainte; un
  script `InlocuiesteCertificat.ps1`; capitol în ghid.

### A17. [minoră] Particularități PowerShell 5.1
- **Solid:** toate scripturile au BOM (test), `$ErrorActionPreference = 'Stop'`, verificarea drepturilor de
  administrator la început, cu mesaj clar; codurile de ieșire sunt verificate pentru `psql`, `robocopy` (≥ 8),
  consolă, `npm`, `dotnet publish`; parola PostgreSQL trece prin intrarea lui `psql`, nu pe linia de comandă
  (`Instaleaza.ps1:135-145`); parola generată e doar din litere și cifre (nu strică SQL-ul sau `setari.env`).
- **Neverificate:** `sc.exe` (A15), `icacls` pe dosarul copiilor (`Instaleaza.ps1:240`), `sc.exe delete`
  (`Dezinstaleaza.ps1:50`).
- **Căi cu spații:** calea serviciului e între ghilimele (`:266`); `robocopy` primește argumente separate. DE PROBAT un
  `-Dosar` cu spații care se termină cu `\` (capcana cunoscută `"...\"` la robocopy).
- **Politica de execuție:** ghidul folosește `-ExecutionPolicy Bypass`; scripturile nu sunt semnate, deci pe un server
  cu politică impusă prin GPO (AllSigned) nu pornesc. Pachetul nu are nicio sumă de control sau semnătură.
- **Găsirea copiei la actualizare** după ora fișierului (`Actualizeaza.ps1:192-193`, `LastWriteTime` ≥ pornirea − 5 s):
  pe un NAS cu ceasul rămas în urmă, copia reușită nu e „găsită” și actualizarea nu pornește niciodată (DE PROBAT).
- **Versiuni:** comparația e doar pe dată (`:152-156`): două pachete din aceeași zi se pot pune unul peste altul în
  orice ordine (și cel mai vechi peste cel mai nou). `tools/pachet.ps1` nu rulează testele înainte să facă pachetul
  (regula din `CLAUDE.md`: testul „spital gol” trece înainte de orice livrare) și nu oprește un pachet `-necomis`.
- `SecureString` → text fără eliberarea memoriei (`Instaleaza.ps1:132, 162`): cosmetic.

### A18. Disc plin, PostgreSQL oprit: ce se întâmplă
- **Disc plin în timpul copiei:** scrierea dă eroare, `.partial` se șterge, cod de ieșire 2, „COPIA NU S-A FĂCUT” în
  jurnal (dacă jurnalul însuși se mai poate scrie; altfel rămâne doar codul de ieșire, `Program.cs:371-374`) și în
  catalog. Copiile vechi nu se șterg (vezi A11). Datele nu sunt atinse.
- **Disc plin în timpul actualizării:** la copie: „nu am schimbat nimic”, serviciul repornit (`Actualizeaza.ps1:195-199`);
  la copierea programului: întoarcere, care poate cădea din același motiv → mesajul roșu „nici întoarcerea nu a reușit”
  (`:289-297`), cu serviciul oprit; mesajul e clar și spune unde sunt copia și programul vechi. Scriptul nu verifică
  locul liber înainte să înceapă.
- **Disc plin în lucrul zilnic:** PostgreSQL se oprește când nu mai poate scrie WAL; programul răspunde cu erori
  generale; `/stare` dă 503 „baza de date nu răspunde”. Nimic din program nu urmărește locul liber. PDF-urile și
  fișierele Excel se fac în memorie, nu pe disc. Proba lunară are nevoie de loc cât toate bazele.
- **PostgreSQL oprit la pornirea serviciului:** serviciul pornește (nu atinge baza la pornire, `Program.cs`), cererile
  dau eroare până revine baza. **În timpul lucrului:** cererea în curs cade, tranzacția ei e anulată de PostgreSQL;
  nu există reîncercare automată. **În timpul copiei:** `pg_dump` iese cu eroare, `.partial` șters, eșec în
  `jurnal-copii.txt` (în catalog nu se poate nota, `ServiciuCopii.cs:106-109`).

### A19. Ce NU a fost probat niciodată pe viu (din cod, teste și documente)
1. **`ScripturiInstalareTeste`** (`tests/Salarii.Teste/Date/ScripturiInstalareTeste.cs`) nu rulează niciun script:
   verifică BOM-ul, analiza sintactică în PowerShell 5.1, ghilimelele românești și lipsa unui anumit text. Nicio linie
   din `Instaleaza.ps1`, `Actualizeaza.ps1`, `Reface.ps1`, `Dezinstaleaza.ps1` nu e executată de vreun test.
2. **Instalarea de la cap la coadă ca administrator**: niciodată (`docs/19:54-56, 173-177`). Pachetul anterior avea
   `Instaleaza.ps1` care se oprea la întrebarea de parolă: greșeala s-a găsit întâmplător, nu printr-o instalare.
3. **Serviciul Windows adevărat** sub `NT SERVICE\Salarii`: pornire, drepturi pe fișiere, sesiuni păstrate la
   repornire (DPAPI sub cont virtual), scriere în Event Log, repornire după cădere.
4. **Sarcinile programate** (înregistrare, rulare sub SYSTEM, scriere pe NAS): niciodată (`docs/19:93-94`).
5. **`Actualizeaza.ps1` cu serviciul adevărat** și **întoarcerea** cu serviciul adevărat: doar „pe uscat”, cu
   serviciul înlocuit de pornirea directă a programului (`docs/19:133-142`). Întreruperea la mijloc: niciodată.
6. **`Reface.ps1`** și **`Dezinstaleaza.ps1`**: nicio mențiune că ar fi rulat vreodată.
7. **Refacerea pe alt calculator** (drumul „server nou” din `CITESTE.md:105-107`): niciodată. Testele
   (`CopiiSigurantaBazaTeste`) refac pe același server, cu aceleași chei, cu aceeași versiune de PostgreSQL.
8. **Versiuni de PostgreSQL:** dezvoltarea e pe PostgreSQL 19; ghidul cere „16 sau mai nou”. Nimic nu a rulat pe 16,
   17 sau 18 (migrările, `drop database ... with (force)`, `pg_dump`/`pg_restore`). O copie făcută pe 19 nu se reface
   pe un server mai vechi; `UneltePostgres.Pregateste` verifică doar că uneltele nu sunt mai vechi decât serverul
   (`UneltePostgres.cs:71-75`).
9. **Calculator curat, fără .NET:** „verificat” pe calculatorul de dezvoltare, unde .NET e instalat (`docs/19:51-53`).
10. **Antivirus, Windows Server 2016/2019, certificat propriu în browser, mai mulți utilizatori simultan** pe serviciul
    adevărat: nimic.
11. **Întreruperi:** niciun test nu oprește procesul la mijlocul unei copii, refaceri, migrări sau actualizări.
12. **Viteza închiderii de lună** pe un spital mare: nemăsurată (`docs/17-viteza.md:36`).

### Ce am verificat și e solid (Partea A)
- Formatul copiei: criptare autentificată pe blocuri, nimic necriptat pe disc, cheie greșită recunoscută ca atare,
  copie tăiată/modificată/prelungită refuzată; testele `CopiiSigurantaBazaTeste` acoperă cu `pg_dump`/`pg_restore`
  adevărate: copie, probă, refacere a unui spital și a tuturor, octet stricat, cheie CNP lipsă sau greșită.
- Refacerea verifică înainte de orice schimbare că există cheile CNP și că decriptează un CNP din baza refăcută.
- Actualizarea face copia cu programul oprit și cu consola veche; întoarcerea reface datele din acea copie; verificarea
  finală cere versiunea nouă de la `/stare`; dacă nici întoarcerea nu merge, mesajul spune unde sunt copia și programul.
- Parola PostgreSQL a programului e generată, nu apare pe ecran, utilizatorul bazei nu e superuser; parolele nu trec pe
  linia de comandă (nici la `pg_dump`: variabile de mediu ale procesului, `UneltePostgres.cs:118-123`).
- Verificarea certificatului nu e dezactivată global în niciun script.
- Sarcinile rulează sub SYSTEM (nicio parolă care să expire); ora 02:00 nu cade în ora sărită la trecerea la ora de
  vară în România (03:00–04:00).
- `Instaleaza.ps1` nu suprascrie o instalare existentă; `Dezinstaleaza.ps1` lasă implicit datele și cere „STERG”.

---

# Partea B — robustețe și lucru simultan

## Rezumatul Părții B

Operațiile mari sunt, fiecare, o singură tranzacție (calculul lunii, închiderea, indexarea, importul din Excel): o
întrerupere la mijloc nu lasă nimic pe jumătate. Asta e bine făcut. Slăbiciunea e **lucrul simultan**: baza unui spital
nu are niciun fel de protecție la concurență (niciun câmp de versiune pe rânduri, nicio blocare, niciun nivel de izolare
ales; căutat în tot `src/`: `IsConcurrencyToken`/`xmin`/`pg_advisory`/`IsolationLevel`/`FOR UPDATE` apar doar în tabelele
de conturi ale catalogului). Peste tot tiparul e „verific, apoi deschid tranzacția și scriu”, cu citirile făcute înainte
sau fără blocare. De aici: ultima salvare câștigă în tăcere; verificarea „datele s-au schimbat după calcul” poate fi
păcălită de o modificare făcută în timpul calculului; închiderea și indexarea pornite de doi oameni pot, într-o
fereastră îngustă, să se aplice de două ori. Și, fiindcă o lună închisă nu se poate nici redeschide, nici recalcula,
orice astfel de greșeală rămâne fără ieșire din program.

**Reparația comună pentru B1–B4 și B7** (o singură schimbare mică): la începutul tranzacției operațiilor pe lună
(calcul, închidere, indexare, verificarea încadrării, import, pornirea primei luni) se ia o blocare a spitalului
(`select pg_advisory_xact_lock(<număr fix>)`), iar verificările („luna e deschisă”, „nu e deja închisă”, „nu are deja
salariu nou de la data aceasta”) și citirea datelor se fac **după** blocare, în aceeași tranzacție. Scrierile obișnuite
(fișă, pontaj) iau aceeași blocare în mod partajat (`pg_advisory_xact_lock_shared`), ca un calcul să nu citească date la
mijlocul unei salvări.

---

## B. Constatări

### B1. [critică] Verificarea „datele s-au schimbat după calcul” poate fi păcălită: o modificare făcută în timpul calculului nu se vede
- **Zona:** calculul lunii / închiderea lunii.
- **Unde:** `src/Salarii.Servicii/ServiciuCalcul.cs:55-66` (datele se citesc toate cu `Ruleaza`, **în afara**
  tranzacției și fără o imagine unică: `src/Salarii.Date/DateSpital.cs:103-120`, 16 citiri separate), `:132-141`
  (rândul de jurnal al calculului se scrie la sfârșit); `src/Salarii.Servicii/ServiciuInchidere.cs:45-74`
  (închiderea socotește „modificări după calcul” = rândurile de jurnal cu `Id` mai mare decât al calculului).
- **Scenariu:** Ana apasă „Calculează luna” (1–2 secunde la 1.200 de angajați, `docs/17-viteza.md`). În acea secundă,
  Maria salvează o primă la marca 512. Calculul Anei a citit deja marca 512 fără primă. Rândul de jurnal al Mariei
  primește un `Id` mai mic decât rândul „Calcul luna...” al Anei, scris la sfârșit. La închidere, verificarea caută
  rânduri cu `Id` mai mare decât al calculului: nu găsește nimic. Luna se închide cu statul de plată fără primă, deși
  prima e în date. (Fiindcă citirea se face tabel cu tabel, calculul poate prinde și o stare amestecată: jumătate din
  salvarea Mariei.)
- **Ce urmează:** după închidere, D112 reface calculul în memorie și îl compară cu statul păstrat
  (`ServiciuD112.cs:237-245`): găsește diferența, spune „Luna e închisă, dar calculul de acum nu mai dă aceleași sume
  ca la închidere. Anunțați administratorul programului.” și **refuză fișierul** (`ServiciuD112.cs:141-146`). Luna nu
  se poate redeschide și nu se poate recalcula (B8). Nu există nicio unealtă pentru administrator: rămâne refacerea
  din copie sau intervenția directă în bază.
- **De ce e o problemă:** exact garanția pe care se sprijină închiderea („ce e în stat = ce e în date”) are o gaură în
  momentul cel mai aglomerat al lunii, când lucrează mai mulți oameni deodată.
- **Reparație:** (1) blocarea comună de mai sus; sau (2) calculul să țină minte cel mai mare `Id` din jurnal citit
  **înainte** de a citi datele și să-l păstreze ca „datele până la”; închiderea să compare cu acela; și (3) închiderea
  să folosească și comparația adevărată (`ServiciuCalcul.MarciSchimbate`, `ServiciuCalcul.cs:267-278`, pe care D112 o
  folosește deja), nu doar jurnalul.
- **Stare:** mecanismul e VERIFICAT în cod; rezultatul pe viu e PISTĂ. Reproducere (pe un spital de test mare, de ex.
  cel din `VitezaTeste`, ca să dureze calculul): într-o buclă, trimiteți `POST /api/spital/luna/calcul` și, la
  100–800 ms după, `PUT /api/spital/angajati/{marca}/sume-luna` cu un premiu nou (altă sesiune). După fiecare pereche:
  `GET /api/spital/luna/inchidere` (nu trebuie să spună „datele s-au schimbat”) și `GET /api/spital/declaratii/d112`
  (spune „Datele s-au schimbat după ultimul calcul” la acea marcă). Când cele două nu se potrivesc, gaura e dovedită.

### B2. [importantă; rară, dar cu urmare gravă și tăcută] Închiderea lunii pornită de două ori poate crește vechimea de două ori
- **Unde:** `ServiciuInchidere.cs:98-117` (`Verifica()` și luna de închis se stabilesc înainte de tranzacție), `:124-141`
  (contractele se citesc în tranzacție, fără blocare), `:187-192` (`VechimeLaInceput`: dacă `VechimeLaData` e deja luna
  următoare, ia vechimea de acum drept „vechimea la începutul lunii”), `:143-149` (rândul lunii e pus „închis” fără să
  se verifice că nu era deja).
- **Scenariu:** Ana și Maria, de pe două calculatoare, apasă amândouă „Închide luna” la câteva secunde distanță
  (butonul e dezactivat doar în browserul celui care a apăsat, `web/src/pagini/Inchidere.tsx:176-198`). Închiderea
  Mariei trece verificarea cât a Anei încă lucrează (luna e încă deschisă), apoi își citește contractele imediat după
  ce a Anei s-a încheiat: le găsește cu vechimea deja crescută și cu `VechimeLaData` = luna următoare, mai adaugă o
  lună, salvează, răspunde „închisă”. Toți angajații au o lună de vechime în plus; rândurile lunii noi primesc și ele
  vechimea greșită (`:151-155`, `LuniSpital.cs:60-63`). Nimic nu semnalează: efectul apare peste luni, când cineva
  trece mai devreme la tranșa următoare a sporului de vechime.
- **Cât de probabil:** fereastra e de zeci de milisecunde (între ultima verificare a Mariei și citirea contractelor ei
  trebuie să cadă exact sfârșitul închiderii Anei). În celelalte cazuri a doua închidere fie cade cu eroare generală
  (indexul unic pe `luni.luna`, `SalariiDbContext.cs:217`), fie rescrie aceleași valori, fie e oprită de verificare
  (vede rândul de jurnal al primei închideri ca „modificare după calcul”).
- **Reîncercarea după o închidere reușită cu răspuns pierdut** (browser închis, rețea căzută): sigură. A doua cerere
  vede luna următoare ca lună de închis și o refuză („nu a fost calculată”).
- **Reparație:** în tranzacție, primul pas: `update luni set inchisa = true ... where luna = @l and not inchisa` și
  oprire dacă nu s-a schimbat exact un rând (sau blocarea comună și `Verifica()` mutată în tranzacție).
- **Stare:** logica e VERIFICATĂ prin citire; apariția pe viu e PISTĂ. Reproducere: pe o bază de test care se poate
  reface rapid dintr-un șablon (`create database ... template ...`), două `POST /api/spital/luna/inchidere` din două
  sesiuni, a doua întârziată cu 0…T ms în pași de 10 ms (T = durata unei închideri); după fiecare încercare comparați
  `contracte.vechime_luni` cu valoarea așteptată. Mai simplu: o pauză artificială pusă temporar înainte de citirea
  contractelor, într-o copie de lucru a codului.

### B3. [importantă] Un calcul pornit înainte de închidere poate rescrie rezultatele lunii după ce a fost închisă
- **Unde:** `ServiciuCalcul.cs:182-192` („luna e deschisă” se verifică o singură dată, la început), `:66-141`
  (scrierea nu mai verifică nimic).
- **Scenariu:** Ana pornește calculul; în cele 1–2 secunde, Maria închide luna (verificarea ei trece: calculul vechi
  e la zi). Calculul Anei se termină după închidere: șterge și rescrie `rezultate_luna` ale lunii închise, sumele
  certificatelor medicale (`:103-119`) și salariul de încadrare din `valori_luna` (`:122-129`), și adaugă un rând de
  jurnal „Calcul” cu dată de după închidere. De obicei sumele ies la fel (aceleași date), dar regula „o lună închisă nu
  se mai modifică” e încălcată, iar dacă între cele două calcule se schimbase ceva (B1), luna închisă rămâne cu alt
  stat decât cel pe care l-a văzut cine a închis-o.
- **Reparație:** verificarea „luna e deschisă” în tranzacția de scriere, cu rândul lunii blocat (`for update`), sau
  blocarea comună.
- **Stare:** VERIFICAT prin citire; PISTĂ pe viu (aceeași metodă ca la B2: calcul și închidere pornite decalat).

### B4. [minoră] Doi oameni apasă „Calculează luna” în același timp: unul primește o eroare generală
- **Unde:** `ServiciuCalcul.cs:66-70, 130`; indexul unic `(contract_id, luna)` pe `rezultate_luna`
  (`SalariiDbContext.cs:279`).
- **Ce se întâmplă:** al doilea calcul așteaptă la ștergere după primul, nu vede rândurile noi ale primului (izolarea
  implicită READ COMMITTED), încearcă să-și adauge rândurile și e oprit de indexul unic. Tranzacția lui se anulează;
  rămân rezultatele primului, întregi. **Nu apar rânduri duble sau amestecate** (asta e solid, datorită indexului).
  Dar utilizatorul vede o eroare fără explicație (nimic nu prinde `DbUpdateException`; filtrul de erori cunoaște doar
  greșelile de validare, `src/Salarii.Api/Endpointuri.cs:37-58`), iar dacă cele două calcule au citit date diferite,
  câștigă cel care a început primul, nu cel cu datele mai noi.
- **Reparație:** blocarea comună (al doilea așteaptă și calculează pe datele de după primul) și un mesaj „Altcineva
  calculează chiar acum luna; încercați peste câteva secunde”.
- **Stare:** VERIFICAT prin citire. Reproducere: două `POST /api/spital/luna/calcul` simultane; unul răspunde 500.

### B5. [importantă] Doi utilizatori pe același angajat: ultima salvare câștigă, în tăcere, cu tot formularul
- **Unde:** `src/Salarii.Servicii/ServiciuPersonal.cs:149-173` (`ModificaPersoana`), `:176-186` (`ModificaContract`),
  `:189-207` (vechimea) și restul modificărilor: rândul se citește, toate câmpurile se pun din formularul primit,
  `SaveChanges`. Niciun câmp de versiune în `SalariiDbContext.cs` (verificat tot fișierul).
- **Scenariu:** Ana și Maria au deschisă fișa mărcii 512. Ana schimbă contul bancar (IBAN) și salvează. Maria, cu fișa
  încărcată dinainte, schimbă doar sindicatul și salvează: formularul ei trimite și IBAN-ul vechi, care îl suprascrie
  pe cel nou. Niciun mesaj pentru niciuna. Salariul pleacă în contul vechi. (Jurnalul de audit arată corect cele două
  modificări, deci se poate afla după, dar numai dacă cineva caută.)
- **Reparație:** un câmp de versiune pe `persoane`, `contracte` și rândurile lunii (în PostgreSQL: coloana de sistem
  `xmin`, `UseXminAsConcurrencyToken`), versiunea trimisă de ecran odată cu formularul și un mesaj „Fișa a fost
  modificată între timp de X; reîncărcați”.
- **Stare:** VERIFICAT prin citire. Reproducere: `GET /api/spital/angajati/512` în două sesiuni; sesiunea 1:
  `PUT .../512/contract` cu IBAN nou; sesiunea 2: `PUT .../512/contract` cu datele vechi și alt sindicat; fișa arată
  IBAN-ul vechi.

### B6. [importantă] Aceeași salvare trimisă de două ori în același timp poate lăsa rânduri duble (lipsesc indexuri unice)
- **Unde și ce:**
  - Schimbarea de încadrare: `ServiciuPersonal.cs:226-248`. Două cereri simultane cu aceeași dată nu-și văd una alteia
    rândul nou și adaugă fiecare câte o încadrare și câte un salariu de la aceeași dată. `contracte_incadrari` și
    `salarii_tarifare` nu au index unic pe (contract, dată) (`SalariiDbContext.cs:190-198`). De atunci,
    `c.Incadrari.SingleOrDefault(i => i.ValabilDeLa == deLa)` (`:226`) aruncă excepție la orice nouă schimbare de la
    acea dată: eroare generală, fără ieșire din ecran.
  - Pontajul (orele speciale): `ServiciuLuna.cs:112-117`: două cereri simultane adaugă două rânduri pentru aceeași
    parte a lunii (`ore_speciale` nu are index unic, `SalariiDbContext.cs:234-238`). PISTĂ: de verificat dacă motorul
    adună ambele rânduri (ore de noapte plătite dublu) sau îl ia doar pe primul.
  - Concediile, gărzile, primele: verificarea de suprapunere e doar în program, nu în bază; două `POST` identice
    simultane pot trece amândouă (PISTĂ: concediu dublu = indemnizație dublă?).
  - Angajarea: marca nouă = cea mai mare + 1 (`ServiciuPersonal.cs:125`); două angajări simultane primesc aceeași
    marcă, a doua cade pe indexul unic (`SalariiDbContext.cs:182`) cu o eroare generală. Fără stricăciuni.
- **Cât de probabil:** dublu clic pe „Salvează” (dacă butonul nu e dezactivat în toate formularele), o cerere reluată
  de browser după o rețea șovăielnică, doi oameni pe aceeași fișă.
- **Reparație:** indexuri unice pe (contract, valabil_de_la) la încadrări și salarii și pe (contract, de_la) la orele
  speciale; blocarea rândului contractului (`select ... for update`) la începutul fiecărei scrieri pe un angajat.
- **Stare:** lipsa indexurilor e VERIFICATĂ; efectele sunt PISTE. Reproducere: două cereri identice trimise în paralel
  (`POST /api/spital/angajati/{marca}/incadrari`, `PUT .../ore-speciale`, `POST .../concedii`), apoi `GET` pe fișă /
  luna angajatului și un calcul.

### B7. [importantă; rară] Indexarea aplicată de doi oameni poate crește salariile de două ori
- **Unde:** `src/Salarii.Servicii/ServiciuIndexare.cs:98-117` (previzualizarea și verificarea „are deja un salariu nou
  de la această dată”, `:70-78`, sunt înainte de tranzacție), `:119-132` (în tranzacție contractele se recitesc și
  salariul „actual” se ia din ce e acum în bază), `:184-190` (un salariu existent de la acea dată e suprascris).
- **Scenariu:** același tipar ca la B2. A doua cerere trece verificarea înainte ca prima să se încheie, apoi își citește
  contractele după: „salariul actual” e deja cel indexat, îl mai crește o dată și îl scrie peste. Aplicată una după
  alta (nu simultan), a doua e oprită corect de verificare.
- **Reparație:** blocarea comună; verificarea refăcută în tranzacție.
- **Stare:** VERIFICAT prin citire; PISTĂ pe viu (două `POST /api/spital/indexare` identice, decalate ca la B2).
  Aceeași întrebare pentru `ServiciuIncadrare.Aplica` (`ServiciuIncadrare.cs:147-170`): după descrierea din
  `CLAUDE.md` pune o valoare fixă (salariul funcției), deci a doua aplicare n-ar trebui să strice; nu am citit-o în
  detaliu.

### B8. [importantă] O lună închisă nu se poate redeschide și nu se poate recalcula: orice greșeală de mai sus rămâne fără ieșire din program
- **Redeschiderea:** nu există, prin decizie (`ServiciuInchidere.cs:25-26`; căutat `Inchisa = false` și „redeschide” în
  tot `src/`: nimic). **Recalcularea unei luni închise:** refuzată (`ServiciuCalcul.cs:182-192`, „Luna e închisă; nu se
  mai calculează”). Rezultatele păstrate sunt istoricul.
- **Dar luna închisă se recalculează, în memorie, la fiecare D112** (`ServiciuD112.cs:195-198`, cu datele de **acum**
  ale spitalului) și se compară cu statul păstrat. Dacă diferă la o singură marcă, fișierul D112 al lunii închise nu se
  mai poate descărca (`:141-146`), cu mesajul „Anunțați administratorul programului” — iar administratorul nu are
  nicio unealtă: nici redeschidere, nici „acceptă statul păstrat”, nici recalculare. D112 se depune tocmai după
  închidere (până pe 25 ale lunii următoare), când în program se lucrează deja luna nouă.
- **Cum se ajunge acolo:** B1, B3, sau (PISTĂ, de verificat pe viu) orice dată fără perioadă de valabilitate, schimbată
  în luna nouă, care intră în calculul lunii vechi. Reproducere: închideți o lună pe spitalul de test; în luna nouă
  schimbați la un angajat, pe rând, sindicatul, persoanele în întreținere, gradul de handicap, funcția de bază, banca;
  după fiecare, `GET /api/spital/declaratii/d112?luna=<luna închisă>` și căutați „Luna e închisă, dar calculul de acum
  nu mai dă aceleași sume”.
- **Reparație:** D112 a unei luni închise să se facă din rezultatele păstrate (sunt complete, în `RezultatComplet`),
  nu dintr-un calcul nou; și o cale pentru super-admin de a redeschide ultima lună închisă, cu urmă în jurnal, cât
  timp luna următoare nu e închisă.
- **Stare:** lipsa redeschiderii și blocajul D112 sunt VERIFICATE; cât de des apare diferența e PISTĂ.

### B9. [bine făcut] Închiderea lunii întreruptă la mijloc
- **Unde:** `ServiciuInchidere.cs:117-167`: o singură tranzacție cuprinde tot: calendarul lunii următoare, vechimea
  fiecărui contract, semnul „închisă”, rândul lunii noi, rândurile fiecărui contract în luna nouă (cu sporul
  suplimentar dus mai departe, `LuniSpital.cs:47-57`) și rândul de jurnal. Cele trei `SaveChanges` sunt în aceeași
  tranzacție.
- **Proces oprit, server repornit, conexiune pierdută, excepție la mijloc:** PostgreSQL anulează tot; luna rămâne
  deschisă, vechimea neschimbată. Reîncercarea e sigură: nu rămâne nimic pe jumătate și vechimea nu crește de două ori
  din cauza unei întreruperi (se poate doar din B2, două închideri simultane).
- **Observație:** `Verifica()` (`:100`) rulează înaintea tranzacției: o modificare făcută de altcineva între
  verificare și închidere (milisecunde) intră în luna închisă fără calcul nou (aceeași familie cu B1).
- La fel de întregi: calculul lunii (`ServiciuCalcul.cs:66-141`; întrerupt, rămân rezultatele vechi), indexarea
  (`ServiciuIndexare.cs:119-155`), verificarea încadrării (`ServiciuIncadrare.cs:147-170`), pontajul tuturor
  (`ServiciuLuna.Pontaj.cs:66-91`), zilele libere (`ServiciuCalendar.cs:60-96`), importul din Excel
  (`ImportDinExcel.cs:344-373`), pornirea primei luni (`ServiciuLuna.cs:44-52`), sumele plătite înainte
  (`PrimaLuna/ServiciuComparare.cs:432-452`), și orice salvare obișnuită împreună cu jurnalul ei
  (`src/Salarii.Date/JurnalizareAudit.cs:31-36`).

### B10. [minoră] Conexiunea la bază pierdută în mijlocul unei operații
- **Ce se întâmplă:** tranzacția în curs e anulată de PostgreSQL (vezi B9), deci datele rămân întregi. Programul nu
  reîncearcă nimic (fără `EnableRetryOnFailure`: `SalariiDbContext.cs:382-383`, `src/Salarii.Catalog/Catalog.cs:164`;
  cu tranzacții deschise de mână nici n-ar fi simplu) și nu prinde nicăieri erorile bazei: utilizatorul primește
  eroarea generală (500), fără „încercați din nou”. Timpul de așteptare al unei comenzi e cel implicit (30 de secunde):
  o salvare care așteaptă după o tranzacție lungă a altcuiva (închiderea, B13) cade cu aceeași eroare generală.
- **Reparație:** un mesaj anume pentru erorile bazei („Baza de date nu a răspuns; nimic nu s-a salvat, încercați din
  nou”) în filtrul de erori; timp de așteptare mai mare pentru operațiile mari.
- **Stare:** VERIFICAT prin citire. Probă: opriți serviciul PostgreSQL în timpul unui `POST /api/spital/luna/calcul`
  pe baza de test; după repornire, rezultatele vechi trebuie să fie neatinse.

### B11. [minoră–importantă] Operații în mai mulți pași care NU sunt într-o singură tranzacție
| Operația | Unde | Ce poate rămâne pe jumătate | Ieșirea |
| --- | --- | --- | --- |
| Punerea în funcțiune a unui spital | `ServiciuAdministrare.cs:94-100`: bază + rând în catalog + cheie (`ServiciuSpitale.cs:63-86`), apoi șablonul, apoi contul administratorului | proces oprit după crearea bazei și înainte de rândul din catalog: bază orfană `salarii_<cod>`; a doua încercare cu același cod e refuzată („baza există deja”, `ServiciuSpitale.cs:52-55`) și nimic din program nu o poate curăța. Oprit înainte de cheie: spital în listă fără cheie CNP. Șablon sau cont nereușit: spital fără configurare / fără administrator | primele două: doar de mână, în PostgreSQL; ultimele: din fișa spitalului (șablon, conturi) |
| Calea de anulare la creare | `ServiciuSpitale.cs:73-86` | dacă PostgreSQL nu răspunde, `EnsureDeleted` din `catch` aruncă altă excepție, care o ascunde pe cea adevărată | mesaj neclar |
| Ștergerea definitivă a unui spital | `ServiciuAdministrare.cs:191-197`: întâi baza și cheia, apoi conturile și semnul „șters” în catalog | oprit la mijloc: baza și cheia nu mai sunt, catalogul îl arată „dezactivat”, cu „baza nu se poate citi” | a doua apăsare duce ștergerea la capăt (pașii se pot repeta) |
| Exportul complet | `src/Salarii.Api/Endpointuri.cs:223-244` | exportul e notat ca făcut (`ExportFacutAsync`, `:234`) înainte ca arhiva să ajungă la super-admin: o descărcare întreruptă lasă „exportat” în catalog, deci ștergerea devine posibilă fără ca cineva să aibă arhiva. Arhiva (toate datele, CNP-uri decriptate) stă necriptată în dosarul temporar al serverului până la sfârșitul descărcării; la o oprire a procesului rămâne acolo | export din nou; fișierele `salarii_export_*.zip` rămase trebuie șterse de mână |
| Trimiterea parametrilor legali la toate spitalele | `src/Salarii.Catalog/ServiciuParametriCentrali.cs:126-174`: o tranzacție pe spital, fără `try` pe spital | „spitalul 3 din 7 nu merge”: 1–2 au primit valorile, 3 neatins, 4–7 nu mai sunt încercate, rândul din jurnalul catalogului nu se scrie; ecranul dă eroarea generală. O singură bază cu probleme blochează trimiterea către toate cele de după ea (în ordinea numelui), și verificarea dinainte (`:123`) | după repararea bazei cu probleme, o nouă trimitere le aduce pe toate la zi (operația se poate repeta) |
| Șablonul național / importul din programul vechi | `ServiciuSpitale.cs:109-119`, `src/Salarii.Import/ServiciuImportVechi.cs:59-74` | datele se scriu într-o singură salvare (o tranzacție); doar rândul-rezumat din jurnal e a doua salvare | fără urmări (lipsește cel mult rândul de jurnal) |
| Cont nou | `src/Salarii.Catalog/ServiciiCatalog.cs:81-82` (contul, apoi rolul) | cont fără rol (nu poate face nimic) | se vede în lista conturilor |
| `import --reface` din consolă | `src/Salarii.Administrare/Program.cs:266-271` | șterge baza unui spital fără nicio confirmare și fără copie, apoi importă; dacă importul cade, spitalul rămâne gol. Comanda e în consola care pleacă la spital (cere `DATA_DIR`) | refacere din copie |

### B12. [importantă] Cereri lungi, fără anulare, cu toată baza în memorie
- **Toate cererile grele sunt sincrone** și nu primesc semnalul de anulare (`src/Salarii.Api/EndpointuriCalcul.cs:17-20, 101-103`
  și restul): dacă browserul se închide, serverul duce operația la capăt și salvează (bine pentru întregul datelor;
  utilizatorul nu mai vede rezultatul). Nu există limită de timp pe server.
- **Fiecare calcul, verificare, D112 (și rezumatul, la fiecare deschidere a ecranului), comparare și documentele „din
  sume” citesc toată baza spitalului în memorie** (`DateSpital.CitesteDin`, `DateSpital.cs:99-195`: toate persoanele,
  contractele (și cele încetate), toate concediile, certificatele, orele, gărzile, primele, reținerile, toate
  rândurile lunare și toate rezultatele din toate lunile, fără JSON). `docs/17-viteza.md:37-39` o spune deschis.
  Măsurat: un singur utilizator, pe calculatorul de dezvoltare. Nemăsurat: memoria, 3–5 cereri grele în același timp
  (mai mulți oameni deschid D112 / recapitulația / listele la închidere), serverul cerut în ghid (4 GB, cu PostgreSQL
  pe el). PISTĂ: 5 × `GET /api/spital/declaratii/d112` în paralel pe spitalul mare, cu memoria procesului urmărită.

### B13. [importantă] Viteza la 1.200 de angajați: ce s-a măsurat, ce nu, și ce se vede în cod
- **Ce s-a măsurat** (`tests/Salarii.Teste/MultiSpital/VitezaTeste.cs`, `docs/17-viteza.md`): copia de date înmulțită
  cu 4 (≈1.200 activi, ≈4.500 de contracte, ≈108.000 de concedii, ≈104.000 de rânduri de ore), import, apoi fiecare
  operație o dată, prin API, un singur utilizator, PostgreSQL local. Calculul lunii 1,4 s, verificarea 1,4 s, D112
  0,8 s, documente 0,1–1,7 s. Cifrele sunt plauzibile față de cod (calculul e în memorie, citirile sunt câte una pe
  tabel). Testul doar scrie timpii într-un fișier: nu verifică nimic, deci o încetinire viitoare nu ar fi prinsă.
- **Ce NU s-a măsurat:**
  - **Închiderea lunii și fișierul D112** (`docs/17:36`: copia are probleme D112 care opresc închiderea; cererea din
    test primește refuzul, nu închiderea).
  - **Istoricul lunar:** copia nu are lunile trecute (dosarul de istoric lipsește, `CLAUDE.md`, „Date”), deci
    `valori_luna` și `rezultate_luna` au o singură lună. La un spital adevărat cresc cu ≈1.200 de rânduri pe lună
    fiecare și se citesc întregi la fiecare calcul; afirmația „timpii includ deja tot istoricul” (`docs/17:37-38`) e
    adevărată doar pentru concedii și ore. După câțiva ani de lucru (sau după importul istoricului) timpii vor crește.
  - Mai mulți utilizatori deodată; un server mai slab decât calculatorul de dezvoltare.
- **Interogări N+1 (câte una pe angajat), văzute în cod:**
  - `LuniSpital.ActualizeazaContract` (`src/Salarii.Servicii/LuniSpital.cs:28, 35, 51, 82, 91-93`): pentru **fiecare**
    contract, 3–5 interogări (lunile deschise, rândurile lui, luna trecută, regimul de lucru, parametrul normei).
    Chemată într-o buclă peste **toate** contractele, și cele încetate de ani, la închidere
    (`ServiciuInchidere.cs:151-154`) și la pornirea primei luni (`ServiciuLuna.cs:47-50`); peste cele alese, la indexare
    (`ServiciuIndexare.cs:124-132`). La ≈4.500 de contracte: 15–20 de mii de interogări într-o singură tranzacție la
    închidere. Probabil 5–20 de secunde (nemăsurat), timp în care tranzacția ține blocate toate contractele (salvările
    celorlalți așteaptă, B10) și în care fereastra de la B2 rămâne deschisă.
  - `ServiciuLuna.SalveazaPontaj` (`ServiciuLuna.Pontaj.cs:67-84`): pentru fiecare rând modificat, contractul întreg cu
    7 liste (toate concediile, certificatele, gărzile lui din toți anii; `ServiciuLuna.cs:463-468`) și două salvări.
- **Citiri de tabele întregi în drumuri folosite des:** `ServiciuCalcul.Stat` (`ServiciuCalcul.cs:152-155`: toate
  contractele cu încadrările, toate persoanele, pentru fiecare afișare a statului); `ServiciuCalcul.Nume` (`:301-306`);
  `ServiciuD112.LuniCalculate` (`ServiciuD112.cs:175-177`: `distinct` peste tot tabelul de rezultate la fiecare
  deschidere a ecranului D112); `ActualizareCentrala.Aplica` (`src/Salarii.Date/ActualizareCentrala.cs:48, 77, 91`,
  tabele mici).
- **Indexuri care lipsesc pentru interogări evidente** (`SalariiDbContext.cs`): `rezultate_luna` și `valori_luna` au
  doar indexul unic `(contract_id, luna)` (`:268, 279`), dar se caută mereu după lună (`ServiciuCalcul.cs:69, 123, 151,
  270`; `ServiciuInchidere.cs:94`); `certificate_medicale` are `(contract_id, luna_plata)` (`:232`) și se caută după
  `luna_plata` (`ServiciuCalcul.cs:103`); `garzi` are `(contract_id, data)` (`:245`) și se caută după dată. La 300 de
  luni × 1.100 de angajați (≈330.000 de rânduri) înseamnă parcurgeri întregi de zeci de milisecunde: încă suportabil,
  dar un index pe `luna` costă nimic.
- **Reparație:** `ActualizeazaContract` să primească lunile deschise, regimurile și rândurile lunare încărcate o dată
  pentru toți; închiderea să treacă doar prin contractele active în luna închisă sau în cea nouă; indexuri pe `luna`;
  măsurarea închiderii pe o copie fără probleme D112 și cu istoric lunar; un prag în testul de viteză.
- **Stare:** VERIFICAT prin citire (numărul de interogări e socotit din cod, nu măsurat).

### B14. [minoră] Alte observații
- Fișierele temporare cu date personale: arhiva programului vechi (`src/Salarii.Api/ArhivaImport.cs:28-29`) și
  exportul (B11) stau în dosarul temporar, șterse la închidere (`DeleteOnClose`); la o oprire bruscă a procesului
  rămân. Nimic nu le curăță la pornire.
- `ServiciuCopii.BazeleProgramului` și `ServiciuAdministrare.Stare` deschid câte o conexiune pe spital; fără urmări la
  un spital pe server.
- Schimbarea parolei sau blocarea unui cont se aplică sesiunilor deschise în cel mult 5 minute
  (`src/Salarii.Api/Program.cs:69`): de știut, nu e o greșeală.

### Ce am verificat și e solid (Partea B)
- Fiecare operație mare e o singură tranzacție; întreruperea nu lasă nimic pe jumătate (B9).
- Jurnalul de audit se scrie în aceeași tranzacție cu modificarea (`JurnalizareAudit.cs:31-36, 48-55`).
- Rezultate duble pentru același contract și aceeași lună sunt imposibile (index unic); la fel două luni cu aceeași
  dată, două rânduri lunare pentru același contract, două mărci egale, două persoane cu același CNP
  (`SalariiDbContext.cs:172, 182, 217, 268, 279`).
- Reîncercarea închiderii după un răspuns pierdut e sigură; reîncercarea importului într-un spital care are deja date
  e refuzată (`ServiciuImportVechi.cs:102-107`, `ServiciuSpitale.cs:123-130`); două importuri simultane: al doilea ar trebui să
  cadă pe cheile primare ale nomenclatoarelor (dedus din cod, neprobat).
- Indexarea a doua oară de la aceeași dată (una după alta) e refuzată (`ServiciuIndexare.cs:75-78`).
- Importul din Excel verifică într-o tranzacție pe care o anulează (`ImportDinExcel.cs:349-353`).
- Trimiterea parametrilor centrali scrie un rând de jurnal în spital, deci închiderea cere un calcul nou
  (`ActualizareCentrala.cs:110-133`); descărcarea unei D112 nu cere calcul nou (`DeclaratieD112Descarcata` e scoasă
  din jurnal, `src/Salarii.Domeniu/Rezultate.cs:112`).
- Butoanele „Calculează” și „Închide luna” sunt dezactivate cât durează cererea, în browserul celui care a apăsat
  (`web/src/pagini/Calcul.tsx:160-161`, `Inchidere.tsx:176-198`); nu apără de al doilea utilizator.

## Probe pe viu propuse, în ordinea importanței
1. **B1** (calcul + modificare în același timp): buclă `POST /luna/calcul` și `PUT /angajati/{marca}/sume-luna`, apoi
   `GET /luna/inchidere` față de `GET /declaratii/d112`.
2. **B5** (ultima salvare câștigă): două sesiuni, `PUT /angajati/{marca}/contract`.
3. **B6** (rânduri duble): două cereri identice în paralel pe `/angajati/{marca}/incadrari`, `/ore-speciale`, `/concedii`.
4. **B8** (D112 blocată după închidere): modificări în luna nouă, apoi D112 a lunii închise.
5. **B2 / B3 / B7** (închidere, calcul, indexare decalate): cu baza de test refăcută din șablon la fiecare încercare.
6. **B4**: două `POST /luna/calcul` simultane (unul răspunde 500, rezultatele rămân întregi).
7. **A2, A13**: cheia copiilor mutată; cheie CNP înlocuită, pe baze de test.
8. **A3, A4**: `Actualizeaza.ps1` omorât la mijloc, într-o instalare de probă (cere drepturi de administrator).
9. **B12, B13**: 5 cereri D112 în paralel cu memoria urmărită; închiderea lunii cronometrată pe o copie care se poate închide.
