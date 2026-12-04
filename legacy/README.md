# Codul programului vechi (doar citire)

Sursele Visual FoxPro 9 ale programului „Salarii”, convertite în text UTF-8 ca să poată fi citite și căutate:

- `progs/*.prg.txt` – programele (`main`, `init`, `proced` = funcții comune).
- `forms/*.scx.txt` – ferestrele. Fiecare obiect apare ca `=== Parinte.Obiect [clasa]`, cu proprietățile
  importante (`props:`) și codul metodelor (`PROCEDURE ... ENDPROC`).
- `reports/*.frx.txt` – rapoartele: câmpurile și expresiile tipărite.
- `menus/main.mnx.txt` – meniul principal (opțiune → comandă).
- `libs/*.vcx.txt` – clasele vizuale.
- `SALARII.PJX.txt` – lista fișierelor din proiect.
- `schema_tabele.txt` – structura tuturor tabelelor (câmp:tip+lungime, număr de rânduri).

Nu conține date personale. Nu se modifică: e referința pentru comportamentul de reprodus.
