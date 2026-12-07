# Modulul de administrare (super-admin)

Ecranele lui Andrei: punerea în funcțiune a spitalelor și ajutorul dat lor, fără comenzi tastate. Super-adminul nu
aparține niciunui spital și nu vede datele salariale (CNP-uri, sume); vede doar starea fiecărui spital.

## Făcut (decembrie 2026)

**Lista spitalelor** (`/administrare`): numele, CUI-ul, câți angajați au contract neîncetat în luna de lucru, luna
de lucru, ultima lună închisă, câte conturi are și starea pe scurt („Neconfigurat: așteaptă importul sau șablonul”,
„Configurat, luna de lucru nepornită”, „În lucru”, „Dezactivat”, „Baza nu se poate citi”). Starea se citește din
baza fiecărui spital; o bază care nu se poate deschide apare cu mesajul ei, fără să oprească lista.

**Spital nou, pas cu pas** (`/administrare/spital-nou`):

1. Datele spitalului: numele, CUI-ul (cu sau fără „RO”; se păstrează doar cifrele, verificate cu cifra de control
   și unice între spitale; e nevoie de el în D112), adresa și codul în program. Codul se propune din nume
   („Spitalul Municipal de Test” → `sm_test`) și nu se mai schimbă după creare: e numele bazei de date
   (`salarii_<cod>`) și al cheii CNP (`<cod>.cheie`).
2. Cum începe: **din șablonul național** (parametrii legali de acum, nomenclatoarele naționale, setările obișnuite) sau
   **cu datele din programul vechi** (baza rămâne goală, pentru că importul cere o bază goală). Un spital lăsat gol se
   poate configura mai târziu din fișa lui.
3. Primul administrator al spitalului: e-mail și nume. Primește o parolă provizorie, arătată o singură dată, pe care
   o schimbă la prima intrare; el face apoi conturile colegilor.
4. Confirmare. Toate datele se verifică înainte să se creeze ceva; o greșeală deschide pasul ei.

**Fișa spitalului** (`/administrare/spitale/<cod>`): datele (numele, CUI-ul și adresa se corectează pe loc; codul
nu), starea, configurarea din șablon pentru un spital gol (cu avertismentul că după ea importul nu se mai poate face)
și conturile spitalului, cu aceleași operații ca la administratorul spitalului (cont nou cu parolă provizorie, nume
și rol, parolă nouă, blocare). Nimic nu se șterge.

Codul: `Salarii.Catalog/ServiciuAdministrare.cs`, API `/api/admin/...` (`Salarii.Api/Endpointuri.cs`,
`MapAdministrare`), ecranele în `web/src/pagini/administrare/`. Testele: `ApiMultiSpitalTeste` (verificările,
duplicatele, conturile, izolarea), testul „spital gol” prin API și prin interfață (pornesc de la punerea în funcțiune).

Consola (`src/Salarii.Administrare`) rămâne pentru instalare (primul super-admin, migrările) și pentru dezvoltare.

## Urmează

2. Importul din programul vechi din ecran: spitalul dă dosarul de date strâns într-o arhivă; programul arată ce a
   găsit și ce probleme are, apoi scrie la confirmare.
3. Importul din Excel, după un model descărcabil (angajați, contracte, încadrări).
4. Prima lună de verificare: calculul și compararea cu ce a plătit spitalul înainte, cu raport de diferențe.
5. Parametrii legali trimiși central tuturor spitalelor (decizia din 2026-12-06, varianta C).
6. Încetarea contractului: exportul complet al datelor spitalului (GDPR) și dezactivarea din ecran.
