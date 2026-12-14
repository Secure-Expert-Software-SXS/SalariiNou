# Audit 02 – Setările programului vechi și greșelile lui cunoscute

Audit independent, doar prin citirea codului (nu s-a construit și nu s-a rulat nimic; testele NU au fost rulate de mine).
Căile sunt relative la rădăcina copiei de audit. „legacy fispers” = `legacy/forms/fispers.scx.txt`; „proced” =
`legacy/progs/proced.prg.txt`. Valorile „din date” sunt cele scrise în `docs/04-setari.md` (nu am deschis copia de date,
deci sunt valori declarate, neverificate de mine în DBF).

## Partea A – Setările numerotate (tabelul `setari`)

### A.0 Este `docs/04-setari.md` complet?

- Accesul la setări în codul vechi: funcția `Get_Setare_Id(n)` (`proced:149–369`), 369 de apeluri. Întoarce `val_n` dacă
  nu e gol, altfel `val_C`; ambele goale = 0 numeric; setare inexistentă = −1 (`proced:238–241`). Pe lângă ea, acces
  direct: `Locate For Id = 51/52` (legacy fispers:9962, 9968 – formula sindicatului), `Locate For id = 53`
  (fispers:1732), `Update Setari ... Where Id = 96/128/135/138/140` (ferestre de export) și
  `setoptiuniaplicatie.prg.txt:27–143` care creează la pornire setările 131–133, 138–141, 150, 152–159.
- Numerele folosite efectiv în cod (enumerate cu grep): 1–7, 9–12, 51–67, 69–72, 74–118, 120–140, 142–158.
  Toate sunt în `docs/04`. **Nicio setare folosită în cod nu lipsește din document.**
- În document, dar **nefolosite nicăieri în codul vechi**: 8 (garanții), 68 (șomaj pensionari), 73 (formula Venit net 1),
  141 (versiune D100), 159 (diagnostice excluse la neplata zilei 1) – doar create/descrise, niciun `Get_Setare_Id`.
  Setarea 150 e citită doar într-un comentariu (fispers:4099–4100); lista e scrisă în cod (fispers:4101–4102).
- Documentul spune „120 de setări”: tabelul are 120 de rânduri (1–12, 51–118, 120–159; 119 nu există). Corect.
- Observație: titlul din `docs/04` „modifică regulile de calcul și exporturile” e corect, dar documentul nu spune la
  nicio setare scoasă DE CE a fost scoasă; noul program are 44 de setări cu `NumarVechi` (`src/Salarii.Domeniu/SetariSpital.cs:119–167`),
  restul de 76 ajung doar în tabelul `setari_program_vechi` (`src/Salarii.Import/ImportEntitati.cs:279`), care **nu e citit
  de nimic** în afara importului/exportului (`src/Salarii.Date/DateSpital.cs:39,74,190`).

### A.1 Tabelul setărilor

Stări: **echivalent** (motorul nou o citește și o folosește la fel – cu fișier:linie), **importată dar nefolosită**,
**scoasă motivat** / **scoasă nemotivat** (nu am găsit un motiv scris), **lipsește**.
Coloana „Ramură neverificată” = ce NU a putut exersa testul golden din cauza valorii din date.

| ID | Ce face în programul vechi (utilizare reală) | Echivalent în noul program | Stare | Ramură neverificată de golden / observații |
| --- | --- | --- | --- | --- |
| 1 | Id reținere „pensie alimentară”: coloană separată în state/recapitulații (`generare_state_plata.scx.txt:290`, `rap_rec_retineri.scx.txt:368`) | nimic; reținerile se grupează după tipul lor din nomenclator | scoasă nemotivat (doar raportare) | – |
| 2 | Id reținere CAR (`rap_rec_retineri.scx.txt:372`, `rap_recapitulatie.scx.txt:1516`) | nimic | scoasă nemotivat (raportare) | – |
| 3 | Id reținere SMSR: deducere la impozit și anularea sindicatului (legacy fispers:10012, 10017–10033) | `TipRetinereSmsr` → `SetariCalcul.IdRetinereSmsr` (`ConversieMotor.cs:633`), citit în `CalculSalariu.Contributii.cs:173–174` | echivalent | În date 25. Vezi 86/87. |
| 4 | Id reținere Colegiul Medicilor: verificarea cotizațiilor (fispers:1672), avertizare la modificare (fispers:11815), rapoarte | nimic | scoasă nemotivat | Funcția „verificare cotizații colegii” (fispers:1667–1710) lipsește. |
| 5 | Id reținere Colegiul Biochimiștilor (fispers:11815, rapoarte) | nimic | scoasă nemotivat | – |
| 6 | Id concediu de odihnă (`situatie_concedii.scx.txt:184`) | tipul concediului (`TipConcediu.Odihna`) | scoasă motivat (tipul e în nomenclator) | – |
| 7 | Id reținere popriri (rapoarte, `generare_state_plata.scx.txt:289`) | `Retinere.Tip` („POPRIRI”, `CalculSalariu.Plata.cs:53`) | scoasă motivat (după tip) | – |
| 8 | Id reținere garanții – **nefolosită în cod** | – | scoasă motivat (moartă) | – |
| 9 | Id reținere chirii (`generare_state_plata.scx.txt:293`) | `Retinere.Tip` („CHIRII”, `Plata.cs:51`) | scoasă motivat | – |
| 10 | Id reținere OAMR (fispers:1673 verificare cotizații; rapoarte) | nimic | scoasă nemotivat | – |
| 11 | Id reținere avans CO (`rap_rec_retineri.scx.txt:354`) | bifa `AvansConcediu` a reținerii (`Plata.cs:22`) | scoasă motivat | – |
| 12 | Id reținere FSMAPR: deducere la impozit, anularea sindicatului (fispers:10042–10063) | `TipRetinereFsmapr` → `IdRetinereFsmapr`, `Contributii.cs:178–179` | echivalent | În date 30. |
| 51 | Formula sindicatului pentru membri fără sindicat în nomenclator (fispers:9962, `Locate For Id = 51`) | `FormulaSindicatMembri`; `ConversieCalcul.cs:288`, `Contributii.cs:510–538` | echivalent | Formula se evaluează cu `FormulaSimpla`, nu cu macro FoxPro. |
| 52 | Formula pentru nemembri (fispers:9968) – „SalBazaZl * 0.8 / 100” | `FormulaSindicatNemembri`; `ConversieCalcul.cs:283` | echivalent | **Atenție**: toți nemembrii au formula cu `SALBAZAZL`, deci intră sub excepția „sindicat din istoric” a testelor (constatarea 2). |
| 53 | Lista gradelor de handicap scutite de impozit (fispers:1732 listare, 6431 bifă); calculul folosește de fapt `Handicap_Grade.Scutit_Imp` (fispers:9626–9627) | `GradHandicap.ScutitImpozit` → `IntrareAngajat.ScutitImpozit` (`Contributii.cs:21`) | scoasă motivat (înlocuită de nomenclator) | – |
| 54 | Tip spor „8a” (recapitulație, `rap_recapitulatie.scx.txt:116`, stat funcții M3) | nimic | scoasă nemotivat (raportare) | – |
| 55 | Tip spor „8b” (idem :117) | nimic | scoasă nemotivat | – |
| 56 | Tip spor „titlu științific” (fispers:3569 – citit, dar variabila nu mai e folosită după; recapitulație :118) | nimic (doctoratul se recunoaște după abrevierea „SpDoctorat”, `Sporuri.cs:257`) | scoasă motivat pentru calcul | – |
| 57 | Mod de afișare a statelor (31 de utilizări, ex. `rap_state.scx.txt:142`; și „Completare FF” fispers:6454) | nimic; un singur format de stat | scoasă nemotivat (raportare) | În date 2. |
| 58 | Id „primă de stabilitate” (fispers:1296, `prime_stabilitate.scx.txt:191`) | nimic | scoasă nemotivat | Generarea automată a primei de stabilitate lipsește. |
| 59 | Id „primă 2%” (fispers:1404) | nimic | scoasă nemotivat | Generarea „primei 2%” lipsește. |
| 60 | **Modul de calcul al gărzilor**: 1 = `garzi_normal`, 2 = `gazi_buftea` (fispers:9444–9452); la sporurile „pe gărzi” alege împărțitorul (fispers:3407–3415) | nimic; motorul are doar `garzi_normal` (`GarziSiBrut.cs:9–64`); sporul „pe gărzi” aruncă `NotSupportedException` (`Sporuri.cs:58–64`) | **lipsește** (ramura 2 și sporul pe gărzi) | În date 1: ramura „Buftea” și sporurile cu mod de calcul „…garzi…” n-au fost niciodată exersate. Constatarea 7. |
| 61 | Id spor „prevenție 11%”: adăugare în masă (fispers:1713) | nimic | scoasă nemotivat (operație de masă veche) | – |
| 62 | Imaginea de raport pentru state (`rap_state.scx.txt:147`…) | nimic | scoasă motivat (un singur stat PDF) | – |
| 63 | Sporul suplimentar (Sp_15) se calculează și la CO (fispers:9160–9171) | `SporNoapteSiLaCO`, `OreSiConcedii.cs:25–43` | echivalent (copiat cu tot cu ciudățenii) | **Ambele ramuri neverificate**: comentariul din cod (`OreSiConcedii.cs:28–30`) spune că în copie niciun angajat nu are spor suplimentar. Zilele libere pentru copii adunate de două ori „ca acolo”. |
| 64 | Orele suplimentare la salariul de bază (1) sau la tarifar (fispers:9223–9227) | `OreSuplimentareLaSalariuBaza`, `OreSiConcedii.cs:76` | echivalent | În date 2, **și oricum e suprascrisă de setarea 80**: nicio ramură a lui 64 nu e verificată. |
| 65 | Id reținere „rate” (rapoarte) | nimic | scoasă nemotivat | – |
| 66 | Sindicatul se calculează și la prime; altfel `VenitBrut1` → `(VenitBrut1 − Prima2)` (fispers:9977–9979) | `SindicatSiLaPrima2` → `SindicatFaraPrima2`, `Contributii.cs:514–517` | echivalent | În date 1: ramura „fără Prima2” neverificată. |
| 67 | Prima2 intră în baza de șomaj (fispers:9713) | `Prima2InBazaSomaj`, `Contributii.cs:69` | echivalent | Procentul de șomaj e 0% în date: efectul pe sumă nu se vede; baza (BAZASOM) e comparată. Ramura 67≠1 neverificată. |
| 68 | Unitatea plătește șomaj pentru pensionari – **nefolosită în cod** | – | scoasă motivat (moartă) | – |
| 69 | Nr. de caractere de grupare a secțiilor (11 rapoarte) | nimic | scoasă nemotivat | – |
| 70 | Pagină nouă pe secție la tichete (`tichete_masa.scx.txt:495`) | nimic | scoasă nemotivat | – |
| 71 | Fondul de risc/accidente: baza crește cu salariul minim × zile CM (proced:2071–2076, `SumeUnitate`) | nimic (contribuția de accidente nu mai există din 2018) | scoasă motivat de lege, dar nescris | – |
| 72 | Id SMSR expirat (rapoarte) | nimic | scoasă motivat | – |
| 73 | Formula Venit net 1 – **nefolosită în cod** | – | scoasă motivat (moartă) | – |
| 74 | Id reținere avans primă de stabilitate (`expbanca.scx.txt:292`) | nimic | scoasă nemotivat | – |
| 75, 76, 151 | Id-urile sindicatelor SANITAS / TESA / Forța Legii în recapitulație (`rap_recapitulatie.scx.txt:1258`, `:1916`) | nimic; recapitulația nouă pe sindicate din nomenclator | scoasă motivat (de verificat în raportul recapitulației) | – |
| 77 | Valoarea tichetului de masă (fispers:10120; proced:1666, 2119) | `ValoareTichet`, `Contributii.cs:44` | echivalent | În date „50”. Vechiul lua numărul de tichete din `Bonuri_Masa` (se putea corecta de mână, fispers:10122); noul îl recalculează (`Contributii.cs:41–43`). |
| 78 | Baza orelor duble, evaluată ca expresie (fispers:9292–9306); împărțitorul = zilele sub-perioadei doar pentru „SalBazaRlz”/„SalBazaZL” | `BazaOreDuble`, `OreSiConcedii.cs:117–124` | echivalent **cu un defect** | În date `SalT201803`: ramurile „gol” și „salariu de bază” neverificate. **Constatarea 5**: comparația de la `:121` e sensibilă la litere mari, iar ecranul salvează cu litere mari. |
| 79 | Baza orelor de noapte, expresie FoxPro `&` (fispers:9192–9200) | `BazaOreNoapte`, `OreSiConcedii.cs:56` (doar nume de câmp) | echivalent (fără cod executabil) | În date `SalT201803`; ramura „gol = SalBazaRlz” neverificată. |
| 80 | Baza orelor suplimentare (fispers:9228–9236) | `BazaOreSuplimentare`, `OreSiConcedii.cs:77–80` | echivalent | La fel. |
| 81 | Id reținere avans: singura păstrată la cei neangajați în lună (fispers:264, 9891, 9937, 9998) | `TipRetinereAvans` → `IdRetinereAvans`, `Contributii.cs:172, 564` | echivalent | În date 14. |
| 82 | Avertizare la schimbarea sporului de vechime (fispers:5403) | avertizarea se face mereu (`CalculLuna.cs:101–112`) | scoasă motivat (mereu activă) | – |
| 83 | Mărește automat salariul la schimbarea tranșei de vechime (fispers:5405) | nimic | scoasă, cu notă „de confirmat” (`docs/02:391–392`) | În date 0. |
| 84 | Avertizare gradație eronată (fispers:5407) | `AvertizareGradatieEronata`, `CalculLuna.cs:88–99` | echivalent | – |
| 85 | Corectează automat gradația (fispers:5409) | nimic: doar semnalează | scoasă, „de confirmat” (`docs/02:391`) | **Schimbare de comportament**: în date 85 = 1, deci programul vechi corecta singur; cel nou oprește/avertizează. |
| 86 | Cine are SMSR nu plătește sindicat (fispers:10024–10036) | `SmsrAnuleazaSindicat`, `Contributii.cs:174–177` | echivalent | În date 1; ramura 0 neverificată. |
| 87 | SMSR deductibil ca sindicatul (fispers:10011–10022) | `SmsrDeductibil`, `Contributii.cs:173` | echivalent (apoi restrâns la funcția de bază, `:188`) | În date 1; ramura 0 neverificată. |
| 88 | Id CIC (`rap_statfunctii_m3.scx.txt:69`) | nimic | scoasă nemotivat | – |
| 89 | Inițiala secțiilor „Granduri” (L153, M500, S1) | nimic | scoasă nemotivat | – |
| 90 | Jurnalul aplicației pornit/oprit (proced:2258) | jurnalul de audit e mereu pornit | scoasă motivat | – |
| 91 | Cumul de funcții: contribuțiile pe CNP (fispers:9654–9668) | `CumulPeCnp`, `ConversieMotor.cs:77` → `CalculLuna.cs:38–56` | echivalent | În date 1: ramura „fără cumul” neverificată (și contrazice regula 5 din CLAUDE.md dacă ar fi oprită). |
| 92 | FSMAPR deductibil (fispers:10041–10051) | `FsmaprDeductibil`, `Contributii.cs:178` | echivalent | În date 1. |
| 93 | FSMAPR anulează sindicatul (fispers:10054–10066) | `FsmaprAnuleazaSindicat`, `Contributii.cs:179–182` | echivalent | În date 1. |
| 94, 95, 97 | Id-uri rețineri: pensie facultativă, CAR Caritas, OAMR reglare (rapoarte) | nimic | scoasă nemotivat | **94**: pensia facultativă e deductibilă la impozit după lege (art. 78 CF); nici programul vechi, nici cel nou nu o deduc – de întrebat specialistul. |
| 96 | Calea către ProCont (note contabile) | nimic (nota contabilă se exportă altfel) | scoasă motivat | – |
| 98, 106–114 | IBAN și coloanele exportului BCR (`expbanca.scx.txt:369, 553–561`) | `Banca.ContPlatitor`, `Conventie`, `ColoaneLista` (`docs/11-plata-card.md`) | scoasă motivat (mutate la bancă) | 108/109 erau expresii FoxPro evaluate (`<<...>>`). |
| 99 | Codul secției „gărzi exterioare” (S1, influențe) | nimic | scoasă nemotivat | – |
| 100 | Tipurile de gărzi neefectuate (fispers:4456, 8530; `garzi_normal` :1627) | `GarziNeplatite`, `CalculSalariu.cs:357`, `GarziSiBrut.cs:40` | echivalent | În date „8”. |
| 101 | Gărzile neefectuate = ore de penalizare (fispers:8525; 1628–1632) | `GarziNeplatiteSuntOrePenalizare`, `CalculSalariu.cs:353`, `GarziSiBrut.cs:40–48` | echivalent | În date 1; ramura 0 (garda „neefectuată” se plătește, cu semnul ei) neverificată. |
| 102 | Suma pe card = suma de plată la fiecare calcul (fispers:10249–10259) | `SumaCardEgalaCuDePlata`, `Plata.cs:65` | echivalent | În date 1; ramura „sumă pe card păstrată” neverificată. Testul golden mai și presupune card la toți (`Golden.cs:44–48`). |
| 103, 104 | Valoarea și plafonul bursei de rezident (fispers:2163–2164) | `ValoareBursaRezident`, `PlafonBursaRezident`, `Plata.cs:162–163` | echivalent | Testul nu cere să existe vreun bursier (`PlataGoldenTeste.cs:89` cere doar primele 3 cazuri). |
| 105 | Tipul unității pentru burse (`rap_burserezidentiat.scx.txt:41`) | nimic | scoasă nemotivat (raport) | – |
| 115, 116 | Anexele OUG 20/2016 – tipul unității (`functii.scx.txt:134`) | nimic | scoasă nemotivat | – |
| 117, 118 | Verificarea salariului de încadrare față de maximul funcției, OUG 20/2016 (fispers:2383–2386) | „Verificarea încadrării” (`ServiciuIncadrare`) face altă verificare (salariul funcției pe gradații) | scoasă, notată ca nefăcută (`docs/02:398`) | În date ambele 1. |
| 120 | Specialitatea implicită la introducerea gărzilor (`fp_garzi.scx.txt:157`) | nimic | scoasă nemotivat (comoditate) | – |
| 121, 126 | M500: coduri de funcții, data de început la revenirea din suspendare (`functii_edit.scx.txt:170`, `expm500.scx.txt:544`) | nimic | scoasă nemotivat (M500 nu am găsit-o în noul program) | – |
| 122, 123 | Orele unei ture și „unic pe unitate”: numărul de ture `NrTure_M5` pentru M500 (fispers:8925–8936) | nimic | scoasă nemotivat (raportare) | – |
| 124 | Plafonarea bazei CAS la N salarii medii (fispers:5427, 9754–9760) | `NrSalariiMediiPlafonareCas`, `ConversieMotor.cs:583`, `Contributii.cs:84–92` | echivalent | **În date 0: ramura de plafonare n-a rulat niciodată** în golden. (Plafonarea CAS nu mai există în lege din 2017.) |
| 125 | Plafonarea bazei CASS (fispers:5441, 9837–9843) | `NrSalariiMediiPlafonareCass`, `Contributii.cs:132–140` | echivalent | La fel, 0 în date. |
| 127 | Indemnizația de hrană lunară (fispers:9478–9479) | `NormaHranaLunara`, `GarziSiBrut.cs:118–120` | echivalent | În date „347”. |
| 128 | Procentul orelor duble; 0 = 100 (fispers:9281–9283) | `ProcentOreDuble`, `OreSiConcedii.cs:109` | echivalent | În date „100,00”. Dacă valoarea e ținută ca text cu virgulă, `ConversieCalcul.Val` citește doar partea întreagă (`ConversieCalcul.cs:567–588`, la fel ca `Val()` din FoxPro): un „150,5” ar deveni 150. Alt procent decât 100 neverificat. |
| 129, 130 | Dosarele simulării de sume compensatorii | nimic | scoasă nemotivat (funcția „sume compensatorii” lipsește) | – |
| 131 | Indemnizația de hrană intră în venitul brut (fispers:8497, 9584–9587, 10242) | `NormaHranaInVenitBrut`, `GarziSiBrut.cs:162`, `Contributii.cs:59, 370–377`, `Plata.cs:62` | echivalent | În date 1: **toată ramura „hrana în afara brutului” (131 = 0) e neverificată**: `Contributii.cs:200, 205–211, 215`, `Plata.cs:62`. |
| 132 | Hrana se adaugă la bazele CAS/CASS (doar dacă 131 = 0) (fispers:8500–8502) | `NormaHranaInContributii`, `Contributii.cs:60, 69, 79, 127` | echivalent | În date 0: neverificată. La deducerea personală hrana se adaugă ori de câte ori 131 = 0, indiferent de 132 – la fel în vechi (fispers:3786–3789) și în nou (`Contributii.cs:168`). |
| 133 | Hrana în baza CAM (fispers:8504, 9588–9590) | `NormaHranaInBazaCam`, `GarziSiBrut.cs:167–170` | echivalent | În date 1; 0 neverificat. |
| 134, 142 | Tipurile „spor handicap” și „indemnizație clinică” în state/recapitulație (`generare_state_plata.scx.txt:179, 161`) | nimic | scoasă nemotivat (raportare) | – |
| 135, 138, 140 | Căi: export Excel, **dosarul lunilor din istoric**, export D100 | 135, 140: nimic. **138**: `ParametriLuna.SporuriPermanenteIstoric` există (`ParametriLuna.cs:175`), dar **nu îl completează nimeni** | 138: **lipsește în fapt** | Constatarea 4: media concediului de odihnă din ultimele 3 luni nu include sporurile permanente. În copie dosarul lipsea, deci golden a comparat 0 cu 0. |
| 136, 137 | Tipurile sporului Covid (zile / gărzi) (fispers:3180–3181) | `TipSporCovidZile`, `TipSporCovidGarzi`, `Sporuri.cs:73, 122, 226` | echivalent | Nu știu dacă în date mai are cineva spor Covid; niciun test nu cere să existe un caz. |
| 139 | Fondul de handicap dinainte de 2018 (`rap_centralizator_salarii_2017.scx.txt:257`) | nimic | scoasă motivat (istoric vechi) | – |
| 141 | Versiunea D100 – **nefolosită în cod** | – | scoasă motivat (moartă) | – |
| 143 | Influențe financiare – file implicite | nimic | scoasă nemotivat (raportul „influențe financiare” lipsește) | – |
| 144 | Orele unei linii de gardă (OUG 63): folosită doar dacă lipsește coloana `NrLiniiO63` (fispers:3992–4017) și la introducerea gărzii (`fp_garzi.scx.txt:192`) | `Oug63OreLinieGarda` e setare, e pusă în `SetariCalcul` (`ConversieMotor.cs:622`), dar **nu o citește nimeni** | **importată dar nefolosită** | Constatarea 9. Utilizatorul o vede în ecranul de setări și o poate schimba fără niciun efect. |
| 145 | Orele duble ale unei zile de repaus, la introducere (`orespeciale.scx.txt:151`) | nimic | scoasă nemotivat (comoditate la introducere) | – |
| 146 | OUG 63: suma asistenților proporțional cu zilele lucrate (fispers:4056–4061) | `Oug63AsistentiProportional`, `GarziSiBrut.cs:98–100` | echivalent | În date 1; ramura „suma întreagă” neverificată. |
| 147 | OUG 63: gărzi doar cu contract de bază în unitate (fispers:3976–3989) | `Oug63GarziDoarPersonalUnitate`, `GarziSiBrut.cs:82–85` | echivalent | În date 0: ramura 1 neverificată. |
| 148 | OUG 63: zilele de CO se socotesc lucrate (fispers:3922–3923) | `Oug63ZileCOSuntLucrate`, `GarziSiBrut.cs:73` | echivalent | În date 1; 0 neverificat. |
| 149 | Plafonul de net peste care se anulează hrana (fispers:8507–8508, 10172) | `PlafonAnulareNormaHrana`, `Contributii.cs:273` | echivalent | În date 6000. Testul doar afișează câți au hrana anulată, nu cere să existe cazuri (`VenitBrutGoldenTeste.cs:69`). Implicit nou 8000, ca în codul vechi. |
| 150 | Codurile de CM excluse din baza CASS – **citirea e comentată**; lista e scrisă în cod: excluse „02,03,04,11” înainte de 12.04.2024, incluse „01,07,10” după (fispers:4099–4103) | `RegulaCassConcediiMedicale` (`IntrariFiscale.cs:123–128`), `Contributii.cs:344–357` | scoasă motivat (și vechiul o ignora) | Valoarea din date („02,03,04,05,51,06,08,09,91,11,12,13,14,15”) nu a fost folosită nici de programul vechi. Lista din cod e tot fixă, nu parametru legal cu perioadă (regula 3 din CLAUDE.md). |
| 152 | CASS și pe tichete (fispers:9823–9833) | `CassPeTichete`, `Contributii.cs:129, 161` | echivalent | În date 0: neverificată. |
| 153–155 | Plafonarea sporului de doctorat: perioadă și sumă (fispers:3184–3207, 3260…) | `PlafonareDoctorat*`, `Sporuri.cs:230–234, 255–287` | echivalent | Activă în septembrie 2026 pe toată luna: ramurile cu începutul/sfârșitul plafonării în interiorul lunii (`Sporuri.cs:267–282`, cu limitele „−1 ca acolo”) neverificate. |
| 156, 157 | Perioada în care prima zi de CM nu se plătește (fispers:617–636) | `NeplataZi1DeLa/PanaLa`, `ConcediiMedicale.cs:55–75` | echivalent | Activă în date. Ramura „în afara perioadei” (`ConcediiMedicale.cs:79`, folosește `DataStartSume` salvat) neverificată. |
| 158 | Codurile de CM exceptate de la neplata primei zile; aplicate la introducerea certificatului (`fp_cm.scx.txt:434–445`) | `TipConcediuMedical.ScutitNeplataPrimaZi` (`ConversieCalcul.cs:546–551`, `ConcediiMedicale.cs:73`) | echivalent (mutat din setare în nomenclator) | Diferență: vechiul punea un motiv pe certificat la introducere; noul decide la calcul. |
| 159 | Diagnostice exceptate – **nefolosită în cod** (doar creată, `setoptiuniaplicatie.prg.txt:137–142`) | nimic | scoasă motivat (moartă) | De întrebat specialistul dacă legea are diagnostice exceptate (urgențe, grupa A): dacă da, lipsea și din programul vechi. |

**Numărătoare (120 de setări):** echivalente 44 (toate cele cu `NumarVechi`; dintre ele una – 144 – e nefolosită de motor și una – 78 – are un
defect); scoase cu motiv evident sau documentat ≈ 30; scoase fără niciun motiv scris ≈ 40 (aproape toate țin de rapoarte,
exporturi sau operații de masă); lipsă cu efect pe calcul: 60 (ramura 2 și sporul pe gărzi), 138 (sporurile permanente din istoric).

### A.2 Ramuri neverificate de testele golden (lista scurtă, cele care mișcă bani)

1. Hrana în afara venitului brut (131 = 0) și adăugată la contribuții (132 = 1).
2. Plafonarea CAS/CASS la N salarii medii (124, 125 > 0).
3. CASS pe tichete (152 = 1).
4. Sindicat fără Prima2 (66 ≠ 1); SMSR/FSMAPR nedeductibile sau care nu anulează sindicatul (86, 87, 92, 93 = 0).
5. Fără cumul pe CNP (91 ≠ 1).
6. Baze de ore altele decât `SalT201803` (78–80 goale sau „salariul de bază”); 64 = 1; procent ore duble ≠ 100.
7. Sporul suplimentar (63), în ambele ramuri – nu există niciun angajat cu el în copie.
8. Gărzi neefectuate care nu sunt ore de penalizare (101 = 0); modul „Buftea” (60 = 2); sporurile calculate pe gărzi.
9. OUG 63: 146 = 0, 147 = 1, 148 = 0.
10. Suma pe card păstrată de pe fișă (102 = 0) și angajați fără card (testul presupune card la toți).
11. Prima zi de CM plătită (în afara perioadei 156–157); plafonarea doctoratului care începe/se termină în lună.
12. Media CO din istoric cu sporuri permanente (138).
13. Suma netaxabilă la salariul minim (nicio fișă din golden nu o are – vezi Partea B, constatarea 3) și baza minimă CAS/CASS cu valoare pozitivă.

## Partea B – Greșelile cunoscute ale programului vechi (secțiunea din CLAUDE.md)

„Confirmat” = am citit codul vechi și greșeala e acolo. „Golden” = dacă datele din septembrie 2026 conțin măcar un caz
(dedus din ce compară testele strict; testele nu le-am rulat).

| # | Greșeala (CLAUDE.md) | Codul vechi – e reală? | Codul nou | Test care o acoperă | Observații |
| --- | --- | --- | --- | --- | --- |
| 1 | Grila deducerii: 0,12 în loc de 12 și 0,07 în loc de 7, la o persoană în întreținere | **Confirmat**: legacy fispers:3768 (`7.00, 0.12, 17.00…`) și :3778 (`2.00, 0.07, 12.00…`) | Formulă din parametri legali: `CalculSalariu.Contributii.cs:406–429` (`DeducereDinParametri`) | Unitar: `tests/Salarii.Teste/Calcul/CalculContributiiTeste.cs:105–106` (5300 lei/1 pers. → 480; 5800 → 280). Golden: `DEDPERS` comparat strict (`ContributiiGoldenTeste.cs:69`) ⇒ **niciun angajat din copie nu e în cele două tranșe** (dedus) | CLAUDE.md spune „testele golden vor avea diferențe explicabile la acești angajați”: în testele golden nu există nicio astfel de excepție; explicația există doar în `DiferenteProgramVechi.cs:65–68` (raportul primei luni), mai largă decât greșeala (constatarea 6). |
| 2 | `Round` urmat de `Int` la deducere; se păstrează trunchierea | **Confirmat**: fispers:3804–3805 (a doua linie o suprascrie pe prima) | `decimal.Truncate`, `Contributii.cs:429, 434` | Unitar: `ApiInchidereTeste.cs:239` (151,375 → 151), `SpitalGolTeste.cs:154`; golden strict pe DEDPERS | OK. Legea (art. 77 CF + ordin) cere rotunjire la leu în sus? – decizia e a specialistului, e notată ca atare. |
| 3 | Setarea 79 evaluată ca expresie FoxPro (`&`) | **Confirmat**: fispers:9192–9199; la fel 78 (9292–9304), 80 (9228–9236), formula tipului de gardă (1614–1618) și formula sindicatului (`&lcFormula`, 9980) | Doar nume de câmp: `OreSiConcedii.cs:247–269`; sindicat: `FormulaSimpla` (aritmetică), `Contributii.cs:510–538` | Unitar: `CalculContributiiTeste.cs:312–330` (formula refuză `Sys(2003)` etc.) | OK ca securitate. Efect secundar: constatarea 5 (litere mari/mici la `BazaOreDuble`). |
| 4 | Gărzile de după o schimbare de salariu intră de două ori în brut | **Confirmat**: `garzi_normal`, fispers:1651–1664 (`Replace Garzi With nSuma01` pe prima perioadă, cu totalul) | `GarziSiBrut.cs:52–62`: fiecare sub-perioadă cu gărzile ei | Unitar: `CalculVenitBrutTeste.cs:262–274`. Golden: `VENITBRUT1`/`GARZI` comparate strict, cazul nu e cerut (`VenitBrutGoldenTeste.cs:97–104`, `cazuri.Take(7)`) ⇒ **niciun caz în copie** (dedus) | Explicația din raportul primei luni (`DiferenteProgramVechi.cs:69–76`) are marja prea largă (constatarea 6). |
| 5 | Sindicatul calculat cu `SalBazaZl` de acum 3 luni la cei cu CO | **Confirmat, cu mecanismul**: `SetValoareSalariuPentruCoIstoric` (fispers:3012–3068) face `Scatter Memvar` pe cursorul `cIstoric` (ordonat descrescător, ultimul rând = a treia lună în urmă), ceea ce suprascrie variabila `SalBazaZl` a calculului; formula se evaluează apoi la 9980 cu aliasul pe `Setari`/`Sindicate`, deci ia variabila | `Contributii.cs:504–538`: `SalariuBazaZileLucratoare(s)` al lunii | Unitar: `CalculContributiiTeste.cs:174`. Golden: excepție **fără limită** (`Golden.cs:176–178`, `ContributiiGoldenTeste.cs:70–77`, `PlataGoldenTeste.cs:21–34`) | **Constatarea 2**. Același `Scatter Memvar` suprascrie și `m.SalBaza`, `m.SalBazaRlz`, `m.OreLucrate`, `m.SpvProc` – nedocumentat; pe date nu se vede (aceste câmpuri sunt comparate strict). CLAUDE.md spune „la un angajat”: testul doar afișează numărul, nu îl verifică. |
| 6 | Parolele doar „codate” (`Str2Pass`) | **Confirmat**: proced:1087–1103 – o sumă `Asc(c) × 3234 × poziția`, nici măcar reversibilă, cu multe coliziuni | Importul nu citește tabelul de utilizatori (nicio clasă de utilizatori în `src/Salarii.Import/Tabele/Tabele.g.cs`); conturile noi prin ASP.NET Identity | Nu e nevoie de test (nu există cod de migrare) | OK. |
| 7 | Baza minimă CAS/CASS nu scădea suma netaxabilă | **Confirmat**: fispers:9785 și 9853 (`lnSalMinimEc / ZileLunaL * …`, fără scădere) | `Contributii.cs:54–57` | Unitar: `CalculContributiiTeste.cs:273–297`. Golden: excepția `bazaMinimaRedusa` (`ContributiiGoldenTeste.cs:21–27, 51–54`) | Excepția golden acoperă doar cazul „vechi > 0, nou = 0”; ⇒ în copie **nimeni nu are bază CAS/CASS a unității pozitivă în noul calcul** (dedus): ramura `Contributii.cs:97–114, 143–160` cu valori pozitive e verificată doar unitar. |
| 8 | CAS pe CM rotunjit pe certificat; boala profesională (04) avea CAS | **Confirmat**: `plafonarecas_201801_201806`, fispers:2630 (CAS pe fiecare rând de certificat), :2634 (doar „02”, „03” puse pe 0), :2650–2655 (suma rotunjirilor) | `CasPeCertificate`, `Contributii.cs:314–323` (o rotunjire; 02, 03, 04 fără CAS) | **Niciun test unitar** pentru „o singură rotunjire” și **niciun test** pentru codul 04 (în `tests/…/Calcul` nu apare „04”); golden: toleranța `Golden.cs:80–87` | Constatarea 8. La codul 04, baza CAS-CM scade cu toată indemnizația: diferență mare față de vechi, care **nu** e acoperită de explicația `RotunjireCasCm` (ar apărea ca neexplicată – corect, prudent). |
| 9 | D112: prima zi de CM neplătită numărată ca zi lucrată | **Confirmat parțial**: `expd112.scx.txt:785, 904` – zilele lucrate = `ZileLucrate − zilele de CM plătite`; ziua neplătită nu e în zilele plătite, deci rămâne „lucrată” | `src/Salarii.Calcul/D112/CalculD112.cs` (zilele neplătite scoase din B1_15/B1_6) | Unitar: `CalculD112Teste.cs:199…, 299, 603`; golden: `D112GoldenTeste.cs:228–233` | – |
| 10 | Sindicat/SMSR/FSMAPR scăzute din baza impozitului la orice contract | **Confirmat**: fispers:10069 (fără verificarea funcției de bază) | `Contributii.cs:188` (`contractBaza`: „CONTRACT DE MUNCA” + „PRINCIPAL”, `:20`) | Unitar: `CalculContributiiTeste.cs:158–172`. Golden: toleranța `Golden.cs:88–92` | **Constatarea 3** (toleranța e de ~10 ori mai largă decât efectul). `DeduceriInAfaraFunctieiDeBaza` (`DiferenteProgramVechi.cs:107–108`) nu cuprinde cotizația de sindicat a membrului de pe un contract secundar: acel caz ar apărea ca neexplicat (prudent). |
| 11 | D112: `B_sanatate`, `B_brutSalarii` = 0; contractele suspendate toată luna nedeclarate; CAM = `PR_CAMUNIT` | **Confirmat, cu nuanță**: `expd112.scx.txt:150–152` apelează `Export_Angajator` ÎNAINTE de `Export_Angajat` (apelul corect e comentat), deci numărătoarea din `Asigurat` (:327–347) găsește 0 la primul export; la un al doilea export ar ieși completate. Contractele: `Where (Activ)` (:4093). CAM: `Cam_Val` cu `ParLun.Pr_CamUnit` (proced:1630–1631) | `CalculD112.Angajator.cs:103–108`; `VerificareD112.Angajator.cs:170–184`; `ConversieCalcul.cs:466` | Unitar: `CalculD112Teste.cs:461, 511, 540–550`; golden: `D112GoldenTeste.cs:126–129, 521–531` | Golden acceptă **orice** valoare nouă > 0 la `B_BRUTSALA` când cea veche e 0 (nu compară cu nimic); corectitudinea vine doar din regula ANAF verificată intern și din DUKIntegrator. |
| 12 | Suma netaxabilă rămânea în baza CAM | **Confirmat**: `lnBazaCam`, fispers:9583–9590, nu e redusă nicăieri | `Contributii.cs:26–29` | **Niciun test unitar pe `BazaCam`**; doar `SpitalGolTeste.cs:474` (CAM pe spital). Golden: `BAZACAM` strict (`VenitBrutGoldenTeste.cs:77`) ⇒ **nimeni din copie nu are sumă netaxabilă** (dedus) | Constatarea 4: toată regula „salariul minim cu 200 de lei netaxabili” (CAS, CASS, impozit, CAM, zile proporționale) e neverificată pe date reale. |
| 13 | Vărsământul pentru handicap și câmpurile D100 scoase din schemă | **Confirmat**: proced:1633–1659 (`Round(total × HandSoc / 100, 0)`, fără prag, persoane distincte pe CNP); `expd100.scx.txt:211–213` (`suma_spons`, `suma_AMEF`, `suma_bonif`) | `src/Salarii.Calcul/FondHandicap.cs`, `D100/FisierD100.cs` | `FondHandicapGoldenTeste.cs` (zile și normă pe contract); suma veche și cea nouă sunt doar **afișate**, nu comparate (`:80–84`) – firesc, regula s-a schimbat | Toleranțe: gărzi (`:52–59`), ziua angajării/plecării (`:62–65`), „norma veche 0,5 și cea nouă < 1” (`:67`). Rezonabile. |
| 14 | D112 secțiunea D: `Data_CMI` = data acordării; `D_5` mutată | **Confirmat**: `expd112.scx.txt:993` (`Data_Cmi = loCm.Data_Ini`, iar `Data_Ini` = `cm_Ini.DataCertif`, :4370); :981–988 mută `DataCertif` în intervalul `[De_La, De_La + 1]` | `CalculD112.cs:359` (`DataInceputInitial`), `VerificareD112.cs:253–255` | Unitar: `CalculD112Teste.cs:346`; golden: `D112GoldenTeste.cs:315–322` | – |

### B.1 Toate excepțiile și toleranțele din testele golden (`tests/Salarii.Teste/Golden/`)

| Nr. | Fișier:linie | Ce se exclude / se tolerează | Risc |
| --- | --- | --- | --- |
| 1 | `Golden.cs:32` | Toate testele golden se sar fără `DATA_DIR` | Pe un calculator fără copie „totul trece” fără nicio comparație. |
| 2 | `Golden.cs:41` | Se compară doar fișele `ACTIV` | Firesc; dar foștii angajați cu sume în lună (plecați în cursul lunii) – de verificat că sunt „activi” în date. |
| 3 | `Golden.cs:44–48` | Dacă nicio fișă nu are card, toți sunt socotiți cu card | Ramura „numerar” (`RestPlata`) nu e verificată deloc. |
| 4 | `Golden.cs:80–87, 133–134` | La cine are diferență de rotunjire CAS-CM ≠ 0: 9 câmpuri (SUMA5, CASANG_CM, VENITNET, BAZAIMP, IMPOZIT, SALNETREAL, DEPLATA, SUMACARD, RESTPLATA) acceptate dacă \|nou − vechi\| ≤ \|dif\|, **în orice sens** | Mic (1–2 lei), dar nu verifică semnul. |
| 5 | `Golden.cs:88–92, 122–123` | La cine are SMSR/FSMAPR pe alt contract decât cel de bază: BAZAIMP exact, dar IMPOZIT, SALNETREAL, DEPLATA, SUMACARD, RESTPLATA acceptate dacă \|Δ\| ≤ **toată reținerea** | Constatarea 3. |
| 6 | `Golden.cs:176–178`; `ContributiiGoldenTeste.cs:70–77`; `PlataGoldenTeste.cs:21–34` | La cine are CO/evenimente și formula cu `SALBAZAZL`: **orice** diferență la R_SINDIC, iar RETINERI/DEPLATA/SUMACARD se ajustează cu ea; numărul doar se afișează | Constatarea 2. |
| 7 | `ContributiiGoldenTeste.cs:21–27, 51–54` | `bazaMinimaRedusa`: BAZACASUN, CASUNIT, CASSSBSMIN, BAZACASSUN, CASSUNIT, CASSBSMIN excluse când vechi ∈ (0, suma] și nou = 0 | Îngust, corect. |
| 8 | `SalariuBazaGoldenTeste.cs:32–34` | ORECM nu se compară aici (se compară în alt test, ca zile plătite) | Mic. |
| 9 | `ConcediiMedicaleGoldenTeste.cs:13, 19, 35, 61–64, 71` | Doar certificatele din 2025+; doar cele cu zile de bază și procent; doar cele inițiale; se sar cele cu sub 6 luni de istoric; **se tolerează până la max(3, 5%) baze diferite** („corectate de mână”) | Mediu: 5% din certificate pot avea baza greșită fără ca testul să pice. |
| 10 | `VechimeGoldenTeste.cs:30–35, 43–53, 56` | Se sar fișele cu vechime scăzută; la cei cu gărzi se caută orice valoare a orelor anterioare care se potrivește; fără gărzi se compară doar ani/luni/zile | Mediu. |
| 11 | `VenitBrutGoldenTeste.cs:104`; `PlataGoldenTeste.cs:89` | Se cere să existe doar primele 7, respectiv 3 feluri de cazuri; „penalizări”, „CM cod 10”, „gărzi dublate”, avans CO, ajutor de deces, bursă nu sunt cerute | Aceste ramuri pot lipsi cu totul din date. |
| 12 | `D112GoldenTeste.cs:126–137` | Secțiunea A: asigurat „în plus” dacă e suspendat toată luna; `asigExc` 0→2 mereu; `asigSO` 2→1 la CM; A_13P/A_11P orice valoare nouă când vechi = 0; A_6 1→0; **A_7 orice diferență la cei angajați/plecați în lună** | A_7 și A_11P/A_13P nu sunt de fapt verificate. |
| 13 | `D112GoldenTeste.cs:171, 228–237, 256–260` | Secțiunea B: doar asigurații din ambele; B1_15/B1_6/B1_7/B3_1–3 după zilele neplătite; B4_8 ±1 dacă = ROUND(B4_7 × 25%); certificatele potrivite după marcă + prima zi | Rezonabil. |
| 14 | `D112GoldenTeste.cs:315–322` | Secțiunea D: `Data_CMI` (nou = gol), D_5, D_8 | Rezonabil. |
| 15 | `D112GoldenTeste.cs:410–424` | Secțiunea E: E3_13/E1_5 = deductibilele; E3_9/E1_2 −1 și E3_14/E3_16/E1_6 +1 **la oricine are B3**; E3_15/E3_16/E2_4 cu \|Δ\| ≤ toate deducerile din afara funcției de bază | Aceeași toleranță largă ca la nr. 5. |
| 16 | `D112GoldenTeste.cs:521–531` | Angajator: 602/F1 = diferența de impozit și 412 = diferența de CAS **calculate din chiar diferențele observate** (circular); B_BRUTSALA orice > 0; B_SANATATE = numărul; B_SAL = suspendații în plus | Totalurile angajatorului nu sunt verificate independent față de vechi. |
| 17 | `D112GoldenTeste.cs:569, 582` | Problemele de schemă pentru `asiguratD.D_8` și toate `AbatereSchema` se ignoră; se scot erorile cu „(Data_CMI)” și „CNP-ul corect al copilului” | De urmărit ca lista `AbateriSchema` să nu crească. |
| 18 | `FondHandicapGoldenTeste.cs:52–67, 80–84` | Vezi rândul 13 din tabelul B; suma nu se compară | Firesc. |
| 19 | `ImportEntitatiGoldenTeste.cs:94–96, 143` | `CampuriFisa` comparate separat (doar cele pe care le are drumul nou); card la toți | Mic. |
| 20 | `RecapitulatieGoldenTeste.cs` (tot) | **Nu compară nimic cu programul vechi**: verifică doar că totalurile noi se leagă între ele (recapitulație ↔ notă contabilă ↔ D112) | Recapitulația și nota contabilă nu au test golden propriu-zis, deși numele sugerează asta. |

## Constatări

### 1. Pensionarii sub salariul minim: unitatea plătește diferența de CAS/CASS, deși programul vechi (și legea) îi scutește
- **Gravitate:** importantă. **Verificat prin citirea codului.**
- **Unde:** `src/Salarii.Calcul/CalculSalariu.Contributii.cs:106, 110, 152, 156`; `src/Salarii.Date/ConversieMotor.cs:356–357`; `src/Salarii.Import/ConversieCalcul.cs:185–186`. Vechi: legacy fispers:9689–9692.
- **Ce se întâmplă:** în programul vechi, `If fp.Pensionar` pune `llAngScutitCas = llAngScutitCass = .T.`, deci la un pensionar cu timp parțial
  sub salariul minim unitatea NU plătește diferența până la baza minimă. În noul program `ScutitCas/ScutitCass` vin doar din gradul de handicap;
  bifa „pensionar” se folosește într-un singur loc (șomajul, `Contributii.cs:71`).
- **De ce e o problemă:** un medic pensionar reangajat cu 2 ore/zi ar costa spitalul CAS + CASS la diferența până la salariul minim, sume pe care
  legea le exceptează (Cod fiscal art. 146 alin. 5^7 lit. d și art. 168 alin. 6^1 – pensionarii pentru limită de vârstă). Schimbare tăcută: nu
  e în lista de greșeli, nu e în `docs/02` (acolo scrie doar că pensionarii nu plătesc șomaj). Testele golden nu au prins-o, deci în copie nu
  există probabil un asemenea caz (dedus).
- **Reparație:** `ScutitCas`/`ScutitCass` = grad de handicap scutit SAU pensionar (în ambele conversii, sau direct în motor); test unitar „pensionar cu
  4 ore sub salariul minim → CasUnitate = 0”. De verificat și codul excepției din D112 (`asigExc`, `CalculD112.cs:29`) pentru pensionari.

### 2. Testele golden acceptă ORICE diferență de sindicat la angajații cu concediu de odihnă
- **Gravitate:** importantă. **Verificat prin citirea codului.**
- **Unde:** `tests/Salarii.Teste/Golden/Golden.cs:176–178`, `ContributiiGoldenTeste.cs:70–77, 87`, `PlataGoldenTeste.cs:21–34, 40`;
  `src/Salarii.Calcul/DiferenteProgramVechi.cs:60–64, 114–115`.
- **Ce se întâmplă:** condiția e doar „are ore de CO sau evenimente și formula conține SALBAZAZL”. Formula nemembrilor (setarea 52) e
  `SalBazaZl * 0.8 / 100`, deci toți nemembrii care au avut măcar o zi de concediu în lună intră sub excepție – într-un spital, vara, pot fi sute.
  Diferența acceptată nu are limită, iar reținerile, suma de plată și suma pe card se „corectează” cu ea. Numărul de cazuri e doar afișat;
  CLAUDE.md afirmă „la un angajat”, dar nimic nu verifică asta. Aceeași regulă marchează diferențele ca „explicate” în raportul primei luni
  (`ServiciuComparare`).
- **De ce e o problemă:** o greșeală reală în cotizația de sindicat (alt procent, altă bază, plafon, rotunjire) la acești angajați ar trece neobservată.
- **Reparație:** testul să refacă valoarea veche: salariul `SALBAZAZL` din a treia lună în urmă din `Istoric` (tabelul e în copie; conversia citește
  acum doar `SALBAZA` și `ORELUCRATE`, `ConversieCalcul.cs:157`), aplicat formulei, și să ceară egalitate exactă cu `R_SINDIC`; plus
  `Assert` pe numărul de cazuri. În raportul primei luni, marja = |formula(salariul vechi) − formula(salariul lunii)|.

### 3. Toleranța pentru „deduceri în afara funcției de bază” e de ~10 ori mai largă decât efectul
- **Gravitate:** importantă. **Verificat.**
- **Unde:** `tests/Salarii.Teste/Golden/Golden.cs:88–92`; `D112GoldenTeste.cs:421`; `DiferenteProgramVechi.cs:52–56, 107–108`.
- **Ce se întâmplă:** baza impozitului trebuie să difere exact cu reținerea (bine), dar impozitul, netul, suma de plată, cardul și restul sunt acceptate
  dacă diferă cu cel mult TOATĂ reținerea, în orice sens. Efectul real e 10% din ea (±1 leu).
- **De ce e o problemă:** la un angajat cu SMSR de 100 de lei pe contractul de gărzi, o greșeală de până la 100 de lei la impozit sau la plată trece.
- **Reparație:** `IMPOZIT`: |Δ − rotunjit(10% × reținere)| ≤ 1 și Δ > 0; celelalte câmpuri: aceeași diferență cu semn opus.

### 4. Ramuri întregi de calcul pe care testele golden nu le-au exersat niciodată
- **Gravitate:** importantă. **Dedus din comparațiile stricte ale testelor și din valorile setărilor (nu am rulat testele).**
- **Unde / ce:** lista din A.2; cele mai riscante:
  - suma netaxabilă la salariul minim (`Contributii.cs:26–29, 360–386`) – și fără niciun test unitar pe `BazaCam`;
  - baza minimă CAS/CASS a unității cu valoare pozitivă (`Contributii.cs:97–114, 143–160`), inclusiv cele două „încrucișări” copiate din FoxPro (constatarea 10);
  - hrana în afara brutului (131 = 0), CASS pe tichete (152), plafonările 124/125;
  - sporul suplimentar (63) – codul însuși o spune (`OreSiConcedii.cs:28–30`);
  - media concediului de odihnă cu sporuri permanente (138): `ParametriLuna.SporuriPermanenteIstoric` (`ParametriLuna.cs:175`) nu e completat de nimeni
    în `src/` (nici `ConversieCalcul`, nici `ConversieMotor.cs:329–330`), deci indemnizația de CO „din istoric” (`fispers:3040–3052`: `SalBaza + ValSpi`)
    se compară fără sporuri și în producție. Testul golden a trecut pentru că în copie dosarul de istoric lipsea (0 = 0), sau pentru că media nu a
    depășit indemnizația curentă.
- **De ce e o problemă:** „testul golden trece” nu spune nimic despre aceste ramuri; la al doilea spital, cu alte setări, vor rula pentru prima oară pe bani reali.
- **Reparație:** teste unitare cu valori calculate de mână pentru fiecare ramură din A.2; pentru 138, ori se alimentează `SporuriPermanenteIstoric` din
  `SporuriCalculate` păstrate ale lunilor anterioare, ori se scrie în documentație că media CO nu cuprinde sporurile (și se confirmă cu specialistul);
  cerut dosarul de istoric (setarea 138) pentru golden pe mai multe luni.

### 5. `BazaOreDuble`: comparație sensibilă la litere, iar ecranul salvează cu litere mari
- **Gravitate:** importantă (afectează bani, dar numai la o anumită alegere în setări). **Verificat.**
- **Unde:** `src/Salarii.Calcul/CalculSalariu.OreSiConcedii.cs:121`; `src/Salarii.Servicii/ServiciuSetari.cs:156, 178`; `src/Salarii.Domeniu/SetariSpital.cs:244–250`.
- **Ce se întâmplă:** împărțitorul tarifului orar e „zilele sub-perioadei” numai dacă numele bazei este exact `"SalBazaRlz"` sau `"SalBazaZL"`. Ecranul de
  setări normalizează valoarea la litere mari (`SALBAZAZL`), iar `ValoareCamp` (`:249`) o acceptă fără deosebire de litere. Deci cu „Salariul de bază al
  zilelor lucrate” ales din ecran, baza e salariul sub-perioadei, dar se împarte la zilele întregii luni.
- **De ce e o problemă:** la un angajat venit/plecat în cursul lunii sau cu schimbare de salariu, orele duble ies mai mici decât în programul vechi.
  În copie setarea e `SalT201803`, deci golden nu vede.
- **Reparație:** `e.NumeCamp.Trim().ToUpperInvariant() is "SALBAZARLZ" or "SALBAZAZL"`; test unitar cu angajare la jumătatea lunii.

### 6. Explicațiile din `DiferenteProgramVechi` sunt mai largi decât greșelile pe care le descriu
- **Gravitate:** minoră spre importantă (afectează raportul „prima lună”, pe care contabilul se bazează ca să accepte diferențele). **Verificat.**
- **Unde:** `src/Salarii.Calcul/DiferenteProgramVechi.cs:65–68, 118–120` (deducere), `:69–76, 126` (gărzi), `:84–88` (`Acopera`).
- **Ce se întâmplă:**
  - `InTransaGresita` nu verifică „exact o persoană în întreținere” (greșeala veche e numai acolo) și folosește `r.VenitBrut`, nu venitul la care s-a
    căutat tranșa (cu hrana, dacă 131 = 0); marja e toată diferența de deducere, aplicată la impozit și la plată (efectul real e 10%);
  - `GarziDublate`: marja = toate gărzile de după schimbare, aplicată la fel la venit brut, CAS, CASS, impozit, de plată (efectele reale: 100%, 25%, 10%, ~6,5%, ~58%);
  - `Acopera` adună marjele și nu se uită la semn: o diferență în sensul opus greșelii vechi e tot „explicată”.
- **De ce e o problemă:** la un angajat care are una din aceste situații, o altă greșeală (a noului program sau a datelor importate), de mărime comparabilă,
  apare cu textul liniștitor „explicat de o greșeală a programului vechi”.
- **Reparație:** fiecare explicație să calculeze diferența AȘTEPTATĂ, cu semn, pe fiecare sumă (ex. gărzi: +G la brut, +rot(25% G) la CAS …) și să accepte
  doar ±1 leu în jurul ei; `InTransaGresita` să primească numărul de persoane și venitul folosit la grilă.

### 7. Sporurile calculate „pe gărzi” și modul de gărzi „Buftea” (setarea 60) lipsesc
- **Gravitate:** importantă pentru un spital care le folosește; fără efect pe spitalul de referință. **Verificat.**
- **Unde:** `src/Salarii.Calcul/CalculSalariu.Sporuri.cs:58–64` (`NotSupportedException`), `Intrari.cs:105` (`EsteLaGarzi`); vechi: fispers:3390–3428, 9444–9452.
- **Ce se întâmplă:** un spor al cărui mod de calcul conține „garzi” (în afara celui Covid) oprește calculul angajatului („Necalculat”); setarea 60 nu există
  în noul program și nu e trecută nicăieri ca „scoasă”.
- **De ce e o problemă:** cerința e „toate funcționalitățile programului vechi”; nomenclatorul de sporuri importat poate conține asemenea sporuri, iar
  problema apare abia la calcul.
- **Reparație:** implementarea după fispers:3390–3428 (cu împărțitorul din setarea 60) sau, dacă se renunță, o verificare la import/nomenclator și o notă
  în `docs/04` și `docs/07`.

### 8. CAS pe concediile medicale: nici „o singură rotunjire”, nici codul 04 nu au test propriu
- **Gravitate:** minoră. **Verificat (căutare în `tests/`).**
- **Unde:** `src/Salarii.Calcul/CalculSalariu.Contributii.cs:314–323`; toleranța `tests/Salarii.Teste/Golden/Golden.cs:80–87`.
- **Ce se întâmplă:** regula nouă e verificată doar indirect (D112: B4_8 = ROUND(B4_7 × 25%)) și prin toleranța golden, care acceptă diferențe în orice sens
  pe 9 câmpuri. Pentru boala profesională (cod 04) nu există niciun test, iar schimbarea față de vechi e mare (toată baza).
- **Reparație:** două teste unitare (două certificate cu rotunjiri care diferă; un certificat 04 → `CasCm = 0`), iar în golden toleranța cu semn.

### 9. Setarea „orele unei linii de gardă” (144) se poate modifica, dar nu o folosește nimic
- **Gravitate:** minoră. **Verificat (căutare în tot `src/`).**
- **Unde:** `src/Salarii.Date/ConversieMotor.cs:622` (singura utilizare), `src/Salarii.Domeniu/SetariSpital.cs` (`Oug63OreLinieGarda`).
- **Ce se întâmplă:** numărul de linii OUG 63 se scrie de mână la fiecare gardă (`ServiciuLuna.cs:212, 224`) și se adună (`GarziSiBrut.cs:88`). În vechi,
  setarea propunea numărul de linii la introducere (`fp_garzi.scx.txt:192`) și era rezervă la calcul (fispers:3992–4017).
- **De ce e o problemă:** contabilul schimbă o setare și nu se întâmplă nimic; în plus, comoditatea veche (liniile propuse din ore) a dispărut.
- **Reparație:** la introducerea gărzii, liniile propuse = ore / setare; sau scoasă din ecran.

### 10. Ciudățenii ale programului vechi copiate cu bună știință, fără confirmare scrisă a specialistului
- **Gravitate:** minoră fiecare; împreună merită o trecere cu specialistul. **Verificat (comentariile din cod spun „ca în FoxPro”).**
- `Contributii.cs:103` – la CAS-ul unității se scade **CASS-ul** unității de pe celelalte contracte; `:149` – invers (vechi: fispers:9791, 9859);
- `Contributii.cs:156` – indicatorul „CASS sub minim” se uită la scutirea de **CAS** (vechi: fispers:9865);
- `OreSiConcedii.cs:34` – zilele libere pentru copii adunate de două ori la sporul de noapte pe CO;
- `OreSiConcedii.cs:88–90` – câmpurile numite „ore 150/200/300” se plătesc cu 175% / 200% / 250% (vechi: fispers:9243–9245) – denumirile din ecran trebuie să spună procentul adevărat;
- `GarziSiBrut.cs:136` – `SumCmp1802` adunată pe fiecare sub-perioadă; `CalculSalariu.cs:493–507` – salariul de merit în sumă fixă adunat pe fiecare sub-perioadă;
  `CalculSalariu.cs:476–477` – indemnizația de conducere „sumă fixă” tratată ca procent;
- `Sporuri.cs:262–282` – împărțirea plafonării doctoratului „cu limitele −1 de acolo” (o zi poate rămâne în afara ambelor bucăți);
- `OreSiConcedii.cs:121` – excepția scrisă de mână pentru marca 52 în decembrie 2020 a fost scoasă (corect), fără notă în documentație.
- **De ce e o problemă:** la o schimbare de salariu în lună (exact situația în care vechiul program avea deja o greșeală recunoscută la gărzi) aceste
  reguli dau sume dublate; au fost păstrate pentru că golden se potrivește, nu pentru că cineva a confirmat că sunt corecte.
- **Reparație:** o listă scurtă în `docs/10-intrebari-pentru-specialist.md`, cu câte un exemplu numeric.

### 11. Setări cu efect asupra muncii zilnice, scoase fără nicio notă
- **Gravitate:** minoră (nu schimbă sume), dar contează pentru „toate funcționalitățile”. **Verificat.**
- **Ce:** 85 (în date = 1: programul vechi corecta singur gradația; cel nou doar semnalează, iar problema apare în lista de la calcul) și 83 – notate
  „de confirmat” în `docs/02:391–392`; 117/118 (verificarea OUG 20/2016) – `docs/02:398`; 4/10 (verificarea cotizațiilor la colegii, fispers:1667–1710);
  58/59/74 (generarea primei de stabilitate și a primei de 2%); 61 (adăugare în masă a sporului de prevenție); 121–123, 126 (M500); 129/130 (sume
  compensatorii); 143 (influențe financiare); 57/62/69/70 (formatele statelor). `docs/04` nu spune la niciuna „scoasă, pentru că…”.
- **Reparație:** o coloană „soarta în noul program” în `docs/04` (tabelul A.1 de mai sus poate fi punctul de plecare) și decizia lui Andrei pentru fiecare
  funcție nepreluată.

### 12. Mărunte
- **Minoră, verificat:** `ConversieCalcul.cs:497` – plafonul de anulare a hranei: valoarea numerică 0 devine 8000; în vechi (fispers:8507–8508) 0 rămânea 0
  (hrana anulată la toți). Diferență doar la o setare completată greșit.
- **Minoră, verificat:** setarea 150 – `docs/02:89` spune „mai puțin codurile din setarea 150”; în realitate și vechiul, și noul folosesc liste fixe
  (fispers:4101–4103; `IntrariFiscale.cs:123–128`). Regula ar trebui să fie parametru legal cu perioadă (regula 3 din CLAUDE.md), nu valoare implicită în cod.
- **Minoră, verificat:** tabelul `setari_program_vechi` e scris la import „pentru rapoartele și exporturile din etapa 4” (`docs/04:10`), dar niciun raport
  nu îl citește; conține căi de dosare de pe calculatorul vechi (96, 129, 130, 135, 138, 140) – date fără folos care rămân în baza spitalului.
- **Minoră, verificat:** CLAUDE.md, greșeala 11 – `B_sanatate`/`B_brutSalarii` nu „rămâneau 0” mereu: erau 0 la primul export al lunii și completate la
  un al doilea (ordinea apelurilor, `expd112.scx.txt:150–152`). Fără efect asupra noului program.
- **Minoră, verificat:** `RecapitulatieGoldenTeste` nu compară cu programul vechi (vezi B.1, nr. 20); `docs/13` și CLAUDE.md nu ar trebui să lase impresia
  că recapitulația și nota contabilă sunt verificate „golden”.
- **Întrebare pentru specialist (bănuială, neverificată în lege):** pensia facultativă (setarea 94) nu se deduce la impozit nici în vechi, nici în nou;
  diagnosticele exceptate de la neplata primei zile de CM (setarea 159) nu au fost niciodată implementate.

## Rezumat în cifre

- 120 de setări în `docs/04`; documentul e complet față de cod (nicio setare folosită nu lipsește). 5 sunt moarte în codul vechi (8, 68, 73, 141, 159),
  una e ignorată de codul vechi (150).
- 44 au echivalent cu nume în noul program (+ 158 și 150 mutate în nomenclator/parametri): 42 folosite la fel, 1 nefolosită (144), 1 cu defect (78).
- ~76 există doar în `setari_program_vechi`: ~30 scoase cu motiv evident, ~40 fără motiv scris (rapoarte, exporturi, operații de masă), 2 lipsă cu efect
  pe calcul (60, 138).
- 14 greșeli cunoscute: toate 14 confirmate în codul vechi (una cu nuanță – nr. 11; una parțial – nr. 9); toate tratate în codul nou; 2 fără test
  unitar direct (nr. 8, nr. 12 pe `BazaCam`); 4 nu au niciun caz în datele golden (nr. 1, 4, 12 și codul 04 de la nr. 8).
- 20 de excepții/toleranțe în testele golden (tabelul B.1); 3 sunt prea largi (nr. 5, 6, 16) și una e o „verificare” care nu compară cu vechiul (nr. 20).
- 12 constatări: 0 critice, 6 importante (1, 2, 3, 4, 5, 7), 6 minore.
