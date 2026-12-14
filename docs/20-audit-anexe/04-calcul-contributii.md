# Audit 04 – Calculul de după venitul brut: contribuții, impozit, deducere, concedii medicale, rețineri, rest de plată, cumul

Metodă: am citit integral, fără să rulez nimic, codul vechi și motorul nou și le-am pus față în față, pas cu pas.
Nimic din `docs/` nu a fost luat de bun; unde citez un document, e doar ca să arăt unde e (sau nu e) documentată o diferență.

Prescurtări pentru fișiere:

| Semn | Fișier |
| --- | --- |
| **L** | `legacy/forms/fispers.scx.txt` |
| **P** | `legacy/progs/proced.prg.txt` |
| **F** | `legacy/forms/fp_cm.scx.txt` (fereastra certificatului medical) |
| **C** | `src/Salarii.Calcul/CalculSalariu.Contributii.cs` |
| **CM** | `src/Salarii.Calcul/CalculSalariu.ConcediiMedicale.cs` |
| **PL** | `src/Salarii.Calcul/CalculSalariu.Plata.cs` |
| **I** | `src/Salarii.Calcul/IndemnizatieConcediuMedical.cs` |
| **CL** | `src/Salarii.Calcul/CalculLuna.cs` |
| **MOT** | `src/Salarii.Date/ConversieMotor.cs` (entități → motor) |
| **IMP** | `src/Salarii.Import/ConversieCalcul.cs` (DBF → motor) |
| **SCM** | `src/Salarii.Servicii/ServiciuLuna.ConcediiMedicale.cs` |
| **ȘAB** | `src/Salarii.Date/Sabloane/sablon-national.json` |

Verificări generale făcute cu căutare în `src/Salarii.Calcul` (tot dosarul, inclusiv D112 și D100):
- niciun `double` / `float`; toți banii sunt `decimal`;
- niciun `Math.Round` fără `MidpointRounding.AwayFromZero`; rotunjirea la leu trece prin `Rotunjire.LaLeu`;
- trunchiere doar la deducerea personală (C 429, C 434), ca în vechi (L 3806, L 3856);
- o singură dată scrisă în cod în partea auditată: 01.01.2019 (PL 137, salariul minim pentru studii superioare; fără efect azi);
- regula „CASS pe concediile medicale” e scrisă în cod, nu în parametri (vezi constatarea 8).

---

## 1. Tabelul pașilor (în ordinea din programul vechi)

Stări: **identic** · **intenționat** (diferit, cu motiv scris) · **GREȘEALĂ?** (diferit sau copiat, posibil greșit) · **lipsește**.

| # | Ce face programul vechi | Vechi (linii) | Nou (fișier:linie) | Stare |
| --- | --- | --- | --- | --- |
| 1 | Penalizări; baza CAM = venit brut 1 + CM plătit de unitate (+ hrana, setarea 133); hrana intră în brut (setarea 131) | L 9526–9594 | `CalculSalariu.GarziSiBrut.cs` 142–175 | identic (ține de celălalt audit; verificat doar baza CAM) |
| 2 | Numărul de tichete: min(zile lucrătoare, zile lucrate, drept), sau număr manual | L 9596–9621 | C 40–43 | identic |
| 3 | Scutirea de impozit după gradul de handicap | L 9626–9628 | C 21; MOT 358; IMP 187 | identic |
| 4 | Suma netaxabilă la salariul minim (`GetSumaDeducereSuplimentaraSalMinim`): contract de muncă, funcția de bază, normă întreagă, încadrare = salariul minim, venit ≤ plafon; proporțional cu zilele lucrate + CO + evenimente + **toate zilele de concediu medical** | L 9635–9645, L 4206–4304 | C 26, C 360–386 | **intenționat**: în vechi perioada (doar 2024), sumele (200/300) și plafonul (4.000) sunt scrise în cod (L 4220–4231); în nou sunt parametri cu perioadă (ȘAB 54–75). Condițiile și proporția sunt identice. Vezi constatarea 7 |
| 4b | Suma netaxabilă scade și din baza CAM | – (vechiul n-o scădea) | C 27–29 | **intenționat** (CLAUDE.md; OUG 89/2025 art. III, derogare de la art. 220^4). De confirmat (întrebarea 2) |
| 5 | Cumul pe CNP: sumele contractelor **active** cu marcă mai mică, citite din fișele salvate | L 9650–9675 | CL 28–56; `Rezultate.cs` 269–287; `IntrariFiscale.cs` 43–80 | aproape identic. Nou: ordonează mereu după marcă și folosește rezultatele calculate acum (vechiul lua ce era salvat, în ordinea listei). Mai bine în nou. Vezi constatarea 4 |
| 6 | Cine e scutit de baza minimă CAS/CASS: grad de handicap cu bifă **și orice pensionar** | L 9676–9692 | MOT 356–357; IMP 185–186; C 106, C 152 | **GREȘEALĂ?** – pensionarul lipsește (constatarea 1) |
| 7 | Bucla „dacă netul trece de plafon, hrana se anulează și se reia calculul” | L 9699–9701, L 10160–10181 | C 62, C 271–282 | identic (inclusiv două ciudățenii copiate, constatarea 11) |
| 8 | Șomaj (0% azi): baza, 1 leu minim, pensionarii nu plătesc | L 9703–9723; P 2173–2178 | C 67–76, C 290–294 | identic |
| 9 | CAS: baza = brut − CM − suma netaxabilă (+ hrana, setarea 132); baza CM; plafonare la N salarii medii (setarea 124, azi 0); CAS pe totalul persoanei minus ce s-a reținut pe celelalte contracte | L 9725–9766; P 2179–2181 | C 78–96 | identic |
| 10 | Baza minimă CAS (art. 146 alin. 5^6): salariul minim × zile (lucrate + CO + evenimente + zile libere copii + zile de gardă) / zile lucrătoare; diferența o plătește unitatea | L 9768–9804 | C 47–57, C 97–114 | **intenționat** la salariul minim (scade suma netaxabilă, C 51–57; diferența e tratată și în `ContributiiGoldenTeste` 9–27). **GREȘEALĂ?** la cumul (variabile încrucișate, constatarea 4). Ramura `"GARZILELELELELELELE"` (L 9768–9779) e moartă, corect neportată |
| 11 | `PlafonareCas_201801_201806`: CAS pe concediile medicale pe fiecare certificat; 02 și 03 fără CAS; plafonarea din 2018 | L 9805, L 2578–2663 | C 115–123, C 314–323 | **intenționat**: o singură rotunjire pe suma lunii; 04 fără CAS; plafonarea 2018 neportată (privește doar certificate din 2018). Documentat în CLAUDE.md și în `DiferenteProgramVechi.cs` 35, 90–100 |
| 12 | CASS: baza = brut − CM − suma netaxabilă + concediile medicale care intră la CASS (`GetBazaCassCm_AngajatCurent`: înainte de 12.04.2024 toate fără 02,03,04,11; după, doar 01,07,10); CASS pe tichete (setarea 152); plafonare (setarea 125); pe totalul persoanei | L 9808–9874; L 4087–4205 | C 125–161, C 344–357; `IntrariFiscale.cs` 123–129 | identic. Listele și datele sunt scrise în cod și în vechi (L 4101–4103), și în nou (constatarea 8) |
| 13 | Baza minimă CASS (art. 168 alin. 6^1) | L 9848–9868 | C 143–160 | ca la pasul 10 |
| 14 | Reducerea bazei de impozit cu indemnizația de maternitate: **doar codul 08** | L 9879–9884 | C 35–38 | identic – **GREȘEALĂ?** față de lege (constatarea 2) |
| 15 | Venit net = brut − șomaj − CAS − CASS | L 9886–9888 | C 164 | identic |
| 16 | Valoarea lunară a reținerilor (procent din brut / tarifar / bază+conducere+merit, sau sumă fixă + comisioane); la neangajat rămâne doar avansul | L 9890–9940 | C 165, C 541–571 | identic |
| 17 | Deducerea personală de bază (`setdeducerepersonala_2023`): grila în procente din salariul minim, 0–4 persoane, doar la funcția de bază, `Round` apoi `Int` | L 9942–9945, L 3725–3828 | C 168, C 394–429; `DeducereDinParametri.cs`; ȘAB 36–52 | **intenționat**: grila din parametri, cu valorile corecte (vechiul avea 0,12 și 0,07 la L 3768 și L 3778). Trunchierea păstrată. Venitul comparat = brutul cu tot cu hrană și concedii medicale, ca în vechi (L 3786–3789) |
| 17b | Ramura „salariul 13”: angajat inactiv cu Prima2 → fără deducere, devine activ, fără card (`lSal13`) | L 3808–3813; L 9970; L 10266–10270 | – | **lipsește** (constatarea 13) |
| 18 | Deducerile suplimentare (`setdeduceresuplimentara`): 15% din salariul minim sub 26 de ani (venit ≤ SM + 2.000), 100 lei pe copil sub 18 ani la școală; vârsta din CNP | L 3829–3889; P 2364–2400 | C 431–437, C 444–470 | identic (valorile din parametri) |
| 19 | Sindicat: formula sindicatului sau setările 51/52; setarea 66; 0 la contract de gărzi și la brut 0; plafon | L 9947–9994 | C 171, C 510–538; MOT 451–460; IMP 278–289 | identic + corecția cunoscută (SalBazaZl). `lSal13` lipsește (17b) |
| 20 | SMSR / FSMAPR deductibile, pot anula sindicatul | L 9996–10067 | C 172–182 | identic |
| 21 | Baza impozitului = net − deducere − maternitate − sindicat (membri) − SMSR − FSMAPR, minim 0, rotunjit; 0 la cei scutiți | L 10068–10084 | C 184–195 | **intenționat**: sindicatul, SMSR, FSMAPR se scad doar la funcția de bază (C 188; art. 78 alin. 2 CF; `DiferenteProgramVechi.cs` 37, 102–108). Convingător |
| 22 | Impozit: baza − suma netaxabilă; impozit din grilă (cotă unică 10%); la cumul, pe totalul persoanei minus impozitul celorlalte contracte; `ImpozitDif` | L 10086–10112; P 2185–2194 | C 196–216, C 296–301 | identic – **GREȘEALĂ?** la `ImpozitDif` (constatarea 3) |
| 23 | Tichete: valoare și impozit (procentul `Imp_BM`) | L 10118–10140 | C 44–45 | identic |
| 24 | Impozitul pe indemnizația de hrană + suplimentul scris de mână | L 10142–10158 | C 218–220 | identic |
| 25 | Totalul reținerilor (cu sindicat și impozitele pe tichete și hrană); dacă netul real ≤ 0 nu se reține nimic | L 10186–10214 | PL 16–41 | identic |
| 26 | De plată = net − impozit − rețineri + diferențe de net (+ hrana, dacă nu e în brut) | L 10215, L 10237–10246 | PL 59–62 | identic. **Nicio limită la popriri**, nici în vechi, nici în nou (constatarea 5) |
| 27 | Defalcarea reținerilor (chirii, garanții, popriri, CEC, altele) | L 10218–10236 | PL 43–57 | identic |
| 28 | Suma pe card (setarea 102) și restul de plată | L 10247–10265 | PL 64–76, PL 93 | identic |
| 29 | Salariul de încadrare; avertismentul „sub salariul minim” | L 10302–10365 | PL 110–148 | identic; avertismentul nu se mai dă la contractele doar de gărzi (**intenționat**, PL 123–127) |
| 30 | Ajutor de deces; bursa rezidenților | L 10367–10375; L 2135–2184 | PL 95–103; PL 155–184 | identic |
| 31 | Rest de plată negativ → în lista de probleme | L 5341–5345, L 5607–5610 | CL 60–64; oprește închiderea (`ServiciuInchidere.cs` 34) | identic, mai strict în nou (bine) |
| 32 | Concedii medicale, plata lunii (`concediimedicale`): prima zi neplătită, zilele anterioare, cine plătește fiecare zi (CONFCM), rotunjire pe certificat | L 606–804 | CM 49–172 | identic + tipurile scutite de lege își plătesc prima zi fără motiv ales (**intenționat**, CM 72–74). Vezi constatarea 6 |
| 33 | Codul 10 (`calcul_cm_cod_10`) | L 2009–2134 | CM 181–238 | identic la salariu și indemnizație; **lipsește** micșorarea sporurilor pe zilele de cod 10 (L 2070–2114) – constatarea 13 |
| 34 | Baza de calcul a concediului medical (`bazacalculcm`): ultimele 6 luni, plafon 12 salarii minime pe lună | L 521–605 | I 36–88; SCM 271–281 | identic ca socoteală (constatarea 12 despre salariul minim folosit) |
| 35 | Procentul (`getprocentcm`): codul 01 de la 01.08.2025: 55% / 65% / 75% după zilele cumulate; altfel CONFCM | F 348–410 | I 95–107; ȘAB 185–192 | identic; în nou grila e în date, cu perioadă (mai bine). Lista de diagnostice exceptate e mereu goală în vechi (F 639) |
| 36 | Media zilnică și indemnizația pe zi, cu 2 zecimale | F 14–43, F 79–106, F 636–637 | I 113–117 | identic |
| 37 | Unitatea: CAM = procent × suma bazelor, o singură rotunjire | P 1626–1631 | `D112/CalculD112.Angajator.cs` 59–60 | identic |
| 38 | Unitatea: CAS pentru condiții deosebite / speciale, pe brut + toate concediile medicale | P 1605–1620 | `D112/CalculD112.Angajator.cs` 33–54, 73–74 | **intenționat**: baza după formulele ANAF din D112 (ține de auditul D112; nu am refăcut socoteala) |
| 39 | Unitatea: vărsământul pentru persoanele cu handicap | P 1633–1659 | `FondHandicap.cs` 61–94 | **intenționat** (Ordinul ANPDPD 1001/2022; CLAUDE.md). Rotunjiri și prag verificate la citire |

---

## 2. Constatări

### 1. Pensionarii nu mai sunt scutiți de baza minimă de CAS/CASS – spitalul ar plăti contribuții nedatorate

- **Gravitate:** critică (regresie față de programul vechi; bani plătiți statului fără temei și D112 greșită). Medicii pensionați cu timp parțial sau doar cu gărzi sunt obișnuiți într-un spital.
- **Zona:** baza minimă CAS/CASS (art. 146 alin. 5^6 și 5^7 lit. b, art. 168 alin. 6^1 CF).
- **Unde:** vechi L 9689–9692 (`If fp.Pensionar` → `llAngScutitCas = .T.`, `llAngScutitCass = .T.`), folosite la L 9794 și L 9862. Nou: `ScutitCas` / `ScutitCass` vin doar din gradul de handicap (MOT 356–357, IMP 185–186); `a.Pensionar` e folosit numai la șomaj (C 71–75); C 106 și C 152 nu se uită la el.
- **Exemplu (septembrie 2026, salariul minim 4.325, suma netaxabilă 200 → baza minimă 4.125):** pensionar cu 4 ore, lună întreagă, venit brut 2.500 lei. Motorul nou: `BazaCasUnitate` = 1.625, CAS plătit de spital = 1.031 − 625 = **406 lei**; `BazaCassUnitate` = 1.625, CASS plătit de spital = 413 − 250 = **163 lei**. Programul vechi: 0 și 0. Cifrele pleacă mai departe în D112 (`CalculD112.cs` 153–156, obligațiile 458/459) și în nota contabilă.
- **Reparație:** în ambele conversii, `ScutitCas = handicap?.ScutitCas == true || persoana.Pensionar` (la fel `ScutitCass`), sau direct în C 106 / C 152. Legea exceptează pensionarii pentru limită de vârstă, nu și pe cei de invaliditate: de întrebat (întrebarea 3). Trebuie și test.
- **Stare:** VERIFICAT prin citirea ambelor coduri. Testul golden nu o prinde decât dacă în copie există un pensionar cu venit sub salariul minim.

### 2. Doar codul 08 scade din baza impozitului; riscul maternal și îngrijirea copilului bolnav sunt impozitate

- **Gravitate:** importantă (angajatul plătește impozit pe o sumă scutită). Greșeala e și în programul vechi, dar nu e în lista de greșeli cunoscute.
- **Unde:** vechi L 9879–9884 (`Alltrim(Cod_Indemn) == "08"`), scăzut la L 10069. Nou C 35–38 și C 189.
- **Lege:** art. 62 lit. c) CF – neimpozabile: indemnizațiile pentru risc maternal, maternitate, creșterea copilului și îngrijirea copilului bolnav (codurile 15, 08, 09 și 91).
- **Exemplu:** certificat cod 09, indemnizație 3.000 lei, fără alt venit: CAS 750, CASS 0 (09 nu intră la CASS), baza impozitului 2.250 − deducere; fără deducere, impozit **225 lei**, datorat 0.
- **Reparație:** lista codurilor scutite să fie o proprietate a tipului de concediu medical (ca `ScutitNeplataPrimaZi`), nu „08” în cod.
- **Stare:** VERIFICAT.

### 3. „Diferența de impozit” scrisă la „Alte sume” nu are niciun efect la angajații cu un singur contract

- **Gravitate:** importantă (un câmp de pe ecran care promite ceva și nu face nimic, fără niciun mesaj).
- **Unde:** vechi L 10095–10105 – `ValImpozit = ValImpozit + fp.ImpozitDif` e **în interiorul** lui `If loContributiiAngajat.BazaImp # 0` (adică doar când există alt contract al aceleiași persoane, cu marcă mai mică). Nou C 201–213: la fel, `+ a.ImpozitDiferenta` e în `if (ant.BazaImpozit != 0)`.
- **Ecranul** (`web/src/pagini/luna/SumeLuna.tsx` 55–57) spune: „Se adaugă la impozitul calculat”. Testul `ApiLunaTeste` 543–554 verifică doar că valoarea 7 apare în rezultat, nu că impozitul s-a schimbat.
- **Exemplu de rulat:** un angajat cu un singur contract, brut 6.000, `ImpozitDiferenta = 50` → `Contributii.Impozit` iese identic cu varianta fără 50 (așteptat de utilizator: +50). La al doilea contract al unei persoane (cumul pe CNP) se adaugă.
- **Reparație:** `impozit += a.ImpozitDiferenta` în afara ramurii de cumul (și `PentruCumul` scade deja diferența, `Rezultate.cs` 285), sau scoaterea câmpului din ecran. De întrebat cum se foloseau corecțiile în practică.
- **Stare:** VERIFICAT prin citire; de confirmat prin rulare.

### 4. Baza minimă la cumul de funcții: variabile încrucișate, CASS negativ, CAS și CASS tratate diferit, rezultat dependent de ordinea mărcilor

- **Gravitate:** importantă.
- **Unde:** vechi L 9787–9800 și L 9855–9868; nou C 97–114 și C 143–160.
- **Ce se întâmplă:**
  1. La CAS suportat de unitate se scade CASS-ul suportat pe celelalte contracte (`ant.CassUnitate`, C 103; vechi `loContributiiAngajat.CassUnit`, L 9791), iar la CASS se scade CAS-ul (`ant.CasUnitate`, C 149; vechi L 9859). Copiat cu bună știință („Ca în FoxPro”).
  2. Baza diferenței se socotește diferit: la CAS, față de baza **contractului** (C 97: `salMinProportional − bazaCas`), la CASS față de baza **persoanei** (C 143: `salMinProportional − bazaCassCnp`).
  3. Nu există `Max(…, 0)` pe sume: CASS-ul suportat poate ieși negativ.
  4. Primul contract (marca mai mică) nu știe de al doilea: primește diferența chiar dacă împreună trec de salariul minim (excepția de la art. 146 alin. 5^7 lit. e). Singura apărare e bifa pusă de mână `VenitBrutDepasesteMinim` (în vechi `VBr_DepMin`).
- **Exemplu de rulat (septembrie 2026, baza minimă 4.125):** aceeași persoană, două contracte de 4 ore, brut 1.500 fiecare, lună întreagă, cumul pe CNP pornit.
  - Contractul 1: `BazaCasUnitate` 2.625, `CasUnitate` 656; `BazaCassUnitate` 2.625, `CassUnitate` 263.
  - Contractul 2: `BazaCasUnitate` 2.625, `CasUnitate` = 1.031 − 375 − 263 = **393** (nici 656, cât ar fi pe contract, nici 281, cât ar fi pe persoană); `BazaCassUnitate` = 4.125 − 3.000 = 1.125, `CassUnitate` = 413 − 300 − 656 = **−543**.
  - Pe persoană: baza CAS declarabilă 2 × 4.125 = 8.250, baza CASS 4.125 + 2.625 = 6.750. Legea nu poate cere amândouă.
  - Al doilea exemplu: două contracte de 2.500 lei. Contractul 1 primește `BazaCasUnitate` 1.625 (CAS 406 plătit de spital), deși împreună au 5.000 > 4.125 și persoana e exceptată.
- **Efect:** sumele `CasUnitate` / `CassUnitate` nu ajung în D112 (acolo se recalculează din baze, `CalculD112.cs` 153–156, 233–234), dar **bazele** `BazaCasUnitate` / `BazaCassUnitate` ajung, și ele sunt cele inconsecvente.
- **Reparație:** hotărât întâi cum cere legea (întrebarea 4), apoi: aceeași regulă la CAS și CASS, scăderile pe contribuția potrivită, fără valori negative, și excepția „cumulat ≥ salariul minim” socotită de program pe toate contractele persoanei (într-o a doua trecere în `CalculLuna`), nu lăsată pe o bifă.
- **Stare:** VERIFICAT prin citire (cifrele sunt socotite de mână din cod; de confirmat prin rulare).

### 5. Popririle nu au nicio limită

- **Gravitate:** importantă (cerință legală care lipsește din produs; în vechi lipsea la fel).
- **Unde:** vechi L 10189–10215; nou PL 24–62. Reținerile se adună toate și se scad. Singura plasă e „rest de plată negativ” (CL 60–64), care oprește închiderea lunii.
- **Lege:** art. 729 Cod procedură civilă: cel mult 1/2 din venitul net lunar pentru obligații de întreținere, 1/3 pentru alte datorii, 1/2 în total la mai multe urmăriri; sub salariul minim net, doar partea care trece de jumătate din el; ordinea de preferință din alin. (2)–(4). Indemnizațiile de maternitate și de îngrijire a copilului bolnav nu se pot urmări (alin. 7).
- **Exemplu:** net 3.000 lei, o poprire de 2.500 lei scrisă ca sumă fixă → programul reține 2.500 și plătește 500, fără niciun avertisment (legal: cel mult 1.000).
- **Reparație minimă:** avertisment înainte de calcul („Marca X: popririle depășesc o treime / jumătate din net”). Reparație completă: tipul reținerii să spună dacă e poprire de întreținere sau altă poprire, iar motorul să limiteze și să arate restul rămas de reținut. În același loc, ordinea reținerilor (azi nu există: toate se scad deodată).
- **Stare:** VERIFICAT.

### 6. Prima zi neplătită: la certificate în lanț angajatorul plătește o zi mai puțin decât la un singur certificat

- **Gravitate:** importantă dacă legea spune „zilele 2–6” pe episodul de boală (cum scrie `docs/09-d112.md` 209); altfel doar o întrebare. La fel în vechi.
- **Unde:** vechi L 648–666 (începutul plății mutat cu o zi) și L 684–693, L 714 (numărul zilei = zilele anterioare + ziua din certificat); F 284–294 (`Zile_Ini` = zilele calendaristice întregi ale certificatelor anterioare, cu tot cu ziua neplătită). Nou CM 70–74, CM 112–118, CM 131–133; SCM 219–233, SCM 366–371.
- **Ce se întâmplă:** la certificatul inițial plata începe a doua zi și numărătoarea pornește de la 0, deci unitatea plătește zilele calendaristice 2–6. La continuare, numărătoarea pornește de la zilele calendaristice ale certificatului inițial (care includ ziua neplătită), deci unitatea plătește doar până în ziua a 5-a.
- **Exemplu de rulat (septembrie 2026, cod 01, tranșa unității 0–4):**
  - un singur certificat inițial 2–11 septembrie → zile plătite de unitate: 3, 4 și 7 septembrie (3 zile lucrătoare);
  - același concediu ca două certificate: inițial 2–3 septembrie + continuare 4–11 septembrie (`ZileInitiale` = 2) → unitatea plătește 3 și 4 septembrie (2 zile); 7 septembrie trece la FNUASS.
  - Cum în programul nou un certificat nu poate trece dintr-o lună în alta (SCM 148–150), orice boală care trece peste sfârșitul lunii e un lanț și pățește la fel.
- **Reparație:** la continuare, numărul zilei să scadă ziua neplătită a certificatului inițial (când a fost reținută), sau tranșele să se numere de la prima zi plătită. După răspunsul specialistului (întrebarea 6).
- **Stare:** VERIFICAT prin citire; de confirmat prin rulare. Întrebare legală deschisă.
- **Tot aici, de întrebat:** perioada de neplată se judecă după **luna de calcul** (CM 55–56; vechi L 633), nu după data certificatului; un certificat din ianuarie 2026 plătit/recalculat în februarie ar pierde prima zi.

### 7. Suma netaxabilă la salariul minim, când există zile de concediu medical: bază negativă și diferență de CAS pusă pe spital

- **Gravitate:** minoră ca frecvență (doar salariații cu salariul minim), dar dă cifre greșite în D112. La fel în vechi pentru 2024.
- **Unde:** vechi L 4285–4291 (`llIncludZileCmAsig = .t.`), L 9727, L 9811; nou C 383–385 (zilele de CM intră în proporție), C 79 și C 126 (suma se scade toată din baza salariului), C 56–57 (baza minimă e doar pe zilele lucrate).
- **Exemplul A, de rulat:** normă întreagă, funcția de bază, încadrare 4.325 = salariul minim, septembrie 2026, toată luna în concediu medical plătit de FNUASS (certificat în continuare, 22 de zile lucrătoare). Suma netaxabilă = 200 (22/22 zile). `BazaCas` = brut − CM − 200 = **−200**; `BazaSomaj` = −200; `BazaCass` = CM − 200 (cei 200 de lei scad din indemnizație). CAS-ul rămâne 25% din indemnizație, deci CAS ≠ 25% × (BazaCas + BazaCasCm).
- **Exemplul B, de rulat:** aceeași persoană, 17 zile lucrate + 5 zile de CM plătite de unitate. `BazaCas` = 3.342 − 200 = 3.142; baza minimă = 4.125 × 17/22 = 3.187,5 → `BazaCasUnitate` ≈ 46, `CasSubSalariuMinim` = 1: spitalul „plătește diferența” pentru un om cu normă întreagă la salariul minim, doar pentru că a fost bolnav.
- **Reparație:** suma netaxabilă proporțională doar cu zilele plătite din salariu (sau plafonată la baza salariului, să nu dea negativ); de hotărât cu întrebarea 2.
- **Stare:** BĂNUIALĂ întemeiată pe citire; cifrele de confirmat prin rulare.

### 8. Regula „CASS pe concediile medicale” e scrisă în cod, nu în parametri

- **Gravitate:** minoră azi, importantă la prima schimbare de lege (încalcă regula 3 din CLAUDE.md).
- **Unde:** `IntrariFiscale.cs` 123–129 (datele 01.01.2024 și 12.04.2024, listele „02,03,04,11” și „01,07,10”); `ParametriFiscali.CassConcediiMedicale` nu e completat de nicio conversie (MOT 571–592, IMP ~445–465), deci se folosesc mereu valorile din cod. În vechi la fel (L 4101–4103); setarea 150 e comentată.
- **Reparație:** bifă „intră în baza CASS” pe tipul de concediu medical, cu perioadă.
- **Stare:** VERIFICAT. Lista însăși e de confirmat (întrebarea 7).

### 9. Diferențele de concediu medical scrise de mână scapă de CAS și CASS când în lună există și un certificat

- **Gravitate:** minoră.
- **Unde:** vechi L 9748 + L 2651–2655 (baza CAS pe CM e rescrisă din certificate doar dacă există certificate); nou C 81, C 119–123, C 314–320; CASS: C 344–357 (numai certificate).
- **Ce se întâmplă:** `DiferentaCMUnitate` / `DiferentaCMAsigurari` intră în `CM.Unitate` / `CM.Asigurari` (CM 91–92), deci ies din baza CAS a salariului. Fără certificat în lună, intră în baza CAS pe CM (C 81). Cu certificat în lună, baza CAS pe CM se rescrie doar din certificate → diferența nu mai are CAS deloc. În baza CASS nu intră niciodată.
- **Exemplu de rulat:** un certificat cod 01 în lună + `DiferentaCMAsigurari = 300` → `BazaCas + BazaCasCm` nu conține cei 300; fără certificat, îi conține.
- **Stare:** VERIFICAT prin citire.

### 10. Maternitatea scade din baza impozitului cu suma brută, deși CAS-ul ei a fost deja scăzut

- **Gravitate:** minoră (impozit mai mic decât cel datorat, doar în lunile cu salariu și maternitate împreună). La fel în vechi (L 10069).
- **Unde:** C 189: `venitNet − deducere − reducereMaternitate`, unde venitul net e deja fără CAS-ul de 25% pe indemnizație.
- **Exemplu:** salariu 4.000 + indemnizație cod 08 de 3.000: baza impozitului scade cu 3.000, deși din net indemnizația a adus doar 2.250; cei 750 lei de CAS ai indemnizației micșorează impozitul salariului cu 75 lei.
- **Stare:** VERIFICAT prin citire; interpretarea legii de confirmat (întrebarea 1).

### 11. Anularea indemnizației de hrană: două ciudățenii copiate

- **Gravitate:** minoră.
- (a) La anulare, hrana se scade din venitul brut și din baza CAM **necondiționat** (C 278–280; vechi L 10175–10179), chiar dacă setarea „hrana intră în venitul brut” e pe Nu și hrana nu fusese adunată (`CalculSalariu.GarziSiBrut.cs` 163–171). Cu setarea implicită (Da) socoteala e bună. Exemplu de rulat: `NormaHranaInVenitBrut = false`, `NormaHranaInBazaCam = false`, net peste plafon → venitul brut scade cu 347 lei care nu erau în el.
- (b) Cotizația de sindicat se socotește pe venitul brut 1 de **dinaintea** anulării (C 23, C 171; în vechi variabila `m.VenitBrut1` de la L 9593 nu se mai actualizează în buclă): cine pierde hrana plătește sindicat și pe cei 347 de lei pe care nu-i primește (1% = 3 lei).
- (c) De întrebat: netul comparat cu plafonul conține și hrana, și indemnizațiile de concediu medical (C 272; vechi L 10171) – întrebarea 9.
- **Stare:** VERIFICAT prin citire.

### 12. Plafonul bazei concediului medical folosește salariul minim al lunii certificatului pentru toate cele 6 luni

- **Gravitate:** minoră (contează doar la venituri de peste 12 salarii minime pe lună, și doar când salariul minim s-a schimbat în ultimele 6 luni – exact situația din a doua jumătate a lui 2026).
- **Unde:** vechi L 538 (`ParLun.SalMin * 12`); nou I 53 și I 87, cu salariul minim al lunii certificatului (SCM 271–277). D112 verifică însă cu salariul minim al fiecărei luni (`ParametriFiscali.SalariiMinimeUltimele6Luni`, MOT 587–588), deci o bază plafonată la 12 × 4.325 × 6 poate fi respinsă de ANAF pentru lunile cu 4.050.
- **Stare:** VERIFICAT prin citire. La codurile 02–04 (Legea 346/2002) de întrebat dacă plafonul se aplică (întrebarea 8).

### 13. Ramuri vechi care lipsesc din motorul nou

- **Gravitate:** minoră; de consemnat ca decizii.
- **„Salariul 13”** (L 3808–3813, L 9970, L 10266–10270): angajat inactiv cu Prima2 ≠ 0. Nu există în nou. Nu mai are obiect azi; dacă se plătește vreodată o primă unui fost angajat, comportamentul trebuie hotărât.
- **Codul 10, sporurile** (L 2070–2114): vechiul micșora valoarea fiecărui spor (`SpAng.Val_lc`) cu 25% pe zilele de cod 10. În nou nu există nimic echivalent (singura mențiune a codului 10 în afara CM 181–238 e pentru zile). Efect probabil: valorile pe spor din recapitulație, nu venitul brut. Nicio dată de test (în copie nu există cod 10); un singur test unitar (`CalculVenitBrutTeste` 188).
- **Plafonarea CAS din 2018** (L 2584–2633): neportată, corect.
- **Explicațiile de diferență** (`DiferenteProgramVechi.cs`): nu există explicație pentru suma netaxabilă din 2025–2026 (programul vechi o dădea doar în 2024, L 4221–4222; cel nou o dă și în septembrie 2026). La „prima lună de verificare” a unui spital cu salariați la salariul minim, diferențele de CAS/CASS/impozit ar apărea ca neexplicate.

### 14. Șablonul național: tipuri de concediu medical de verificat

- **Gravitate:** importantă dacă răspunsul e „da” (ar tăia o zi de indemnizație unor oameni care o au de drept).
- Prima zi neplătită e scutită în șablon doar la 07, 08, 15 (ȘAB 140–148; în vechi setarea 158 = „07, 08, 15”). **Nu** sunt scutite: 09 și 91 (îngrijirea copilului bolnav – nu e „incapacitate temporară de muncă” în OUG 158/2005 art. 2), 10, 11, 02–04 (Legea 346/2002), 05, 06, 12, 13, 14. Utilizatorul poate alege un motiv de mână, dar implicit ziua se taie. Întrebarea 6.
- Carantina (07) e la 100% (ȘAB 169); OUG 158/2005 art. 20 spune 75% (100% era regula din pandemie, Legea 136/2020). Întrebarea 8.
- Handicapul ușor și mediu nu sunt scutite de baza minimă (ȘAB 195–196); art. 146 alin. (5^7) lit. c) vorbește de „persoane cu dizabilități” fără grad. Întrebarea 3.
- **Stare:** BĂNUIALĂ legală, nu greșeală de cod.

### 15. Ce nu acoperă testele din `tests/Salarii.Teste/Calcul/`

Fără niciun test unitar (căutat după numele câmpurilor în dosarul `Calcul/`):
- pensionar (`Pensionar = true`), scutit de CAS/CASS (`ScutitCas`), scutit de impozit / fără impozit (`ScutitImpozit`, `FaraImpozit`) la calculul salariului, bifa `VenitBrutDepasesteMinim`;
- baza minimă la cumul de funcții (testul de cumul, `CalculContributiiTeste` 89, are un singur contract sub minim);
- CASS pe concediile medicale (`BazaCassConcediiMedicale`), reducerea de maternitate, CAS pe certificate (o rotunjire, 02–04 fără CAS);
- impozitul la cumul cu indemnizație de hrană, `ImpozitDiferenta` (efectul asupra impozitului);
- plafonarea bazei CAS/CASS (setările 124/125), tichetele (număr, valoare, impozit, CASS), `NormaHranaInContributii`;
- reținerile la „neangajat”, FSMAPR;
- certificate în lanț cu prima zi neplătită; cod 04; codurile cu zile lucrătoare (08, 09, 15).

Ramuri pe care datele din septembrie 2026 probabil nu le-au atins (deci nici testul golden): cod 10, accidente de muncă (02–04), cumul cu două contracte sub minim, pensionar sub minim, scutit de impozit cu două contracte, salariat la salariul minim cu suma netaxabilă (în vechi suma era 0 în 2026), anularea hranei cu setarea 131 pe Nu, tichete.

### 16. Lucruri verificate și găsite în regulă (ca să nu se mai caute acolo)

- Șomaj, CAS, CASS, impozit: aceleași baze, aceeași ordine, aceleași puncte de rotunjire (o rotunjire la leu pe fiecare contribuție; la cumul pe totalul persoanei).
- Deducerea personală: grila din șablon dă exact valorile din lege pentru toate cele 41 de trepte; trunchierea e ca în vechi; doar la funcția de bază; persoanele în întreținere limitate la 0–4.
- Sindicatul: setările pentru membri / nemembri sunt portate (MOT 451–460); scăderea din impozit doar la funcția de bază are temei (art. 78 alin. 2 lit. a CF).
- Salariul de încadrare folosit la suma netaxabilă se reface la fiecare schimbare de date (`LuniSpital.cs` 64), nu rămâne de la calculul trecut cum rămânea în vechi.
- Restul de plată negativ oprește închiderea lunii.
- CAM: un singur procent pe suma bazelor, o singură rotunjire.

---

## 3. Întrebări pentru specialistul în salarizare

1. **Impozit și concedii medicale.** Indemnizațiile cu codurile 09, 15 și 91 sunt scutite de impozit ca maternitatea (art. 62 lit. c CF)? La scăderea din baza impozitului se ia indemnizația brută sau indemnizația minus CAS-ul ei?
2. **Suma netaxabilă la salariul minim (OUG 89/2025 art. III; 200 lei din iulie 2026, plafon 4.600).** (a) Se dă proporțional cu zilele lucrate sau și pentru zilele de concediu medical? (b) Plafonul de venit se compară fără indemnizația de hrană – și fără indemnizațiile de concediu medical? (c) Scade și din baza CAM (derogare de la art. 220^4)? (d) Baza minimă de CAS/CASS scade cu 200 lei pentru toți cei cu timp parțial sau doar pentru cei care primesc suma?
3. **Baza minimă CAS/CASS (art. 146 alin. 5^6–5^7, art. 168 alin. 6^1).** Sunt exceptați: toți pensionarii sau doar cei pentru limită de vârstă? Persoanele cu handicap ușor/mediu? Zilele de gardă se adună la zilele lucrate când se socotește salariul minim proporțional?
4. **Cumul de funcții în același spital, ambele contracte sub salariul minim.** Baza minimă se aplică pe fiecare contract sau o singură dată, pe persoană? Cum declară spitalul azi în D112? Cine ține evidența excepției „cumulat peste salariul minim” – programul sau o bifă pusă de om?
5. **Popriri (art. 729 C. proc. civ.).** Cine calculează azi limita de 1/3 și 1/2 – executorul prin adresa de înființare sau salarizarea? Vreți ca programul să limiteze singur sau doar să avertizeze? În ce ordine se rețin: pensie de întreținere, popriri, CAR, rate, sindicat?
6. **Prima zi neplătită (OUG 91/2025).** (a) Unitatea plătește zilele 2–6 ale episodului de boală și când boala e pe mai multe certificate (inițial scurt + continuare)? (b) Se aplică și la 09/91 (copil bolnav), 10, 05, 06, 12–14 și la 02–04? (c) Regula se aplică după data certificatului sau după luna de plată?
7. **CASS pe indemnizațiile de concediu medical în 2026:** se reține doar la codurile 01, 07 și 10?
8. **Procente și plafon:** carantina (07) 75% sau 100%? Codul 02: 80% sau 100%? Plafonul de 12 salarii minime se aplică și la accidentele de muncă (02–04)? Pentru lunile dinaintea unei schimbări a salariului minim se ia salariul minim de atunci? Procentele 55/65/75% de la codul 01 se aleg după zilele fiecărui certificat sau după zilele cumulate cu certificatele anterioare?
9. **Indemnizația de hrană.** În `docs/10-intrebari-pentru-specialist.md` (punctul 4) răspunsul notat e „nu intră în CAS și CASS”, dar setarea spitalului (131 = 1) și motorul o pun în venitul brut și rețin CAS și CASS pe ea (347 lei brut ≈ 203 lei net). Care e corect? Netul comparat cu plafonul de 6.000 lei e cu sau fără hrană, cu sau fără indemnizațiile de concediu medical?
10. **Deducerea personală:** venitul brut comparat cu grila conține indemnizația de hrană și indemnizațiile de concediu medical? Rotunjirea deducerii (azi trunchiere) e cea folosită și de alte programe / acceptată la control?
11. **Corecțiile de impozit scrise de mână:** în ce situații le foloseați? (Azi au efect doar la al doilea contract al unei persoane.)
12. **Scutirea de impozit pentru handicap grav/accentuat (art. 60 pct. 1 CF):** se aplică fără plafon în 2026, la toate contractele persoanei și la impozitul pe hrană/tichete?
