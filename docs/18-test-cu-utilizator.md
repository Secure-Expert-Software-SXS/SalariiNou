# Testul cu un om de la salarizare

Scopul: să vedem dacă cineva care lucrează zilnic la salarizare poate face singur, fără să întrebe, o lună întreagă în
programul nou. Nu testăm omul, testăm programul: fiecare loc unde se oprește, ezită sau greșește e o problemă a
programului, pe care o reparăm.

Documentul are trei părți: **A** pentru cel care conduce testul (Andrei), **B** fișa cu sarcini pentru cel care testează
(se tipărește), **C** fișa de observații (se tipărește, o completează cel care conduce testul).

---

## A. Pentru cel care conduce testul

### Pregătire (cu o zi înainte)

1. Programul pornit pe calculatorul de test, ca la spital (API-ul care servește interfața, vezi CLAUDE.md, „Interfața servită
   de API”).
2. Spitalul de exersare, o singură comandă (din dosarul proiectului):

   ```
   dotnet run --project src/Salarii.Administrare -- exersare
   ```

   Face spitalul „Spitalul de exersare” (codul `exersare`), îl configurează din șablonul național și pune 28 de angajați
   inventați, pe 6 locuri de muncă, cu luna de lucru **noiembrie 2026** deja începută de „un coleg”: două concedii de
   odihnă, un certificat medical, gărzi și două rețineri. Toate datele sunt inventate. Pentru un al doilea test, alt cod:
   `exersare --cod exersare2`.
3. Contul celui care testează: intrați ca super-admin, la Administrare, fișa „Spitalul de exersare”, Conturi, cont nou cu
   rolul **Salarizare**. Notați parola provizorie pe fișa lui (apare o singură dată).
4. Tipăriți părțile B și C.

### În timpul testului (1½–2 ore)

- Spuneți-i: „Testăm programul, nu pe dumneavoastră. Spuneți cu voce tare ce căutați și ce vă miră.”
- **Nu ajutați** și nu arătați cu degetul. Dacă cineva e blocat mai mult de 5 minute la o sarcină, spuneți-i doar
  unde să caute (vezi „Unde se face” mai jos) și notați „cu ajutor”.
- Notați pe fișa C, la fiecare sarcină: dacă a reușit singur, cât a durat, unde a ezitat, ce a spus.
- La sfârșit, cele 5 întrebări de pe fișa C.

### Unde se face (doar pentru cel care conduce testul)

| Sarcina | Unde | Ce ar trebui să se întâmple |
| --- | --- | --- |
| 1 | Pagina de intrare | Programul cere o parolă nouă înainte de orice. |
| 2 | Angajați, căutare „Vlad” | Fișa arată funcția, secția, salariul, vechimea și gradația. |
| 3 | Angajați, butonul „Angajează” (pas cu pas) | Marca se dă singură; banca se alege din listă. |
| 4–7 | Luna de lucru, angajatul, filele Concedii / Concedii medicale / Gărzi / Rețineri | Fiecare apare imediat în luna angajatului. Indemnizația certificatului se vede înainte de salvare. |
| 8 | Fișa angajatului, „Încetează contractul” | Data de încetare apare în fișă. |
| 9 | Calculul lunii (lista de probleme apare înainte de „Calculează luna”) | O problemă gravă la RADU Andrei (lipsește salariul din martie 2018, deci el nu se calculează și luna nu se poate închide) și o observație la BRATU Gheorghe (fără cont, plată în numerar). Repararea: „Fișa” de lângă problemă deschide fișa lui RADU la „Încadrare și salariu”; acolo „Schimbă încadrarea sau salariul” de la 01.11.2026, cu salariul din martie 2018 = 9.870 lei. |
| 10 | Calculul lunii, „Calculează luna”, apoi Stat de plată | 29 de angajați calculați, niciunul necalculat. Fluturașul din fișă sau din statul de plată. |
| 11 | Liste lunare | „Foaia colectivă de prezență” cu locul de muncă ales; „Centralizatorul reținerilor”. |
| 12 | Plata pe card | Două bănci: Banca Transilvania și BRD; lista Excel a fiecăreia. |
| 13 | Declarația D112 | Fără probleme; fișierul XML se descarcă. |
| 14 | Închiderea lunii, „Închide luna” | Luna se închide; luna de lucru devine decembrie 2026. |

Testul automat `tests/Salarii.Teste/MultiSpital/SpitalExersareTeste.cs` face aceleași 14 sarcini, cu aceleași date; dacă
un ecran sau o regulă se schimbă, ghidul se actualizează odată cu el.

**Repetiția prin ecrane** (`tests/Salarii.Teste/SpitalGol/RepetitieTestInterfataTeste.cs`) face cele 14 sarcini în browser,
cum le-ar face omul: din meniu, cu căutarea și cu butoanele de pe ecran. După fiecare sarcină lasă o poză a ecranului
în dosarul temporar (`salarii_repetitie`); pozele se pot răsfoi înainte de test, ca să știți ce va vedea omul. La prima
repetiție (decembrie 2026) s-au reparat: formularul certificatului medical, prea înghesuit pe un ecran de laptop (datele
apăreau tăiate); butonul „Fișa” din lista de probleme a calculului, care ducea la datele personale în loc de partea
fișei unde se repară problema; salariul de acum, scris fără punct la mii la schimbarea încadrării; sumele mari de pe
paginile de start, D112, închidere și comparare, scrise „279 . 432”; lista lunară de dinainte, care rămânea pe ecran
cât se încărca cea nouă, ca și cum ar fi fost cea aleasă (acum e estompată).

### După test

Trimiteți fișa C (sau o poză a ei). Fiecare „cu ajutor” sau „nu” devine o reparație în program, înainte de rularea în
paralel cu programul vechi.

---

## B. Fișa celui care testează

**Spitalul de exersare.** Toate persoanele și sumele sunt inventate; nu puteți strica nimic. Lucrați ca de obicei, în ce
ordine vreți în cadrul fiecărei sarcini. Spuneți cu voce tare ce căutați și ce vă surprinde.

Luna de lucru e **noiembrie 2026**. Un coleg a început-o deja: a trecut câteva concedii, un certificat medical, gărzi și
rețineri. Dumneavoastră continuați.

Adresa programului: ____________________________ Utilizator: ____________________________

Parola provizorie: ____________________________

1. **Intrați în program** cu parola provizorie de mai sus. Alegeți-vă o parolă a dumneavoastră.
2. **Găsiți-o pe VLAD Maria.** Ce funcție are, la ce secție, ce salariu de încadrare și ce vechime?
3. **Angajați o persoană nouă**, de la 16 noiembrie 2026:
   - NEAGU Teodora, CNP 2970418223317
   - asistent medical, Secția ATI, normă întreagă (8 ore)
   - salariul de încadrare 6.150 lei
   - vechime în muncă la angajare: 3 ani și 2 luni
   - cont IBAN RO48 BTRL 0022 1000 0065 4321 (Banca Transilvania)
   - membră de sindicat (Sindicatul spitalului)
   - primește sporul pentru condiții deosebit de periculoase (ATI)
4. **Concediu de odihnă** pentru STAN Ioana, 9–13 noiembrie 2026.
5. **Certificat de concediu medical** pentru CONSTANTIN Vasile:
   - seria CCMAI, numărul 4100871, cod 01 (boală obișnuită), de la 17 la 20 noiembrie 2026
   - cod de diagnostic M54, prescris de medicul de familie
   - baza de calcul din ultimele 6 luni: 27.300 lei pentru 125 de zile
6. **Gărzi** pentru IONESCU Mihai: sâmbătă 7 noiembrie 2026, 24 de ore; joi 12 noiembrie 2026, 16 ore.
7. **Reținere** pentru MARIN Cristina: rată CAR de 350 lei pe lună.
8. **BRATU Gheorghe se pensionează.** Ultima lui zi de lucru este 30 noiembrie 2026.
9. **Verificați luna înainte de calcul.** Dacă programul arată probleme, rezolvați-le. Salariul lui RADU Andrei din martie
   2018, de pe statul de funcții, este 9.870 lei.
10. **Calculați luna.** Deschideți statul de plată. Uitați-vă la fluturașul Ioanei STAN: arată ce v-ați aștepta?
11. **Tipăriți** (în PDF) foaia colectivă de prezență pentru Secția Chirurgie generală și centralizatorul reținerilor.
12. **Pregătiți plata pe card**: lista pentru Banca Transilvania.
13. **Pregătiți declarația D112** pentru noiembrie și descărcați fișierul.
14. **Închideți luna noiembrie.**

---

## C. Fișa de observații (o completează cel care conduce testul)

Persoana: ____________________ Data: ____________ Ora de început: ________ Ora de sfârșit: ________

| Nr. | Sarcina | Singur / cu ajutor / nu | Minute | Unde a ezitat, ce a spus |
| --- | --- | --- | --- | --- |
| 1 | Intrarea și parola nouă | | | |
| 2 | Fișa VLAD Maria | | | |
| 3 | Angajarea NEAGU Teodora | | | |
| 4 | Concediul de odihnă STAN Ioana | | | |
| 5 | Certificatul medical CONSTANTIN Vasile | | | |
| 6 | Gărzile IONESCU Mihai | | | |
| 7 | Reținerea MARIN Cristina | | | |
| 8 | Pensionarea BRATU Gheorghe | | | |
| 9 | Verificarea și problema lui RADU Andrei | | | |
| 10 | Calculul, statul, fluturașul | | | |
| 11 | Foaia de prezență, centralizatorul | | | |
| 12 | Plata pe card | | | |
| 13 | Declarația D112 | | | |
| 14 | Închiderea lunii | | | |

Întrebări la sfârșit:

1. Ce a fost cel mai greu de găsit?
2. Ce faceți în programul vechi și n-ați găsit aici?
3. A fost vreun mesaj al programului pe care nu l-ați înțeles?
4. Sumele din statul de plată și din fluturaș vi s-au părut corecte? Dacă nu, la cine și de ce?
5. Pe o scară de la 1 la 10, cât de ușor ați putea lucra cu acest program de luna viitoare? Ce l-ar face 10?
