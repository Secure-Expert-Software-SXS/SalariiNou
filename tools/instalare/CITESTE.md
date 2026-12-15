# Instalarea programului de salarizare pe serverul spitalului

Ghid pentru persoana care se ocupă de calculatoarele spitalului. Durează cam o jumătate de oră.

Programul rulează pe un server Windows al spitalului. Colegii de la salarizare și contabilitate îl deschid din browser
(Edge sau Chrome), de pe calculatoarele lor, la adresa `https://<numele serverului>/`. Datele rămân pe server.

## Ce trebuie să aibă serverul

- Windows Server 2016 sau mai nou (sau Windows 10/11), pe 64 de biți; cel puțin 4 GB de memorie și 20 GB liberi.
- **PostgreSQL 16 sau mai nou**, instalat înainte, cu installerul oficial pentru Windows de la
  <https://www.postgresql.org/download/windows/>. La instalare se alege o parolă pentru utilizatorul `postgres`;
  scriptul o cere o dată și nu o păstrează. Restul opțiunilor rămân cum le propune installerul (portul 5432).
- Portul 443 (https) liber. Dacă pe server rulează deja IIS sau alt site pe 443, se alege alt port (vezi mai jos).
- Nu e nevoie de .NET: pachetul are tot ce îi trebuie.

## Instalarea

1. Copiați pe server fișierul `Salarii-<versiune>.zip` și dezarhivați-l într-un dosar (de exemplu `C:\Instalare\Salarii`).
2. Deschideți **PowerShell ca administrator** (clic dreapta pe PowerShell, „Run as administrator”) și intrați în acel dosar:

   ```powershell
   cd C:\Instalare\Salarii
   ```

3. Porniți instalarea; în loc de adresa și numele de mai jos se pun cele ale persoanei care administrează programul
   (contul de super-admin):

   ```powershell
   powershell -ExecutionPolicy Bypass -File .\Instaleaza.ps1 -EmailSuperAdmin admin@exemplu.ro -NumeSuperAdmin "Nume Prenume" -DosarRezervaChei \\nas\salarii-chei
   ```

   `-DosarRezervaChei` e obligatoriu (dacă lipsește, scriptul îl cere): un dosar pe **alt calculator** din rețeaua
   spitalului, altul decât cel al copiilor de siguranță. Programul pune acolo cheile de criptare (vezi „Cheile” mai jos)
   și verifică în fiecare noapte că sunt toate și la fel. Contul serverului în domeniu (`NUMESERVER$`) trebuie să poată
   scrie în acel dosar partajat.

   Scriptul cere parola utilizatorului `postgres`, apoi de două ori parola contului de super-admin (cel puțin 12 caractere).
   Parolele nu apar pe ecran.

   Alte variante, dacă e nevoie:
   - dosarul copiilor de siguranță, de preferat pe alt disc sau pe alt calculator: `-DosarCopii \\nas\salarii-copii`
     sau `-DosarCopii D:\CopiiSalarii` (vezi „Copiile de siguranță” mai jos); ora copiei de noapte: `-OraCopie 02:00`;
   - alt port, dacă 443 e ocupat: `-Port 8443 -PortHttp 0` (adresa devine `https://<server>:8443/`);
   - certificatul spitalului, dacă aveți unul pentru server: `-Certificat C:\cale\server.pfx` (parola lui se cere);
   - alt dosar pentru program: `-Dosar D:\Salarii`.

4. La sfârșit scriptul arată adresa programului. Deschideți-o în browser, pe server, și intrați cu contul de super-admin.

Ce face scriptul: creează în PostgreSQL utilizatorul `salarii` (fără drepturi de administrator), copiază programul în
`C:\Program Files\Salarii`, scrie setările în `C:\ProgramData\Salarii` (accesibil doar administratorilor și programului),
creează serviciul Windows **Salarii**, care pornește singur odată cu serverul, și deschide portul în firewall (doar în
rețelele de domeniu și private). Face prima copie de siguranță, o reface de probă și programează copiile (vezi mai jos).
Dacă programul e deja instalat, scriptul nu schimbă nimic.

## Calculatoarele de la salarizare

Dacă nu ați dat un certificat al spitalului, scriptul face unul propriu pentru server. Ca browserul să nu arate
„conexiunea nu este privată”, certificatul trebuie pus pe fiecare calculator care folosește programul:

- fișierul este `C:\ProgramData\Salarii\certificat-pentru-calculatoare.cer` (nu conține nimic secret);
- pe fiecare calculator: dublu clic pe fișier, „Install Certificate”, „Local Machine”, „Place all certificates in the
  following store”, „Trusted Root Certification Authorities”; sau, în domeniu, printr-o politică de grup (GPO).

Apoi adresa programului se poate pune pe desktop, ca scurtătură.

### Certificatul https

Certificatul făcut de script e bun 5 ani; al spitalului, cât scrie pe el. Cu 30 de zile înainte de expirare, programul
arată un avertisment super-adminului și administratorului spitalului și scrie la fiecare pornire un avertisment în jurnalul
Windows (Application, sursa „Salarii.Api”). Înlocuirea:

1. Pregătiți certificatul nou, ca fișier `.pfx` cu parolă (al spitalului sau unul nou, făcut ca la instalare cu
   `New-SelfSignedCertificate -DnsName <numele serverului> -CertStoreLocation Cert:\LocalMachine\My -NotAfter (Get-Date).AddYears(5)`
   și exportat cu `Export-PfxCertificate`).
2. Puneți-l peste `C:\ProgramData\Salarii\certificat.pfx` și, dacă parola e alta, schimbați în `setari.env` linia
   `Kestrel__Endpoints__Https__Certificate__Password=`.
3. Reporniți serviciul **Salarii** și deschideți programul: avertismentul dispare.
4. Un certificat făcut de voi (nu al spitalului) se pune din nou pe calculatoarele de la salarizare, ca mai sus.

## După instalare

1. Super-adminul pune spitalul în funcțiune din pagina de administrare („Spital nou”) și face conturile colegilor.
2. **Cheile.** În `C:\ProgramData\Salarii\chei` e câte un fișier `<cod>.cheie` pentru fiecare spital (fără el, CNP-urile
   din baza de date nu se mai pot citi) și `copii-de-siguranta.cheie` (fără ea, nicio copie de siguranță nu se mai poate
   citi). Programul le pune singur și în dosarul de rezervă al cheilor (`CHEI_REZERVA_DIR` în `setari.env`, ales la
   instalare): la fiecare spital nou și la fiecare copie de noapte. O cheie care e deja acolo nu se înlocuiește niciodată.
   Cât timp cheile nu sunt toate și la fel în dosarul de rezervă, programul arată un avertisment super-adminului și
   administratorului spitalului; la fel comanda `migreaza` (și deci actualizarea). Pentru siguranță în plus, copiați
   dosarul `chei` și pe un stick păstrat încuiat. Fișierele nu se deschid și nu se trimit nimănui.
   Dacă programul a fost instalat înainte de această regulă, adăugați în `setari.env` linia
   `CHEI_REZERVA_DIR=\\nas\salarii-chei` (dosarul ales), apoi reporniți serviciul **Salarii**.
3. Nu ștergeți și nu trimiteți nimănui `C:\ProgramData\Salarii\setari.env`: conține parolele programului.

## Copiile de siguranță

În fiecare noapte (implicit la 02:00) Windows pornește copia de siguranță a tuturor datelor programului: un singur
fișier `salarii-copie-<data>_<ora>.copie`, criptat, în dosarul copiilor. Copia se verifică imediat după ce s-a scris.
Se păstrează copiile din ultimele 30 de zile și câte una pe lună (prima din lună) pentru ultimele 12 luni; cele mai vechi
se șterg singure. La 4 săptămâni, duminică dimineața, Windows face și o **probă de refacere**: reface ultima copie în
baze separate, verifică că cheile de pe server citesc datele din ea, apoi le șterge (datele de lucru nu se ating).

- **Unde.** Copiile trebuie să fie pe alt disc sau, mai bine, pe alt calculator din rețeaua spitalului (un NAS, un alt
  server). Dosarul se alege la instalare (`-DosarCopii`) sau se schimbă după, în `C:\ProgramData\Salarii\setari.env`,
  la linia `COPII_DIR=`. Copia rulează sub contul sistemului: dacă dosarul e pe alt calculator, contul serverului în
  domeniu (`NUMESERVER$`) trebuie să aibă drept de scriere în acel dosar partajat.
- **Ce verificați, o dată pe săptămână.** În dosarul copiilor, fișierul `jurnal-copii.txt` are câte o linie pentru
  fiecare copie și probă; o problemă apare cu majuscule („COPIA NU S-A FĂCUT”, „PROBA DE REFACERE NU A REUȘIT”), cu
  motivul. Sarcinile se văd și în Task Scheduler: „Salarii - copie de siguranta” și „Salarii - proba de refacere”.
  Programul arată și el, pe pagina de start a administratorului spitalului, când copia de noapte nu s-a mai făcut de
  peste o zi sau când o copie ori o probă nu a reușit: dacă vă anunță cineva de la salarizare, începeți cu jurnalul.
- **O copie în plus, oricând** (de exemplu înaintea unei schimbări pe server), din PowerShell ca administrator:

  ```powershell
  & "C:\Program Files\Salarii\consola\Salarii.Administrare.exe" copie
  ```

- **Refacerea datelor** dintr-o copie (după o defecțiune a serverului sau o greșeală mare), din PowerShell ca
  administrator. Fără `-Fisier`, scriptul arată copiile existente:

  ```powershell
  powershell -ExecutionPolicy Bypass -File "C:\Program Files\Salarii\Reface.ps1"
  powershell -ExecutionPolicy Bypass -File "C:\Program Files\Salarii\Reface.ps1" -Fisier "D:\CopiiSalarii\salarii-copie-2026-12-12_020000.copie"
  ```

  Cu `-Spital <cod>` se refac doar datele unui spital. Scriptul verifică întâi copia, cere confirmarea (REFAC), oprește
  programul, reface, pornește programul din nou. Tot ce s-a lucrat după momentul copiei se pierde. Dacă refacerea nu
  reușește, datele de dinainte rămân cum erau.
- **Pe un server nou** (după o defecțiune): PostgreSQL, apoi `Instaleaza.ps1` din pachet, cu același `-DosarRezervaChei`
  și același `-DosarCopii` (scriptul aduce singur cheile înapoi din dosarul de rezervă), apoi `Reface.ps1` cu ultima
  copie. Dacă dosarul de rezervă s-a pierdut și el, puneți întâi dosarul `chei` de pe stick în
  `C:\ProgramData\Salarii\chei`. Programul nu face o cheie nouă a copiilor cât timp în dosarul copiilor sunt copii
  vechi: ar face copiile de până atunci de necitit.

## Actualizarea (o versiune nouă a programului)

Firma trimite un pachet nou (`Salarii-<versiune>.zip`). Dezarhivați-l într-un dosar nou (nu peste cel vechi și nu în
`C:\Program Files\Salarii`) și rulați din acel dosar, într-un PowerShell deschis ca administrator, când nu lucrează
nimeni în program (programul se oprește câteva minute):

```powershell
powershell -ExecutionPolicy Bypass -File .\Actualizeaza.ps1
```

Scriptul arată versiunea instalată și pe cea nouă și cere confirmarea (DA). Apoi oprește programul, face o copie de
siguranță a tuturor datelor, păstrează programul de acum în `C:\Program Files\Salarii\anterior`, copiază programul nou,
aduce bazele de date la versiunea nouă, îl pornește și verifică că răspunde cu versiunea nouă. Dacă un pas nu reușește,
se întoarce singur la versiunea de dinainte, cu datele de dinainte (refăcute din copia de la început), și spune motivul:
trimiteți-l firmei. O versiune mai veche nu se poate pune peste una mai nouă. Fiecare actualizare se trece în
`C:\ProgramData\Salarii\jurnal-actualizari.txt`. Copia de noapte și proba nu pornesc cât durează actualizarea, iar
serviciul nu pornește singur nici dacă serverul se repornește între timp.

O actualizare întreruptă (fereastra închisă, curent căzut, server repornit) nu se lasă așa: rulați din nou
`Actualizeaza.ps1` din **același** pachet. Scriptul vede că a rămas neterminată și o reia de unde a rămas, cu copia și
programul de dinainte păstrate prima dată (sau se întoarce la versiunea de dinainte, dacă un pas nu merge).

## Dacă ceva nu merge

- Serviciul **Salarii** se vede în „Services” (services.msc): se poate opri și porni de acolo.
- O copie de noapte sau o probă de refacere nereușită se scrie și în jurnalul Windows (Application, sursa „Salarii.Api”,
  eroarea 1001); dacă aveți un program de supraveghere a serverelor, puneți-l să vă anunțe la aceste erori.
- Mesajele programului sunt în Event Viewer, Windows Logs, Application, sursa **Salarii.Api**.
- Consola de administrare (listă de comenzi):

  ```powershell
  & "C:\Program Files\Salarii\consola\Salarii.Administrare.exe"
  ```
