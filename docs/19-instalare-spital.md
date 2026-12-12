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

## Ce urmează

1. Proba completă a instalării, ca administrator, pe calculatorul lui Andrei (cu `-Utilizator salarii_proba
   -PrefixBaze salarii_proba_ -Port 8443 -PortHttp 0`), apoi `Dezinstaleaza.ps1 -StergeDatele`. Sau într-un Windows
   Sandbox, ca un calculator curat.
2. Copiile de siguranță: comanda de copie (toate bazele programului, criptate), programată în fiecare noapte, păstrate
   30 de zile plus câte una pe lună un an, într-un dosar din rețeaua spitalului; comanda de refacere, încercată la
   instalare și lunar.
3. Actualizarea: `Actualizeaza.ps1` din pachetul nou (copie, oprirea serviciului, programul nou, `migreaza`, pornire,
   verificare; la greșeală, programul vechi și baza din copie).
