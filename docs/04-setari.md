# Setările programului vechi (tabela `setari`)

Lista completă a celor 120 setări care modifică regulile de calcul și exporturile. Valorile sunt cele din luna curentă a spitalului (IBAN-urile sunt mascate). În noua versiune fiecare setare devine o opțiune cu nume, tip, descriere și perioadă de valabilitate.

Cum se citesc în cod: `Get_Setare_Id(<ID>)` din `legacy/progs/proced.prg.txt`.

**În noul program** (decembrie 2026): setările folosite de calcul au nume, tip, explicație și valoare implicită
(`src/Salarii.Domeniu/SetariSpital.cs`; fiecare păstrează numărul vechi, `NumarVechi`). Importul le traduce din
numerele de mai jos (`Salarii.Import/SetariDinProgramulVechi.cs`); toate setările vechi se păstrează și ca referință,
în tabelul `setari_program_vechi`, pentru rapoartele și exporturile din etapa 4. Detalii în `08-model-date.md`.

| ID | Descriere | Valoare numerică | Valoare text |
| --- | --- | --- | --- |
| 1 | Id pentru pensia alimentara | 35 |  |
| 2 | Retinere CAR | 4 |  |
| 3 | id-ul pentru Retinere SMSR | 25 |  |
| 4 | id-ul pentru Retinere Colegiul Medicilor | 1 |  |
| 5 | id-ul pentru Retinere Colegiul Biochimistilor | 23 |  |
| 6 | Id pentru concediu de odihna | 2 |  |
| 7 | Id pentru retinere -Popriri - | 5 |  |
| 8 | Id pentru retinere -Garantii - | 11 |  |
| 9 | Id pentru retinere - Chirii - | 6 |  |
| 10 | Id pentru retinere - OAMR - | 16 |  |
| 11 | Id pentru retinere - AVANS CO - | 12 |  |
| 12 | Id pentru retinere - FSMAPR - | 30 |  |
| 51 | Calcul Sindicat pt. membri de sindicat |  | VenitBrut1 * 1 / 100 |
| 52 | Calcul Sindicat pt. nemembri de sindicat |  | SalBazaZl * 0.8 / 100 |
| 53 | Handicap scutit de impozit |  | H3,H4,G3,G4 |
| 54 | Tip spor 8a | 81 | 81 |
| 55 | Tip spor 8b | 82 | 82 |
| 56 | Tip spor titlu stiintific | 83 | 83 |
| 57 | Mod de afisare a statelor  si recapitulatiilor | 2 |  |
| 58 | ID prima de stabilitate | 5 |  |
| 59 | ID prima 2% | 6 |  |
| 60 | Mod de calcul la garzi | 1 |  |
| 61 | id SPOR PREVENTIE 11% | 85 |  |
| 62 | imaginea de raport folosita la statele de plata | 4 |  |
| 63 | Sporul de noapte se calc si la Co(1=DA ,2=NU) | 1 |  |
| 64 | Orele suplimentare se calculeaza si la sal de meri | 2 |  |
| 65 | id pentr retinere - RATE - | 7 |  |
| 66 | Sind. se calc. si la prime(1=DA,2=NU) | 1 |  |
| 67 | Somajul se calc si la al XIII-lea sal(1=DA,2=NU) | 1 |  |
| 68 | Unit. plateste som. si pt pens. (1=DA,2=NU) | 1 |  |
| 69 | Nr. de caractere dupa care se grupeaza sectiile | 5 |  |
| 70 | Pagina noua pt fiecare sectie la tichete de masa | 1 |  |
| 71 | Fondul de risc se calc in fct de conc med | 1 |  |
| 72 | Id pentru retinere-SINDICAT MEDICI (SMSR) expirat | 0 |  |
| 73 | Formula pentru Venit Net 1 |  | VenitBrut |
| 74 | Id retinere avans prima de stabilitate | 28 |  |
| 75 | Id sindicat SANITAS | 1 |  |
| 76 | Id sindicat TESA | 2 |  |
| 77 | Valoare tichet masa |  | 50 |
| 78 | Baza de calcul pentru ore duble |  | SalT201803 |
| 79 | Baza de calcul pentru ore nopate |  | SalT201803 |
| 80 | Baza de calcul pentru ore suplimentare |  | SalT201803 |
| 81 | Id retinere - AVAS | 14 |  |
| 82 | Avertizez angajat care a schimbat sp. vech | 1 |  |
| 83 | Calculez automat noul salar la schimbarea sp. vec. | 0 |  |
| 84 | Avertizez angajat gradatie eronata (1-DA,0-NU) | 1 |  |
| 85 | Modific automat gradatia eronata (1-DA,0-NU) | 1 |  |
| 86 | Fac sindicat = 0 daca angajatul are SMSR | 1 |  |
| 87 | SMSR e tratat ca si retinere sindicat | 1 |  |
| 88 | Id CIC | 12 |  |
| 89 | Initiale sectie Granduri |  | E |
| 90 | Log aplicatie | 1 |  |
| 91 | Corectez contributii angajati la cumul functii | 1 |  |
| 92 | FSMAPR e tratat ca si retinere sindical | 1 |  |
| 93 | Fac sindicat = 0 daca angajatul are FSMAPR | 1 |  |
| 94 | Id retinere - Pensie facultativa | 27 |  |
| 95 | Id retinere CAR CARITAS | 31 |  |
| 96 | Calea catre baza de date din <PROCont> |  |  |
| 97 | Id pentru retinere - OAMR Reglare - | 33 |  |
| 98 | IBAN pentru Export salarii banca pentru BCR |  |  |
| 99 | Cod sectie GARZI EXTERIOARE |  | A2500 |
| 100 | Id-uri garzi neefectuate (pe minus) |  | 8 |
| 101 | Tratez garzile neefectuate ca ore penalizare (1/0) | 1 |  |
| 102 | La calcul salariat curent fac Suma CARD=Rest plata | 1 |  |
| 103 | Valoare bursa rezidenti | 670 |  |
| 104 | Plafon acordare bursa rezidenti | 7100 |  |
| 105 | Burse rezidenti - tipul unitatii (1-4) | 4 |  |
| 106 | IBAN unitate  - export sal. excel BCR |  |  |
| 107 | Date col. Valuta - export sal. excel BCR |  | ROL |
| 108 | Date col. Data_executie - export sal. excel BCR |  | <<parAnul>><<parnLuna>>15 |
| 109 | Date col. Detalii - export sal. excel BCR |  | Salariu <<Lower(parLunaCuv)>> <<parAnul>> |
| 110 | Date col. Comision - export sal. excel BCR |  | SHA |
| 111 | Date col. Codbn - export sal. excel BCR |  |  |
| 112 | Date col. ANAF - export sal. excel BCR |  |  |
| 113 | Date col. CodVama - export sal. excel BCR |  |  |
| 114 | Date col. Urgent - export sal. excel BCR |  | N |
| 115 | Anexa OUG 20 / 2016 - Tip unitate Anexa 1 |  | Spitale sub 400 de paturi |
| 116 | Anexa OUG 20 / 2016 - Tip unitate Anexa 2 |  | Unitati clinice, Anatomia patologica si medicina legala |
| 117 | Verific corectitudine salariu incadrare conform OUG 20/2016 | 1 |  |
| 118 | Verific cf. OUG 20/2016 - scad sp. doc 2009 | 1 |  |
| 120 | Cod specialitate garda implicit - introducere garzi | 0 | 16 |
| 121 | M500 - Coduri functii folosite unitate | 0 | [1],[3] |
| 122 | Numar implicit de ore in tura | 12 |  |
| 123 | Numar ore tura - unic la nivel de unitate | 1 |  |
| 124 | Nr. salarii medi plafonare CAS (0 - fara plafonare) | 0 |  |
| 125 | Nr. salarii medi plafonare CASS (0 - fara plafonare) | 0 |  |
| 126 | M500 - La revenire din suspendare, data inceput contract munca = data revenire din suspendare | 0 |  |
| 127 | Valoare norma de hrana |  | 347 |
| 128 | Procent calcul ore duble (%) | 0 | 100,00 |
| 129 | Cale director simulare sume compensatorii | 0 |  |
| 130 | Cale director shortcut-uri simulare sume compensatorii | 0 |  |
| 131 | Includ norma hrana in venit brut 1 - calcul CAS si CASS pentru ea (1 - Da, 0 - Nu) | 1 |  |
| 132 | Includ norma de hrana in baza de calcul a CAS si CASS si la calcul deduceri personale (1 - Da, 0 - Nu) | 0 |  |
| 133 | Includ norma de hrana in baza de calcul a CAM (1 - Da, 0 - Nu) | 1 |  |
| 134 | Tip spor <Spor handicap> | 84 |  |
| 135 | Cale export date, fisiere excel | 0 |  |
| 136 | Tip spor conditii 75% - Covid (zile lucrate) | 26 |  |
| 137 | Tip spor conditii 75% - Covid (garzi) | 27 |  |
| 138 | Cale director luni istoric | 0 |  |
| 139 | Mod calcul fond handicap anterior 2018 - 1 - Asa cum era la momentul respectiv, 2 - Cum este acum | 1 |  |
| 140 | Declaratie D100 - Cale export fisier xml | 0 |  |
| 141 | Declaratie D100 - Versiune fisier xml | 2 |  |
| 142 | Tip spor <Indemnizatie clinica> | 85 |  |
| 143 | Influente financiare - filele selectate implicit | 0 |  |
| 144 | Nr. ore linie de garda | 18 |  |
| 145 | Nr. ore duble zi repaos | 12 |  |
| 146 | OUG 63/2023 - suma asistenti, tehnicieni calculata proportional zile lucrate | 1 |  |
| 147 | OUG 63/2023 - personal ce efectueaza garzi - doar cei cu norma in unitate | 0 |  |
| 148 | OUG 63/2023 - suma asistenti, tehnicieni calculata proportional zile lucrate - zilele CO sunt asimilate zilelor lucrate | 1 |  |
| 149 | Plafon salariu net peste care se anuleaza indemnizatia de hrana | 6000 |  |
| 150 | Coduri CM excluse din baza de calcul a CASS (din 2024), separate prin <,> | 0 | 02,03,04,05,51,06,08,09,91,11,12,13,14,15 |
| 151 | Id sindicat Sindicatul National Forta Legii | 3 |  |
| 152 | Calculez CASS angajat pentru tichete (vouchere vacanta) (1 - Da, 0 - Nu) | 0 |  |
| 153 | Plafonare spor doctorat - Data inceput | 0 | 2026-02-24 |
| 154 | Plafonare spor doctorat - Data sfarsit | 0 | 2026-12-31 |
| 155 | Plafonare spor doctorat - Valoare | 0 | 500 |
| 156 | Neplata zi 1 concediu medical - Data inceput | 0 | 2026-02-01 |
| 157 | Neplata zi 1 concediu medical - Data sfarsit | 0 | 2027-12-31 |
| 158 | Neplata zi 1 concediu medical - Cod CM excluse | 0 | 07, 08, 15 |
| 159 | Neplata zi 1 concediu medical - Cod diagnostice excluse | 0 |  |
