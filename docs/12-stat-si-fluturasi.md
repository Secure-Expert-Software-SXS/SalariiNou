# Statul de plată tipărit și fluturașii

Ultima actualizare: 7 decembrie 2026.

## Ce face programul

Din ecranul „Stat de plată” se descarcă, pentru o lună calculată, trei documente (`ServiciuDocumente`, API
`/api/spital/luna/stat-de-plata/pdf`, `.../excel`, `/api/spital/luna/fluturasi`). Sumele sunt cele păstrate la ultimul calcul,
aceleași ca pe ecran; documentele nu conțin CNP-uri, deci le poate descărca oricine din spital.

- **Statul de plată (PDF)**, A4 orizontal (`Documente/StatPlataPdf.cs`): antetul cu spitalul, luna, „Pagina x din y” și data
  calculului; pe fiecare pagină se repetă capul tabelului. Fiecare coloană are două valori (ca în programul vechi, ca să încapă
  pe lățimea paginii): salariul tarifar / zilele lucrate, salariul de bază / sporul de vechime, sporurile / orele, gărzile /
  concediul de odihnă, concediile medicale / primele, alte venituri / VENITUL BRUT, CAS / CASS, deducerea / impozitul,
  reținerile / TOTALUL DE PLATĂ, pe card / numerar, plus o coloană pentru semnătură. Pe locuri de muncă, cu totaluri.
  La final: certificarea și semnăturile din Setări („Semnăturile de pe statul de plată”, până la 4, ca `Date_Soc` din
  programul vechi, de unde se și importă).
- **Statul în Excel**: un rând pe angajat, toate coloanele, totaluri pe locuri de muncă și total general.
- **Fluturașii (PDF)**, A4 vertical, unul sub altul, fiecare întreg (`Documente/Fluturas.cs`): veniturile (cu zile, ore,
  procent) care adunate dau venitul brut; contribuțiile, impozitul și fiecare reținere pe numele ei (din nomenclator) care,
  scăzute din venitul brut, dau totalul de plată; cât se plătește pe card și cât în numerar. Deducerea personală apare doar ca
  informație. Se pot cere și pentru o singură marcă (`?marca=`). Datele fluturașilor (`.../fluturasi/date`) le verifică
  testul „spital gol”: suma veniturilor = venitul brut și venitul brut − rândurile din dreapta = totalul de plată.

Un stat de 1.120 de angajați are aproximativ 58 de pagini și se face în aproximativ o secundă (`DocumentePdfTeste`).

## Diferențe față de programul vechi

- Certificarea („Se certifică exactitatea și valabilitatea datelor…”) spunea doar suma plătită în numerar; acum spune totalul
  de plată, din care pe card și în numerar.
- Fluturașul arată separat impozitul pe indemnizația de hrană (în programul vechi intra la „Alte rețineri”).

## Biblioteca PDF și fontul

- PDFsharp/MigraDoc **6.2.4**, ultima versiune cu licența MIT (gratuită). De la 6.5 (octombrie 2026) licența e AGPL sau
  comercială: versiunea e fixată în `Salarii.Servicii.csproj` și **nu se actualizează** fără o decizie nouă. Dependența ei
  `System.Security.Cryptography.Pkcs` 8.0.1 are vulnerabilități cunoscute și e înlocuită cu o versiune reparată.
- Fontul nu e inclus în program; se ia de pe calculatorul unde rulează (`Documente/FonturiPdf.cs`): Arial pe Windows,
  Liberation Sans sau DejaVu Sans pe Linux (pachetele `fonts-liberation` sau `fonts-dejavu`), sau dosarul din variabila
  `FONTURI_PDF_DIR`. Fontul se include în fiecare PDF. **La instalarea pe Linux (cloud) trebuie instalat unul dintre ele.**

## Mai târziu

- Fluturașii trimiși pe e-mail fiecărui angajat; fluturașul din fișa angajatului.
- Alegerea locurilor de muncă pentru stat și fluturași; statul pe A3.
