# Vărsământul pentru persoanele cu handicap neîncadrate și declarația D100

Spitalele cu cel puțin 50 de angajați trebuie să aibă 4% din numărul de angajați persoane cu handicap (Legea 448/2006,
art. 78 alin. 2). Pentru fiecare loc neocupat plătesc lunar salariul minim brut (alin. 3 lit. a), la bugetul de stat, prin
declarația D100, obligația 810. Varianta cu achiziții de la unități protejate (alin. 3 lit. b) nu e în program (decizie
13 decembrie 2026: mai târziu, dacă o cere un spital).

## Cum se socotește (`Salarii.Calcul/FondHandicap.cs`)

Metodologia e Ordinul ANPDPD 1001/2022, art. 2–5:

- **Numărul mediu de angajați** = suma, pe toate zilele calendaristice ale lunii, a angajaților din ziua respectivă,
  împărțită la numărul de zile ale lunii; cu două zecimale.
- Cei cu **fracțiune de normă** se numără proporțional (4 ore din 8 = 0,5). Contractele doar pentru gărzi: orele de gardă
  ale lunii față de programul lunii la normă întreagă (zilele lucrătoare × orele normei), cel mult 1; fără gărzi în lună nu
  se numără (`ConversieMotor.NormaGarzi`).
- **Nu se numără** zilele de concediu fără plată și de contract suspendat (tipurile de concediu cu categoria „fără plată”,
  inclusiv concediul pentru creșterea copilului).
- În **zilele libere** (sâmbete, duminici, sărbători, după calendarul spitalului) se ia numărul din ultima zi lucrătoare
  dinainte, fără cei al căror contract a încetat chiar în acea zi liberă. O lună care începe într-o zi liberă se uită la
  ultima zi lucrătoare din luna dinainte.
- **Angajații cu handicap** se numără la fel (pe zile și normă) și se scad din locurile obligatorii; se numără cei cu un grad
  la care e bifat „inclus în fondul de handicap”, inclusiv invaliditatea de gradul III (art. 77 alin. 2; gradul a fost adăugat
  în șablon și, prin migrare, la spitalele care nu-l aveau).
- Locurile obligatorii = 4% × numărul mediu, cu două zecimale (nu se rotunjesc la loc întreg). Locurile neocupate × salariul
  minim brut = suma lunii, rotunjită la leu.
- Sub 50 de angajați (numărul mediu) nu se datorează nimic.

Procentul (4%), pragul (50 de angajați) și partea din salariul minim (100%) sunt parametri legali cu perioadă (Setări,
Parametri legali, grupa „Persoanele cu handicap neîncadrate”), valabili din septembrie 2017. Salariul minim e cel al lunii.

## Unde apare

- **Nota contabilă**: rândul „Angajator – vărsământ pentru persoanele cu handicap neîncadrate” (635.01.00 = 446.01.00, ca în
  programul vechi), cu suma „Vărsământul pentru persoanele cu handicap neîncadrate (D100)”. Suma se împarte pe contracte după
  cât a contat fiecare în numărul mediu (`SumeLuna.Citeste`), deci apare și pe surse de finanțare și locuri de muncă.
- **Recapitulația**: rândul „Vărsământ pentru persoanele cu handicap neîncadrate”, în contribuțiile spitalului.
- **Lista lunară** „Vărsământul pentru persoanele cu handicap” (`ListeLunare.ListaFondHandicap`): zilele și zilele × normă ale
  fiecărui angajat, partea lui din vărsământ și socoteala lunii pas cu pas, ca să se poată verifica pe hârtie.
- **Declarația D100** (meniul „Declarația D100”, `pagini/D100.tsx`, `ServiciuD100`, API `/api/spital/declaratii/d100` și
  `.../fisier` cu politica `SpitalDeclaratii`).

Suma se socotește din datele lunii (contracte, încadrări, concedii, gărzi, calendar), nu din rezultatele calculului: aceeași
în toate cele patru locuri. La închiderea lunii socoteala se păstrează pe lună (`LunaCalcul.FondHandicapLaInchidere`), iar
D100, nota, recapitulația și lista unei luni închise o folosesc pe aceasta (auditul, D7): o modificare de după închidere
(un nomenclator, o fișă) nu mai schimbă suma declarată. D100 rectificativă (formularul 710) nu e încă în program.

## Fișierul D100 (`Salarii.Calcul/D100/FisierD100.cs`)

- Schema oficială: `docs/anaf/d100_24022022.xsd` (spațiul de nume `mfp:anaf:dgti:d100:declaratie:v2`), inclusă în program.
  Structura (PDF-ul ANAF, actualizat în 09/2026) e în `Documente ANAF/`, în afara proiectului.
- Obligația 810: contul bugetar `5503XXXXXX`, scadența pe 25 a lunii următoare, modelul de completare 1# (suma de plată =
  suma datorată, deduceri și rest 0). `totalPlata_A` = suma datorată + deduceri + suma de plată + rest (deci de două ori suma).
- Numărul de evidență a plății (23 de cifre): `10`, codul obligației, `01`, luna de raportare (LLAA), scadența (ZZLLAA),
  `0`, `0`, `00` și suma de control = ultimele două cifre ale sumei primelor 21 de cifre. Exemplul din structura ANAF
  (`10602010611250711000035`) nu respectă regula scrisă (suma e 34); programul nou și cel vechi urmează regula, iar
  DUKIntegrator (validatorul D100 din 14.09.2026) primește fișierul fără erori (`FisierD100Teste`, decembrie 2026).
- Datele spitalului: CUI-ul fără „RO”, denumirea, adresa (setarea „Adresa sediului” sau adresa din catalog), telefonul și
  faxul, declarantul (cu valoarea de acum a setărilor, ca la D112). E-mailul nu se scrie (schema îl numește `mai`; programul
  vechi scria `mail`, pe care schema nu-l are).
- Fișierul se descarcă doar fără probleme și când e ceva de plată.

## Comparația cu programul vechi (septembrie 2026, copia pseudonimizată)

Testul `FondHandicapGoldenTeste` compară zilele și norma fiecărui contract cu tabelul `ZileCalendaristiceLucrate` al
programului vechi și pune în raport suma veche și cea nouă (raportul nu se salvează în git). Diferențele, toate explicate:

- Programul vechi **nu număra ziua angajării și ultima zi de contract** dintr-o lună; legea le numără (angajatul e în
  evidență în acele zile).
- Contractele **doar pentru gărzi** erau mereu pe jumătate de normă, toată luna, chiar fără nicio gardă; acum, după orele de
  gardă efective. Numărul mediu scade, deci și suma.
- Orice alt contract care nu era „de 8 ore” era pe jumătate; acum, orele zilei față de cele ale normei întregi.
- Locurile obligatorii erau rotunjite la număr întreg (`Round(...)`); legea cere două zecimale.
- Angajații cu handicap erau numărați câte o persoană întreagă (CNP-uri distincte); acum pe zile și normă, ca ceilalți.
- Programul vechi nu avea pragul de 50 de angajați.
- O suspendare care se termina vineri sau sâmbătă era prelungită până duminică; acum se ia ziua lucrătoare dinainte,
  după regula din ordin (dă același rezultat în weekend, dar ține cont și de sărbători).

## Întrebări deschise (`docs/10-intrebari-pentru-specialist.md`, 44–47)

- Concediul medical: acum se numără (ca în programul vechi), deși Codul muncii (art. 50) îl socotește suspendare a
  contractului.
- Contractele doar pentru gărzi: după ore, ca acum, sau altfel?
- Angajații cu handicap: pe zile și normă (acum) sau câte unul întreg?
- Articolul bugetar al rândului din nota contabilă: în șablon e `59.40` (de confirmat).
