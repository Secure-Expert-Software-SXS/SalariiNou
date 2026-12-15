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

## Concediile, gărzile, primele, trecerea la o tranșă nouă de vechime (12 decembrie 2026)

- „Concediile de odihnă și celelalte concedii” (`rap_co.scx`): din calculul păstrat, zilele și indemnizația de odihnă (cu
  concediul compensat), concediile pentru evenimente împreună cu zilele libere pentru copii, zilele fără plată; perioadele
  vin din concediile introduse, tăiate la lună. Pagina e orizontală.
- „Gărzile” (`rap_garziangajati.scx`): numărul de gărzi, orele și suma plătită (cea din stat) pe angajat.
- „Primele și premiile” (`lista_prime.scx`): pe tipurile de primă introduse în lună, plus premiile („Alte sume”); prima
  veche de pe fișă (importată) apare la „Alte prime”, ca totalul să fie cel din stat.
- „Trecerea la o tranșă nouă de vechime” (`rap_sp_vechime.scx`): din datele lunii, nu din calcul; cine are în rândul lunii
  exact anii de început ai unei tranșe, fără luni (regula programului vechi). Arată gradația de dinainte și cea nouă (și
  procentul sporului, dacă tranșa are unul). Programul vechi o făcea și pentru lunile viitoare; aici, pentru lunile pornite.
- Teste: `SpitalGolTeste` (concediul, garda și prima lui C și A), `RecapitulatieGoldenTeste` (pe copie: totalurile din stat),
  `ApiInchidereTeste` (trecerea la 5 ani după închiderea lunii).

## Foaia colectivă de prezență (12 decembrie 2026)

- Ca „Pontaj” din programul vechi (`pontaj.scx`, `pontaj.frx`): formularul de pontaj al fiecărui loc de muncă, de completat
  la secție (o coloană pe zi, coloanele de totaluri: ore lucrate, de gardă, de noapte, CO, CM, CFS, nemotivate), semnat de
  șeful secției și de asistentul-șef și trimis la salarizare. Contractele de gărzi nu apar.
- Față de programul vechi: concediile și certificatele medicale deja introduse sunt trecute cu codul lor (CM pe toate
  zilele certificatului, celelalte doar în zilele lucrătoare), zilele din afara contractului cu „–”; zilele libere din
  calendarul spitalului sunt umbrite. Programul vechi avea și categoria de personal (`str_pers`), care nu e în modelul nou.
- Modelul e tot `ListaLunara` (coloanele zilelor sunt înguste și pot fi umbrite: `ColoanaLista.Umbrita`), deci ecranul și
  Excelul sunt cele comune; PDF-ul are scrierea lui (`Documente/FoaiePrezenta.cs`): o pagină pe loc de muncă, rânduri
  înalte, de scris de mână, legenda codurilor și semnăturile.
- Test: `SpitalGolTeste` (zilele libere din septembrie 2026, concediul lui C, certificatul lui D, PDF-ul de o pagină).

## Transparența veniturilor salariale (decembrie 2026)

- Legea-cadru nr. 153/2017 art. 33 alin. (1): pe 31 martie și 30 septembrie spitalul publică pe site și la sediu lista
  tuturor funcțiilor, cu salariul de bază; tipul, baza de calcul, cota, valoarea brută și temeiul legal ale sporurilor,
  compensațiilor, adaosurilor, primelor și premiilor; valoarea anuală a voucherelor de vacanță și a indemnizației de hrană;
  alte drepturi și limitările venitului (amendă 5.000–10.000 lei, verifică Inspecția Muncii). Nu există un model oficial.
- **Pe funcții, fără nume** (hotărât cu Andrei, 13 decembrie): programul vechi (`exp_transparentaveniturisalariale`) scotea
  câte un rând pe angajat, cu numele, deci lista nu se putea publica așa. Acum: un rând pe funcție și grad (la conducere)
  sau gradație, cu numărul de posturi ocupate, salariile de bază la normă întreagă (de la–până la) și drepturile plătite în
  lună celor cu funcția: sporurile din nomenclator (procentul din salariul de bază și valoarea lui la normă întreagă, sau
  suma fixă plătită), gărzile (procentul tipului de gardă și baza lui, suma), munca în zilele de repaus, de noapte, orele
  suplimentare, sumele din OUG 63/2023 și indemnizația de hrană (pe lună și pe an). La sfârșit, pentru toate funcțiile:
  voucherele de vacanță și limitările.
- Din calculul păstrat al lunii alese (lista `transparenta`, `ServiciuDocumente.Transparenta.cs`); pentru 31 martie se
  alege de obicei februarie sau martie, pentru 30 septembrie august sau septembrie.
- **Temeiul legal:** fiecare spor are câmpul „Temeiul legal” (Nomenclatoare, Sporuri; `Spor.TemeiLegal`); celelalte
  drepturi, voucherele și limitările sunt setări cu valoarea de acum (Setări, „Transparența veniturilor salariale”,
  `SetariSpital.Transparenta`), cu valorile implicite din programul vechi (întrebarea 49 pentru specialist). Un temei
  necompletat apare în listă ca „temeiul legal nu e completat”, cu locul unde se completează.
- Textele pe mai multe rânduri trec la rând nou în PDF (`Pdf.Text`), în Excel (celula cu text pe mai multe rânduri) și pe
  ecran.
- Test: `SpitalGolTeste` (funcția celor patru, sporul lui C la normă întreagă, garda, indemnizația de hrană, fără nume).

## Urmează

Rapoartele pe care spitalul le folosește și care lipsesc încă (specialistul, 15 decembrie, întrebarea 42), în ordinea
propusă: raportul pe articole bugetare, lista indemnizațiilor după OG 42/2023, centralizatorul salariilor,
centralizatoarele pe mai multe luni (au nevoie de istoric), lista de personal pe grupe de vârstă, statistica INS S1 și S2,
raportarea L153 (anual), fișele de evaluare (anual). Nu se folosesc: transparența (făcută totuși, e obligatorie prin
lege), M500, planificarea concediilor, statul de avansuri; statul de funcții e nesigur. Listele de rețineri pentru
creditori (întrebarea 41) se trimit pe hârtie: centralizatorul reținerilor ajunge.
