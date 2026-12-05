"""Pune câțiva angajați inventați în spitalul local „demo” și calculează luna, prin API (ca interfața).

Folosire (cu API-ul pornit: dotnet run --project src/Salarii.Api):
    python tools/demo_spital.py [--api http://localhost:5056]

Contul de test se citește din web/.cont-demo.local (ignorat de git). Toate datele sunt inventate: nume, CNP-uri
(cu cifra de control corectă), numere de card. Scriptul se rulează o dată, pe spitalul demo proaspăt creat din șablon.
"""

import argparse
import http.cookiejar
import json
import pathlib
import sys
import urllib.error
import urllib.request

RADACINA = pathlib.Path(__file__).resolve().parent.parent
CARD = "4000123412347777"


def cont_demo():
    valori = {}
    for linie in (RADACINA / "web" / ".cont-demo.local").read_text(encoding="utf-8").splitlines():
        if "=" in linie:
            k, v = linie.split("=", 1)
            valori[k.strip()] = v.strip()
    return valori["E2E_EMAIL"], valori["E2E_PAROLA"]


def cnp(sex_secol, an, luna, zi, judet, nr):
    baza = f"{sex_secol}{an % 100:02d}{luna:02d}{zi:02d}{judet:02d}{nr:03d}"
    suma = sum(int(c) * int(p) for c, p in zip(baza, "279146358279"))
    control = suma % 11
    return baza + str(1 if control == 10 else control)


class Api:
    def __init__(self, adresa):
        self.adresa = adresa.rstrip("/")
        self.deschide = urllib.request.build_opener(urllib.request.HTTPCookieProcessor(http.cookiejar.CookieJar())).open

    def cerere(self, metoda, cale, corp=None):
        date = None if corp is None else json.dumps(corp).encode("utf-8")
        r = urllib.request.Request(self.adresa + cale, data=date, method=metoda,
                                   headers={"Content-Type": "application/json"} if date else {})
        try:
            with self.deschide(r) as raspuns:
                text = raspuns.read().decode("utf-8")
                return json.loads(text) if text else None
        except urllib.error.HTTPError as e:
            sys.exit(f"{metoda} {cale}: {e.code} {e.read().decode('utf-8', 'replace')}")


def main():
    arg = argparse.ArgumentParser()
    arg.add_argument("--api", default="http://localhost:5056")
    api = Api(arg.parse_args().api)

    email, parola = cont_demo()
    api.cerere("POST", "/api/autentificare/logare", {"email": email, "parola": parola})
    if api.cerere("GET", "/api/spital/rezumat")["contracte"] > 0:
        sys.exit("Spitalul demo are deja angajați; scriptul se rulează o singură dată.")

    n = "/api/spital/nomenclatoare"
    toate = api.cerere("GET", n)
    regim8 = next(r["id"] for r in toate["regimuriLucru"] if r["denumire"].endswith("8 ore"))
    banca = api.cerere("POST", f"{n}/banci", {"nume": "Banca Demo", "card": True})["id"]
    functii = {d: api.cerere("POST", f"{n}/functii", {"denumire": d, "conducere": False, "studiiSuperioare": s})["id"]
               for d, s in [("Medic specialist", True), ("Asistent medical", False), ("Infirmier", False),
                            ("Economist", True)]}
    locuri = {d: api.cerere("POST", f"{n}/locuri-munca", {"denumire": d})["id"]
              for d in ["Secția Medicină internă", "Secția Chirurgie", "Contabilitate"]}
    for spor in [{"denumire": "Spor pentru condiții periculoase", "denumireScurta": "Spor cond.", "fel": "Obisnuit",
                  "modCalcul": "ProcentDinSalariu", "procent": 15},
                 {"denumire": "Indemnizație de conducere", "denumireScurta": "Ind. cond.", "fel": "Obisnuit",
                  "modCalcul": "SumaFixa", "valoareImplicita": 800}]:
        api.cerere("POST", f"{n}/sporuri", spor)
    for retinere in [{"denumire": "Rată bancară", "modCalcul": "SumaFixa"},
                     {"denumire": "Poprire", "modCalcul": "ProcentDinVenitulBrut", "procent": 20, "categorie": "Poprire"}]:
        api.cerere("POST", f"{n}/tipuri-retinere", retinere)

    api.cerere("POST", "/api/spital/luna/pornire", {"luna": "2026-09-01"})

    angajati = [
        ("POPESCU", "Elena", cnp(2, 1979, 3, 14, 40, 101), "Medic specialist", "Secția Medicină internă", 13250, (21, 4)),
        ("IONESCU", "Mihai", cnp(1, 1985, 7, 2, 40, 102), "Medic specialist", "Secția Chirurgie", 12780, (14, 9)),
        ("DUMITRU", "Ana", cnp(2, 1990, 11, 23, 40, 103), "Asistent medical", "Secția Medicină internă", 6420, (11, 2)),
        ("STAN", "Ioana", cnp(2, 1996, 5, 8, 40, 104), "Asistent medical", "Secția Chirurgie", 5980, (5, 7)),
        ("CONSTANTIN", "Vasile", cnp(1, 1972, 9, 30, 40, 105), "Infirmier", "Secția Chirurgie", 4520, (28, 0)),
        ("MARIN", "Cristina", cnp(2, 1988, 1, 17, 40, 106), "Economist", "Contabilitate", 7310, (13, 5)),
    ]
    for nume, prenume, c, functie, loc, salariu, (ani, luni) in angajati:
        api.cerere("POST", "/api/spital/angajati", {
            "persoana": {"cnp": c, "nume": nume, "prenume": prenume},
            "dataAngajare": f"{2026 - ani}-02-01",
            "contract": {"contBancar": CARD, "bancaId": banca},
            "incadrare": {"functieId": functii[functie], "locMuncaId": locuri[loc], "regimLucruId": regim8,
                          "salariuTarifar": salariu},
            "vechime": {"ani": ani, "luni": luni, "zile": 0, "laData": "2026-09-01"},
        })

    calcul = api.cerere("POST", "/api/spital/luna/calcul")
    print(f"Spitalul demo: {len(angajati)} angajați inventați, luna {calcul['luna']} calculată "
          f"({calcul['calculati']} calculați, {calcul['necalculati']} necalculați).")


if __name__ == "__main__":
    main()
