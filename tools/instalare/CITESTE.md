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
   powershell -ExecutionPolicy Bypass -File .\Instaleaza.ps1 -EmailSuperAdmin admin@exemplu.ro -NumeSuperAdmin "Nume Prenume"
   ```

   Scriptul cere parola utilizatorului `postgres`, apoi de două ori parola contului de super-admin (cel puțin 12 caractere).
   Parolele nu apar pe ecran.

   Alte variante, dacă e nevoie:
   - alt port, dacă 443 e ocupat: `-Port 8443 -PortHttp 0` (adresa devine `https://<server>:8443/`);
   - certificatul spitalului, dacă aveți unul pentru server: `-Certificat C:\cale\server.pfx` (parola lui se cere);
   - alt dosar pentru program: `-Dosar D:\Salarii`.

4. La sfârșit scriptul arată adresa programului. Deschideți-o în browser, pe server, și intrați cu contul de super-admin.

Ce face scriptul: creează în PostgreSQL utilizatorul `salarii` (fără drepturi de administrator), copiază programul în
`C:\Program Files\Salarii`, scrie setările în `C:\ProgramData\Salarii` (accesibil doar administratorilor și programului),
creează serviciul Windows **Salarii**, care pornește singur odată cu serverul, și deschide portul în firewall (doar în
rețelele de domeniu și private). Dacă programul e deja instalat, scriptul nu schimbă nimic.

## Calculatoarele de la salarizare

Dacă nu ați dat un certificat al spitalului, scriptul face unul propriu pentru server. Ca browserul să nu arate
„conexiunea nu este privată”, certificatul trebuie pus pe fiecare calculator care folosește programul:

- fișierul este `C:\ProgramData\Salarii\certificat-pentru-calculatoare.cer` (nu conține nimic secret);
- pe fiecare calculator: dublu clic pe fișier, „Install Certificate”, „Local Machine”, „Place all certificates in the
  following store”, „Trusted Root Certification Authorities”; sau, în domeniu, printr-o politică de grup (GPO).

Apoi adresa programului se poate pune pe desktop, ca scurtătură.

## După instalare

1. Super-adminul pune spitalul în funcțiune din pagina de administrare („Spital nou”) și face conturile colegilor.
2. **Cheile CNP.** În `C:\ProgramData\Salarii\chei` e câte un fișier `<cod>.cheie` pentru fiecare spital. Fără el,
   CNP-urile din baza de date nu se mai pot citi. Copiați dosarul `chei` pe un stick, păstrat încuiat, separat de server
   și de copiile de siguranță. Fișierele nu se deschid și nu se trimit nimănui.
3. Nu ștergeți și nu trimiteți nimănui `C:\ProgramData\Salarii\setari.env`: conține parolele programului.

## Dacă ceva nu merge

- Serviciul **Salarii** se vede în „Services” (services.msc): se poate opri și porni de acolo.
- Mesajele programului sunt în Event Viewer, Windows Logs, Application, sursa **Salarii.Api**.
- Consola de administrare (listă de comenzi):

  ```powershell
  & "C:\Program Files\Salarii\consola\Salarii.Administrare.exe"
  ```
