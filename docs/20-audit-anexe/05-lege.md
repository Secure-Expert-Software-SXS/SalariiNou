# 05 – Valorile legale din program față de legea din 2026 (audit independent)

Data auditului: 14 decembrie 2026. Proiectul a fost doar citit (nimic modificat, nimic construit sau rulat).

**Cum s-a lucrat.** Valorile au fost luate din șablonul național și din motorul de calcul și comparate cu legea
căutată pe internet. Verificarea a fost întreruptă de trei ori de limita de utilizare; două din cele patru cercetări
paralele (concedii medicale; salarizarea în sănătate) nu s-au mai putut termina, așa că acolo am verificat eu punctual
ce contează mai mult la bani. Fiecare rând spune de unde vine informația:

- **[S]** = citit de mine în textul actului (PDF-ul ANAF / Ministerul Sănătății) sau pe pagina oficială;
- **[S2]** = citit într-o sursă secundară serioasă (site de legislație, presă de specialitate, casă de sănătate);
- **[R]** = doar rezumatul unei căutări (titluri și fragmente), fără pagina deschisă;
- **[M]** = din memoria mea, **neverificat** acum.

Legendă verdict: **corect** / **greșit** / **lipsește** / **nu am putut verifica** / **întrebare pentru specialist**.
Prescurtări: `sablon` = `src/Salarii.Date/Sabloane/sablon-national.json`; `Contributii` =
`src/Salarii.Calcul/CalculSalariu.Contributii.cs`; `CM` = `src/Salarii.Calcul/CalculSalariu.ConcediiMedicale.cs`;
`Fiscale` = `src/Salarii.Calcul/IntrariFiscale.cs`; `Setari` = `src/Salarii.Domeniu/SetariSpital.cs`;
`OUG89` = https://static.anaf.ro/static/10/Anaf/legislatie/OUG_89_2025.pdf (OUG 89/2025, M.Of. 1203/24.12.2025).

## 1. Tabelul valorilor

### 1.1 Salarii de referință, suma netaxabilă

| Valoare | Unde în proiect | Ce spune legea | Sursă | Verdict |
|---|---|---|---|---|
| Salariul minim 4.050 lei până la 30.06.2026 | `sablon` r. 13 | HG 1506/2024 (din 01.01.2025); preambulul OUG 89/2025: „menţinerea nivelului salariului minim … în perioada 1 ianuarie – 30 iunie 2026, la nivelul de 4.050 lei” | `OUG89` [S] | **corect** |
| Salariul minim 4.325 lei de la 01.07.2026 | `sablon` r. 14 | HG 146/2026 (adoptată 12.03.2026, M.Of. 13.03.2026): „4.325 lei lunar, pentru un program normal de lucru în medie de 166,667 ore pe lună” | https://startupcafe.ro/salariu-minim-2026-in-monitorul-oficial-hg-146-96219 [S2] | **corect** |
| Salariul minim pentru studii superioare = cel general | `sablon` r. 15–16 | nivelul separat (2.350 lei) a existat doar în 2019–2021 | https://folositor.ro/ghid/salariul-minim-istoric [S2]/[M] | corect |
| Salariul minim de la 01.01.2027 | `sablon`: rândul de 4.325 nu are sfârșit, deci se aplică și în 2027 | La 11–13 dec. 2026 nu exista HG pentru 2027; ministrul muncii (24.10.2026): „La 1 ianuarie 2027, salariul minim va fi cel care este acum în plată, 4.325 brut”; scenarii neaprobate 4.593 / 4.884 / 5.079 | https://www.undelucram.ro/ro/cumlucram/salariul-minim-2027-ramane-4325-lei-ce-urmeaza-2507 ; https://www.avocatnet.ro/articol_72953/ [S2] | **corect azi**; de urmărit M.Of. până la calculul lui ianuarie 2027 |
| Istoricul salariului minim înainte de 2026 | `sablon`: nu există; importul aduce doar luna curentă (`src/Salarii.Import/ImportEntitati.cs` r. 237–256) | 1.450 (01.02.2017), 1.900 (2018), 2.080 (2019), 2.230 (2020), 2.300 (2021), 2.550 (2022), 3.000 (01.01.2023), 3.300 (01.10.2023), 3.700 (01.07.2024), 4.050 (01.01.2025) | https://folositor.ro/ghid/salariul-minim-istoric [S2] | **lipsește** (constatarea 1) |
| Suma netaxabilă 300 lei / plafon 4.300, 01.01–30.06.2026 | `sablon` r. 70–72 | OUG 89/2025 art. III alin. (1): „pentru suma de 300 lei/lună … aferente perioadei 1 ianuarie – 30 iunie 2026 … nu depăşeşte nivelul de 4.300 lei inclusiv” | `OUG89` [S] | **corect** |
| Suma netaxabilă 200 lei / plafon 4.600, 01.07–31.12.2026 | `sablon` r. 73–75 | același alineat: „200 lei/lună … 1 iulie – 31 decembrie 2026 … 4.600 lei inclusiv” | `OUG89` [S] | **corect** |
| Plafonul se compară fără tichete, vouchere, indemnizația de hrană | `sablon` r. 72, 75; `Contributii` r. 369–377 | art. III alin. (1) lit. b): „fără a include contravaloarea tichetelor de masă, voucherelor de vacanţă, respectiv indemnizaţia de hrană” | `OUG89` [S] | **corect** |
| Condiții: contract de muncă, normă întreagă, funcția de bază, salariu de bază **egal** cu minimul | `Contributii` r. 26, 378–379 | art. III alin. (1) și lit. a) | `OUG89` [S] | **corect** |
| Scutită de impozit, CAS, CASS **și CAM** | `Contributii` r. 27–29, 68–79, 126, 196 | derogare de la „art. 78, art. 139 alin. (1), art. 140, art. 157 alin. (1) şi ale art. 220^4 alin. (1)” | `OUG89` [S] | **corect** |
| Baza minimă CAS/CASS la timp parțial = minim − 300 / − 200 (3.750, apoi 4.125 lei) | `Contributii` r. 51–57 | art. III alin. (5) lit. a), b) | `OUG89` [S] | **corect** |
| Proporționarea cu zilele (lucrate + CO + evenimente + **concediu medical**) | `Contributii` r. 383–385 | alin. (4): se diminuează după perioada cu salariu minim, data angajării, „fracţia din lună pentru care se determină veniturile din salarii”, data încetării; zilele de concediu medical nu sunt numite | `OUG89` [S] | **întrebare pentru specialist** (Î1) |
| Alin. (2): fără scutire dacă salariul de bază a fost micșorat după 24.12.2025 | nu există în program | art. III alin. (2) | `OUG89` [S] | lipsește (minor) |
| Suma netaxabilă 2025: 300 / 4.300, fără hrană | `sablon` r. 65–67 | OUG 156/2024 art. LXVI | https://static.anaf.ro/static/10/Anaf/legislatie/OUG_156_2024.pdf [S, citit de cercetarea paralelă] | **corect** |
| Suma netaxabilă 2024: 200 / 4.000 (ian.–iun.), 300 / 4.000 (iul.–dec.) | `sablon` r. 58–62 | OUG 115/2023 art. LXXIII (200 lei, 4.000); OUG 59/2024 art. II (300 lei din veniturile lunii iulie 2024, plafon neschimbat) | https://static.anaf.ro/static/10/Anaf/legislatie/OUG_115_2023.pdf ; https://static.anaf.ro/static/10/Anaf/legislatie/OUG_59_2024.pdf [S, cercetarea paralelă] | **corect** (sume, plafon); „fără norma de hrană” din iulie 2024 (`sablon` r. 62) – nu am putut verifica |
| Suma netaxabilă 2023: 200 lei / 4.000 | `sablon`: **lipsește** (primul rând e 2024) | OUG 168/2022 art. XXXVII | https://static.anaf.ro/static/10/Anaf/legislatie/OUG_168_2022.pdf [S, cercetarea paralelă] | **lipsește** (ține de constatarea 1) |
| Suma netaxabilă din 01.01.2027 | `sablon`: toate rândurile se termină la 31.12.2026 → din ianuarie 2027 programul nu mai aplică nimic, iar baza minimă revine la salariul minim întreg | art. III alin. (6): „se aplică veniturilor aferente lunilor ianuarie – decembrie 2026 inclusiv”; niciun act de prelungire găsit până la 13.12.2026 | `OUG89` [S]; https://startupcafe.ro/salariul-minim-2027-cat-vor-pierde-firmele-si-angajatii-daca-scutirea-de-taxe-pe-cei-200-lei-nu-va-fi-prelungita-111398 [R] | **corect azi**; de urmărit |
| Câștigul salarial mediu brut 8.620 lei până la 31.03.2026 | `sablon` r. 19 | legea BASS pe 2025 (M.Of. 119/10.02.2025): 8.620 lei, până la intrarea în vigoare a legii pe 2026 | https://alba24.ro/noi-valori-pentru-pensii-si-contributii-in-2026-creste-ajutorul-de-deces-si-salariul-minim-anuntul-casei-nationale-de-pensii-1132952.html [S2] | **corect** |
| Câștigul salarial mediu brut 9.192 lei de la 01.04.2026 | `sablon` r. 20 | Legea 44/2026 (M.Of. 243/27.03.2026); CNPP: „Începând cu data de 30 martie 2026 … este de 9.192 lei”. Structura D112 a ANAF: 8.620 pentru 01–03.2026, 9.192 pentru 04–12.2026 | idem [S2]; https://www.senat.ro/PAGINI/Buget/2026/BASS/Expunere%20motive%20Lege%20Bass%202026%20pentru%20Parlament.pdf [R] | **corect** (pentru calcul lunar, din aprilie). Neverificat: dacă rectificarea BASS (OUG 42/2026, 30.10.2026) a schimbat cifra |
| Unde se folosește salariul mediu | `Contributii` r. 86, 134 (plafonarea bazei CAS/CASS, implicit oprită); `src/Salarii.Calcul/CalculSalariu.OreSiConcedii.cs` r. 179–181 (zile libere pentru copii, școala online) | la salarii nu există plafon al bazei CAS/CASS | https://www.noulcodfiscal.ro/titlu-5/capitol-2/articol-146.html [S2] | corect; practic nu schimbă nimic în 2026 |

### 1.2 Contribuții, impozit, deducere

| Valoare | Unde în proiect | Ce spune legea | Sursă | Verdict |
|---|---|---|---|---|
| CAS 25%; CAS angajator 4% / 8% | `sablon` r. 21, 30–31 | Cod fiscal art. 138 lit. a), b), c) | https://www.noulcodfiscal.ro/ (art. 138) [S2] | **corect** |
| CASS 10% | `sablon` r. 22 | Cod fiscal art. 156 | [M] | corect (din memorie) |
| CAM 2,25% | `sablon` r. 27 | Cod fiscal art. 220^3 | noulcodfiscal.ro [S2] | **corect** |
| Impozit 10% | `sablon` r. 87 | Cod fiscal art. 78 | noulcodfiscal.ro [S2] | **corect** |
| Șomaj angajat 0% | `sablon` r. 24 | desființat din 2018 | [M] | corect |
| CAM se datorează pe concediul medical plătit de unitate, nu pe cel din FNUASS | `src/Salarii.Calcul/CalculSalariu.GarziSiBrut.cs` r. 161 (`bazaCam = venitBrut1 + CM.Unitate`) | art. 220^5: nu se datorează „pentru prestaţiile suportate din … Fondul naţional unic de asigurări sociale de sănătate” | https://www.noulcodfiscal.ro/titlu-5/capitol-9/articol-220-5.html [S2] | **corect** |
| Indemnizația de hrană: impozit, CAS, CASS, CAM | `Setari` r. 144–147 (implicit: intră în venitul brut și în baza CAM); `Contributii` r. 79, 126 | Cod fiscal art. 76 alin. (3), art. 139 alin. (1), art. 157 alin. (1), art. 220^4 alin. (1) lit. l) o numesc expres („indemnizaţia de hrană … acordate potrivit prevederilor Legii-cadru nr. 153/2017”) → toate patru se datorează (347 lei brut ≈ 203 lei net) | https://www.noulcodfiscal.ro/titlu-5/capitol-9/articol-220-4.html [S2] | **corect** în program. Atenție: răspunsul specialistului din `docs/10-intrebari-pentru-specialist.md` pct. 4 („nu în CAS, CASS”) nu corespunde nici legii, nici programului – de lămurit ce a vrut să spună |
| CASS pe tichete de masă și vouchere de vacanță: setarea implicită „Nu” | `Setari` r. 154 (`CassPeTichete` = „0”); șablonul nu o schimbă | art. 157 alin. (1) cuprinde „valoarea nominală a tichetelor cadou, a tichetelor de masă şi a voucherelor de vacanţă” (din 01.01.2024); CAS nu | https://www.noulcodfiscal.ro/titlu-5/capitol-3/articol-157.html [S2] | **greșit** ca valoare implicită (constatarea 9) |
| Deducerea de bază: 20/25/30/35/45% din salariul minim, −0,5 puncte la fiecare 50 lei, până la minim + 2.000; doar la funcția de bază; salariul minim al lunii | `sablon` r. 41–48; `Contributii` r. 394–429 | Cod fiscal art. 77 | https://www.noulcodfiscal.ro/titlu-4/capitol-3/articol-77.html [S2] | **corect** |
| +15% din minim sub 26 de ani (venit ≤ minim + 2.000) | `sablon` r. 49–50; `Contributii` r. 431–435 | art. 77 | idem [S2] | **corect** |
| +100 lei pentru fiecare copil sub 18 ani la școală (unui părinte, indiferent de venit) | `sablon` r. 51–52; `Contributii` r. 436–437 | art. 77 | idem [S2] | **corect** |
| Venitul brut pentru treapta deducerii cuprinde indemnizația de hrană | `Contributii` r. 168 | art. 77 vorbește de „venit lunar brut” din salarii; hrana e venit salarial (art. 76 alin. 3) – deducție, nu text expres | idem [S2] | probabil corect; rămâne întrebarea 36 din docs/10 |
| Trunchierea deducerii la leu | `Contributii` r. 429, 434 | legea nu dă regulă de rotunjire a sumei | [S2: nicio regulă găsită] | nu am putut verifica (confirmat doar de specialist) |
| Deducerea înainte de 2023 | `Contributii` r. 398–400: eroare | altă grilă | [M] | **lipsește** (constatarea 1) |
| Scutire de impozit pentru handicap grav / accentuat | `sablon` r. 197–199 | Cod fiscal art. 60 pct. 1, în vigoare în 2026 | https://www.noulcodfiscal.ro/titlu-4/capitol-1/articol-60.html [S2] | **corect** |
| Baza minimă CAS/CASS la timp parțial, cine o suportă | `Contributii` r. 97–114, 143–160 | art. 146 alin. (5^6): contribuția nu poate fi mai mică decât cea la salariul minim „corespunzător numărului zilelor lucrătoare din luna în care contractul a fost activ”; (5^9): „diferenţa se suportă de către angajator”; art. 168 alin. (6^1) la fel pentru CASS | https://www.noulcodfiscal.ro/titlu-5/capitol-2/articol-146.html [S2] | **corect** ca principiu |
| Excepțiile de la baza minimă (art. 146 alin. 5^7): elevi/studenți până la 26 de ani; ucenici până la 18; persoane cu dizabilități sau cu drept legal de a lucra sub 8 ore; pensionari pentru limită de vârstă (cu excepțiile lor); mai multe contracte cu baza cumulată ≥ salariul minim | în motor: doar gradul de handicap (`ScutitCas`, `sablon` r. 197–199) și o bifă pusă de om (`VenitBrutDepasesteMinim`, `src/Salarii.Domeniu/Personal.cs` r. 97–98). `Pensionar` există (`Personal.cs` r. 36) dar nu oprește baza minimă (`Contributii` r. 71 îl folosește doar la șomaj) | idem | idem [S2] | **parțial lipsește** (constatarea 12) |
| Cotizația de sindicat deductibilă doar la funcția de bază | `Contributii` r. 185–188 | art. 78 alin. (2) lit. a) pct. (ii) | https://www.noulcodfiscal.ro/titlu-4/capitol-3/articol-78.html [S2] | **corect** |

### 1.3 Concedii medicale

| Valoare | Unde în proiect | Ce spune legea | Sursă | Verdict |
|---|---|---|---|---|
| Cod 01: 55% (până la 7 zile), 65% (8–14), 75% (de la 15), din 01.08.2025 | `sablon` r. 188–192 | Legea 141/2025; OUG 158/2005 art. 17 alin. (1) | https://www.puterea.ro/?p=588409 [S2]; digi24/CNAS [R] | **corect** |
| Zilele se cumulează pe episod (inițial + continuări) | `src/Salarii.Calcul/IndemnizatieConcediuMedical.cs` r. 95–107 | „în funcţie de totalul zilelor de concediu acordate pentru fiecare episod de boală” | documentația unui program de salarizare [R] | corect (principiu) |
| Recalcularea certificatelor deja plătite când episodul trece de 7 / 14 zile în luna următoare (din 01.07.2026) | **nu există** (docs/10 pct. 16) | OUG 89/2025 art. VII → OUG 158/2005 art. 17 alin. (1^2): „diferenţele de indemnizaţii … rezultate ca urmare a recalculării şi aferente lunii anterioare … se includ în veniturile lunii în care sunt determinate şi se declară în [D112] aferentă aceleiaşi luni”; în vigoare de la 1 iulie 2026 (art. VIII alin. 2), și pentru episoadele începute înainte | `OUG89` [S] | **lipsește** (constatarea 4) |
| Prima zi neplătită: 01.02.2026 – 31.12.2027 | `sablon` r. 311–312 | OUG 91/2025 art. II alin. (1): „Pentru certificatele de concediu medical eliberate în perioada 1 februarie 2026 – 31 decembrie 2027, indemnizațiile … se calculează și se plătesc prin diminuarea cu o zi a zilelor suportate din bugetul [FNUASS]”; alin. (2): perioada rămâne stagiu de asigurare | https://ms.ro/media/documents/OUG_masuri__sanatate_29.12.2025_ora_14_site_ZS0MxHA.pdf [S – textul publicat de minister; forma din M.Of. necitită] | **corect** (perioada) |
| Regula se aplică după **data eliberării** certificatului | `CM` r. 55–56: după **luna de calcul** | „certificatele … eliberate în perioada…” | idem [S] | **greșit la margini** (constatarea 6) |
| Care zi nu se plătește: programul sare **prima zi calendaristică** (`deLa + 1`) | `CM` r. 74 | Normele (Ordinul MS/CNAS 506/1.030/2026, M.Of. 507/19.06.2026, art. 78^4): „Ci = Mzbci × procent × (NZLCM – 1)”, unde NZLCM – 1 = „numărul de zile lucrătoare din concediul medical minus prima zi lucrătoare”. Presa generală scrie „prima zi calendaristică”; sursele se contrazic | https://www.contzilla.ro/norme-la-oug-158-2005-privind-concediile-medicale-2026/ ; https://contabilul.manager.ro/a/30075/concediile-medicale-in-2026-reguli-de-calcul-declararea-in-d112-si-monografia-contabila.html [S2]; contra: https://www.puterea.ro/?p=588409 | **probabil greșit** când certificatul începe sâmbăta, duminica sau de sărbătoare (constatarea 5a) |
| După ziua neplătită: unitatea plătește zilele 2–6, casa din a 7-a; la indemnizațiile plătite integral de casă, din ziua a 2-a | `CM` r. 107–133 (numărătoarea zilelor unității pornește din ziua a 2-a) | „din ziua a 2-a până inclusiv ziua a 6-a de incapacitate temporară de muncă”; „Din a șaptea zi … [FNUASS]” | contabilul.manager.ro (08.06.2026); puterea.ro (02.12.2026) [S2] | **corect** |
| Excepții de la neplata primei zile: în șablon doar 07, 08, 15 (+ motiv ales de om) | `sablon` r. 140, 141, 148; `CM` r. 72–74 | Legea 64/2026 (M.Of. 15.05.2026) și normele: de la 1 iunie 2026 nu se taie la maternitate, risc maternal, **îngrijirea pacientului oncologic** (OUG 158/2005 art. 2 alin. 1 lit. c, d^1, e), la bolnavii internați și la cei din programele naționale (certificate pe codurile 12, 13, 14); din 18 mai 2026 tăierea se face **o singură dată pe episod**. Bolile profesionale / accidentele de muncă (Legea 346/2002) nu intră sub OUG 91/2025. Între 1 februarie și 31 mai 2026 era exceptat doar codul 51 [R] | https://www.contzilla.ro/casa-de-sanatate-cluj-modificari-valabile-incepand-cu-1-iunie-2026-privind-plata-indemnizatiilor-aferente-concediilor-medicale/ ; contabilul.manager.ro ; https://www.fiscalitatea.ro/prima-zi-de-concediu-medical-pentru-boli-profesionale-se-plateste-24746/ [S2] | **parțial greșit** (constatarea 5b) |
| Indemnizații neimpozabile: programul scoate din baza impozitului doar codul 08 | `Contributii` r. 35–38, 189 | Cod fiscal art. 62 lit. c): neimpozabile „indemnizaţiile pentru: risc maternal, maternitate, creşterea copilului şi îngrijirea copilului bolnav, îngrijirea pacientului cu afecţiuni oncologice, potrivit legii” | https://www.noulcodfiscal.ro/titlu-4/capitol-1/articol-62.html [S2] | **greșit** pentru codurile 09, 91, 15 și 17 (constatarea 3) |
| CASS pe indemnizații: de la 12.04.2024 doar 01, 07, 10 | `Fiscale` r. 123–129 (în cod) | „codurile pentru care se datorează CASS, respectiv codurile 01, 07 și 10” (iunie 2026); la accidente de muncă / boli profesionale indemnizațiile nu sunt supuse CASS (art. 155 alin. 1 lit. i) | contabilul.manager.ro [S2]; CNAS/digi24 [R] | **corect** pentru 2026; regulă scrisă în cod (constatarea 2) |
| Fără CAS la 02, 03, 04 | `Contributii` r. 323 | Legea 346/2002 | [M] | corect (din memorie) |
| Codurile 16, 17, 92 | **lipsesc** din `sablon` r. 133–151; partea de D112 le cunoaște (`src/Salarii.Calcul/D112/CalculD112.Angajator.cs` r. 149, 159; `VerificareD112.cs` r. 208, 345) | codul 17 (îngrijirea pacientului oncologic) e folosit expres de Legea 64/2026 și de art. 62 lit. c) | vezi mai sus | **lipsește** (constatarea 7) |
| Cod 04 (boală profesională): 100% în primele 31 de zile plătite de unitate, apoi 80% | `sablon` r. 163–164 | Legea 346/2002: 80% din baza de calcul; „Angajatorul – primele 3 zile; Asigurătorul – din a 4-a zi” (nota CNPP) | https://legislatie.just.ro/Public/DetaliiDocument/36905 ; nota CNPP [R] | **probabil greșit** (constatarea 8); specialistul a confirmat șablonul → Î7 |
| Cod 02: 80% (șablon), specialistul spune 100% | `sablon` r. 159–160 | Legea 346/2002: 80%; 100% doar la urgențe medico-chirurgicale | https://www.puterea.ro/?p=588409 [S2] | șablonul pare corect; întrebarea 37 din docs/10 rămâne |
| Cod 51 (izolare): plătit integral de unitate | `sablon` r. 181 | angajatorul plătește zilele 2–6, „excepție: certificatele pentru persoanele izolate potrivit Legii nr. 136/2020” (integral din FNUASS) | contabilul.manager.ro [S2] | **probabil greșit** (plătitorul); specialistul a spus „unitatea” → Î7 |
| Cod 07 (carantină): 100%, integral din FNUASS, scutit de neplata primei zile | `sablon` r. 140, 169 | integral din FNUASS – da; 100% din 21.07.2020 (dedus din regula tranzitorie „certificatele dinainte de 21 iulie 2020: 75%”); scutirea de prima zi – nicio sursă | https://www.fiscalitatea.ro/indemnizatia-pentru-carantina-conditii-de-acordare-precizarile-cnas-20106/ [R] | procent probabil corect; scutirea – **nu am putut verifica** (Î3) |
| Cod 05, 06, 12, 14: 100%; cod 13: 75% | `sablon` r. 165–168, 174–179 | 100% la urgențe, infectocontagioase grupa A, tuberculoză, neoplazii, SIDA; cardiovascularele rămân la 75% | puterea.ro [S2]; CNAS/digi24 [R] | **corect** |
| Cod 08: 85% (126 de zile); 09 și 91: 85%; 15: 75% | `sablon` r. 170, 171, 180, 182 | 85% maternitate și copil bolnav; risc maternal 75% [M] (o sursă de presă îl pune tot la 85%) | puterea.ro [S2], [M] | 08, 09, 91 corect; 15 – nu am putut verifica |
| Cod 06: primele 5 zile unitatea | `sablon` r. 167–168 | confirmat de specialist; legea necitită | – | nu am putut verifica |
| Baza: 6 luni, plafon 12 salarii minime pe lună | `IndemnizatieConcediuMedical.cs` r. 53, 87 | plafon lunar de 12 salarii minime brute | puterea.ro [S2] | **corect**; cifra 12 e în cod |

### 1.4 Sărbători legale

| Valoare | Unde | Ce spune legea | Sursă | Verdict |
|---|---|---|---|---|
| Lista celor 17 zile și anul din care se aplică 6–7 ian. (2024), 24 ian. (2017), Vinerea Mare (2018), 1 iunie (2017) | `src/Salarii.Date/Sabloane/SablonNational.cs` r. 141–176 | Codul muncii art. 139; Legea 52/2023, 176/2016, 64/2018, 220/2016 | https://www.rubinian.com/codul-muncii-titlul-3-capitolul-2-sectiunea-3-articolul-139 (actualizat 13.12.2026) [S2] | **corect** |
| Zile noi în 2025–2026 | – | niciuna; 24 decembrie e doar proiect depus la Senat (nov. 2026) | https://e-juridic.manager.ro/articole/ajunul-craciunului-zi-libera-legala-ce-se-schimba-pentru-angajati-30591.html [S2] | **corect**; de urmărit proiectul |
| Paște 12.04.2026 și 02.05.2027; Vinerea Mare 10.04.2026 / 30.04.2027; Rusalii 31.05–01.06.2026 / 20–21.06.2027 | algoritmul din r. 179–191 (refăcut de mână) | aceleași date | https://www.digi24.ro/magazin/timp-liber/zile-libere-legale-in-2027-perioadele-in-care-angajatii-pot-avea-cele-mai-lungi-minivacante-3883455 [S2] + calcul propriu | **corect** |
| Anul de început pentru 30 nov. (2012), 15 aug. și a doua zi de Rusalii (2009) | nu e în cod: se aplică oricărui an | Legea 147/2012; Legea 202/2008 [M] | rubinian.com [S2] | minor (calendarul pornește din anul dinaintea șablonului) |
| Zilele libere date prin hotărâre de guvern (punți) | nu sunt în șablon; spitalul le marchează la „Zile libere” | pentru 2027 există doar proiect (8 ian., 31 mai, 29 nov.) | https://www.undelucram.ro/ro/cumlucram/zile-libere-bugetari-2027-punti-ore-recuperate-2545 [S2] | corect ca abordare |

### 1.5 Salarizarea în sănătate

| Valoare | Unde | Ce spune legea | Sursă | Verdict |
|---|---|---|---|---|
| Indemnizația de hrană 347 lei / lună | `sablon` r. 306 | 347 lei lunar | https://www.edupedu.ro/oficial-indemnizatia-de-hrana-va-fi-acordata-doar-angajatilor-cu-salarii-de-6-000-lei-net-sau-mai-mici-si-ramane-plafonata-la-347-de-lei-pe-luna/ [R] | **corect** |
| Prag: salariu net de cel mult 6.000 lei | `sablon` r. 307 | Legea 141/2025: din ianuarie 2026 „până la 6.000 lei net inclusiv” (în 2025: 8.000) | idem [R] | **corect**; valoarea implicită din cod a rămas 8.000 (`Setari` r. 148; `src/Salarii.Calcul/ParametriLuna.cs` r. 121) – constatarea 13 |
| Ce net se compară cu 6.000 | `Contributii` r. 271–281: netul **cu** indemnizația de hrană inclusă | în învățământ (Ordinul 3.185/06.02.2026): „salariu lunar net format din drepturile salariale aferente funcției de bază, **altele decât indemnizația de hrană**”; pentru sănătate nu am găsit textul | https://www.edupedu.ro/din-ianuarie-indemnizatia-de-hrana-este-acordata-doar-angajatilor-cu-salarii-de-6-000-lei-net-sau-mai-mici-potrivit-legii-bolojan-valoarea-indemnizatiei-ramane-plafonata-la-347-de-lei-pe-luna-apl/ [R] | **întrebare pentru specialist** (Î4, constatarea 10) |
| Indemnizația de doctorat: plafon 500 lei, 24.02.2026 – 31.12.2026 | `sablon` r. 313–315 | OUG 7/2026 (adoptată 24.02.2026, M.Of. 25.02.2026), art. LIV: „în anul 2026 … 500 lei brut lunar”, de la intrarea în vigoare | https://www.edupedu.ro/oficial-sporul-de-doctorat-este-redus-la-500-lei-brut-pe-luna-doar-in-anul-2026-suma-inseamna-aproximativ-293-lei-net/ [R] | suma și sfârșitul **corecte**; începutul: 24.02 în șablon, publicarea e din 25.02 – de verificat (constatarea 11) |
| Bursa rezidenților 670 lei, plafon 7.100 lei | `sablon` r. 316–317 | confirmat doar de specialist | – | nu am putut verifica |
| Baza gărzilor și a orelor de noapte / suplimentare / duble = salariul din martie 2018 | `sablon` r. 219–221, 308–310 | presa din 2026: gărzile se calculează încă la salariile din 2018; o sursă spune **ianuarie 2018** pentru gărzi și sporurile de tură / weekend și **martie 2018** pentru sporul de condiții; ministrul a propus plata după salariile din 2026 (doar propunere) | https://buttondown.com/monitorulsas/archive/monitor-sas-2025-002-sporuri-inghetate-anual ; https://financiarul.ro/finante-personale/ministrul-sanatatii-propune-plata-garzilor-medicilor-dupa-salariile-din-2026-nu-din-2018/ [R] | **nu am putut verifica** – risc mare (constatarea 14, Î5) |
| Procentele gărzilor 100 / 125 / 150% | `sablon` r. 219–221 | Legea 153/2017 anexa II cap. II art. 3: tarif orar + spor de până la 75% (zile lucrătoare) / până la 100% (repaus, sărbători) [M] | – | **nu am putut verifica** (Î5) |
| Ore suplimentare 175 / 200 / 250% | `src/Salarii.Calcul/CalculSalariu.OreSiConcedii.cs` r. 88–90 (în cod) | Codul muncii art. 123, 142: spor minim 75%, respectiv 100% [M]; în sectorul public, compensare cu timp liber | https://legislatie.just.ro/Public/DetaliiDocumentAfis/260027 [S2, parțial] | nu am putut verifica; 250% fără temei cunoscut |
| Spor de noapte 25% | `sablon` r. 33 | Codul muncii art. 126 lit. b): „spor … de 25% din salariul de bază”; Legea 153/2017 art. 20 [M] | idem [S2] | **corect** |
| Sumele OUG 63/2023 (500 / 1.000 / 250 / 500 / 500 / 500 / 100 pe zi, cel mult 300) | `src/Salarii.Calcul/ParametriLuna.cs` r. 36–46 (în cod, fără perioadă) | necitit | – | nu am putut verifica |
| Gradații (3, 5, 10, 15, 20 de ani) | `sablon` r. 92–99 | Legea 153/2017 art. 10 [M] | – | corect (din memorie) |
| Vouchere de vacanță 2026 | fără valoare în program | necitit | – | nu am putut verifica |
| Ore medii lunare pentru gărzi (169,33 la 8 ore …) | `sablon` r. 224–231 | în 2026 media e 166,667 ore (HG 146/2026) | startupcafe.ro [S2] | învechit, dar nefolosit de tipurile de gardă din șablon (minor) |

### 1.6 Fond handicap, popriri, declarații

| Valoare | Unde | Ce spune legea | Sursă | Verdict |
|---|---|---|---|---|
| Cel puțin 50 de angajați, 4%, salariul minim × locurile neocupate | `sablon` r. 80–82; `src/Salarii.Calcul/FondHandicap.cs` | Legea 448/2006 art. 78 alin. (2): „care au cel puţin 50 de angajaţi … cel puţin 4%”; alin. (3) lit. a): „salariul de bază minim brut pe ţară garantat în plată înmulţit cu numărul de locuri de muncă în care nu au angajat persoane cu handicap”; spitalele publice sunt cuprinse | https://legislatie.just.ro/Public/DetaliiDocument/77815 [S, cercetarea paralelă] | **corect** |
| Varianta b): cel puțin 50% plătit, restul cumpărături de la unități protejate | nu există în program | art. 78 alin. (3) lit. b), în vigoare | idem [S] | lipsește (opțiune a spitalului; de întrebat dacă o folosește) |
| Numărul mediu: zile calendaristice, proporțional cu norma, fără suspendați și concedii fără plată, zilele libere iau efectivul zilei lucrătoare dinainte; 4% cu două zecimale | `FondHandicap.cs` r. 61–119, 134 | Ordinul ANPDPD 1001/2022 art. 3 alin. (2), (3), art. 4: „În efectivele zilnice nu se includ salariaţii aflaţi în concediu fără plată … şi nici cei ale căror contracte individuale de muncă sunt suspendate”; „un număr care are o valoare zecimală din două cifre” | https://static.anaf.ro/static/10/Anaf/legislatie/O_1001_2022.pdf [R] | **corect**; concediul medical nu e numit în ordin (întrebarea 44 din docs/10 rămâne) |
| Limitele popririi | **nu există** niciun parametru și nicio verificare (`Contributii` r. 541–571) | Cod procedură civilă art. 729: „până la jumătate din venitul lunar net” pentru întreținere / alocații; „până la o treime” pentru alte datorii; mai multe urmăriri – cel mult jumătate; venit sub salariul minim net – doar partea peste jumătate din el. Codul muncii art. 169 alin. (4): „Reţinerile din salariu cumulate nu pot depăşi în fiecare lună jumătate din salariul net” | https://legeaz.net/noul-cod-de-procedura-civila/art-728 ; https://legislatie.just.ro/Public/DetaliiDocumentAfis/260027 [S2] | **lipsește** (constatarea 15) |
| D112: `d112_0726_140826.xsd`, `structura_D112_0726_070926` | `docs/anaf/`, `docs/09-d112.md` r. 10–11, `src/Salarii.Domeniu/Salarii.Domeniu.csproj` r. 11 | Ordinul comun 605/95/928/2314 din 2026, „valabil începând cu luna de raportare 07/2026 – publicat în data de 03.08.2026”; fișierele curente: XSD `d112_0726_140826.xsd`, validări `structura_D112_0726_070926.pdf` (07.09.2026), soft J `D112_03112026.zip`; nu există versiune mai nouă | https://static.anaf.ro/static/10/Anaf/Declaratii_R/112.html [S, 14.12.2026] | **corect** – versiunea curentă. De verificat doar că DUKIntegrator de pe calculator e cel din 03.11.2026 |
| D100: `d100_24022022.xsd` | `docs/anaf/`, `src/Salarii.Calcul/Salarii.Calcul.csproj` r. 9 | încă schema curentă; rândul curent: OPANAF 57/19.01.2026, soft J `D100_14092026.zip` | https://static.anaf.ro/static/10/Anaf/Declaratii_R/100.html [S, cercetarea paralelă] | **corect**; codul 810 al obligației – neverificat |

## 2. Constatări

**Critice** – niciuna dovedită din surse primare. Cele mai apropiate de „critic” sunt 3, 5 și 14 (bani plătiți greșit
angajaților), dar fiecare are încă o parte de confirmat.

1. **(importantă) Istoricul valorilor legale nu există; „recalcularea unei luni vechi” nu e posibilă în afara lui 2026.**
   Șablonul are salariul minim, salariul mediu, CAS, CASS, CAM și impozitul doar de la 01.01.2026 (rândurile fără dată
   primesc data șablonului, `SablonNational.cs` r. 61–65); deducerea personală începe în 2023, suma netaxabilă în 2024
   (lipsește 2023: 200 lei / 4.000). Importul aduce parametrii doar pentru luna curentă (`ImportEntitati.cs` r. 237–256),
   iar deducerea dinainte de 2023 dă eroare (`Contributii` r. 398–400). Afirmația din CLAUDE.md (regula 4, ~300 de luni
   de istoric) nu e acoperită de date. Exemplu: la spitalul importat în septembrie 2026, recalcularea lui iunie 2026 fie
   se oprește („Lipsește parametrul legal”), fie – dacă cineva pune un rând cu dată veche – folosește 4.325 în loc de
   4.050 lei (vărsământul de handicap la 10 locuri neocupate: +2.750 lei; baza minimă CAS/CASS; plafonul bazei de concediu
   medical). Reparație: ori se scrie clar că programul calculează doar de la luna de pornire înainte, ori se completează
   șablonul cu istoricul (măcar 2018–2025: salariul minim, salariul mediu, suma netaxabilă 2023) și importul îl folosește.
2. **(importantă) Reguli legale scrise în cod, fără perioadă** (contrar regulii 3 din CLAUDE.md): codurile cu CASS pe
   concediul medical și datele 01.01.2024 / 12.04.2024 (`Fiscale` r. 123–129); codul „08” scos din baza impozitului
   (`Contributii` r. 37); codurile fără CAS (`Contributii` r. 323); sumele OUG 63/2023 (`ParametriLuna.cs` r. 36–46);
   175/200/250% la orele suplimentare (`CalculSalariu.OreSiConcedii.cs` r. 88–90); plafonul de 12 salarii minime
   (`IndemnizatieConcediuMedical.cs` r. 53, 87); 25% la codul 10 (`CM` r. 188); sărbătorile (`SablonNational.cs` r. 141–176).
   Regulile concediilor medicale s-au schimbat de cel puțin cinci ori din 2024 (ian. 2024, apr. 2024, aug. 2025, feb.
   2026, iun.–iul. 2026); fiecare schimbare viitoare cere o versiune nouă. Reparație: câmpuri cu perioadă pe tipul de
   concediu medical (cu CASS, cu CAS, neimpozabil, scutit de prima zi) și parametri legali pentru rest.
3. **(importantă – greșeală de calcul) Impozit reținut pe indemnizații neimpozabile.** Motorul scoate din baza
   impozitului doar codul 08 (`Contributii` r. 35–38). Art. 62 lit. c) din Codul fiscal scutește și indemnizațiile pentru
   risc maternal (15), îngrijirea copilului bolnav (09, 91) și îngrijirea pacientului oncologic (17). Exemplu: o
   asistentă cu 10 zile lucrătoare de cod 09, indemnizație brută 2.000 lei: programul reține în plus 10% × (2.000 − 500
   CAS) = 150 lei impozit. De verificat și D112 (aceleași coduri la impozit). Reparație: steag „neimpozabil” pe tipul de
   concediu medical (în șablon: 08, 09, 15, 17, 91; 92 de lămurit) și câte un test pe cod.
4. **(importantă) Lipsește recalcularea indemnizației când episodul trece de 7 sau 14 zile (obligatorie din 1 iulie
   2026).** OUG 89/2025 art. VII (art. 17 alin. 1^2 din OUG 158/2005): diferențele pentru zilele din luna anterioară se
   plătesc și se declară în luna în care se constată. Programul dă procentul mai mare doar certificatului nou. Exemplu:
   medie zilnică 300 lei; certificat inițial 25–30 iunie (4 zile lucrătoare la 55% = 660 lei), continuare 1–10 iulie
   (episod de 16 zile → 75%): angajatul mai are de primit 4 × 300 × 20% = 240 lei brut, pe care programul nu îi
   calculează și nu avertizează. Reparație: la salvarea unei continuări care schimbă treapta, programul propune diferența
   în luna de lucru (și o trece în D112 la rubrica ei).
5. **(importantă) Prima zi neplătită nu urmează normele din 2026.**
   a) Programul sare prima zi **calendaristică** a certificatului (`CM` r. 74). Normele (Ordinul 506/1.030/2026, art. 78^4,
   după sursele de specialitate) scad **prima zi lucrătoare**: indemnizația = medie × procent × (zile lucrătoare − 1). La
   un certificat care începe sâmbăta, programul nu taie nimic. Exemplu din norme: 5 zile lucrătoare, medie 200,82 lei,
   55% → 442 lei; programul ar plăti 552 lei (110 lei în plus, din banii spitalului, nerecuperabili de la casă). Sursele
   se contrazic (presa generală: „prima zi calendaristică”), deci trebuie citit ordinul înainte de modificare.
   b) Excepțiile din șablon (07, 08, 15) nu corespund: bolile profesionale și accidentele de muncă (02, 03, 04) nu sunt
   marcate (programul le taie o zi dacă omul nu alege un motiv: la 400 lei pe zi și 80%, 320 lei pierduți de angajat);
   lipsește codul 17; carantina (07) e scutită fără temei găsit; excepțiile nu au dată (maternitatea și riscul maternal
   sunt scutite abia de la 1 iunie 2026, deci februarie–mai 2026 recalculate acum ar ieși altfel). Reparație:
   „scutit de prima zi” cu perioadă, pe coduri: 02, 03, 04 (și 11) mereu; 51 de la 01.02.2026; 08, 15, 17 de la
   01.06.2026; 12, 13, 14 de la 01.06.2026 dacă pacientul e în program național (acum doar motiv ales de om).
6. **(minoră) Neplata primei zile se hotărăște după luna de calcul, nu după data eliberării certificatului** (`CM`
   r. 55–56). Greșește la trecerea dintre perioade: certificat din ianuarie 2026 continuat în februarie; decembrie 2027
   → ianuarie 2028.
7. **(importantă) Codurile de indemnizație 16, 17 și 92 lipsesc din șablon**, deși partea de D112 le cunoaște. Un spital
   nou nu poate introduce un certificat pentru îngrijirea unui pacient oncologic (cod cu regim propriu: neimpozabil,
   scutit de prima zi), pentru arsuri sau pentru supravegherea copilului în carantină.
8. **(de confirmat) Codul 04 și codul 51 par greșite în șablon.** 04: șablonul plătește 100% în primele 31 de zile, pe
   banii spitalului; Legea 346/2002 dă 80%, cu primele 3 zile la angajator și restul din fondul de accidente. Exemplu:
   20 de zile lucrătoare, medie 300 lei: șablon 6.000 lei, toți suportați de spital; lege 4.800 lei, din care spitalul
   doar 720. 51: șablonul îl pune integral pe seama spitalului; izolarea se plătește integral din FNUASS (spitalul nu
   ar cere banii înapoi și ar plăti CAM 2,25% pe ei). Specialistul a confirmat ambele valori din șablon (docs/10 pct. 7–8),
   deci trebuie arătată legea și cerut un caz real.
9. **(importantă ca valoare implicită) CASS pe vouchere de vacanță și tichete:** setarea implicită e „Nu” (`Setari`
   r. 154), dar din 2024 ele intră în baza CASS (art. 157 alin. 1). La un voucher de 800 lei lipsesc 80 lei CASS de
   persoană. Reparație: șablonul pune „Da” (cu dată de la 01.01.2024).
10. **(de confirmat) Pragul de 6.000 lei pentru indemnizația de hrană se compară cu netul care cuprinde hrana**
    (`Contributii` r. 271–281). În învățământ regula scrisă e „altele decât indemnizația de hrană”. Dacă e la fel în
    sănătate: un angajat cu net de 5.900 lei fără hrană ajunge la ~6.103 lei cu ea, iar programul îi anulează cei
    347 lei brut (≈203 lei net pe lună), deși i se cuvin. Afectați: cei cu net între ~5.800 și 6.000 lei.
11. **(minoră) Plafonul de 500 lei al doctoratului începe în șablon la 24.02.2026** (adoptarea OUG 7/2026); publicarea e
    din 25.02.2026. Dacă se aplică de la publicare: (950 − 500) / 20 zile ≈ 22 lei brut de persoană, o singură dată.
    Plafonul se termină la 31.12.2026 – pentru 2027 nu am găsit regulă.
12. **(importantă) Excepțiile de la baza minimă CAS/CASS depind de o bifă pusă de om.** Legea exceptează pensionarii
    pentru limită de vârstă, elevii și studenții până la 26 de ani, persoanele cu dizabilități și pe cei cu mai multe
    contracte. Motorul știe doar gradul de handicap (și doar accentuat / grav, deși legea spune „persoane cu
    dizabilități”) și bifa generală `VenitBrutDepasesteMinim`; `Pensionar` există, dar nu e folosit aici. Exemplu: medic
    pensionar cu 2 ore pe zi și 3.000 lei brut, în noiembrie 2026 (bază minimă 4.125): fără bifă, spitalul plătește
    25% × 1.125 + 10% × 1.125 ≈ 394 lei pe lună fără să datoreze. Reparație: excepția pornește singură de la datele
    persoanei (pensionar pentru limită de vârstă, vârsta și calitatea de elev/student, orice grad de handicap), cu
    avertisment la validare pentru cei la timp parțial fără nicio excepție.
13. **(minoră) Valoarea implicită a pragului de hrană în cod e 8.000 lei** (`Setari` r. 148, `ParametriLuna.cs` r. 121);
    doar șablonul o face 6.000. La un spital importat rămâne ce era în programul vechi: dacă acolo e 8.000, cei cu net
    între 6.000 și 8.000 primesc 347 lei necuveniți pe lună. De pus avertizare la import.
14. **(de confirmat, risc mare) Baza și procentele gărzilor.** Șablonul: salariul din martie 2018, 100 / 125 / 150%.
    N-am putut citi actul care îngheață baza; o sursă spune ianuarie 2018 pentru gărzi (salariile medicilor au crescut
    mult la 1 martie 2018, deci diferența ar fi de zeci de procente), iar Legea 153/2017 (din memorie) dă spor de până
    la 75% / 100% peste tariful orar. Programul are și verificarea „lipsește salariul din martie 2018”, deci o eventuală
    schimbare a legii (plata după salariul curent, propusă în 2026) cere și cod. De lămurit înainte de livrare.
15. **(importantă) Nicio limită legală a reținerilor.** Popririle se scad integral, fără 1/3 și 1/2 din venitul net
    (Cod procedură civilă art. 729) și fără plafonul general de jumătate din salariul net (Codul muncii art. 169 alin. 4).
    Un angajat cu două popriri poate rămâne cu mai puțin de jumătate din net fără niciun avertisment. Reparație minimă:
    problemă la validare când reținerile de tip poprire trec de 1/3 (una) sau de 1/2 (mai multe, sau pensie de
    întreținere), cu marca și suma.
16. **(minoră, de urmărit) Ianuarie 2027.** Șablonul nu are nimic după 31.12.2026 și, la 14.12.2026, așa e corect:
    suma netaxabilă expiră, salariul minim rămâne 4.325. De urmărit până la primul calcul din 2027: salariul minim, o
    eventuală prelungire a sumei netaxabile, indemnizația de doctorat și cea de hrană (setări cu sfârșit la 31.12.2026
    sau fără regulă pentru 2027), câștigul salarial mediu (legea BASS 2027), proiectul cu 24 decembrie zi liberă.

## 3. Întrebări pentru specialistul în salarizare

- **Î1.** Suma netaxabilă (300/200 lei) într-o lună cu concediu medical: se proporționează doar cu zilele lucrate și de
  concediu de odihnă, sau se numără și zilele de concediu medical (cum face programul)?
- **Î2.** Prima zi neplătită, la un certificat care începe sâmbăta: ați plătit lunea sau nu? (normele par să spună
  „prima zi lucrătoare”). Ce ați trecut în D112?
- **Î3.** Carantina (cod 07): 100%? Se taie prima zi?
- **Î4.** Pragul de 6.000 lei pentru indemnizația de hrană: netul fără hrană sau cu ea? Al lunii curente? La cumul de
  funcții, pe fiecare contract?
- **Î5.** Gărzile în 2026: salariul din ianuarie 2018 sau din martie 2018 și în ce act scrie? Ce procente (100/125/150
  din șablon sau tarif + 75% / + 100%)? Aceeași bază și pentru orele de noapte și suplimentare?
- **Î6.** Indemnizațiile pentru copil bolnav (09, 91), risc maternal (15) și pacient oncologic (17): le-ați impozitat?
  (legea le scutește).
- **Î7.** Boală profesională (04) și izolare (51): arătați un certificat plătit – ce procent, câte zile a suportat
  spitalul și dacă banii au fost ceruți înapoi (șablonul contrazice Legea 346/2002 și regula „izolarea, integral din
  FNUASS”).
- **Î8.** Spitalul folosește varianta cu cumpărături de la unități protejate pentru jumătate din vărsământul de handicap?
- **Î9.** Dați vouchere de vacanță în 2026? Cu CASS?

## 4. Ce a rămas neverificat la sursă (de reluat)

- Textele oficiale (M.Of. / legislatie.just.ro) pentru: OUG 158/2005 art. 12, 17, 20 și normele (Ordinul 506/1.030/2026
  art. 78^4 – prima zi lucrătoare sau calendaristică; procentul la 15 și 07; plătitorul la 06, 10, 11, 51); Legea
  346/2002 art. 34–35; Legea 64/2026; OUG 91/2025 în forma publicată.
- Salarizarea în sănătate: actul care îngheață baza gărzilor și a sporurilor (2018), procentele gărzilor, OUG 63/2023,
  bursa rezidenților (670 / 7.100), voucherele de vacanță 2026, articolul din Legea 141/2025 despre hrană și definiția
  netului pentru sănătate, OUG 7/2026 art. LIV (data exactă de început).
- Cod fiscal art. 156 (CASS 10%) și textul consolidat oficial al articolelor citite pe noulcodfiscal.ro.
- „Fără norma de hrană” la plafonul sumei netaxabile din iulie–decembrie 2024; cifra câștigului mediu după
  rectificarea BASS din octombrie 2026; codul 810 din D100.
