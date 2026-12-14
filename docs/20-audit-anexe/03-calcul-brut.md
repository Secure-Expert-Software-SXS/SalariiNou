# Audit 03 – Calculul salariului, prima jumătate (de la început până la venitul brut)

Stare: **complet** (comparație făcută prin citirea integrală a ambelor coduri; nu am rulat nimic, nu am modificat nimic).

## 0. Ce am citit

- **Vechi** (`legacy/forms/fispers.scx.txt`): `btnCalculPag.Click` 8481–9646 (până la „DE AICI INCEP MINUSURILE”) și restul
  doar pentru apelurile care țin de brut (bursa, ~10368); `creare_cursor` 293–390; `initializeaza_fp` 391–443; `filtre` 444–520;
  `concediimedicale` 606–804 (doar ce scrie în brut); `gazi_buftea` 1516–1572; `garzi_normal` 1573–1666; `calcul_cm_cod_10`
  2009–2134; `calcul_bursa_rezident` 2135–2185; `getvaloaresporuripermanenteangajatistoc` 2908–3011;
  `setvaloaresalariupentrucoistoric` 3012–3166; `sporuriangajat_calcul` 3167–3611; `calculsume_oug632023` 3890–4086.
  Din `legacy/progs/proced.prg.txt`: `zileinluna` 657, `zileluc` 666, `zilucratoare1` 953, `ZileLuc1` 966,
  `ZileLucratoarePerioada` 1053, `SporModCalcul` 3077, `GetZileLucrateAngajatPerioada` 4174, `GetZileConcediuAngajatPerioada` 4314.
  Din `legacy/forms/oreabsente.scx.txt`: etichetele și validarea absențelor. Structura tabelelor: `legacy/schema_tabele.txt`.
- **Nou**: `src/Salarii.Calcul/CalculSalariu.cs`, `CalculSalariu.Sporuri.cs`, `CalculSalariu.OreSiConcedii.cs`,
  `CalculSalariu.GarziSiBrut.cs`, partea de cod 10 din `CalculSalariu.ConcediiMedicale.cs` (181–238), bursa din
  `CalculSalariu.Plata.cs` (155–184), tichetele din `CalculSalariu.Contributii.cs` (41–45), `Intrari.cs`, `ParametriLuna.cs`,
  `Rotunjire.cs`, `Calendar.cs`, `CalculLuna.cs`; conversiile `src/Salarii.Import/ConversieCalcul.cs` și
  `src/Salarii.Date/ConversieMotor.cs`; punctual `Salarii.Servicii/ServiciuLuna.cs` (pontaj), `ServiciuNomenclatoare.cs`
  (sporuri), `Vocabular.cs`, `SetariSpital.cs`, `Sabloane/sablon-national.json`.
- **Teste**: `tests/Salarii.Teste/Calcul/CalculSalariuBazaTeste.cs`, `CalculSporuriSiOreTeste.cs`, `CalculVenitBrutTeste.cs`
  (numele tuturor testelor + cele relevante citite).

Legendă verdict: **identic** · **intenționat** (diferit, documentat) · **GREȘEALĂ?** (diferit – posibilă greșeală) ·
**LIPSEȘTE** · **moștenit** (identic cu vechiul, dar vechiul pare greșit – vezi constatarea).

## 1. Tabelul pașilor (în ordinea programului vechi)

| # | Ce face programul vechi (linii `fispers.scx.txt`) | Unde e în motorul nou | Verdict | Observații |
|---|---|---|---|---|
| 1 | Citește setările 131/132/133/149, 100/101; zile lucrătoare ale lunii din `zile.dbf` (8497–8539) | `Stare` `CalculSalariu.cs:516–527`; setările în `ParametriLuna.cs:64–147` | identic | Calendar: `CalendarLegacy` / `CalendarSpital` (zi lipsă = nelucrătoare, ca `zilucratoare1`). |
| 2 | `App_Dosare`: mesaj dacă salariul ≠ `ParLun.Salariu` (8548–8556) | – | LIPSEȘTE (fără efect) | Doar un mesaj pentru altă variantă a programului („dosare”). |
| 3 | Tip contract gol → `SalTarifar = 0` (8559–8561) | – | identic (fără efect) | Valoarea e rescrisă la 8757. |
| 4 | Concedii: dată de început obligatorie, `pana_la` din numărul de zile lucrătoare (8564–8613) | `VerificaSiCompleteazaConcedii` `CalculSalariu.cs:244–285` | identic | Eroarea devine „angajat necalculat” (`CalculLuna.cs:48–51`). Ramura `nrzileluc` între 100 și durată (8601) nu e copiată – condiție practic imposibilă. |
| 5 | Concedii medicale: verificări, `pana_la` din `inrzile` (8616–8650) | `VerificaConcediiMedicale` `CalculSalariu.cs:287–309` | identic | `iNrTotalZile` pentru tipul 6 (8647) e la celălalt auditor. |
| 6 | Suprapuneri concedii / concedii medicale pe zile (8653–8670) | `VerificaSuprapuneri` `CalculSalariu.cs:311–323` | identic | |
| 7 | Activ sau nu, după datele contractului (8677–8692) | `EsteActiv` `CalculSalariu.cs:170–180` | identic | |
| 8 | `creare_cursor`: sub-perioadele lunii din tabelul de salarii, tăiate la lună și la contract (293–390) | `CreeazaSubPerioade` `CalculSalariu.cs:182–229` | identic | Inclusiv „doar primul rând e tăiat la începutul lunii”. Test: `Schimbarea_salariului_in_luna…`, `Angajarea_in_mijlocul_lunii`. |
| 9 | Fără niciun salariu în lună → „neangajat”: un rând fictiv, salariu 0, `ZileLuc` = zilele lunii (8702–8713, 8743–8749) | `CalculSalariu.cs:75–81` | identic / moștenit | Vezi constatarea 13 (rândul fictiv are zile lucrate → normă de hrană și OUG 63). |
| 10 | Salariul tarifar proporțional: `Round(Σ SalTarifar/ZileLunaL×ZileLuc, 0)` (8750–8757) | `CalculSalariu.cs:85` | identic | Aceeași ordine a operațiilor, aceeași rotunjire. |
| 11 | Ore speciale pe sub-perioadă: primul rând din `OreSpeciale` **cuprins** în sub-perioadă; `OreAbs + Z_Nelucr`; gărzi neplătite → ore de penalizare (8761–8800) | `AdaugaOreSpeciale` `CalculSalariu.cs:330–361` | identic / moștenit | Constatările 6 (rând necuprins = ignorat) și 7 (`OreAbsente` sunt zile). `ZAbsNem` nu intră în calcul nici în vechi. |
| 12 | Zile de concediu pe tipuri (FaraPlata / Odihna cu „neplătit” / Evenimente / ZiLiberCopilSc / altceva = absență) (8802–8852) | `AdaugaZileConcediu` `CalculSalariu.cs:363–405` | identic | `Platit` gol nu contează ca neplătit – la fel ca `Not .NULL.`. |
| 13 | Zile de concediu medical; codul 10 doar ridică un steag (8854–8879) | `AdaugaZileConcediuMedical` `CalculSalariu.cs:407–433` | identic | |
| 14 | Zile lucrate = `ZileLuc − (CO+CE+ZLCS+FP+CM+Abs)`; mesaj dacă iese negativ; contract „GARZI” → 0 (8900–8919) | `CalculSalariu.cs:91–96` | **LIPSEȘTE** mesajul | Constatarea 8: nicio semnalare la zile lucrate negative. |
| 15 | Număr de ture de 12 ore `NrTure_M5` (8921–8938) | – | LIPSEȘTE (nu atinge brutul) | Câmp pentru raportarea M500; de avut în vedere la M500. |
| 16 | Sporurile de tip 4 și 6 valabile în lună; „clase” (8941–8972) | `SporuriBazaInLuna` `CalculSalariu.cs:439–454` | identic | Clasele (`NrClase`) nu se mai calculează – abrogate, fără efect. |
| 17 | Indemnizația de conducere: `SalTarifar/ZileLunaL` (×2 fără „8 ore”) × procent × zile; **suma fixă nu intră** (8974–9031) | `CalculeazaIndemnizatieConducere` `CalculSalariu.cs:456–481` | moștenit | **Constatarea 2** (sumă fixă = 0 lei). Test: `Indemnizatia_de_conducere`. |
| 18 | Salariul de merit: procentul sporului găsit în ultima zi lucrătoare + toate valorile fixe, pe fiecare sub-perioadă (9034–9070) | `CalculeazaSalariuMerit` `CalculSalariu.cs:483–509` | identic / moștenit | Valorile fixe se adună pe fiecare sub-perioadă – constatarea 3. |
| 19 | Salariul de bază: `SalBazaRlz = Round(tarifar prop. + IndCond + SalMerit)`; `SalBaza` = trei rotunjiri separate pe zile lucrate (9094–9125) | `CalculSalariu.cs:102–112` | identic | Aceleași trei `Round`. |
| 20 | Sporul de vechime: tranșa din `sporvec` (cu `Skip` la limita de sus), pe sub-perioade; pe fișă ajunge doar ultima (9127–9153) | `ProcentVechime` `CalculSalariu.cs:43–57`, `:114–120`, `:612` | identic / moștenit | Constatarea 4 (pe fișă doar ultima sub-perioadă). |
| 21 | `sporuriangajat_calcul`: selecția sporurilor lunii (3214–3224) | `SporuriInLuna` `Sporuri.cs:206–228` | identic | Tip 0 = „Covid” când setările 136/137 sunt 0 – constatarea 12. |
| 22 | Plafonarea doctoratului, setările 153–155 (3234–3289) | `PlafoneazaDoctorat` `Sporuri.cs:255–288` | identic | Cele 4 cazuri, cu aceleași „±1”. Test: `Sporul_de_doctorat…`. |
| 23 | Plafonările pe spor din `Plafonari` (3290–3326) | `PlafonSpor` `Sporuri.cs:294–302` | identic | |
| 24 | Tăierea la lună; spor fără dată de sfârșit: în vechi `Min(gol, sfârșit)` = gol → sporul nu se calcula (3329) | `Sporuri.cs:236–247` | intenționat | Documentat în cod (`Sporuri.cs:239–240`): aici „fără sfârșit”. Convingător, dar se sprijină pe afirmația neverificată „în date nu există astfel de rânduri”. |
| 25 | Spor „Procent Garzi” (pe orele de gardă) (3391–3429) | `Sporuri.cs:58–64` aruncă `NotSupportedException` | **LIPSEȘTE** | Constatarea 9. În vechi ramura era oricum stricată. |
| 26 | Spor sumă fixă / procent, plafon, sporul Covid pe ore (3430–3460) | `Sporuri.cs:66–92` | identic | |
| 27 | Zile plătite = zile lucrătoare fără niciun concediu (din tabele, toate lunile) (3462–3477; proced 4174, 4314) | `ZileLucrateAngajat`, `ZileConcediuAngajat` `Sporuri.cs:314–362` | identic | |
| 28 | Tip ≥ 50 și tip 12: partea de spor din CO / CO neplătit / evenimente; `SporCFP`; `Spor2` (3478–3498) | `Sporuri.cs:106–119`, `:157–162` | identic | Teste: `Spor_suma_fixa_peste_50…`, `Spor_CFP_tip_12…`. |
| 29 | Anularea sporului echivalent cu Covid (3526–3556) | `AnuleazaSporuriEchivalenteCuCovid` `Sporuri.cs:169–200` | identic | Inclusiv „se scade toată suma pe fiecare sub-perioadă”. |
| 30 | Pe fișă: `indco, Val_CE, SporCFP, Spor2`; la „GARZI” 0 **doar pe fișă** (3590–3607) | `Sporuri.cs:148–154` | moștenit | Constatarea 5 (sumele rămân pe sub-perioade și intră în brut). |
| 31 | Spor suplimentar `Sp_15` și `CoSpNoapte`, setarea 63 (9158–9180) | `CalculeazaSporSuplimentar` `OreSiConcedii.cs:11–45` | identic / moștenit | Suma fixă `Sp_15_Val1` pe fiecare sub-perioadă – constatarea 3. Neexercitat pe date. |
| 32 | Ore de noapte: bază (`SalBazaRlz` sau setarea 79) `/ ZileLuc / OreRegLuc × SporNoapte% × ore` (9182–9212) | `CalculeazaOreNoapte` `OreSiConcedii.cs:48–62` | moștenit | **Constatarea 1** (împărțire la zilele sub-perioadei). |
| 33 | Ore suplimentare ×1,75 / ×2,00 / ×2,50; bază setarea 64 / 80; nu se plătesc dacă toată luna e fără plată (9214–9276) | `CalculeazaOreSuplimentare` `OreSiConcedii.cs:65–103` | moștenit + diferență mică | **Constatarea 1**. Condiția „toată luna fără plată”: vechiul compara cu `ZileLuc()` (luni–vineri, **fără** sărbători, proced 666), noul cu zilele lucrătoare din calendar (`:73`) – diferență nedocumentată, fără efect practic. Multiplicatorii sunt scriși în cod – constatarea 10. |
| 34 | Ore duble: bază setarea 78, împărțită la zilele **lunii** dacă baza nu e `SalBazaRlz`; procent setarea 128 (9278–9321) | `CalculeazaOreDuble` `OreSiConcedii.cs:106–130` | identic | Excepția „marca 52, decembrie 2020” nu e copiată (corect). Test: `Orele_duble_pot_avea_alta_baza…`. |
| 35 | Concediul de odihnă: `SalBazaRlz×(1+vechime%)/ZileLuc × zile plătite`; + `co_platit` + `CoSpNoapte` (9323–9347) | `CalculeazaConcediuOdihna` `OreSiConcedii.cs:136–153` | identic | Rotunjirea la scrierea în câmp (`INDCO:N10`) e redată cu `LaLeu`. |
| 36 | Evenimente (9350–9368) | `CalculeazaEvenimente` `OreSiConcedii.cs:156–165` | identic | |
| 37 | Zile libere copil (școala online): 75% × `SalBazaRlz/ZileLunaL`; plafon 75% din salariul mediu **doar pe fișă** (9371–9403) | `CalculeazaZileLibereCopii` `OreSiConcedii.cs:171–184` | moștenit | Constatarea 11 (plafonul nu ajunge în brut). |
| 38 | Concedii medicale + diferențe (9406–9415) | `CalculeazaConcediiMedicale` | (celălalt auditor) | În brut intră prin prima sub-perioadă, la fel în ambele. |
| 39 | Premii, diferențe (9417–9424); prime din `PrimeAng` + `Prima2` doar pe fișă (9426–9440) | `CalculeazaPrime` `OreSiConcedii.cs:187–195`; `GarziSiBrut.cs:137` | identic | `Prima2` nu intră în brut nici în vechi. |
| 40 | Gărzi `garzi_normal` (setarea 60; `gazi_buftea` cheamă tot `garzi_normal`) (1573–1666) | `CalculeazaGarzi` `GarziSiBrut.cs:9–64` | identic + intenționat | Dubla numărare la schimbarea salariului e corectată (documentat: `CLAUDE.md`, `GarziSiBrut.cs:59–61`) – convingător. Formula gărzii: doar nume de câmp (în vechi orice expresie FoxPro). |
| 41 | CO din istoric: media ultimelor 3 luni (`SalBaza` + sporuri permanente din `State_Plata` al lunii) (3012–3071, 2908–3011) | `CorecteazaConcediuOdihnaDinIstoric` `OreSiConcedii.cs:203–240` | intenționat + **GREȘEALĂ?** | „Doar lunile dinaintea lunii de calcul” – documentat, convingător. Sporurile permanente din istoric nu mai vin niciodată – **constatarea 14**. |
| 42 | OUG 63/2023 (`calculsume_oug632023`, 3890–4086) | `CalculeazaOug63` `GarziSiBrut.cs:67–107` | identic | Sumele scrise în cod în ambele – constatarea 10. Rezerva „ore / 18” (4013–4017) nu e copiată; setarea ei a rămas pe ecran fără efect. |
| 43 | Norma de hrană: setarea 127 × zile lucrate / zile lună, sau manual; nimic la `Fara_Bonuri` (9471–9486) | `CalculeazaNormaHrana` `GarziSiBrut.cs:110–121` | identic | Întrebarea 15 (norma parțială). |
| 44 | `calcul_cm_cod_10`: 3/4 salariu + 1/4 indemnizație (2009–2134) | `CalculeazaConcediuMedicalCod10` `ConcediiMedicale.cs:181–238` | moștenit | Constatarea 16 (celelalte certificate ale lunii pierd suma de la buget). Neexercitat pe date. |
| 45 | Venitul brut pe sub-perioade; prima primește CO, premii, prime, OUG 63, CM (9489–9524) | `CalculeazaVenitBrut` `GarziSiBrut.cs:128–139` | identic / moștenit | `SumCmp1802` pe fiecare sub-perioadă – constatarea 3. |
| 46 | Ore de penalizare (UMF ×2), scăderea din brut, baza CAM, norma de hrană în brut (setările 131, 133) (9526–9594) | `GarziSiBrut.cs:141–175` | identic | Teste: `Penalizarea…`, `La_functiile_UMF…`. |
| 47 | Tichete de masă: `Min(zile lună, zile lucrate, drept)` (9596–9621) | `Contributii.cs:41–45` | identic | |
| 48 | Bursa de rezident (2135–2185, chemată la sfârșit) | `BursaRezident` `Plata.cs:155–184` | identic | Fără niciun test unitar. |

## 2. Ce am verificat și e în regulă

- **Bani = `decimal`**: în `src/Salarii.Calcul` nu există `double`/`float`. Toate `Math.Round` au `MidpointRounding.AwayFromZero`
  (`Rotunjire.cs:16`, `ConcediiMedicale.cs:139`, `Contributii.cs:44`, `IndemnizatieConcediuMedical.cs:115–116`, `FondHandicap.cs:134`).
- **Punctele de rotunjire** din jumătatea aceasta sunt aceleași ca în FoxPro, în aceeași ordine a operațiilor (am comparat
  fiecare `Round` de la 8757 la 9591 și din metodele ajutătoare). Rotunjirile „ascunse” ale FoxPro la scrierea într-un câmp
  întreg (`INDCO:N10`, `SALBAZA:N10`, `ValCONeplatit`) sunt redate cu `LaLeu`.
- `Rotunjire.LaLeu` rotunjește întâi la 9 zecimale. Am verificat de mână că fără asta `5001/18×9` ar da 2500,4999… → 2500
  în loc de 2501 (ianuarie 2027 are 18 zile lucrătoare); cu rotunjirea intermediară iese corect.
- Risc rămas, mic și netestabil prin citire: FoxPro calculează în virgulă mobilă, deci la o valoare exactă de x,5 poate
  rotunji altfel decât `decimal`. Testul golden pe ~1.100 de angajați nu arată așa ceva.

## 3. Constatări

### 1. Tariful orar pentru orele de noapte și suplimentare se împarte la zilele sub-perioadei, nu ale lunii
- **Gravitate:** importantă. **Zona:** ore de noapte, ore suplimentare. **Stare: VERIFICAT** prin citirea ambelor coduri.
- **Unde:** nou `CalculSalariu.OreSiConcedii.cs:56–57` (noapte), `:76–81` (suplimentare); vechi `fispers.scx.txt` 9187–9201,
  9218–9237. Pentru orele duble vechiul avea corecția (9295: împarte la `ZileLunaL` dacă baza nu e `SalBazaRlz`), copiată în
  nou la `:121`; la noapte și suplimentare corecția lipsește în ambele.
- **Ce se întâmplă:** șablonul național pune baza orelor pe „SalT201803” (`sablon-national.json:308–310`; la fel setările
  78–80 din copie, `docs/04-setari.md:53–55`). Aceasta e o sumă **lunară**, dar se împarte la zilele lucrătoare ale
  sub-perioadei (`p.ZileLuc`). La cine e angajat, pleacă sau își schimbă salariul în cursul lunii, tariful orar iese prea mare.
  La fel la orele suplimentare fără setarea 80 și cu setarea 64 ≠ 1: baza e salariul tarifar întreg (`p.SalariuTarifar`).
- **Exemplu:** septembrie 2026 (22 zile lucrătoare), angajat din 15 (12 zile), SALT201803 = 2.200 lei, 8 ore/zi, 40 de ore de
  noapte, spor 25%. Corect: 2200/22/8 × 25% × 40 = **125 lei**. Motorul: 2200/12/8 × 25% × 40 = 229,17 → **229 lei** (+83%).
- **De ce e o problemă:** bani plătiți în plus la orice asistentă angajată sau plecată la mijlocul lunii care are ore de noapte.
  Testul golden nu o vede (vechiul greșea la fel); niciun test unitar nu combină baza din setare cu o lună incompletă.
- **Reparație:** când baza vine dintr-o setare sau e salariul tarifar (sumă lunară), împărțiți la `s.ZileLunaL`, ca la orele
  duble; păstrați `p.ZileLuc` doar pentru `SalBazaRlz`. De confirmat cu specialistul și de trecut la „Greșeli cunoscute”.
- **Intrare pentru demonstrație:** `DataAngajare = 15.09.2026`, `SalariiTarifare = [(15.09.2026, null, 2200)]`,
  `CampuriFisa["SALT201803"] = 2200`, `OreSpeciale = [(15.09–30.09) OreNoapte = 40]`,
  `Setari.BazaOreNoapte = "SalT201803"`, `ProcentSporNoapte = 25` → `SumaNoapte` = 229 (ar trebui 125).

### 2. Indemnizația de conducere în sumă fixă iese 0 lei, fără niciun avertisment
- **Gravitate:** importantă. **Zona:** salariul de bază. **Stare: VERIFICAT** prin citire (de rulat pentru confirmare).
- **Unde:** nou `CalculSalariu.cs:466–479` (nu citește `Spor.Valoare` și nici `SumaFixa`; câmpul `SporBaza.SumaFixa` nu e
  folosit nicăieri în motor); vechi 9016–9026 (suma fixă ajunge doar în `Val_lc`, de afișat, iar `tmpIndCond` adună numai procentul).
  Nomenclatorul nou permite „Indemnizație de conducere” + „Sumă fixă” și pune atunci procentul pe 0
  (`ServiciuNomenclatoare.cs:139–165`).
- **Exemplu:** șef de secție cu indemnizație fixă de 500 lei/lună → `IndemnizatieConducere = 0`, salariul de bază neschimbat.
- **De ce:** utilizatorul alege din listă un mod de calcul pe care programul îl ignoră în tăcere; omul e plătit mai puțin.
- **Reparație:** fie motorul adaugă suma fixă (proporțional cu zilele, ca la merit), fie nomenclatorul refuză suma fixă la
  acest fel de spor, cu mesaj clar. De hotărât cu specialistul.
- **Intrare:** `SporuriBaza = [new SporBaza(IndemnizatieConducere, SumaFixa: true, Procent: 0, Valoare: 500, null, null)]`.

### 3. La schimbarea salariului în cursul lunii, sumele fixe de pe fișă intră în brut o dată pentru fiecare sub-perioadă
- **Gravitate:** importantă (aceeași familie cu greșeala gărzilor, care a fost reparată; acestea nu). **Stare: VERIFICAT** prin citire.
- **Unde:** `SumCmp1802` – nou `GarziSiBrut.cs:136` (în afara condiției `prima`), vechi 9496–9512 (câmpul e pe fiecare rând
  `cFisPers`); sporul suplimentar fix `Sp_15_Val1` – nou `OreSiConcedii.cs:21`, vechi 9164/9173; valorile fixe de merit –
  nou `CalculSalariu.cs:488` și `:507`, vechi 9060–9064.
- **Exemplu:** `SumCmp1802` = 300 lei, salariul se schimbă pe 15 → în venitul brut intră 600 lei. La sporul suplimentar,
  pe fișă apare o singură valoare (`s.SporSuplimentar`), dar în brut sunt două: componentele afișate nu se mai adună la brut.
- **Reparație:** adăugați aceste sume doar la prima sub-perioadă (ca premiile și primele). Neacoperit de niciun test.
- **Intrare:** două rânduri în `SalariiTarifare` (până la 14.09 și din 15.09), `SumCmp1802 = 300` → `VenitBrut1` crește cu 600.

### 4. Sporul de vechime de pe fișă e doar al ultimei sub-perioade
- **Gravitate:** minoră (procentul de vechime e 0 în salarizarea actuală; contează doar dacă grila are procente).
  **Stare: VERIFICAT**; testul `Schimbarea_salariului_in_luna…` chiar fixează comportamentul (136 + 180 în brut, 180 pe fișă).
- **Unde:** nou `CalculSalariu.cs:612`; vechi 9150–9152. Valoarea e folosită în fluturaș (`Documente/Fluturas.cs:35`), statul
  de plată (`StatPlataPdf.cs:20`), recapitulație (`Recapitulatie.cs:68`) și nota contabilă (`Contabilitate/SumeNota.cs:137`).
- **De ce:** documentele arată o sumă mai mică decât cea din brut; nota contabilă nu se mai închide pe componente.
- **Reparație:** `SporVechime = Perioade.Sum(p => p.SporVechime)`.

### 5. La contractul „GARZI”, sporurile și orele apar 0 pe fișă, dar intră în venitul brut
- **Gravitate:** minoră spre importantă (depinde dacă pe contractele de gărzi se introduc sporuri sau ore). **Stare: VERIFICAT**
  prin citire; de rulat.
- **Unde:** nou – pe fișă 0 (`Sporuri.cs:149–154`, `OreSiConcedii.cs:44`, `:61`, `:129`), dar brutul adună valorile
  sub-perioadelor (`GarziSiBrut.cs:135–136`: `p.SumaNoapte`, `p.ValDuble`, `p.SporSuplimentar`, `p.Spor2`); vechi 9176–9180,
  9208–9211, 9316–9321, 3593–3607 (zero doar în `fp`) și 9496–9512 (brutul din `cFisPers`).
- **Exemplu:** datele testului `Contractul_de_garzi_nu_primeste_sporuri_si_ore` (spor fix 440, 10 ore de noapte, 8 ore duble,
  salariu 2.200): testul verifică doar că `Spor2`, `SumaNoapte`, `ValoareOreDuble` sunt 0; după cod, `VenitBrut1` = 440 + 31 +
  100 = **571 lei**, bani care nu apar la nicio componentă.
- **Reparație:** la contractul de gărzi puneți 0 și pe sub-perioade; adăugați în test `Assert.Equal(0m, r.VenitBrut1)`.

### 6. Orele speciale care nu încap într-o sub-perioadă sunt ignorate în tăcere
- **Gravitate:** importantă. **Stare:** VERIFICAT la motor; **SUSPICIUNE** la aplicație (de testat prin ecrane).
- **Unde:** nou `CalculSalariu.cs:340–341`; vechi 8780. Pontajul salvează corect pe părțile lunii (`ServiciuLuna.cs:80–119`),
  dar nu am găsit nimic care să refacă un rând existent când salariul se schimbă **după** ce pontajul a fost introdus, nici
  o verificare înainte de calcul (în `ServiciuCalcul.cs` nu există nicio referire la orele speciale).
- **Exemplu:** pontaj pe 1–30 septembrie cu 3 zile absente și 40 de ore de noapte; apoi se înregistrează o schimbare de
  salariu din 15. Rândul 1–30 nu mai e cuprins în 1–14 și nici în 15–30 → 22 de zile lucrate, 0 ore de noapte.
- **Reparație:** problemă gravă înainte de calcul pentru orice rând de ore al lunii necuprins într-o sub-perioadă (sau
  împărțirea lui la schimbarea salariului).
- **Intrare:** `SalariiTarifare = [(…,14.09,3000), (15.09,null,3300)]`, `OreSpeciale = [(01.09–30.09, OreAbsente 3) OreNoapte 40]`
  → `ZileLucrate = 22`, `SumaNoapte = 0`.

### 7. „Ore absente” din pontaj sunt de fapt zile (confirmare și completare)
- **Gravitate:** importantă (deja găsită de coordonator). **Stare: VERIFICAT.**
- **Unde:** nou `CalculSalariu.cs:344` și `:95`; validarea până la 744 în `ServiciuLuna.cs:74`; vechi 8792, 8903.
- **Completări:** în fereastra veche (`legacy/forms/oreabsente.scx.txt:134, 186, 192`) coloana se numește „Zile Absente”, iar
  „Nemotivate” e o **parte** din ele: validarea de la liniile 199–210 refuză nemotivate > total. Câmpul din fișă era întreg
  (`OREABS:N3`). Deci `ZileAbsenteNemotivate` nu intră în calcul nici în vechi (corect că motorul nu îl citește), dar noul
  ecran le validează independent (31, respectiv 744) și permite zecimale.
- **Reparație:** eticheta „Zile absente”, limită = zilele lucrătoare ale părții de lună, nemotivate ≤ total.

### 8. Zile lucrate negative: nicio semnalare
- **Gravitate:** importantă împreună cu 7. **Stare: VERIFICAT** la motor.
- **Unde:** nou `CalculSalariu.cs:93–96` (fără nicio verificare); vechi 8903–8909 (mesaj „Numarul de zile efectiv lucrate nu
  poate negativ”).
- **Exemplu:** 30 la „ore absente” într-o lună de 22 de zile → `ZileLucrate = −8`, salariu de bază și sporuri negative, care
  scad din concedii și gărzi; brutul e oprit la 0 abia la sfârșit (`GarziSiBrut.cs:159–160`).
- **Reparație:** `DateInvalideException` (angajat necalculat, cu mesaj) când zilele lucrate ies sub 0.
- **Intrare:** `OreSpeciale = [(01.09–30.09, OreAbsente: 30, ZileNelucrate: 0)]`.

### 9. Sporul „Procent Garzi” nu e implementat
- **Gravitate:** minoră. **Stare: VERIFICAT.** Fără test unitar.
- **Unde:** nou `Sporuri.cs:58–64` → `NotSupportedException` → angajatul apare „necalculat” (`CalculLuna.cs:48–51`); vechi
  3391–3429; modul există în lista veche (`proced.prg.txt:3093`).
- **Observație:** în vechi ramura era stricată: cu gărzi în lună sporul ieșea 0 și anula și sporurile procentuale următoare
  (`nSuma00 = 0` la 3426), fără gărzi se plătea ca procent obișnuit. Refuzul din nou e deci apărabil.
- **Reparație:** la import, lista sporurilor cu acest mod, înainte de punerea în funcțiune; apoi hotărât cu specialistul.

### 10. Numere din lege scrise în cod, nu parametri cu perioadă de valabilitate (regula 3 din CLAUDE.md)
- **Gravitate:** importantă ca principiu; efect imediat mic. **Stare: VERIFICAT.**
- Sumele OUG 63/2023 (500 / 1000 / 250 / 500 / 500 / 500 / 100 / 300): valori implicite în `ParametriLuna.cs:36–46`;
  `ConversieMotor.cs:597–643` nu le setează niciodată, deci nu se pot schimba fără cod nou (vechi 3903–3910, la fel).
- Multiplicatorii orelor suplimentare 1,75 / 2,00 / 2,50: `OreSiConcedii.cs:88–90` (vechi 9243–9245).
- 25% la concediul medical cu cod 10: `ConcediiMedicale.cs:188`.
- 75% / 75% la zilele libere pentru copii: `ParametriLuna.cs:87–88`, nesetate de `ConversieMotor`.
- Indemnizația de hrană 347 lei e setare a spitalului (`sablon-national.json:306`), nu parametru legal trimis central.
- Baza gărzilor și a orelor „SalT201803” e fixată în șablon (`sablon-national.json:219–221, 308–310`).
- **Întrebări pentru specialist (nu afirmații):** (a) sumele OUG 63/2023 (OG 42/2023 art. 3^1) mai sunt în vigoare în 2026?
  (b) gărzile și orele de noapte/suplimentare se mai calculează la salariul din martie 2018 sau la salariul de bază în plată?
  (c) orele suplimentare se mai pot plăti în bani în sectorul bugetar, și cu ce spor (Legea 153/2017 art. 21)?
- Setarea „OUG 63/2023: orele unei linii de gardă” apare pe ecran, dar motorul nu o folosește (`ParametriLuna.cs:107`).

### 11. Plafonul zilelor libere pentru copii nu ajunge în venitul brut
- **Gravitate:** minoră (măsură din pandemie). **Stare: VERIFICAT.**
- **Unde:** nou `OreSiConcedii.cs:177–183` (plafonul doar pe valoarea fișei) și `GarziSiBrut.cs:136` (brutul ia
  `p.ValCoZLCS` neplafonat); vechi 9398–9403 și 9511.

### 12. Un spor cu tipul 0 e tratat drept „Covid” când setările Covid sunt 0
- **Gravitate:** minoră. **Stare:** VERIFICAT la motor; SUSPICIUNE pe date importate.
- **Unde:** nou `Sporuri.cs:226`; vechi 3216. Setarea spune „0 = nu se folosește” (`SetariSpital.cs:134–135`), dar comparația
  `Tip == 0` se potrivește cu un spor importat cu tipul 0: s-ar plăti pe `NrOre` (de obicei 0) → 0 lei.
- **Reparație:** `Covid = tipSetare != 0 && sp.Tip == tipSetare`.
- **Intrare:** `SporAngajat { Tip = 0, ModCalcul = "Procent Salar", Procent = 10 }`, `SetariCalcul` implicite → `Spor2 = 0`.

### 13. „Neangajatul” primește normă de hrană și suma OUG 63 pentru asistenți
- **Gravitate:** minoră. **Stare:** VERIFICAT la motor; SUSPICIUNE dacă aplicația poate trimite un astfel de contract.
- **Unde:** nou `CalculSalariu.cs:79` (rând fictiv cu `ZileLuc` = zilele lunii), `GarziSiBrut.cs:73, 99, 118–120`; vechi 8748,
  9479, 4060. Rezultatul afișează 0 zile lucrate (`CalculSalariu.cs:606`), dar calculele folosesc 22.
- **Intrare:** `SalariiTarifare = [(2020-01-01, 2025-12-31, 3000)]`, `NormaHranaLunara = 347`, `NormaHranaInVenitBrut = true`
  → `NormaHrana = 347`, `VenitBrut = 347`. Testul `Fara_salariu_in_luna…` nu verifică brutul.

### 14. Media pentru concediul de odihnă nu mai cuprinde niciodată sporurile permanente din lunile trecute
- **Gravitate:** importantă de lămurit. **Stare: VERIFICAT** prin citire.
- **Unde:** nou `OreSiConcedii.cs:221` (folosește `SporuriPermanenteIstoric`, care e mereu `null`: `ParametriLuna.cs:175`,
  nesetat în `ConversieMotor.cs:551–594` și nici în `ConversieCalcul.cs`); vechi 2927–2930 și 2984 (Sp8a, Sp8b, SporCondCov,
  SpTitlu din `State_Plata.dbf` al fiecărei luni din istoric).
- **Ce se întâmplă:** media zilnică = doar salariul de bază al zilelor lucrate / zile lucrate. Testul golden trece fiindcă
  dosarul de istoric lipsește din copie (și vechiul cădea pe 0). La spital, cu istoricul la locul lui, vechiul includea sporurile.
- **Alte lucruri moștenite aici:** media zilnică e rotunjită la leu înainte de înmulțirea cu zilele (`:229–230`; până la
  0,5 leu × zile); când media câștigă, se plătesc și zilele de concediu „neplătit” și se pierde `CoSpNoapte` (`:233`).
- **Întrebare:** Codul muncii art. 150 cere în medie și sporurile permanente; pentru bugetari se aplică și HG 250/1992.
  Ce regulă vrea specialistul?
- **Reparație:** `ConversieMotor` să dea sporurile permanente din `SporuriCalculate` ale lunilor anterioare.

### 15. Indemnizația de hrană și tichetele nu țin cont de norma parțială (întrebare)
- **Gravitate:** minoră / întrebare. **Unde:** nou `GarziSiBrut.cs:118–120`, `Contributii.cs:41–43`; vechi 9479, 9600–9602
  (comentariu din 2013: „nu se ține cont de normă”). Un angajat cu 4 ore primește indemnizația întreagă. Legea 153/2017
  art. 18 o dă proporțional cu timpul lucrat – de confirmat.

### 16. Concediul medical cu cod 10 șterge suma de la buget a celorlalte certificate din aceeași lună
- **Gravitate:** importantă, caz rar; ține și de celălalt auditor. **Stare: VERIFICAT** prin citire; neexercitat pe date.
- **Unde:** nou `ConcediiMedicale.cs:219–223` (copiat cu bună știință, vezi comentariul); vechi 2067 (`Replace All` fără condiție).
- **Exemplu:** același om are un certificat cu cod 10 și unul obișnuit (cod 01) → la cel obișnuit `SumaIndBug = Min(valoare, 0) = 0`;
  indemnizația lui de la asigurări dispare din brut.
- **Reparație:** plafonarea doar pe certificatele cu cod 10.

### 17. Plafonul de 30% al sporurilor (Legea 153/2017 art. 25) nu e verificat nicăieri (întrebare)
- Nici vechiul, nici noul nu îl calculează; există doar plafoane pe spor (`Plafonari`) și cel al doctoratului. Plafonul
  legal e pe ordonator, nu pe persoană – de întrebat dacă se dorește un raport.

## 4. Ce acoperă testele și ce nu

| Ramură | Golden sept. 2026 | Test unitar | Observație |
|---|---|---|---|
| Lună întreagă, concedii, absențe | probabil da | da | |
| Schimbare de salariu în lună (2 sub-perioade) | necunoscut | da, doar salariu + vechime | fără ore, sporuri, sume fixe (constatările 1, 3, 6) |
| Angajare / plecare la mijlocul lunii | necunoscut | da, doar salariul de bază | fără ore cu baza din setare (constatarea 1) |
| Indemnizație de conducere procent / merit | necunoscut | da | suma fixă la conducere: nimic (constatarea 2) |
| Spor suplimentar `Sp_15`, `CoSpNoapte` | **nu** (scris în cod) | da, un test | |
| Spor Covid, anularea echivalentului | necunoscut | da | |
| Plafonări de sporuri, doctorat | necunoscut (1 plafonare în copie) | da | |
| Spor „Procent Garzi” | nu | **nimic** | |
| Gărzi: tipuri, ore medii, neplătite, pe sub-perioade | da (8.465 de rânduri) | da | |
| Contract „GARZI” cu sporuri / ore | necunoscut | doar valorile de pe fișă | brutul neverificat (constatarea 5) |
| OUG 63/2023 | necunoscut | da | |
| Concediu medical cod 10 | **nu** (scris în cod) | un test | cod 10 + alt certificat: nimic (constatarea 16) |
| Zile libere copii | puțin probabil | un test | plafonul în brut: nimic |
| Bursa de rezident | necunoscut | **nimic** | |
| Neangajat | – (golden compară doar activii) | da, fără brut | constatarea 13 |
| CO din istoric cu sporuri permanente | **nu** (lipsește dosarul de istoric) | doar cu funcție dată de test | constatarea 14 |
| Zile lucrate negative | – | **nimic** | constatarea 8 |

„Necunoscut” = nu am deschis datele; se poate afla numărând în copie.

## 5. Câmpuri ale fișei vechi citite de calcul, fără echivalent în `IntrareAngajat`

- `LUCTURE_M5`, `ORETURE_M5` → `NRTURE_M5` (ture de 12 ore; raportul M500) – lipsesc, nu ating brutul.
- `NRCLASE`, `NRCLASESUP`, `sporuri.NRCLSP_M5` (clase de salarizare) – lipsesc, fără efect.
- `ZABSNEM` – există în baza nouă, nefolosit în calcul (ca în vechi).
- Invers: `IntrareAngajat.Activ` și `SporBaza.SumaFixa` există, dar motorul nu le citește.
- Restul câmpurilor citite până la brut au echivalent (`SAL_8_ORE`, `OREREGLUC`, `VECH_ANI`, `SP_15_PROC`, `SP_15_VAL1`,
  `CO_PLATIT`, `PREMII`, `DIFERENTE`, `PRIMA2`, `DIFCMSOC`, `DIFCMASIG`, `SUMCMP1802`, `FARA_BONUR`, `LNORMAHRAN`,
  `NORMAHRANA`, `TIPANG_O63`, `BM_MANUAL`, `DREPT_BONU`, `TIPBURSAID`, `VALBURSA_D`, `SALT201803`).
