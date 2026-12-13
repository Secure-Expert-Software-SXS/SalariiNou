# Declarații și exporturi

Programul vechi generează declarațiile ca fișiere XML și le validează cu DUKIntegrator (validatorul ANAF). Programul nou
le verifică singur (schema și regulile ANAF), iar testele trec fișierele D112 și D100 și prin DUKIntegrator, când e pe
calculator (`tests/Salarii.Teste/DukIntegrator.cs`, `docs/09-d112.md`, „Fișierul XML”). DUKIntegrator se descarcă de pe
anaf.ro (varianta cu Java inclus) în `Documente ANAF/DUKIntegrator/dist`, lângă proiect, în afara git.
Noul program trebuie să genereze aceleași fișiere, pe ultima versiune de structură publicată de ANAF și de
instituțiile respective. Structurile XSD se descarcă de pe site-urile oficiale la momentul implementării.

| Export | Destinație | Cod vechi |
| --- | --- | --- |
| D112 | ANAF: contribuții și impozit pe salarii, lunar | `legacy/forms/expd112.scx.txt`, tabelele din `Data/D112` |
| D205 | ANAF: declarație informativă anuală | `expd205.scx.txt`, tabelele `DECLARATIE205*` |
| D100 | ANAF: obligații de plată | `expd100.scx.txt` (setările 140–141) |
| L153 | Raportare salarizare sector public (Legea 153/2017) | `expl153.scx.txt`, tabelele `DeclaratieL153*`, `NomenclatorL153_*` |
| M500 | Raportare personal sanitar | `expm500.scx.txt`, tabelele `DeclaratieM500*`, `NomenclatorM500_*` |
| Bancă | Plata salariilor (inclusiv format BCR) | `expbanca.scx.txt` (setările 98, 106–114) |
| FNUASS | Concedii medicale plătite din fond | `exp_fnuass.scx.txt` |
| Transparența veniturilor | Publicare salarii pe funcții | `exp_transparentaveniturisalariale.scx.txt` |
| S1, S1 trimestrial, S2 | Statistică INS | `rap_s1*`, `rap_cercetarestatistica_*` |

Ordinea recomandată în noul program: D112, export bancă, state de plată și fluturași, apoi restul.

## Ce nu mai trebuie (verificat decembrie 2026)

- **D205 pentru salarii:** din veniturile anului 2016, salariile nu se mai declară în D205, ci nominal în D112
  (Codul fiscal; confirmat de ANAF și de presa de specialitate). Programul vechi a făcut D205 ultima dată pentru 2015.
  D205 rămâne pentru alte venituri cu impozit reținut la sursă (dividende, dobânzi, premii), pe care un spital nu le
  plătește prin salarizare. Nu se face.
- **Exportul FNUASS** (`exp_fnuass`: anexele 3A, A2, 3B): declarația dinainte de D112 (contribuția de 6,5%). Concediile
  medicale se declară acum în D112, secțiunea D. Cererea de recuperare a sumelor din FNUASS e un formular pe hârtie sau
  PDF, fără format electronic stabilit. Nu se face (eventual, mai târziu, un raport cu certificatele de recuperat).

## Făcute

- **D112**: `docs/09-d112.md`. **Plata pe card**: `docs/11-plata-card.md`.
- **D100, codul 810** (`expd100`): vărsământul lunar pentru persoanele cu handicap neîncadrate (Legea 448/2006 art. 78).
  Făcut (13 decembrie 2026): socoteala după lege, nota contabilă, recapitulația, lista lunară, fișierul și ecranul lui;
  detalii în `docs/20-fond-handicap-d100.md`.
- **Transparența veniturilor salariale** (Legea 153/2017 art. 33): lista pe funcții, între listele lunare; detalii în
  `docs/16-liste-lunare.md`.

## Ce rămâne

- **L153** și **M500**: raportările anuale ale salarizării din sectorul public și ale personalului sanitar (de verificat
  dacă și în ce format se mai cer).
- **Statistica INS** (S1, S1 trimestrial, S2).
