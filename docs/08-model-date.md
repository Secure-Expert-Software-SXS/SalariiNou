# Modelul de date al noului program (etapa 2)

Baza de date: PostgreSQL instalat direct în Windows (decizia lui Andrei, decembrie 2026), accesat prin EF Core.
Codul bazei de date stă într-un proiect nou, `src/Salarii.Date/` (contextul EF Core și migrările); entitățile în
`src/Salarii.Domeniu/`. Motorul de calcul (`Salarii.Calcul`) rămâne fără acces la baza de date: primește
`IntrareAngajat` + `ParametriLuna`, ca acum.

## Conectare (doar pe calculatorul de dezvoltare)

Șirul de conectare se citește din `DB_CONEXIUNE` (variabilă de mediu sau linie în `.env.local`, ignorat de git).
Parola nu intră niciodată în git și nu se scrie în chat. Baza de dezvoltare: `salarii_dev`.

## Separarea spitalelor (decis: varianta A, decembrie 2026)

- **A. O bază de date separată pentru fiecare spital (recomandat).** Datele unui spital nu pot ajunge din greșeală la
  altul; copia de siguranță și restaurarea se fac pe spital; se instalează la fel pe serverul spitalului sau în cloud
  (acolo, o mică bază „catalog” spune ce bază are fiecare spital). Actualizarea structurii se aplică pe fiecare bază.
- **B. O singură bază, cu codul spitalului în fiecare tabel.** Mai simplu de administrat în cloud, dar orice filtru
  uitat poate amesteca datele; separarea depinde de disciplina codului.

## Principii

1. **Bani = `numeric(18,2)`** în baza de date (`decimal` în C#); zilele și orele `numeric(9,2)`.
2. **Tot ce se schimbă în timp are perioadă de valabilitate** (`ValabilDeLa`, `ValabilPanaLa`, gol = fără sfârșit):
   salariul tarifar, sporurile acordate, funcția, locul de muncă, regimul de lucru, gradația, reținerile, parametrii
   legali și **setările** spitalului. Astfel recalcularea unei luni vechi folosește exact ce era valabil atunci.
3. **Rezultatele unei luni închise nu se modifică**: se păstrează rezultatul complet al calculului (toate sumele,
   inclusiv detaliile pe certificat, gardă, reținere), plus versiunea motorului care l-a produs.
4. **CNP-ul se păstrează criptat**; pentru căutare și pentru cumulul pe CNP se păstrează și o amprentă (HMAC) a lui,
   din care CNP-ul nu se poate reconstitui. Cheile stau în afara bazei de date (decis decembrie 2026, vezi
   „Cheia CNP” mai jos).
5. **Jurnal de audit** pentru orice modificare a datelor salariale: cine, când, ce tabel/rând, valoarea veche și nouă.
6. Denumiri în română, fără diacritice în numele tabelelor și coloanelor (ex. `contracte`, `salarii_tarifare`).

## Entități (prima versiune)

| Grup | Tabele | Din programul vechi |
| --- | --- | --- |
| Persoane | `persoane` (CNP criptat + amprentă, nume, prenume, date personale), `persoane_intretinere` | `fispers` (partea de persoană), `dedang` |
| Contracte | `contracte` (marcă, tip, loc de muncă principal/secundar, date angajare/încetare, card, casa de sănătate cu codul D112), `contracte_incadrari` (funcție, loc de muncă, regim de lucru, gradație/grad, vechime, condițiile de muncă – pe perioade), `salarii_tarifare`, `sporuri_acordate` | `fispers`, `SalariiTarifare`, `spang` |
| Lună de lucru | `luni` (an, lună, deschisă/închisă), `ore_speciale`, `concedii`, `concedii_medicale`, `garzi`, `prime`, `retineri_angajat` (+ valoarea pe lună), `valori_luna` (sume introduse manual pe lună: premii, diferențe, Prima2, Spor21, norma de hrană manuală …) | `OreSpeciale`, `CONCANG`, `CONCMANG`, `Garzi_Ang`, `primeang`, `retang`, câmpurile manuale din `fispers` |
| Rezultate | `rezultate_luna` (o linie pe contract și lună: sumele principale ca coloane + rezultatul complet ca JSON), `probleme_luna` | `fispers` (partea calculată), `istoric`, `retang.VALOARE`, `concmang` (sume) |
| Nomenclatoare | `sporuri`, `functii`, `locuri_munca`, `regimuri_lucru`, `tipuri_concediu`, `tipuri_concediu_medical` (+ tranșe), `tipuri_garda` (+ ore lunare), `tipuri_retinere`, `sindicate`, `grade`, `gradatii`, `grade_handicap`, `tipuri_bursa`, `banci` | tabelele cu același rol |
| Parametri | `parametri_legali` (cod + perioadă + valoare: salariu minim, salariu mediu, procente CAS/CASS/șomaj/CAM, impozit pe tichete …), `grila_impozit`, `grila_vechime`, `setari` (id + perioadă + valoare), `calendar` (zilele lucrătoare) | `parlun`, `ParametriLunari`, `grilaimp`, `sporvec`, `setari`, `zile` |
| Securitate | utilizatori și roluri (ASP.NET Identity), `jurnal_audit` | `utilizatori` (parolele nu se migrează) |

Grila deducerii personale și suma neimpozabilă pentru salariul minim sunt rânduri în `parametri_legali`, cu perioadă
(codurile `Deducere…` și `SumaNeimpozabila…` din `CoduriParametri`; citite de `DeducereDinParametri`). O lege nouă
înseamnă un rând nou, valabil de la o dată: lunile de dinainte se calculează mai departe cu valorile vechi (testul
`ApiInchidereTeste.O_lege_noua_a_deducerii_inseamna_doar_un_rand_nou_de_parametri`). Un spital nou le primește din
șablonul național; bazele existente le-au primit prin migrarea `DeducereInParametri`; importul din programul vechi le
ia tot din șablon (programul vechi le avea în cod). Rămân încă în cod codurile CM pentru CASS.

## Stadiu

- Făcut (decembrie 2026), migrările `Initiala` și `DateLunaRezultateAudit`:
  - nomenclatoarele, parametrii legali, grilele, setările, calendarul;
  - persoanele (CNP criptat + amprentă), persoanele în întreținere, contractele, încadrările pe perioade, salariile
    tarifare, sporurile acordate, valorile de referință (ex. `SALT201803`);
  - datele lunii: `luni`, `concedii`, `certificate_medicale` (cu sumele calculate pe certificat, folosite în lunile
    următoare), `ore_speciale`, `garzi`, `prime`, `retineri_contract`, `ajutoare_deces`, `valori_luna` (starea
    contractului în lună și sumele introduse de mână; o linie pe contract și lună);
  - `rezultate_luna` (sumele principale + rezultatul complet ca JSON + versiunea motorului), `probleme_luna`;
  - `jurnal_audit`, completat automat la fiecare salvare, în aceeași tranzacție: utilizator, dată, tabel, cheie,
    operație, valorile vechi și noi (la modificare doar câmpurile schimbate). Câmpurile criptate apar ca „[criptat]”.
    Se poate opri doar la importul inițial (`AuditActiv = false`), care scrie un singur rând-rezumat.
- Reguli: codurile din nomenclatoare se păstrează (nu se generează), pentru că setările le folosesc. Ștergerea unui rând
  de nomenclator folosit e blocată; ștergerea unei persoane/unui contract șterge și detaliile lui. Câmpurile calculate
  din tabelele vechi (ex. `OreSpeciale.VALORE150`, `Garzi_Ang.VALOARE`, `retang.VALOARE`) nu se copiază în datele
  lunii: ele sunt în rezultat.
- Urmează: ecranele (etapa 3) lucrează direct pe aceste tabele.

## Cheia CNP (decis: o cheie pe spital, în afara bazei, decembrie 2026)

- Fiecare spital are o **cheie principală** de 32 de octeți, generată aleator când se creează spitalul. Din ea se
  obțin (HKDF) două chei: una pentru criptare (AES-256-GCM) și una pentru amprentă (HMAC-SHA256). Același CNP are
  amprente diferite în spitale diferite, iar ce a criptat un spital nu se poate citi cu cheia altuia.
- Cheile vin de la un **furnizor de chei** (`IFurnizorCheiCnp`, în `Salarii.Date/CheiCnp.cs`); restul programului
  nu știe unde stau. Variante:
  - **fișiere** (`CHEI_CNP_DIR`): câte un fișier `<cod spital>.cheie` într-un dosar protejat. Pentru instalarea locală
    și pentru calculatorul de dezvoltare (dosarul `chei_cnp`, lângă proiect, nu în el);
  - **seif de chei în cloud**: se adaugă ca a doua variantă când se alege furnizorul de cloud; nimic altceva nu se
    schimbă.
- O cheie nu se înlocuiește niciodată (crearea refuză un fișier existent). Nu stă niciodată în baza de date, în git
  sau în copiile de siguranță ale bazei.
- La crearea spitalului cheia se copiază pe un suport separat, ținut în seif. **Fără cheie, CNP-urile din baza
  spitalului nu se mai pot citi.**
- Formatul valorii criptate: versiune (1 octet) + nonce (12) + etichetă de autenticitate (16) + text criptat.
  Versiunea permite schimbarea cheii mai târziu, fără să se piardă datele vechi.

## Catalogul, conturile și izolarea spitalelor (făcut, decembrie 2026)

- **Catalogul** (`src/Salarii.Catalog`, baza `salarii_catalog`, setarea `CATALOG_BAZA`): lista spitalelor (cod, nume,
  CUI, adresă, baza de date, activ), conturile utilizatorilor și rolurile, plus jurnalul lui de audit.
- **Baza unui spital** se numește `PREFIX_BAZE_SPITALE` + cod (implicit `salarii_<cod>`), pe același server
  PostgreSQL (`DB_CONEXIUNE`). Codul: 2–30 de caractere, litere mici, cifre și „_”.
- **Crearea unui spital** (`ServiciuSpitale.Creeaza`): baza nouă cu migrările aplicate, rândul din catalog și cheia
  CNP. Refuză un cod, o bază sau o cheie care există deja; dacă un pas eșuează, îi anulează pe cei de dinainte.
- **Conturi** (ASP.NET Identity, în catalog): utilizatorul se loghează cu e-mailul; parola are cel puțin 12 caractere
  (lungimea contează, nu combinațiile de caractere); după 5 încercări greșite contul se blochează 15 minute. Parolele
  sunt doar hash-uite și nu apar în jurnalul de audit.
- **Roluri**: `SuperAdmin` (Andrei: administrează spitalele, nu aparține niciunui spital și nu vede datele lor),
  `AdministratorSpital`, `Salarizare`, `Contabilitate`, `Consultare` (toate legate de un spital).
- **Izolarea**: spitalul unei cereri vine numai din contul logat (nu din adresă sau din datele trimise). API-ul
  deschide doar baza și cheia acelui spital; un spital dezactivat pierde accesul imediat, și la sesiunile deschise.
  Testele (`tests/Salarii.Teste/MultiSpital`) verifică asta pe un mediu separat, șters la final.
- Super-adminul face aceste operații din ecranele de administrare (`docs/14-administrare.md`); consola
  `src/Salarii.Administrare` rămâne pentru instalare și întreținere (vezi comenzile din `CLAUDE.md`).

## Șablonul național (făcut, decembrie 2026)

Un spital nou, fără date din programul vechi, pornește de la `src/Salarii.Date/Sabloane/sablon-national.json`
(fișier text cu comentarii, inclus în program; citit de `SablonNational`). Conține doar valori legale și nomenclatoare
naționale, nimic dintr-un spital anume:

- parametrii legali (salariul minim și mediu, CAS, CASS, șomaj, CAM, impozitul pe tichete, sporul de noapte, ora
  normei), grila de impozit, grila de vechime cu gradațiile și gradele;
- tipurile de concediu (cu categoria folosită la calcul), concediile medicale după codul de indemnizație și cine
  plătește fiecare zi (unitatea sau asigurările), gradele de handicap, regimurile de lucru obișnuite, tipurile de
  gardă și orele medii lunare, bursele rezidenților, un tip de primă;
- calendarul: weekendurile și sărbătorile legale (Codul muncii, art. 139; Paștele ortodox calculat), din anul
  dinaintea șablonului până în 2099. Spitalul marchează apoi zilele libere în plus.

Valorile sunt cele pentru septembrie 2026. Testul `SablonNationalTeste` le compară cu programul vechi: identice, iar
calendarul calculat coincide cu zilele marcate de spital în 2025–2026. Diferențe voite: CAM 2,25% (programul vechi
avea 0 în parametrii lunii, nefolosit) și baza gărzilor (vezi mai jos).

**De verificat de un specialist** (marcate „VERIFICAT?” în fișier): procentul CAM; cine plătește primele zile la
codurile 06, 51 și 11; baza și procentele gărzilor.

**Salariul din martie 2018** (decembrie 2026, după răspunsul specialistului): gărzile și orele suplimentare, de noapte
și duble se calculează la salariul tarifar din martie 2018 al postului. E o coloană a încadrării
(`contracte_incadrari.salariu_martie2018`, cu perioada încadrării), completată la angajare, în fișă, în Excel sau la
import (din `SALT201803` al fișei vechi; migrarea `SalariuMartie2018` a mutat-o din valorile de referință). Motorul o
primește tot ca `SALT201803` (`ExpresieBaza.SalariuMartie2018`). Șablonul o pune ca bază a celor trei tipuri de gardă
și a orelor (setările `BazaOre…`). Cine are gărzi sau ore și nu are valoarea completată primește o problemă gravă
(„Baze de calcul necompletate”), iar sumele acelea ies 0.

Aplicarea: `ServiciuSpitale.AplicaSablonNational` (consola: `sablon --spital <cod>`; API:
`POST /api/admin/spitale/{cod}/sablon`). Doar într-o bază neconfigurată: șablonul și importul nu se amestecă (și
importul refuză o bază deja configurată). Durează aproximativ o secundă.

## Setările spitalului, cu nume (făcut, decembrie 2026)

Setările numerotate ale programului vechi (ex. „setarea 128”) au devenit setări cu nume clar, folosibile de un
spital nou fără să cunoască programul vechi:

- Lista: `src/Salarii.Domeniu/SetariSpital.cs` — 44 de setări, fiecare cu un cod (ex. `ValoareTichet`), denumirea
  de pe ecran, tipul (da/nu, sumă, procent, dată, formulă, bază de calcul, tip de reținere / spor / gardă), o
  explicație, valoarea implicită pentru un spital nou și numărul din programul vechi. `SetariSpital.Verifica` dă
  mesajul de eroare pentru o valoare greșită (pentru ecranul de setări).
- În bază: tabelul `setari` (cod, valabil de la / până la, valoare ca text în format fix). Calculul le citește cu
  `SetariLuna`; o setare fără rând valabil are valoarea implicită.
- **Import:** `SetariDinProgramulVechi` traduce setările vechi cu exact interpretarea verificată de testele golden
  (rezultatele rămân 295 din 295, și prin PostgreSQL). Setările vechi se păstrează și neschimbate, ca referință, în
  `setari_program_vechi`.
- **Spital nou:** șablonul național scrie toate setările: valorile legale din secțiunea `Setari` a șablonului
  (indemnizația de hrană 347 lei și plafonul de 6.000 lei net, neplata primei zile de concediu medical 01.02.2026 –
  31.12.2027, plafonarea sporului de doctorat 500 lei în 24.02 – 31.12.2026, bursa rezidenților 670 lei cu plafonul
  de 7.100 lei; toate VERIFICAT?), restul cu valoarea implicită.
- Valori implicite alese diferit de „lipsă” din programul vechi: contribuțiile la cumul se calculează pe CNP (regula
  5 din CLAUDE.md), suma pe card = suma de plată, bazele orelor (duble, de noapte, suplimentare) = salariul de bază
  (programul vechi folosea câmpul fișei `SalT201803`), sindicatul 0 până îl configurează spitalul.
- Migrarea `SetariCuNume` mută setările numerotate în `setari_program_vechi`; o bază importată înainte se reimportă
  (`import --spital <cod> --reface`) ca să primească setările traduse.

## API pentru introducerea datelor: nomenclatoarele (făcut, decembrie 2026)

Primul pas din „API pentru introducerea datelor” (înaintea interfeței). Logica stă în proiectul nou
`src/Salarii.Servicii` (servicii care lucrează pe baza unui spital, fără HTTP), iar API-ul doar le expune; așa
testul „spital gol” și interfața folosesc exact același drum.

- **Vocabularul ecranelor** (`Salarii.Servicii/Vocabular.cs`): denumiri clare în locul codurilor vechi, traduse în
  ambele sensuri. În bază rămân codurile vechi (pe care le folosește motorul), deci datele importate și cele
  introduse de mână sunt identice:
  - felul sporului: obișnuit (tip 1, sau 50 dacă se plătește și în concediu), indemnizație de conducere (4), salariu
    de merit (6), control financiar preventiv (12), doctorat (prescurtarea `SpDoctorat`, tip 83); sporurile Covid
    din programul vechi apar ca „din programul vechi” și nu se mai pot crea. Un spor existent își păstrează tipul
    (ex. 81, 85) cât timp nu i se schimbă felul sau bifa „se plătește și în concediu”;
  - modul de calcul: sumă fixă / procent din salariu (sporuri); sumă fixă / procent din venitul brut / din salariul
    tarifar / din salariul zilelor lucrate (rețineri). Procentul reținerii se arată în procente și se scrie ca
    fracție (1,5% → 0,015), ca în programul vechi;
  - categoria reținerii (poprire, chirie, comision CEC, alta), categoria OUG 63/2023 a funcției, „studii superioare”
    (nivelurile 1, 2, 6 din M500; nivelul exact se păstrează dacă nu contrazice bifa).
  Testul `VocabularTeste` verifică pe copie că fiecare rând importat, salvat înapoi neschimbat, rămâne identic.
- **Ce se poate modifica:** funcții, locuri de muncă, sporuri, tipuri de reținere, sindicate, bănci, tipuri de
  primă (`ServiciuNomenclatoare`). Listele din șablonul național (regimuri de lucru, tipuri de concediu, gărzi,
  grade de handicap, gradații, grade) se citesc. **Nu există ștergere.** Un rând nou primește codul următor.
- **Validare:** denumire obligatorie și unică în spital (fără a ține cont de litere mari/mici sau spații), procente
  în limite, alegeri din listă. Toate problemele unui formular vin odată, pe câmpuri (răspuns 400 cu `errors`), ca
  ecranul să le arate lângă câmp.
- **Adrese:** `GET /api/spital/nomenclatoare` (toate listele odată); pentru fiecare nomenclator modificabil
  `GET`, `POST` (adăugare) și `PUT /{id}` (modificare) la `/api/spital/nomenclatoare/{functii | locuri-munca |
  sporuri | tipuri-retinere | sindicate | banci | tipuri-prima}`.
- **Drepturi:** citesc toate conturile spitalului; modifică doar administratorul spitalului și salarizarea
  (politica `SpitalScriere`). Contabilitatea și consultarea primesc 403 la modificare. Orice modificare intră în
  jurnalul de audit, cu e-mailul contului.

## API pentru introducerea datelor: angajarea și fișa angajatului (făcut, decembrie 2026)

`ServiciuPersonal` (Salarii.Servicii), expus la `/api/spital/angajati` și `/api/spital/persoane`:

- **Căutare după CNP** înainte de angajare (`POST /persoane/cauta-cnp`; CNP-ul nu apare niciodată în adresă).
- **Angajare** (`POST /angajati`): datele personale (CNP verificat cu cifra de control; sexul și data nașterii se
  iau din CNP; persoanele din întreținere cu CNP), contractul (felul: contract de muncă / timp parțial / gărzi; loc
  de muncă principal sau secundar; banca și contul, IBAN verificat; sindicatul), încadrarea (funcția, locul de
  muncă, regimul de lucru, salariul tarifar, categoria OUG 63 sau „conform funcției”), vechimea la o dată și
  sporurile. Marca e următoarea liberă dacă nu se dă. Un CNP existent e refuzat, cu numele și marca persoanei,
  dacă nu se cere explicit „încă un contract” (cumul de funcții).
- **Fișa** (`GET /angajati/{marca}`), **lista** (`GET /angajati`, implicit doar activii din luna de lucru).
- **Modificări**: datele personale (`PUT /persoane/{id}`), datele contractului (`PUT /angajati/{marca}/contract`),
  vechimea (`PUT …/vechime`, gradația se potrivește), încadrarea și salariul de la o dată (`POST …/incadrari`: perioada
  veche se încheie în ziua dinainte; aceeași dată = corectare), sporurile (`POST …/sporuri`, `PUT …/sporuri/{id}`
  pentru sumă sau dată de sfârșit; nu se suprapune același spor), încetarea (`POST …/incetare`, fără dată = anulare).
- **Lunile închise nu se mai modifică**: perioadele noi încep cel mai devreme după ultima lună închisă; un spor plătit
  în luni închise nu-și mai schimbă suma (se încheie și se acordă din nou). La un angajat cu încadrarea de demult
  (spital pornit cu oameni existenți) perioadele încep după ultima lună închisă.
- **Luna deschisă** primește imediat rândul angajatului (activ, vechimea, salariul de încadrare), ca să intre în calcul.
- Vechimea pe luni se socotește deocamdată din vechimea scrisă în fișă plus timpul trecut; calculul exact lună de lună
  (fără zilele de suspendare, ca programul vechi la trecerea în luna următoare) vine cu închiderea lunii.

## API pentru introducerea datelor: luna de lucru (făcut, decembrie 2026)

`ServiciuLuna` (Salarii.Servicii), cu regulile comune despre luni în `LuniSpital` (folosite și la angajare):

- **Pornirea primei luni** (`GET /api/spital/luna` = starea, `POST /api/spital/luna/pornire`): doar la un spital fără
  nicio lună, dacă există parametrii legali și calendarul lunii. Fiecare contract activ primește rândul lunii
  (activ, vechimea, salariul de încadrare; dreptul la tichete 0, ca peste tot în copie). Lunile următoare se vor
  deschide la închiderea lunii (pas ulterior).
- **Datele unui angajat într-o lună**: `GET /api/spital/angajati/{marca}/luna[?luna=…]`; fiecare scriere răspunde
  cu luna actualizată.
  - Pontajul (orele speciale: noapte, suplimentare 150/200/300%, duble, absențe, zile nelucrate, penalizări, repaus):
    `PUT …/ore-speciale` (un rând pe lună; dacă salariul se schimbă în timpul lunii, câte un rând pe fiecare parte a
    lunii, ca sub-perioadele calculului; aplicația spune care sunt părțile).
  - Concediile (`…/concedii`): zilele lucrătoare se socotesc din calendar; nu se suprapun cu alt concediu sau cu un
    concediu medical (mesaj cu marca, tipul și zilele comune); se pot planifica și în lunile următoare.
  - Gărzile (`…/garzi`): în luna deschisă, cel mult 24 de ore pe zi.
  - Reținerile (`…/retineri`): pe luni, de la o lună până la alta sau până se încheie; la cele în procente suma nu
    se scrie (procentul e în nomenclator). Una făcută în luni închise se poate doar încheia.
  - Primele (`…/prime`): în luna deschisă.
  - `POST` adaugă, `PUT …/{id}` modifică, `DELETE …/{id}` șterge (doar în lunile deschise; ștergerea rămâne în
    jurnalul de audit).
- Testul `Motorul_calculeaza_angajatul_cu_datele_lunii` verifică drumul complet: angajat, concediu, gardă, primă,
  reținere și ore de noapte introduse prin API, apoi calculate de motor.

## API pentru calculul lunii și statul de plată (făcut, decembrie 2026)

`ServiciuCalcul` (Salarii.Servicii), sub `/api/spital/luna`:

- **Verificarea** (`GET …/verificare[?luna=…]`, oricine din spital): rulează tot calculul în memorie și nu scrie
  nimic. Lista de probleme are marca, numele, tipul, mesajul și dacă e gravă. Gravă = angajatul nu se poate calcula
  (fără încadrare, fără salariu tarifar în lună, fără rândul lunii, eroare în motor). Celelalte sunt avertismente:
  salariu sub minim, rest de plată negativ, gradație, schimbare de vechime și angajații fără cont bancar (plătiți în
  numerar).
- **Calculul** (`POST …/calcul[?luna=…]`, administrator spital și salarizare): doar într-o lună deschisă. Un angajat
  cu probleme grave nu oprește calculul celorlalți. Calculul nou înlocuiește rezultatele și problemele lunii, într-o
  singură tranzacție. Fiecare contract are un rând în `rezultate_luna`: sumele principale în coloane, rezultatul
  complet al motorului în JSON, plus versiunea motorului și ora calculului. Salariul de încadrare calculat se scrie
  pe rândul lunii, ca SALINCADRA în programul vechi. Jurnalul de audit primește un singur rând pentru tot calculul,
  cu numărul de angajați calculați și necalculați.
- **Statul de plată** (`GET …/stat-de-plata[?luna=…]`, oricine din spital): din rezultatele păstrate, așa că se poate
  citi și pentru lunile închise. Rândurile sunt grupate pe locuri de muncă, în ordinea din nomenclator, cu total pe
  fiecare loc și total general.
  - Coloanele de venit, adunate, dau venitul brut: salariul de bază, sporul de vechime, sporuri, ore suplimentare și
    de noapte, gărzi, indemnizația de concediu, concedii medicale, prime și alte venituri. „Alte venituri” e restul
    (norma de hrană, penalizări).
  - Urmează CAS, CASS, deducerea, impozitul, reținerile, suma de plată, partea pe card și restul în numerar.
  - Problemele lunii apar odată cu statul.
- Deocamdată statul e o listă de date (pentru ecran). PDF-ul și Excelul vin în etapa 4.

## Închiderea lunii (făcut, decembrie 2026)

`ServiciuInchidere` (Salarii.Servicii), sub `/api/spital/luna/inchidere`; în programul vechi „Inițializare program”
(`perlucr.scx`), rulat la trecerea în luna următoare.

- **Ce se vede înainte** (`GET`, oricine din spital): luna de închis (prima lună deschisă), luna următoare, câți
  angajați are și lista *problemelor*: luna nu a fost calculată; datele s-au schimbat după ultimul calcul (orice rând
  nou în jurnalul de audit după rândul calculului, cu numărul de modificări, ora și cine a făcut ultima); problemele
  ultimului calcul care opresc (`ServiciuInchidere.ProblemeCareOpresc`: angajat necalculat, rest de plată negativ,
  salariu de încadrare sub minim, grad / gradație greșită; schimbarea sporului de vechime nu oprește); lipsesc
  parametrii legali ai lunii următoare. Avertismentele verificării dinainte de calcul (ex. plata în numerar) nu opresc.
- **Închiderea** (`POST`, administrator spital și salarizare):
  - cu probleme, luna nu se închide, fără excepție (decizie 2026-12-06; coloana veche
    `spitale.inchidere_luna_cu_probleme` din catalog s-a șters);
  - vechimea fiecărui contract activ în lună crește (`Salarii.Calcul/VechimeLunara.cs`, ca procedura `vechime`):
    fiecare zi calendaristică a lunii, mai puțin zilele din concediile care nu intră în vechime (coloana nouă
    `tipuri_concediu.intra_in_vechime`: în șablon nu intră concediul fără plată și contractul suspendat; la import, bifa
    SCADE_VECH), zilele dinaintea angajării și cele de după încetare; orele de gardă se adună (coloana nouă
    `contracte.vechime_ore`) și fac zile la orele regimului de lucru. Vechimea rezultată se scrie în fișă, la data
    începutului lunii următoare;
  - luna se marchează închisă (cu data închiderii), luna următoare se deschide cu rândul fiecărui contract activ,
    iar calendarul ei se completează din lege dacă lipsește (ex. la un spital importat);
  - totul într-o tranzacție, cu un singur rând în jurnalul de audit.
- Nu se mai șterge și nu se mai copiază nimic, ca în programul vechi: datele au perioade, iar rezultatele fiecărei
  luni rămân în `rezultate_luna` (acesta e istoricul).
- O lună închisă nu se mai modifică, nu se mai calculează și nu se redeschide; statul ei rămâne de citit.
- **Verificat pe copia programului vechi** (`VechimeGoldenTeste`): vechimea după închiderea lui august 2026 este
  identică cu cea din fișele lui septembrie la toate cele 1123 de fișe comparabile (inclusiv 24 cu gărzi). O fișă
  are vechimea corectată de mână în septembrie și nu se compară.
- Diferență mică față de programul vechi: acolo, la trecerea lunilor în ani se aduna mereu 1 an (contează doar la peste
  23 de luni adunate deodată, deci practic niciodată).
- Bazele importate înainte au `vechime_ore` 0 (orele de gardă rămase se pierd până la un import nou cu `--reface`).

## API pentru concediile medicale (făcut, decembrie 2026)

`ServiciuLuna` (partea `ServiciuLuna.ConcediiMedicale.cs`), ca fereastra `fp_cm` din programul vechi; calculul în
`Salarii.Calcul/IndemnizatieConcediuMedical.cs` (funcții pure, cu teste):

- **Adrese**: `…/angajati/{marca}/concedii-medicale` (`POST`, `PUT …/{id}`, `DELETE …/{id}`; răspunsul e luna
  angajatului, cu lista `concediiMedicale`). `POST …/concedii-medicale/calcul[?id=]` arată baza, procentul și
  indemnizația pe zi înainte de salvare, fără să scrie nimic.
- **Un certificat = o lună calendaristică** și se plătește în luna lui. Pentru zilele din luna următoare se introduce
  certificatul în continuare. În copie așa sunt 3895 din 3897 de certificate.
- **Baza de calcul** (`bazacalculcm`):
  - Zilele de atins sunt zilele lucrătoare din cele 6 luni dinainte (câte are tipul).
  - Veniturile brute se adună de la luna cea mai recentă până se strâng tot atâtea zile lucrate (cu CO și CM).
    Ultima lună intră proporțional.
  - Plafoanele sunt 12 salarii minime pe lună și 12 × 6 salarii minime pe total.
  - Istoricul vine din `rezultate_luna`. Coloanele noi `zile_lucratoare_luna`, `zile_concediu_odihna` și
    `zile_concediu_medical` sunt completate de import (ORELUCRATO, ORECO, ORECM) și de calculul lunii.
  - Baza se poate scrie și de mână, cu zilele ei. E necesar când angajatul nu are venituri în program, de exemplu
    după adeverința angajatorului anterior.
  - Dacă istoricul are mai puțin de 6 luni, aplicația spune asta, ca observație.
- **Continuarea**: un certificat care începe a doua zi după altul.
  - Se recunoaște singură dacă diagnosticul e același; se poate și bifa.
  - Preia baza certificatului anterior și numără zilele anterioare până la certificatul inițial.
  - Un certificat care are o continuare nu se modifică și nu se șterge până nu se modifică sau șterge continuarea.
- **Procentul**:
  - Vine din grila după durată (tabelul nou `procente_concediu_medical`), dacă există una valabilă la data
    certificatului inițial. Codul 01 din 1 august 2025: 55% până la 7 zile, 65% între 8 și 14, 75% de la 15. Zilele
    se socotesc cu cele anterioare.
  - Altfel vine din tranșa tipului (coloana nouă `transe_concediu_medical.procent`, din CONFCM).
- **Indemnizația pe zi**: media zilnică = baza / zile, cu 2 zecimale; indemnizația pe zi = media zilnică × procent, cu
  2 zecimale. Testul golden o confirmă pe toate cele 224 de certificate din 2025–2026 din copie.
- **Verificări**:
  - seria și numărul, unice în spital;
  - perioada într-o lună deschisă și în contract;
  - fără suprapuneri cu concedii sau alte certificate;
  - CNP-ul copilului (criptat) la îngrijirea copilului, codul de urgență la urgențe, codul bolii la bolile
    infectocontagioase;
  - un certificat nu poate fi și din ambulatoriu, și din spitalizare.
- **Motivul pentru care se plătește și prima zi** se alege din listă: tip exclus, spitalizare, program național de
  sănătate. Ecranul îl propune singur, ca programul vechi: tipul exceptat, apoi „prescris în spitalizare”, apoi
  „program național”; omul îl poate schimba.
- **Tipurile exceptate de lege de la neplata primei zile** (07 carantină, 08 sarcină și lăuzie, 15 risc maternal;
  răspunsul specialistului, decembrie 2026) au bifa `tipuri_concediu_medical.scutit_neplata_prima_zi` (în programul
  vechi, lista din setarea 158). La ele prima zi se plătește întotdeauna: certificatul primește motivul „tip exclus” la
  salvare, iar motorul nu reține prima zi nici la certificatele importate fără motiv.
- **La calculul lunii** (`ServiciuCalcul`), pe fiecare certificat plătit în lună se scriu prima zi plătită, apoi
  zilele și sumele pe unitate, buget și FAAMBP, ca în CONCMANG.
- **Tipurile de concediu medical** au coloane noi:
  - `luni_baza_calcul` (LUNI_BC);
  - `categorie` (UNIQUEID, spune ce date cere certificatul);
  - `activ`: tipurile inactive nu apar în listă.
- **Migrarea** completează aceste valori în bazele existente, după codul de indemnizație. Un import nou
  (`import --reface`) le ia direct din programul vechi.
- **De verificat cu legea** (sunt date, se schimbă fără cod):
  - procentul la codurile 02 și 03 (80% în CONFCM, deși numele spunea 100%);
  - procentul la codul 04 (100% în primele 30 de zile, apoi 80%).

## Testul „spital gol” (făcut, decembrie 2026)

`tests/Salarii.Teste/SpitalGol/SpitalGolTeste.cs` pornește de la nimic și merge numai prin API:

1. Super-adminul creează spitalul (`POST /api/admin/spitale`), aplică șablonul național și face contul de salarizare.
2. Salarizarea vede spitalul gol, adaugă nomenclatoarele proprii (funcție, loc de muncă, bancă, un spor de 15%,
   un sindicat cu formula „1% din salariul de bază”, o reținere CAR) și pornește luna septembrie 2026.
3. Angajează 4 oameni, aleși să acopere cazurile obișnuite:
   - A: salariu 6000 și o primă de 500;
   - B: salariul minim, un copil în întreținere la școală (deducere personală + 100 lei), fără card;
   - C: spor 15%, 3 zile de concediu de odihnă, o gardă de 16 ore, sindicat și o rată CAR de 200;
   - D: concediu medical de boală obișnuită, 5 zile, cu baza din adeverința angajatorului anterior.
4. Verificarea dinainte arată doar plata în numerar a lui B; calculul și statul de plată dau exact sumele socotite
   de mână (socoteala e scrisă în comentarii, pas cu pas: venit brut, CAS, CASS, deducere, impozit, rețineri,
   de plată).
5. Închide septembrie (vechimea crește cu o lună; gărzile lui C mai adaugă 2 zile), calculează octombrie fără date
   noi și verifică din nou sumele socotite de mână (sporul, sindicatul și rata CAR continuă; prima nu).

Toate sumele au ieșit la prima rulare exact cum au fost socotite de mână. Testul nu acoperă încă: orele suplimentare
și de noapte, concediul de odihnă calculat din media ultimelor 3 luni (cere luni închise), cumulul de funcții pe
același CNP, angajarea sau încetarea în timpul lunii.

## Migrarea din programul vechi (făcut, decembrie 2026)

Comanda: `dotnet run --project src/Salarii.Administrare -- import --spital <cod>` (într-o bază goală) sau cu `--reface`
(șterge baza spitalului și o reface; cheia rămâne). Citește `DATA_DIR`; afișează doar numărul de rânduri și
observațiile. Pe calculatorul de dezvoltare copia pseudonimizată e importată în spitalul `dezvoltare`
(baza `salarii_dezvoltare`).

1. `ImportEntitati.Importa` (Salarii.Import) transformă DBF-urile în entități (`DateSpital`), cu CNP-urile criptate;
   `DateSpital.ScrieIn` le scrie într-o singură tranzacție (fără jurnal pe rând; un singur rând-rezumat în jurnal).
2. `ConversieMotor` (Salarii.Date) transformă entitățile în intrările motorului, cu aceleași selecții ca programul vechi.
3. **Verificare** (teste golden):
   - intrările motorului prin entități sunt identice cu cele citite direct din DBF, la fiecare angajat activ;
   - rezultatele sunt identice: 295 din 295, atât din memorie, cât și după scriere în PostgreSQL și citire înapoi
     (testul folosește o bază separată, `<baza>_test_import`, refăcută la fiecare rulare).
4. Reguli de import:
   - o persoană pentru fiecare CNP; contractele (mărcile) ei, cu încadrarea curentă „de oricând” (programul vechi nu
     păstrează istoricul încadrării); persoanele în întreținere se leagă de persoana mărcii;
   - rândurile mărcilor care nu mai au fișă (35 în copie) nu se importă;
   - codul 0 (necompletat) la tipul de reținere, de primă sau de concediu medical devine „gol”; un cod nenul absent
     din nomenclator primește un rând „(cod N, lipsă în programul vechi)”;
   - valorile de referință (`valori_referinta`) sunt doar câmpurile fișei folosite în formule și setări; salariul din
     martie 2018 (SALT201803) merge la încadrare;
   - `istoric.dbf` devine `rezultate_luna` (luni închise): sumele principale ca coloane, restul sumelor nenule ca JSON,
     fără datele personale din istoric;
   - parametrii legali, grilele și setările primesc valabilitate de la luna curentă a copiei (istoricul lor nu e în copie).
5. Lunile anterioare (directorul de istoric, setarea 138) se vor importa când va fi disponibil.
