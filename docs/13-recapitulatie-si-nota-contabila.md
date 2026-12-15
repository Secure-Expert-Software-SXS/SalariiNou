# Recapitulația salariilor și nota contabilă

Ultima actualizare: 7 decembrie 2026.

## Sumele lunii pe contracte (`Salarii.Servicii/Contabilitate/SumeLuna.cs`)

Recapitulația și nota contabilă pornesc de la aceleași date: rezultatele păstrate la ultimul calcul al lunii (aceleași ca
statul de plată și fluturașii), câte unul pe contract, cu locul de muncă, sursa de finanțare și sindicatul.

- Se folosesc doar lunile calculate în acest program (cele aduse din programul vechi nu au toate datele), ca la D112.
- Sumele nu se recalculează: o lună închisă arată ce s-a plătit atunci, chiar dacă regulile de calcul s-au schimbat după.
- O lună închisă rămâne cum era la închidere (auditul, C2, D7, D12): datele contractului fără istoric (sursa de finanțare,
  sindicatul, ...) sunt cele din `ValoriLunaContract.DateLaInchidere`, iar vărsământul pentru handicap și rândurile notei
  sunt cele păstrate pe luna închisă (`LunaCalcul.FondHandicapLaInchidere`, `RanduriNotaLaInchidere`). Un rând al notei
  schimbat după închidere contează din luna de lucru; ecranul notei spune când folosește rândurile de la închidere. Lunile
  închise înainte de 15 decembrie 2026 nu au rândurile păstrate și folosesc rândurile de acum. Denumirile (locuri de muncă,
  sporuri, rețineri) sunt cele de acum.
- **Contribuțiile spitalului** (cele care nu se rețin din salariu) se socotesc din aceleași rezultate cu regulile D112:
  CAM (obligația 480), CAS pentru condiții deosebite și speciale (481, 482), CAS și CASS plătite de spital până la baza
  minimă (458, 459). Totalul fiecăreia se împarte pe contracte după baza fiecăruia (baza CAM, baza CAS în condițiile
  respective, diferența de bază suportată de spital), în lei întregi; leii rămași din rotunjire merg la cele mai mari
  zecimale (`SumeLuna.Imparte`). Așa, orice adunare pe locuri de muncă sau pe surse de finanțare dă exact totalul din D112.
  Programul vechi rotunjea pe fiecare secție și punea diferența pe secția cea mai mare; rezultatul e practic același.
- Motorul păstrează acum valoarea fiecărui spor (`RezultatCalcul.SporuriCalculate`, ca `spang.Val_lc`). Lunile calculate
  înainte de această schimbare arată sporurile doar ca total.

## Recapitulația (`Documente/Recapitulatie.cs`, ecranul „Recapitulație”)

Pentru o lună calculată, tot spitalul, un loc de muncă sau o sursă de finanțare (API `/api/spital/luna/recapitulatie`,
`.../pdf`, `.../excel`, cu `?luna=&loc=&sursa=`; fără CNP-uri, deci pentru oricine din spital). Trei capitole, fiecare
cu rândurile principale care se adună exact la totalul lui (rândurile „din care” sunt doar defalcări; rândurile cu 0 lei
nu apar):

1. **Venituri**: salariile de bază (cu indemnizațiile de conducere și salariile de merit), sporul de vechime, sporurile
   (pe numele lor din nomenclator), orele suplimentare, de noapte și plătite dublu, gărzile, concediile de odihnă, zilele
   libere plătite, primele, premiile, diferențele, sumele din OUG 63/2023, indemnizația de hrană, alte venituri (restul,
   ex. penalizări) → total salarii brute; apoi concediile medicale pe plătitori (spital, FNUASS, FAAMBP) → total venit brut.
2. **Contribuții, impozit și rețineri**: CAS, CASS (cu procentele lunii), impozitul pe salarii, pe tichete și pe
   indemnizația de hrană, sindicatele, fiecare tip de reținere pe numele lui, alte rețineri → total; sumele adăugate la
   plată → total de plată, din care pe card și în numerar. Venitul net, deducerile și baza impozitului apar informativ.
3. **Contribuțiile spitalului**, ca mai sus.

Testele: „spital gol” (sumele socotite de mână, inclusiv CAM-ul împărțit), `RecapitulatieGoldenTeste` (pe copia de date:
capitolele se adună, contribuțiile împărțite dau totalurile D112).

### Diferențe față de programul vechi

- Fără rândurile contribuțiilor desființate din 2018 (șomajul salariaților, CAS și CASS ale unității, fondul de garantare,
  FNUASS).
- Sporurile apar pe numele lor din nomenclator, nu pe 3 tipuri alese în setările 54–56; ce nu se vede pe sporuri e pe
  rândul „alte sporuri și rotunjiri”.
- Sindicatele apar pe numele lor (programul vechi avea rânduri fixe pentru SANITAS și TESA, setările 75–76).
- Vărsământul pentru persoanele cu handicap neîncadrate (Legea 448/2006 art. 78) e socotit după lege, nu ca în programul
  vechi (diferențele: `docs/20-fond-handicap-d100.md`).

## Nota contabilă (`Contabilitate/NotaContabila.cs`, `SumeNota.cs`, ecranul „Notă contabilă”)

Decizie (7 decembrie 2026): rândurile notei (explicație, cont debitor, cont creditor, articol bugetar, ce sume adună) vin
dintr-un șablon cu conturile uzuale și se pot modifica din ecran de contabil, alegând sumele dintr-o listă, fără formule.
Setările vechi se importă; nota se face pentru tot spitalul și pe fiecare loc de muncă.

- **Sumele** (`SumeNota`): fiecare leu al lunii e într-o singură sumă. Veniturile (salariile tarifare, conducerea, meritul,
  vechimea, fiecare spor pe numele lui, orele, gărzile, concediile, primele, OUG 63, hrana, concediile medicale pe
  plătitori, restul) adunate dau venitul brut; reținerile (CAS, CASS, impozitele, sindicatul, fiecare tip de reținere,
  restul) și sumele adăugate la plată duc până la totalul de plată; apoi contribuțiile spitalului și tichetele. Codurile
  „toate sporurile / toate reținerile” iau ce nu e ales explicit în alt rând.
- **Verificarea**: o sumă a lunii care nu e în niciun rând sau e în mai multe apare ca problemă la nota lunii (pe ecran și
  ca avertisment în PDF). La salvarea unui rând, o sumă aflată deja în alt rând activ e refuzată.
- **Rândurile** (`RandNotaContabila`, tabelul `note_contabile_randuri`; `ServiciuNotaContabila`; API
  `/api/spital/nota-contabila/randuri`, `.../randuri/{id}/muta?sus=`, `.../sablon`): le modifică administratorul,
  salarizarea și contabilitatea (politica `SpitalContabilitate`); nu se șterg, se scot din notă. Un spital nou le primește
  din șablonul național (`sablon-national.json`, „NotaContabila”); un spital făcut înainte de notă pornește din șablon din
  ecran.
- **Nota lunii**: API `/api/spital/luna/nota-contabila`, `.../pdf`, `.../excel` (`?luna=&loc=&sursa=`), din aceleași sume
  păstrate ca recapitulația. PDF-ul și Excelul au nota spitalului și a fiecărui loc de muncă.
- **Șablonul**: conturile programului vechi, din planul de conturi al instituțiilor publice (OMFP 1917/2005; CAM
  645.07 / 431.06 după OMFP 1176/2018), cu CAS-ul salariaților la 431.02 și CASS-ul la 431.04. Articolele: ca în programul
  vechi (gărzile și concediile de odihnă la 10.01.01, orele de noapte la 10.01.06, concediile medicale ale spitalului la
  10.01.30), cu excepția primelor și premiilor, puse la 10.01.08 („fond de premii”; programul vechi avea 10.01.01) și a
  sporurilor, toate la 10.01.05 (contabilul le poate despărți pe rânduri). Contabilul spitalului le verifică.
- Verificare automată: în șablon și în nota importată, pe copia de date, fiecare sumă e într-un singur rând, iar ce rămâne
  în conturile 421 și 423 (credit − debit) e exact totalul de plată (`RecapitulatieGoldenTeste`, „spital gol”).

### Importul din programul vechi (`ImportEntitati.NotaContabila.cs`)

`notecontabile_definire.dbf` (formula e un câmp memo, din fișierul .fpt) → rândurile noi, cu explicația, conturile și
articolul spitalului. Sumele vechi (`UniqueId` din `notecontabile_struct.dbf`) se traduc în codurile noi; sporurile cu rând
propriu (Sp8a, Sp8b, titlul științific, handicap, Covid 75%, indemnizația clinică) prin setările 54, 55, 56, 134, 136,
137, 142, care dau **tipul** sporurilor (coloana TIP din sporuri.dbf); reținerile (OAMR, CMR, FSMAPR, CAR, popriri,
pensii, chirii, rate, CEC...) prin setările vechi cu codul reținerii, ca în `generare_state_plata`. Raportul importului
spune ce s-a schimbat:

- CAS-ul și CASS-ul salariaților erau inversate între conturi (rândul 431.02 aduna CASS-ul, rândul 431.04 CAS-ul): fiecare e
  pus pe contul lui.
- Rândurile pentru contribuții desființate din 2018 (șomaj, CAS și CASS ale unității, fondul de garantare, FNUASS, fondul
  de accidente), suma compensatorie din 2018 și CAS-ul separat pe norma de hrană (acum e în CAS) se lasă deoparte. Rândul
  fondului de handicap se aduce, cu suma socotită după lege (`docs/20-fond-handicap-d100.md`).

### De făcut mai târziu

