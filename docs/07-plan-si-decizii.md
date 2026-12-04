# Plan și decizii

## Decizii luate

| Data | Decizie |
| --- | --- |
| 2026-12-04 | Firma familiei deține drepturile asupra programului vechi; codul poate fi folosit integral. |
| 2026-12-04 | Noul program păstrează toate funcționalitățile, cu interfață modernă, pentru mai multe spitale. |
| 2026-12-04 | Dezvoltarea se face în Claude Code, cu codul pe GitHub (repository privat). |
| 2026-12-04 | Datele reale nu intră în proiect; se lucrează pe o copie pseudonimizată, păstrată local. |

## De decis

- [ ] Stack-ul final: .NET + React (propus) sau altă variantă.
- [ ] Unde rulează: pe serverul fiecărui spital sau în cloud, ca serviciu pentru mai multe spitale.
- [ ] Cine validează regulile de calcul (un specialist în salarizare dintr-un spital).
- [ ] Tratarea greșelilor găsite în programul vechi (vezi `02-calcul-salariu.md`).

## Etape

| Etapă | Ce se face | Estimare |
| --- | --- | --- |
| 1. Fundație | Schelet soluție, import DBF, motor de calcul pentru o lună, test golden pe septembrie 2026 | 6–10 săptămâni |
| 2. Date | Model complet, migrare inclusiv istoric, parametri cu perioadă de valabilitate | 2–3 săptămâni |
| 3. Interfață | Fișe personal, pontaj, concedii, gărzi, nomenclatoare, setări, utilizatori și roluri | 6–8 săptămâni |
| 4. Ieșiri | D112, export bancă, state de plată, fluturași, apoi celelalte rapoarte și declarații | 4–6 săptămâni |
| 5. Paralel | 2–3 luni reale calculate în ambele programe și comparate | 2–3 luni |

Estimările se revizuiesc după etapa 1.

## Prima sesiune în Claude Code

1. Confirmă cu Andrei stack-ul propus.
2. Creează soluția (.NET + React) după structura din `CLAUDE.md`, cu un test care rulează.
3. Scrie importul din DBF pentru tabelele necesare calculului (`fispers`, `SalariiTarifare`, `spang`, `sporuri`,
   `sporvec`, `OreSpeciale`, `CONCANG`, `CONCMANG`, `Garzi_Ang`, `retang`, `dedang`, `parlun`, `setari`, `grilaimp`).
4. Începe motorul de calcul cu pașii simpli (salariu de bază, spor de vechime) și testul golden pentru ei.
