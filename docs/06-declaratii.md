# Declarații și exporturi

Programul vechi generează declarațiile ca fișiere XML și le validează cu DUKIntegrator (validatorul ANAF).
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
