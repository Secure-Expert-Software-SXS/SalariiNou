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
| `CHEI_REZERVA_DIR` | al doilea loc al cheilor (CNP și a copiilor), pe alt calculator (`Copii/RezervaChei.cs`, auditul C5): programul copiază acolo fiecare cheie nouă (spital nou, copia de noapte, `migreaza`) și verifică octet cu octet; nu înlocuiește niciodată o cheie de acolo. Cât lipsește sau diferă, avertisment (`FelAvertismentCopii.RezervaChei`); instalarea îl cere (`-DosarRezervaChei`) și, pe un server refăcut, aduce cheile înapoi de acolo |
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
  `copii-de-siguranta.cheie` lângă cheile CNP (`CHEIE_COPII` o poate muta), făcută la prima copie și pusă și în
  `CHEI_REZERVA_DIR`; dacă lipsește când în dosar sunt deja copii, nu se face alta (copiile vechi n-ar mai putea fi
  citite), ci se cere cea veche. Cheia CNP a fiecărui spital se verifică pe un CNP din baza lui
  (`ServiciuSpitale.ProblemaCheieCnp`) în lista super-adminului și la `migreaza`. Datele nu ajung necriptate pe disc: `pg_dump` scrie direct în criptare, iar la refacere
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

## Actualizarea (2026-12-12)

`tools/instalare/Actualizeaza.ps1`, rulat de omul de IT din dosarul pachetului nou (ghidul în `CITESTE.md`):

1. Verifică pachetul, că programul e instalat și că nu rulează chiar atunci consola (copia de noapte); refuză aceeași
   versiune și una mai veche (după data din versiune: bazele aduse la o versiune nouă nu merg cu una veche). Cere DA.
2. Oprește copia de noapte și proba (sarcinile Windows) până la sfârșit, apoi serviciul.
3. Face copia de siguranță cu **consola de acum** (formatul copiei e al ei, deci o poate reface la întoarcere). Programul
   rămâne oprit de la copie până la sfârșit, deci la o întoarcere nu se pierde nimic lucrat.
4. Păstrează programul de acum în `<Dosar>\anterior` (dosarele `program`, `consola`, `versiune.txt` și scripturile).
5. Copiază programul nou (robocopy /MIR), rulează `migreaza` cu consola nouă, pornește serviciul și așteaptă ca
   `/stare` să răspundă „ok” **cu versiunea nouă** (un program vechi rămas pornit nu trece drept actualizare).
6. La o greșeală la pasul 5: oprește serviciul, pune la loc programul vechi, reface toate bazele din copia de la pasul 3
   (doar dacă `migreaza` apucase să pornească) cu consola veche, pornește și verifică. Dacă nici întoarcerea nu merge,
   spune unde sunt copia și programul vechi (cod de ieșire 2).

Totul se trece în `%ProgramData%\Salarii\jurnal-actualizari.txt`. `-ProbaIntoarcere` face toată actualizarea și apoi
întoarcerea, ca după o greșeală, ca să se vadă că întoarcerea merge.

`/stare` spune acum versiunea programului (`VersiuneProgram`, din `versiune.txt` din dosarul programului) și răspunde
503 dacă nu ajunge la catalog sau catalogul nu e adus la versiunea programului.

Când o versiune nouă va avea nevoie de o setare nouă în `setari.env`, `Actualizeaza.ps1` trebuie să o adauge (și
`Instaleaza.ps1` să o scrie); până acum nu a fost nevoie.

**Două greșeli găsite în scripturi**, valabile și pentru `Instaleaza.ps1`, `Reface.ps1`, `Dezinstaleaza.ps1`:

- În PowerShell 5.1 ghilimelele românești „ ” sunt ghilimele obișnuite: într-un text cu variabile ("...") tăiau
  textul. Unele mesaje ieșeau pe jumătate, iar întrebarea pentru parola PostgreSQL de la instalare ar fi dat o eroare.
  În "..." se scriu acum `` `„ `` și `` `” ``.
- Verificarea certificatului ca bloc de script (`{ $true }`) nu merge în PowerShell 5.1 („There is no Runspace
  available”): verificarea de la sfârșit ar fi spus că programul nu răspunde când certificatul nu cuprinde „localhost”
  (certificatul spitalului). Acum e o funcție compilată (`PregatesteVerificarea`), doar pentru adresa locală.

`ScripturiInstalareTeste` verifică toate scripturile cu PowerShell-ul din Windows: BOM, sintaxa, ghilimelele și
verificarea certificatului.

**Verificat (2026-12-12), pe uscat** (fără drepturi de administrator: serviciul înlocuit cu pornirea directă a
programului, sarcinile lipsă). Programul 962f264 a fost pus într-un dosar de probă, cu baze separate și spitalul de
exersare. Peste el s-a rulat `Actualizeaza.ps1` din pachetul nou:

- `-ProbaIntoarcere`: copia, programul nou pornit și verificat cu versiunea lui, apoi întoarcerea la 962f264, cu
  bazele refăcute din copie.
- Actualizarea normală: reușită; a doua rulare refuză aceeași versiune.
- Un pachet stricat (programul nou nu pornește): întoarcere singură la versiunea de dinainte, cu datele refăcute.

**Neverificat încă:** oprirea și pornirea serviciului Windows adevărat și a sarcinilor programate.

## Starea copiilor în program (2026-12-12)

Consola trece fiecare copie, probă și refacere, reușită sau nu (cu motivul), și în catalog, în tabelul `jurnal_copii`
(`EvenimentCopie`, scris de `ServiciuCopii`; nu intră în jurnalul modificărilor, `IFaraJurnalAudit`). Programul nu are
nevoie de acces la dosarul copiilor (care e doar al administratorilor și al sistemului). Dacă jurnalul nu se poate scrie
(catalogul încă nemigrat), copia merge mai departe; rămâne `jurnal-copii.txt`.

`RegulileCopiilor.Stare` (`src/Salarii.Catalog/Copii/StareCopii.cs`) spune ce nu e în ordine:

| Avertisment | Când |
| --- | --- |
| `FaraCopie` | nicio copie bună |
| `CopieVeche` | ultima copie bună e mai veche de 26 de ore (copia de noapte nu a mers sau nu a pornit) |
| `CopieNereusita` | ultima încercare de copie nu a reușit (cu motivul) |
| `ProbaNereusita` | ultima probă de refacere nu a reușit (cu motivul) |
| `ProbaVeche` | ultima probă bună e mai veche de 35 de zile (se face la 4 săptămâni) |
| `FaraProba` | nicio probă, deși prima copie bună e mai veche de 35 de zile |

Fără `COPII_DIR` în setări (dezvoltare, cloud) copiile nu sunt ale programului și nu se arată avertismente.
API: `/api/admin/copii` (super-admin) și `/api/spital/copii` (administratorul spitalului). Ecranele
(`web/src/components/StareCopii.tsx`, `lib/copii.ts`): pe pagina super-adminului (lista spitalelor), secțiunea
„Copiile de siguranță” cu ultima copie bună, ultima probă și avertismentele; pe pagina de start a administratorului
spitalului, doar avertismentul, cu îndemnul să anunțe pe cine se ocupă de server. Testele: `StareCopiiTeste` (regulile),
`CopiiSigurantaBazaTeste` (copia și proba adevărate ajung în jurnal), `ApiMultiSpitalTeste` (cine vede starea),
`StareCopiiInterfataTeste` (ecranele; poze `salarii_copii_administrare.png` și `salarii_copii_spital.png` în dosarul
temporar).

## Ce urmează

1. Proba completă a instalării, ca administrator, pe calculatorul lui Andrei (cu `-Utilizator salarii_proba
   -PrefixBaze salarii_proba_ -Port 8443 -PortHttp 0`), apoi `Dezinstaleaza.ps1 -StergeDatele`. Sau într-un Windows
   Sandbox, ca un calculator curat. Acum include și prima copie, proba de refacere și sarcinile programate. Apoi, din același
   pachet, `Actualizeaza.ps1 -ProbaIntoarcere` (serviciul și sarcinile adevărate). Pachetul 962f264 nu se mai folosește:
   `Instaleaza.ps1` din el se oprea la întrebarea pentru parola PostgreSQL (greșeala cu ghilimelele). După instalare, pagina super-adminului trebuie să arate prima copie și proba, fără avertismente.
