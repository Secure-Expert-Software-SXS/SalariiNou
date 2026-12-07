"""Generează clasele C# pentru tabelele DBF importate, pornind de la legacy/schema_tabele.txt.

Rulare (din rădăcina proiectului):
    python tools/genereaza_tabele_dbf.py

Scrie src/Salarii.Import/Tabele/Tabele.g.cs. Nu modifica fișierul generat de mână:
adaugă tabelul în lista TABELE de mai jos și rulează din nou scriptul.

Reguli de tipuri:
    C -> string          D -> DateOnly?        L -> bool        I -> int
    T -> DateTime?       N, F, Y, B -> decimal (bani = decimal, niciodată double)
    N fără zecimale, cu numele MARCA, MARCA_INL sau care începe cu ID -> long (identificatori)
"""

from __future__ import annotations

import re
import sys
from pathlib import Path

RADACINA = Path(__file__).resolve().parent.parent
SCHEMA = RADACINA / "legacy" / "schema_tabele.txt"
IESIRE = RADACINA / "src" / "Salarii.Import" / "Tabele" / "Tabele.g.cs"

# (clasa C#, calea fișierului relativă la DATA_DIR, descriere)
TABELE = [
    ("Fispers", "Data/Model/fispers.dbf", "Fișa personală a fiecărui angajat, cu rezultatele calculului lunii curente."),
    ("SalariiTarifare", "Data/Model/SALARIITARIFARE.DBF", "Istoricul salariului tarifar pe angajat, cu perioadă de valabilitate."),
    ("Spang", "Data/Model/spang.dbf", "Sporurile acordate fiecărui angajat."),
    ("Sporuri", "Data/Model/sporuri.dbf", "Nomenclatorul de sporuri și modul lor de calcul."),
    ("Sporvec", "Data/Model/sporvec.DBF", "Grila sporului de vechime."),
    ("OreSpeciale", "Data/Model/OreSpeciale.dbf", "Ore suplimentare, de noapte, absențe, pe perioade."),
    ("Concang", "Data/Model/CONCANG.DBF", "Concediile de odihnă și alte absențe ale angajaților."),
    ("Concmang", "Data/Model/CONCMANG.DBF", "Concediile medicale."),
    ("GarziAng", "Data/Model/Garzi_Ang.dbf", "Gărzile efectuate de angajați."),
    ("Retang", "Data/Model/retang.dbf", "Reținerile din salariu."),
    ("Dedang", "Data/Model/dedang.dbf", "Persoanele în întreținere (pentru deducerea personală)."),
    ("Parlun", "Data/Model/parlun.dbf", "Parametrii lunii: salariu minim, procente de contribuții etc."),
    ("Setari", "Data/Model/setari.dbf", "Setările programului (ID, valoare numerică, valoare text)."),
    ("Grilaimp", "Data/Model/grilaimp.dbf", "Grila de impozitare."),
    ("Inchlun", "Inchlun.dbf", "Lunile de lucru; ultima înregistrare e luna curentă."),
    ("Zile", "zile.dbf", "Calendarul: pentru fiecare lună, ZI1..ZI31 = ziua e lucrătoare."),
    ("Concedii", "Data/Model/concedii.dbf", "Nomenclatorul de concedii (tip, plătit)."),
    ("ConcediiTip", "Data/Model/concedii_tip.dbf", "Tipurile de concedii (Odihna, Evenimente, FaraPlata, ZiLiberCopilSc)."),
    ("PrimeAng", "Data/Model/primeang.dbf", "Primele acordate angajaților, pe dată."),
    ("Plafonari", "Data/Model/Plafonari.dbf", "Plafonări de sume brute pe perioade."),
    ("PlafonariCataloage", "Data/Model/Plafonari_Cataloage.dbf", "Legătura plafonare – spor."),
    ("SporuriConfig", "Data/Model/Sporuri_Config.dbf", "Configurări suplimentare ale sporurilor (ex. anulare de sporul Covid)."),
    ("Istoric", "Data/Model/istoric.dbf", "Fișele lunilor închise (o linie pe marcă și lună)."),
    ("ConfCM", "Data/Model/CONFCM.DBF", "Transele concediilor medicale: cine plătește ziua a N-a (unitate / asigurări)."),
    ("ConcMed", "Data/Model/concmed.dbf", "Nomenclatorul tipurilor de concediu medical (cod indemnizație, BASS, FAAMBP)."),
    ("Garzi", "Data/Model/garzi.dbf", "Tipurile de gărzi: procent, formula bazei de calcul, orele de bază."),
    ("GarziOre", "Data/Model/garzi_ore.dbf", "Numărul mediu lunar de ore pentru fiecare regim de lucru (la gărzi)."),
    ("Functii", "Data/Model/Functii.dbf", "Nomenclatorul de funcții (UMF, categoria pentru OUG 63/2023)."),
    ("ParametriLunari", "Data/Model/ParametriLunari.dbf", "Parametri lunari suplimentari (ex. salariul minim pentru studii superioare)."),
    ("HandicapGrade", "Data/Model/handicap_grade.dbf", "Gradele de handicap și scutirile lor (impozit, CAS, CASS)."),
    ("Sindicate", "Data/Model/Sindicate.dbf", "Sindicatele: formula cotizației și plafonul."),
    ("Retineri", "Data/Model/retineri.DBF", "Nomenclatorul de rețineri (mod de calcul, procent, avans)."),
    ("RegLuc", "Data/Model/regluc.dbf", "Regimurile de lucru: ore pe zi, norma, dublarea salariului la timp parțial."),
    ("AjDeces", "Data/Model/AjDeces.dbf", "Ajutoarele de deces acordate angajaților, pe dată."),
    ("BurseTip", "Data/Model/BurseRezidenti_TipBurse.dbf", "Tipurile de burse pentru medicii rezidenți: valoare, plafon."),
    ("Prime", "Data/Model/prime.dbf", "Nomenclatorul tipurilor de prime."),
    ("Banci", "Data/Model/banci.dbf", "Băncile pentru plata pe card."),
    ("BanciCfg", "Data/Model/banci_cfg.dbf", "Coloanele listei Excel trimise fiecărei bănci."),
    ("Gradatii", "Data/Model/gradatii.dbf", "Gradațiile (funcții de execuție)."),
    ("Grade", "Data/Model/grade.DBF", "Gradele (funcții de conducere)."),
    ("DateSoc", "Data/Model/date_soc.dbf", "Datele unității: CUI, adrese, telefon, casa de sănătate, cine semnează declarațiile."),
    ("CaseAsig", "Data/Model/case_asig.dbf", "Casele de asigurări de sănătate folosite în fișă, cu codul lor din D112."),
    ("NoteContabileDefinire", "Data/Model/notecontabile_definire.dbf", "Rândurile notei contabile: explicația, conturile, articolul, sumele adunate (FORMULA)."),
    ("Articol", "Data/Model/articol.dbf", "Clasificația bugetară (articolele folosite în nota contabilă)."),
]

# Numele lungi din luna.dbc, folosite în codul FoxPro (în DBF sunt tăiate la 10 caractere).
# Se pun în comentariul proprietății, ca să poți căuta în legacy/ după ele.
NUME_LUNGI = {
    "Fispers": ["nrcontractm", "datacontractm", "tipcontractm", "reglucdescr", "dataincetare", "primastab09",
                "casaasigurari", "pers_intretinere", "salincadrare", "bonuri_masa", "fara_bonuri", "cumul_functii",
                "co_rezidenti", "id_inlocuitor", "id_sindicat", "drept_bonuri"],
    "Concang": ["anul_trecut"],
    "Istoric": ["orelucratoare"],
    "Concmang": ["inrtotalzile", "baza_calcul", "zile_baza_calc", "cuant_indemn", "tot_zi_lucr", "zile_ind_ang",
                 "suma_ind_ang", "zile_ind_bug", "suma_ind_bug", "zile_ind_fas", "suma_ind_fas"],
}

TIPURI = {
    "C": ("string", "Text", '""'),
    "D": ("DateOnly?", "Data", None),
    "L": ("bool", "Logic", None),
    "I": ("int", "Intreg", None),
    "T": ("DateTime?", "DataOra", None),
    "N": ("decimal", "Numar", None),
    "F": ("decimal", "Numar", None),
    "Y": ("decimal", "Numar", None),
    "B": ("decimal", "Numar", None),
    "M": ("string", "Memo", '""'),  # memo: textul e în fișierul .fpt alăturat
}


def citeste_schema() -> dict[str, list[tuple[str, str, int, int]]]:
    """Întoarce {cale relativă cu litere mici: [(nume, tip, lungime, zecimale)]}."""
    rezultat: dict[str, list[tuple[str, str, int, int]]] = {}
    linii = SCHEMA.read_text(encoding="utf-8").splitlines()
    for i, linie in enumerate(linii):
        m = re.match(r"^## (\S+)", linie)
        if not m or i + 1 >= len(linii):
            continue
        campuri = []
        for bucata in linii[i + 1].split(","):
            bucata = bucata.strip()
            mc = re.fullmatch(r"(\w+):(\w)(\d+)(?:\.(\d+))?", bucata)
            if not mc:
                continue  # ex. _NullFlags:01
            nume, tip, lungime, zecimale = mc.group(1), mc.group(2), int(mc.group(3)), int(mc.group(4) or 0)
            if nume.upper() == "_NULLFLAGS":
                continue
            campuri.append((nume.upper(), tip.upper(), lungime, zecimale))
        rezultat[m.group(1).lower()] = campuri
    return rezultat


def este_identificator(nume: str, tip: str, zecimale: int) -> bool:
    return tip == "N" and zecimale == 0 and (nume in ("MARCA", "MARCA_INL") or nume.startswith("ID"))


def genereaza_clasa(clasa: str, cale: str, descriere: str, campuri) -> str:
    out = []
    out.append(f"/// <summary>{descriere} Fișier: <c>{cale}</c>.</summary>")
    out.append(f"public sealed partial record {clasa}")
    out.append("{")
    out.append(f'    public const string CaleRelativa = "{cale}";')
    out.append("")
    lungi = {n[:10].upper(): n for n in NUME_LUNGI.get(clasa, [])}
    for nume, tip, lungime, zecimale in campuri:
        if tip not in TIPURI:
            sys.exit(f"{cale}: coloana {nume} are tipul {tip}, pe care importul nu îl știe.")
        tip_cs, _, implicit = TIPURI[tip]
        if este_identificator(nume, tip, zecimale):
            tip_cs = "long"
        descr = f"{tip}{lungime}" + (f".{zecimale}" if zecimale else "")
        if nume in lungi:
            descr += f"; în codul FoxPro: <c>{lungi[nume]}</c>"
        init = f" = {implicit};" if implicit else ""
        out.append(f"    /// <summary>{descr}</summary>")
        out.append(f"    public {tip_cs} {nume} {{ get; init; }}{init}")
    out.append("")
    out.append(f"    public static {clasa} Din(DbfRand r) => new()")
    out.append("    {")
    for nume, tip, _, zecimale in campuri:
        _, metoda, _ = TIPURI[tip]
        if este_identificator(nume, tip, zecimale):
            metoda = "Intreg64"
        out.append(f'        {nume} = r.{metoda}("{nume}"),')
    out.append("    };")
    out.append("}")
    return "\n".join(out)


def main() -> None:
    schema = citeste_schema()
    parti = [
        "// <auto-generated>",
        "// Generat de tools/genereaza_tabele_dbf.py din legacy/schema_tabele.txt. Nu modifica de mână.",
        "// </auto-generated>",
        "#nullable enable",
        "using Salarii.Import.Dbf;",
        "",
        "namespace Salarii.Import.Tabele;",
        "",
    ]
    for clasa, cale, descriere in TABELE:
        campuri = schema.get(cale.lower())
        if campuri is None:
            sys.exit(f"Nu găsesc tabelul {cale} în {SCHEMA}.")
        parti.append(genereaza_clasa(clasa, cale, descriere, campuri))
        parti.append("")
    IESIRE.parent.mkdir(parents=True, exist_ok=True)
    IESIRE.write_text("\n".join(parti), encoding="utf-8", newline="\n")
    print(f"Am scris {IESIRE.relative_to(RADACINA)} ({len(TABELE)} tabele).")


if __name__ == "__main__":
    main()
