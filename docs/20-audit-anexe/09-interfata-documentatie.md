# 09 – Interfața și documentația față de cod

Audit făcut doar prin citirea codului (nimic rulat, nimic modificat). La fiecare constatare:
**VERIFICAT** = văzut în cod, la rândurile citate; **PISTĂ** = reiese din cod, dar trebuie încercat de mână.
Gravitate: critică / importantă / minoră. Căile sunt față de rădăcina proiectului.

---

# PARTEA A – Interfața

## A.0 Ce e făcut bine (ca să nu se strice la reparații)

- Mesajele implicite pentru 401 / 403 / 404 / 500 și pentru „serverul nu răspunde” sunt în română, fără coduri
  (`web/src/lib/api.ts:24-30, 56`). Greșelile de formular vin pe câmpuri și se pun lângă câmp (`web/src/lib/formular.ts:42-55`).
- Singura schemă zod (`web/src/pagini/Logare.tsx:11-14`) are mesaje în română; nu am găsit mesaje zod în engleză.
- Nu am găsit diacritice cu sedilă (ş, ţ) în `web/src` (căutare pe octeți); în `src/` doar în două comentarii.
- Ștergerile din lună (concediu, certificat, gardă, primă, reținere) cer confirmare și rămân în jurnal
  (`web/src/pagini/luna/comun.tsx:137-151`). Închiderea lunii spune limpede că nu se redeschide
  (`web/src/pagini/Inchidere.tsx:119-122, 190-193`). Ștergerea unui spital e bine păzită: export, 30 de zile, codul tastat,
  confirmare (`web/src/pagini/administrare/Spital.tsx:646-694`).
- Listele de alegere sunt `<select>` native (`web/src/components/formular.tsx:40-50`), câmpurile de dată sunt text
  (`web/src/components/data.tsx:23-88`): amândouă merg din tastatură. Nu există calendare sau liste „desenate” care să ceară mouse.
- Rolurile: ecranele ascund butoanele și explică („Luna o închide salarizarea”, `Inchidere.tsx:182`; `Calcul.tsx:189`;
  `Angajare.tsx:100-106`; `Indexare.tsx:144-150`), nu dau eroare după clic.

## A.1 Constatări critice și importante

### A0. Luna nu se poate închide când cineva trece într-o tranșă nouă de vechime, iar mesajul nu spune ce e de făcut (CRITICĂ) – VERIFICAT în cod; recunoscut în `docs/21-test-complet.md:66-73`, nereparat
- **Unde:** `src/Salarii.Servicii/ServiciuInchidere.cs:33-35` (`ProblemeCareOpresc` cuprinde `CalculLuna.Tipuri.Gradatie`);
  mesajul la `src/Salarii.Calcul/CalculLuna.cs:88-97`: „Pentru N ani vechime, gradația ar trebui să fie X, nu Y.” (când setarea
  `AvertizareGradatieEronata` e pornită). În fișa angajatului gradația nu are câmp (în `web/src/pagini/fisa/campuri.tsx` și
  `web/src/lib/valoriAngajat.ts` nu apare): se pune singură doar la o încadrare nouă.
- **Ce se întâmplă:** după prima lună închisă, oricine împlinește vechimea pentru tranșa următoare oprește închiderea lunii
  următoare. Singura ieșire e să salvezi din nou încadrarea, neschimbată, de la 1 a lunii; nicăieri pe ecran nu scrie asta.
  La testul complet au fost 3 oameni din ~300 într-o singură lună; la 1.100 de angajați se întâmplă în fiecare lună.
  Salariul de încadrare nu crește odată cu gradația (programul vechi le făcea pe amândouă singur, setările 85 și 83).
- **De ce e critică:** oprește operația de la sfârșitul lunii la un utilizator care nu are de unde ști reparația; e exact
  cazul „sună pe cineva”. Ultimul commit o lasă „de hotărât”.
- **Reparație:** una dintre variantele din `docs/21` (gradația pusă de program la închidere sau buton în lista de probleme);
  până atunci, măcar mesajul să spună pașii.

### A1. Datele tastate și nesalvate se pierd fără nicio întrebare (importantă) – VERIFICAT în cod, de confirmat de mână
- **Unde:** `web/src/components/ui/tabs.tsx:71-79` (panoul unei secțiuni nu are `keepMounted`, deci dispare când se alege altă
  secțiune); `web/src/pagini/Luna.tsx:160-161` (`key={marca}`: alt angajat = formular nou), `Luna.tsx:187-197` (Alt+↓ / Alt+↑
  schimbă angajatul de oriunde, și din mijlocul unui formular); `web/src/pagini/luna/Pontaj.tsx:112` și `luna/SumeLuna.tsx:148`
  (doar textul „Modificări nesalvate.”); `web/src/pagini/FisaAngajat.tsx:130-133` (comentariul spune chiar: „Formularul nesalvat
  al altei secțiuni se închide la schimbarea secțiunii”).
- **Ce se întâmplă:** omul scrie orele de noapte la pontaj (sau jumătate de certificat medical), apasă pe „Gărzi”, pe alt angajat,
  pe Alt+↓ sau pe un rând din meniu: ce a scris dispare, fără avertisment. Întrebarea „aveți modificări nesalvate” există doar în
  trei locuri: `PontajTuturor.tsx:124`, `Angajare.tsx:246`, `administrare/SpitalNou.tsx:110`. Nicăieri nu există avertisment la
  închiderea filei sau la F5 (nu există niciun `beforeunload` în `web/src`).
- **De ce contează:** în FoxPro, ce era scris rămânea scris. Aici se pierde exact munca de introducere, la cea mai obișnuită mișcare.
- **Reparație:** un `useBlocker` comun pe formularele cu `isDirty` + întrebare la schimbarea secțiunii / angajatului; `beforeunload`
  cât există ceva nesalvat.

### A2. După „Continuă”, „Modifică”, „Salvează”, „Șterge” cursorul se pierde (importantă) – VERIFICAT în cod, de confirmat de mână
- **Unde:** `web/src/pagini/Angajare.tsx:162-166, 229-242` (la trecerea la pasul următor nu se pune cursorul în primul câmp;
  `autoFocus` e doar pe CNP, r. 395); `web/src/pagini/FisaAngajat.tsx:56-62` (butonul „Modifică” dispare când se deschide formularul,
  iar formularele din `pagini/fisa/*` nu au `autoFocus`); `web/src/pagini/luna/comun.tsx:92, 126, 147` (după salvare, renunțare
  sau ștergere formularul dispare și cursorul nu se întoarce pe listă); `luna/Concedii.tsx:74-75` și `luna/Retineri.tsx:115-119`
  (primul câmp fără `autoFocus`; gărzile, primele și certificatul îl au).
- **Ce se întâmplă:** elementul care avea cursorul dispare din pagină, deci cursorul ajunge „nicăieri”; următorul Tab pornește de la
  începutul paginii (cele ~17 rânduri din meniu). La angajare asta se repetă de 6 ori.
- **De ce contează:** e exact opusul afirmației din fereastra de ajutor, „Toate ecranele se pot folosi fără mouse”
  (`web/src/components/Ajutor.tsx:17`). Practic omul ia mouse-ul.
- **Reparație:** cursor în primul câmp la fiecare pas / formular deschis; după salvare sau ștergere, cursor pe butonul „Adaugă…”
  sau pe rândul de lângă.

### A3. Enter sau Ctrl+S apăsate de două ori pot salva de două ori (importantă) – VERIFICAT în cod, PISTĂ de mână
- **Unde:** `web/src/lib/formular.ts:71-74` (`form.handleSubmit((date) => m.mutate(date))`, fără „dacă se salvează deja, nu”);
  `web/src/lib/tastatura.ts:76, 102` (`requestSubmit()` din tastatură nu ține cont că butonul e dezactivat).
- **Ce se întâmplă:** butonul „Salvează” e dezactivat cât se salvează (`components/formular.tsx:103`), dar Enter pe ultimul câmp și
  Ctrl+S trimit formularul direct. Pe o legătură lentă, două apăsări = două cereri: două prime, două rețineri, două gărzi (a doua
  gardă o oprește doar regula de 24 de ore pe zi). `PontajTuturor.tsx:175` are paza (`!salvare.isPending`); celelalte nu.
- **Reparație:** în `useTrimitere`, `if (m.isPending) return` înainte de `mutate`.

### A4. Punctul și virgula în sume: o greșeală de tastare poate schimba suma de 1000 de ori (importantă) – VERIFICAT regula, PISTĂ efectul
- **Unde:** `web/src/lib/formular.ts:99-110`.
- **Ce face regula:** dacă textul are virgulă, punctele se șterg și virgula devine zecimală (r. 104); altfel, dacă arată ca
  „1–3 cifre + grupe de 3 cifre cu punct”, punctele se șterg (r. 106); altfel punctul e zecimală.
  - „36.5” → 36,5 și „36,5” → 36,5 (bine); „36.000” → 36000 (voit).
  - „2.125” → **2125**; „0.500” → **500**; „1.250” → 1250 (dacă omul voia 1,25 scris cu punct și trei zecimale).
  - „1,500” (obișnuință din Excel în engleză, pentru o mie cinci sute) → **1,5**; „1,234.56” → **1,23456**.
- **Unde poate trece nevăzut:** acolo unde serverul nu cere lei întregi: suma reținerii (se acceptă 2 zecimale,
  `src/Salarii.Servicii/ServiciuLuna.cs:265`), comisionul, orele din pontaj (limita e doar numărul maxim de ore), procentul sporului
  suplimentar (`luna/SumeLuna.tsx:33`), procentele din nomenclatoare, valoarea nouă a unui parametru legal
  (`pagini/setari/ParametriLegali.tsx:199-203`; comentariul de acolo recunoaște problema „2,125 nu se citește ca mii”, dar „2.125” tastat
  cu punct devine 2125 înainte de trimitere). La salariu, prime și „Alte sume” serverul cere lei întregi, deci „1,500” (citit 1,5)
  e oprit cu mesaj; acolo rămâne doar riscul invers: „2.125” tastat pentru 2,125 trece ca 2125 de lei.
- **De ce contează:** tastatura numerică dă punct pe unele calculatoare și virgulă pe altele; nimic de pe ecran nu spune cum a fost
  înțeles numărul înainte de salvare.
- **Reparație:** după ieșirea din câmp, rescrie valoarea în forma românească („1.250,00” / „1,25”), ca omul să vadă ce a înțeles
  programul; refuză formele cu două feluri de separatori în ordine englezească.

### A5. Modificarea unui certificat medical cu baza scrisă de mână îi schimbă baza (importantă) – VERIFICAT în cod
- **Unde:** `web/src/pagini/luna/ConcediiMedicale.tsx:179-181` (la deschiderea unui certificat existent bifa „Scriu baza de calcul de
  mână” e mereu nebifată și câmpurile goale), r. 113-114 (nebifat = se trimite „fără bază”); pe server
  `src/Salarii.Servicii/ServiciuLuna.ConcediiMedicale.cs:255-277` (fără bază trimisă = se recalculează din istoricul din program).
- **Ce se întâmplă:** certificatul a fost introdus cu baza din adeverință (27.300 lei / 125 zile, ca în sarcina 5 din ghid). Omul îl
  redeschide ca să corecteze codul de diagnostic și salvează: baza devine cea din istoricul programului (alta) sau salvarea e refuzată
  cu „nu are venituri în program”. Singurul semn e un rând gri în calculul din dreapta: „Pe certificatul salvat baza era …” (r. 490-494).
- **De ce contează:** se schimbă indemnizația fără ca omul să fi atins-o.
- **Reparație:** serverul să spună dacă baza a fost scrisă de mână; formularul să pornească cu bifa și valorile salvate.

### A6. Doi oameni pe același rând: ultimul care salvează câștigă, fără semn (importantă) – VERIFICAT în cod
- **Unde:** în `src/` (fără migrări) nu există niciun `IsConcurrencyToken` / `xmin` / `RowVersion` / `DbUpdateConcurrencyException`;
  `web/src/App.tsx:45` (`refetchOnWindowFocus: false`: ecranul nu se reîmprospătează când omul se întoarce la el);
  `web/src/pagini/luna/PontajTuturor.tsx:98-103` (pentru un rând modificat se trimit toate cele 10 valori ale rândului, cele vechi
  de pe ecran inclusiv).
- **Ce se întâmplă:** colega A are „Pontajul tuturor” deschis de dimineață; colega B scrie orele de noapte la marca 120 din ecranul
  „Pe angajat”; A scrie apoi o absență la marca 120 și salvează: orele de noapte ale lui B se întorc la ce avea A pe ecran (0).
  La fel la fișă: două modificări ale aceluiași contract, a doua o acoperă pe prima.
- **Reparație:** versiune de rând (`xmin` în PostgreSQL) + mesaj „între timp a modificat și X; reîncărcați”.

### A7. Mesaje de la calcul care nu sunt pentru un contabil (importantă) – VERIFICAT în cod
Toate ajung pe ecran, în lista de probleme a lunii (`CalculLuna.cs:48-50` pune `ex.Message` ca atare):
- `src/Salarii.Calcul/CalculSalariu.Sporuri.cs:61-63`: „Marca N: sporul {SporId} („{ModCalcul}”) se calculează pe gărzi; acest mod de
  calcul **nu e încă implementat**.” – arată numărul intern al sporului și codul vechi al modului de calcul; omul nu are ce repara.
  (E și o recunoaștere: sporurile calculate pe gărzi nu sunt făcute.)
- `src/Salarii.Calcul/CalculSalariu.Contributii.cs:399-400`: „… (deducerea dinainte de 2023 **nu e implementată**).”
- `CalculSalariu.Contributii.cs:485-487`: „Formula folosește „X”, pe care programul nu îl cunoaște. Se pot folosi: **VenitBrut1** …,
  **SalBazaZl** …, numere și + − * / ( ).” (nume de câmpuri din programul vechi; `…:525-526` la fel, la sindicat).
- `src/Salarii.Calcul/CalculSalariu.OreSiConcedii.cs:261-262`: „O setare cere ca bază de calcul câmpul „X”, pe care noul program nu
  îl cunoaște.” – nu spune care setare și unde se schimbă.
- `src/Salarii.Calcul/CalculLuna.cs:75`: „Câmpul „{camp}” al fișei, bază de calcul pentru ore sau gărzi, nu are valoare …” – nume intern.
- `CalculLuna.cs:96-97`: „Pentru 12 ani vechime, gradația ar trebui să fie {corect}, nu {actual}.” – sunt puse numerele
  `GradatieId` / `GradId`. PISTĂ: de văzut dacă pe ecran apare gradația (0–5) sau numărul intern din bază.
- `CalculLuna.cs:62-63`: „Rest de plată negativ: de plată -120 lei, pe card 0 lei.” – nu spune cum se repară (ce reținere e prea mare).
- `src/Salarii.Servicii/Documente/ListeLunare.cs:115` și `Documente/Recapitulatie.cs:149`: „Reținerea {Id}” (numărul intern) când
  tipul reținerii nu are nume.
- Datele din mesajele serverului sunt scrise „09.2026” (`ServiciuLuna.cs:70, 358`), pe ecran luna e „septembrie 2026”; sumele din
  mesaje nu au punct la mii (`{…:0} lei`), pe ecran au.

### A8. Greșeli care dau „A apărut o problemă în program”, deși cauza e o dată lipsă (importantă) – VERIFICAT în cod, PISTĂ de mână
- **Unde:** `src/Salarii.Date/ConversieMotor.cs:549`, `src/Salarii.Date/DeducereDinParametri.cs:31, 59` („Lipsește parametrul legal
  „{cod}” pentru MM.yyyy”), `src/Salarii.Calcul/CalculSalariu.cs:524` („Calendarul nu are nicio zi lucrătoare în …”): toate sunt
  `InvalidOperationException`. `CalculLuna.cs:48` prinde doar `DateInvalideException` și `NotSupportedException`;
  `src/Salarii.Api/Endpointuri.cs:45-56` transformă în mesaj doar `EroareValidare`, `CerereInvalidaException` și `ArgumentException`.
- **Ce se întâmplă:** dacă un parametru legal nu are valoare pentru luna de lucru (de exemplu după o valoare pusă greșit cu sfârșit,
  sau o lună nouă fără grilă), verificarea, calculul și statul răspund 500, iar omul vede doar
  „A apărut o problemă în program. Încercați din nou; dacă se repetă, anunțați echipa de suport.” (`web/src/lib/api.ts:28`).
  Mesajul adevărat, care spune ce lipsește, rămâne pe server. Și: „echipa de suport” nu are nicăieri un telefon sau o adresă.
- **Reparație:** aceste lipsuri să apară ca probleme ale lunii (cu numele parametrului din `DefinitiiParametri`, nu cu codul lui) și
  un rând cu datele de contact în mesajul de 500.

### A9. Mesaje în engleză la descărcări și la o greșeală de afișare (importantă pentru regula „niciun termen tehnic”) – VERIFICAT în cod
- `web/src/lib/api.ts:85`: în `descarca`, `fetch` nu e într-un `try`. Fără rețea, browserul aruncă „Failed to fetch” (Chrome/Edge),
  iar ecranele arată textul ca atare: `StatPlata.tsx:258`, `Liste.tsx:207`, `Recapitulatie.tsx:144`, `NotaContabila.tsx:205`,
  `PlataCard.tsx:183, 232`, `fisa/Fluturasi.tsx:74`, `Comparare.tsx:81, 177`, `administrare/Spital.tsx:372`
  (toate: `e instanceof Error ? e.message : …`).
- `web/src/lib/api.ts:59`: un răspuns 200 care nu e JSON (pagina unui proxy, a unui antivirus) dă „Unexpected token '<' …”, arătat
  de ecranele care scriu `eroare.message` (ex. `Luna.tsx:40`, `Calcul.tsx:66`, `StatPlata.tsx:84`).
- `web/src/App.tsx:48-83`: rutele nu au `errorElement` și nu există niciun „ErrorBoundary” în `web/src`. O greșeală de program la
  desenarea unui ecran arată pagina implicită a bibliotecii, în engleză („Unexpected Application Error!”), cu textul excepției.
- **Reparație:** `try/catch` în `descarca` cu același mesaj ca la r. 56; o pagină de eroare în română pe ruta rădăcină.

### A10. „Pontajul tuturor”: greșelile fără nume, Enter în căutare salvează, viteza la 1.100 de oameni (importantă) – VERIFICAT / PISTĂ
- **Greșeli fără angajat:** `web/src/pagini/luna/PontajTuturor.tsx:111-120, 215-218` – lista roșie de sus arată doar textul venit de
  la server, de exemplu de trei ori „Valoarea trebuie să fie între 0 și 744.” (`src/Salarii.Servicii/ServiciuLuna.cs:78`), fără marcă,
  nume sau coloană. Celula e colorată, dar poate fi ascunsă de filtru sau la 800 de rânduri mai jos. VERIFICAT.
- **Enter în căutare salvează:** căutarea e în același `<form>` (r. 170-176, 193) și e `type="search"`, pe care regula comună de Enter
  o sare (`web/src/lib/tastatura.ts:29-33, 95`); rămâne comportarea browserului: Enter într-un câmp trimite formularul. Cu rânduri
  modificate, Enter în „Caută angajat” salvează pontajul – deși comentariul de la r. 146 spune că Enter nu trebuie să salveze din
  greșeală. VERIFICAT în cod, de încercat.
- **Viteza:** toate celulele sunt câmpuri controlate dintr-o singură stare (r. 77, 126-128), fără virtualizare: la 1.100 de angajați
  sunt 11.000 de câmpuri redesenate la fiecare tastă. `docs/17-viteza.md` măsoară serverul, nu tastarea în această foaie. PISTĂ.
- **Enter pe ultimul rând** nu face nimic (r. 145-147) – bine; dar nici nu trece la coloana următoare, ca în Excel/FoxPro.

### A11. Prima lună a spitalului se pornește fără confirmare și nu se mai poate schimba (importantă) – VERIFICAT în cod
- **Unde:** `web/src/pagini/Luna.tsx:63-69, 82-95` (formularul „Pornește luna”, fără întrebare); `src/Salarii.Servicii/ServiciuLuna.cs:35`
  („Spitalul are deja luni pornite …”).
- **Ce se întâmplă:** luna se alege cu două săgeți și un an scris; Enter o pornește. O lună greșită (decembrie în loc de noiembrie)
  nu se mai poate îndrepta din interfață.
- **Reparație:** confirmare cu numele lunii („Porniți salarizarea din noiembrie 2026? Nu se mai poate schimba.”).

## A.2 Constatări medii

### A12. Căutarea angajatului: nu după CNP; F3 nu merge la fel peste tot – VERIFICAT
- `web/src/pagini/Angajati.tsx:27-31`, `web/src/pagini/Luna.tsx:180-183`, `web/src/pagini/StatPlata.tsx:110`,
  `luna/PontajTuturor.tsx:84`: se caută în marcă, nume, funcție, loc de muncă. CNP-ul se poate căuta doar la angajare
  (`Angajare.tsx:169`). Lista nici nu primește CNP-ul de la server.
- `web/src/lib/tastatura.ts:66-72`: F3 caută un câmp `type="search"`; căutarea din statul de plată e câmp obișnuit
  (`StatPlata.tsx:167`), deci F3 pe stat pleacă la lista de angajați în loc să pună cursorul în „Caută”.
- În lista Angajați, Enter cu mai multe rezultate nu face nimic (`Angajati.tsx:154`); trebuie săgeată jos, apoi Enter.

### A13. Datele: anul lipsă = anul calculatorului; „98” = 2098; dată în altă lună = rândul „dispare” – VERIFICAT regula, PISTĂ efectul
- `web/src/lib/data.ts:15` (anul implicit e `new Date().getFullYear()`), și nimeni nu dă câmpului `anImplicit` (căutare în `web/src`):
  în ianuarie 2027, lucrând decembrie 2026, „15.12” devine 15.12.**2027**.
- `web/src/lib/data.ts:27`: anul din două cifre e mereu 20xx: „150998” (angajat în 1998) → 15.09.**2098**. Serverul cere doar ca data
  angajării să existe (`src/Salarii.Servicii/ServiciuPersonal.cs:109`).
- Concediul nu are limită în viitor (`ServiciuLuna.cs:154-161`; formularul chiar spune „se poate trece și pentru lunile următoare”,
  `luna/Concedii.tsx:94`); garda și prima cer doar să nu fie într-o lună închisă (`ServiciuLuna.cs:358`). O dată cu luna sau anul greșit
  se salvează, apare „a fost adăugat”, iar rândul nu se vede în lista lunii: omul îl mai introduce o dată. PISTĂ (de încercat la gardă,
  primă și concediu).

### A14. Valori scrise greșit care se pierd fără mesaj – VERIFICAT
- Marca la angajare: `Angajare.tsx:449` (fără verificare) + `Angajare.tsx:200` (`numar(v.marca)`): „12a” devine „gol”, adică
  „următoarea marcă liberă”; rezumatul arată „marca 12a” (r. 556), iar angajatul primește alt număr.
- Numărul contractului: `pagini/fisa/campuri.tsx:140` + `lib/valoriAngajat.ts:112`: „123/2026” (cum se scrie de obicei) devine gol; la
  modificare serverul păstrează numărul vechi (`ServiciuPersonal.cs:547`), la angajare rămâne necompletat. Câmpul e număr întreg în bază
  (`src/Salarii.Domeniu/Personal.cs:66`), deci „nr./an” nu se poate ține deloc.
- Suma unui spor: `Angajare.tsx:205, 516`, `fisa/SporuriFisa.tsx:99, 152` (fără `esteNumar`): text greșit → 0.

### A15. Luna unui angajat se vede doar pentru luna de lucru – VERIFICAT în cod
- `web/src/lib/luna.ts:180-186` (`/api/spital/angajati/{marca}/luna`, fără lună) și `Luna.tsx` (nu are alegere de lună pe ecranul de
  lucru). Pentru o lună închisă se pot vedea statul (`StatPlata.tsx:117-129`), fluturașul (`fisa/Fluturasi.tsx`), listele și jurnalul,
  dar nu pontajul, concediile, gărzile și reținerile angajatului așa cum au fost introduse. Un om venit din FoxPro va căuta „ce am
  trecut la X în august”.

### A16. Scurtăturile: ce scrie în F1 și ce merge – VERIFICAT
- Scurtăturile se văd doar în fereastra F1 / butonul „Scurtături (F1)” (`components/Cadru.tsx:182-188`) și ca `title` pe butoane
  (`components/formular.tsx:103, 106`), adică tot la trecerea cu mouse-ul.
- F1 promite „↓ ↑, Enter – În liste: rândul următor / de dinainte” (`lib/tastatura.ts:18`); merge doar în lista Angajați
  (`laSageti` e folosit numai în `Angajati.tsx:227`). În listele lunii, în lista de probleme a calculului, în nomenclatoare, în stat
  se merge cu Tab, buton cu buton.
- Nu există scurtătură pentru „Adaugă …”, pentru schimbarea secțiunii (Pontaj / Concedii / Gărzi…), pentru Închidere, D112, Liste.
  `docs/15-finisare-interfata.md` cere scurtătură pentru „luna următoare/anterioară”: nu există (Alt+↓ e „angajatul următor”).
- Informații date doar la trecerea cu mouse-ul: funcția în stat (`StatPlata.tsx:211-212`), antetele prescurtate ale pontajului
  („Abs. nemotiv.”, „Zile nelucr.”, „Ore penaliz.” – `PontajTuturor.tsx:32-43, 228`), greșeala unei celule (`title`, r. 255).

### A17. Acțiuni mari fără drum înapoi „dintr-o mișcare”
- Indexarea: are previzualizare și confirmare, dar anularea e „un salariu greșit se corectează din fișa angajatului”
  (`web/src/pagini/Indexare.tsx:366-367`) – la 1.100 de oameni indexați cu procent greșit, unul câte unul. PISTĂ: de văzut dacă o a
  doua indexare de la aceeași dată o corectează pe prima sau adună peste ea.
- Valoarea nouă a unui parametru legal pusă de administratorul spitalului (`pagini/setari/ParametriLegali.tsx:196-206`): fără
  confirmare; PISTĂ: de văzut cum se îndreaptă o valoare greșită (CAS 250 în loc de 25) – formularul nu are „șterge”.
- „Anulează încetarea” (`pagini/fisa/Incetare.tsx:52-59`) și „Încetează contractul” (r. 43-50): fără confirmare; sunt reversibile
  cât luna e deschisă, deci minor.
- Sesiunea expirată (8 ore, `src/Salarii.Api/Program.cs:60-61`): la primul 401 ecranul sare la logare (`App.tsx:36-41`,
  `Cadru.tsx:65`) și formularul în lucru se pierde; după logare omul e dus la aceeași pagină, dar fără angajatul și secțiunea din
  adresă (se ține minte doar `pathname`). PISTĂ.

## A.3 Constatări minore

### A18. Termeni
- Același lucru cu două nume: „salariul tarifar” (`Indexare.tsx:163, 188, 389`; mesajul din `CalculLuna.cs:71`) și „salariul de
  încadrare” (`fisa/campuri.tsx:207`, `StatPlata.tsx:28`).
- Două lucruri cu același nume: „Loc de muncă: Principal / Secundar (cumul)” (`fisa/campuri.tsx:147-151`, `FisaAngajat.tsx:276`) și
  „Locul de muncă” = secția (`fisa/campuri.tsx:233`). În lege primul e „funcția de bază”.
- Ghidul de test vorbește de „secție” și „normă întreagă (8 ore)” (`docs/18-test-cu-utilizator.md`, sarcinile 2–3); ecranul spune
  „Locul de muncă” și „Programul de lucru”.
- Etichete scurte sau neexplicate: „Fel” (`campuri.tsx:142`), „Fără bonuri (tichete)” (r. 185), „Zile nelucrate”, „Ore de penalizare”
  (`luna/Pontaj.tsx:29-30`), „Zile de repaus lucrate (OUG 63)”, „Linii OUG 63” (`luna/Garzi.tsx:42`), „Din FNUASS” (`luna/SumeLuna.tsx:42`),
  „Plecat la” pentru încetare (`Angajati.tsx:60`, `FisaAngajat.tsx:100`), „Marcă” (`Angajati.tsx:44`) față de „Marca” în rest.
  (Eticheta „Ore absente”, socotită ca zile de motor, e deja în raportul coordonatorului.)
- Bara de sus arată „deschisă / nepornită” (`Cadru.tsx:163`); `docs/15` cere „deschisă / închisă”.

### A19. Accesibilitate pentru ochi obosiți
- Greșeala de sub câmp nu e legată de câmp (`components/formular.tsx:31` are `id`, dar niciun câmp nu are `aria-describedby`; în tot
  `web/src` există un singur `aria-describedby`, la nota contabilă) și nu e anunțată (`role="alert"` doar la lista de sus).
- Text de 13 px în stat și în pontaj (`StatPlata.tsx:191`, `PontajTuturor.tsx:222`), 12 px la indicii (`Luna.tsx:226, 264`); text de
  bază 14 px. Nu există mărire a textului în program (rămâne Ctrl + din browser).
- Etichetele sunt legate de câmpuri (`Camp` + `htmlFor`); conturul de focus există peste tot. Contrastul textului gri pare în regulă
  din culori (`web/src/index.css:69-80`), de verificat pe un monitor de spital.

### A20. Liste lungi
- Lista Angajați, statul de plată și pontajul tuturor desenează toate rândurile (fără pagini, fără virtualizare): 1.100 de rânduri ×
  22 de coloane în stat (`StatPlata.tsx:199-231`). Sortare pe coloane are doar lista Angajați; statul nu.
- Lista de probleme a calculului arată 10 pe tip, cu „Arată toate” (`Calcul.tsx:197, 268-272`) – bine.

### A21. Legături fragile între ecran și textul serverului – VERIFICAT
- `Calcul.tsx:217-223` (butonul „Fișa” alege secțiunea după textul exact al tipului de problemă, ex. „Baze de calcul necompletate”),
  `Inchidere.tsx:25-32` (`p.includes('nu a fost calculată')`, `startsWith('Datele s-au schimbat')`, `/^Marca (\d+):/`),
  `lib/calcul.ts:119-121`. Dacă cineva îndreaptă o formulare pe server, legăturile de ajutor dispar fără nicio eroare la build.

### A22. Roluri – de hotărât
- Meniul e același pentru toate rolurile spitalului (`components/Cadru.tsx:69-74`); rolul Consultare vede și „Închiderea lunii”,
  „Plata pe card”, „D112” (ecranele îi spun că nu poate) – acceptabil, dar aglomerat.
- Rolul Consultare vede CNP-ul întreg în fișă (`FisaAngajat.tsx:223`) și poate descărca statul și fluturașii tuturor
  (`src/Salarii.Api/EndpointuriCalcul.cs:25, 38`, pe grupul cu politica `Spital`). De hotărât dacă e voit (ISO 27001).

## A.4 Față de `docs/15-finisare-interfata.md` și `docs/18-test-cu-utilizator.md`

| Ce scrie în document | Ce e în cod |
| --- | --- |
| 15: „Săgețile navighează în grile și tabele.” | Doar lista Angajați și pontajul tuturor (A16). |
| 15: scurtături pentru „luna următoare/anterioară”, „afișate în tooltip” | Nu există scurtătura; tooltip doar pe Salvează / Renunță. |
| 15: „Niciun flux de lucru zilnic nu cere mouse-ul.” | Cursorul pierdut după fiecare pas / salvare (A2). |
| 15: „filtrare și sortare pe coloane, total pe ultimul rând” | Sortare doar la Angajați; totalurile statului dispar când se caută (`StatPlata.tsx:221-224`). |
| 15: „weekendurile și sărbătorile legale marcate” în pontaj | Nefăcut, explicat în același document (pontaj pe excepții). |
| 15: starea lunii „deschisă / închisă” în bară | „deschisă / nepornită”. |
| 15, la „Indexarea salariilor”: bifa „Indexează și salariile funcțiilor” | Există (`Indexare.tsx:230-240`); dar ultimul rând din același document spune „Indexarea nu schimbă salariile funcțiilor” – documentul se contrazice. |
| 15: „Capturi la 1366×768 … arătate lui Andrei” | Nu se poate verifica din cod. |
| 18: 14 sarcini | Nu cuprind: pontajul (ore de noapte / suplimentare), primele, „Alte sume”, schimbarea salariului sau a funcției, corectarea ori ștergerea a ceva greșit, cumulul de funcții, recapitulația, nota contabilă, nomenclatoarele, setările. Adică exact locurile cu problemele A1–A6. |
| 18: testul cu un om | E un ghid; din document nu reiese că testul cu o persoană reală s-a făcut („La prima repetiție” e testul automat). |

## A.5 Cele 15 locuri de încercat de mână (pași exacți)

1. **Secțiunea schimbată cu pontaj nesalvat.** Luna de lucru → un angajat → Pontaj → scrie 8 la „Ore de noapte” → clic pe „Gărzi” →
   înapoi pe „Pontaj”. Așteptat (din cod): câmpul e gol, fără nicio întrebare. La fel cu Alt+↓ și cu „Alte sume”.
2. **Angajarea doar din tastatură.** Angajați → „Angajează” → CNP → Enter. La pasul „Date personale” apasă Tab o dată: unde e
   cursorul? (din cod: la începutul paginii, nu în „Nume”). Numără câte Tab-uri până la primul câmp.
3. **Fișa din tastatură.** Fișa unui angajat → Tab până la „Modifică” → Enter. Unde e cursorul? Apoi Esc: unde ajunge?
4. **Enter dublu.** Rețea încetinită (F12 → Network → Slow 3G). Luna → Prime → „Adaugă o primă” → suma → Enter, Enter repede
   (sau Ctrl+S de două ori). Sunt două prime?
5. **Numere cu punct și virgulă.** La o reținere cu sumă fixă scrie pe rând „1,500”, „2.125”, „1,234.56”, „0.500” și vezi ce se
   salvează. La Setări → Parametri legali (administrator) → valoare nouă „2.125”. La Pontaj „7.500”.
6. **Certificat cu baza de mână, redeschis.** Introdu sarcina 5 din ghid (27.300 lei / 125 zile). „Modifică” → schimbă doar codul
   de diagnostic → Salvează. Compară „Indemnizația pe zi” înainte și după.
7. **Doi utilizatori.** Două browsere, două conturi de salarizare. A deschide „Pontajul tuturor”. B scrie 16 ore de noapte la marca X
   („Pe angajat”) și salvează. A scrie o zi de absență la aceeași marcă și salvează. Ce ore de noapte are X?
8. **Pontajul tuturor.** (a) scrie 9999 în două celule, filtrează pe alt loc de muncă, salvează: lista roșie spune la cine?
   (b) modifică o celulă, pune cursorul în „Caută angajat”, apasă Enter: s-a salvat? (c) pe spitalul mare (copia × 4), tastează
   într-o celulă: se simte întârziere?
9. **Date scurte.** La data angajării scrie „150998”; la un concediu „15.12” (și, dacă se poate, cu ceasul calculatorului pus în
   ianuarie); la o gardă, o zi din luna următoare. Ce se salvează și unde se mai vede rândul?
10. **Marca și numărul contractului.** La angajare scrie marca „12a” și numărul contractului „123/2026”; uită-te la rezumat și apoi
    în fișă.
11. **Fără rețea.** Oprește API-ul (sau rețeaua) și apasă „Statul în PDF”, apoi „Fluturașii”: apare „Failed to fetch”? Apoi
    deschide un ecran oarecare: ce mesaj apare?
12. **Parametru legal lipsă.** Pe un spital de test, fă ca un parametru (de ex. salariul minim) să nu aibă valoare în luna de lucru
    (din administrare / direct în baza de test) și deschide „Calculul lunii”: mesajul spune ce lipsește sau doar „A apărut o problemă
    în program”?
13. **Sesiune expirată în mijlocul lucrului.** Scrie un certificat medical pe jumătate, șterge cookie-ul `salarii.sesiune`
    (F12 → Application), apasă „Adaugă certificatul”. Ce se întâmplă cu ce ai scris? După logare, ajungi la același angajat?
14. **Prima lună.** Spital nou din șablon → Luna de lucru → schimbă luna cu săgeata și apasă Enter. Întreabă ceva? Se mai poate
    schimba?
15. **Indexare greșită.** Indexează 5 angajați cu 50% în loc de 5%. Încearcă să îndrepți: a doua indexare cu 5% de la aceeași dată
    ce dă (5% sau 57,5%)? Merge un procent negativ? Cât durează îndreptarea din fișă?

De încercat în plus, dacă rămâne timp: F3 pe „Stat de plată”; mesajul „gradația ar trebui să fie N, nu M” (număr de gradație sau
număr intern?); contul Consultare (ce vede și ce poate descărca); o lună închisă: se poate vedea pontajul unui angajat?

---

# PARTEA B – Documentația față de cod

## B.0 Cum am verificat (și ce nu am verificat)

- **Mecanic, pe toate documentele** (`CLAUDE.md`, `README.md`, `docs/01`–`21`, fără `20-audit.md` și `20-audit-anexe`):
  fiecare cale de fișier scrisă între `` ` `` a fost căutată pe disc. Rezultat: toate există, în afară de nume care sunt
  generate sau apar la rulare (`versiune.txt`, `d112.xsd` ca resursă, `CITESTE-MA.txt` din arhiva de export,
  `%TEMP%/salarii_viteza.txt`, `jurnal-actualizari.txt`, `jurnal-copii.txt`). **Nicio cale moartă.**
- **Mecanic, pe `CLAUDE.md`:** 468 de nume între `` ` `` (clase, metode, setări, bucăți de rute `/api/...`) căutate în cod.
  Lipsesc doar 3, toate nume din programul vechi (`_Ok`, `SetValoareSalariuPentruCoIstoric`, `Str2Pass`). **Nicio clasă
  sau rută inventată.**
- **Citite rând cu rând:** `CLAUDE.md`, `README.md`, `.env.example`, `docs/07`, `10`, `15`, `18`, `21`, `06`; din `08`, `09`,
  `02`, `13`, `16`, `17`, `19` doar părțile cu stări („făcut”, „deocamdată”, „urmează”, „VERIFICAT?”).
- **Verificate doar mecanic (căi), necitite rând cu rând:** `docs/01`, `03`, `04`, `05`, `11`, `12`, `14`, `20-fond-handicap-d100`.
  Pentru ele nu pot spune că fiecare afirmație corespunde codului.
- **Nimic rulat.** Despre comenzi spun doar dacă au în cod ce le trebuie (comanda există, opțiunea există, scriptul există),
  nu că merg. Timpii din `docs/17` și „toate testele trec” nu sunt verificați.

Cuvinte: **VERIFICAT** = am văzut în cod sau în fișier, la rândul citat; **PISTĂ** = trebuie confirmat prin rulare sau de un om.

## B.1 `CLAUDE.md`

Fișierul e, în mare, corect la nivel de nume și locuri (vezi B.0). Ce nu mai corespunde e partea de sus (planul de la început),
care nu a fost adusă la zi, deși primul rând spune „Ține-l la zi când se ia o decizie importantă”.

| # | Gravitate | Rând | Ce scrie | Ce e de fapt | Stare |
| --- | --- | --- | --- | --- | --- |
| B1 | importantă | 109 | Testul „spital gol” „rulează la fiecare build și trebuie să treacă înainte de orice livrare” | Nu există nimic care să-l pornească singur: niciun CI în proiect (fără `.github` sau altceva), iar `tools/pachet.ps1` (scriptul de livrare) face `npm run build` (r. 26) și `dotnet publish` (r. 35), **fără `dotnet test`**. În plus, testul se sare fără bază de date (o spune chiar `CLAUDE.md:114`), deci „a trecut” poate însemna „nu a rulat”. | VERIFICAT |
| B2 | importantă | 58 și 14 | Regula 4: „Recalcularea unei luni vechi trebuie să dea același rezultat ca atunci”; volum: „~300 de luni de istoric” | Motorul refuză lunile dinainte de 2023: `src/Salarii.Calcul/CalculSalariu.Contributii.cs:312, 400` (deducerea veche „nu e implementată”), recunoscut în `docs/02-calcul-salariu.md:332`. Regula ține doar pentru 2023 încoace; din cele ~300 de luni, cele vechi se pot doar păstra, nu recalcula. Directorul de istoric nici nu e încă în copie (`CLAUDE.md:151`, întrebarea 26). | VERIFICAT |
| B3 | importantă | 8 | „Noua aplicație trebuie să aibă **toate funcționalitățile** programului vechi” | `docs/06-declaratii.md:44-48` („Ce rămâne”: L153, M500, statistica INS) și `docs/21-test-complet.md` (lipsesc: statul de avansuri, listele pentru creditori, istoricul veniturilor, plata pe card pe surse de finanțare ș.a.). Nu e greșeală de cod, dar `CLAUDE.md` nu spune nicăieri ce s-a hotărât să nu se facă. | VERIFICAT |
| B4 | importantă | 85 (și 67) | „Cheia CNP: în cloud, o cheie per spital într-un seif de chei (key vault)” | Există o singură implementare: fișiere pe disc, `CheiCnpInFisiere` (`src/Salarii.Date/CheiCnp.cs:42`). Niciun cod pentru seif de chei. `docs/07-plan-si-decizii.md:39` spune că găzduirea în cloud s-a amânat (11 dec.). Fraza din `CLAUDE.md` se citește ca fapt, dar e plan. | VERIFICAT |
| B5 | minoră | 31 | „PostgreSQL (rulat local cu Docker)” | PostgreSQL e serviciu Windows: `CLAUDE.md:274` („`postgresql-x64-19`”), `docs/07:15` („fără Docker”). În proiect nu e niciun fișier Docker. `CLAUDE.md` se contrazice singur. | VERIFICAT |
| B6 | minoră | 36-48 | „Structura țintă”: 4 proiecte în `src/` (Calcul, Domeniu, Api, Import) | `SalariiNou.slnx` are 8: lipsesc din listă `Salarii.Date`, `Salarii.Catalog`, `Salarii.Servicii`, `Salarii.Administrare` (toate folosite mai jos în același fișier). | VERIFICAT |
| B7 | minoră | 25 | „Stack tehnic (propus; Andrei îl poate schimba la început)” | Confirmat din 4 dec. (`docs/07:11`); nu mai e „propus”. | VERIFICAT |
| B8 | minoră | 216-222 | „1. **Acum:** scheletul soluției + importul DBF + motorul…” | Proiectul e la etapa 5 (instalare, copii de siguranță, test complet). Lista nu are etapa 4c din `docs/07`. Cine citește doar `CLAUDE.md` crede că proiectul e la început. | VERIFICAT |
| B9 | minoră | 131 | „Nu folosi Hallmark înainte de etapa de interfață (etapa 3)” | Etapa 3 e trecută; rândul 132 spune deja că stilul e ales. | VERIFICAT |
| B10 | minoră | 226 | „Se completează pe măsură ce proiectul crește” | Tabelul e completat (20 de rânduri). | VERIFICAT |
| B11 | minoră | 100 | „Nimic nu se șterge definitiv din greșeală” | Adevărat pentru date (ștergerile din lună cer confirmare și rămân în jurnal), dar datele **tastate și nesalvate** se pierd fără întrebare (Partea A, A1), iar prima lună a spitalului se pornește fără confirmare și nu se mai schimbă (A11). | VERIFICAT |

### Tabelul „Comenzi utile” (`CLAUDE.md:228-249`)

Toate comenzile consolei există în `src/Salarii.Administrare/Program.cs`: `spital-nou` (r. 109), `super-admin` (119),
`utilizator` (135), `sablon` (156), `import` cu `--reface` (164), `exersare` cu `--cod` (167), `migreaza` (185), `copie` (193),
`copii` (196), `verifica-copie` cu `--fisier`/`--complet` (209), `reface` cu `--fisier`/`--spital` (212). Scripturile din
`web/package.json` (`dev`, `build`, `lint`) există; `dotnet-ef` e în `dotnet-tools.json`; `global.json` pune Microsoft.Testing.Platform,
deci forma `dotnet test --solution/--project ... --filter-class` e cea potrivită. Ce nu merge „cum scrie”:

| # | Gravitate | Rând | Ce scrie | Problema | Stare |
| --- | --- | --- | --- | --- | --- |
| B12 | minoră | 245 (la fel în `docs/17-viteza.md:5-7`) | `MASURARE_VITEZA=1 dotnet test --project ...` | E scriere de bash. Pe Windows, în PowerShell sau cmd (unde lucrează Andrei și IT-ul spitalului), dă eroare. În PowerShell: `$env:MASURARE_VITEZA=1; dotnet test ...`. | VERIFICAT (sintaxa), nerulat |
| B13 | minoră | 248 | `reface --fisier <f> [--spital <cod>]` | Comanda cere tastarea cuvântului REFAC, dacă nu se dă `--da` (`Program.cs:223`). Nu scrie în tabel; un script care o cheamă fără `--da` rămâne în așteptare. `tools/instalare/Reface.ps1` o face corect (întreabă el, r. 77, apoi dă `--da`, r. 91). | VERIFICAT în cod |
| B14 | minoră | 228-249 | – | Comenzi care există și nu sunt în tabel: `spitale` (r. 74), `conturi` (r. 87), opțiunea `--ultima` la `verifica-copie`. | VERIFICAT |
| B15 | minoră | 233 | „Pornire API: `dotnet run --project src/Salarii.Api`” | Fără `.env.local` complet nu pornește cu folos; `.env.example` nu are jumătate din chei (vezi B.7). | PISTĂ |
| B16 | minoră | 231 | „Toate testele … (testele pe date reale se sar dacă `DATA_DIR` lipsește)” | Se sar și testele pe PostgreSQL (fără `DB_CONEXIUNE`), cele prin interfață (fără `npm install` sau browser) și DUKIntegrator. Un „verde” fără aceste lucruri acoperă doar motorul. Rândul ar trebui să spună cum vezi câte s-au sărit. | VERIFICAT (din `CLAUDE.md:114, 120`) |

## B.2 Documentele din `docs/`, pe rând

### `docs/02-calcul-salariu.md` (citit pe sărite: doar stările)
| # | Gravitate | Rând | Ce scrie | Ce e în cod | Stare |
| --- | --- | --- | --- | --- | --- |
| B17 | importantă (bani) | 332 | „Lunile dinainte de 2023 nu sunt suportate … motorul refuză calculul” | Adevărat (`CalculSalariu.Contributii.cs:312, 400`), dar contrazice regula 4 din `CLAUDE.md` (vezi B2). | VERIFICAT |
| B18 | importantă (bani) | 211 | Sporurile „pe gărzi”: „deocamdată calculul se oprește cu mesaj” | Adevărat: `src/Salarii.Calcul/CalculSalariu.Sporuri.cs:61-63` („nu e încă implementat”, arată numărul intern al sporului). Un spital care are un astfel de spor nu poate calcula angajatul. Nu apare în nicio listă „de făcut”. | VERIFICAT |
| B19 | minoră | 397-399 | „Neimplementat încă: verificarea salariului de încadrare față de anexele OUG 20/2016 și față de maximul pe funcție” | Pe jumătate depășit: între timp există „Verificarea încadrării” față de salariul funcției la gradație (`src/Salarii.Servicii/ServiciuIncadrare.cs`, `web/src/pagini/Incadrare.tsx`). Față de anexele OUG 20/2016 și de maxim, tot nu (și `docs/10:124-125` o spune). Cele două documente nu fac trimitere unul la altul. | VERIFICAT |
| B20 | minoră | 308, 356 | certificatele începute în 2018 și „salariul 13”: neimplementate | Recunoscut; fără urmări azi. | necercetat în cod |

### `docs/06-declaratii.md` (citit tot)
| # | Gravitate | Rând | Ce scrie | Ce e în cod | Stare |
| --- | --- | --- | --- | --- | --- |
| B21 | importantă | 44-48 | „Ce rămâne: L153 și M500 … (de verificat dacă și în ce format se mai cer); Statistica INS” | Nu există în cod (nicio rută, niciun ecran). Întrebarea 42 către specialist e fără răspuns. Până atunci, „toate funcționalitățile” (`CLAUDE.md:8`) nu e îndeplinit și nu e hotărât. | VERIFICAT |
| B22 | minoră | 9-20 | Tabelul exporturilor pune „Bancă … inclusiv format BCR” | Făcut doar lista Excel pe bancă și fișierul BCR; `docs/21` cere în plus plata pe surse de finanțare și formatul pain.001. Convenția și valuta BCR sunt întrebări fără răspuns (34, 35). | VERIFICAT (din documente) |

### `docs/07-plan-si-decizii.md` (citit tot)
| # | Gravitate | Rând | Ce scrie | Ce e de fapt | Stare |
| --- | --- | --- | --- | --- | --- |
| B23 | importantă | 43-54 | „De decis”: 4 căsuțe goale din 6 | (1) diacriticele Ş/Ţ → Ș/Ț la migrare: nehotărât și fără cod de conversie (căutarea din ecran nu suferă, `web/src/lib/format.ts:41` scoate diacriticele; rămân amestecate pe stat, fluturași, liste); (2) cine validează regulile de calcul; (3) tratarea greșelilor programului vechi (în cod sunt deja tratate, lista din `CLAUDE.md` „Greșeli cunoscute”: căsuța e de fapt depășită); (4) valorile „VERIFICAT?” (vezi B.5). | VERIFICAT |
| B24 | minoră | 58-66 | Etape cu durate: 6–10 săptămâni etapa 1, 6–8 etapa 3, 4–6 etapa 4, 3–4 etapa 4b | Istoricul git: **104 commit-uri între 4 și 14 decembrie 2026** (11 zile), de la schelet până la instalare și copii de siguranță. Estimările nu mai spun nimic. Pentru audit contează altceva: tot ce scrie „verificat” în documente a fost verificat în aceste 11 zile, de aceleași teste automate, fără un om de la salarizare (vezi B34). | VERIFICAT (`git log`) |
| B25 | minoră | 8-41 | Tabelul deciziilor | Nu e în ordinea datelor (rânduri din 9 dec. înaintea celor din 7 dec.; 11 dec. înainte de 6 dec.); două rânduri despre Docker care se bat cap în cap (r. 12 „Docker + PostgreSQL din etapa 2”, r. 15 „fără Docker”). | VERIFICAT |

### `docs/08-model-date.md` (citit pe sărite)
| # | Gravitate | Rând | Ce scrie | Ce e în cod | Stare |
| --- | --- | --- | --- | --- | --- |
| B26 | minoră | 269 | „Deocamdată statul e o listă de date (pentru ecran). PDF-ul și Excelul vin în etapa 4.” | Depășit: statul în PDF și Excel există (`src/Salarii.Servicii/Documente/`, rutele `/api/spital/luna/stat-de-plata/pdf` și `/excel`). | VERIFICAT |
| B27 | minoră | 219-220 | „Vechimea pe luni se socotește deocamdată din vechimea scrisă în fișă… calculul exact… vine cu închiderea lunii” | Depășit: închiderea lunii există și crește vechimea (`src/Salarii.Calcul/VechimeLunara.cs`). | VERIFICAT (fișierul există; regula necercetată) |
| B28 | minoră | 71 | „Urmează: ecranele (etapa 3) lucrează direct pe aceste tabele.” | Depășit: ecranele există. | VERIFICAT |
| B29 | minoră | 61 | Tabelul `ajutoare_deces` printre datele lunii | Tabelul există (`src/Salarii.Date/SalariiDbContext.cs:57, 259-261`), dar niciun serviciu sau rută din `Salarii.Servicii`/`Salarii.Api` nu-l folosește, iar `CLAUDE.md` spune că ajutorul de deces nu se mai introduce. Tabel rămas fără ecran; de văzut dacă datele importate din programul vechi mai intră prin el în calcul. | PISTĂ |
| B30 | importantă (bani) | 128-129, 157-160 | „De verificat de un specialist (marcate «VERIFICAT?»)”: CAM, primele zile la 06/51/11, baza și procentele gărzilor; setările legale „toate VERIFICAT?” | Vezi B.5: unele au fost între timp lămurite în `docs/10`, dar nici acest document, nici comentariile din șablon nu au fost aduse la zi. | VERIFICAT |
| ✓ | – | 99-100 | parola de cel puțin 12 caractere, 5 încercări greșite, blocare 15 minute | Corespunde: `src/Salarii.Catalog/ServiciiCatalog.cs:27-29`. | VERIFICAT |

### `docs/09-d112.md` (citit pe sărite)
| # | Gravitate | Rând | Ce scrie | Ce e în cod | Stare |
| --- | --- | --- | --- | --- | --- |
| B31 | importantă (declarație) | 185, 215 | „B3_7D (diferența de indemnizație pentru luna anterioară, din 07/2026) e 0 deocamdată”; „D_20a/D_21a … = 0 deocamdată” | Adevărat: `src/Salarii.Calcul/D112/AsiguratD112.cs:245`. Câmpurile sunt în vigoare din iulie 2026, deci pentru lunile care se lucrează acum. Dacă apare un certificat „în continuare” recalculat, D112 iese cu 0 fără niciun avertisment. Specialistul: „nu au avut până acum” (`docs/10:78-79`). | VERIFICAT |
| B32 | importantă (declarație) | (și `docs/10:126-132`) | Impozitul „pune tot la sediul principal (F1); secțiunea F2 nu se folosește” | Adevărat: `src/Salarii.Calcul/D112/AngajatorD112.cs:6-9, 159`. Specialistul a răspuns că impozitul **se declară separat pe sediile secundare**. Dacă spitalul are sedii secundare, D112 e greșită la secțiunea F și impozitul ajunge la alt buget local. Nu oprește nimic și nu avertizează. | VERIFICAT |
| B33 | minoră | 47 | CAM 2,25% „confirmat de documentul ANAF” | `docs/07:51` și `docs/08:128` îl țin încă la „de verificat”, iar `docs/10:12` îl dă „Lămurit”. Trei documente, două stări. | VERIFICAT |

### `docs/10-intrebari-pentru-specialist.md` (citit tot) – vezi și B.5 și B.8
| # | Gravitate | Rând | Ce scrie | Ce e de fapt | Stare |
| --- | --- | --- | --- | --- | --- |
| B34 | importantă | 5 | „Ultima actualizare: 11 decembrie 2026. Întrebările încă deschise (și cele noi, 40–42)…” | Documentul are secțiuni din 12 și 13 decembrie (întrebările 43–49, r. 157-196). Fișierul trimis specialistului, `docs/Intrebari salarii - runda 2.txt`, e din 11 dec., deci 43–49 (între ele reguli care mișcă bani: 44–46, 48) **nu au plecat încă la nimeni**. | VERIFICAT |
| B35 | importantă (bani) | 47-53 | Întrebarea 8: specialistul spune 100% la codul 02; „De lămurit” | Șablonul are 80%: `src/Salarii.Date/Sabloane/sablon-national.json:159-160`. Un spital nou pornește cu o valoare pe care singurul specialist întrebat o contrazice. | VERIFICAT |
| B36 | minoră | 43, 54 | Întrebările 7 (cine plătește la 06/51/11) și 9 (gărzile la salariul din martie 2018): „Lămurit” | Comentariile din șablon spun încă altceva: `sablon-national.json:155` („VERIFICAT? în special codurile 06, 51 și 11…”) și `:216-217` („aici baza e salariul tarifar curent. VERIFICAT? baza și procentele”), deși datele de dedesubt sunt cele noi. Cine citește șablonul nu știe ce e lămurit. | VERIFICAT |

### `docs/13-recapitulatie-si-nota-contabila.md` (citit pe sărite)
| # | Gravitate | Rând | Ce scrie | Ce e în cod | Stare |
| --- | --- | --- | --- | --- | --- |
| B37 | importantă | 93-96 | „Nota unei luni închise se reface cu rândurile de acum (programul vechi păstra valorile…)” | Adevărat prin construcție: `src/Salarii.Servicii/Contabilitate/NotaContabila.cs:30` primește definiția de acum a rândurilor. O lună închisă își poate schimba nota contabilă (conturi, articole) după ce a fost predată la contabilitate, dacă cineva modifică rândurile. La fel, semnăturile statului și datele pentru declarații se iau „cu valoarea de acum” (`CLAUDE.md`, note tehnice). E hotărât așa, dar nu e spus utilizatorului. | VERIFICAT (document + semnătura metodei), PISTĂ efectul |

### `docs/15-finisare-interfata.md` (citit tot)
| # | Gravitate | Rând | Ce scrie | Ce e în cod | Stare |
| --- | --- | --- | --- | --- | --- |
| B38 | minoră | 83 față de 106 | r. 83: există bifa „Indexează și salariile funcțiilor din nomenclator”; r. 106: „Indexarea nu schimbă salariile funcțiilor” | Bifa există (`web/src/pagini/Indexare.tsx:230-240`); rândul 106 a rămas din varianta dinainte. Documentul se contrazice. | VERIFICAT |
| B39 | importantă | cerințele de tastatură | Săgeți în tabele, scurtătură pentru luna următoare/anterioară, sortare și filtrare pe coloane | Săgețile merg doar în lista angajaților (`web/src/lib/tastatura.ts:118-135`, folosit numai în `Angajati.tsx:227`); celelalte nu există. Amănunte în Partea A, A.4 și A16. | VERIFICAT |

### `docs/16-liste-lunare.md`, `docs/17-viteza.md`
| # | Gravitate | Rând | Ce scrie | Ce e de fapt | Stare |
| --- | --- | --- | --- | --- | --- |
| B40 | minoră | `16`: 98-102 | „Urmează”: centralizatoare pe mai multe luni, liste de prime, statul de funcții, raportări statistice – „după răspunsul specialistului la întrebarea 42 și 41” | Fără răspuns; nefăcute. | VERIFICAT |
| B41 | minoră | `17`: 14-30 | Tabelul cu timpi (calculul lunii 1,4 s la ~1.200 de angajați etc.) | Nu am rulat nimic; cifrele sunt de pe calculatorul de dezvoltare, o singură măsurare (12 dec.). Măsoară serverul, **nu și ecranul**: „Pontajul tuturor” cu ~11.000 de câmpuri în pagină nu e măsurat nicăieri (Partea A, A10). | PISTĂ |

### `docs/18-test-cu-utilizator.md` (citit tot)
| # | Gravitate | Rând | Ce scrie | Ce e de fapt | Stare |
| --- | --- | --- | --- | --- | --- |
| B42 | importantă | tot documentul | Ghid pentru testul cu un om de la salarizare, 14 sarcini | E un ghid, nu un rezultat: nu există nicăieri în proiect notițe sau concluzii ale unui test cu un om. „Repetiția” e automată (`RepetitieTestInterfataTeste`). Cele 14 sarcini nu ating: pontajul, primele, „Alte sume”, schimbarea salariului sau a funcției, corectarea și ștergerea, cumulul de funcții. Regula de produs „poate un contabil să facă asta singur?” nu a fost încă pusă la probă cu un contabil. | VERIFICAT (lipsa) |
| ✓ | – | – | 28 de angajați inventați, 14 sarcini | Corespunde: `tests/Salarii.Teste/MultiSpital/SpitalExersareTeste.cs:33, 44` (29 după sarcina 3: r. 96, 114). | VERIFICAT |

### `docs/19-instalare-spital.md` (citit pe sărite)
| # | Gravitate | Rând | Ce scrie | Ce e în cod | Stare |
| --- | --- | --- | --- | --- | --- |
| ✓ | – | 92 | „47 de tabele” | `SalariiDbContext.cs` are 47 de `DbSet`. | VERIFICAT |
| ✓ | – | – | avertismente la copie mai veche de 26 de ore și probă mai veche de 35 de zile; ștergerea spitalului la 30 de zile | `src/Salarii.Catalog/Copii/StareCopii.cs:64, 67`; `src/Salarii.Catalog/ServiciuAdministrare.cs:125`. | VERIFICAT |
| B43 | minoră | 92 | „147.221 de rânduri”, „proba completă din consolă reușește” | Rezultat al unei rulări; nu l-am putut verifica. | PISTĂ |

### `docs/21-test-complet.md` (citit aproape tot)
| # | Gravitate | Rând | Ce scrie | Ce e de fapt | Stare |
| --- | --- | --- | --- | --- | --- |
| B44 | critică | 66-73 | „De hotărât: gradația la trecerea într-o tranșă nouă de vechime” | Nehotărât și nereparat; oprește închiderea lunii (Partea A, A0). | VERIFICAT |
| B45 | importantă | 76-90 | Lista de „mărunțișuri” găsite la test | Cel puțin două sunt încă în cod: textul „Declarația are o greșeală; … după ce le reparați” (`web/src/pagini/D112.tsx:123`) și greșeala 500 la un parametru lipsă (`src/Salarii.Date/ConversieMotor.cs:549`, `src/Salarii.Calcul/DeducereDinParametri.cs:31, 59`; Partea A, A8). Documentul le dă ca găsite, nu ca reparate: corect, dar nimeni nu le urmărește (nu sunt în nicio listă cu stare). | VERIFICAT |
| B46 | importantă | 107-126 | „De făcut” și „De confirmat că nu mai trebuie” | 7 grupe de lucrări neîncepute (plata pe card pe surse de finanțare și pain.001, sursa de finanțare ca listă, operații în masă, listele pentru rezidenți/OUG 63, drepturi pe meniuri, contractul tipărit). Două ating sumele: **grila sporului de vechime și plafonările sporurilor „se importă și se aplică, nu se pot vedea sau corecta”** (r. 116-117), deci un spital nu-și poate îndrepta singur o tranșă greșită; și sursa de finanțare e text liber, deci recapitulația și nota contabilă pot despărți aceeași sursă scrisă în două feluri (r. 111-112). `CLAUDE.md` nu le pomenește. | VERIFICAT (din document) |

### Documente necitite rând cu rând
`docs/01`, `03`, `04`, `05`, `11`, `12`, `14`, `20-fond-handicap-d100`: doar verificarea căilor (toate există). `docs/01:24` și
`docs/04:3` spun „120 de setări” (ale programului vechi; tabelul din `docs/04` are 120 de rânduri), iar programul nou are 63 de
setări cu nume în `src/Salarii.Domeniu/SetariSpital.cs`. Nu e contradicție, dar nicăieri nu scrie ce s-a întâmplat cu celelalte 57
(scoase, devenite parametri legali sau nomenclatoare). Pentru un spital care se mută, asta e o întrebare firească. **PISTĂ.**

## B.3 Contradicții între documente (pe scurt)

1. **Docker:** `CLAUDE.md:31` și `docs/07:12` (cu Docker) față de `docs/07:15` și `CLAUDE.md:274` (serviciu Windows). În cod: fără Docker.
2. **CAM 2,25%:** „lămurit/confirmat” (`docs/10:12`, `docs/09:47`) față de „de verificat” (`docs/07:51`, `docs/08:128`).
3. **Concediile medicale 06/51/11 și baza gărzilor:** „lămurit” (`docs/10:43, 54`) față de „VERIFICAT?” (`docs/07:51-52`,
   `docs/08:128-129`, comentariile din `sablon-national.json:155, 216-217`).
4. **Indexarea și salariile funcțiilor:** `docs/15:83` față de `docs/15:106` (același document).
5. **Recalcularea lunilor vechi:** regula 4 din `CLAUDE.md:58` față de `docs/02:332` (nimic înainte de 2023).
6. **Verificarea salariului de încadrare:** „neimplementat” (`docs/02:397`, `docs/10:124-125`) față de „Verificarea încadrării”
   descrisă ca făcută în `CLAUDE.md` (note tehnice) – sunt două verificări diferite, dar documentele nu o spun.
7. **Cloud:** „varianta principală” (`CLAUDE.md:67`, `docs/07:18`) față de „se amână” (`docs/07:39`); în cod nu e nimic de cloud
   (B4). Regula „nu folosi nimic care merge doar într-una din variante” e respectată doar pentru că a doua variantă nu există încă.
8. **Numerotarea:** două documente cu numărul 20 (`20-audit.md`, `20-fond-handicap-d100.md`); `docs/10:5` cu data veche (B34).

## B.4 Cifrele citate

| Cifră | Unde scrie | Ce am găsit | Stare |
| --- | --- | --- | --- |
| ~1.100 de angajați (volum de referință) | `CLAUDE.md:14` | Copia are 295 de angajați activi și 1.125 de fișe (`docs/21:25-27`); testul de viteză înmulțește copia cu 4 (~1.200 activi, `docs/17:9-10`). Cifra de 1.100 seamănă cu numărul de fișe, nu de activi. Nicio măsurare pe ecran la acest volum. | VERIFICAT în documente |
| ~300 de luni de istoric | `CLAUDE.md:14` | Istoricul nu e în copie (`CLAUDE.md:151`); motorul nu calculează înainte de 2023 (B2). Neîncercat. | VERIFICAT |
| 120 de setări | `docs/01:24`, `docs/04:3` | 120 în programul vechi; 63 cu nume în programul nou. | VERIFICAT |
| 234 de tabele vechi | `docs/03:3` | Neverificat. | – |
| 47 de tabele noi | `docs/19:92` | 47 de `DbSet`. | VERIFICAT |
| 28 de angajați de exersare, 14 sarcini | `CLAUDE.md`, `docs/18` | Corespund. | VERIFICAT |
| 12 caractere / 5 încercări / 15 minute | `docs/08:99-100` | Corespund. | VERIFICAT |
| 26 de ore / 35 de zile / 30 de zile | `CLAUDE.md`, `docs/19`, `docs/14` | Corespund. | VERIFICAT |
| PDFsharp 6.2.4 fixat | `CLAUDE.md` | `src/Salarii.Servicii/Salarii.Servicii.csproj:10` (`[6.2.4]`). | VERIFICAT |
| Sesiune | (nu scrie în documente) | 8 ore, cu prelungire: `src/Salarii.Api/Program.cs:59-60`. Un om care lasă ecranul deschis peste prânz nu e deconectat; unul care lasă un formular început peste noapte îl pierde la salvare. De spus în ghid. | VERIFICAT |

## B.5 Ce e încă deschis – numărat

### Numărătoarea
| Unde | Câte | Ce sunt |
| --- | ---: | --- |
| `docs/07-plan-si-decizii.md:43-54`, „De decis” | **4** din 6 nebifate | diacriticele; cine validează calculul; greșelile programului vechi; valorile „VERIFICAT?” |
| Semne „VERIFICAT?” în `src/Salarii.Date/Sabloane/sablon-national.json` | **5** locuri (r. 6, 155, 217, 282, 304) | acoperă **9 grupe de valori**: CAM; cine plătește la 06/51/11; procentul la 02/03/04; baza și procentele gărzilor; articolul bugetar 59.40; indemnizația de hrană 347 lei și plafonul 6.000; neplata primei zile de concediu medical; plafonul sporului de doctorat 500 lei; bursa rezidenților 670 / 7.100 |
| „VERIFICAT?” / „De verificat” în documente | **4** locuri (`docs/07:51-54`, `docs/08:128-129`, `docs/08:157-160`, `docs/08:357-359`) | aceleași valori, plus procentele la 02, 03 și 04 „de verificat cu legea” |
| `docs/10-intrebari-pentru-specialist.md` | **30 din 49** întrebări neînchise | 2, 8, 14, 16, 24, 25 (în parte), 26–49. Dintre ele 43–49 nici nu au fost trimise (B34). 19 sunt tăiate ca „lămurit” |
| `docs/21-test-complet.md` | 1 „De hotărât” (gradația) + 8 mărunțișuri + 7 grupe de lucrări „De făcut” + lista „De confirmat că nu mai trebuie” | vezi B44–B46 |
| `docs/06`, `docs/16`, `docs/13` | 3 liste „Ce rămâne / Urmează / De făcut mai târziu” | L153, M500, INS; centralizatoare pe mai multe luni; păstrarea notei contabile la închidere |
| TODO / FIXME / HACK / XXX în `src`, `web/src`, `tools`, `tests` | **0** | Lucrurile nefăcute sunt scrise în documente și în mesaje („nu e încă implementat”), nu ca semne în cod |

Din cele 9 grupe de valori „VERIFICAT?”, 7 au între timp răspuns în `docs/10` (CAM – întrebarea 1; prima zi – 3; hrana – 4;
doctoratul – 5; bursa – 6; 06/51/11 – 7; baza gărzilor – 9). **Semnele nu au fost scoase** nici din șablon, nici din `docs/07`
și `docs/08`, deci nimeni nu poate spune dintr-o privire ce mai e cu adevărat de verificat. Rămân neconfirmate: procentul la
codul 02, articolul bugetar 59.40, procentele gărzilor (100 / 125 / 150, `sablon-national.json:219-221`; răspunsul la
întrebarea 9 vorbește doar despre bază).

### Cele care mișcă bani (sau cifre din declarații)

| # | Ce e deschis | Unde scrie | Ce face programul acum | De ce mișcă bani |
| --- | --- | --- | --- | --- |
| D1 | **Gradația la tranșa nouă de vechime** | `docs/21:66-73` | Oprește închiderea; gradația nu se pune singură; salariul nu crește cu ea | Salariul de încadrare al omului rămâne cel vechi până îl schimbă cineva de mână; luna stă neînchisă |
| D2 | **Procentul la concediul medical cod 02** (accident de muncă): 80% sau 100% | `docs/10:47-53` și întrebarea 37; `docs/08:357-358` | 80% (`sablon-national.json:159-160`) | 20% din indemnizație, la fiecare accident de muncă |
| D3 | **Cod 04, boală profesională:** „100% în primele 30 de zile” | `docs/10:47-49`, `docs/08:359` | Șablonul are zilele 0–30 la 100% plătite de unitate (`sablon-national.json:163-164`), iar numărătoarea pornește de la 0 (`src/Salarii.Calcul/CalculSalariu.ConcediiMedicale.cs:123-133`), adică **31 de zile**, nu 30. La 01 (0–4 = 5 zile) și 02/03 (0–2 = 3 zile) aceeași scriere iese bine | O zi plătită de spital la 100% în loc de fond la 80%. **PISTĂ**: de confirmat cu legea și cu datele din programul vechi (CONFCM) |
| D4 | **Suma netaxabilă de 200 de lei la salariul minim** – condițiile | `docs/10:15-22` (întrebarea 2: specialistul a răspuns la altceva) | Aplică regula scrisă de program după lege, neconfirmată de nimeni | CAS, CASS, impozit și CAM la toți cei cu salariul minim |
| D5 | **Indemnizația de hrană în pragul deducerii personale** | întrebarea 36 (`docs/10:142-143`) | Specialistul: nu intră; programul vechi: intra. Fără răspuns la a doua întrebare | Deducerea, deci impozitul, la cei cu venituri mici |
| D6 | **Neplata primei zile la codurile 02, 03, 04** | întrebarea 39 (`docs/10:146`) | Depinde de `ScutitNeplataPrimaZi` pe tipul de concediu (`src/Salarii.Calcul/CalculSalariu.ConcediiMedicale.cs:73`), cu valori neconfirmate | O zi de indemnizație la fiecare astfel de certificat |
| D7 | **Reținerile SMSR și FSMAPR** – ce sunt și dacă se scad din baza impozitului | întrebarea 31 (`docs/10:104-105`) | Se scad doar la funcția de bază (după lege), fără să se știe ce sunt | Impozitul celor care le au |
| D8 | **Diferențele de salariu pentru luni trecute** (restanțe, hotărâri) | întrebarea 30 (`docs/10:102-103`) | Se pun la luna curentă | În D112 ar trebui poate declarate la E3, pe lunile lor; schimbă contribuțiile și plafoanele pe luni |
| D9 | **CAS și CASS plătite de spital până la salariul minim** (timp parțial), codurile 458/459 | întrebarea 32 (`docs/10:106-108`) | Structura ANAF le cere, schema nu le are; fără răspuns | Sume datorate de spital și rânduri de obligații în D112 |
| D10 | **Accidentele de muncă: suma de recuperat (C1_7)** | întrebarea 33 (`docs/10:109-110`) | Fără răspuns | Bani de recuperat de la casa de pensii |
| D11 | **Impozitul pe sediile secundare** | `docs/10:126-132`, întrebarea 38 | Tot impozitul la sediul principal; F2 nefolosit (`src/Salarii.Calcul/D112/AngajatorD112.cs:6-9`) | Impozitul ajunge la alt buget local decât trebuie (B32) |
| D12 | **Certificate „în continuare” recalculate** (câmpuri D112 din 07/2026) | `docs/10:78-79`, `docs/09:185, 215` | 0, fără avertisment (`src/Salarii.Calcul/D112/AsiguratD112.cs:245`) | Diferența de indemnizație nedeclarată (B31) |
| D13 | **Vărsământul pentru persoanele cu handicap:** concediul medical în numărul mediu; contractele doar de gărzi; angajații cu handicap pe zile și normă | întrebările 44, 45, 46 (`docs/10:170-176`), netrimise | Regulile alese de program după Ordinul 1001/2022, diferite de programul vechi | Suma lunară plătită de spital (D100, cod 810) |
| D14 | **Sume plătite greșit într-o lună închisă** | întrebarea 48 (`docs/10:182-186`), netrimisă | Rectificativa D112 doar pentru date, nu pentru sume; banii se îndreaptă în luna de lucru | Cum se corectează un salariu plătit greșit și ce se declară |
| D15 | **Ajutorul de deces** | întrebarea 43 (`docs/10:159-163`), netrimisă | Nu se introduce (tabelul `ajutoare_deces` a rămas, B29) | Dacă spitalul îl mai plătește, lipsește din program |
| D16 | **Sporurile „pe gărzi”** | `docs/02:211` | Calculul angajatului se oprește (`src/Salarii.Calcul/CalculSalariu.Sporuri.cs:61-63`) | Angajatul nu poate fi calculat deloc |
| D17 | **Fișierul BCR: convenția și valuta; din ce cont se plătește** | întrebările 34, 35 (`docs/10:134-138`) | Valori puse de spital în ecran, fără model confirmat | Fișierul de plată poate fi respins de bancă în ziua de salarii |
| D18 | **Nota contabilă a unei luni închise se reface cu rândurile de acum** | `docs/13:93-96` | Așa e făcut (B37) | Conturile unei luni deja predate se pot schimba |

Mai sunt deschise, fără bani direct: zilele de prestații din D112 (întrebarea 28), data certificatului inițial din afara
programului (29), contractele suspendate toată luna în D112 (14: programul le declară, spitalul nu le declara; „rămâne așa,
de spus utilizatorilor”), declarantul și rectificativele (25), copiile lunare din programul vechi și o D112 acceptată (26, 27 –
fără ele nu se poate face rularea în paralel pe mai multe luni), listele pentru creditori și rapoartele folosite (41, 42),
articolul bugetar 59.40 (47), temeiurile legale pentru transparență (49).

## B.6 „Nefăcut” recunoscut în cod

Nu există niciun TODO / FIXME / HACK în cod. Recunoașterile sunt în texte:

- `src/Salarii.Calcul/CalculSalariu.Sporuri.cs:63` – sporurile pe gărzi: „nu e încă implementat” (mesaj pe care îl vede contabilul).
- `src/Salarii.Calcul/CalculSalariu.Contributii.cs:312, 400` – deducerea personală dinainte de 2023.
- `src/Salarii.Calcul/D112/AsiguratD112.cs:245` – diferența de indemnizație pentru luna anterioară: „0 deocamdată”.
- `src/Salarii.Calcul/D112/AngajatorD112.cs:9` – F2 (sediile secundare) nefolosit.

## B.7 `README.md` și `.env.example`

| # | Gravitate | Unde | Ce scrie | Ce e de fapt | Stare |
| --- | --- | --- | --- | --- | --- |
| B47 | minoră | `README.md` (11 rânduri) | Pomenește doar `CLAUDE.md`, `docs/`, `legacy/` și `tools/anonimizare.py` | Corect, dar de la începutul proiectului: nimic despre `src/`, `web/`, `tests/`, cum se construiește, cum se pornește, cum se instalează la spital (`tools/instalare/CITESTE.md`). Un om nou (sau un IT de spital) nu află de aici nimic folositor. | VERIFICAT |
| B48 | importantă | `.env.example` (15 rânduri) | 5 chei: `DATA_DIR`, `DB_CONEXIUNE`, `CHEI_CNP_DIR`, `CATALOG_BAZA`, `PREFIX_BAZE_SPITALE` | Programul mai citește: `COPII_DIR`, `CHEIE_COPII`, `PG_BIN`, `CHEI_SESIUNI_DIR`, `INTERFATA_DIR`, `FONTURI_PDF_DIR`, `DUKINTEGRATOR_DIR`, `CAPTURI_DIR`, `MASURARE_VITEZA`, `SALARII_SETARI`. Fără `COPII_DIR` avertismentele despre copii de siguranță nici nu apar (`CLAUDE.md`, note tehnice), deci cine pornește după model nu află că nu are copii. | VERIFICAT (cheile, prin căutare în cod) |
| B49 | minoră | `.env.example:3, 11` | Căi `C:\Users\andre\Downloads\...` | Calea personală a proprietarului e în git; la un produs de vândut, modelul trebuie să fie neutru. | VERIFICAT |
| B50 | minoră | `.env.example:5-7` | „(etapa 2)”, `Database=salarii_dev`, `Username=postgres` | „Etapa 2” e depășită; `salarii_dev` nu e folosit nicăieri altundeva (catalogul e `salarii_catalog`, spitalele `salarii_<cod>`); modelul îndeamnă la contul `postgres` (stăpânul serverului de baze de date) și pentru lucrul de zi cu zi. De văzut ce cont folosește instalarea de la spital (`docs/19`). | VERIFICAT / PISTĂ |
| B51 | minoră | `.env.example` | Tot fișierul e fără diacritice | Mărunt, dar e singurul loc. | VERIFICAT |

## B.8 Răspunsurile specialistului (`docs/10`) se văd în cod?

| Întrebarea | Răspuns | În cod / în șablon | Stare |
| --- | --- | --- | --- |
| 7 – cine plătește la 06, 11, 51 | 06: primele 5 zile unitatea; 11 și 51: tot unitatea | `sablon-national.json:167-168, 173, 181` – așa e | VERIFICAT, corespunde |
| 8 – procentele la 02 / 03 / 04 | 02: 100%; 03: 80%; 04: 100% în primele 30 de zile | 03 corespunde (r. 161-162); **02 e 80%** (r. 159-160; D2); 04 are 31 de zile (r. 163; D3) | VERIFICAT, **nu corespunde la 02**, PISTĂ la 04 |
| 9 – gărzile la salariul din martie 2018 | da | `sablon-national.json:219-221` (`SalT201803`); comentariul de deasupra (r. 216-217) spune încă invers (B36) | VERIFICAT, corespunde (comentariu vechi) |
| 10 – orele suplimentare | lămurit | `sablon-national.json:308` (`BazaOreSuplimentare: SalT201803`) | VERIFICAT (valoarea; regula necercetată) |
| 14 – contractele suspendate toată luna | spitalul nu le declara | Programul le declară (`src/Salarii.Calcul/D112/AsiguratD112.cs:61-64`), cu bună știință („rămâne așa”) | VERIFICAT, diferență hotărâtă, de spus utilizatorilor |
| 16 – certificate în continuare recalculate | „rămâne de tratat când apare un caz” | 0 (D12) | VERIFICAT, nefăcut |
| 23 – deducerea: partea întreagă | da | Scris la fel în `CLAUDE.md`; codul necitit de mine în acest audit | PISTĂ |
| 24 – verificarea față de OUG 20/2016 | „rămâne utilă” | Nu există; există doar verificarea față de salariul funcției (B19) | VERIFICAT, nefăcut |
| 25 – impozitul pe sedii secundare | se declară separat | Nu (D11) | VERIFICAT, nefăcut |
| 1, 3, 4, 5, 6 (CAM, prima zi, hrana, doctoratul, bursa) | confirmate | Valorile sunt în șablon, dar tot cu semnul „VERIFICAT?” (`sablon-national.json:304`) | VERIFICAT (semnul rămas); valorile necomparate una câte una |

Celelalte întrebări „lămurite” (11–13, 15, 17–22) nu le-am urmărit în cod.

## B.9 Partea B pe scurt

1. Numele din `CLAUDE.md` sunt la zi (nicio cale, clasă sau rută moartă din 468 verificate). Partea de sus a fișierului (stack
   „propus”, Docker, structura cu 4 proiecte, „Acum: etapa 1”) e de la începutul proiectului.
2. Două afirmații din `CLAUDE.md` sunt **mai tari decât ce face codul**: „testul rulează la fiecare build și trebuie să treacă
   înainte de orice livrare” (nimic nu-l pornește; scriptul de livrare nu rulează teste; fără bază se sare) și „recalcularea
   unei luni vechi dă același rezultat” (nimic înainte de 2023).
3. Documentele nu țin pasul între ele: ce e „lămurit” în `docs/10` e încă „VERIFICAT?” în șablon, în `docs/07` și `docs/08`.
4. **30 din 49** de întrebări către specialist sunt neînchise, iar 7 dintre ele (43–49) nu au fost încă trimise. 18 lucruri
   deschise mișcă bani sau cifre din declarații (tabelul din B.5); cele mai grele: gradația (D1), codul 02 (D2), suma
   netaxabilă de 200 de lei (D4), sediile secundare (D11).
5. Testul cu un om de la salarizare (`docs/18`) nu a lăsat nicio urmă în proiect că ar fi avut loc; tot ce e „verificat” e verificat de teste automate scrise în
   aceleași 11 zile ca programul.
