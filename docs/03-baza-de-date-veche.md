# Baza de date a programului vechi

Structura completă a celor 234 de tabele (câmpuri, tipuri, număr de rânduri) este în `legacy/schema_tabele.txt`.
Aici sunt tabelele importante pentru calcul și rolul lor.

- Format: DBF Visual FoxPro, codare Windows-1250. Baza principală: `Data/Model/luna.dbc`.
- Luna de lucru: ultima dată din `Inchlun.dbf` (rădăcina programului).
- Cheia de legătură: `MARCA` (angajat pe contract). Persoana fizică: `CNP`.
- Perioade: majoritatea tabelelor de legătură au `DE_LA` / `PANA_LA` (gol = fără sfârșit).

| Tabel | Rânduri | Rol |
| --- | --- | --- |
| `fispers` | 1.125 | Fișa angajatului + rezultatele calculului lunii curente (~250 de coloane) |
| `SalariiTarifare` (alias `Sal`) | 7.388 | Istoricul salariului tarifar pe perioade |
| `sporuri` / `spang` | 36 / 3.903 | Tipuri de spor (procent sau valoare, `TIP`, `MODCALCUL`) / sporurile angajaților pe perioade |
| `sporvec` | 6 | Grila sporului de vechime (tranșe de ani, procent, gradație, grad) |
| `Functii` | 134 | Funcții, clase de salarizare, coeficienți, conducere, gărzi |
| `grade`, `gradatii` | – | Grade (funcții de conducere) și gradații (vechime) |
| `OreSpeciale` | 26.040 | Ore suplimentare 150/200/300%, noapte, absențe, penalizări, ore duble |
| `Garzi_Tip` / `Garzi_Ang` | – / 8.465 | Tipuri de gardă / gărzi efectuate pe zile și ore |
| `concedii` / `CONCANG` | – / 26.982 | Tipuri de concediu / concediile angajaților |
| `concmed` / `CONCMANG` | – / 3.897 | Tipuri de CM / certificate medicale cu bază de calcul și indemnizații |
| `retineri` / `retang` | 35 / 2.696 | Tipuri de reținere / reținerile angajaților |
| `dedang` | – | Persoane în întreținere (câmpul `PI`) |
| `parlun` | 1 | Parametrii lunii: SALMIN, SALMED, PENSSAL (CAS), CASSSAL, SOMAJSAL, PR_CAMUNIT (CAM-ul unității; CAMMUNCA e „camera de muncă”, desființată), SPORNOAPTE etc. |
| `ParametriLunari` | – | Parametri lunari suplimentari (citiți în `oApp.ParametriLuna`, vezi `GetParametriLuna` în `proced.prg`) |
| `grilaimp` | 1 | Cota de impozit (10%) |
| `setari` | 120 | Setări de calcul (vezi `04-setari.md`) |
| `state_plata` | 1.125 | Statul de plată generat |
| `istoric` | 22.101 | Arhiva lunară a salariilor (folosită la media pentru CO și CM) |
| `NoteContabile_*` | 581.016 | Note contabile |
| `utilizatori`, `utilizatori_grupe` | 17 / 4 | Utilizatori, grupe, drepturi |
| `Data/D112/*` | – | Structura declarației D112 |

## Ce se schimbă în noul model

`fispers` se desparte în: persoană, contract (marcă), încadrare pe perioade, valori de intrare ale lunii și
rezultatul calculului lunii (cu liniile de calcul, ca fluturașul să poată explica fiecare sumă).
