# Instalarea la spital (rularea în paralel, etapa 5)

## Ce s-a hotărât (2026-12-12)

Pentru rularea în paralel cu programul vechi (2–3 luni reale la primul spital):

- **Programul rulează pe serverul Windows al spitalului** (varianta A). Datele nu ies din spital; așa se verifică pe viu
  și instalarea locală, care oricum trebuie să existe. Cloud-ul rămâne varianta principală a produsului, pentru după.
- **Copiile de siguranță stau în rețeaua spitalului**, pe alt disc sau alt calculator decât serverul. Cheile CNP se
  păstrează separat de copii (pe un stick, la spital).
- **Actualizarea o pornește omul de IT al spitalului**, cu un pachet și o singură comandă: copie de siguranță întâi,
  apoi actualizarea, cu întoarcere la versiunea de dinainte dacă ceva nu merge.

## Ce e gata

**Programul ca serviciu Windows.** `Salarii.Api` pornește ca serviciu („Salarii”) când e lansat de Windows
(`UseWindowsService`, pachetul Microsoft `Microsoft.Extensions.Hosting.WindowsServices`); altfel se comportă ca înainte.
Ca serviciu, își caută fișierele (interfața din `wwwroot`) lângă el, nu în dosarul curent.

**Setările serverului.** `ConfigurareLocala.Fisier` alege fișierul de setări: cel din variabila `SALARII_SETARI`, altfel
`.env.local` (dosarul curent și părinții, la dezvoltare), altfel `%ProgramData%\Salarii\setari.env` (pe server). Cheile
cu `__` devin secțiuni (`Kestrel__Endpoints__Https__Url` → `Kestrel:Endpoints:Https:Url`), ca la variabilele de mediu.
Setări noi:

| Setare | Ce e |
| --- | --- |
| `CHEI_SESIUNI_DIR` | dosarul cheilor care semnează sesiunile; cu el, o repornire nu scoate pe nimeni din cont (cheile sunt protejate cu DPAPI pe Windows) |
| `Kestrel__Endpoints__Https__Url`, `...__Certificate__Path`, `...__Certificate__Password` | adresa https și certificatul (.pfx) |
| `Kestrel__Endpoints__Http__Url` | opțional, adresa http care trimite la https |

**Pachetul** (`tools/pachet.ps1`, rulat din rădăcina proiectului cu
`powershell -ExecutionPolicy Bypass -File tools\pachet.ps1`): `pachete\Salarii-<data>-<commit>.zip` (în afara git),
cu `program\` (API-ul și interfața în `wwwroot`), `consola\` (`Salarii.Administrare`), ambele cu .NET inclus (win-x64,
nu cer nimic instalat pe server), plus scripturile din `tools/instalare/` și `versiune.txt`. Un pachet făcut din
fișiere necomise are `-necomis` în nume și nu se trimite la spital. Nu conține date, setări sau chei.

**Instalarea** (`tools/instalare/Instaleaza.ps1`, ghidul pentru omul de IT în `tools/instalare/CITESTE.md`, care
pleacă în pachet): cere PostgreSQL 16+ deja instalat; creează utilizatorul programului în PostgreSQL (implicit
`salarii`, cu drept de a crea baze, nu administrator) cu o parolă generată; scrie `setari.env`; face un certificat
propriu pentru server (sau îl folosește pe al spitalului); copiază programul în `C:\Program Files\Salarii`; aduce la zi
catalogul (`migreaza`); face, la cerere, contul de super-admin; creează serviciul sub contul virtual
`NT SERVICE\Salarii` (fără drepturi de administrator, repornit singur dacă se oprește); pune drepturile pe
`C:\ProgramData\Salarii` (administratorii, sistemul și programul); deschide portul în firewall (rețele de domeniu și
private); pornește programul și verifică `/stare`. Nu suprascrie o instalare existentă. Opțiunile `-Utilizator` și
`-PrefixBaze` sunt pentru o probă pe un calculator care are deja baze ale programului (cel de dezvoltare).

**Dezinstalarea** (`tools/instalare/Dezinstaleaza.ps1`): scoate serviciul, regula din firewall și dosarul programului;
datele rămân. Cu `-StergeDatele` (confirmat scriind STERG) șterge definitiv bazele programului, utilizatorul lui din
PostgreSQL, setările, cheile și certificatul.

**Verificat (2026-12-12):** pachetul construit pe calculatorul de dezvoltare; programul din pachet pornit fără .NET din
proiect, cu https și un certificat de probă: răspunde la `/stare`, servește interfața, trimite http la https, cere
logare la API, ajunge la catalog (logare greșită → „E-mail sau parolă greșită”); consola din pachet listează spitalele;
`Instaleaza.ps1` se oprește cu un mesaj clar fără drepturi de administrator. **Neverificat încă:** instalarea completă
ca serviciu (cere drepturi de administrator), adică serviciul sub contul virtual, sesiunile păstrate la repornire și
certificatul propriu în browser.

## Copiile de siguranță (2026-12-12)

Codul e în `src/Salarii.Catalog/Copii/`; comenzile, în consolă; ghidul pentru IT, în `tools/instalare/CITESTE.md`.

- **Ce conține o copie.** Un singur fișier pe noapte, `salarii-copie-AAAA-LL-ZZ_HHmmss.copie`, cu toate bazele
  programului: catalogul (conturile, spitalele) și baza fiecărui spital din catalog (și a celor dezactivate, cât
  există). Exportul e al lui `pg_dump` (formatul „custom”), luat din dosarul `bin` al PostgreSQL (setarea `PG_BIN`,
  scrisă de instalare; altfel cea mai nouă versiune din Program Files, apoi PATH); un `pg_dump` mai vechi decât
  serverul e refuzat cu un mesaj clar. Cheile CNP **nu** sunt în copie (bazele au CNP-urile tot criptate).
- **Criptarea** (`CriptareCopie.cs`): AES-256-GCM pe blocuri de 1 MB, cu o cheie a fișierului obținută din cheia
  copiilor și o sare aleatoare; antetul are o amprentă a cheii, ca o cheie greșită să fie spusă ca atare. Un octet
  schimbat, un bloc mutat sau scos, o copie tăiată sau date adăugate după ea se descoperă la citire. Cheia copiilor e
  `copii-de-siguranta.cheie` lângă cheile CNP (`CHEIE_COPII` o poate muta), făcută la prima copie; pleacă pe același
  stick cu cheile CNP. Datele nu ajung necriptate pe disc: `pg_dump` scrie direct în criptare, iar la refacere
  decriptarea scrie direct în `pg_restore`.
- **Copia** (`copie`): se scrie sub numele `.partial` și se redenumește la sfârșit, apoi se citește toată și fiecare
  bază se verifică cu `pg_restore --list`. Apoi se șterg copiile vechi (`PastrareCopii`): rămân cele din ultimele 30 de
  zile, prima din fiecare lună pentru ultimele 12 luni și, oricum, cea mai nouă. Fiecare încercare se trece în
  `jurnal-copii.txt`, în dosarul copiilor; o greșeală dă cod de ieșire 2.
- **Refacerea** (`reface --fisier ... [--spital <cod>]`, pentru IT `Reface.ps1`, care oprește și pornește programul și
  rulează `migreaza`): fiecare bază se reface întâi sub numele `<baza>_refacere` și se verifică (la spitale, cheia CNP
  de pe server trebuie să decripteze un CNP din ea); abia după ce toate au reușit, bazele de acum se șterg și cele
  refăcute le iau numele. Orice greșeală lasă bazele de acum neatinse și șterge bazele temporare.
- **Proba de refacere** (`verifica-copie --ultima --complet`): aceeași refacere, dar bazele refăcute se șterg la sfârșit.
  Instalarea o face o dată, după prima copie; apoi Windows o pornește la 4 săptămâni.
- **Programarea** (`Instaleaza.ps1`): sarcinile Windows „Salarii - copie de siguranta” (zilnic, `-OraCopie`, implicit
  02:00) și „Salarii - proba de refacere” (la 4 săptămâni, duminica, la 2 ore după copie), sub contul sistemului, pornite
  și dacă serverul a fost oprit la ora lor. Dosarul copiilor (`-DosarCopii`, setarea `COPII_DIR`), implicit lângă
  setări, cu avertisment: trebuie mutat pe alt disc sau alt calculator. Un dosar local are drepturi doar pentru
  administratori și sistem. `Dezinstaleaza.ps1` scoate sarcinile; cu `-StergeDatele` șterge și copiile.

**Verificat (2026-12-12):** testele (`CopiiSigurantaTeste`, fără bază; `CopiiSigurantaBazaTeste`, cu `pg_dump` și
`pg_restore` adevărate pe bazele de test: copie, proba, refacerea unui spital și a tuturor, copie stricată, cheie CNP
lipsă sau greșită). Pe bazele de dezvoltare: copia celor 4 baze în 3 secunde (2,3 MB); baza `dezvoltare` refăcută
separat are exact aceleași rânduri ca originalul (47 de tabele, 147.221 de rânduri); proba completă din consolă reușește
în 6 secunde; cu altă cheie a copiilor, mesajul spune că e altă cheie. **Neverificat încă:** sarcinile programate
(cer drepturi de administrator) și scrierea pe un dosar din rețea sub contul sistemului.

## Ce urmează

1. Proba completă a instalării, ca administrator, pe calculatorul lui Andrei (cu `-Utilizator salarii_proba
   -PrefixBaze salarii_proba_ -Port 8443 -PortHttp 0`), apoi `Dezinstaleaza.ps1 -StergeDatele`. Sau într-un Windows
   Sandbox, ca un calculator curat. Acum include și prima copie, proba de refacere și sarcinile programate.
2. Starea copiilor în program: super-adminul (și administratorul spitalului) să vadă pe pagina de start data ultimei
   copii bune și un avertisment dacă n-a mai fost una de peste o zi; omul de IT poate uita să citească jurnalul.
3. Actualizarea: `Actualizeaza.ps1` din pachetul nou (copie, oprirea serviciului, programul nou, `migreaza`, pornire,
   verificare; la greșeală, programul vechi și baza din copie).
