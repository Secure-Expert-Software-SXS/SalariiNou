#!/usr/bin/env python3
"""
Anonimizare (pseudonimizare) a bazei de date FoxPro a programului vechi de salarii.

Ce face:
  - copiaza toate fisierele .dbf/.fpt/.dbc/.dct/.dcx din programul vechi intr-un folder nou;
  - NU copiaza indexurile .cdx (pot contine nume si CNP-uri; se pot regenera);
  - inlocuieste in copie numele, CNP-urile, actele de identitate, adresele, telefoanele,
    e-mailurile, cardurile si numerele certificatelor medicale cu valori false;
  - aceeasi persoana primeste acelasi nume fals si acelasi CNP fals in toate tabelele,
    ca legaturile dintre tabele (si calculul pe CNP la cumul de functii) sa ramana corecte;
  - sumele, orele, zilele, sporurile si datele contractelor raman neschimbate,
    ca noul motor de calcul sa poata fi testat pe ele;
  - parola tuturor utilizatorilor din copie devine "parola";
  - la final verifica faptul ca niciun CNP real si niciun nume complet real nu a ramas.

Cheia folosita pentru maparea valorilor e generata aleator la fiecare rulare si nu se salveaza,
deci maparea nu poate fi inversata.

Atentie: rezultatul este pseudonimizat, nu anonim in sens strict (salariile, functiile si
sectiile raman). Copia se pastreaza doar local si NU se urca pe GitHub.

Utilizare:
  python anonimizare.py <folder program vechi Salarii> <folder destinatie>
Necesita: pip install dbfread
"""
import hashlib
import hmac
import os
import re
import shutil
import struct
import sys

from dbfread import DBF

SECRET = os.urandom(32)
ENC = "cp1250"

NUME_FALSE = """POPESCU IONESCU POPA RADU DUMITRU STAN STOICA GHEORGHE MATEI CIOBANU
CONSTANTIN MARIN NISTOR FLOREA MOLDOVAN SERBAN BARBU LUPU TUDOR DOBRE ENACHE
VLAD COJOCARU MUNTEANU OPREA DINU ROMAN ILIE PREDA NEAGU ZAHARIA CRISTEA
SANDU MIHAI TOMA COSTEA PAUN DRAGOMIR BALAN ANDREI CHIRIAC MOCANU URSU
OLTEANU STANCIU NICOLAE GRIGORE FILIP CAZACU SIMION PETRESCU ALBU MANOLE
BOGDAN LAZAR VOICU MIRON GHITA SAVA""".split()
PRENUME_F = """MARIA ELENA IOANA ANDREEA ANA MIHAELA CRISTINA ALEXANDRA GABRIELA DANIELA
ALINA LAURA ADRIANA CARMEN DIANA SIMONA MONICA RALUCA CORINA OANA ROXANA
IRINA LILIANA NICOLETA ADINA FLORENTINA LUMINITA CAMELIA LOREDANA RODICA""".split()
PRENUME_M = """ION ANDREI ALEXANDRU MIHAI GHEORGHE VASILE CONSTANTIN DAN NICOLAE ADRIAN
FLORIN MARIUS COSTEL CRISTIAN STEFAN VLAD BOGDAN SORIN DANIEL GABRIEL
LUCIAN OVIDIU RADU CATALIN EMIL VIOREL IULIAN PAUL VICTOR TUDOR""".split()
VOCAB_FALS = set(NUME_FALSE) | set(PRENUME_F) | set(PRENUME_M) | {"ANONIMIZAT", "UTILIZATOR", "TEST"}

# ---------- reguli pe tabele ----------------------------------------------------------
# tip: 'nume' (nume de familie), 'prenume', 'nume_complet' (nume + prenume in acelasi camp),
#      'cnp', 'gol' (se goleste), 'text' (devine ANONIMIZAT), 'cifre' (cifre false, aceeasi lungime),
#      'user', 'parola'
COMUNE = {
    "NUME": "nume", "PRENUME": "prenume", "NUME_ANT": "nume", "PRENUME2": "prenume",
    "CNP": "cnp", "SERIABI": "gol", "BIELIBERAT": "gol", "BIDATA": "gol",
    "NRCARD": "cifre", "OFPOSTAL": "gol", "STRADA": "gol", "NR": "gol", "BLOC": "gol",
    "SCARA": "gol", "ETAJ": "gol", "AP": "gol", "LOC": "gol", "TELEFON": "gol",
    "INITIALA": "gol",
}
REGULI = {
    "fispers.dbf": COMUNE,
    "istoric.dbf": dict(COMUNE, **{
        "NUME_TATA": "gol", "NUME_MAMA": "gol", "NUME_SOT": "gol", "DOM_STABIL": "gol",
        "DOM_FLOT": "gol", "DATA_NAST": "gol", "LOC_NAST": "gol", "JUD_NAST": "gol",
        "CARNETMUNC": "gol", "GRSANG": "gol", "INCORP": "gol", "VATRA": "gol",
        "COD_LIVRET": "gol", "DATA_LIVR": "gol", "STARE_CIVI": "gol", "CETATENIE": "gol",
        "NATIONALIT": "gol", "NR_LEGIT": "gol", "ACT_PLECAR": "gol", "MOTIV": "gol",
        "INSPECTOR": "gol"}),
    "state_plata.dbf": {"NUME": "nume", "PRENUME": "prenume", "CNP": "cnp"},
    "dedang.dbf": {"NUME": "nume", "PRENUME": "prenume", "CNP": "cnp"},
    "declaratiel153_persoana.dbf": {"NUME": "nume", "PRENUME": "prenume", "CNP": "cnp"},
    "declaratiem500_persoana.dbf": {"NUME": "nume", "PRENUME": "prenume", "CNP": "cnp"},
    "asigurat.dbf": {"CNPASIG": "cnp", "NUMEASIG": "nume_complet", "CNPANT": "cnp", "NUMEANT": "nume_complet"},
    "declaratieunica.dbf": {"NUME_DECLA": "nume", "PRENUME_DE": "prenume"},
    "declaratie205.dbf": {"NUME_DECL": "nume_complet"},
    "declaratie205_dateidentificare.dbf": {"TELEFON": "gol", "MAIL": "gol"},
    "declaratiel153.dbf": {"NUME_INT": "nume_complet", "TELEFON": "gol", "EMAIL": "gol"},
    "declaratiem500.dbf": {"NUME_INT": "nume_complet", "TELEFON": "gol", "MAIL": "gol"},
    "angajator.dbf": {"TELSOC": "gol", "MAILSOC": "gol", "TELFISC": "gol", "MAILFISC": "gol"},
    "date_soc.dbf": {f: "nume_complet" for f in ["NUME_SEMNA", "NUME_SEMN2", "NUME_SEMN3", "NUME_SEMN4",
                                                  "NUME_SEMN5", "NUME_SEMN6", "NUME_M500", "NUME_L153"]}
                    | {f: "gol" for f in ["TELEFON", "EMAIL", "TEL_SEDS", "EMAIL_SEDS", "TEL_M500",
                                          "EMAIL_M500", "TEL_L153", "EMAIL_L153"]},
    "ajdeces.dbf": {"CNP_D": "cnp"},
    "concmang.dbf": {"NUME_CM": "nume_complet", "CNP_COPIL": "cnp", "NRCERTIF": "cifre", "SERIA": "cifre",
                     "NUMAR": "cifre", "SERIE_INI": "cifre", "NUMAR_INI": "cifre", "ME_NR": "cifre"},
    "retang.dbf": {"ACT": "text", "DESTINATIE": "text", "DESTINATAR": "text"},
    "utilizatori.dbf": {"USERNAME": "user", "NUME": "text", "PAROLA": "parola"},
    "acces_log.dbf": {"USERNAME": "user", "OBSERVATII": "gol"},
}
SARIT = {"foxuser.dbf", "foxuser.fpt"}
COPIAT_EXT = {".dbf", ".fpt", ".dbc", ".dct", ".dcx"}


def h(*parts):
    return hmac.new(SECRET, "|".join(str(p) for p in parts).encode("utf-8"), hashlib.sha256).digest()


def alege(lista, cheie):
    return lista[int.from_bytes(h(cheie)[:4], "big") % len(lista)]


def token_fals(tok, tip):
    tok = tok.strip().upper()
    if not tok:
        return tok
    if tip == "prenume":
        lista = PRENUME_F if tok.endswith("A") else PRENUME_M
        return alege(lista, "P" + tok)
    return alege(NUME_FALSE, "N" + tok)


def nume_fals(val, tip):
    parti = re.split(r"([\s\-\.]+)", val.strip())
    out = []
    for i, p in enumerate(parti):
        if not p or re.fullmatch(r"[\s\-\.]+", p):
            out.append(p)
            continue
        if tip == "nume_complet":
            out.append(token_fals(p, "nume" if i == 0 else "prenume"))
        else:
            out.append(token_fals(p, tip))
    return "".join(out)


def cnp_control(c12):
    k = "279146358279"
    s = sum(int(a) * int(b) for a, b in zip(c12, k)) % 11
    return "1" if s == 10 else str(s)


def cnp_fals(cnp):
    c = re.sub(r"\D", "", cnp)
    if len(c) != 13:
        return "".join(str(b % 10) for b in h("CNPX", cnp)[:13]) if c else ""
    d = h("CNP", c)
    zi = 1 + d[0] % 28
    judet = 1 + d[1] % 46
    nnn = 1 + int.from_bytes(d[2:4], "big") % 999
    c12 = c[0] + c[1:5] + f"{zi:02d}" + f"{judet:02d}" + f"{nnn:03d}"
    return c12 + cnp_control(c12)


def cifre_false(val, cheie):
    v = val.strip()
    if not v:
        return v
    d = h("CIF", cheie, v)
    return "".join(str(b % 10) for b in d)[: len(v)]


def str2pass(p):
    return str(sum(ord(ch) * 3234 * (i + 1) for i, ch in enumerate(p)))


def campuri(raw):
    """Citeste descriptorii de campuri din headerul DBF -> lista (nume, tip, offset, lungime)."""
    hdr_len = struct.unpack("<H", raw[8:10])[0]
    rez, pos, off = [], 32, 1
    while pos + 32 <= hdr_len and raw[pos] != 0x0D:
        d = raw[pos:pos + 32]
        nume = d[:11].split(b"\x00")[0].decode("ascii", "replace").upper()
        tip = chr(d[11])
        lung = d[16]
        rez.append((nume, tip, off, lung))
        off += lung
        pos += 32
    return rez


def anonimizeaza_dbf(cale, reguli, stat):
    raw = bytearray(open(cale, "rb").read())
    nrec = struct.unpack("<I", raw[4:8])[0]
    hdr_len = struct.unpack("<H", raw[8:10])[0]
    rec_len = struct.unpack("<H", raw[10:12])[0]
    fl = [f for f in campuri(raw) if f[0] in reguli]
    if not fl:
        return
    for r in range(nrec):
        base = hdr_len + r * rec_len
        if base + rec_len > len(raw):
            break
        for nume, tip, off, lung in fl:
            a, b = base + off, base + off + lung
            val = raw[a:b].decode(ENC, "replace")
            if not val.strip():
                continue
            regula = reguli[nume]
            if tip == "D":
                nou = " " * lung
            elif regula in ("nume", "prenume", "nume_complet"):
                nou = nume_fals(val, regula)
            elif regula == "cnp":
                nou = cnp_fals(val.strip())
            elif regula == "gol":
                nou = ""
            elif regula == "text":
                nou = "ANONIMIZAT"
            elif regula == "cifre":
                nou = cifre_false(val, nume)
            elif regula == "user":
                k = val.strip().lower()
                nou = "user" + str(int.from_bytes(h("U", k)[:2], "big") % 1000)
            elif regula == "parola":
                nou = str2pass("parola")
            else:
                continue
            if tip in ("N", "F"):
                buf = nou[-lung:].rjust(lung)
            else:
                buf = nou[:lung].ljust(lung)
            raw[a:b] = buf.encode(ENC, "replace")
            stat[nume] = stat.get(nume, 0) + 1
    open(cale, "wb").write(raw)


def colecteaza_reale(src):
    """CNP-urile si perechile (nume, prenume) reale, doar pentru verificarea finala (tinute in memorie)."""
    cnp, perechi = set(), set()
    for rel in ["Data/Model/fispers.dbf", "Data/Model/istoric.dbf", "Data/Model/state_plata.dbf",
                "Data/Model/dedang.dbf"]:
        p = os.path.join(src, rel)
        if not os.path.exists(p):
            continue
        for rec in DBF(p, encoding=ENC, char_decode_errors="replace", ignore_missing_memofile=True):
            c = re.sub(r"\D", "", str(rec.get("CNP") or ""))
            if len(c) == 13:
                cnp.add(c)
            n = (rec.get("NUME") or "").strip().upper()
            pr = (rec.get("PRENUME") or "").strip().upper()
            if len(n) >= 3 and len(pr) >= 3:
                perechi.add((n, pr))
    return cnp, perechi


def verifica(dst, cnp_reale, perechi):
    probleme = 0
    # "NUME PRENUME" apare ca text de completat in unele tabele (ex. dedang), nu e o persoana
    perechi = {(a.split()[0], b.split()[0]) for a, b in perechi
               if a.split() and b.split() and a.split()[0] not in VOCAB_FALS | {"NUME"}}
    for root, _, files in os.walk(dst):
        for f in files:
            p = os.path.join(root, f)
            data = open(p, "rb").read()
            gasite = set()
            for run in re.findall(rb"\d{13,}", data):
                for i in range(len(run) - 12):
                    c = run[i:i + 13].decode()
                    if c in cnp_reale:
                        gasite.add(c)
            if gasite:
                print(f"  ATENTIE: {len(gasite)} CNP-uri reale gasite in {os.path.relpath(p, dst)}")
                probleme += len(gasite)
            if f.lower().endswith(".dbf"):
                tok = re.findall(r"[A-ZĂÂÎȘȚŞŢ]+", data.decode(ENC, "replace").upper())
                n = len({(a, b) for a, b in zip(tok, tok[1:])} & perechi)
                if n:
                    print(f"  ATENTIE: {n} nume complete reale gasite in {os.path.relpath(p, dst)}")
                    probleme += n
    return probleme


def main():
    if len(sys.argv) != 3:
        print(__doc__)
        sys.exit(1)
    src, dst = sys.argv[1], sys.argv[2]
    if os.path.abspath(dst).startswith(os.path.abspath(src)):
        sys.exit("Folderul destinatie trebuie sa fie in afara programului vechi.")
    print("1/3 Copiez fisierele de date (fara indexuri .cdx)...")
    copiate = []
    for root, _, files in os.walk(src):
        for f in files:
            ext = os.path.splitext(f)[1].lower()
            if ext not in COPIAT_EXT or f.lower() in SARIT:
                continue
            s = os.path.join(root, f)
            d = os.path.join(dst, os.path.relpath(s, src))
            os.makedirs(os.path.dirname(d), exist_ok=True)
            shutil.copy2(s, d)
            copiate.append(d)
    print(f"    {len(copiate)} fisiere copiate")
    print("2/3 Inlocuiesc datele personale...")
    stat = {}
    for d in copiate:
        reg = REGULI.get(os.path.basename(d).lower())
        if reg and d.lower().endswith(".dbf"):
            anonimizeaza_dbf(d, reg, stat)
    print("    valori inlocuite:", sum(stat.values()))
    print("3/3 Verific ca nu au ramas CNP-uri sau nume reale...")
    cnp_reale, perechi = colecteaza_reale(src)
    probleme = verifica(dst, cnp_reale, perechi)
    print(f"    verificate {len(cnp_reale)} CNP-uri si {len(perechi)} nume reale")
    if probleme:
        print(f"REZULTAT: {probleme} probleme gasite - NU folositi copia pana nu sunt rezolvate.")
        sys.exit(2)
    print("REZULTAT: OK - nu a ramas niciun CNP real si niciun nume complet real.")


if __name__ == "__main__":
    main()
