# SalariiNou – program de salarizare pentru spitale

Acest fișier e citit de Claude Code la începutul fiecărei sesiuni. Ține-l la zi când se ia o decizie importantă.

## Ce construim

O aplicație web modernă de salarizare pentru spitalele publice din România, care înlocuiește programul vechi
„Salarii” scris în Visual FoxPro 9 (aflat în `legacy/`). Noua aplicație trebuie să aibă **toate funcționalitățile**
programului vechi, să fie mult mai ușor de folosit și să poată fi vândută și întreținută pentru mai multe spitale
de acum înainte.

- Proprietar: Andrei (firma familiei deține drepturile asupra programului vechi; putem folosi tot codul).
- Utilizatori finali: personalul de la salarizare și contabilitate din spitale. Nu sunt tehnici.
- Volum de referință: un spital cu ~1.100 de angajați, ~300 de luni de istoric.

## Cum lucrezi cu Andrei

- Andrei nu are pregătire IT. Explică-i în română, simplu, fără jargon; spune ce ai făcut și ce urmează.
- Lucrează în pași mici, verificabili. Înainte de o decizie mare (arhitectură, bibliotecă nouă, schimbare de plan)
  propune variantele pe scurt și așteaptă răspunsul.
- Rulează testele înainte să spui că ceva e gata. Nu spune „funcționează” fără să fi verificat.
- Fă commit-uri mici, cu mesaje clare în română (ex. „Motor calcul: spor de vechime + teste”).
- Nu urca niciodată date reale sau anonimizate în git (vezi „Date” mai jos).

## Stack tehnic (propus; Andrei îl poate schimba la început)

| Strat | Alegere |
| --- | --- |
| Motor de calcul | C# / .NET (ultima versiune LTS), bibliotecă separată, fără acces la baza de date |
| API | ASP.NET Core Web API |
| Bază de date | PostgreSQL (serviciu Windows la dezvoltare și la spital), EF Core |
| Interfață | React + TypeScript + Vite + Tailwind, componente shadcn/ui |
| Rapoarte | PDF (state de plată, fluturași), Excel (liste) |
| Teste | xUnit pentru motor și API; teste „golden” pe datele din programul vechi |

Structura:

```
src/Salarii.Calcul/     motorul de calcul (intrări -> rezultate, funcții pure, testabile), D112, D100
src/Salarii.Domeniu/    entități: angajat, contract, spor, concediu, gardă, reținere, lună de calcul
src/Salarii.Date/       baza de date a unui spital (EF Core, migrări, șablonul național, entități -> motor)
src/Salarii.Catalog/    catalogul: spitalele, conturile, rolurile, cheile CNP, copiile de siguranță, administrarea
src/Salarii.Servicii/   ce se face pe baza unui spital: personal, luna, calcul, închidere, documente, declarații
src/Salarii.Api/        API web, autentificare, roluri, jurnale, siguranță; servește și interfața
src/Salarii.Import/     import din fișierele DBF ale programului vechi și din Excel
src/Salarii.Administrare/  consola de administrare (spital nou, migrări, copii, import)
web/                    interfața React
tests/                  teste unitare + teste golden
tools/                  scripturi ajutătoare (anonimizare.py)
docs/                   specificații
legacy/                 codul programului vechi, extras ca text (doar citire)
```

## Reguli de domeniu care nu se negociază

1. **Bani = `decimal`**, niciodată `double`/`float`.
2. **Rotunjirea** se face ca în programul vechi: la leu întreg, cu `MidpointRounding.AwayFromZero`
   (așa rotunjește `Round()` în FoxPro), în aceleași puncte din calcul. Diferențele de 1 leu contează.
3. **Parametrii legali au perioadă de valabilitate** (de la / până la): salariu minim, salariu mediu, procente
   CAS/CASS/șomaj/CAM, cota de impozit, grila de deducere personală, plafoane, sporuri. O lege nouă = date noi,
   nu cod nou, ori de câte ori se poate.
4. **Recalcularea unei luni vechi** trebuie să dea același rezultat ca atunci (folosește parametrii acelei luni). E vorba de
   lunile calculate de acest program; lunile dinaintea pornirii unui spital sunt istoric adus din programul vechi și nu se
   recalculează, deci valorile legale dinainte de 2026 nu se introduc (auditul, L4).
5. **Contribuțiile la cumul de funcții** se calculează la nivel de CNP, nu de contract (vezi `docs/02-calcul-salariu.md`).
6. **Multi-spital**: fiecare spital are datele, setările și utilizatorii lui, complet separate: **o bază de date
   PostgreSQL pentru fiecare spital** (decizie decembrie 2026).
7. **Securitate**: parole hash-uite (ASP.NET Identity), roluri, jurnal de audit pentru orice modificare de date
   salariale, CNP-uri criptate în baza de date. Firma deține certificare ISO 27001; aplicația trebuie să o respecte.

## Găzduire și onboarding spitale

**Decizie (2026-12-04):** varianta principală este **cloud (SaaS)**: o singură aplicație pentru toate spitalele,
cu o bază de date separată pentru fiecare spital. Aplicația trebuie să poată fi instalată și **local, pe serverul
unui spital**, pentru spitalele care cer ca datele să nu iasă din unitate. Același cod, aceeași configurare;
diferă doar instalarea. Nu folosi nimic care merge doar într-una din variante.

**Modulul de administrare (super-admin, folosit de Andrei)** face parte din produs. Un spital nou se pune în
funcțiune **complet din interfață**, fără intervenție tehnică:

1. Adăugare spital: nume, CUI, adresă; se creează automat baza lui de date, cu migrările aplicate, și cheia lui
   de criptare a CNP-urilor.
2. Configurare: structura (secții, locuri de muncă), funcții, sporuri, gărzi, rețineri, setări, parametrii lunii.
   Pornește de la un șablon cu nomenclatoarele naționale și valorile legale curente.
3. Import date: din programul vechi FoxPro (DBF, cu același importer ca în dezvoltare) sau din Excel, după un
   șablon descărcabil. Importul arată ce a găsit și ce probleme are înainte să scrie ceva.
4. Utilizatori și roluri pentru spital.
5. Prima lună: calcul de verificare și comparare cu ce aveau înainte, cu raport de diferențe.
6. Dezactivare / export complet al datelor unui spital (cerință GDPR la încetarea contractului).

Cheia CNP: în cloud, o cheie per spital într-un seif de chei (key vault), nu în baza de date; la instalarea
locală, fișierul-cheie pe serverul spitalului.

## Utilizatorii și simplitatea (regulă de produs)

Aplicația e folosită zilnic de contabili și de personalul de la salarizare, nu de programatori. Orice ecran se
judecă după întrebarea: „poate un contabil să facă asta singur, fără să sune pe cineva?”

- Termenii lor, în română cu diacritice: marcă, stat de plată, spor de vechime, pontaj, reținere, închidere de lună.
  Niciun termen tehnic în interfață (fără „ID”, „null”, „eroare 500”).
- Fluxuri ghidate, pas cu pas, pentru operațiile importante: angajare, modificare de încadrare, încetare de
  contract, introducerea lunii, calculul lunii, închiderea lunii.
- Mesaje de eroare care spun ce e greșit, la ce angajat și cum se repară
  (ex. „Marca 1234: concediul medical se suprapune cu concediul de odihnă pe 12–14 sept.”).
- Validare înainte de calcul: lista de probleme se vede înainte de „Calculează luna”, nu după.
- Nimic nu se șterge definitiv din greșeală; modificările de date salariale rămân în jurnalul de audit.
- Datele importate și cele introduse manual sunt tratate identic: aplicația nu depinde de date venite din
  programul vechi.

## Testul „spital gol” (obligatoriu)

Pe lângă testele golden pe datele vechi, există un test automat de la cap la coadă care pornește **fără niciun
dat importat**: creează un spital nou, îl configurează din șablon, introduce angajați prin API (așa cum ar face
interfața), calculează luna, generează statul de plată și verifică sumele cu valori calculate de mână. Testul
rulează cu toate celelalte (`dotnet test`) și trebuie să treacă înainte de orice livrare: `tools/pachet.ps1` rulează
toate testele în modul livrare (`SALARII_LIVRARE=1`, `tests/Salarii.Teste/Livrare.cs`), în care un test care s-ar sări
(lipsește baza, copia de date, DUKIntegrator, browserul) pică, și nu face pachetul dacă ceva nu trece. Nu există un
server de build separat. Din etapa 3 se adaugă aceeași verificare prin interfață.

A doua poveste, cu cazuri mai grele (salariu schimbat prin indexare în mijlocul lunii, o diferență de net), e
`SpitalGolCazuriGreleTeste.cs`, în același dosar. Testul principal este `tests/Salarii.Teste/SpitalGol/SpitalGolTeste.cs` (rulare singur:
`dotnet test --project tests/Salarii.Teste --filter-class "*SpitalGolTeste"`). Are nevoie de PostgreSQL
(`DB_CONEXIUNE`); fără bază se sare (în modul livrare pică). Un test nou care cere ceva de pe calculator se sare cu
`Livrare.SkipWhen`/`SkipUnless`, nu cu `Assert.Skip`. Când o regulă de calcul
se schimbă intenționat, sumele așteptate și comentariile cu socoteala lor se actualizează împreună.

Aceeași poveste prin interfață: `tests/Salarii.Teste/SpitalGol/SpitalGolInterfataTeste.cs` (Playwright pentru .NET, în
browserul Edge sau Chrome instalat, fără fereastră; rulare singur: `dotnet test --project tests/Salarii.Teste
--filter-class "*SpitalGolInterfataTeste"`). Pornește API-ul pe un port liber, care servește interfața din `web/dist`
(o reconstruiește cu `npm run build` dacă sursele sunt mai noi). Se sare fără bază, fără `npm install` în `web/` sau
fără browser. Folosește sumele din `SpitalGolTeste`; la o greșeală salvează o poză a ecranului în dosarul temporar
(`salarii_spital_gol_interfata.png`). Când se schimbă un ecran (etichete, butoane), testul se actualizează odată cu el.

## Design și interfață

- Pluginul Hallmark (`/hallmark:hallmark`) se folosește **doar** pentru stilul general al aplicației (culori,
  fonturi, spațieri, identitate vizuală) și pentru ecranele principale: login, dashboard, pagini de prezentare.
- Tabelele, formularele, pontajul, statele de plată și celelalte ecrane de lucru zilnic folosesc componentele
  standard shadcn/ui, aplicate consecvent. Acolo contează claritatea, densitatea informației și viteza de lucru
  cu tastatura, nu originalitatea.
- Nu folosi Hallmark înainte de etapa de interfață (etapa 3).
- Stilul ales (decembrie 2026): „Farmacie” (tema Dose), în variabilele de temă din `web/src/index.css` (culori, fonturi,
  colțuri). Ecranele noi folosesc doar aceste variabile (clasele `bg-primary`, `text-muted-foreground` ...), nu culori scrise de mână.

## Date

- Datele reale ale spitalului NU sunt în acest proiect și nu au voie să intre aici.
- Pentru dezvoltare există o copie pseudonimizată (nume și CNP-uri false, sume reale), în afara proiectului.
  Calea ei se citește din variabila `DATA_DIR` (fișier `.env.local`, ignorat de git; model în `.env.example`).
  Copia se regenerează cu `python tools/anonimizare.py <program vechi>/Salarii/Salarii <DATA_DIR>`.
- Fișierele DBF sunt în codarea Windows-1250. Baza de date principală e `Data/Model/luna.dbc`.
- În copia actuală numerele de card sunt goale (scriptul vechi le golea; acum pune cifre false). Testul golden
  presupune card la toți; la următoarea regenerare a copiei presupunerea nu mai e necesară.
- Luna curentă în copie: septembrie 2026 (`Inchlun.dbf`). `fispers.dbf` conține deja rezultatele calculului
  pentru această lună: este primul set de teste golden.
- `Data/D112` din copie are D112 făcută de programul vechi pentru septembrie 2026 (al doilea test golden, pentru D112).
  D112 se verifică însă **întâi după lege și după documentele ANAF** (programul vechi a fost folosit puțin din 2024):
  structura și regulile de verificare valabile de la 07/2026 sunt în `Documente ANAF/` lângă proiect (în afara git),
  schema XSD oficială în `docs/anaf/`.
- Pentru lunile anterioare, programul vechi păstrează copii lunare într-un director de istoric (setarea 138).
  Acel director nu e încă în copie; cere-l lui Andrei când motorul e gata pentru teste pe mai multe luni.

## Unde găsești logica în programul vechi

Tot codul e în `legacy/`, ca text UTF-8 (ferestrele `.scx`, rapoartele `.frx` și meniul au fost convertite).

| Ce | Unde |
| --- | --- |
| Calculul complet al unui angajat | `legacy/forms/fispers.scx.txt`, `btnCalculPag.Click`, liniile ~8479–10381 |
| Calculul pentru toți angajații | același fișier, `btnCalculTotal.Click` (~5282) și `btnCalcul.Click` (~5391) |
| Sporuri | `fispers.scx.txt`, `sporuriangajat_calcul` (~3167) |
| Deducere personală 2023+ | `fispers.scx.txt`, `setdeducerepersonala_2023` (~3725) |
| Concedii medicale, baza de calcul | `fispers.scx.txt`, `bazacalculcm` (~521), `concediimedicale` (~606), `calcul_cm_cod_10` (~2009) |
| Gărzi | `fispers.scx.txt`, `garzi_normal` (~1573) |
| OUG 63/2023 | `fispers.scx.txt`, `calculsume_oug632023` (~3890) |
| Contribuții angajat (CAS, CASS, șomaj, impozit) | `legacy/progs/proced.prg.txt`, `Calcul_Contributie_Angajat` (~2155) |
| Contribuții unitate (CAM etc.) | `legacy/progs/proced.prg.txt`, `SumeUnitate` (~1367) |
| Note contabile | `legacy/progs/notecontabile_*.prg.txt`; sumele pe angajat în `legacy/forms/generare_state_plata.scx.txt` (~225–310) |
| Declarații | `legacy/forms/expd112.scx.txt`, `expd205`, `expd100`, `expl153`, `expm500` |
| Fișierele pentru bănci | `legacy/forms/expbanca.scx.txt`, coloanele pe bancă în `banci_cfg.dbf` |
| Statul de plată și fluturașii | `legacy/reports/stat_salarii_a4.frx.txt`, `legacy/forms/rap_fluturasi.scx.txt` |
| Recapitulația | `legacy/forms/rap_recapitulatie.scx.txt` (`recapitulatie_75`, rândurile în `Recapitulatie_Institut.dbf`) |
| Structura tuturor tabelelor | `legacy/schema_tabele.txt` |
| Meniu → ferestre | `docs/05-meniu-si-ecrane.md` |
| Setări | `docs/04-setari.md` |

Ignoră ferestrele vechi/de test: cele cu `_old`, `_Ok`, `_andrei`, `_new` sau o dată în nume
(ex. `expbanca_20080603`), procedura `brutnet` (calcul în ROL) și ramurile cu condiții imposibile.

## Greșeli cunoscute în programul vechi (nu le copia orbește)

- Grila de deducere personală din `setdeducerepersonala_2023` are două valori greșite pentru o persoană în
  întreținere: `0.12` în loc de `12.00` (venit brut între SM+1251 și SM+1300) și `0.07` în loc de `7.00`
  (SM+1751 – SM+1800). Noul program folosește valorile corecte din lege; testele golden vor avea diferențe
  explicabile la acești angajați.
- Deducerea se calculează cu `Round` și imediat după cu `Int` (trunchiere); se păstrează trunchierea
  (confirmat de specialistul în salarizare, decembrie 2026).
- Setarea 79 e evaluată ca expresie FoxPro (`&`): în noul program e setarea `BazaOreNoapte` (numele unei mărimi a
  fișei, nu cod).
- La o schimbare de salariu în timpul lunii, `garzi_normal` scrie totalul gărzilor și pe prima perioadă, deci
  gărzile de după schimbare intră de două ori în venitul brut. Noul program le numără o singură dată. La fel suma fixă de pe
  fișă (`SumCmp1802`), care intra pe fiecare perioadă (auditul, I7).
- CNP-urile rezidenților străini (7, 8) și ale străinilor (9) erau socotite mereu din 1900, deci un tânăr pierdea deducerea
  pentru tineri; noul program ia secolul care dă un an din trecut față de luna calculului (auditul, I11).
- Un certificat cu codul 10 punea 0 la suma de la buget a tuturor certificatelor din lună (`Replace All` fără condiție);
  noul program o schimbă doar la certificatele cu codul 10 (auditul, I12).
- La contractul doar pentru gărzi, orele de noapte și cele duble apăreau 0 pe fișă, dar intrau în venitul brut; noul program
  nu le plătește nici în brut (auditul, I10).
- Pe fișă, sporul de vechime era doar al ultimei părți de lună (la o schimbare de salariu); noul program dă suma pe toată
  luna, ca în venitul brut (auditul, I20).
- „Diferența de impozit” scrisă de mână se aduna la impozit doar la cumulul pe CNP (al doilea contract); noul program o
  adună la orice contract, cum spune ecranul (auditul, I8).
- La angajații cu concediu de odihnă, `SetValoareSalariuPentruCoIstoric` lasă în variabila `SalBazaZl` salariul de
  acum 3 luni, iar formula sindicatului îl folosește. Noul program folosește salariul lunii (diferență explicată în
  testul golden, la un angajat; schimbă reținerile și suma de plată).
- Parolele sunt doar „codate” (`Str2Pass`), nu criptate: nu se migrează, utilizatorii primesc parole noi.
- Baza minimă de CAS/CASS nu scădea suma netaxabilă la salariul minim; legea o scade pentru toți (`docs/09-d112.md`).
- Orice pensionar era scutit de baza minimă de CAS/CASS (`fispers` ~9689); legea scutește doar pensia pentru limită de vârstă
  (art. 146 alin. 5^7 lit. d CF), plus elevii și studenții sub 26 de ani. Fișa are „Pensie pentru limită de vârstă / Alt fel de
  pensie” și „Elev sau student”; la import, „Pensionar” din programul vechi devine limită de vârstă. În D112 motivul era mereu 5.
- CAS-ul pe concediile medicale era rotunjit pe fiecare certificat; legea și D112 cer o singură rotunjire, pe suma lunii.
  Concediile pentru boală profesională (04) aveau CAS; ca accidentele de muncă (02, 03), nu au.
- În D112, prima zi de concediu medical (neplătită din 2026) era numărată ca zi lucrată.
- Cotizația de sindicat și reținerile deductibile ca ea (SMSR, FSMAPR) se scădeau din baza impozitului la orice contract;
  legea (art. 78 alin. 2 CF) le permite doar la funcția de bază.
- În D112, `B_sanatate` și `B_brutSalarii` (partea angajatorului) rămâneau 0, iar contractele suspendate toată luna nu se
  declarau. CAM-ul unității e `parlun.PR_CAMUNIT`; `CAMMUNCA` e „camera de muncă” (desființată), nu CAM.
- Suma netaxabilă la salariul minim (OUG 89/2025 art. III) rămânea în baza CAM; legea o scoate și din CAM (art. 220^4).
- Vărsământul pentru persoanele cu handicap (`SumeUnitate`): locurile obligatorii erau rotunjite la întreg, fără pragul de
  50 de angajați; ziua angajării și ultima zi de contract nu se numărau, contractele doar pentru gărzi erau mereu pe jumătate
  de normă, iar angajații cu handicap câte o persoană întreagă. Noul program urmează Ordinul ANPDPD 1001/2022
  (`docs/20-fond-handicap-d100.md`). În D100 scria câmpuri scoase din schemă (`suma_spons`, `suma_AMEF`, `suma_bonif`).
- În secțiunea D a D112, `Data_CMI` era data acordării certificatului inițial (ANAF cere data lui de început), iar data
  acordării (D_5) era mutată în prima sau a doua zi a certificatului; noul program le trece pe cele reale.

## Ordinea de lucru (etape)

Detalii în `docs/07-plan-si-decizii.md`.

1. Scheletul soluției + importul DBF + motorul de calcul pentru o lună, verificat cu testul golden pe
   septembrie 2026 (rezultatele din `fispers.dbf`).
2. Modelul de date complet și migrarea.
3. Interfața: fișe personal, pontaj, concedii, gărzi, nomenclatoare, setări.
4. Rapoarte și declarații (D112 primul).
4b. Modulul de administrare și onboarding spitale (vezi secțiunea de mai sus).
5. Rulare în paralel cu programul vechi 2–3 luni. **Acum (decembrie 2026):** etapele 1–4b sunt făcute; se repară ce a
   găsit auditul (`docs/20-audit.md`, `docs/22-plan-reparatii-audit.md`) și se pregătește instalarea la primul spital.

## Comenzi utile

Se completează pe măsură ce proiectul crește (build, teste, pornire locală, migrare).

| Ce | Comandă (din rădăcina proiectului) |
| --- | --- |
| Construire | `dotnet build SalariiNou.slnx` |
| Toate testele | `dotnet test --solution SalariiNou.slnx` (testele pe date reale se sar dacă `DATA_DIR` lipsește; cu `SALARII_LIVRARE=1` nu se sare nimic) |
| Regenerare clase tabele DBF | `python tools/genereaza_tabele_dbf.py` (după ce adaugi un tabel în lista din script) |
| Pornire API | `dotnet run --project src/Salarii.Api` (logare, `/api/eu`, `/api/admin/...`, `/api/spital/rezumat`) |
| Consola de administrare (lista comenzilor) | `dotnet run --project src/Salarii.Administrare` |
| Spital nou (bază + cheie CNP) | `dotnet run --project src/Salarii.Administrare -- spital-nou --cod <cod> --nume "<nume>"` |
| Configurarea unui spital nou din șablonul național | `dotnet run --project src/Salarii.Administrare -- sablon --spital <cod>` |
| Cont de super-admin (parola se tastează) | `dotnet run --project src/Salarii.Administrare -- super-admin --email <email> --nume "<nume>"` |
| Cont al unui spital (parola se tastează) | `dotnet run --project src/Salarii.Administrare -- utilizator --spital <cod> --email <email> --nume "<nume>" --rol Salarizare` |
| Parolă nouă pentru un cont existent, oricare (și super-admin): se tastează, deblochează contul, închide sesiunile lui (`PuneParolaAsync`); pe server: `& "C:\Program Files\Salarii\consola\Salarii.Administrare.exe" parola --email <email>` | `dotnet run --project src/Salarii.Administrare -- parola --email <email>` |
| Import din programul vechi în baza unui spital | `dotnet run --project src/Salarii.Administrare -- import --spital dezvoltare` (bază goală) sau cu `--reface` |
| Migrări pentru catalog și toate spitalele | `dotnet run --project src/Salarii.Administrare -- migreaza` |
| Interfața (după pornirea API-ului) | `cd web`, `npm install` (o dată), `npm run dev` → http://localhost:5173 |
| Interfața servită de API (ca la spital) | `cd web`, `npm run build`, apoi API-ul cu `INTERFATA_DIR=web/dist` (sau `dist` copiat în `wwwroot`) |
| Verificarea interfeței | `cd web`, `npm run build` și `npm run lint` |
| Angajați inventați în spitalul demo (o dată, cu API-ul pornit) | `python tools/demo_spital.py` |
| Măsurarea vitezei pe un spital mare (copia × 4, ~1.200 de angajați; rezultate în `docs/17-viteza.md`) | `$env:MASURARE_VITEZA = "1"; dotnet test --project tests/Salarii.Teste --filter-class "*VitezaTeste"` (PowerShell) |
| Spitalul de exersare pentru testul cu un om de la salarizare (date inventate; ghidul în `docs/18-test-cu-utilizator.md`) | `dotnet run --project src/Salarii.Administrare -- exersare [--cod <cod>]` |
| Pachetul de instalare pentru serverul unui spital (`pachete\Salarii-<versiune>.zip`; rulează întâi toate testele în modul livrare și refuză dacă unul pică sau nu poate rula; ghidul pentru IT în `tools/instalare/CITESTE.md`, detalii în `docs/19-instalare-spital.md`) | `powershell -ExecutionPolicy Bypass -File tools\pachet.ps1` |
| Copia de siguranță a tuturor bazelor (criptată; dosarul din `COPII_DIR` sau `--dosar`), lista, verificarea și refacerea (pentru IT: `Reface.ps1`) | `dotnet run --project src/Salarii.Administrare -- copie`, `copii`, `verifica-copie --fisier <f> [--complet]`, `reface --fisier <f> [--spital <cod>]` |
| Copierea tuturor bazelor (catalog + spitale) pe alt server PostgreSQL, ex. Supabase pentru teste (`.env.supabase`, ignorat de git: `DB_CONEXIUNE` = adresa „Session pooler” de la Supabase, forma `postgresql://...` se primește; restul ca în `.env.local`); unu la unu, verificat tabel cu tabel, serverul de acum doar se citește (`Salarii.Catalog/Copii/CopiereServer.cs`) | `dotnet run --project src/Salarii.Administrare -- copiaza-pe-server --setari .env.supabase [--inlocuieste]` |
| „Migrare Postgre” (butonul din administrare, super-admin; `ServiciuMigrarePostgres`): toate bazele de pe serverul principal (Supabase) copiate pe PostgreSQL-ul din `DB_CONEXIUNE_POSTGRES`, înlocuindu-le pe cele de acolo, și verificate; Supabase doar se citește | `dotnet run --project src/Salarii.Administrare -- migrare-postgres` |
| Lucru local: datele de pe Supabase aduse pe PostgreSQL-ul de pe calculator, apoi programul pornit pe calculator, cu baza de acolo (http://localhost:5056); `-FaraCopie` pornește fără să aducă datele | `powershell -ExecutionPolicy Bypass -File tools\lucru-local.ps1` |
| Migrare nouă (după schimbarea entităților) | `dotnet tool restore`, apoi `dotnet ef migrations add <Nume> --project src/Salarii.Date --output-dir Migrari` |

Note tehnice:
- .NET 10 SDK, fixat în `global.json`; testele folosesc xUnit v3 cu Microsoft.Testing.Platform.
- Importul DBF (`src/Salarii.Import`): cititor propriu (`Dbf/DbfTabel.cs`, cu memo-urile din fișierul .fpt alăturat), clase generate în `Tabele/Tabele.g.cs`
  (nu se editează de mână), încărcarea lunii în `DateLegacy.Incarca(dataDir)`.
- Textul din DBF e Windows-1250: diacriticele apar cu sedilă (Ş, Ţ), nu cu virgulă (Ș, Ț).
- Motorul de calcul (`src/Salarii.Calcul`): `CalculSalariu.Calculeaza(IntrareAngajat, ParametriLuna)` →
  `RezultatCalcul`, fără tabele FoxPro; pașii sunt în fișierele `CalculSalariu*.cs`, în ordinea din programul vechi.
  Conversia din tabelele vechi (inclusiv setările) e în `src/Salarii.Import/ConversieCalcul.cs`. Testele golden
  (`tests/Salarii.Teste/Golden`) compară doar angajații activi. Ce s-a descoperit la fiecare pas se notează în
  `docs/02-calcul-salariu.md`.
  Calculul pentru toți angajații (ordinea mărcilor, cumul pe CNP, lista de probleme) e în
  `src/Salarii.Calcul/CalculLuna.cs`; testele golden îl folosesc prin `Golden.CalculeazaLunaSauSari()`.
- Baza de date (`src/Salarii.Date`): EF Core 10 + Npgsql, contextul `SalariiDbContext` (nume de tabele și coloane în
  română, litere mici cu `_`), migrările în `Migrari/`. Entitățile sunt în `src/Salarii.Domeniu` (unele au același
  nume ca tipurile motorului, ex. `TransaVechime`: în codul care le folosește pe amândouă se pune un alias).
  Conexiunea: `DB_CONEXIUNE` din `.env.local`; parola nu se citește, nu se afișează și nu intră în git. **Baza principală e pe
  Supabase** (decembrie 2026, proiectul „Salarii Test”, prin Session pooler: adresa directă cere IPv6); PostgreSQL-ul de pe calculator
  e copia de rezervă (`DB_CONEXIUNE_POSTGRES`, butonul „Migrare Postgre”), iar testele lucrează pe el (`DB_CONEXIUNE_TESTE`, pus ca
  `DB_CONEXIUNE` de `tests/Salarii.Teste/BazaTeste.cs`, fiindcă fac și șterg baze de probă). Pe Supabase bazele programului nu apar
  în panou și nici în API-ul lor public (doar baza `postgres`). Testele pe
  PostgreSQL (`tests/Salarii.Teste/Date/ConexiuneBazaTeste.cs`) se sar dacă cheia lipsește.
  Jurnalul de audit se scrie automat la `SaveChanges` (`SalariiDbContext.Audit.cs`); utilizatorul se pune în
  `db.Utilizator`. Importul: `ImportEntitati` (DBF → `DateSpital`), `DateSpital.ScrieIn/CitesteDin`, iar
  `ConversieMotor` (entități → intrările motorului). Testele `ImportEntitatiGoldenTeste` și `ImportBazaTeste` verifică
  că drumul prin entități și prin PostgreSQL dă exact aceleași intrări și rezultate ca drumul direct din DBF.
  CNP-urile se criptează cu `ProtectieCnp`, cu cheia spitalului de la `IFurnizorCheiCnp` (fișiere în dosarul
  `CHEI_CNP_DIR`, în afara proiectului; cheile nu se citesc, nu se afișează, nu se schimbă). PostgreSQL 19 rulează ca
  serviciu Windows (`postgresql-x64-19`).
- Multi-spital (`src/Salarii.Catalog`): baza `salarii_catalog` cu spitalele, conturile (ASP.NET Identity) și rolurile;
  fiecare spital are baza `salarii_<cod>` și cheia `<cod>.cheie`. Înregistrarea comună (API + consolă) e
  `ServiciiCatalog.AdaugaCatalog`; crearea/migrarea spitalelor e `ServiciuSpitale`. În API, spitalul cererii vine numai
  din contul logat (`SpitalCurent`, grupul `/api/spital`). Spitalul de dezvoltare are codul `dezvoltare` (copia
  pseudonimizată importată). Un spital nou se configurează din șablonul național
  (`src/Salarii.Date/Sabloane/sablon-national.json`, `SablonNational`). Grila deducerii personale și suma neimpozabilă
  pentru salariul minim sunt parametri legali cu perioadă (`DeducereDinParametri`), nu cod; testele motorului le iau
  din șablon (`LegeTest`). Listele oficiale ale D112 (case de sănătate, condiții de muncă, obligații de plată, coduri
  CAEN) sunt în `Salarii.Domeniu/NomenclatoareAnaf.cs`, verificate cu schema XSD inclusă în program (`docs/anaf/`, resursa
  `d112.xsd`); se schimbă odată cu formatul ANAF, nu sunt date ale spitalului. Cifrele D112 se calculează în `Salarii.Calcul/D112`
  (`CalculD112.Asigurati` din rezultatele lunii; datele contractului vin din `ConversieMotor.ContractD112`; partea
  angajatorului, din totalurile asiguraților, cu `CalculD112.Angajator`), iar regulile de verificare ANAF sunt în
  `VerificareD112` (`Verifica` pe asigurat, `VerificaAngajator`). Fișierul XML: `FisierD112.Scrie`, verificat cu schema prin
  `FisierD112.VerificaSchema` (câmpurile unde schema publicată greșește sunt în `AbateriSchema`). Testele trec fișierele
  D112 și D100 și prin programul ANAF, DUKIntegrator (`tests/Salarii.Teste/DukIntegrator.cs`), dacă e în
  `Documente ANAF/DUKIntegrator/dist` lângă proiect (sau `DUKINTEGRATOR_DIR`); altfel verificarea se sare. `VerificareD112.ProblemeLuna`
  pune greșelile D112 în lista de la calculul lunii; ele opresc închiderea. Ecranul D112 (`web/src/pagini/D112.tsx`, `lib/d112.ts`)
  folosește `ServiciuD112` (`/api/spital/declaratii/d112` și `.../fisier`; fișierul cu politica `SpitalDeclaratii`): reface
  calculul lunii, cere un calcul nou dacă datele s-au schimbat și verifică datele spitalului (`VerificareD112.ProblemeIdentitate`,
  CUI cu cifra de control). Rectificativa (`RectificativaD112`, alegerea pe același ecran): sumele lunii ca la inițială, datele
  de acum ale angajaților; fiecare D112 descărcată se ține minte (`DeclaratieD112Descarcata`, tabelul `declaratii_unice`) ca
  să se arate ce s-a schimbat și să se pună `cnpAnt`/`numeAnt`; datele de declarat ale certificatelor medicale se corectează
  și într-o lună închisă (`ServiciuLuna.CertificateD112.cs`, `pagini/declaratii/CertificateD112.tsx`), inclusiv prima zi a
  certificatului inițial care nu e în program (`CertificatMedical.DataInceputInitial`, D112 `Data_CMI`; la introducere: „în
  continuarea unui certificat care nu e în program”). Banii greșiți se
  corectează în luna de lucru, nu prin rectificativă (`docs/09-d112.md`, pasul 7). Datele contractului fără istoric
  (persoanele în întreținere, pensionar, handicap, casa de sănătate, sindicatul, sursa de finanțare ...) se păstrează la
  închiderea lunii (`ValoriLunaContract.DateLaInchidere`, scrise de `ServiciuInchidere`); calculul unei luni închise (D112, D100,
  nota, recapitulația) le citește prin `ConversieMotor.DateFaraIstoric`, numele și CNP-ul rămân cele de acum. Un câmp nou fără
  istoric care schimbă sumele sau declarațiile intră și în `DateContractLaInchidere`. Tot la închidere se păstrează pe lună
  vărsământul pentru handicap și rândurile notei contabile (`LunaCalcul.FondHandicapLaInchidere`, `RanduriNotaLaInchidere`),
  folosite de D100, notă și recapitulație într-o lună închisă. Setările `SetariSpital.DoarPentruDeclaratii` (CAEN, declarantul, adresele) se iau cu valoarea de
  acum, nu a lunii (D112 se depune după închidere). Sumele de venit introduse (salariul tarifar, sporurile în sumă fixă, primele,
  suma suplimentară a gărzii) se cer în lei întregi (`Salarii.Servicii/Lei.cs`), ca în D112. Gărzile și orele (suplimentare,
  de noapte, duble) se calculează la salariul din martie 2018 al încadrării (`IncadrareContract.SalariuMartie2018`, în motor
  câmpul `SALT201803`); lipsa lui la cine are gărzi sau ore e problemă gravă (`CalculLuna.Tipuri.BazaLipsa`). O problemă gravă
  (`ServiciuCalcul.TipuriGrave`) înseamnă peste tot același lucru: angajatul nu se calculează și luna nu se închide. Un spital nou are nevoie de setarea „Casa de
  sănătate a spitalului” (în testele API: `TesteApi.CompleteazaDateDeclaratii`). Ce s-a stabilit și întrebările deschise:
  `docs/09-d112.md`. Plata pe card (`Salarii.Servicii/ServiciuPlataCard.cs`, ecranul `pagini/PlataCard.tsx`, `lib/plataCard.ts`;
  API `/api/spital/plata-card`, `.../lista` și `.../bcr`, fișierele cu politica `SpitalDeclaratii`): sumele din ultimul calcul,
  pe CNP, împărțite pe bănci după codul din IBAN (`Banca.CodIban`, `Salarii.Domeniu/CoduriBanci.cs`); fiecare bancă are lista
  Excel cu coloanele ei (`Banca.ColoaneLista`, jsonb; ClosedXML) sau fișierul de salarii BCR (`FormatFisierBanca.Bcr`, cu
  `ContPlatitor` și `Conventie`). O bancă modificată nu cere calcul nou (tabelul „banci” e scos din verificarea de la
  închidere). Detalii și ce urmează: `docs/11-plata-card.md`. Statul de plată în PDF și Excel și fluturașii (`ServiciuDocumente`,
  `Salarii.Servicii/Documente/`; API `/api/spital/luna/stat-de-plata/pdf`, `.../excel`, `/api/spital/luna/fluturasi`, cu `?marca=`,
  și `.../fluturasi/date`): PDF cu PDFsharp/MigraDoc fixat la 6.2.4 (ultima versiune MIT; de la 6.5 e AGPL, nu se actualizează),
  fontul luat de pe server (`FonturiPdf`: Arial, Liberation Sans sau DejaVu Sans, ori `FONTURI_PDF_DIR`); semnăturile statului sunt
  setările `SetariSpital.SemnaturiStat` (cu valoarea de acum, ca datele pentru declarații). Testul „spital gol” lasă statul și
  fluturașii în dosarul temporar (`salarii_spital_gol_stat.pdf`, `salarii_spital_gol_fluturasi.pdf`). Detalii:
  `docs/12-stat-si-fluturasi.md`. Recapitulația (`Documente/Recapitulatie.cs`, ecranul `pagini/Recapitulatie.tsx`, API
  `/api/spital/luna/recapitulatie`, `.../pdf`, `.../excel`, cu `?luna=&loc=&sursa=`) și nota contabilă pornesc de la
  `Salarii.Servicii/Contabilitate/SumeLuna.cs`: rezultatele păstrate ale lunii (nu se recalculează), pe contracte, plus
  contribuțiile spitalului socotite cu regulile D112 și împărțite pe contracte (`SumeLuna.Imparte`, totalul exact ca în D112).
  Motorul păstrează valoarea fiecărui spor (`RezultatCalcul.SporuriCalculate`). Nota contabilă (`Contabilitate/NotaContabila.cs`,
  sumele în `SumeNota.cs`, rândurile `RandNotaContabila` modificate cu `ServiciuNotaContabila`, ecranul `pagini/NotaContabila.tsx`,
  `lib/notaContabila.ts`; API `/api/spital/luna/nota-contabila` și `/api/spital/nota-contabila/randuri`, politica
  `SpitalContabilitate`): fiecare sumă a lunii într-un singur rând, altfel apare ca problemă; rândurile vin din șablon sau din
  importul vechi (`ImportEntitati.NotaContabila.cs`). Detalii: `docs/13-recapitulatie-si-nota-contabila.md`.
  Listele lunare (meniul „Liste lunare”, `pagini/Liste.tsx`, `lib/liste.ts`; API `/api/spital/liste` și
  `/api/spital/luna/liste/{cod}[/pdf|/excel]`): un singur model cu coloane, grupe și totaluri (`Documente/ListeLunare.cs`,
  scris în PDF și Excel de `ListaLunaraPdf`/`ListaLunaraExcel`), construit în `ServiciuDocumente.Liste.cs`; centralizatoarele
  reținerilor și sporurilor pornesc de la aceleași sume ca recapitulația; concediile, gărzile și primele, tot din calcul, iar
  trecerea la o tranșă nouă de vechime din rândul lunii (`ValoriLunaContract`); foaia colectivă de prezență are PDF-ul ei
  (`Documente/FoaiePrezenta.cs`). Detalii și listele următoare: `docs/16-liste-lunare.md`. Transparența veniturilor salariale (Legea 153/2017 art. 33) e lista
  lunară `transparenta` (`ServiciuDocumente.Transparenta.cs`): pe funcții, fără nume, cu temeiul legal din `Spor.TemeiLegal` și din
  setările `SetariSpital.Transparenta` (valoarea de acum).
  Vărsământul pentru persoanele cu handicap neîncadrate (Legea 448/2006 art. 78, Ordinul ANPDPD 1001/2022):
  `Salarii.Calcul/FondHandicap.cs` (numărul mediu de angajați pe zile calendaristice și normă), datele din
  `ConversieMotor.FondHandicap()`, parametrii legali `FondHandicap*`; intră în nota contabilă și recapitulație (`SumeLuna`,
  împărțit pe contracte), în lista lunară `fond-handicap` și în D100 (`Salarii.Calcul/D100/FisierD100.cs`, schema
  `docs/anaf/d100_24022022.xsd` inclusă în program; `ServiciuD100`, API `/api/spital/declaratii/d100[/fisier]`, ecranul
  `pagini/D100.tsx`). Comparația cu programul vechi: `FondHandicapGoldenTeste`. Detalii: `docs/20-fond-handicap-d100.md`.
  Setările spitalului au nume
  (`Salarii.Domeniu/SetariSpital.cs`, citite cu `SetariLuna`); nu se mai folosesc numerele vechi în cod nou. Spitalul de exersare (`Salarii.Servicii/Exersare/SpitalExersare.cs`, comanda
  `exersare`) are 28 de angajați inventați și noiembrie 2026 început; `SpitalExersareTeste` parcurge cele 14 sarcini din ghid
  (`docs/18-test-cu-utilizator.md`) prin API, iar `RepetitieTestInterfataTeste` prin ecrane (poze în `%TEMP%/salarii_repetitie`), deci un ecran sau o regulă schimbată se actualizează și în ghid. Testele `tests/Salarii.Teste/MultiSpital` folosesc baze `<baza>_test_*`, șterse la final.
- Instalarea la spital (etapa 5, `docs/19-instalare-spital.md`): API-ul rulează ca serviciu Windows („Salarii”) când e
  pornit de Windows; setările vin din `SALARII_SETARI`, `.env.local` sau `%ProgramData%\Salarii\setari.env`
  (`ConfigurareLocala.Fisier`; `__` din chei devine `:`), cu `CHEI_SESIUNI_DIR` pentru cheile sesiunilor și adresele
  Kestrel. Scripturile din `tools/instalare/` (salvate cu BOM, ca PowerShell 5.1 să citească diacriticele) pleacă în pachet;
  în PowerShell 5.1 „ ” sunt ghilimele, deci într-un text "..." se scriu `` `„ `` și `` `” ``, iar verificarea certificatului
  e compilată (`PregatesteVerificarea`), nu `{ $true }`; `ScripturiInstalareTeste` le verifică. Actualizarea: `Actualizeaza.ps1`
  din pachetul nou (copie cu consola veche, `<Dosar>\anterior`, programul nou, `migreaza`, `/stare` cu versiunea nouă; la
  greșeală, întoarcere cu datele refăcute din copie; `-ProbaIntoarcere` pentru probă). `/stare` dă versiunea
  (`VersiuneProgram`, din `versiune.txt`) și 503 dacă catalogul nu răspunde sau nu e la zi.
  Copiile de siguranță (`src/Salarii.Catalog/Copii/`, `ServiciuCopii`): un fișier criptat pe noapte cu toate bazele (pg_dump →
  AES-GCM pe blocuri, fără nimic necriptat pe disc), cheia `copii-de-siguranta.cheie` lângă cheile CNP (care nu sunt în copie);
  refacerea trece prin baze `<baza>_refacere` verificate (inclusiv cheia CNP) și înlocuiește bazele de acum doar dacă totul a
  reușit; proba (`--complet`) le șterge la sfârșit. Cheile au un al doilea loc, `CHEI_REZERVA_DIR` (`Copii/RezervaChei.cs`): fiecare
  cheie nouă se copiază acolo și se verifică (o cheie de acolo nu se înlocuiește), cu avertisment cât lipsește; cheia copiilor nu se
  mai face din nou dacă în dosar sunt copii; cheia CNP a spitalului se verifică pe un CNP din bază (`ServiciuSpitale.ProblemaCheieCnp`). Instalarea programează copia zilnică și proba la 4 săptămâni (sarcini Windows).
  Fiecare copie, probă și refacere se trece și în catalog (`jurnal_copii`); `RegulileCopiilor` dă avertismentele (copie mai veche
  de 26 de ore, probă mai veche de 35 de zile, ultima încercare nereușită), arătate super-adminului (lista spitalelor) și
  administratorului spitalului (pagina de start), doar când `COPII_DIR` e în setări (`components/StareCopii.tsx`).
- API-ul servește și interfața construită (`Salarii.Api/Interfata.cs`): dosarul din `INTERFATA_DIR` sau `wwwroot`; orice
  adresă din afara `/api` primește `index.html`. Fără dosar (în dezvoltare) răspunde doar la `/api`.
- Serverul de test al echipei (decembrie 2026): Azure App Service `salarii-sxs-test.azurewebsites.net` (grupul `salarii-test`,
  Sweden Central, varianta gratuită F1: 60 de minute de procesor pe zi, oprit după pauze; Irlanda nu avea loc gratuit), legat la
  Supabase. `.github/workflows/azure.yml` rulează toate testele (PostgreSQL 17 făcut în flux) și publică la fiecare schimbare pe
  `main` din repository-ul SXS, fără parole în GitHub (OIDC, identitatea `salarii-github-publicare`, doar pe grupul de resurse).
  Setările serverului (conexiunea Supabase, `SUPABASE_URL`/`SUPABASE_CHEIE_PUBLICA`) sunt doar în Azure; cheile CNP și ale
  sesiunilor în `/home/date/` pe server (pentru probă; seiful de chei înainte de primul spital). Linkul de pe GitHub Pages duce la
  server (`ADRESA_SERVER` în `pagini-github.yml`). Logarea primește și conturile din Supabase Authentication
  (`Salarii.Api/LogareSupabase.cs`): parola se verifică la Supabase, rolul și spitalul sunt ale contului din program cu același
  e-mail (fără el nu se intră).
- Previzualizarea ecranelor pe GitHub Pages (repository-ul public al SXS): `.github/workflows/pagini-github.yml` construiește
  `web/` la fiecare schimbare a interfeței pe `main`, cu `BAZA_INTERFATA=/<repository>/` (adresa de sub care se servește;
  routerul o ia din `import.meta.env.BASE_URL`) și `VITE_PREVIZUALIZARE=1` (ecranul de logare spune că fără server nu se
  poate intra), și o pune pe ramura `gh-pages`. Pages nu rulează API-ul și baza: e doar o vitrină a ecranelor. Local, în Git
  Bash, `BAZA_INTERFATA=/...` e rescris de Windows; se construiește din PowerShell.
- Interfața (`web/`): React + TypeScript + Vite + Tailwind + shadcn/ui, React Router, TanStack Query/Table,
  react-hook-form + zod. Cererile în `web/src/lib/api.ts` (mesajele de eroare pentru utilizator, problemele pe câmpuri),
  contul logat în `sesiune.ts`, cadrul cu meniul în `components/Cadru.tsx`, ecranele în `pagini/`. Câmpurile unui angajat
  (date personale, contract, încadrare, vechime) sunt o singură dată în `pagini/fisa/campuri.tsx` (valorile și conversia
  spre server în `lib/valoriAngajat.ts`), folosite și de angajarea pas cu pas (`pagini/Angajare.tsx`), și de modificările
  din fișă; trimiterea și greșelile serverului puse lângă câmp: `lib/formular.ts` (`useTrimitere`). Luna de lucru
  (pontaj, concedii, concedii medicale, gărzi, prime, rețineri, „Alte sume”) e în `pagini/Luna.tsx` și `pagini/luna/`. „Alte sume”
  (`luna/SumeLuna.tsx`, `ServiciuLuna.Sume.cs`, `PUT /api/spital/angajati/{marca}/sume-luna`) sunt sumele scrise de mână din
  `ValoriLunaContract` (premii, diferențe de salariu, de net și de bursă, concediul compensat, sporul
  suplimentar, corecțiile de impozit, norma de hrană); sporul suplimentar trece în luna următoare (`LuniSpital.ActualizeazaContract`,
  ca în programul vechi), restul nu. Diferența de indemnizație pentru luna trecută se scrie pe certificatul medical plătit în lună
  (`CertificatMedical.DiferentaLunaAnterioara*`, D112 `D_20a`/`D_21a`), nu la „Alte sume” (diferențele de concediu medical de
  acolo rămân doar pentru datele aduse din programul vechi; auditul, I17). Ajutorul de deces nu se introduce: din 2018
  îl plătește casa de pensii, nu spitalul (`docs/09-d112.md`, întrebarea 43). Listele lunii
  folosesc `ListaLunii` (`pagini/luna/comun.tsx`), iar câmpurile cu numere regula `esteNumar` (`numar` citește „36.000”
  ca 36 de mii). Certificatul medical arată calculul indemnizației pe loc (`…/concedii-medicale/calcul`, care nu cere
  seria, numărul și datele ce nu schimbă sumele). Calculul lunii: `pagini/Calcul.tsx`; statul de plată:
  `pagini/StatPlata.tsx` (luna în adresă, `?luna=2026-09`); închiderea lunii: `pagini/Inchidere.tsx`; nomenclatoarele: `pagini/Nomenclatoare.tsx` (lista în adresă, `?lista=sporuri`), listele spitalului în
  `pagini/nomenclatoare/Liste.tsx` (cu `ListaNomenclator`: modificare pe loc, adăugare, fără ștergere; listele naționale
  doar de citit; formula sindicatului se alcătuiește din procent/bază și se verifică la salvare); setările: `pagini/Setari.tsx`
  (`?grupa=`; rândurile în `pagini/setari/SetareRand.tsx`, parametrii legali în `ParametriLegali.tsx`, unde administratorul spitalului poate adăuga o valoare nouă dintr-o lună deschisă;
  formula sindicatului în `lib/formulaSindicat.ts`); tipurile și cererile lor în `lib/calcul.ts` (folosite și de
  pagina de start). Zilele libere (calendarul spitalului): `pagini/ZileLibere.tsx`, `Salarii.Servicii/ServiciuCalendar.cs` (API
  `/api/spital/calendar`; o zi schimbată reface zilele lucrătoare ale concediilor și certificatelor medicale care o cuprind;
  sărbătorile cu numele lor în `SarbatoriLegale.Denumiri`). Jurnalul modificărilor (administratorul și salarizarea):
  `pagini/Jurnal.tsx`, `Salarii.Servicii/ServiciuJurnal.cs` (API `/api/spital/jurnal`, cu filtre; tabelele și câmpurile în
  cuvintele ecranelor; la o modificare jurnalul păstrează și `ContractId`/`PersoanaId`/`Cod`, ca să se știe al cui e rândul).
  Indexarea salariilor tarifare (din pagina Angajați): `pagini/Indexare.tsx`, `Salarii.Servicii/ServiciuIndexare.cs` (API
  `/api/spital/indexare[/previzualizare]`; procent sau sumă fixă de la o dată, salariul nou rotunjit în sus la leu întreg ca în
  programul vechi; cei suspendați sau în concediu fără plată la acea dată apar nebifați; încadrarea și salariul din martie 2018
  nu se schimbă; cu `SiFunctiile`, aceeași creștere și pentru salariile pe gradații ale funcțiilor, fără dată).
  Verificarea încadrării (din pagina Angajați): `pagini/Incadrare.tsx`, `Salarii.Servicii/ServiciuIncadrare.cs` (API
  `/api/spital/incadrare[/verificare]`): salariul fiecăruia față de salariul funcției la gradația lui (la conducere, la grad),
  din `Functie.SalariuGradatie0–5` (SALGR0–5 în programul vechi; se completează la Nomenclatoare, Funcții), la jumătate pentru
  salariul de 4 ore; cei aleși primesc salariul funcției de la dată (`ServiciuIndexare.PuneSalariul`, comun cu indexarea).
  Fluturașii unui angajat, în fișa lui: `pagini/fisa/Fluturasi.tsx` (`/api/spital/luna/fluturasi/luni?marca=`). Pontajul
  tuturor: `pagini/luna/PontajTuturor.tsx` (`/api/spital/luna/pontaj`). Tastatura: `lib/tastatura.ts`; datele scrise ca în
  România: `components/data.tsx` (`InputData`, `AlegereLuna`).
  Conturile colegilor (doar administratorul spitalului): `pagini/Utilizatori.tsx` (`lib/utilizatori.ts`);
  propria parolă: `pagini/ParolaMea.tsx`, singurul ecran deschis cât contul are parola provizorie (`Cadru` duce acolo).
  Spitalul local
  `demo` (din șablon, fără date) are un cont de test de salarizare și unul de administrator; datele lor sunt în
  `web/.cont-demo.local` (ignorat de git).
- Conturile spitalului (`Salarii.Catalog/ServiciuConturiSpital.cs`, API `/api/spital/utilizatori`, politica
  `SpitalAdministrator`): cont nou cu parolă provizorie generată (arătată o dată), nume și rol, blocare, parolă nouă;
  nimic nu se șterge, iar administratorul nu se poate schimba sau bloca singur. `Utilizator.AccesProvizoriu` pune în
  cookie revendicarea `salarii:acces-provizoriu`, iar toate politicile o refuză până la `POST /api/autentificare/parola`.
  Conturile făcute din consolă au parola tastată, fără parolă provizorie. Blocarea, rolul schimbat și parola nouă schimbă
  `SecurityStamp`, iar sesiunile deschise se verifică la cel mult un minut (`OnValidatePrincipal` în `Program.cs`; fără el,
  evenimentele cookie-ului îl înlocuiau pe cel din Identity). Catalogul află utilizatorul pentru jurnal abia la salvare
  (`CatalogDbContext.UtilizatorDin`), fiindcă verificarea sesiunii îl deschide înainte de autentificare.
- Modulul de administrare (super-admin, etapa 4b; detalii și pașii următori în `docs/14-administrare.md`):
  `Salarii.Catalog/ServiciuAdministrare.cs` (lista spitalelor cu starea lor; `PuneInFunctiuneAsync`: baza și cheia CNP,
  șablonul național dacă s-a cerut, primul administrator cu parolă provizorie, totul verificat înainte; numele, CUI-ul
  (cifra de control, unic) și adresa), API `/api/admin/spitale[/{cod}]`, `.../sablon` și `.../utilizatori` (aceleași
  operații ca `ServiciuConturiSpital`). Ecranele: `web/src/pagini/administrare/` (`Spitale`, `SpitalNou` pas cu pas,
  `Spital` = fișa), lista de conturi comună în `components/ConturiSpital.tsx`; pagina de start duce super-adminul la
  `/administrare`. Testele „spital gol” pornesc pe acest drum: super-adminul pune spitalul în funcțiune, apoi conturile
  intră prima dată cu parola provizorie (`TesteApi.PrimaIntrare`; un cont fără această poveste: `ContCuParolaTest`).
  Importul din programul vechi, din fișa unui spital gol: arhiva ZIP a dosarului programului (`application/zip`,
  `Salarii.Api/ArhivaImport.cs`), citită fără despachetare (`Salarii.Import/SursaDbf.cs`: `ISursaDbf`, `DosarDbf`,
  `ArhivaDbf`; `DateLegacy.Incarca` primește oricare), verificată și apoi importată de `ServiciuImportVechi` (și consola
  scrie prin `ServiciuImportVechi.Scrie`). Testele pe arhiva copiei: `ArhivaCopie` (zip temporar, șters la final).
  Importul angajaților din Excel (spital configurat din șablon, fără angajați): modelul, citirea și scrierea în
  `Salarii.Servicii/ImportExcel/` (`ModelExcel` = foile și coloanele, găsite după titlu; `ImportDinExcel` angajează fiecare
  rând prin `ServiciuPersonal.Angajeaza`, într-o tranzacție anulată la verificare), ce oprește importul în
  `Salarii.Import/ServiciuImportExcel.cs`; API `/api/admin/spitale/{cod}/import-excel[/model|/verificare]?luna=`. Fișierul
  de test completat: `ExcelImportTest` (persoane inventate).
  Prima lună de verificare (ecranul spitalului `pagini/Comparare.tsx`, în meniu până la prima închidere de lună):
  `Salarii.Servicii/PrimaLuna/ServiciuComparare.cs` compară ultimul calcul cu sumele plătite înainte (`SumePlatiteAnterior`:
  din fișa programului vechi la import sau dintr-un Excel după model); diferențele din greșelile cunoscute ale programului
  vechi se explică cu `Salarii.Calcul/DiferenteProgramVechi.cs` (folosit și de testele golden). API
  `/api/spital/luna/comparare[/excel|/model|/sume]`. Detalii: `docs/14-administrare.md`.
  Parametrii legali centrali (ecranul `pagini/administrare/Parametri.tsx`): șablonul cu valorile adăugate de super-admin
  (`ValoareParametruCentrala` în catalog, `ServiciuParametriCentrali`), trimise la spitale din prima lor lună deschisă
  (`Salarii.Date/ActualizareCentrala.cs`; regulile perioadelor în `Salarii.Domeniu/Perioade.cs`); API `/api/admin/parametri`
  și `.../trimitere`. Spitalul vede ultima actualizare la Setări, Parametri legali.
  Încetarea contractului (fișa spitalului): dezactivare/reactivare, exportul complet (`Salarii.Servicii/ExportSpital.cs`,
  arhivă ZIP cu toate tabelele în CSV, CNP-uri decriptate, angajații în Excel, statele de plată în PDF și Excel) și ștergerea
  definitivă (`ServiciuAdministrare.StergeAsync`: după export, la 30 de zile de la dezactivare; baza, cheia CNP și conturile).
  Cât API-ul pornit ține blocat `src/Salarii.Api/bin`, testele se construiesc separat:
  `dotnet test --solution SalariiNou.slnx --artifacts-path tests/Salarii.Teste/obj/artefacte`.
- Introducerea datelor (`src/Salarii.Servicii`): serviciile care lucrează pe baza unui spital (`ServiciuNomenclatoare`,
  `ServiciuPersonal` pentru angajare și fișa angajatului, `ServiciuLuna` pentru luna de lucru (cu certificatele medicale în
  `ServiciuLuna.ConcediiMedicale.cs`; baza și indemnizația în `Salarii.Calcul/IndemnizatieConcediuMedical.cs`),
  `ServiciuCalcul` pentru verificarea dinainte, calculul lunii și statul de plată, `ServiciuInchidere` pentru închiderea
  lunii (o lună cu probleme nu se închide; vechimea crește cu `Salarii.Calcul/VechimeLunara.cs`), `ServiciuSetari` pentru setări (o setare schimbată se
  aplică din luna de lucru; grupele în `SetariSpital.Grupe`) și parametrii legali (denumirile în `DefinitiiParametri`; o valoare nouă pusă de spital, `AdaugaValoareParametru`, doar cu politica `SpitalAdministrator`, rămâne marcată `AdaugatDeSpital`); regulile comune despre luni, inclusiv „lunile închise nu se
  modifică”, în `LuniSpital`),
  folosite de API (`/api/spital/...`) și de testul „spital gol”. `Vocabular.cs` traduce denumirile din ecrane în
  codurile vechi pe care le folosește motorul (în bază rămân codurile). Greșelile de formular: `Validare` →
  `EroareValidare` (`Salarii.Domeniu/Erori.cs`) → 400 cu problemele pe câmpuri. Citire: politica `Spital`;
  modificare: `SpitalScriere` (administrator spital, salarizare). Datele personale întregi (CNP-ul angajatului și al copiilor,
  contul bancar, codurile medicale ale certificatelor) le văd doar aceste două roluri; consultarea și contabilitatea le primesc
  ascunse (`Salarii.Api/DatePersonaleProtejate.cs`, aplicat în endpointuri), iar un endpoint nou cu astfel de date trece prin el.
- Ce s-a adăugat la reparațiile auditului (decembrie 2026; lista completă în `docs/22-plan-reparatii-audit.md`, secțiunile 5–6):
  - Jurnalul accesului (cine a văzut sau descărcat date personale): `Salarii.Catalog/JurnalAcces.cs`, tabelul `jurnal_acces` din
    catalog, ce intră în el în `Salarii.Api/JurnalAccesApi.cs`; ecranul `pagini/JurnalAcces.tsx` (`/jurnal-acces`). Un endpoint
    nou care dă un fișier sau date personale întregi se trece acolo. În spatele unui proxy, `ADRESE_PROXY` (IP-urile proxy-ului)
    pentru adresa adevărată a calculatorului.
  - Certificatul https care expiră: `Salarii.Api/CertificatHttps.cs` (avertisment cu 30 de zile înainte). Actualizarea în curs
    se ține minte în `%ProgramData%\Salarii\actualizare-in-curs.json` (`Actualizeaza.ps1`). Codurile de spital terminate în
    `_refacere` nu se primesc (proba copiilor șterge bazele cu acest nume).
  - Interfața: întrebarea pentru datele nesalvate e una singură (`components/GardaNesalvate.tsx`, `lib/nesalvat.ts`); numerele
    se rescriu românește la ieșirea din câmp (`lib/numere.ts`). Căutarea după CNP: `POST /api/spital/persoane/cauta-cnp`.
    Luna unui angajat se vede și pentru o lună trecută (doar de citit).
  - Un parametru legal fără valoare în lună aruncă `ParametruLegalLipsaException` (mesaj cu denumirea din ecran și unde se
    completează). Plata orelor suplimentare, plafonul bazei concediului medical și sumele din OUG 63/2023 sunt parametri legali.
  - Indexarea se poate anula (ultima, cât luna e deschisă): `IndexareAplicata` (salariile de dinainte și de după),
    `/api/spital/indexare/ultima` și `.../{id}/anulare`.
  - `DiferenteProgramVechi` explică o diferență doar cu suma ei exactă, cu semn (testele golden și compararea primei luni).
  - Plata pe card și fișierele băncii se pot face pe o sursă de finanțare (`?sursa=`); lista lunară `numerar` pentru casierie.
  - Statul de plată are venitul net, baza de impozit, avansul, popririle, sindicatul, alte rețineri și sumele adăugate (rândul
    se închide: de plată = net − impozit − rețineri + sume adăugate) și se poate face pe loc de muncă sau sursă (`?loc=&sursa=`).
    Fluturașul are câte un rând pentru fiecare spor și fiecare certificat medical.
  - Cu hrana în afara venitului brut (`SetariSpital.NormaHranaInVenitBrut` = Nu), recapitulația o arată la sumele adăugate și
    nota o înregistrează o singură dată (`LunaContabila.HranaInBrut`).
  - Certificatele medicale introduse în program au în calcul numărul cu minus (`ConversieMotor.IdCertificat`), ca să nu se
    confunde cu cele importate (care au numărul din programul vechi).
