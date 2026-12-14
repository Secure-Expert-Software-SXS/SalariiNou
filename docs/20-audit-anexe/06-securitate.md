# 06 – Securitate și GDPR (audit independent, prin citirea codului)

Data: 2026-12-14. Copia auditată: `SalariiNou - audit`, ramura `main`, commit `885ed65` (104 commit-uri în tot istoricul).
Metodă: doar citire de cod și comenzi git de citire. Nu am construit, nu am rulat teste, nu am pornit API-ul, nu am atins
PostgreSQL și nu am deschis nimic din dosarul cu date reale. Nicio valoare secretă nu apare în acest raport.

Legendă: **VERIFICAT** = rezultă direct din cod (fișier:linie); **PISTĂ** = de confirmat pe viu, cu cererea HTTP dată.
Gravitate: critică / importantă / minoră.

## 0. Pe scurt

- **Nu am găsit nicio cale prin care un utilizator al spitalului A să ajungă la datele spitalului B.** Spitalul cererii vine
  numai din cookie-ul de logare, niciun endpoint `/api/spital/**` nu primește codul sau id-ul spitalului, iar `/api/admin/**`
  cere rolul de super-admin pe tot grupul.
- **Nu am găsit secrete sau date personale reale în istoricul git** (toate cele 104 commit-uri, cu fișierele șterse).
- Criptarea CNP-urilor și a copiilor de siguranță e făcută corect (AES-256-GCM, HMAC cu cheie pentru căutare).
- Constatări **critice: 0**. **Importante: 8**. **Minore: 19**. Cele mai serioase:
  1. blocarea unui cont / schimbarea rolului / parola nouă **nu închid sesiunile deschise** (verificarea „security stamp” e
     scoasă din greșeală în `Program.cs`);
  2. un utilizator de la salarizare poate **opri programul pentru toate spitalele** cu o singură cerere (formulă cu multe
     paranteze → depășire de stivă, care nu se poate prinde);
  3. rolurile „Consultare” și „Contabilitate” primesc **CNP-ul, adresa, actul de identitate, contul și CNP-urile copiilor**
     oricărui angajat, plus codurile de diagnostic din certificatele medicale;
  4. nu se ține nicio evidență a **logărilor și a descărcărilor** de date personale (jurnalul are doar modificările);
  5. datele unui spital „șters definitiv” rămân până la 12 luni în copiile de siguranță.

---

## 1. Toate endpointurile și cine le poate chema

Politici (`src/Salarii.Api/Program.cs:71-80`): toate refuză contul cu parolă provizorie (`FaraAccesProvizoriu`, linia 119).

| Politică | Roluri |
| --- | --- |
| (implicită, `SetFallbackPolicy`) | orice cont logat |
| `SuperAdmin` | SuperAdmin |
| `Spital` | AdministratorSpital, Salarizare, Contabilitate, Consultare + revendicarea de spital |
| `SpitalScriere` | AdministratorSpital, Salarizare |
| `SpitalAdministrator` | AdministratorSpital |
| `SpitalDeclaratii` | AdministratorSpital, Salarizare, Contabilitate |
| `SpitalContabilitate` | AdministratorSpital, Salarizare, Contabilitate (identică cu `SpitalDeclaratii`) |

Grupul `/api/spital` are în plus filtrul `FiltruSpital` (`SpitalCurent.cs:86-97`): spitalul din cookie trebuie să existe și să
fie activ, la fiecare cerere.

### 1.1 Fără logare

| Rută | Metodă | Politică | Observații |
| --- | --- | --- | --- |
| `/stare` | GET | anonim (`Program.cs:96-110`) | dă versiunea programului; face o interogare în catalog la fiecare cerere (M-14) |
| `/api/autentificare/logare` | POST | anonim (`Endpointuri.cs:66-91`) | fără limită de cereri (I-8), mesaje diferite înainte de parolă (M-1) |
| fișierele interfeței, `index.html` | GET | anonim (`Interfata.cs:21-52`) | corect; fără antete de securitate (M-3) |

### 1.2 Orice cont logat (și cu parolă provizorie)

| Rută | Metodă | Politică | Observații |
| --- | --- | --- | --- |
| `/api/autentificare/iesire` | POST | implicită (`Endpointuri.cs:93`) | bine |
| `/api/autentificare/parola` | POST | implicită (`Endpointuri.cs:100-138`) | cere parola veche; bine |
| `/api/eu` | GET | implicită (`Endpointuri.cs:140-152`) | doar date proprii |
| `/api/{orice altceva}` | orice | implicită → 404 (`Interfata.cs:46`) | bine |

### 1.3 Super-admin: `/api/admin/**` (`Endpointuri.cs:161`, politica pe tot grupul)

| Rută | Metodă | Observații |
| --- | --- | --- |
| `/spitale` | GET, POST | lista; punerea în funcțiune (cod validat cu `^[a-z][a-z0-9_]{1,29}$`) |
| `/spitale/{cod}` | GET, PUT | |
| `/spitale/{cod}/sablon` | POST | |
| `/spitale/{cod}/import/verificare`, `/import` | POST | arhivă ZIP până la 2 GB (M-10) |
| `/spitale/{cod}/import-excel/model` | GET | |
| `/spitale/{cod}/import-excel/verificare`, `/import-excel` | POST | Excel până la 50 MB, în memorie (I-4) |
| `/spitale/{cod}/dezactivare`, `/reactivare` | POST | fără corp (M-2) |
| `/spitale/{cod}/export` | GET | toate datele, CNP-uri în clar; fișier temporar pe disc (M-8) |
| `/spitale/{cod}/stergere` | POST | cere codul tastat din nou; bine |
| `/spitale/{cod}/utilizatori[/{id}[/blocare\|deblocare\|parola-noua]]` | GET, POST, PUT | contul trebuie să fie al spitalului din adresă (`ServiciuConturiSpital.cs:156-168`); rolul doar dintre cele de spital |
| `/copii` | GET | |
| `/parametri`, `/parametri/{cod}`, `/parametri/trimitere` | GET, POST | |

Toate sunt restrânse corect la super-admin. Niciun endpoint de aici nu e la îndemâna unui cont de spital.

### 1.4 Spital, citire – politica `Spital` (toate cele 4 roluri, inclusiv „Consultare”)

| Rută | Metodă | Ce dă | Observații |
| --- | --- | --- | --- |
| `/api/spital/rezumat` | GET | numere | |
| `/nomenclatoare`, `/nomenclatoare/{lista}` | GET | liste | |
| `/angajati` | GET | marcă, nume, funcție, loc de muncă | fără CNP – bine |
| **`/angajati/{marca}`** | GET | **fișa completă: CNP, act de identitate, adresă, telefon, grad de handicap, IBAN, CNP-urile persoanelor în întreținere, salarii** | **I-3** |
| **`/persoane/cauta-cnp`** | POST | nume + contracte pentru un CNP dat | **I-3** (oracol de CNP, fără limită) |
| **`/angajati/{marca}/luna`** | GET | pontaj, concedii, **certificate medicale (coduri de diagnostic, CNP copil)**, rețineri, prime | **I-3** |
| `/angajati/{marca}/concedii-medicale/calcul` | POST | calcul fără scriere | POST sub politică de citire; nu scrie nimic (acceptabil) |
| **`/luna/certificate-d112`** | GET | toate certificatele medicale ale lunii, cu datele D112 | **I-3** |
| `/luna`, `/luna/pontaj`, `/luna/verificare`, `/luna/inchidere` | GET | starea lunii, pontajul tuturor | |
| `/luna/stat-de-plata[/pdf\|/excel]` | GET | salariile tuturor | fără CNP; de hotărât dacă „Consultare” trebuie să le vadă pe toate |
| `/luna/fluturasi[/date\|/luni]` | GET | fluturașii tuturor (PDF) | la fel |
| `/luna/recapitulatie[/pdf\|/excel]`, `/liste`, `/luna/liste/{cod}[/pdf\|/excel]` | GET | centralizatoare, liste nominale | |
| `/luna/nota-contabila[/pdf\|/excel]`, `/nota-contabila/randuri` | GET | | |
| `/declaratii/d112`, `/declaratii/d100` | GET | rezumatul și problemele | |
| `/plata-card` | GET | totaluri pe bănci | |
| `/luna/comparare[/excel\|/model]` | GET | comparația pe angajați | |
| `/setari`, `/parametri-legali`, `/calendar` | GET | | |

### 1.5 Spital, scriere – `SpitalScriere` (administrator, salarizare)

`/luna/pornire` POST; `/luna/pontaj` PUT; `/luna/certificate-d112/{id}` PUT; `/luna/calcul` POST; `/luna/inchidere` POST;
`/luna/comparare/sume` POST (Excel, I-4); `/persoane/{id}` PUT; `/indexare[/previzualizare]` POST; `/incadrare[/verificare]` POST;
`/angajati` POST; `/angajati/{marca}/contract|vechime` PUT; `/angajati/{marca}/incadrari|sporuri|incetare` POST;
`/angajati/{marca}/sporuri/{id}` PUT; `/angajati/{marca}/ore-speciale` PUT/DELETE; `/angajati/{marca}/sume-luna` PUT;
`/angajati/{marca}/concedii|concedii-medicale|garzi|retineri|prime` POST/PUT/DELETE; `/nomenclatoare/{lista}` POST/PUT (I-2 la
sindicate); `/setari/{cod}` PUT (I-2 la formule); `/calendar` PUT; `/jurnal` GET.

### 1.6 Spital, alte politici

| Rută | Metodă | Politică | Observații |
| --- | --- | --- | --- |
| `/declaratii/d112/fisier`, `/declaratii/d100/fisier` | GET | `SpitalDeclaratii` | CNP-urile tuturor; GET care scrie în bază evidența descărcării (acceptabil cu SameSite=Strict) |
| `/plata-card/lista`, `/plata-card/bcr` | GET | `SpitalDeclaratii` | CNP + IBAN |
| `/nota-contabila/randuri[/{id}[/muta]]`, `/nota-contabila/sablon` | POST, PUT | `SpitalContabilitate` | |
| `/parametri-legali/{cod}` | POST | `SpitalAdministrator` | |
| `/utilizatori[/{id}[/blocare\|deblocare\|parola-noua]]` | GET, POST, PUT | `SpitalAdministrator` | contul trebuie să fie al spitalului din cookie |
| `/copii` | GET | `SpitalAdministrator` | starea copiilor **întregului server** (M-13) |

**Concluzia tabelului:** niciun endpoint nu e fără politică, niciun endpoint de scriere nu stă sub politica de citire. Problema
e în sens invers: politica de citire `Spital` e prea largă pentru datele personale (I-3), în contradicție cu propriul comentariu
din `Endpointuri.cs:21-25` („declarațiile și fișierele pentru bănci au CNP-urile și conturile tuturor” – dar fișa le dă oricui).

---
## 2. Constatări importante

### I-1. Blocarea contului, schimbarea rolului și parola nouă nu închid sesiunile deschise — importantă, VERIFICAT (de confirmat pe viu)

- **Zona:** autentificare / sesiuni.
- **Unde:** `src/Salarii.Api/Program.cs:52-69`.
- **Ce se întâmplă:** `AddIdentityCookies()` (linia 52) pune pe cookie evenimentul
  `OnValidatePrincipal = SecurityStampValidator.ValidatePrincipalAsync` – el reverifică periodic contul în bază. Imediat după,
  `ConfigureApplicationCookie` (liniile 62-66) scrie `o.Events = new CookieAuthenticationEvents { OnRedirectToLogin..., OnRedirectToAccessDenied... }`,
  adică **înlocuiește tot obiectul de evenimente** cu unul nou, fără `OnValidatePrincipal`. Setarea de la linia 69
  (`ValidationInterval = 5 minute`) rămâne fără efect, fiindcă validatorul nu mai e chemat niciodată.
- **Scenariu:** administratorul spitalului blochează contul unei colege care a plecat (sau super-adminul îi dă parolă nouă
  unui cont compromis, ori îi schimbă rolul din Salarizare în Consultare). `ServiciuConturiSpital.cs:86, 97, 122` schimbă
  „security stamp”, dar cookie-ul vechi rămâne bun: 8 ore, **prelungite la fiecare folosire** (`SlidingExpiration`, linia 60),
  deci practic oricât, cu rolul vechi. Comentariul din cod („se aplică și sesiunilor deschise, în cel mult 5 minute”) și
  mesajul din interfață (`web/src/components/ConturiSpital.tsx:156`: „dacă lucrează acum, iese în câteva minute”) promit altceva.
- **Ce merge totuși:** dezactivarea unui spital oprește imediat toate sesiunile lui (`FiltruSpital` verifică `Activ` la fiecare
  cerere); schimbarea propriei parole reface cookie-ul sesiunii curente.
- **Reparație:** în `ConfigureApplicationCookie` nu se înlocuiește obiectul, se completează:
  `o.Events.OnRedirectToLogin = ...; o.Events.OnRedirectToAccessDenied = ...;` (sau se adaugă explicit
  `OnValidatePrincipal = SecurityStampValidator.ValidatePrincipalAsync` în obiectul nou). Plus un test: logare, blocare,
  ceasul mutat cu 6 minute, cererea următoare trebuie să dea 401. De gândit și un interval mai scurt (1 minut) și o durată
  maximă absolută a sesiunii.
- **Probă pe viu:** vezi P-1.

### I-2. O formulă cu multe paranteze oprește programul pentru toate spitalele — importantă (în cloud aproape critică), VERIFICAT

- **Zona:** injecție / disponibilitate.
- **Unde:** `src/Salarii.Calcul/FormulaSimpla.cs:36-125` (`Suma` → `Produs` → `Factor` → `Suma`, recursiv, fără limită de adâncime
  și fără limită de lungime); chemată la salvare din `ServiciuNomenclatoare.cs:208-211` (sindicat) și `ServiciuSetari.cs:176-177`
  (setările de tip formulă), prin `CalculSalariu.Contributii.cs:480-502`. Coloana `Formula` nu are lungime maximă.
- **Ce se întâmplă:** evaluatorul e sigur ca funcție (doar numere, câmpuri cunoscute, `+ - * /` și paranteze – nu rulează cod,
  spre deosebire de macro-ul `&` din FoxPro). Dar fiecare „(” sau „-” unar adaugă cadre pe stivă. Cu câteva zeci de mii de
  paranteze deschise, .NET dă `StackOverflowException`, care **nu se poate prinde**: procesul API se închide pe loc.
- **Scenariu:** orice cont cu rolul Salarizare sau AdministratorSpital, de la orice spital, trimite
  `POST /api/spital/nomenclatoare/sindicate` cu `{"denumire":"x","formula":"((((… de 200.000 de ori …1","plafon":0}` (corpul are
  ~200 KB, sub limita de 30 MB). Programul cade pentru toate spitalele; la instalarea locală serviciul repornește după un
  minut (`Instaleaza.ps1:270`), în cloud depinde de găzduire. Cererea se poate repeta. Nu rămâne nimic în jurnal (formula nu
  ajunge să fie salvată).
- **Reparație:** limită de lungime (ex. 200 de caractere) în `ServiciuNomenclatoare`/`ServiciuSetari` și pe coloană; în
  `FormulaSimpla` un contor de adâncime (ex. maximum 32) care aruncă `NotSupportedException`. Tot aici: `decimal.Parse("1.2.3")`
  aruncă `FormatException`, neprinsă de `VerificaFormulaSindicat` → eroare 500 în loc de mesaj (minor).
- **Probă pe viu:** P-2 (atenție: oprește API-ul; de făcut doar pe instanța de probă).

### I-3. Rolurile „Consultare” și „Contabilitate” primesc CNP-uri, date de identitate, conturi și date de sănătate — importantă, VERIFICAT

- **Zona:** GDPR (minimizarea datelor, art. 5 și 25; date de sănătate, art. 9) / roluri.
- **Unde:** `src/Salarii.Api/EndpointuriPersonal.cs:20` și `:41`; `EndpointuriLuna.cs:27` și `:32`;
  DTO-urile `src/Salarii.Servicii/DatePersonal.cs:101-110`, `DateLuna.cs:93-96`; decriptarea în `ServiciuPersonal.cs:638-647`.
- **Ce se întâmplă:** toate patru sunt sub politica de citire `Spital`, deci merg și pentru „Consultare”:
  - `GET /api/spital/angajati/{marca}` întoarce CNP-ul în clar, seria actului de identitate, adresa, telefonul, gradul de
    handicap, contul bancar și **CNP-urile persoanelor în întreținere (copii)**;
  - `GET /api/spital/angajati/{marca}/luna` și `GET /api/spital/luna/certificate-d112?luna=…` întorc certificatele medicale cu
    **codul de diagnostic, codul de urgență, codul de boală contagioasă** și CNP-ul copilului bolnav;
  - `POST /api/spital/persoane/cauta-cnp` spune, pentru orice CNP, dacă persoana lucrează în spital, cu numele și contractele.
- **Scenariu:** un cont „Consultare” (de exemplu un director sau un auditor care trebuie să vadă doar totaluri) parcurge
  mărcile 1…N – lista lor o primește de la `GET /api/spital/angajati` – și scoate în câteva secunde CNP-urile, adresele,
  conturile și diagnosticele întregului spital. Nicio urmă: citirile nu se jurnalizează (I-5) și nu există limită de cereri.
  Codul însuși spune (`Endpointuri.cs:21-25`) că fișierele cu CNP-uri și conturi sunt doar pentru cei care fac declarațiile.
- **Reparație:** fișa completă, luna angajatului cu certificatele și căutarea după CNP sub `SpitalScriere` (sau o politică
  nouă „date personale”); pentru celelalte roluri o fișă redusă (fără CNP sau cu CNP mascat `1780312******`, fără act, adresă,
  cont, diagnostic). De hotărât cu Andrei și cu DPO-ul și dacă „Consultare” trebuie să vadă statul și fluturașii tuturor.

### I-4. Fișierele Excel încărcate se despachetează în memorie fără limită — importantă în cloud, VERIFICAT

- **Zona:** importuri / disponibilitate.
- **Unde:** `src/Salarii.Api/ArhivaImport.cs:59-89` (până la 50 MB, întreg în `MemoryStream`);
  `src/Salarii.Servicii/PrimaLuna/ServiciuComparare.cs:361` și `ImportExcel/ImportDinExcel.cs:39` (`new XLWorkbook(fisier)`);
  endpointul `POST /api/spital/luna/comparare/sume` e la îndemâna conturilor de spital (`EndpointuriCalcul.cs:156-160`).
- **Ce se întâmplă:** un `.xlsx` e o arhivă ZIP. Limita de 50 MB e pe fișierul comprimat; ClosedXML încarcă tot registrul în
  memorie. O foaie cu sute de milioane de celule identice se comprimă de peste 100 de ori: 50 MB pot cere zeci de GB.
  Nu există limită pe mărimea despachetată, pe numărul de foi/rânduri sau pe timp. Prelucrarea e sincronă pe firul cererii.
- **Scenariu:** un cont Salarizare de la un spital încarcă de câteva ori un asemenea fișier la „Compararea cu plata de
  dinainte”; serverul comun rămâne fără memorie și cade sau devine foarte lent pentru toate spitalele.
- **Reparație:** limită mult mai mică pentru acest fișier (un model completat are sub 1 MB; 5 MB ajung); înainte de
  `XLWorkbook`, deschis ca `ZipArchive` și verificată suma `Length` a intrărilor (ex. sub 100 MB) și numărul lor; un semafor
  (un singur import odată pe proces); eventual citire cu OpenXML SAX. XXE nu e o problemă (OpenXML SDK interzice DTD-urile),
  iar formulele din fișier sunt calculate doar de motorul ClosedXML, fără acces în afară.

### I-5. Nu se ține evidența logărilor și a citirilor/descărcărilor de date personale — importantă, VERIFICAT

- **Zona:** GDPR art. 32, ISO 27001 (A.8.15 jurnalizare).
- **Unde:** în tot `src/` nu există niciun apel de jurnalizare (`ILogger`, `Log...`): `git grep` nu găsește nimic în afara consolei.
  Jurnalul de audit (`src/Salarii.Date/JurnalizareAudit.cs`) scrie doar la `SaveChanges`.
- **Ce lipsește:** logări reușite și nereușite, blocări după parole greșite, ieșiri; cine a deschis fișa unui angajat; cine a
  descărcat statul, fluturașii, fișierul pentru bancă, D100, listele (D112 e singura descărcare ținută minte,
  `ServiciuD112.cs:154-168`, și doar pentru rectificativă); căutările după CNP. Exportul complet al unui spital lasă urmă doar
  indirect (modificarea `DataExport` în jurnalul catalogului).
- **De ce contează:** la un incident („cine a scos lista cu CNP-uri?”) nu se poate răspunde. O încercare de ghicire a
  parolelor nu se vede nicăieri. Identity scrie ceva doar în jurnalul Windows/consolă, la nivel „Warning”.
- **Reparație:** un tabel `jurnal_acces` în catalog (cine, când, de la ce adresă, ce: logare/eșec/descărcare/fișă/export),
  scris dintr-un filtru de endpoint pentru rutele cu date personale; păstrare 12 luni; ecran pentru super-admin și
  administratorul spitalului.

### I-6. Datele unui spital „șters definitiv” rămân în copiile de siguranță și în jurnalul catalogului — importantă, VERIFICAT

- **Zona:** GDPR art. 17 și 28 (ștergerea la încetarea contractului).
- **Unde:** `src/Salarii.Catalog/ServiciuAdministrare.cs:174-199`, `ServiciuSpitale.cs:165-174`;
  `src/Salarii.Catalog/Copii/ContinutCopie.cs:209-232` (păstrarea copiilor); `ServiciuCopii.cs:354-376` (ce intră în copie).
- **Ce se întâmplă:** ștergerea elimină baza spitalului, cheia lui CNP și conturile. Rămân:
  - **copiile de siguranță**: fiecare copie are toate bazele într-un singur fișier, cu o singură cheie. Se păstrează toate
    copiile din ultimele 30 de zile, câte una pe lună pentru 12 luni și, oricum, ultima. Deci numele, salariile, conturile,
    adresele și diagnosticele spitalului șters mai stau până la un an (CNP-urile nu se mai pot citi, cheia fiind ștearsă –
    acesta e un lucru bun). Fișierul nu poate fi „curățat” de un singur spital;
  - **jurnalul catalogului**: la ștergerea conturilor, `JurnalizareAudit.cs:91-93` scrie rândul „Stergere” cu toate valorile
    vechi – e-mailul, numele complet, telefonul utilizatorilor spitalului – păstrate fără termen;
  - rândul spitalului în catalog (nume, CUI, adresă – nu sunt date personale).
- **Alte efecte:** după ștergerea unui spital, refacerea completă dintr-o copie mai veche se oprește cu „Lipsește cheia CNP
  pentru: …” (`ServiciuCopii.cs:252-257`) – trebuie refăcut spital cu spital; `ExportFacutAsync` e chemat înainte ca arhiva să
  ajungă la super-admin (`Endpointuri.cs:234`), deci o descărcare întreruptă contează ca „export făcut” (M-9).
- **Reparație:** de scris în contract și în registrul de prelucrări termenul real („datele dispar din copii în cel mult
  12 luni”) sau, mai bine, copii separate pe spital (un fișier și o cheie pentru fiecare), ca la ștergere să se poată șterge
  și copiile lui; la ștergerea conturilor, jurnalul să păstreze doar id-ul și rolul, nu e-mailul și numele; un termen de
  păstrare pentru jurnal.

### I-7. În varianta cloud, separarea spitalelor ține doar de program; seiful de chei nu există încă — importantă (pentru lansarea în cloud), VERIFICAT

- **Zona:** separarea spitalelor / chei.
- **Unde:** `src/Salarii.Date/SalariiDbContext.cs:374-384` (`ConexiuneBaza.PentruBaza`: aceeași conexiune, altă bază);
  `src/Salarii.Date/CheiCnp.cs:42-82` (singurul furnizor de chei: fișiere într-un dosar); `tools/instalare/Instaleaza.ps1:139-141`.
- **Ce se întâmplă:** un singur utilizator PostgreSQL (cu drept `CREATEDB`, proprietar al tuturor bazelor) și un singur proces
  deschid bazele tuturor spitalelor; cheile CNP ale tuturor stau ca fișiere în același dosar, citibile de același proces.
  Regula din `CLAUDE.md` („în cloud, o cheie per spital într-un seif de chei, nu pe disc”) nu e încă implementată
  (`CheiCnp.cs:74-76`: „se va adăuga”). `.env.example` recomandă pentru dezvoltare utilizatorul `postgres` (administrator).
- **De ce contează:** orice greșeală viitoare de tip „citire de fișier” sau „SQL” în program ar da acces la toate spitalele
  deodată, cu tot cu chei. Azi nu am găsit o asemenea greșeală; e o lipsă de apărare în adâncime, normală la instalarea
  locală (un singur spital), dar de rezolvat înainte de a pune mai multe spitale pe același server.
- **Reparație:** furnizor de chei din seif (Azure Key Vault / similar) înainte de lansarea cloud; de cântărit câte un
  utilizator PostgreSQL pe spital; în dezvoltare, un utilizator fără drept de administrator.

### I-8. Contul de super-admin are un singur factor și poate fi ținut blocat de oricine; nu există limită de cereri — importantă în cloud, VERIFICAT

- **Zona:** autentificare.
- **Unde:** `src/Salarii.Api/Endpointuri.cs:66-91`; `src/Salarii.Catalog/ServiciiCatalog.cs:48-61`; lipsa oricărui
  `AddRateLimiter` în `Program.cs`.
- **Ce se întâmplă:** (a) super-adminul poate exporta toate datele oricărui spital cu CNP-urile decriptate
  (`Endpointuri.cs:223-244`) și intră doar cu e-mail și parolă – fără al doilea factor, fără restricție de adresă; (b) blocarea
  de 15 minute după 5 parole greșite se aplică și lui: cine îi știe e-mailul îl poate ține blocat continuu cu 5 cereri la
  15 minute (la fel pe administratorul oricărui spital, în ziua de salarii); (c) fără limită de cereri pe adresă, se pot încerca
  câteva parole obișnuite pe multe conturi fără ca vreunul să se blocheze, iar nimic nu se vede (I-5).
- **Reparație:** al doilea factor (TOTP – Identity îl are) obligatoriu pentru super-admin și recomandat pentru
  administratorii de spital; limitare pe adresă la `/api/autentificare/logare` (`AddRateLimiter`, ex. 10/minut); pentru
  super-admin, acces doar din rețeaua firmei sau cu întârziere crescătoare în loc de blocare totală. Parola: minimum 12
  caractere e bine; de adăugat o listă de parole interzise (cele mai frecvente) și expirarea parolei provizorii (acum e bună
  oricât, `ServiciuConturiSpital.cs:137-148`).

---

## 3. Constatări minore

| Nr. | Zona | Unde | Ce se întâmplă și de ce contează | Reparație | Stare |
| --- | --- | --- | --- | --- | --- |
| M-1 | Logare | `Endpointuri.cs:68-80` | Înainte de verificarea parolei: „Spitalul acestui cont nu mai este activ” / „Contul a fost blocat de administrator” – se află dacă un e-mail are cont. Tot așa mesajul de blocare temporară (apare doar la conturi existente) și timpul de răspuns (cont inexistent = răspuns imediat, fără calculul parolei). | Întâi parola, apoi motivul; pentru cont inexistent un calcul de parolă de formă. | VERIFICAT |
| M-2 | CSRF | `Program.cs:52-67` | Nu există antiforgery și nici verificarea antetului `Origin`. Protecția e `SameSite=Strict` + faptul că cererile cu corp cer `application/json` / `application/zip` (un formular al altui site nu le poate trimite). Rămân neacoperite cererile fără corp (`/luna/inchidere`, `/luna/calcul`, `/admin/spitale/{cod}/dezactivare`, `.../blocare`, `.../parola-noua`, `/admin/parametri/trimitere`, toate DELETE) față de un site de pe **același domeniu-părinte** (alt subdomeniu al firmei, o pagină a spitalului pe același nume) sau un browser vechi. | Un filtru global: la POST/PUT/DELETE, `Origin`/`Sec-Fetch-Site` trebuie să fie al aplicației; sau un antet propriu obligatoriu (`X-Salarii: 1`). | VERIFICAT + P-3 |
| M-3 | Antete | `Program.cs:85-91`, `Interfata.cs` | Lipsesc: HSTS (`UseHsts`), `Content-Security-Policy`, `X-Frame-Options`/`frame-ancestors` (clickjacking), `X-Content-Type-Options: nosniff`, `Referrer-Policy`. Antetul `Server: Kestrel` rămâne. | Un middleware mic cu aceste antete; `AddServerHeader=false`. | VERIFICAT + P-4 |
| M-4 | Cache | toate `Results.Ok/File` | Răspunsurile cu date personale (fișa cu CNP, PDF-uri, D112, fișierul băncii) nu au `Cache-Control: no-store`; pot rămâne în cache-ul browserului pe un calculator folosit de mai mulți. | `no-store` pe tot `/api`. | VERIFICAT + P-4 |
| M-5 | Sesiune | `Program.cs:59-60` | 8 ore glisante, fără durată maximă absolută; fără ieșire automată la inactivitate scurtă (calculatoare comune la salarizare). | Maxim absolut (ex. 12 h) și inactivitate 30–60 min. | VERIFICAT |
| M-6 | Export | `ExportSpital.cs:174-175` | Fișierele CSV din export (inclusiv `jurnal_audit.csv`, cu texte scrise de utilizatori) nu neutralizează celulele care încep cu `= + - @`: deschise în Excel pot rula formule (ex. un nume de sindicat `=HYPERLINK(...)`). Listele Excel făcute cu ClosedXML 0.105 nu au problema (textul rămâne text). În fișierul BCR, `Conventie` nu e filtrat de caracterul `|` (`ServiciuPlataCard.cs:140-141`). | Prefix `'` la câmpurile CSV care încep cu aceste semne; `CaractereBcr` și pe convenție. | VERIFICAT |
| M-7 | Jurnal | `JurnalizareAudit.cs:128-145` | Jurnalul păstrează în clar, fără termen, valorile vechi și noi ale datelor personale: nume, adresă, act de identitate, telefon, cont bancar, **coduri de diagnostic**. CNP-urile apar corect ca „[criptat]”, parolele ca „[secret]”. `EsteSecret` nu acoperă `IdentityUserToken.Value` (dacă se va porni al doilea factor, cheia TOTP ar ajunge în jurnal). Nu există regulă de păstrare/ștergere. | Termen de păstrare; diagnosticul și contul mascate în jurnal; `Value` adăugat la secrete. | VERIFICAT |
| M-8 | Fișiere temporare | `Endpointuri.cs:226-243`, `ArhivaImport.cs:28-29` | Exportul complet (CNP-uri în clar) și arhiva programului vechi (date necriptate) se scriu în `%TEMP%` al contului serviciului. Se șterg la închidere (`DeleteOnClose`), dar la o cădere a procesului în timpul scrierii exportului (`File.Create`, apoi redeschidere) fișierul rămâne. | Dosar temporar propriu, cu drepturi doar pentru serviciu, golit la pornire; exportul scris direct în răspuns sau deschis de la început cu `DeleteOnClose`. | VERIFICAT |
| M-9 | Export | `Endpointuri.cs:234` | „Export făcut” se notează înainte ca arhiva să fie trimisă; o descărcare eșuată deschide totuși drumul spre ștergerea definitivă (după 30 de zile). | Confirmare separată a super-adminului („am arhiva și se deschide”). | VERIFICAT |
| M-10 | Import DBF/ZIP | `Dbf/DbfTabel.cs:70, 119-157`; `SursaDbf.cs:77, 115-131` | Numărul de înregistrări din antet e folosit direct ca mărime de listă (`new List<DbfRand>(nrInregistrari)`): un antet fals cere câțiva GB; `checked((int)…)` dă `OverflowException` (500, nu 400); un tabel cu rânduri de 1 octet și 1 GB produce un miliard de obiecte. Numărul de intrări din arhivă e nelimitat; fiecare tabel (până la 1 GB) e ținut întreg în memorie; fără limită de timp. Doar super-adminul poate încărca, deci riscul e mic. Bine: nimic nu se despachetează pe disc (nu există „zip slip”), mărimea declarată e verificată față de cea reală. | Capacitatea listei = min(antet, octeți/lungime rând); limite pe număr de intrări și pe total; `DbfException` în loc de excepții generice. | VERIFICAT |
| M-11 | Instalare | `tools/instalare/Instaleaza.ps1:151-155, 185-201, 274` | Dosarul `%ProgramData%\Salarii` și `setari.env` (parola bazei, parola certificatului), apoi cheia copiilor, se creează la pașii 2–6, iar drepturile se restrâng abia la pasul 7 (linia 274). Între ele (minute: parola super-adminului tastată, prima copie, proba de refacere) fișierele au drepturile implicite din ProgramData – citibile de orice utilizator local al serverului. | `icacls` imediat după crearea dosarului (pasul 2), înainte de a scrie ceva în el. | VERIFICAT |
| M-12 | Copii | `Instaleaza.ps1:57`; `ServiciuCopii.cs:16` | Implicit, copiile stau în `%ProgramData%\Salarii\copii`, lângă `chei\` (cheile CNP și cheia copiilor), pe același disc: cine ia dosarul are tot. Documentația recomandă alt loc, dar implicitul e cel slab. O singură cheie de copii pentru toate spitalele. | La instalare, avertisment clar sau parametru obligatoriu; cheia copiilor pe stick, nu lângă copii. | VERIFICAT |
| M-13 | Copii | `Endpointuri.cs:286-287`; `ServiciuCopii.cs:54, 74`; `StareCopii.cs:88-96` | Administratorul unui spital primește starea copiilor întregului server, cu textul greșelii (`e.Message`): căi de pe server, mesaje pg_dump, eventual codurile altor spitale („Lipsește cheia CNP pentru: …”). Fără efect la instalarea locală; în cloud doar dacă `COPII_DIR` e setat. | Pentru administratorul spitalului doar felul avertismentului, fără text. | VERIFICAT |
| M-14 | `/stare` | `Program.cs:96-110` | Fără logare: dă versiunea exactă a programului și face o interogare în bază la fiecare cerere. | Versiunea doar pentru adrese locale sau cu un cod; răspuns ținut câteva secunde. | VERIFICAT |
| M-15 | Conturi | `ServiciuConturiSpital.cs:58-61`; `ServiciuAdministrare.cs:88-91` | Administratorul unui spital află dacă un e-mail are cont la **alt** spital („Există deja un cont cu acest e-mail”). | Acceptabil; eventual mesaj neutru. | VERIFICAT |
| M-16 | Configurare | `appsettings.json:8`; `Program.cs` | `AllowedHosts: "*"`; fără `UseForwardedHeaders` (în cloud, în spatele unui proxy, redirecționarea https și cookie-ul „Secure” depind de el); cheile sesiunilor sunt protejate cu DPAPI doar pe Windows (`Program.cs:36-39`) – pe Linux ar sta necriptate pe disc; fără `CHEI_SESIUNI_DIR`, o repornire scoate pe toți din cont. | De stabilit odată cu găzduirea cloud. | VERIFICAT |
| M-17 | Jurnal | `SalariiDbContext.Audit.cs`, `JurnalizareAudit.cs` | Jurnalul nu poate fi schimbat sau șters prin niciun endpoint (bine), dar nu are nicio protecție împotriva modificării direct în bază (utilizatorul programului e proprietarul tabelului); operațiile în masă scriu un singur rând-rezumat (import, șablon, calcul, închidere, sumele de dinainte: `AuditActiv = false` în 7 locuri) – acceptabil, dar la importul din Excel nu rămâne cine a fost angajat. | Înlănțuire cu amprentă (hash) sau copie zilnică a jurnalului în afara bazei. | VERIFICAT |
| M-18 | Date în bază | `Salarii.Domeniu/Luna.cs:73-77`, `Personal.cs` | Doar CNP-urile sunt criptate. Codurile de diagnostic, gradul de handicap, contul bancar, adresa și actul de identitate sunt în clar în bază și în copii (copiile sunt criptate). | De hotărât cu DPO-ul; cel puțin diagnosticul criptat ca CNP-ul. | VERIFICAT |
| M-19 | Pachet | `tools/pachet.ps1`, `tools/instalare/*.ps1` | Pachetul de instalare și scripturile nu sunt semnate; IT-ul spitalului rulează cu `-ExecutionPolicy Bypass` ce primește. | Semnătură digitală sau cel puțin amprenta SHA-256 comunicată separat. | VERIFICAT |

---
## 4. Ce am verificat și e bine făcut

**Separarea spitalelor**
- Spitalul cererii vine numai din revendicarea `salarii:spital` a cookie-ului semnat (`SpitalCurent.cs:59-68`), recitit din
  catalog și verificat `Activ` la fiecare cerere. Niciun endpoint `/api/spital/**` nu are cod sau id de spital în adresă, în
  interogare sau în corp. `marca`, `id` de rând, `banca`, `luna` se caută doar în baza spitalului din cookie.
- Baza și cheia CNP se deschid pe cerere (`AddScoped<SpitalCurent>`), nu se țin în memorie între cereri; nu există
  `static` cu stare, cache sau `DbContext` comun (singurele `AddSingleton` sunt opțiunile și furnizorul de chei, fără stare).
- Numele bazei = prefix + cod, iar codul e validat cu `^[a-z][a-z0-9_]{1,29}$` (`CheiCnp.cs:29-39`) la creare și la orice
  citire a cheii; conexiunea se face cu `NpgsqlConnectionStringBuilder` (`SalariiDbContext.cs:379-380`), nu prin lipire de
  text. Numele și adresa spitalului nu intră în nicio comandă.
- Conturile: administratorul unui spital poate lucra doar pe conturile cu `SpitalId` al lui
  (`ServiciuConturiSpital.cs:156-168`), nu pe al lui însuși, și poate da doar rolurile de spital
  (`Roluri.DeSpital`, linia 153) – nu poate face un super-admin. `CreeazaContAsync` refuză super-admin cu spital și cont de
  spital fără spital (`ServiciiCatalog.cs:74-79`). Nu există niciun cont sau parolă implicită în cod sau în migrări.
- Toate rutele `/api/admin/**` au politica `SuperAdmin` pe grup; politica implicită cere logare pentru orice rută uitată.

**Autentificare**
- Parole cu ASP.NET Identity (hash PBKDF2), minimum 12 caractere; blocare 5 încercări / 15 minute, activă și pentru conturile
  noi; parola provizorie e generată cu generator criptografic (`ServiciuConturiSpital.cs:137-148`, ~79 de biți) și contul nu
  poate face nimic până nu o schimbă (toate politicile refuză revendicarea de acces provizoriu).
- Cookie `HttpOnly`, `SameSite=Strict`, `Secure` în afara dezvoltării; API-ul răspunde 401/403, nu redirecționează.
- Schimbarea parolei cere parola veche și reface sesiunea. Nu există CORS deschis, Swagger, pagini de depanare sau endpointuri
  de test. `appsettings.json` nu are nimic sensibil; `appsettings.Development.json` are doar nivelurile de jurnal și e
  scos din pachet (`tools/pachet.ps1:40`).
- Greșelile neprevăzute ies ca „problem details” fără detalii tehnice (`UseExceptionHandler` + `AddProblemDetails`).

**CNP-uri și criptare**
- `ProtectieCnp.cs`: AES-256-GCM, nonce aleator de 12 octeți la fiecare criptare, etichetă de 16 octeți, octet de versiune;
  cheia de criptare și cea de amprentă sunt derivate separat (HKDF-SHA256) din cheia spitalului de 32 de octeți, generată cu
  `RandomNumberGenerator`. **Amprenta pentru căutare e HMAC-SHA256 cu cheie**, nu un hash simplu – nu se poate reface CNP-ul
  din ea fără cheie. O cheie greșită sau o valoare modificată dă eroare clară, fără să arate cheia.
- Cheia nu se suprascrie niciodată (`FileMode.CreateNew`), nu e în bază și nu e în copii. CNP-ul nu apare în adrese
  (căutarea e POST), în mesaje de eroare sau în jurnal („[criptat]”).
- Exportul scoate coloanele `_amprenta` și decriptează doar pentru super-admin.

**Copii de siguranță**
- `CriptareCopie.cs`: AES-256-GCM pe blocuri de 1 MB, cheie de fișier derivată cu sare aleatoare (deci nonce-ul = numărul
  blocului nu se repetă între fișiere), antetul și semnul „ultimul bloc” autentificate – blocuri mutate, scoase sau o copie
  tăiată se descoperă. Nimic necriptat pe disc (pg_dump → criptare → fișier).
- Parola bazei ajunge la pg_dump/pg_restore prin variabilă de mediu a procesului, nu pe linia de comandă; argumentele se dau
  ca listă (`ArgumentList`), fără interpretor de comenzi – nu e loc de injecție. `create/drop database` folosesc nume puse
  corect între ghilimele (`ServiciuCopii.cs:386`). Refacerea trece prin baze separate, verificate.

**Injecții**
- Nicio interogare SQL alcătuită din date ale utilizatorului: doar EF Core/LINQ; cele 6 comenzi SQL scrise de mână au text
  fix sau nume de tabele luate din `information_schema`.
- D112 și D100 se scriu cu `XElement` (caracterele speciale sunt tratate automat) și se verifică cu schema.
- Interfața: niciun `dangerouslySetInnerHTML`, `innerHTML`, `eval`, `localStorage` cu date, nicio redirecționare din
  parametri; cererile sunt `same-origin`.
- Evaluatorul de formule nu rulează cod (spre deosebire de `&` din FoxPro) – singura lui problemă e adâncimea (I-2).
- Importul ZIP citește din arhivă fără să scrie pe disc; numele fișierelor din arhivă nu devin căi.
- Numele fișierelor descărcate sunt puse de `Results.File` (codate corect în `Content-Disposition`).

**Instalare**
- Utilizatorul PostgreSQL al programului e `NOSUPERUSER` (doar `CREATEDB`), cu parolă generată de 32 de caractere; serviciul
  Windows rulează sub contul virtual `NT SERVICE\Salarii`, fără drepturi de administrator; dosarul cu setări și chei ajunge
  restrâns la administratori, sistem și serviciu; firewall doar pe profilurile Domain și Private; https cu certificat.
- Parola administratorului PostgreSQL și a super-adminului se tastează, nu se păstrează și nu apar pe linia de comandă.

## 5. Istoricul git

Am parcurs toate cele 104 commit-uri (`git log --all -p`, 12 MB de diferențe), cu fișierele adăugate și apoi șterse.

- **Chei private, fișiere `.env`, `.cheie`, `.pfx`, DBF, CSV, Excel, arhive, imagini:** niciunul, nici măcar șters ulterior.
  Fișiere șterse în istoric: `web/src/lib/stil.ts`, `src/Salarii.Migrare/Program.cs`, `tools/genereaza_cheie_cnp.ps1`,
  două fișiere ale motorului – niciunul cu secrete.
- **Parole și conexiuni:** doar texte-model (`.env.example`), variabile în scripturi și parole de test în `tests/`. Nicio
  conexiune reală cu parolă.
- **CNP-uri (13 cifre cu cifra de control corectă):** doar în `tests/` și o dată în `docs/18-test-cu-utilizator.md`; sunt
  construite (numere de ordine 0101, 0213 …; în `SpitalExersare.cs` și `tools/demo_spital.py` se generează cu o funcție).
  În `legacy/` nu apare niciun CNP și niciun IBAN.
- **IBAN-uri:** 4, toate de test (`RO49AAAA…`).
- **`legacy/`:** `Str2Pass` e doar funcția de codare; nu există parole scrise în cod. Două șiruri de conexiune la fișiere
  Access au `UID=admin` fără parolă (valoarea implicită a Access). Importul nu citește tabelul de utilizatori al programului
  vechi.
- **`.gitignore`** acoperă ce spune `CLAUDE.md`: DBF/FPT/CDX/DBC, `Data/`, CSV, Excel, `.env`, `.env.local`, chei, `pachete/`,
  `appsettings.Development.json`; `web/.gitignore` acoperă `*.local` și `capturi/`. Fișierele locale prezente în copie
  (`.env.local`, `web/.cont-demo.local`, `web/.cont-proba.local`, `legacy/Data/`) sunt ignorate și nu au fost niciodată urcate.
- De verificat de Andrei (nu se vede din cod): depozitul `origin` de pe GitHub să fie **privat** – conține tot codul
  programului vechi și documentația internă. În commit-uri apare adresa lui de e-mail (normal pentru git).

## 6. Piste pentru probe pe viu

Toate pe instanța de probă, cu conturi de test. `C` = cookie-ul `salarii.sesiune` al contului numit.

**P-1 (I-1) Sesiunea după blocare.**
1. `POST /api/autentificare/logare` cu `{"email":"<cont salarizare>","parola":"…"}` → păstrează cookie-ul `C_sal`.
2. Cu administratorul: `POST /api/spital/utilizatori/{id}/blocare`.
3. Așteaptă 6 minute, apoi `GET /api/spital/angajati` cu `C_sal`.
   Așteptat dacă am dreptate: **200** (ar trebui 401). La fel după `PUT /api/spital/utilizatori/{id}` cu
   `{"numeComplet":"…","rol":"Consultare"}`: `POST /api/spital/luna/calcul` cu `C_sal` → dacă dă 200, rolul vechi încă merge.

**P-2 (I-2) Formula adâncă – OPREȘTE API-ul.**
`POST /api/spital/nomenclatoare/sindicate`, `Content-Type: application/json`, cont Salarizare, corp
`{"denumire":"proba","formula":"<200000 × '('>1","plafon":0}`. Așteptat: conexiunea se rupe, procesul dispare.
Variantă: `PUT /api/spital/setari/FormulaSindicatMembri` cu aceeași formulă în valoare (numele exact al câmpului din
`SetareDate` de verificat). Variantă blândă, fără cădere: formula `1.2.3` → probabil 500 în loc de 400.

**P-3 (M-2) Cerere de pe alt site.**
`curl -X POST https://<server>/api/spital/luna/calcul -H "Origin: https://alt-site.example" -H "Sec-Fetch-Site: cross-site" -b "salarii.sesiune=<C>"`
→ dacă răspunde 200, serverul nu verifică originea (rămâne doar `SameSite`). Verifică și în răspunsul de la logare că
`Set-Cookie` are `HttpOnly; Secure; SameSite=Strict`.

**P-4 (M-3, M-4) Antete.** `curl -sI https://<server>/` și `curl -sI -b … https://<server>/api/spital/angajati/1`:
lipsa `Strict-Transport-Security`, `Content-Security-Policy`, `X-Frame-Options`, `X-Content-Type-Options`, `Cache-Control: no-store`;
prezența `Server: Kestrel`.

**P-5 (I-3) Ce vede „Consultare”.** Cu un cont Consultare:
`GET /api/spital/angajati/1` → CNP, adresă, cont, CNP-urile copiilor în răspuns?
`GET /api/spital/angajati/1/luna` și `GET /api/spital/luna/certificate-d112?luna=2026-09-01` → coduri de diagnostic?
`POST /api/spital/persoane/cauta-cnp` cu `{"cnp":"<CNP de test>"}` → 200 cu nume?
Control: `GET /api/spital/declaratii/d112/fisier?luna=2026-09-01` → 403 (corect).

**P-6 Separarea spitalelor (ar trebui să reziste).** Cu administratorul spitalului A:
`POST /api/spital/utilizatori/{id al unui cont din B}/parola-noua` → 400 „Contul nu există la acest spital”;
`GET /api/admin/spitale` și `GET /api/admin/spitale/<cod B>/export` → 403;
`POST /api/spital/utilizatori` cu `{"email":"x@test.ro","numeComplet":"X","rol":"SuperAdmin"}` → 400 „Alegeți rolul”;
`GET /api/spital/rezumat?spital=<cod B>` și cu antetul `X-Spital: <cod B>` → tot spitalul A;
cont cu parolă provizorie: `GET /api/spital/angajati` → 403.

**P-7 (M-1, I-8) Logare.** `POST /api/autentificare/logare` cu e-mail inexistent vs. existent și parolă greșită: compară
mesajul și timpul; 6 încercări greșite pe contul de super-admin de test → blocat 15 minute? 100 de cereri în 10 secunde →
vreun 429? (așteptat: niciunul).

**P-8 (I-4) Excel mare.** `POST /api/spital/luna/comparare/sume`, `Content-Type: application/vnd.openxmlformats-officedocument.spreadsheetml.sheet`,
cu un `.xlsx` de câțiva MB care are o foaie cu 5–10 milioane de celule: urmărește memoria procesului și timpul. Nu urca
direct la zeci de milioane pe calculatorul de lucru.

**P-9 (M-14) `/stare`** fără cookie → versiunea apare? **P-10 (M-13)** `GET /api/spital/copii` cu administratorul
spitalului, după o copie eșuată intenționat (dosar inexistent) → ce text apare în `mesaj`.

## 7. Ce nu am putut verifica prin citire

- Comportamentul real al cookie-ului și al antetelor (P-1, P-3, P-4) – rezultă din cod, dar confirmarea e pe viu.
- Drepturile efective pe dosare după instalare și drepturile utilizatorului PostgreSQL pe un server instalat.
- Dacă depozitul GitHub e privat și cine are acces la el.
- Configurarea cloud (nu există încă: proxy, seif de chei, copiile serviciului de baze de date).
- Vulnerabilități cunoscute în pachete (verificate separat de coordonator: niciuna).
- Conținutul PDF-urilor (MigraDoc scrie text, nu interpretează marcaje – nu am văzut risc) și fonturile de pe server.
