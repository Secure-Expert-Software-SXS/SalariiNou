# Analiza programului vechi „Salarii” (Visual FoxPro 9)

Analiză făcută pe 4 decembrie 2026, pe sursele complete ale programului.

## Pe scurt

- Aplicație desktop Windows (`Salarii.exe`), care rulează pe runtime-ul Visual FoxPro 9. Microsoft a oprit
  suportul pentru Visual FoxPro în 2015.
- Salarizare completă pentru un spital public: fișe de personal, pontaj, sporuri, gărzi, concedii medicale și
  de odihnă, rețineri, state de plată, fluturași, note contabile, declarații (D112, D205, D100, L153, M500),
  rapoarte statistice (S1, S2) și exporturi pentru bănci.
- Întreținut până recent: conține reguli din OUG 63/2023, CASS pe CM din 2024 și neplata primei zile de CM.
- Folosit în producție: luna deschisă în date este septembrie 2026, cu 1.125 de fișe de personal.

## Dimensiune

| Componentă | Număr |
| --- | --- |
| Ferestre (.scx) | 302, dintre care 14 copii vechi sau de test |
| Rapoarte (.frx) | 155 |
| Tabele (.dbf) | 234 |
| Programe (.prg) | 25 |
| Linii de cod (fără comentarii și rânduri goale) | ~110.000 |
| Setări de calcul | 120 |

Fereastra centrală este **Fișe personal** (`fispers.scx`, ~12.500 de linii): introducerea datelor angajatului pe
8 pagini și calculul salariului.

## Module

Vezi `05-meniu-si-ecrane.md` pentru lista completă. Pe scurt: Configurare, Nomenclatoare, Personal,
Plafonări, Contabilitate, Tipărire (~60 de rapoarte), Export (declarații, bănci, FNUASS).

## Probleme găsite

| Problemă | Unde | Impact |
| --- | --- | --- |
| Parolele sunt doar „codate” cu o formulă simplă | `Str2Pass` în `proced.prg` | Parolele pot fi ocolite ușor |
| Date personale în fișiere DBF necriptate, pe folder partajat | `Data/Model` | Risc GDPR major |
| Logica de calcul e în codul ferestrei | `fispers.scx` | Nu poate fi testată automat |
| Setarea 79 e executată ca expresie | `btnCalculPag` | Poate rula cod arbitrar |
| Coloane și ramuri adăugate pentru fiecare lege | `fispers` (~250 de coloane) | Greu de întreținut |
| Tabele partajate prin rețea | toate | Blocaje și risc de date corupte la mai mulți utilizatori |
| Două valori greșite în grila deducerii personale | `setdeducerepersonala_2023` | Deducere aproape zero pentru unii angajați cu o persoană în întreținere |
| Cod mort: ferestre vechi, calcule în ROL | diverse | Trebuie separat ce se mai folosește |
