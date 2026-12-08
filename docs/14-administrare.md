# Modulul de administrare (super-admin)

Ecranele lui Andrei: punerea în funcțiune a spitalelor și ajutorul dat lor, fără comenzi tastate. Super-adminul nu
aparține niciunui spital și nu vede datele salariale (CNP-uri, sume); vede doar starea fiecărui spital.

## Făcut (decembrie 2026)

**Lista spitalelor** (`/administrare`): numele, CUI-ul, câți angajați au contract neîncetat în luna de lucru, luna
de lucru, ultima lună închisă, câte conturi are și starea pe scurt („Neconfigurat: așteaptă importul sau șablonul”,
„Configurat, luna de lucru nepornită”, „În lucru”, „Dezactivat”, „Baza nu se poate citi”). Starea se citește din
baza fiecărui spital; o bază care nu se poate deschide apare cu mesajul ei, fără să oprească lista.

**Spital nou, pas cu pas** (`/administrare/spital-nou`):

1. Datele spitalului: numele, CUI-ul (cu sau fără „RO”; se păstrează doar cifrele, verificate cu cifra de control
   și unice între spitale; e nevoie de el în D112), adresa și codul în program. Codul se propune din nume
   („Spitalul Municipal de Test” → `sm_test`) și nu se mai schimbă după creare: e numele bazei de date
   (`salarii_<cod>`) și al cheii CNP (`<cod>.cheie`).
2. Cum începe: **din șablonul național** (parametrii legali de acum, nomenclatoarele naționale, setările obișnuite) sau
   **cu datele din programul vechi** (baza rămâne goală, pentru că importul cere o bază goală). Un spital lăsat gol se
   poate configura mai târziu din fișa lui.
3. Primul administrator al spitalului: e-mail și nume. Primește o parolă provizorie, arătată o singură dată, pe care
   o schimbă la prima intrare; el face apoi conturile colegilor.
4. Confirmare. Toate datele se verifică înainte să se creeze ceva; o greșeală deschide pasul ei.

**Fișa spitalului** (`/administrare/spitale/<cod>`): datele (numele, CUI-ul și adresa se corectează pe loc; codul
nu), starea, configurarea din șablon pentru un spital gol (cu avertismentul că după ea importul nu se mai poate face)
și conturile spitalului, cu aceleași operații ca la administratorul spitalului (cont nou cu parolă provizorie, nume
și rol, parolă nouă, blocare). Nimic nu se șterge.

Codul: `Salarii.Catalog/ServiciuAdministrare.cs`, API `/api/admin/...` (`Salarii.Api/Endpointuri.cs`,
`MapAdministrare`), ecranele în `web/src/pagini/administrare/`. Testele: `ApiMultiSpitalTeste` (verificările,
duplicatele, conturile, izolarea), testul „spital gol” prin API și prin interfață (pornesc de la punerea în funcțiune).

**Importul din programul vechi** (în fișa unui spital gol): spitalul dă dosarul programului vechi (cel cu Inchlun.dbf și
dosarul Data) strâns într-o arhivă ZIP, pe care super-adminul o încarcă. Întâi „Verifică arhiva”: unitatea și CUI-ul ei
din programul vechi (`date_soc`), luna curentă, câți angajați au contract neîncetat, ce se importă (câte persoane,
contracte, concedii ...), ce s-a schimbat la conversie (observațiile importului) și ce oprește importul. Apoi „Importă
datele”, cu aceeași arhivă, care se verifică din nou.

- **Opresc importul:** spitalul are deja date (din șablon sau dintr-un import: importul cere o bază goală), spitalul e
  dezactivat, sau CUI-ul din programul vechi e valid și e al altei unități (arhiva greșită). Un CUI greșit în programul
  vechi (cifra de control) nu oprește: se spune doar că verificarea nu s-a putut face.
- **Arhiva:** dosarul programului se găsește oriunde în arhivă, după Data/Model/fispers.dbf (dacă sunt mai multe copii,
  de ex. și istoricul, se ia cea mai de sus). Se citesc din ea doar tabelele de care are nevoie importul, direct din
  arhivă, fără să se despacheteze pe disc (`Salarii.Import/SursaDbf.cs`, `ArhivaDbf`). Pe server, arhiva primită stă
  într-un fișier temporar care se șterge singur la sfârșitul cererii (`Salarii.Api/ArhivaImport.cs`); limita e de 2 GB
  de arhivă și 1 GB pe tabel. Se trimite ca `application/zip` (nu ca formular), deci alt site nu o poate trimite în
  numele super-adminului.
- **Lunile:** programul vechi nu marchează lunile închise (coloana INCHISA din Inchlun e mereu falsă); luna curentă e
  ultima. Importul pune toate lunile de dinainte ca închise (până la 7.12.2026 le punea deschise, deci luna de lucru ieșea
  prima din istoric: spitalul `dezvoltare`, importat înainte, trebuie reimportat).
- La o instalare locală sub IIS, limita de mărime a cererilor din IIS (`maxAllowedContentLength`, implicit 30 MB) trebuie
  mărită pentru adresa importului.

Codul: `Salarii.Import/ServiciuImportVechi.cs` (verificarea, importul, scrierea comună cu consola), API
`/api/admin/spitale/{cod}/import/verificare` și `.../import`. Testele: `ArhivaDbfTeste` (arhive mici, fără date),
`ApiImportTeste` și `ImportInterfataTeste` (arhiva copiei pseudonimizate; se sar fără `DATA_DIR`).

**Importul angajaților din Excel** (în fișa unui spital configurat din șablon și fără angajați), pentru spitalele care
nu vin din programul vechi:

- **Modelul** („Descarcă modelul Excel”) se face pentru fiecare spital, cu listele lui de alegere (regimuri de lucru,
  bănci, sindicate, sporuri, case de sănătate, condiții de muncă, grade de handicap). Foile: Instrucțiuni (ce se scrie în
  fiecare coloană), Funcții (cu conducere, studii superioare și categoria OUG 63, care schimbă calculul), Locuri de muncă,
  Angajați (un rând pe contract; o persoană cu cumul are două rânduri cu același CNP și „Funcția de bază: Nu” la al doilea),
  Sporuri, Persoane în întreținere și Venituri anterioare. Funcțiile și locurile pe care spitalul le are deja sunt scrise.
  Coloanele se găsesc după titlu (ordinea nu contează); listele se recunosc și fără diacritice. CNP-ul, IBAN-ul și luna
  sunt coloane de text, ca Excel să nu le strice.
- **Sporurile** au reguli (procent, sumă fixă, când se plătesc) care nu încap într-un rând de Excel: le pune întâi un cont
  al spitalului, la Nomenclatoare; modelul descărcat după aceea le are în listă.
- **Prima lună lucrată în program** se alege în ecran; importul o pornește. Vechimea din fișier e cea de la începutul ei.
- **Veniturile anterioare** (salariul de bază, brutul, zilele lucrătoare, lucrate, de concediu de odihnă și medical, pe
  lunile dinaintea primei luni) devin rezultatele unor luni închise, ca istoricul din programul vechi: din ele se
  calculează baza concediilor medicale și media concediului de odihnă în primele luni. Fără ele, primele certificate
  medicale au baza doar din lunile lucrate în program (sau introdusă de mână).
- **Verificarea** citește fiecare celulă, apoi face importul întreg într-o tranzacție pe care o anulează la sfârșit: fiecare
  contract trece prin aceleași verificări ca angajarea din ecran (`ServiciuPersonal.Angajeaza`), iar greșelile se pun la
  foaia, rândul și coloana lor (cel mult 300 arătate). Ce arată verificarea e exact ce face importul. **Importul** se
  păstrează doar dacă nu e nicio greșeală; altfel nu se scrie nimic. Jurnalul are un singur rând, „Import din Excel”.
- **Opresc:** spitalul neconfigurat, cu angajați sau dezactivat. Fișierul (cel mult 50 MB) nu se păstrează.
- Durata: la 1.200 de contracte cu câte 6 luni de venituri, verificarea ~8 s și importul ~7 s.

Codul: `Salarii.Servicii/ImportExcel/` (`ModelExcel`: foile, coloanele și modelul; `CitireExcel`: citirea celulelor;
`ImportDinExcel`: verificarea și scrierea), `Salarii.Import/ServiciuImportExcel.cs` (ce oprește importul), API
`/api/admin/spitale/{cod}/import-excel/model`, `.../verificare?luna=` și `.../import-excel?luna=` (fișierul trimis ca
atare, tipul .xlsx). Testele: `ApiImportExcelTeste` și `ImportExcelInterfataTeste` (fișierul completat în
`ExcelImportTest`, persoane inventate).

**Prima lună de verificare** (ecranul „Comparare cu plata de dinainte”, al spitalului, în meniu cât timp spitalul n-a
închis nicio lună în programul nou): spitalul calculează în program o lună pe care a plătit-o deja cu programul de
dinainte și vede, angajat cu angajat, dacă venitul brut, CAS, CASS, impozitul, reținerile și suma de plată ies la fel.

- **Sumele de dinainte** (tabelul `sume_platite_anterior`, pe contract și lună) vin:
  - din programul vechi, la import: rezultatele lunii curente din fișă (VENITBRUT, SUMA5, SUMA7, IMPOZIT, RETINERI, DEPLATA,
    plus R_SINDIC și DEDPERS pentru explicații), doar la angajații activi (la ceilalți fișa are valori vechi);
  - dintr-un fișier Excel după model (descărcat din ecran, cu mărcile și numele angajaților lunii), încărcat de
    administratorul spitalului sau de salarizare, pentru luna de lucru. O sumă goală nu se compară; un rând fără sume nu se
    citește. Cu greșeli (marcă necunoscută sau de două ori, sumă negativă, text) nu se salvează nimic. Fișierul înlocuiește
    sumele de până atunci ale lunii (și pe cele din programul vechi).
- **Raportul** (pe ecran și în Excel) compară cu ultimul calcul al lunii: totalurile sumelor comparate, câți angajați ies
  la fel, câți au doar diferențe explicate, câți au diferențe de verificat (arătate primele), apoi cine are sume doar
  înainte sau doar acum.
- **Explicațiile** (`Salarii.Calcul/DiferenteProgramVechi.cs`, aceleași reguli ca la testele golden) se dau doar la sumele
  din programul vechi: greșelile lui cunoscute, corectate după lege (CAS-ul pe concediile medicale rotunjit pe certificat,
  sindicatul și reținerile deductibile scăzute din impozit și în afara funcției de bază, sindicatul din salariul de acum 3
  luni, grila greșită a deducerii personale, gărzile dublate la o schimbare de salariu). O explicație acoperă o diferență
  doar dacă poate da cel puțin cât diferența. La sumele din alt program nu se dă nicio explicație.
- Încărcarea sumelor nu cere un calcul nou la închiderea lunii (un singur rând de jurnal, scos din verificare).
- Pe copia pseudonimizată (septembrie 2026) aproape toți angajații ies la fel, iar restul au doar diferențe explicate
  (verificat de `ApiImportTeste`).
- Spitalul `dezvoltare`, importat înainte de acest pas, nu are sumele din programul vechi: ele apar după un reimport.

Codul: `Salarii.Servicii/PrimaLuna/ServiciuComparare.cs`, API `/api/spital/luna/comparare` (și `.../excel`, `.../model`,
`.../sume`), ecranul `web/src/pagini/Comparare.tsx` (`lib/comparare.ts`). Testele: `ApiImportTeste` (copia, fără diferențe
neexplicate), `ApiImportExcelTeste` și `ImportExcelInterfataTeste` (sumele din Excel).

Consola (`src/Salarii.Administrare`) rămâne pentru instalare (primul super-admin, migrările) și pentru dezvoltare
(`import --spital <cod>` dintr-un dosar, cu `--reface`).

## Urmează

5. Parametrii legali trimiși central tuturor spitalelor (decizia din 2026-12-06, varianta C).
6. Încetarea contractului: exportul complet al datelor spitalului (GDPR) și dezactivarea din ecran.
