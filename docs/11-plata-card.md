# Plata salariilor pe card (fișierele pentru bănci)

Ultima actualizare: 7 decembrie 2026.

## Ce face programul

Ecranul „Plata pe card” (`web/src/pagini/PlataCard.tsx`, serviciul `Salarii.Servicii/ServiciuPlataCard.cs`) ia sumele
„pe card” din ultimul calcul al lunii (aceleași ca în statul de plată), le adună pe persoană (CNP), le împarte pe bănci
și dă, pentru fiecare bancă, fișierul ei:

- **Lista Excel** (orice bancă): coloanele se aleg în Nomenclatoare → Bănci (titlul și ce conține: cont IBAN, nume,
  prenume, nume complet, CNP, sumă, marcă, număr curent). Implicit: Cont IBAN, Nume, Prenume, CNP, Suma, ca la
  majoritatea băncilor în programul vechi (`banci_cfg.dbf`). Persoanele sunt în ordinea numelui; la final, totalul.
- **Fișierul de salarii BCR** (`.csv` cu „|”), după instrucțiunile BCR „Instrucțiuni de configurare fișiere de plăți
  salarii” (George Business / BCR Business 24):
  - primul rând: `Convenție|SumaTotală|ContPlătitor|Valuta|DataDocument|DataPostare|DataValuta`;
  - câte un rând pe persoană: `Suma||||IBAN|NrOrdin|Nume(≤35)|Detalii(≤140)||CNP|||N|6`;
  - doar caracterele permise de BCR (litere fără diacritice, cifre, spațiu și `/ - ? : ( ) . , ' + _ & ;`);
  - data plății cel mai devreme azi; numele fișierului `aallzzhhmm.csv`, cum recomandă BCR;
  - contul plătitor (al spitalului) e cerut și trebuie să fie IBAN valid.

Fișierele le descarcă salarizarea, contabilitatea și administratorul spitalului (politica `SpitalDeclaratii`).

## Cum se alege banca

Banca se recunoaște **după contul IBAN** din fișă (literele 5–8, ex. `RNCB` = BCR, `BTRL` = Banca Transilvania), nu
după banca aleasă în fișă: un cont BCR trecut din greșeală la „BT” ajunge tot în fișierul BCR. Codurile sunt în
nomenclatorul de bănci (câmpul „Codul băncii din IBAN”); șablonul național are 15 bănci cu codurile lor, iar importul
din programul vechi le pune după nume (`CoduriBanci.DupaNume`). Doar la numerele de card (nu IBAN) se folosește banca
din fișă, și numai în lista Excel (fișierul BCR cere IBAN).

Nu intră în niciun fișier, cu motivul și legătura spre fișă: suma negativă, persoana fără cont, conturi diferite la
contractele aceleiași persoane, cont IBAN greșit, bancă necunoscută (niciun rând din nomenclator cu acel cod).

Modificarea unei bănci (cod, coloane, cont) nu schimbă sumele, deci nu cere un calcul nou al lunii. Dacă datele
salariale s-au schimbat după calcul, ecranul arată avertismentul de la închiderea lunii.

## De lămurit (vezi `10-intrebari-pentru-specialist.md`, întrebările 34–35)

- Convenția „OPM” și valuta „ROL” din primul rând BCR sunt din exemplul BCR; de confirmat cu banca spitalului printr-un
  fișier de probă, înainte de prima plată. Instrucțiunile spun doar „moneda contului plătitor” (3 litere), iar codul monedei e
  RON din 2005; de aceea amândouă se scriu la bancă (Nomenclatoare, Bănci: „Convenția cu banca”, „Valuta contului”), fără
  program nou (auditul, D8).
- Coloanele exacte cerute de fiecare bancă a spitalului (modelul băncii).

## Mai târziu

- Fișierul CSV generic și XML ISO 20022 (pain.001), pentru băncile care le cer.
- Împărțirea plății pe surse de finanțare (programul vechi avea câte un fișier pe sursă).
- Semnăturile la finalul listei Excel (în programul vechi, din setări).

## Surse

- BCR, [Instrucțiuni de configurare fișiere de plăți salarii](https://www.bcr.ro/content/dam/ro/bcr/www_bcr_ro/Business/Electronic-banking/Instructiuni_de_configurare_fisiere_de_plati_salarii.pdf)
- BCR George Business, [Cum să încarci fișiere de plăți salariale](https://www.bcr.ro/ro/george-help/george-business/transferuri-si-ordine-de-plata/crearea-de-ordine-de-plata-multiple-prin-import-de-fisier/cum-sa-incarci-fisiere-de-plati-salariale)
- Programul vechi: `legacy/forms/expbanca.scx.txt`, tabelul `banci_cfg.dbf` (coloanele listei pe bancă).
