# Plan și decizii

## Decizii luate

| Data | Decizie |
| --- | --- |
| 2026-12-04 | Firma familiei deține drepturile asupra programului vechi; codul poate fi folosit integral. |
| 2026-12-04 | Noul program păstrează toate funcționalitățile, cu interfață modernă, pentru mai multe spitale. |
| 2026-12-04 | Dezvoltarea se face în Claude Code, cu codul pe GitHub (repository privat). |
| 2026-12-04 | Datele reale nu intră în proiect; se lucrează pe o copie pseudonimizată, păstrată local. |
| 2026-12-04 | Stack confirmat de Andrei: C# / .NET 10 (motor + API), PostgreSQL (din etapa 2), React + TypeScript. |
| 2026-12-04 | Etapa 1 lucrează fără bază de date: importul citește DBF-urile direct în memorie. Docker + PostgreSQL din etapa 2. |
| 2026-12-04 | Cititor DBF propriu (fără bibliotecă externă), pentru control exact asupra codării și particularităților FoxPro. |
| 2026-12-04 | Interfața React (`web/`) se creează la etapa 3. |
| 2026-12-04 | Etapa 2: PostgreSQL instalat direct în Windows (fără Docker) pe calculatorul de dezvoltare; conexiunea în `.env.local` (`DB_CONEXIUNE`). Propunerea de model: `08-model-date.md`. |
| 2026-12-04 | Multi-spital: **o bază de date separată pentru fiecare spital** (varianta A din `08-model-date.md`). |
| 2026-12-04 | Cheia de criptare a CNP-urilor: **un fișier-cheie pe serverul spitalului, în afara bazei de date** (pe calculatorul de dezvoltare: dosarul din `CHEI_CNP_DIR`). O cheie per spital, copiată la instalare pe un suport separat, ținut în seif. |
| 2026-12-04 | Găzduire: **cloud (SaaS)** ca variantă principală, cu posibilitate de instalare locală pe serverul spitalului. Cheia CNP: seif de chei în cloud, fișier-cheie la instalarea locală. |
| 2026-12-04 | Fundația multi-spital înainte de ecrane: catalogul spitalelor, conturile și rolurile, o cheie CNP pe spital printr-un furnizor configurabil (fișiere acum, seif de chei în cloud), API-ul lucrează numai cu baza spitalului din contul logat. Detalii în `08-model-date.md`. |
| 2026-12-04 | Testul „spital gol” se face înaintea ecranelor: întâi șablonul național, apoi setările programului vechi devin parametri cu nume, API-ul de introducere a datelor, calculul și statul de plată, apoi testul. |
| 2026-12-04 | Setările numerotate ale programului vechi devin setări cu nume, tip, explicație și valoare implicită (`SetariSpital`); importul le traduce, setările vechi rămân ca referință. Valorile legale ale setărilor stau în șablonul național. |
| 2026-12-04 | Produsul include un **modul de administrare și onboarding**: un spital nou se pune în funcțiune complet din interfață (vezi `CLAUDE.md`). |
| 2026-12-05 | Închiderea lunii: luna **se blochează** cât are probleme (necalculată, date schimbate după calcul, angajați necalculați). ~~Super-adminul poate da voie unui spital să închidă și cu probleme.~~ Înlocuită la 2026-12-06. |
| 2026-12-05 | O lună închisă **nu se redeschide** (ca în programul vechi); greșelile se corectează în luna următoare. |
| 2026-12-05 | Luna o închid administratorul spitalului și salarizarea (aceiași care o calculează). |
| 2026-12-05 | Etapa 3 începe cu **fluxul lunii**: logare, meniul, lista angajaților, fișa, angajarea ghidată, introducerea lunii (pontaj, concedii, gărzi), verificarea și calculul, statul de plată, închiderea. Nomenclatoarele, setările și utilizatorii vin după. |
| 2026-12-05 | Aspectul general (Hallmark) se face **întâi**: 2–3 variante de stil pe ecranul de logare și pe pagina de start; Andrei alege una, apoi ecranele de lucru o folosesc. |
| 2026-12-05 | Bibliotecile interfeței: React Router, TanStack Query, TanStack Table, react-hook-form + zod, Playwright (testul „spital gol” prin interfață). Interfața e servită de API (aceeași adresă), deci merge la fel în cloud și local. |
| 2026-12-05 | Stilul aplicației: varianta **„Farmacie”** (tema Hallmark Dose): hârtie caldă, cerneală verde-neagră, un singur verde pentru acțiuni și selecție, Schibsted Grotesk pentru titluri și Instrument Sans pentru text. Ales de Andrei dintre trei variante (celelalte: albastru instituțional, ardezie cu lavandă). Culorile și fonturile sunt variabilele din `web/src/index.css`. |
| 2026-12-06 | Parametrii legali (salariul minim, procentele contribuțiilor, deducerea ...) se actualizează **în ambele feluri** (varianta C): super-adminul îi actualizează central, în șablonul național, și îi trimite tuturor spitalelor (la instalarea locală ajung cu actualizarea programului; partea aceasta se face în etapa 4b); **administratorul spitalului** poate adăuga singur o valoare nouă, cu luna de la care se aplică (luna de lucru sau una următoare), când legea s-a schimbat și actualizarea nu a sosit încă. Valoarea adăugată de spital rămâne marcată ca atare. La actualizarea centrală, valoarea trimisă o înlocuiește pe cea a spitalului în lunile deschise (lunile închise rămân neschimbate), iar diferențele i se arată administratorului. Grila de impozit și procentele concediului medical rămân doar de citit în spital. |
| 2026-12-06 | **O lună cu probleme nu se închide niciodată** (confirmat de tatăl lui Andrei: problemele ar ajunge în D112 și ar da erori la ANAF). Voia super-adminului de a închide cu probleme s-a scos. Opresc închiderea: luna necalculată, datele schimbate după calcul, lipsa parametrilor legali ai lunii următoare și problemele calculului: angajat necalculat, rest de plată negativ, salariu de încadrare sub minim, grad / gradație greșită. Schimbarea sporului de vechime e doar o înștiințare. Când D112 va fi gata, greșelile ei se adaugă la aceeași listă. |
| 2026-12-06 | **D112 se verifică independent, după lege și după documentele ANAF**, nu doar după programul vechi (folosit puțin din 2024, deci poate greși). Sursele: structura și regulile de verificare ANAF valabile de la 07/2026 (Ordinul 605/95/928/2314/2026), schema XSD oficială (`docs/anaf/`) și legislația (Codul fiscal). Comparația cu D112 din programul vechi pe septembrie 2026 rămâne un al doilea test; orice diferență se explică prin lege. Documentele ANAF (PDF) stau în afara proiectului, în `Documente ANAF/`, lângă proiect. Fișierul se verifică și se semnează în continuare cu programul ANAF (DUKIntegrator); noul program nu trimite nimic la ANAF. |
| 2026-12-08 | Importul din Excel (varianta A): un singur model descărcat din fișa spitalului, cu foile Funcții, Locuri de muncă, Angajați (un rând pe contract), Sporuri, Persoane în întreținere și Venituri anterioare (6 luni, pentru concediile medicale). Funcțiile și locurile de muncă vin din fișier; sporurile (cu regulile lor) se pun întâi în program. Fiecare contract trece prin aceleași verificări ca angajarea din ecran; greșelile se arată pe foaie, rând și coloană și nu se scrie nimic până nu e totul corect. Pasul 3 e făcut. |
| 2026-12-09 | Prima lună de verificare (varianta C): sumele plătite înainte vin automat din programul vechi (la import) sau dintr-un fișier Excel după model, pentru orice spital; același raport de diferențe pe angajat (venit brut, CAS, CASS, impozit, rețineri, suma de plată). La sumele din programul vechi, diferențele care vin din greșelile lui cunoscute sunt explicate. Ecranul e al spitalului și apare în meniu până la prima închidere de lună. Pasul 4 e făcut. |
| 2026-12-09 | Parametrii legali centrali (varianta B): pe lângă actualizarea programului (șablonul național), super-adminul adaugă o valoare nouă în ecranul „Parametri legali” din administrare, cu luna de la care se aplică, verifică ce se schimbă în fiecare spital și o trimite la toate, fără să aștepte o versiune nouă. Valoarea trimisă înlocuiește în lunile deschise și valorile puse de spital; lunile închise rămân; o lună deja calculată se calculează din nou. Grila de impozit și procentele concediului medical se schimbă doar cu versiunea programului. Pasul 5 e făcut. |
| 2026-12-09 | Încetarea contractului cu un spital: dezactivare (se poate anula), apoi export complet într-o arhivă ZIP (toate datele în CSV cu CNP-urile în clar, angajații în Excel, statul de plată al fiecărei luni calculate în PDF și Excel), apoi ștergerea definitivă ca pas separat: doar după un export făcut după dezactivare, la cel puțin 30 de zile după dezactivare și cu codul spitalului tastat din nou. Se șterg baza, cheia CNP și conturile; rândul din catalog rămâne ca evidență. Pasul 6 e făcut, deci și etapa 4b. |
| 2026-12-07 | Etapa 4b (administrarea), în pași: (1) ecranul „Spitale” și punerea în funcțiune a unui spital nou (datele, șablonul sau baza goală pentru import, primul administrator cu parolă provizorie); (2) importul din programul vechi din ecran, cu lista de probleme înainte de scriere; (3) importul din Excel după un model; (4) prima lună de verificare și raportul de diferențe; (5) parametrii legali trimiși central tuturor spitalelor; (6) încetarea contractului: exportul datelor și dezactivarea. Pasul 1 e făcut. |
| 2026-12-07 | Importul din programul vechi se face din fișa spitalului, dintr-o **arhivă ZIP** a dosarului programului, încărcată de super-admin (merge la fel în cloud și local). Întâi se arată ce s-a găsit și ce oprește importul; datele se scriu doar la confirmare. Arhiva nu se păstrează. Pasul 2 e făcut. |
| 2026-12-11 | D205 și exportul FNUASS nu se fac (salariile se declară în D112 din 2016; vezi `06-declaratii.md`). Găzduirea în cloud se amână (Andrei o reia mai târziu; variantele propuse: Azure, OVHcloud, server închiriat). Andrei a cerut începerea etapei 4c, finisarea interfeței. |
| 2026-12-06 | Testul „spital gol” prin interfață rulează împreună cu celelalte teste (`dotnet test`), cu Playwright pentru .NET în browserul instalat pe calculator (Edge sau Chrome, nimic de descărcat). API-ul servește interfața construită (aceeași adresă), ca la spital; testul pornește API-ul pe un port liber, pe bazele de test care se șterg la final. |
| 2026-12-12 | Rularea în paralel (etapa 5) la primul spital: programul **pe serverul Windows al spitalului** (datele rămân acolo; cloud-ul rămâne varianta principală, pentru după), **copiile de siguranță în rețeaua spitalului**, pe alt disc sau calculator, cu cheile CNP păstrate separat, iar **actualizarea o pornește omul de IT** cu un pachet și o comandă (copie întâi, întoarcere la versiunea de dinainte la greșeală). Detalii și pașii: `19-instalare-spital.md`. |

## De decis

- [x] Stack-ul final: .NET + React (confirmat 2026-12-04).
- [ ] Diacriticele: păstrăm Ş/Ţ cu sedilă din datele vechi sau le transformăm în Ș/Ț cu virgulă la migrare (etapa 2).
      Până la hotărâre, importul le păstrează cum sunt; ce se scrie în program e cu virgulă.
- [x] Cine validează regulile de calcul: un specialist în salarizare dintr-un spital (răspunsurile din 9–15 decembrie
      2026 sunt în `10-intrebari-pentru-specialist.md`; întrebările încă deschise, tot acolo).
- [x] Închiderea lunii cu probleme: nu se poate niciodată (confirmat 2026-12-06).
- [x] Tratarea greșelilor găsite în programul vechi: programul nou urmează legea, iar diferențele față de cel vechi se
      explică în testele golden și în raportul primei luni (`Salarii.Calcul/DiferenteProgramVechi.cs`); lista e în
      `CLAUDE.md`, „Greșeli cunoscute în programul vechi”.
- [ ] Valorile marcate „VERIFICAT?” în șablonul național (`08-model-date.md`, „Șablonul național”): CAM, cine
      plătește primele zile la concediile medicale 06/51/11, baza și procentele gărzilor, setările legale
      (indemnizația de hrană și plafonul ei, neplata primei zile de CM, plafonarea sporului de doctorat, bursa
      rezidenților) și valorile implicite ale setărilor (`08-model-date.md`, „Setările spitalului”).

## Etape

| Etapă | Ce se face | Estimare |
| --- | --- | --- |
| 1. Fundație | Schelet soluție, import DBF, motor de calcul pentru o lună, test golden pe septembrie 2026 | 6–10 săptămâni |
| 2. Date | Model complet, migrare inclusiv istoric, parametri cu perioadă de valabilitate | 2–3 săptămâni |
| 3. Interfață | Fișe personal, pontaj, concedii, gărzi, nomenclatoare, setări, utilizatori și roluri | 6–8 săptămâni |
| 4. Ieșiri | D112, export bancă, state de plată, fluturași, apoi celelalte rapoarte și declarații | 4–6 săptămâni |
| 4b. Administrare | Modul super-admin: adăugare spital, configurare din șablon, import FoxPro/Excel, utilizatori, verificare prima lună, export GDPR | 3–4 săptămâni |
| 4c. Finisare interfață | Lucru de la tastatură, tabele dense, pontaj tip foaie de calcul, formatare românească, mesaje clare, fonturi incluse, capturi 1366×768. Detalii: `15-finisare-interfata.md`. Se începe doar la cererea lui Andrei | 2–4 zile |
| 5. Paralel | 2–3 luni reale calculate în ambele programe și comparate | 2–3 luni |

Estimările se revizuiesc după etapa 1.

## Prima sesiune în Claude Code

1. Confirmă cu Andrei stack-ul propus.
2. Creează soluția (.NET + React) după structura din `CLAUDE.md`, cu un test care rulează.
3. Scrie importul din DBF pentru tabelele necesare calculului (`fispers`, `SalariiTarifare`, `spang`, `sporuri`,
   `sporvec`, `OreSpeciale`, `CONCANG`, `CONCMANG`, `Garzi_Ang`, `retang`, `dedang`, `parlun`, `setari`, `grilaimp`).
4. Începe motorul de calcul cu pașii simpli (salariu de bază, spor de vechime) și testul golden pentru ei.
