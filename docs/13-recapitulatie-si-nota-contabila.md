# Recapitulația salariilor și nota contabilă

Ultima actualizare: 7 decembrie 2026.

## Sumele lunii pe contracte (`Salarii.Servicii/Contabilitate/SumeLuna.cs`)

Recapitulația și nota contabilă pornesc de la aceleași date: rezultatele păstrate la ultimul calcul al lunii (aceleași ca
statul de plată și fluturașii), câte unul pe contract, cu locul de muncă, sursa de finanțare și sindicatul.

- Se folosesc doar lunile calculate în acest program (cele aduse din programul vechi nu au toate datele), ca la D112.
- Sumele nu se recalculează: o lună închisă arată ce s-a plătit atunci, chiar dacă regulile de calcul s-au schimbat după.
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
- Contribuția la **fondul de handicap** (Legea 448/2006 art. 78) nu e încă în program; vezi întrebările deschise.

## Nota contabilă

Decizie (7 decembrie 2026): rândurile notei (explicație, cont debitor, cont creditor, articol bugetar, ce sume adună) vin
dintr-un șablon cu conturile uzuale și se pot modifica din ecran de contabil, alegând sumele dintr-o listă, fără formule.
Setările vechi se pot importa; nota se face pentru tot spitalul și pe fiecare loc de muncă.

Ce am găsit în setările vechi ale spitalului din copie (`notecontabile_definire.dbf`):

- CAS-ul și CASS-ul salariaților sunt inversate între conturi: rândul „asigurări sociale” (431.02) adună CASS-ul, iar
  rândul „asigurări sociale de sănătate” (431.04) adună CAS-ul.
- Rânduri pentru contribuții desființate din 2018 (șomaj, CAS și CASS ale unității, fondul de garantare), care ies cu 0.
