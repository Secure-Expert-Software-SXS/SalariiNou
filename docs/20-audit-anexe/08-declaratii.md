# Audit 08 – Declarații și exporturi (D112, D100, plata pe card, stat, fluturași, recapitulație, notă contabilă, liste)

Data: 14 decembrie 2026. Audit făcut **numai prin citirea codului** (nimic construit, nimic rulat, nicio bază atinsă).
Surse externe citite: structura și regulile ANAF pentru D112 valabile de la 07/2026
(`Documente ANAF/D112 de la 07-2026/structura_D112_0726_070926.pdf`, extrasă ca text) și schemele XSD din `docs/anaf/`.
Rezultatele testelor citate vin din jurnalul rulării făcute de coordonator (`audit/teste1.log`: 485 trecute, 1 sărit, 0 picate).

Legendă: **VERIFICAT** = se vede direct în cod (fișier:linie); **BĂNUIALĂ** = rezultă din citire, dar trebuie confirmat
prin rulare sau cu specialistul (spun cu ce). Gravitate: critică / importantă / minoră.

---

## 1. D112

### 1.1 Ce secțiuni se produc și ce nu se produce niciodată

Schema XSD (`docs/anaf/d112_0726_140826.xsd`) cere, în ordine: `angajator` (A 1–41, B, C1–C5, D, E1–E4, F1, F2) și
`asigurat` (det1, apoi A **sau** B1–B4 [+C, +D] **sau** C [+D], apoi E1, E2, E3 1–20, E4).

| Secțiune | Se produce? | Unde | Observații |
| --- | --- | --- | --- |
| Antet (`luna_r`, `an_r`, `d_rec`, `tip_rec`, declarant) | da | `FisierD112.cs:89-106` | `tip_rec` doar 3 și 9 (vezi D112-7) |
| angajator A (obligații) | da, 8 coduri: 602, 412, 481, 482, 432, 480, 458, 459 | `CalculD112.Angajator.cs:67-92` | deductibil și scutit mereu 0 |
| angajator B (indicatori) | da | `CalculD112.Angajator.cs:99-110` | câmpurile Legii 111/2022 (`nrSal*_111`) niciodată |
| angajator C1, C2, C3 (rândul 1), C4, F1 | da | același fișier | C3 rândurile 2–4 mereu 0 |
| angajator C5, D, E1–E3, E4 | **niciodată** | `AngajatorD112.cs:8-9` | corect pentru un spital (C5 desființat; D/E1–E3 doar pentru asigurați de tip C) |
| angajator F2 (sedii secundare) | **niciodată** | – | problemă dacă spitalul are puncte de lucru cu CIF propriu (vezi D112-12) |
| asigurat A | da | `CalculD112.cs:142-185` | doar tip 1 sau 51 |
| asigurat B1, B2, B3, B4 | da | `CalculD112.cs:204-328` | B3_5, B3_7D, B3_7S, B3_7C, B4_2, B1_8/9/16/17 mereu 0 |
| asigurat C (alte tipuri de asigurați: șomeri, drepturi de autor, CM plătit din FNUASS pentru alte entități etc.) | **niciodată** | – | acceptabil la spital, dar înseamnă că **orice venit care nu e salariu** (convenții civile, drepturi de autor ale medicilor, membri în consiliul de administrație plătiți cu indemnizație) nu poate fi declarat din program |
| asigurat D (certificate medicale) | da, max. 10 | `CalculD112.cs:335-391` | D_20a, D_21a mereu 0 (vezi D112-4) |
| asigurat E1, E2, E3 | da | `CalculD112.cs:400-506` | E3 mereu `E3_4 = "P"`; un rând pe (tip asigurat, funcție de bază/nu) |
| asigurat E4 (redirecționarea a 3,5% din impozit) | **niciodată** | – | opțional prin angajator; de spus spitalului că nu se poate |
| `det1` (detașări), `cisAsig`, `plata_*`, `bifa_*` | niciodată | – | corect la spital |
| co-asigurați | nu mai există în schema v7 | – | – |

### 1.2 Cum se calculează câmpurile asiguratului (rezumat verificat)

- **Un asigurat pe CNP** (`CalculD112.cs:11-17`), din contractele cu `Rezultat.Activ`; contractul principal primul
  (`TipLocMunca` începe cu „P”).
- **Secțiunea A** doar pentru: un singur contract, fără concediu medical, condiții normale, cu activitate. Altfel B
  (motivele: mai multe contracte, concediu medical, condiții deosebite/speciale, suspendat toată luna) – `CalculD112.cs:31-52`.
- **Tip asigurat**: 1, sau 51 când calculul a dat suma netaxabilă (`DeducereSalariuMinim > 0`). Nimic altceva
  (rezidenți, bursieri, contracte doar de gărzi: toți tip 1).
- **Pensionar** (A_2/B1_2) = bifa persoanei, aplicată tuturor contractelor ei; **asigSO** = 2 la pensionari și la cei
  suspendați toată luna.
- **Tip contract** A_3/B1_3: „N” dacă încadrarea are `Salariu8Ore`, altfel „P” + orele pe zi; A_4 = norma întreagă a
  regimului de lucru.
- **Zile lucrate** = zile plătite din salariu (lucrate + CO + evenimente + zile libere copii) + gărzi transformate în
  zile, plafonat la zilele lucrătoare; **ore suspendate** = ore posibile în perioada contractului − ore lucrate
  (`CalculD112.cs:112-127`). Prima zi de CM neplătită nu apare nicăieri (nici lucrată, nici CM) – confirmat cu DUKIntegrator
  după documentație.
- **Baze CAS/CASS** = cele din calculul salariului; în B: B2_5/6/7 pe condiții de muncă, B3_7 = B3_12 + B3_13
  (indemnizațiile), B4_7 = suma lor, B4_8 = suma CAS-ului contractelor.
- **Cumul de funcții**: mai multe B1 (max. 5), zilele persoanei o singură dată (maximul pe categorie de condiții),
  sumele adunate; contribuțiile vin din calculul pe CNP al motorului.
- **Timp parțial sub salariul minim**: A_13P/A_11P = baza + diferența suportată de spital (`BazaCasUnitate`,
  `BazaCassUnitate` din motor), A_14P = ROUND(A_13P × 25%), A_14D = A_14P − A_14; `asigExc = 2` la timp parțial cu
  diferență sau suspendat; obligațiile 458/459 = suma A_14D + B4_8D / A_12D + B4_6D.
- **Concedii medicale (D)**: un rând pe certificat (serie+număr), codurile 02/03/04 nu intră în D (merg în B3_8–B3_11 și
  C3). Zilele și sumele din calcul, restul de pe certificat.
- **E3**: E3_8 = venit brut + tichete; E3_9 = șomaj + CAS + CASS; E3_14 = baza impozitului + norma de hrană + tichete;
  E3_15 = impozit salariu + tichete + hrană; scutiții (handicap) în E3_23/E3_24.
- **Angajatorul**: totalurile sunt **adunate din aceleași cifre ale asiguraților** (412 = ΣA_14 + ΣB4_8; 432 la fel;
  602 = ΣE3_15); CAM și CAS-ul pentru condiții deosebite/speciale se calculează **o dată pe totalul spitalului**
  (ROUND(Σbaze × procent)). Deci 412/432/602 nu pot diferi de suma asiguraților; CAM-ul din D112 poate diferi cu câțiva
  lei de suma CAM-urilor calculate pe fiecare contract (vezi secțiunea 4, DOC-3).

### 1.3 Constatări

#### D112-1 (CRITICĂ) – D112 a unei luni închise se reface din datele „de acum”, iar multe date ale persoanei nu au istoric

- **Unde:** `src/Salarii.Servicii/ServiciuD112.cs:195-198` (`calcul.Ruleaza(l)`), `:237-245` (`CalculVechi`),
  `:141-146` (fișierul nu se dă dacă există vreo problemă); `src/Salarii.Servicii/ServiciuCalcul.cs:267-278`
  (`MarciSchimbate` compară doar 5 sume: venit brut, CAS, CASS, impozit, de plată); `src/Salarii.Date/ConversieMotor.cs:351-361`
  (intrările motorului iau **valoarea curentă**, fără dată: `persoana.PersoaneIntretinere`, `persoana.Pensionar`,
  `GradHandicapId` → scutiri, `c.FaraImpozit`, `c.VenitBrutDepasesteMinim`, `c.TipLocMunca`, `c.FaraBonuri`, sindicatul,
  bursa; `:233` casa de sănătate; nomenclatoarele – procentul unei rețineri, bifele funcției).
- **Ce se întâmplă:** D112 se depune până pe 25 ale lunii următoare, deci **după** închiderea lunii, când se lucrează deja
  luna nouă. Programul nu folosește rezultatele păstrate la închidere, ci recalculează luna din baza de acum.
  Exemplu 1: septembrie e închis pe 5 octombrie; pe 10 octombrie contabila adaugă unei angajate un copil în întreținere
  (sau scoate unul, sau bifează „pensionar”, sau schimbă gradul de handicap, locul de muncă principal/secundar, sindicatul).
  Când deschide D112 pe septembrie, recalcularea dă alt impozit decât cel păstrat → apare „Luna e închisă, dar calculul de
  acum nu mai dă aceleași sume ca la închidere. Anunțați administratorul programului.” și **fișierul nu se mai poate
  descărca deloc** (nici inițiala, nici vreo rectificativă, oricând mai târziu).
  Exemplu 2 (mai rău, tăcut): schimbarea nu atinge cele 5 sume comparate – de ex. angajatul devine pensionar din octombrie
  (șomajul e oricum 0), i se schimbă casa de sănătate, sau se corectează zile/ore. D112 pe septembrie (inițială sau
  rectificativă) iese cu A_2 = 1, asigSO = 2, baza de șomaj 0, fără niciun avertisment – alta decât realitatea lunii.
- **De ce e o problemă:** contrazice regula 4 din CLAUDE.md („recalcularea unei luni vechi trebuie să dea același
  rezultat”) și face ca declarația fiscală să depindă de ce se tastează după închidere. Aceeași fragilitate apare la
  orice versiune nouă a programului care schimbă un calcul: toate lunile închise devin „nu mai dă aceleași sume”.
- **Cum s-ar repara:** la închiderea lunii (sau la fiecare calcul) să se păstreze **asigurații D112 calculați** (sau
  intrările motorului) ca fotografie a lunii; D112 a unei luni închise se scrie din fotografie, iar pentru rectificativă se
  suprapun doar corecțiile explicite (CNP, nume, datele certificatelor). Alternativ: istoric cu dată pentru persoanele în
  întreținere, pensionar, handicap, casa de sănătate, tipul locului de muncă.
- **VERIFICAT prin citire**; de rulat pentru confirmare: în testul „spital gol”, după închiderea lunii, adăugați o
  persoană în întreținere unui angajat și cereți `GET /api/spital/declaratii/d112/fisier?luna=<luna închisă>`; apoi, separat,
  bifați „pensionar” la alt angajat și comparați fișierul cu cel de dinainte.

#### D112-2 (IMPORTANTĂ) – Timp parțial sub salariul minim **cu concediu medical**: CAS-ul suportat de spital (B4_8D, obligația 458) iese greșit, poate și negativ

- **Unde:** `src/Salarii.Calcul/D112/CalculD112.cs:299-324` (B4_8 = suma `Contributii.Cas`, care cuprinde și CAS-ul pe
  indemnizații; B4_7P = doar bazele din salariu + diferența; `B4_8D = b48P − b48`), `src/Salarii.Calcul/CalculSalariu.Contributii.cs:56-57`
  (salariul minim proporțional **fără** zilele de concediu medical) și `:97-105`.
- **Exemplu:** contract de 4 ore, 2.000 lei, septembrie 2026 (22 de zile, minim 4.325 − 200 = 4.125): 12 zile lucrate,
  10 zile CM cu indemnizație 600 lei. Motorul: baza din salariu 1.091, minimul proporțional 4.125 × 12/22 = 2.250,
  diferență 1.159; CAS salariu 273, CAS pe CM 150. D112: B4_7P = 2.250, B4_8P = 563, B4_8 = 423 → **B4_8D = 140**, deși
  motorul a socotit că spitalul suportă 563 − 273 = 290. După regula ANAF din 14.08.2026 („zile lucrate + zile CM”,
  structura, pag. 2 și B2_5P) baza minimă ar fi 4.125 × 22/22, deci B4_8D = 1.031 − 423 = 608. Trei cifre diferite pentru
  aceeași obligație; dacă CAS-ul pe CM depășește diferența, B4_8D iese **negativ** (schema îl respinge: `IntPoz15SType`).
- **De ce:** formula ANAF `B4_8D = B4_8P − B4_8` presupune că B4_7P cuprinde și zilele de CM; codul amestecă o bază
  minimă fără CM cu un CAS cu CM. Verificarea internă (`VerificareD112.cs:193`) folosește aceeași formulă, deci nu prinde.
  Nici testele: singurul test cu 458/459 (`CalculD112Teste.cs:517-529`) e fără concediu medical și verifică doar `A_14D > 0`;
  în copia de date nimeni nu are diferență (documentat în `docs/09-d112.md`), deci **458/459 n-au fost niciodată comparate
  cu date reale**.
- **Reparație:** hotărât cu specialistul dacă zilele de CM intră în baza minimă (ANAF spune da din 14.08.2026), apoi
  aceeași regulă în motor și în D112; test cu valori socotite de mână pentru timp parțial + CM; verificare „B4_8D ≥ 0”.
- **VERIFICAT prin citire** (formula); efectul la ANAF e **BĂNUIALĂ** – de rulat: un test ca `Fisierul_trece_de_DUKIntegrator`
  cu un contract de 4 ore sub minim care are și un certificat medical.

#### D112-3 (IMPORTANTĂ) – Certificatele cu codurile 16, 17, 51, 91, 92 blochează închiderea lunii

- **Unde:** `src/Salarii.Calcul/D112/VerificareD112.cs:200` (`CoduriIndemnizatie` = „01”–„15”) și `:291-294`; schema
  inclusă are aceeași listă (`Str_codBoalaSType`, `d112_0726_140826.xsd:1755-1774`), iar D_9 nu e în `AbateriSchema`.
- **Ce se întâmplă:** șablonul național are tipurile 51 (boală cu izolare) și 91 (copil cu afecțiuni grave)
  (`sablon-national.json:149-150`), restul codului le tratează (D_8 la 91/92, D_8a la 17, rândurile C2). Dar la primul
  certificat cu unul din aceste coduri apare „codul de indemnizație «91» nu e primit de ANAF (D_9)”, de tip „Greșeli în
  declarația D112”, care **oprește închiderea lunii**; contabila nu are ce repara (codul e cel de pe certificat).
- **De ce:** Nomenclatorul 9 din structura ANAF (pag. finală) are 01–17 plus 51, 91, 92; schema XSD publicată e rămasă în
  urmă (exact situația pentru care există `AbateriSchema`). Îngrijirea copilului cu afecțiuni grave (91) și a pacientului
  oncologic (17) sunt cazuri reale într-un spital cu 1.100 de angajați.
- **Reparație:** lista din `VerificareD112` după Nomenclatorul 9; D_9 trecut la abateri ale schemei pentru aceste valori;
  test DUKIntegrator cu un certificat 91.
- **VERIFICAT prin citire** (blocajul); că DUKIntegrator le primește e **BĂNUIALĂ** (de rulat cu validatorul).

#### D112-4 (IMPORTANTĂ) – Recalcularea indemnizației pentru luna trecută la certificatele în continuare (D_20a, D_21a, B3_7D) nu există

- **Unde:** `AsiguratD112.cs:343-347` (D_20a, D_21a rămân 0), `:246` (B3_7D „0 deocamdată”), `CalculD112.cs:346-391`.
- **Ce cere ANAF de la 07/2026** (structura, D_28 și 109.1): când un episod de boală (cod 01) trece în luna următoare și
  zilele cumulate urcă procentul (55% → 65% → 75%), diferența pentru luna trecută nu se mai declară prin rectificativă, ci
  în luna curentă: `D_20a = diferența recalculată`, `D_20 = indemnizația lunii + D_20a`; „ERR dacă D_9 = 01 și Data_CMI ≠ null
  și D_20a = null”. Programul scrie 0 (trece verificarea), dar **nu calculează diferența**: angajatul rămâne cu 55% pe
  zilele din luna trecută, iar D112 nu arată recalcularea.
- **Gravitate:** bani plătiți mai puțin angajaților cu boli lungi și declarație neconformă; e întrebarea deschisă 16 din
  `docs/10`, deci cunoscută, dar nerezolvată la data auditului.
- **VERIFICAT prin citire** (câmpurile sunt constante 0). De testat: certificat 01 de 5 zile la sfârșitul lunii M,
  continuare de 10 zile în M+1 – ce procent primesc zilele din M.

#### D112-5 (IMPORTANTĂ) – Excepțiile de la baza minimă (art. 146 alin. 5^7): doar o bifă manuală, cu motivul mereu „5”

- **Unde:** `CalculD112.cs:29` și `:84` (`MotivExc = asigExc == 1 ? 5 : 0`); `CalculSalariu.Contributii.cs:106-114`
  (singura excepție: bifa `VenitBrutDepasesteMinim` sau scutirea de CAS).
- **Ce se întâmplă:** legea exceptează de la baza minimă elevii/studenții sub 26 de ani (motiv 1), ucenicii (2),
  persoanele cu dizabilități (3), **pensionarii pentru limită de vârstă (4)** și pe cei cu mai multe contracte care ating
  împreună salariul minim (5). Un medic pensionar reangajat cu 2 ore pe zi – caz obișnuit în spitale – e tratat ca
  neexceptat: spitalul plătește CAS + CASS la diferența până la salariul minim (sute de lei pe lună de persoană), iar D112
  îl declară `asigExc = 2`. Dacă cineva bifează „venitul depășește minimul”, D112 scrie motivul 5 (mai multe contracte),
  nu 4.
- **Reparație:** motivul excepției ca dată a contractului (listă cu cele 5 motive), dedus automat pentru pensionari; D112
  scrie motivul real.
- **VERIFICAT prin citire.** De confirmat cu specialistul cum bifau în programul vechi (`VBR_DEPMIN`).

#### D112-6 (IMPORTANTĂ, de confirmat) – `dataAng` / `dataSf` la contractele suspendate o lună întreagă

- **Unde:** `CalculD112.cs:66-68` și `:78` (dataSf doar când **toate** contractele au încetat; dataAng = cea mai veche
  dată de angajare).
- **Ce cere ANAF** (structura, câmpul `dataSf`, obs. 3–4): la concediul de creștere a copilului și la concediul fără
  plată de cel puțin o lună întreagă, `dataSf` = ultima zi ca salariat, repetată în lunile următoare; la întoarcere,
  `dataAng` = ziua întoarcerii. De aceste date ține stagiul la casa de sănătate. Programul declară persoanele suspendate
  (în B, corect), dar fără `dataSf`, iar la întoarcere cu data angajării inițiale.
- **BĂNUIALĂ** (regula e în structură, dar nu e regulă cu „ERR”); de întrebat specialistul și de comparat cu o D112
  acceptată a spitalului (în copie sunt 19 suspendați pe care programul vechi nu-i declara deloc).

#### D112-7 (IMPORTANTĂ) – Rectificativa: lipsesc tipul 2 (drepturi din hotărâri judecătorești / stabilite prin lege), veniturile „din altă perioadă” și lunile dinaintea programului

- **Unde:** `RectificativaD112.cs:36-40` (motive: doar 3 și 9), `CalculD112.cs:398-399` + `AsiguratD112.cs:367` (E3_4 mereu „P”),
  `ServiciuD112.cs:175-177` și `:184-188` (D112 doar pentru lunile calculate în acest program, nu și pentru cele aduse din
  programul vechi).
- **Ce lipsește:** (a) `tip_rec = 2` – „declarație depusă ca urmare a acordării unor drepturi bănești stabilite prin lege
  sau în baza unor hotărâri judecătorești” (structura, câmpul 3a). `docs/09-d112.md` spune că „nu țin de un spital”; e
  discutabil: spitalele publice plătesc des diferențe salariale câștigate în instanță (sporuri, hrană, gărzi), iar
  art. 146 alin. (10)–(11) și 168 alin. (10) din Codul fiscal cer declararea lor pe lunile cărora le aparțin. Programul
  le poate pune doar ca „diferențe” în luna curentă. (b) Nicio rectificativă pentru lunile de dinaintea trecerii pe
  programul nou – în primul an vor fi cele mai multe. (c) Sumele plătite greșit se corectează numai în luna de lucru
  (hotărâre documentată, întrebarea 48).
- **Ce face bine:** rectificativa înlocuiește toată declarația (toți asigurații), cum cere ANAF; `cnpAnt`/`numeAnt`/`prenAnt`
  se pun doar unde s-au schimbat, persoana fiind recunoscută după marcă (`RectificativaD112.cs:58-72`); testat în
  `RectificativaD112Teste`.
- **Riscuri mici la rectificativă (VERIFICAT):** comparația se face cu **ultima descărcare**, nu cu ce s-a depus
  (`ServiciuD112.cs:189-190, 210`): cine descarcă inițiala, o corectează și o descarcă din nou primește implicit
  `d_rec = 1` (dacă nu schimbă alegerea), iar ANAF respinge rectificativa fără inițială; `cnpAnt` poate fi „CNP-ul
  anterior” dintr-un fișier care n-a ajuns niciodată la ANAF. Ar trebui o bifă „am depus-o” pe fiecare descărcare.

#### D112-8 (IMPORTANTĂ) – Verificarea internă repetă formulele calculului; multe reguli ANAF nu sunt implementate

`VerificareD112.VerificaAngajator` recalculează fiecare total **cu aceeași formulă** ca `CalculD112.Angajator`
(`VerificareD112.Angajator.cs:68-217` față de `CalculD112.Angajator.cs:37-82`), deci nu poate găsi o greșeală a
calculului, doar o modificare făcută de mână între calcul și scriere (ceea ce programul nu permite). La asigurați,
verificările utile sunt cele de date (certificate, casa de sănătate, coduri).

Reguli ANAF din structură care **nu** sunt verificate în program (le prinde doar DUKIntegrator, la contabil acasă):
- CNP-ul asiguratului (cifra de control, vârsta minimă de 15 ani) și unicitatea lui în declarație – la D112 nu se
  verifică (există verificare la introducere, dar datele importate nu trec prin ea; în copie CNP-urile sunt false);
- baza minimă recalculată de ANAF: `part_time = ROUND(sm × zile / NZL)`, comparată cu A_13P/B4_7P/B4_5P (programul
  verifică doar A_14D = A_14P − A_14);
- regulile `asigExc`/`motivExc` (S9c3.1 a fost găsită doar cu DUKIntegrator) și `asigSO` pe tipuri de asigurat;
- D_5 față de D_6 la certificatul inițial (ANAF: D_5 = D_6 sau D_6 + 1 zi; programul verifică doar D_5 ≥ D_6);
- codurile D_11 (≤ 177) și D_12 (≤ 35/36), D_13 doar la codul 10;
- corelațiile C1_12/C1_22/C1_32 (condițiile cu B3_1–B3_3 și B3_7D) și rândurile 1.1–1.4 din C2;
- formula E3_16 și legătura E3_14 cu E3_8 − E3_9 − deduceri; plafoanele deducerii;
- „contribuțiile subunitare se întregesc la 1 leu” (structura, „Rotunjirile”): programul rotunjește 0,25 lei la 0
  (`Rotunjire.LaLeu`); o bază CAS de 1 leu (o diferență mică) ar da „CAS diferită de suma calculată”. Caz rar (minor).
- limita de 5 contracte (B1) și 10 certificate (D) se semnalează, dar fără ieșire: luna nu se mai poate închide
  (`VerificareD112.cs:110-113, 224-227`).

#### D112-9 (MINORĂ) – `AbateriSchema`: abaterile sunt justificate, dar maschează orice valoare la acele câmpuri

- **Unde:** `FisierD112.cs:75-87` și `:373` (abaterea se recunoaște după element + câmp, nu după valoare).
- **Justificare găsită pentru fiecare** (verificat în structura ANAF și în XSD): `A_sal1`/`A_sal2` – XSD le dă tipul
  `IntInt1_30SType` (1–30), evident greșit pentru un salariu; `A_1`/`B1_1` = 51 – Nomenclatorul 5 are 51, XSD doar 1–30;
  `B2_1` = 19 – Nomenclatorul 7 are 19, XSD 0–7; `asigExc` = 2 și `motivExc` 1–5 – structura („asigExc = (0/null,1,2)”,
  „motivExc = (1-5,null)”), XSD 0–1; `E3_12` – XSD prea mic; `A_codOblig` 458/459 – în Nomenclatorul 3 al structurii
  (pozițiile 60 și 61), lipsă din XSD. Documentate în `docs/09-d112.md` („Fișierul XML”), cu sursa: structura + rularea
  DUKIntegrator din decembrie 2026.
- **Problema:** fiindcă orice eroare de schemă la aceste 9 câmpuri e trecută cu vederea, o valoare cu adevărat greșită
  (A_1 = 0, A_sal1 negativ, E3_12 uriaș, asigExc = 7) nu mai e prinsă de schemă. În jurnalul de teste, pe copie: 259 de
  „abateri” la A_sal1 și tot atâtea la A_sal2, 3 la B2_1, 9 la asigExc. Reparație: abaterea să fie legată și de valorile
  admise de structură (ex. A_1 ∈ lista `TipuriA`, asigExc ∈ {0,1,2}).

#### D112-10 (IMPORTANTĂ, dacă e cazul) – Sedii secundare (F2) și impozitul pe punctele de lucru

`AngajatorD112.cs:9`: F2 nu se folosește. Un spital cu secții exterioare/puncte de lucru înregistrate fiscal (cu minimum
5 salariați) trebuie să declare impozitul pe salarii separat pe fiecare (F2_cif, F2_suma). Întrebarea 38 din `docs/10` e
deschisă. **BĂNUIALĂ** până răspunde spitalul.

#### D112-11 (MINORĂ) – Alte observații verificate

- `asigScu = 1` (handicap) se pune și pentru bifa `FaraImpozit` a contractului (`CalculD112.cs:82`), oricare ar fi motivul ei.
- La cumul în condiții de muncă diferite, B2_1 ia primul indicativ nenul (`CalculD112.cs:246`); schema are un singur B2.
- Zilele din B2 la cumul = maximul pe categorie, nu reuniunea zilelor (`CalculD112.cs:228-240`): două contracte de timp
  parțial în zile diferite ar fi subdeclarate. Caz rar.
- Persoana plecată luna trecută care primește bani luna aceasta (diferențe, concediu neefectuat) nu e „activă”
  (`CalculSalariu.cs:170-180`, `ConversieMotor.cs:138-139`) – **BĂNUIALĂ** că nu poate fi nici plătită, nici declarată.
- Numele fișierului `D112_<cui>_<an>_<lună>[_rectificativa].xml`, UTF-8 fără BOM (`ServiciuD112.cs:147, 172-173`): ANAF
  nu impune nume; fișierul trebuie oricum trecut prin DUKIntegrator pentru PDF-ul semnat – programul nu face PDF-ul.
- `totalPlata_A` = suma `A_plata` (`CalculD112.Angajator.cs:97`), conform regulii ANAF.
- Bursa rezidenților nu intră în D112 (e în afara venitului brut) – corect după lege.

### 1.4 Ce verifică de fapt testele D112

- `CalculD112Teste` (22 de teste): cele mai multe compară câmpurile D112 cu valorile motorului (`x.A_13 == k.BazaCas`),
  deci verifică transportul cifrelor, nu corectitudinea lor; valori socotite de mână sunt puține (orele 176/88/96, CAM 338,
  CAS 3.750, certificatul 4 × 100 lei). Nu există teste pentru: timp parțial cu CM, pensionar cu timp parțial, codurile
  51/91/17, certificat pe două contracte, persoană cu 3+ contracte, suspendat cu CM, certificat în continuare peste lună.
- **DUKIntegrator:** `CalculD112Teste.Fisierul_trece_de_DUKIntegrator…` și `FisierD100Teste…` folosesc `Assert.SkipWhen`
  (`DukIntegrator.cs:43`) – fără program apar ca „sărite” (vizibil). În testul „spital gol” însă verificarea e sub
  `if (DukIntegrator.Disponibil)` (`SpitalGolTeste.cs:485, 539`): **fără program trece în tăcere**. Pe calculatorul de
  audit programul există și cele două teste au trecut (jurnal, rândurile 614–616). Pe un calculator de livrare fără
  DUKIntegrator (și fără Java) nimic din afara proiectului nu mai validează fișierul; schema XSD inclusă e, cum s-a văzut,
  mai veche decât regulile. Fișierul pe datele copiei se validează cu DUKIntegrator doar **de mână** (`FISIER_D112_GOLDEN`).
- **Testul golden D112** (`D112GoldenTeste`, din jurnal): 295 de asigurați în D112 nouă față de 276 în cea veche.
  - Secțiunea A: **39 din 295** cu diferențe, toate „explicate”: 19 în plus (suspendați), 10 mutați din A în B, 8 cu „ora
    inventată” (A_6 1→0), 9 diferențe la A_7, 1 asigExc 0→2, 1 asigSO. Regula pentru A_7 trece **orice** diferență la cine
    e angajat sau plecat în lună (de exemplu de la 153 la 28 de ore) fără să verifice mărimea ei
    (`D112GoldenTeste.cs:134-135`). Necomparate: `dataAng`, `motivExc`, A_14P, A_12P, A_14D, A_12D, A_13S, numele, CNP-ul.
  - Secțiunea B: doar **7 asigurați** comparați (cei cu B în ambele); 3 cu diferențe explicate (prima zi de CM, CAS ±1).
    Necomparate: B1_3, B2_1, B2_xP, B4_8P, B4_6P, B4_8D, B4_6D. Cei 10 mutați din A în B nu se compară pe nicio secțiune.
  - Secțiunea D: **5 certificate**; 5 diferențe explicate (Data_CMI ×2, D_5 ×2, D_8).
  - Secțiunea E: 276 comparați, 14 cu diferențe explicate (E3_1 ×10, E3_13/E1_5 ×2, ±1 leu la un angajat, +6 lei impozit la
    altul).
  - Angajator: 56 de câmpuri, 9 diferențe explicate (602: 160.470 → 160.476; 412: 629.892 → 629.891; total 1.100.563 →
    1.100.568; B_SAL 276 → 295; B_SANATATE și B_BRUTSALA de la 0). Regulile pentru `B_BRUTSALA` („vechi 0, nou > 0”) și
    `B_SANATATE` acceptă orice valoare.
  - Numărul diferențelor „explicate” nu e plafonat și nu e verificat de test (doar tipărit). Eșantionul e mic pentru
    cazurile grele: 5 certificate, 7 persoane în B, **niciun** caz de bază minimă plătită de spital, niciun accident de muncă.
  - Martorul e programul vechi, „folosit puțin din 2024” (CLAUDE.md): nu există nicio comparație cu o D112 **acceptată de
    ANAF** a spitalului (întrebarea 27 din `docs/10` e deschisă).


---

## 2. D100 (vărsământul pentru persoanele cu handicap neîncadrate, obligația 810)

### 2.1 Ce face
- `FisierD100.Scrie` (`src/Salarii.Calcul/D100/FisierD100.cs:77-111`) scrie un singur rând `obligatie`: `cod_oblig = 810`,
  `cod_bugetar = 5503XXXXXX` (același ca în programul vechi, `legacy/forms/expd100.scx.txt:109-110`), scadența pe 25 a lunii
  următoare, numărul de evidență de 23 de cifre cu sumă de control (`:64-73`, testat pe exemplul ANAF), `suma_dat` =
  `suma_plata`, `suma_ded` = `suma_rest` = 0, `d_anulare = 0`, `totalPlata_A` = suma tuturor sumelor.
- **Conformitate XSD** (`docs/anaf/d100_24022022.xsd`): atributele obligatorii sunt toate scrise; nu se scriu câmpurile scoase
  din schemă pe care le scria programul vechi (`suma_spons`, `suma_AMEF`, `suma_bonif`). E-mailul (`mai`) nu se scrie
  (opțional). Testele: schema + DUKIntegrator (au rulat și au trecut la coordonator).
- **Suma** (`src/Salarii.Calcul/FondHandicap.cs:61-94`): număr mediu pe zile calendaristice și normă, cu 2 zecimale; prag 50;
  4% cu 2 zecimale; locuri neocupate × salariul minim, **o singură rotunjire la leu** la sfârșit. Rotunjirile sunt
  coerente cu Ordinul ANPDPD 1001/2022 așa cum îl descrie codul.

### 2.2 Constatări

#### D100-1 (IMPORTANTĂ) – Suma unei luni închise se recalculează din datele de acum, fără nicio verificare
- **Unde:** `src/Salarii.Servicii/ServiciuD100.cs:90-93` (`conversie.FondHandicap()` la fiecare deschidere),
  `src/Salarii.Date/ConversieMotor.cs:159-192` (contractele cu data angajării/încetării **de acum**, concediile fără plată
  de acum, `persoana.GradHandicapId` de acum – fără istoric), comentariul din `ServiciuD100.cs:27-28` („se socotește din
  datele lunii, nu din rezultatele calculului”).
- **Exemplu:** D100 pe septembrie depusă cu 30.318 lei. În noiembrie se corectează în fișă data de încetare a unui
  contract, se introduce cu întârziere un concediu fără plată din septembrie sau i se trece unui angajat gradul de
  handicap: D100, lista „fond-handicap”, **nota contabilă și recapitulația lui septembrie** arată de acum altă sumă, fără
  avertisment (aici nu există nici măcar comparația `MarciSchimbate` de la D112). Nota contabilă deja înregistrată în
  contabilitate nu mai poate fi reprodusă.
- **Reparație:** suma și socoteala ei păstrate la închiderea lunii (ca rezultatele salariilor).
- **VERIFICAT prin citire.** De rulat: închideți luna, schimbați gradul de handicap al unui angajat, cereți din nou
  `GET /api/spital/declaratii/d100?luna=` și nota contabilă a lunii închise.

#### D100-2 (MINORĂ) – Ce nu se poate face
- **Varianta b) din art. 78 alin. (3)** (50% la buget + produse/servicii de la unități protejate): se poate doar schimbând
  parametrul legal „procent din salariul minim” la 50 pentru tot spitalul; nu există evidența achizițiilor.
- **Declarația rectificativă pentru D100 este formularul 710**, nu o D100 cu `d_rec`: programul nu-l face. O sumă declarată
  greșit se corectează de mână în programul ANAF.
- Scadența e mereu ziua 25, chiar dacă e sâmbătă/duminică (numărul de evidență o cuprinde); DUKIntegrator a primit-o.
- Angajații cu handicap se numără pe zile și normă, ca ceilalți (întrebările 44–46 din `docs/10` sunt deschise).

#### D100-3 – Ce altceva ar declara un spital în D100
Din salarizare: **nimic altceva** (impozitul pe salarii și contribuțiile sunt în D112). În D100 mai pot apărea, dar nu țin
de programul de salarii: impozitul reținut la sursă pe venituri din alte surse plătite persoanelor fizice (cod 618 – apoi
și în D205), impozitul pe veniturile nerezidenților, eventual impozit pe profit pentru activități economice. Concluzie:
limitarea la 810 e corectă pentru un program de salarizare; trebuie doar spus limpede spitalului că restul D100 se face
în contabilitate (și că o D100 depusă din program și una din contabilitate pe aceeași lună se încurcă între ele: a doua
depusă o **înlocuiește** pe prima dacă nu sunt pe coduri diferite depuse împreună – de lămurit cu contabilul șef, BĂNUIALĂ).

---

## 3. Plata pe card (fișierele pentru bănci)

### 3.1 Ce face (verificat în `src/Salarii.Servicii/ServiciuPlataCard.cs`)
- **Sursa sumelor:** rezultatele păstrate ale lunii (`db.Rezultate`, câmpul `SumaCard`, `:181-183`), nu o recalculare. Deci
  fișierul băncii e mereu egal cu statul de plată păstrat. Contul, banca, numele și CNP-ul vin însă din fișa **de acum**
  (`:185-190`).
- **Pe persoană (CNP), nu pe contract** (`:194-200`): contractele aceleiași persoane se adună într-o singură plată, ca
  în programul vechi (`legacy/forms/expbanca.scx.txt:307-311`, `GROUP BY CNP`).
- **Fără cont:** motorul pune `SumaCard = 0` și tot salariul în „rest de plată” (`CalculSalariu.Plata.cs:64-76, 93`);
  la calcul apare problema „Angajați fără cont bancar … se plătește în numerar”. Persoana nu apare la plata pe card.
- **Sume negative sau zero:** zero nu intră (`:183`); negativ pe persoană → problemă „Suma pe card e negativă”, nu intră în
  niciun fișier (`:204-208`). Un contract negativ și unul pozitiv ale aceleiași persoane se compensează (rezonabil).
- **IBAN:** verificat cu restul împărțirii la 97 și lungimea de 24 la RO (`ServiciuPersonal.cs:655-681`) – corect; se
  verifică din nou la plată (`:220-224`), deci și conturile importate greșit sunt prinse. Conturi diferite pe
  contractele aceleiași persoane → problemă, nu se plătește (`:214-218`).
- **Banca** după codul din IBAN (pozițiile 5–8), nu după banca din fișă (`:226-231`).
- **Totalul:** `TotalCard` = suma `SumaCard` a tuturor rezultatelor; testul `ApiPlataCardTeste.cs:89` verifică
  `stat.Total.Card == plata.TotalCard` și totalul pe fiecare bancă = suma rândurilor din stat. Este singura verificare
  automată „stat = bancă” și e bună.

### 3.2 Fișierul BCR, câmp cu câmp (`ServiciuPlataCard.cs:137-148`)

| Rând | Câmpuri scrise | Observații |
| --- | --- | --- |
| Antet | `Convenție \| SumaTotală \| IBAN plătitor \| Valuta \| Data \| Data \| Data` | convenția din nomenclator sau „OPM”; **valuta e constanta „ROL”** (`:38`); aceeași dată de 3 ori (document, postare, valută), `yyyyMMdd` |
| Persoană | `Suma \| \| \| \| IBAN \| NrOrdin \| Nume (≤35) \| Detalii (≤140) \| \| CNP \| \| \| N \| 6` | 14 câmpuri; `N` și `6` sunt constante neexplicate în cod |

- Separator „|”, **fără lățimi fixe și fără umplere**; sfârșit de rând **CR LF**; codare **ASCII** (diacriticele sunt scoase:
  „Ș” → „S”; orice alt caracter nepermis devine spațiu, `:314-320`); fără rând de control la sfârșit (totalul e în antet);
  suma cu punct zecimal, fără zecimale inutile (`0.##`); numele fișierului `aallzzhhmm.csv`.
- **Față de exportul vechi:** programul vechi **nu avea acest format**. Avea (a) un fișier DBF copiat după un model al
  băncii, cu un rând de antet (suma totală, data valutei) și câte un rând `Contap` + `Suma` (`expbanca.scx.txt:55-141`)
  și (b) un Excel „format BCR” cu 13 coloane (ContPlatitor, ContBeneficiar, Numebeneficiar, Suma, Valuta, Data_executie,
  Nr_ordin, Detalii, Comision, Codbn, ANAF, CodVama, Urgent) și un rând de control „Nr.Linii= / SumaTotala=”
  (`:545-627`). Formatul nou e luat din instrucțiunile publice BCR (`docs/11-plata-card.md`), deci **nu poate fi comparat
  câmp cu câmp cu exportul vechi** și nu a fost încărcat niciodată într-o bancă.

### 3.3 Constatări

#### BANCA-1 (IMPORTANTĂ) – Formatul BCR nu e validat de nimeni; valuta „ROL”
- **Unde:** `ServiciuPlataCard.cs:38, 140, 146`; testul `ApiPlataCardTeste.cs:120-126` compară fișierul cu același șir pe
  care îl produce codul (nu cu un fișier acceptat de bancă).
- „ROL” e codul leului vechi (scos în 2005); codul de azi e „RON”. Documentația proiectului spune că așa e în exemplul BCR
  și trece întrebarea la „de lămurit” (întrebările 34–35). La fel constantele `N|6`, convenția „OPM” și cele trei date.
- **Risc:** la prima plată reală banca respinge fișierul în ziua salariilor. **BĂNUIALĂ** – de făcut: un fișier de probă
  cu 2–3 persoane încărcat de spital în George/BCR Business 24 (validarea la import nu mută bani) înainte de rularea în
  paralel.

#### BANCA-2 (IMPORTANTĂ) – Lipsește împărțirea pe surse de finanțare și pe secții (programul vechi o avea)
- Programul vechi filtra plata pe „Sursa finantare” și pe secții (`expbanca.scx.txt:170-176, 505-511`). Un spital public
  plătește salariile din conturi diferite după sursă (contractul cu casa de sănătate, bugetul de stat pentru rezidenți,
  UPU, programe naționale, cercetare). Programul nou face un singur fișier pe bancă pentru tot spitalul
  (documentat la „Mai târziu”). Contabila ar trebui să împartă fișierul de mână.
- **VERIFICAT** (în `ServiciuPlataCard` nu există niciun filtru).

#### BANCA-3 (IMPORTANTĂ) – Nu există plată separată pentru avans, prime, a doua plată
- Programul vechi alegea **ce sumă** se trimite la bancă: suma pe card, primele, „prima 2”, doar cei recalculați, avansul
  (`expbanca.scx.txt:39-53`), avea un export separat de avans (`expbancaavans.scx`) și „Stat avansuri & CO”, „Fluturași
  avans” (`docs/05-meniu-si-ecrane.md:147, 150`). În programul nou avansul există doar ca **reținere** în calcul
  (`CalculSalariu.Plata.cs:21-26`): nu se poate face nici statul de avans, nici fișierul de bancă pentru avans, nici o
  plată separată a primelor/voucherelor sau doar a celor recalculați după o corecție. Dacă spitalul plătește avans (chenzina
  I) – de întrebat – funcția lipsește cu totul.
- **VERIFICAT** (singura sumă trimisă e `SumaCard`).

#### BANCA-4 (IMPORTANTĂ) – Bursa de rezidențiat se calculează, dar nu apare în nicio plată și în niciun document
- **Unde:** `CalculSalariu.Plata.cs:78, 95-96` (`BursaCalculata`, `Bursa`), comparate în testul golden
  (`PlataGoldenTeste.cs:37-38`). În `src/Salarii.Servicii` cuvântul „bursa” apare doar la introducerea diferențelor
  (`ServiciuLuna.Sume.cs`) – nu în stat, fluturaș, plata pe card, recapitulație, notă contabilă sau liste. Bursa nu intră
  în `DePlata` (`CalculSalariu.Plata.cs:61-62`).
- Programul vechi avea „Lista burse de rezidențiat” (`legacy/forms/rap_burserezidentiat.scx.txt`). În programul nou
  contabila poate scrie „diferențe la bursă”, dar suma nu se vede și nu se plătește nicăieri.
- **VERIFICAT** prin căutare în cod. De confirmat cu spitalul dacă bursa (670 lei, confirmată de specialist pe 9 dec.)
  se mai plătește prin statul spitalului.

#### BANCA-5 (IMPORTANTĂ) – Restul de plată (numerar) și reținerile către terți nu au document de plată
- Cei fără card: `RestPlata` apare în stat, dar nu există **stat de plată pentru numerar / listă de casierie** și nici
  „Borderou mandate poștă” (vechi: `rap_borderoumandateposta.scx`).
- Reținerile datorate altora (popriri către executori, pensii alimentare, CAR, rate, pensii facultative, cotizația de
  sindicat) apar în centralizatorul de rețineri, dar nu există ordine de plată sau fișiere de bancă pentru ele și nici
  datele beneficiarului (IBAN, dosar de executare) în nomenclatorul de rețineri. Nici programul vechi nu făcea ordine de
  plată (avea doar „Rețineri CCM / sindicat” și centralizatoare), deci nu e un pas înapoi, dar rămâne muncă de mână.

#### BANCA-6 (MINORĂ)
- Numele trunchiat la 35 de caractere și CNP-ul decriptat ajung într-un fișier text necriptat descărcat pe calculatorul
  contabilei; descărcarea nu e trecută în jurnalul de audit (nu am găsit nicio scriere în jurnal în `ServiciuPlataCard`) –
  de ținut minte pentru ISO 27001.
- La o lună închisă, fișierul se poate descărca din nou cu conturile de acum (nu cele de la plată) – util la o plată
  respinsă, dar fără urmă a ce s-a trimis prima dată.
- `Suma()` scrie „1234.5” (o zecimală) dacă suma ar avea bani; azi sumele sunt lei întregi, deci nu apare.
- `CoduriBanci.DupaNume`: lista are 18 nume; lipsesc bănci curente (Exim/Banca Românească se regăsesc parțial, Intesa,
  Vista, Patria, Revolut – „REVO”, Salt, TechVentures). Efectul e doar un mesaj „nicio bancă nu are codul…”, cu reparație
  din nomenclator – corect tratat.

### 3.4 Ce e solid la plata pe card
Adunarea pe CNP; verificarea IBAN (mod 97) și la introducere, și la plată; banca dedusă din IBAN; persoanele cu probleme
sunt scoase din fișier **cu mesaj și cu suma**, nu pierdute în tăcere; totalul ecranului = totalul statului (testat);
caracterele nepermise curățate; data plății nu poate fi în trecut.

---

## 4. Statul de plată, fluturașii, recapitulația, nota contabilă, listele lunare

(În această parte „PISTĂ” = bănuială de verificat prin rulare, la fel ca „BĂNUIALĂ” de mai sus.)

### 4.1 De unde vin cifrele și ce se întâmplă la o lună închisă

| Document | Sumele angajaților | Partea spitalului | Nume, loc de muncă, sursă, sindicat | La o lună închisă |
| --- | --- | --- | --- | --- |
| Stat de plată (ecran, PDF, Excel) | rezultatele păstrate (`ServiciuCalcul.cs:148-178, 310-336`) | nu apare | numele de acum; funcția și locul din încadrarea lunii | **stabil** |
| Fluturași | rezultatele păstrate (`ServiciuDocumente.cs:58-74`, `Fluturas.cs:21-93`) | nu apare | denumirile reținerilor de acum | **stabil** |
| Plata pe card | rezultatele păstrate | – | contul și banca de acum | sumele stabile, conturile de acum |
| Recapitulație, notă contabilă, liste „din calcul” | rezultatele păstrate (`SumeLuna.cs:76-83`) | **recalculată** la fiecare deschidere cu regulile D112, din rezultatele păstrate + datele contractului de acum (`SumeLuna.cs:84-104`) | sursa de finanțare și sindicatul **de acum** (`:126-128`), locul din încadrarea lunii | sumele salariale stabile; vărsământul pentru handicap, sursa și sindicatul se pot schimba (vezi D100-1, DOC-5) |
| D112 | **recalculare completă** din datele de acum (`ServiciuD112.cs:195`) | din recalculare | de acum | **instabil** (D112-1) |
| D100 | – | recalculat din datele de acum | – | **instabil** (D100-1) |

**Pot D112 și recapitulația să nu se potrivească?** Da, în două feluri: (1) la o lună închisă, D112 se reface din datele
de acum, recapitulația din rezultatele păstrate; dacă diferă una din cele 5 sume comparate, D112 se blochează (nu iese
greșit), dar dacă diferă altceva (zile, ore, baze, condiții de muncă → CAS 481/482), cele două documente diferă în
tăcere; (2) la o lună deschisă cu date schimbate după calcul, la fel. Cât timp nimic nu s-a schimbat după calcul, sunt
egale prin construcție: contribuțiile spitalului din recapitulație/notă **sunt** totalurile D112 împărțite pe contracte.

### 4.2 Totaluri: adunate sau recalculate? (diferențe de 1 leu)

- Statul: fiecare rând e în lei întregi, totalurile sunt **sume ale rândurilor** (`ServiciuCalcul.cs:338-343`) – nu pot
  apărea diferențe de rotunjire între rânduri și total.
- Recapitulația și nota: sume pe contracte ale acelorași rezultate; CAM, CAS condiții, 458/459 = totalul D112 (o singură
  rotunjire pe spital) **împărțit** pe contracte cu `SumeLuna.Imparte` (`SumeLuna.cs:162-188`): rotunjire în jos + leii
  rămași la cele mai mari zecimale. Am verificat algoritmul: suma părților e exact totalul pentru orice total întreg ≥ 0
  (restul e mereu mai mic decât numărul de contracte cu pondere); ponderile negative sunt tratate ca 0; fără nicio pondere
  pozitivă tot totalul merge la primul contract. Test: `RecapitulatieGoldenTeste.Impartirea_unei_sume_pe_contracte_da_exact_totalul`.
  Deci suma pe locuri de muncă / surse = totalul spitalului = D112, fără lei pierduți. **Solid.**
- Consecință de știut: CAM-ul unui contract din notă (parte din total) poate diferi cu 1 leu de 2,25% × baza lui rotunjit;
  e corect așa (legea cere rotunjirea pe total).

### 4.3 Există o verificare automată „stat = recapitulație = notă = D112 = bancă”?

- **Da, pe spitalul de test cu 4 angajați** (`tests/Salarii.Teste/SpitalGol/SpitalGolTeste.cs`): statul cu sume socotite de
  mână (`:184-188`), recapitulația rând cu rând (`:252-290`), centralizatorul reținerilor = reținerile din recapitulație
  (`:293-303`), nota contabilă: total 32.672 și soldul 421+423 = totalul de plată 13.321 (`:386-412`), D112: 412/432 =
  CAS/CASS din stat (`:472-473`), 602, 480, total de plată (`:470-477`). Plata pe card = coloana „pe card” a statului:
  `ApiPlataCardTeste.cs:89-93`.
- **Pe datele copiei (295 de contracte):** `RecapitulatieGoldenTeste` verifică doar coerența internă (capitolele se adună,
  contribuțiile spitalului = D112, nota din șablon și cea importată înregistrează fiecare sumă o dată, soldul 421 = de
  plată, listele = totalurile lunii). **Nu există nicio comparație a recapitulației sau a notei cu cifrele programului
  vechi** (tabelele `Recapitulatie_Institut`, `NoteContabile_Valori` din copie) și nici un test care să lege, pe copie,
  statul de D112 și de bancă într-un singur loc.
- Slăbiciune a acestor teste: fiecare document are **rânduri „rest”** calculate prin diferență („Alte venituri”, „Alte
  sume scăzute din venitul brut”, „Alte rețineri”, „Sume adăugate la plată” – `ServiciuCalcul.cs:333`, `Fluturas.cs:49-50,
  66, 87, 90`, `Recapitulatie.cs:112, 126, 157, 161`, `SumeNota.cs:159, 165, 176, 178`). De aceea documentele „se adună”
  întotdeauna, oricare ar fi greșeala de defalcare: testul „capitolele se adună” nu poate pica. O componentă uitată
  ajunge în tăcere la „Alte…”.

### 4.4 Constatări

#### DOC-1 (IMPORTANTĂ) – Fluturașul unei luni aduse din programul vechi dă eroare
- **Unde:** `ServiciuDocumente.cs:47-53` (lunile oferite în fișa angajatului = toate lunile cu rezultate, fără a le scoate
  pe cele din programul vechi), `:71` (`JsonSerializer.Deserialize<RezultatCalcul>`), `src/Salarii.Import/ImportEntitati.cs:785`
  (pentru lunile din `istoric.dbf` se păstrează doar `{ Sursa, Sume }`), `src/Salarii.Calcul/Rezultate.cs:158-173` (câmpuri
  `required`).
- **Ce se întâmplă:** în fișa unui angajat importat, lista de luni pentru fluturași cuprinde și lunile vechi. La alegerea
  uneia, citirea rezultatului nu găsește câmpurile obligatorii → excepție netratată (nu e `CerereInvalidaException`), deci
  utilizatorul vede o eroare generală. La fel `GET /api/spital/luna/fluturasi?luna=<lună veche>`. Statul de plată al
  acelei luni merge (citește câmp cu câmp), dar pune tot venitul în „Alte venituri”.
- **Reparație:** lunile din programul vechi scoase din listă (ca la recapitulație, `SumeLuna.LuniCalculate`) sau un
  fluturaș simplificat din `Sume`. **VERIFICAT prin citire; de rulat** pe spitalul `dezvoltare`: fișa unui angajat →
  Fluturași → o lună dinainte de septembrie 2026.

#### DOC-2 (IMPORTANTĂ) – Statul de plată are mult mai puține coloane decât cel vechi; rândul nu se închide la vedere
- **Unde:** `ServiciuCalcul.cs:323-336`, `StatPlataPdf.cs:18-29`, `ServiciuDocumente.cs:195-217`; statul vechi:
  `legacy/reports/stat_salarii_a4.frx.txt`.
- **Ce lipsește față de statul vechi:** orele din pontaj (lucrate, absențe, suplimentare, majorate, de noapte, gărzi, CO,
  CM); sporurile pe feluri (vechime e separat; restul într-o singură coloană „Sporuri”; vechiul avea 8a, 8b, titlu, 3 ture,
  condiții, altele); **venitul net, baza impozitului, numărul persoanelor în întreținere, salariul net**; reținerile pe
  feluri (avans, avans CO, CAR, rate, popriri, pensii, chirii, sindicat, cotizații profesionale – acum o singură coloană
  „Rețineri”, în care intră și impozitul pe hrană și pe tichete); diferențele de net; concediile medicale pe plătitor
  (spital / FNUASS); filtrul pe secție, sursă de finanțare sau funcție (statul nou e numai pentru tot spitalul).
- **Rândul nu se închide:** venit brut − CAS − CASS − impozit − rețineri = total de plată doar dacă nu există „sume
  adăugate” (`CalculSalariu.Plata.cs:61-62`: diferențe de net, indemnizația de hrană când setarea „intră în venitul brut”
  e Nu). Exemplu: brut 6.000, CAS 1.500, CASS 600, impozit 350, rețineri 200, diferență de net +300 → total de plată
  3.650, deși coloanele dau 3.350; pe stat nu există nicio coloană care să explice cei 300 de lei. Un auditor (Curtea de
  Conturi) cere ca statul să se închidă pe orizontală.
- **Reparație:** coloane pentru venitul net, baza impozabilă, sume adăugate; defalcarea reținerilor (măcar avans, popriri,
  sindicat, altele) și varianta pe secție/sursă. **VERIFICAT.**

#### DOC-3 (IMPORTANTĂ) – Lipsește „Situația recapitulativă privind plata salariilor” pentru Trezorerie
- Programul vechi avea, pe lângă recapitulația internă, forma pentru trezorerie (`legacy/forms/rap_recapitulatie.scx.txt:1746-1885`,
  raportul `legacy/reports/Recapitulatie_Trezorerie.FRX.txt`: „Anexa nr. 3 – Situație recapitulativă privind plata
  salariilor”, cu coloanele contract individual de muncă / convenție civilă / CM din CAS / total). Este formularul pe care
  instituțiile publice îl depun la trezorerie odată cu ordinele de plată a salariilor (OMFP 86/2005). În programul nou nu
  există (nicio mențiune în `src/Salarii.Servicii` sau în `docs/13`). Recapitulația nouă are cifrele, dar nu forma.
- **VERIFICAT** că lipsește; că trezoreria spitalului o cere încă în această formă – de confirmat cu contabilul șef.

#### DOC-4 (IMPORTANTĂ) – Fluturașul: componente care nu se văd
- **Unde:** `src/Salarii.Servicii/Documente/Fluturas.cs:34-50, 63-90`.
- Sporurile sunt un singur rând „Sporuri” (deși motorul păstrează fiecare spor, `SporuriCalculate`, folosit în
  recapitulație); angajatul nu vede ce spor a primit și cu ce procent – prima întrebare pusă la ghișeu.
- Indemnizația de hrană apare cu numele ei **numai dacă restul venitului brut e exact egal cu ea** (`:49-50`). Cu o
  penalizare, cu „sume compensate” (`SumCmp1802`) sau cu hrana în afara venitului brut, rândul devine „Alte sume” (hrană +
  rest amestecate, eventual negativ).
- Concediile medicale: un singur rând (zile plătite + suma totală), fără certificat, procent, parte spital / FNUASS.
- Nu apar deloc: **bursa de rezidențiat** (BANCA-4), valoarea tichetelor/voucherelor (apare doar impozitul lor), zilele de
  concediu rămase, numărul persoanelor în întreținere (deducerea apare doar ca sumă), baza impozitului, orele lucrate.
- OUG 63/2023, primele, premiile, diferențele, gărzile, orele de noapte/suplimentare/duble, concediul de odihnă, zilele
  libere: **apar** pe rânduri proprii. Impozitul pe hrană și pe tichete apar doar „dacă s-a reținut ceva în lună”
  (`:74-76`) – aceeași convenție în recapitulație și notă, deci documentele rămân egale între ele.
- **VERIFICAT.** Reparație: rânduri pe spor, hrana din `r.NormaHrana` (nu prin diferență), CM pe certificat.

#### DOC-5 (IMPORTANTĂ pentru contabilitate) – Nota contabilă și recapitulația unei luni închise nu sunt „înghețate”
- **Unde:** `SumeLuna.cs:105-116` (vărsământul pentru handicap recalculat din datele de acum), `:126-128` (sursa de
  finanțare `c.SursaFinantare` și apartenența la sindicat – câmpuri fără istoric), `ServiciuDocumente.cs:136` (rândurile
  notei = definiția de acum).
- **Exemplu:** nota pe septembrie pe surse de finanțare a fost predată la contabilitate. În noiembrie un angajat e mutat
  pe altă sursă (sau se schimbă un cont în rândurile notei): nota și recapitulația lui septembrie, cerute din nou, ies
  altfel, fără nicio urmă. La fel, `SumeLuna.Citeste` oprește **toate** documentele lunii („datele contractului nu mai
  sunt complete”, `:92-95`) dacă între timp un contract a pierdut ceva ce cere conversia.
- **Reparație:** la închidere se păstrează și sursa, locul, sindicatul și partea spitalului pe contract (o „fotografie” a
  lunii); nota predată se salvează ca document. **VERIFICAT prin citire.**

#### DOC-6 (MINORĂ) – Recapitulația și nota când indemnizația de hrană nu e în venitul brut
- `Recapitulatie.cs:107` și `SumeNota.cs:155` pun mereu `NormaHrana` la venituri. Dacă setarea „Indemnizația de hrană
  intră în venitul brut” e Nu, venitul brut n-o cuprinde, așa că „Alte venituri” iese cu **minus aceeași sumă** (ca să se
  închidă), iar suma apare a doua oară la „Sume adăugate la plată”. Nota contabilă o înregistrează corect doar dacă
  rândurile „Alte venituri” și „Sume adăugate” sunt gândite pentru asta. Implicit setarea e Da (`SetariSpital.cs:144`),
  deci apare doar la un spital care o schimbă. **PISTĂ** – de rulat testul „spital gol” cu setarea pe Nu.

#### DOC-7 (MINORĂ) – Nota contabilă: ce nu se poate exprima
- **Nu există suma „net de plată / pe card / numerar”** printre sumele notei (`SumeNota.cs:35-81`): plata salariilor
  (421 = 770/5311/5121) nu poate fi rând al notei; se înregistrează din extrasul de cont. Programul vechi lucra la fel
  (sumele pe angajat în `generare_state_plata.scx.txt:225-310` nu au netul), deci nu e un pas înapoi.
- Gărzile sunt o singură sumă (vechiul le despărțea în simple / duble / SMURD, `generare_state_plata.scx.txt:225-227`);
  dacă spitalul le înregistrează pe articole diferite, nu se poate decât prin sursa de finanțare.
- Bursa de rezidențiat și ajutoarele nu sunt sume ale notei.
- O sumă fără rând apare ca problemă pe ecran și ca „Atenție” în PDF, dar **nota se poate tipări și exporta oricum**
  (`NotaContabila.cs:112-117`); nu oprește închiderea lunii. Acceptabil, dar de știut.
- Conturile și articolele bugetare: rândurile din șablon folosesc conturile instituțiilor publice (testul verifică
  431.02.00 / 431.04.00 la nota importată, `RecapitulatieGoldenTeste.cs:103-104`); articolul bugetar e text liber cu
  verificare de formă (`ServiciuNotaContabila.cs:47`). Nu am găsit greșeli de cont în cod (conturile sunt date, nu cod);
  corectitudinea șablonului trebuie confirmată de contabilul șef – **PISTĂ**.

#### DOC-8 (MINORĂ) – Listele lunare
- Centralizatoarele (rețineri, sporuri), concediile, gărzile, primele, concediile medicale pornesc de la aceleași sume
  păstrate ca recapitulația; testele verifică totalurile cu statul (`RecapitulatieGoldenTeste.cs:124-203`). **Solid.**
- Lista concediilor medicale leagă suma din calcul de certificat prin `(marca, IdVechi ?? Id)`
  (`ServiciuDocumente.Liste.cs:253-266`): un certificat importat cu identificatorul vechi 5 și unul nou cu identificatorul
  5, la aceeași marcă, se confundă (seria și perioada greșite în listă). **PISTĂ**, caz rar.
- Lista concediilor medicale nu împarte sumele pe feluri de concediu (boală, sarcină, îngrijire copil…), cum făcea
  desfășurătorul vechi (`rap_cm.scx`) și cum cere cererea de recuperare de la casa de sănătate (vezi 5).
- Listele „de personal” (angajați pe locuri, mișcări, handicap, foaia de prezență) se fac din datele de acum pentru orice
  lună – corect pentru ce sunt.
- Transparența (`ServiciuDocumente.Transparenta.cs`): din calculul păstrat al lunii alese, pe funcții, fără nume; funcția
  e cea de la sfârșitul lunii, textele de temei din setările de acum. Valoarea unui spor procentual e recalculată din
  procentul **de acum** al sporului × salariul de încadrare (`:72-75`), nu din suma plătită: pentru o lună trecută, după
  schimbarea procentului, lista arată procentul nou. Minor.

### 4.5 Ce e solid la documente
Statul, fluturașii, recapitulația, nota și listele citesc **aceleași rezultate păstrate**, deci sunt egale între ele prin
construcție; contribuțiile spitalului sunt exact cele din D112, împărțite fără lei pierduți; nota verifică „fiecare sumă
o dată și doar o dată”; statul are fraza de certificare cu totalul, cardul și numerarul și semnăturile din setări;
documentele nu conțin CNP-uri; testul „spital gol” leagă stat–recapitulație–notă–D112–liste cu cifre socotite de mână.

---

## 5. Ce lipsește: declarații, raportări și documente pentru un spital public în 2026

Am căutat fiecare document în codul nou (`src/`, `web/src`) și în programul vechi (`legacy/forms`, lista meniului din
`docs/05-meniu-si-ecrane.md:103-190`). „Vechi: da” = programul vechi îl avea (cu fereastra citată). Obligația legală e
scrisă din ce știu eu despre legislație; unde nu sunt sigur, am scris „de confirmat”.

| Document | Programul vechi | Programul nou | Cât de grav pentru un spital public |
| --- | --- | --- | --- |
| **Situația recapitulativă pentru trezorerie** (Anexa 3, OMFP 86/2005) | da (`rap_recapitulatie.scx`, `recapitulatie_trezorerie`) | **nu** | **importantă**: se depune la trezorerie la fiecare plată de salarii (DOC-3) |
| **Statistica INS: S1 lunar, S1 trimestrial, S2/S3 anual** (câștiguri salariale, costul forței de muncă) | da (`rap_s1.scx`, `rap_s1_trim.scx`, `rap_cercetarestatistica_s1.scx`, `rap_cercetarestatistica_s2_cap1/cap2.scx`, cu ecrane de configurare) | **nu** (trecut la „Ce rămâne” în `docs/06`) | **importantă**: raportare obligatorie (Legea statisticii 226/2009, cu amenzi), lunară; un spital cu 1.100 de angajați e sigur în eșantion. Fără ea, contabila o face de mână în fiecare lună |
| **Monitorizarea cheltuielilor de personal / rapoartele pe articole bugetare** | da („Raport articole bugetare”, „… / secții”, „Detaliate sume angajați pe articole bugetare”, „Centralizator cheltuieli”, „Centralizator institut”, „Salarii nete – MS”, „Influențe financiare”) | **nu** (articolul bugetar există doar ca text pe rândurile notei contabile) | **importantă**: execuția bugetară și raportările lunare către ordonatorul principal (minister, DSP, consiliu județean) se fac pe articole și alineate (10.01.01, 10.01.05, 10.01.06, 10.01.17 …) |
| **L153** (situația veniturilor salariale ale personalului plătit din fonduri publice, la 30 septembrie; Legea 153/2017) | da (`expl153.scx`, export XML + „PDF inteligent”, nomenclatoare proprii) | **nu** | **importantă** dacă se mai cere (anuală, prin portalul ANAF); `docs/06` spune „de verificat” – de confirmat cu spitalul înainte de toamna 2027 |
| **M500** (raportarea personalului/cheltuielilor de personal ale instituțiilor publice) | da (`expm500.scx`) | **nu** | de confirmat dacă se mai cere și cât de des; dacă da, importantă |
| **Stat de funcții** (3 machete + varianta „diminuat 25%”) | da (`rap_statfunctii_m1/m2/m3.scx`) | **nu** | **importantă** pentru RUNOS (se aprobă anual și la fiecare modificare); programul nou are funcțiile și salariile pe gradații, dar nu posturile vacante/statul |
| **Cererea de recuperare din FNUASS + centralizatorul certificatelor** (OUG 158/2005, anexele la norme) | parțial: `exp_fnuass.scx` (anexele vechi 3A/A2/3B, depășite), `rap_cm.scx`, `rap_cm_sume.scx` (desfășurător pe feluri de concediu) | parțial: lista „Concediile medicale” cu partea spitalului și cea din FNUASS; **fără** cererea și centralizatorul în forma casei de sănătate, fără coloane pe feluri | **importantă**: din 2018 banii se recuperează numai pe cerere (termen 90 de zile); la zeci de certificate pe lună sunt sume mari. Nici vechiul nu avea forma actuală |
| **Adeverințe**: de venit (bancă), de salariat (medic de familie, creșă), de stagiu de cotizare pentru concedii medicale (la plecare), de vechime; documentul anual cu venitul și impozitul reținut (cerut de Codul fiscal la cererea angajatului) | parțial: „Istoric angajat – bancă” (`rap_istoricbanca.scx`: venit brut, net, tichete pe luni), „Centralizator salarii nete angajați”, „Centralizator 6 luni”; nicio adeverință propriu-zisă | **nu** (în fișă sunt doar fluturașii, lună cu lună; nimic pe mai multe luni) | **importantă ca muncă zilnică** (se cer săptămânal); pas înapoi față de istoricul pe luni al vechiului |
| **Rapoarte pe mai multe luni** (state de plată istoric, centralizator salarii istoric, fișa anuală a angajatului) | da (`rap_state_multilunar.scx`, `rap_centralizatorsalarii_istoric.scx`, `centralizator.scx`) | **nu** (recunoscut în `docs/16`, „Urmează”) | importantă (controale, adeverințe, pensii) |
| **Stat / fișier de bancă pentru avans, fluturași de avans** | da (`statavans.scx`, `fluturasiavans.scx`, `expbancaavans.scx`) | **nu** (BANCA-3) | importantă dacă spitalul plătește avans |
| **Lista burselor de rezidențiat** | da (`rap_burserezidentiat.scx`) | **nu** (BANCA-4) | importantă dacă se plătesc burse |
| **Lista celor cu CAS/CASS la salariul minim** | da (`rap_listaangajati_sumecascassunitatecalculatesalminim.scx`) | **nu** | minoră, dar ar ajuta exact la verificarea obligațiilor 458/459 (D112-2, D112-5) |
| **Rețineri pentru creditori** (liste/borderouri pe fiecare creditor, sindicat, CAR) | parțial (`retineri_sindicat_paul.scx`, `rap_rec_retineri.scx`) | parțial (centralizatorul reținerilor, pe feluri și pe sindicate) | minoră (întrebarea 41 deschisă) |
| **D205** | da (`expd205.scx`), ultima dată pentru 2015 | nu | **nu e necesară** pentru salarii (din 2016 sunt nominal în D112) – hotărârea din `docs/06` e corectă |
| **Fișe fiscale, export CAS, export șomaj** | da (`expffis.scx`, `expcas.scx`, `expsomaj.scx`) | nu | **nu mai sunt necesare** (înlocuite de D112 din 2011) |
| **D100, alte coduri** | doar 810 | doar 810 | corect pentru salarizare (D100-3) |
| **Revisal / REGES-Online** | **nu** | **nu** (doar pomenit ca sursă a vechimii) | în afara salarizării (ține de resurse umane), dar orice schimbare de salariu, funcție sau normă trebuie raportată acolo; cu REGES-Online obligatoriu din 2025–2026, un export al modificărilor (angajări, încetări, indexări) ar scuti munca dublă. De spus limpede spitalului că programul nu ține locul REGES |
| **Fișa fiscală anuală / D112 anuală** | – | – | nu există astfel de obligație |
| **Export de pontaj** | foaia de pontaj (`pontaj.scx`) | foaia colectivă de prezență, PDF și Excel (`FoaiePrezenta.cs`) | acoperit; lipsește doar **importul** pontajului dintr-un Excel completat de secții (de întrebat dacă îl vor) |
| **Planificarea concediilor, fișe de evaluare, al 13-lea salariu, listă indexări** | da | nu | minore / de întrebat (întrebarea 42 din `docs/10`: „care rapoarte se mai folosesc”) |

**Concluzie la capitolul 5:** D112, D100 (810), plata pe card, statul, fluturașii, recapitulația, nota și 13 liste există.
Lipsesc însă câteva lucruri pe care un spital public le face **în fiecare lună**: situația pentru trezorerie, statistica
S1, rapoartele pe articole bugetare, cererea de recuperare a concediilor medicale, adeverințele. Pentru rularea în paralel
(etapa 5) nu sunt o piedică; pentru renunțarea la programul vechi, da.

---

## 6. Rezumat pe gravitate

**Critică**
- D112-1: D112 a unei luni închise se reface din datele de acum; datele fără istoric (persoane în întreținere, pensionar,
  handicap, casă de sănătate, tip loc de muncă) pot bloca descărcarea sau schimba în tăcere declarația.

**Importante**
- D112-2 (timp parțial sub minim + concediu medical: 458 greșit/negativ), D112-3 (codurile 16, 17, 51, 91, 92 blochează
  luna), D112-4 (D_20a / recalcularea certificatelor în continuare), D112-5 (excepțiile de la baza minimă, motiv mereu 5),
  D112-6 (dataSf/dataAng la suspendări lungi – de confirmat), D112-7 (rectificativa: fără tip 2, fără luni dinaintea
  programului, bazată pe ultima descărcare), D112-8 (verificarea internă nu acoperă regulile ANAF), D112-10 (F2).
- D100-1 (suma lunii închise recalculată din datele de acum, inclusiv în nota contabilă).
- BANCA-1 (format BCR nevalidat, „ROL”), BANCA-2 (fără surse de finanțare), BANCA-3 (fără avans/prime separat), BANCA-4
  (bursa de rezidențiat nu apare nicăieri), BANCA-5 (numerar și rețineri către terți fără document).
- DOC-1 (fluturașii lunilor vechi dau eroare), DOC-2 (statul: coloane lipsă, rândul nu se închide), DOC-3 (situația pentru
  trezorerie), DOC-4 (fluturașul: sporuri, hrană, CM), DOC-5 (nota și recapitulația lunii închise nu sunt înghețate).
- Capitolul 5: S1/S2, articole bugetare, L153/M500, stat de funcții, cererea FNUASS, adeverințe, rapoarte pe mai multe luni.

**Minore**
- D112-9 (abaterile de schemă maschează orice valoare), D112-11, D100-2, BANCA-6, DOC-6, DOC-7, DOC-8.

## 7. Ce e solid (verificat prin citire)

- D112: un asigurat pe CNP cu B1 pe contract; totalurile angajatorului adunate din aceleași cifre ale asiguraților; CAM
  și CAS condiții rotunjite o dată pe total, cum cere ANAF; contractele suspendate declarate; prima zi neplătită de CM
  tratată; verificarea CUI; schema inclusă în program; fișierul trece de DUKIntegrator pe calculatorul de audit (și D100).
- Fiecare abatere de la schema XSD are temei în structura ANAF (verificat câmp cu câmp).
- D100: număr de evidență corect (testat pe exemplul ANAF), o singură rotunjire, fără câmpurile scoase din schemă.
- Plata pe card: adunare pe CNP, IBAN verificat mod 97, banca din IBAN, nimic pierdut în tăcere, total = stat (testat).
- Documentele citesc aceleași rezultate păstrate; împărțirea contribuțiilor pe contracte e exactă; nota verifică „fiecare
  sumă o dată”; testul „spital gol” leagă stat–recapitulație–notă–D112–liste cu cifre socotite de mână.
- Importul istoricului pune corect CAS = `SUMA5`, CASS = `SUMA7` (verificat în `fispers.scx.txt:1981, 9658, 9802`).

## 8. Ce ar trebui rulat pentru bănuieli (în ordinea folosului)

1. **Lună închisă + schimbare în fișă** (D112-1, D100-1, DOC-5): închideți luna în testul „spital gol”; adăugați unui
   angajat o persoană în întreținere, altuia bifa „pensionar”, altuia un grad de handicap, altuia altă sursă de finanțare;
   cereți din nou D112 (rezumat și fișier), D100, nota contabilă și recapitulația lunii închise și comparați cu cele de
   dinainte.
2. **Timp parțial sub minim + certificat medical** (D112-2): contract de 4 ore cu 2.000 lei, 12 zile lucrate + 10 zile CM;
   verificați B4_8D, obligația 458 și treceți fișierul prin DUKIntegrator.
3. **Certificat cu codul 91 sau 51** (D112-3): introduceți-l, calculați luna, încercați închiderea; apoi (după corectarea
   listei) DUKIntegrator.
4. **Certificat în continuare peste lună** (D112-4): 5 zile cod 01 la sfârșitul lunii M, 10 zile în M+1; ce procent
   primesc zilele și ce scrie D_20a.
5. **Fluturașul unei luni din programul vechi** (DOC-1) pe spitalul `dezvoltare`.
6. **Fișier BCR de probă** încărcat de spital în aplicația băncii (BANCA-1).
7. **Setarea „hrana intră în venitul brut” pe Nu** (DOC-6): recapitulația și nota.
8. **Medic pensionar cu 2 ore pe zi** (D112-5): ce plătește spitalul (458/459) și ce `motivExc` iese.
9. O **D112 acceptată de ANAF** a spitalului (o lună din 2026) comparată cu cea a programului nou – singurul martor
   independent; testul golden compară doar cu programul vechi.

Observație în afara temei (pentru cine verifică motorul): în `CalculSalariu.GarziSiBrut.cs:135-137` suma `SumCmp1802` se
adună la **fiecare** sub-perioadă a lunii (nu doar la prima), după formula din FoxPro (`fispers.scx.txt:9496-9512`, unde nu e limpede dacă rândurile de după primul au suma completată); la o schimbare
de salariu în timpul lunii ar intra de două ori în venitul brut, ca gărzile din greșeala cunoscută. **PISTĂ.**
