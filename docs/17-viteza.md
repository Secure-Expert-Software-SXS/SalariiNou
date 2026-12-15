# Viteza pe un spital mare

Măsurarea: `tests/Salarii.Teste/MultiSpital/VitezaTeste.cs`, doar la cerere (durează ~1–2 minute):

```
$env:MASURARE_VITEZA = "1"; dotnet test --project tests/Salarii.Teste --filter-class "*VitezaTeste"; Remove-Item Env:MASURARE_VITEZA
```

Copia de date are ~300 de angajați activi; testul o înmulțește de 4 ori (alte mărci, alte CNP-uri cu cifra de control
corectă, aceleași sume și concedii), deci ~1.200 de angajați activi și ~4.500 de contracte cu tot istoricul din programul
vechi (~108.000 de concedii, ~104.000 de rânduri de ore speciale). Se importă într-un spital de test, apoi fiecare
operație se cere prin API, ca de la interfață. Timpii se scriu în `%TEMP%/salarii_viteza.txt` (fără date ale angajaților).

## 12 decembrie 2026 (calculator de dezvoltare, PostgreSQL local)

| Operația | Înainte | După |
| --- | ---: | ---: |
| Importul din programul vechi (o dată, la punerea în funcțiune) | 34 s | 34 s |
| Lista angajaților, fișa, luna unui angajat | 0,1 s | 0,1 s |
| Pontajul tuturor | 0,4 s | 0,4 s |
| Verificarea dinainte de calcul | 2,2 s | 1,4 s |
| Calculul lunii | 2,1 s | 1,4 s |
| Statul de plată: ecran / PDF / Excel | 0,1 / 1,1 / 0,7 s | la fel |
| Fluturașii tuturor (PDF) | 1,6 s | 1,6 s |
| Recapitulația, nota contabilă | 1,5–1,7 s | 0,6–0,7 s |
| D112 (rezumat și verificare) | 1,7 s | 0,8 s |
| Listele lunare din sume (rețineri, sporuri, concedii, gărzi, prime) | 1,4–1,9 s | 0,7–0,9 s |
| Listele de personal, foaia de prezență (ecran) | sub 0,1 s | la fel |
| Foaia de prezență PDF (toate locurile de muncă) | 0,9 s | 0,9 s |

Ce s-a schimbat: `DateSpital.CitesteDin` (folosit de calcul, de documentele din sume și de D112) citea toate datele
angajaților într-o singură cerere cu `Include`, și cu rezultatul complet (JSON) al fiecărei luni calculate vreodată. Acum
fiecare tabel se citește o dată și rândurile se pun la contractul lor, iar rezultatele lunilor se citesc fără JSON
(motorul folosește din ele doar salariul de bază și zilele lucrate; documentele citesc JSON-ul lunii lor direct).

Nemăsurat: închiderea lunii (copia are probleme D112 care o opresc, ca în realitate) și fișierul D112 (din același motiv).
Ce crește în timp: istoricul (concedii, ore, rezultate) se citește în întregime la fiecare calcul; timpii de mai sus
includ deja tot istoricul adus din programul vechi în copie. Dacă va fi nevoie, următorul pas e citirea doar a lunilor folosite
de motor (ultimele 12 pentru concediul medical, ultimele 3 cu salariu pentru concediul de odihnă).
