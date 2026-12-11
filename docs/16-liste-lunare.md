# Listele lunare

Rapoartele din meniurile „Tipărire” și „Lista personal” ale programului vechi, făcute în programul nou ca **liste lunare**
(meniul „Liste lunare”, `/liste?lista=…`). Toate au același model (`Salarii.Servicii/Documente/ListeLunare.cs`: coloane,
grupe, totaluri), din care se fac ecranul (`web/src/pagini/Liste.tsx`, `lib/liste.ts`), PDF-ul și Excelul. Nu conțin CNP-uri.

API: `GET /api/spital/liste` (listele care există), `GET /api/spital/luna/liste/{cod}` și `.../pdf`, `.../excel`, cu
`?luna=2026-09-01&loc=…&sursa=…&centralizat=true`. O listă nouă = o funcție în `ListeLunare` care construiește modelul, un
rând în `ListeLunare.Tipuri` și un caz în `ServiciuDocumente.Liste.cs`.

## Centralizatorul reținerilor și al sporurilor (11 decembrie 2026)

- Din sumele păstrate la ultimul calcul al lunii (ca statul de plată și recapitulația), nu din valorile introduse în fișă
  cum făcea programul vechi (`centralizatorretineri.scx`, `centralizatorsporuri.scx`): așa totalurile sunt exact cele din
  stat, iar o reținere care nu s-a putut opri (salariu net prea mic) nu apare.
- Două forme, ca în programul vechi: cu angajații fiecărui fel (grupă pe fel, cu total) sau doar totalurile pe feluri (cu
  numărul de angajați).
- Reținerile: cele din nomenclator (avansurile intră aici, sunt rețineri), cotizația de sindicat pe fiecare sindicat,
  impozitul pe tichete și pe indemnizația de hrană (ca pe fluturaș). Totalul = totalul reținerilor din stat.
- Sporurile: indemnizația de conducere și salariul de merit (partea din salariul de bază, ca în recapitulație), sporul de
  vechime, fiecare spor din nomenclator; ce nu se vede pe sporuri (sporul suplimentar, rotunjirile pe perioade) la „Alte
  sporuri și rotunjiri”. Programul vechi mai avea „Spor ture” și „Spor CFP” separat; aici sunt sporuri din nomenclator.
- Teste: `SpitalGolTeste` (sumele calculate de mână), `RecapitulatieGoldenTeste` (pe copie: totalurile sunt cele din stat
  și recapitulație, forma centralizată are aceleași totaluri ca cea detaliată), `SpitalGolInterfataTeste` (ecranul).

## Concediile medicale (11 decembrie 2026)

- Ca desfășurătorul din programul vechi (`rap_cm.scx`): certificatele plătite în lună, din calculul păstrat, pe locuri de
  muncă; pentru fiecare, seria și numărul, codul de indemnizație, perioada din lună, zilele și leii suportați de spital și
  cei din FNUASS (cu FAAMBP, la accidentele de muncă), totalul. Centralizat: pe coduri de indemnizație, cu numărul de
  certificate. Pagina PDF e orizontală.
- Programul vechi împărțea sumele și pe coloane după felul concediului (boală, carantină, sarcină, îngrijire copil, risc
  maternal, accident), configurate în `Rap_CM`; aici felul se vede în forma centralizată, pe coduri.
- Test pe copie: totalurile sunt indemnizațiile din statul de plată.

## Listele de personal (11 decembrie 2026)

- Din datele angajaților, nu din calcul: se pot face pentru orice lună (fără alegere, luna de lucru), chiar necalculată.
  Încadrarea (funcția, locul de muncă) e cea de la sfârșitul lunii sau din ultima zi de contract.
- „Angajații pe locuri de muncă” (`rap_angajati_sectii`): cei activi în cel puțin o zi a lunii, cu funcția și data angajării;
  centralizat, numărul pe locuri de muncă.
- „Angajați și plecați” (`rap_personalangajatplecatperioada`): cei angajați și cei cu ultima zi de contract în lună. Programul
  vechi lua o perioadă oarecare și arăta CNP-ul; aici e luna, fără CNP (listele nu au CNP-uri).
- „Persoanele cu handicap” (`rap_handicap_lista`): angajații activi cu grad de handicap, pe grade; centralizat, numărul pe
  fiecare grad.
- Test: `ApiLunaTeste.Listele_de_personal_arata_angajatii_plecatii_si_persoanele_cu_handicap_din_luna`.

## Urmează

Celelalte rapoarte din programul vechi, după răspunsul specialistului la întrebarea 42 (care se mai folosesc) și 41
(listele de rețineri pentru creditori): centralizatoarele pe mai multe luni (au nevoie de istoric), listele de prime,
statul de funcții, raportările statistice.
