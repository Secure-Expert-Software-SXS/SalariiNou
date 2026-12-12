using Salarii.Date;
using Salarii.Domeniu;

namespace Salarii.Servicii.Exersare;

/// <summary>
/// Spitalul de exersare, pentru testul cu un om de la salarizare (docs/18-test-cu-utilizator.md): un spital configurat din
/// șablonul național, cu nomenclatoarele, setările pentru declarații și 28 de angajați inventați, cu luna de lucru
/// noiembrie 2026 începută „de un coleg”: câteva concedii, un certificat medical, gărzi și rețineri. Totul se introduce
/// prin aceleași servicii ca ecranele. Toate datele sunt inventate (nume, CNP-uri cu cifra de control corectă, IBAN-uri
/// cu cifrele de control corecte, dar fără cont în spate).
///
/// Ce găsește cel care testează (și ce îi cere ghidul): la verificarea lunii, o problemă gravă pusă intenționat (RADU Andrei
/// are gărzi, dar nu are salariul din martie 2018) și o observație (BRATU Gheorghe nu are cont bancar).
/// </summary>
public static class SpitalExersare
{
    public static readonly DateOnly Luna = new(2026, 11, 1);

    /// <summary>Datele de pe fișa ghidului, pentru sarcinile celui care testează (și pentru testul care le parcurge).</summary>
    public static class Ghid
    {
        /// <summary>Angajarea nouă (sarcina 3).</summary>
        public static readonly string CnpAngajatNou = Cnp(2, 1997, 4, 18, 22, 331);
        public static readonly string IbanAngajatNou = Iban("BTRL", "0221", "0000654321");
        public const decimal SalariuAngajatNou = 6150;

        /// <summary>Salariul din martie 2018 al lui RADU Andrei, de pe ștatul de funcții (sarcina de reparare).</summary>
        public const decimal SalariuMartie2018Radu = 9870;
    }

    private sealed record Angajat(string Nume, string Prenume, string Cnp, string Functie, string Loc, decimal Salariu,
        decimal SalariuMartie2018, DateOnly DataAngajare, int AniVechime, string? Iban, bool Sindicat = false,
        string[]? Sporuri = null, string? Copil = null);

    private static readonly Angajat[] Angajati =
    [
        // Secția Medicină internă
        new("POPESCU", "Elena", Cnp(2, 1972, 3, 14, 22, 101), "Medic șef secție", "Secția Medicină internă", 17850, 12420, new(2003, 3, 1), 5, Iban("BTRL", "0221", "0000100101"), Sporuri: ["cond", "conducere"]),
        new("GHEORGHE", "Ion", Cnp(1, 1981, 7, 2, 22, 102), "Medic specialist", "Secția Medicină internă", 13120, 9150, new(2015, 2, 1), 6, Iban("BTRL", "0221", "0000100102"), Sporuri: ["cond"]),
        new("VLAD", "Maria", Cnp(2, 1988, 11, 23, 22, 103), "Asistent medical", "Secția Medicină internă", 6640, 4390, new(2012, 9, 1), 0, Iban("BRDE", "240S", "0000100103"), Sindicat: true, Sporuri: ["cond"], Copil: Cnp(6, 2016, 5, 9, 22, 201)),
        new("DUMITRU", "Ana", Cnp(2, 1990, 1, 17, 22, 104), "Asistent medical", "Secția Medicină internă", 6420, 4250, new(2014, 10, 1), 0, Iban("BTRL", "0221", "0000100104"), Sindicat: true, Sporuri: ["cond"]),
        new("LUPU", "Carmen", Cnp(2, 1993, 6, 5, 22, 105), "Asistent medical", "Secția Medicină internă", 6110, 4050, new(2017, 3, 1), 1, Iban("BTRL", "0221", "0000100105"), Sporuri: ["cond"]),
        new("MOCANU", "Petru", Cnp(1, 1976, 9, 30, 22, 106), "Infirmier", "Secția Medicină internă", 4720, 3120, new(2008, 5, 1), 4, Iban("BRDE", "240S", "0000100106"), Sindicat: true, Sporuri: ["cond"]),
        new("ENACHE", "Rodica", Cnp(2, 1970, 12, 1, 22, 107), "Îngrijitor", "Secția Medicină internă", 4480, 2980, new(2001, 4, 1), 8, Iban("BTRL", "0221", "0000100107"), Sporuri: ["cond"]),
        // Secția Chirurgie generală
        new("IONESCU", "Mihai", Cnp(1, 1985, 7, 12, 22, 108), "Medic specialist", "Secția Chirurgie generală", 12780, 8930, new(2016, 1, 1), 4, Iban("BTRL", "0221", "0000100108"), Sporuri: ["cond"]),
        new("RADU", "Andrei", Cnp(1, 1983, 2, 20, 22, 109), "Medic specialist", "Secția Chirurgie generală", 13050, 0, new(2014, 6, 1), 5, Iban("BRDE", "240S", "0000100109"), Sporuri: ["cond"]),
        new("STAN", "Ioana", Cnp(2, 1996, 5, 8, 22, 110), "Asistent medical", "Secția Chirurgie generală", 5980, 3950, new(2019, 2, 1), 0, Iban("BTRL", "0221", "0000100110"), Sindicat: true, Sporuri: ["cond"]),
        new("CONSTANTIN", "Vasile", Cnp(1, 1972, 9, 3, 22, 111), "Infirmier", "Secția Chirurgie generală", 4810, 3180, new(2004, 9, 1), 3, Iban("BTRL", "0221", "0000100111"), Sindicat: true, Sporuri: ["cond"]),
        new("SANDU", "Florin", Cnp(1, 1979, 4, 27, 22, 112), "Brancardier", "Secția Chirurgie generală", 4520, 2990, new(2010, 11, 1), 6, Iban("BRDE", "240S", "0000100112"), Sporuri: ["cond"]),
        new("BRATU", "Gheorghe", Cnp(1, 1961, 10, 15, 22, 113), "Îngrijitor", "Secția Chirurgie generală", 4480, 2980, new(1998, 2, 1), 12, null, Sporuri: ["cond"]),
        new("COSTACHE", "Liliana", Cnp(2, 1987, 8, 19, 22, 114), "Asistent medical", "Secția Chirurgie generală", 6520, 4310, new(2011, 7, 1), 0, Iban("BTRL", "0221", "0000100114"), Sporuri: ["cond"], Copil: Cnp(5, 2014, 2, 11, 22, 202)),
        // Secția ATI
        new("MUNTEANU", "Radu", Cnp(1, 1977, 1, 9, 22, 115), "Medic primar", "Secția ATI", 16340, 11380, new(2006, 10, 1), 3, Iban("BTRL", "0221", "0000100115"), Sporuri: ["ati"]),
        new("PAVEL", "Simona", Cnp(2, 1989, 3, 28, 22, 116), "Asistent medical", "Secția ATI", 6580, 4350, new(2013, 4, 1), 0, Iban("BTRL", "0221", "0000100116"), Sindicat: true, Sporuri: ["ati"]),
        new("TUDOR", "Alexandru", Cnp(1, 1991, 12, 4, 22, 117), "Asistent medical", "Secția ATI", 6300, 4170, new(2016, 9, 1), 0, Iban("BRDE", "240S", "0000100117"), Sporuri: ["ati"]),
        new("BARBU", "Daniela", Cnp(2, 1984, 6, 22, 22, 118), "Infirmier", "Secția ATI", 4810, 3180, new(2009, 3, 1), 2, Iban("BTRL", "0221", "0000100118"), Sindicat: true, Sporuri: ["ati"]),
        // Laborator analize medicale
        new("FLOREA", "Cristian", Cnp(1, 1980, 5, 16, 22, 119), "Medic primar", "Laborator analize medicale", 15920, 11090, new(2009, 1, 1), 4, Iban("BTRL", "0221", "0000100119"), Sporuri: ["cond"]),
        new("ROTARU", "Gabriela", Cnp(2, 1994, 8, 3, 22, 120), "Asistent medical", "Laborator analize medicale", 5940, 3930, new(2018, 6, 1), 0, Iban("BTRL", "0221", "0000100120"), Sporuri: ["cond"]),
        // Serviciul financiar-contabil
        new("MARIN", "Cristina", Cnp(2, 1988, 1, 7, 22, 121), "Economist", "Serviciul financiar-contabil", 7310, 4830, new(2013, 2, 1), 5, Iban("BTRL", "0221", "0000100121"), Sindicat: true),
        new("POPA", "Daniela", Cnp(2, 1975, 11, 30, 22, 122), "Șef serviciu", "Serviciul financiar-contabil", 9840, 6510, new(2005, 8, 1), 7, Iban("BRDE", "240S", "0000100122"), Sporuri: ["conducere"]),
        new("NICOLAE", "Adrian", Cnp(1, 1992, 9, 14, 22, 123), "Referent", "Serviciul financiar-contabil", 5210, 3450, new(2019, 10, 1), 2, Iban("BTRL", "0221", "0000100123")),
        // Serviciul administrativ
        new("OPREA", "Marius", Cnp(1, 1978, 4, 2, 22, 124), "Muncitor calificat", "Serviciul administrativ", 4960, 3280, new(2007, 3, 1), 6, Iban("BTRL", "0221", "0000100124"), Sindicat: true),
        new("ZAHARIA", "Dorin", Cnp(1, 1986, 10, 25, 22, 125), "Muncitor calificat", "Serviciul administrativ", 4890, 3230, new(2012, 5, 1), 3, Iban("BRDE", "240S", "0000100125")),
        new("ILIE", "Mirela", Cnp(2, 1983, 7, 18, 22, 126), "Referent", "Serviciul administrativ", 5330, 3520, new(2010, 9, 1), 4, Iban("BTRL", "0221", "0000100126")),
        new("CRISTEA", "Paul", Cnp(1, 1969, 2, 6, 22, 127), "Șef serviciu", "Serviciul administrativ", 9120, 6030, new(2002, 1, 1), 9, Iban("BTRL", "0221", "0000100127"), Sporuri: ["conducere"]),
        new("DOBRE", "Elisabeta", Cnp(2, 1995, 3, 12, 22, 128), "Îngrijitor", "Serviciul administrativ", 4420, 2920, new(2021, 4, 1), 1, Iban("BTRL", "0221", "0000100128")),
    ];

    /// <summary>
    /// Completează un spital proaspăt configurat din șablon (fără angajați). Întoarce numărul angajaților puși.
    /// </summary>
    public static int Completeaza(SalariiDbContext db, ProtectieCnp protectie)
    {
        if (db.Contracte.Any())
        {
            throw new CerereInvalidaException("Spitalul are deja angajați: spitalul de exersare se face într-un spital nou, configurat din șablon.");
        }
        var n = new ServiciuNomenclatoare(db);
        var functii = new Dictionary<string, long>();
        foreach (var (denumire, conducere, studii) in new[]
        {
            ("Medic șef secție", true, true), ("Medic primar", false, true), ("Medic specialist", false, true),
            ("Asistent medical", false, false), ("Infirmier", false, false), ("Îngrijitor", false, false), ("Brancardier", false, false),
            ("Economist", false, true), ("Șef serviciu", true, true), ("Referent", false, false), ("Muncitor calificat", false, false),
        })
        {
            functii[denumire] = n.SalveazaFunctie(null, new FunctieDate(denumire, conducere, studii)).Id;
        }
        var locuri = Angajati.Select(a => a.Loc).Distinct().Select((d, i) => (d, n.SalveazaLocMunca(null, new LocMuncaDate(d, $"{i + 1:00}")).Id))
            .ToDictionary(x => x.d, x => x.Id);
        var sporuri = new Dictionary<string, long>
        {
            ["cond"] = n.SalveazaSpor(null, new SporDate("Spor pentru condiții periculoase sau vătămătoare", "Spor condiții", FelSpor.Obisnuit, ModCalculSpor.ProcentDinSalariu, 15)).Id,
            ["ati"] = n.SalveazaSpor(null, new SporDate("Spor pentru condiții deosebit de periculoase (ATI)", "Spor ATI", FelSpor.Obisnuit, ModCalculSpor.ProcentDinSalariu, 50)).Id,
            ["conducere"] = n.SalveazaSpor(null, new SporDate("Indemnizație de conducere", "Ind. conducere", FelSpor.Obisnuit, ModCalculSpor.SumaFixa)).Id,
        };
        long sindicat = n.SalveazaSindicat(null, new SindicatDate("Sindicatul spitalului", "SalBazaZl * 1 / 100")).Id;
        long car = n.SalveazaTipRetinere(null, new TipRetinereDate("Rată CAR", ModCalculRetinere.SumaFixa)).Id;
        n.SalveazaTipRetinere(null, new TipRetinereDate("Poprire", ModCalculRetinere.SumaFixa));

        long regim8 = n.RegimuriLucru().First(r => r.Denumire.EndsWith("8 ore", StringComparison.Ordinal)).Id;
        long co = n.TipuriConcediu().First(t => t.Denumire == "Concediu de odihnă").Id;
        long cm01 = n.TipuriConcediuMedical().First(t => t.Denumire.StartsWith("01 ", StringComparison.Ordinal)).Id;
        var garzi = n.TipuriGarda().ToDictionary(t => t.Denumire, t => t.Id);
        var banci = n.Banci().ToDictionary(b => b.CodIban, b => b.Id);

        var luna = new ServiciuLuna(db, protectie);
        luna.PornestePrimaLuna(Luna);
        // Setările se aplică din luna de lucru, deci după pornirea ei.
        var setari = new ServiciuSetari(db);
        foreach (var (cod, valoare) in new (string, string)[]
        {
            (SetariSpital.CodCaen, "8610"), (SetariSpital.CasaSanatateSpital, "IS"),
            (SetariSpital.AdresaSediu, "Str. Exersării nr. 1, Iași"), (SetariSpital.AdresaFiscala, "Str. Exersării nr. 1, Iași"),
            (SetariSpital.DeclarantNume, "POPA"), (SetariSpital.DeclarantPrenume, "Daniela"), (SetariSpital.DeclarantFunctie, "Șef serviciu financiar-contabil"),
            (SetariSpital.SemnaturiStat[0].Functie, "Manager"), (SetariSpital.SemnaturiStat[0].Nume, "Dr. CRISTEA Ovidiu"),
            (SetariSpital.SemnaturiStat[1].Functie, "Director financiar-contabil"), (SetariSpital.SemnaturiStat[1].Nume, "Ec. POPA Daniela"),
            (SetariSpital.SemnaturiStat[2].Functie, "Întocmit"), (SetariSpital.SemnaturiStat[2].Nume, "Ec. MARIN Cristina"),
        })
        {
            setari.SalveazaSetare(cod, new SetareDate(valoare));
        }


        var personal = new ServiciuPersonal(db, protectie);
        var marci = new Dictionary<string, long>();
        foreach (var a in Angajati)
        {
            var fisa = personal.Angajeaza(new DateAngajare
            {
                Persoana = new DatePersonale
                {
                    Cnp = a.Cnp, Nume = a.Nume, Prenume = a.Prenume, Localitate = "Iași", Judet = "Iași",
                    PersoaneIntretinere = a.Copil is { } copil ? [new PersoanaIntretinereDate(a.Nume, "Copil", copil, RudaIntretinere.Copil, LaScoala: true)] : [],
                },
                DataAngajare = a.DataAngajare,
                Contract = new DateContract
                {
                    ContBancar = a.Iban, BancaId = a.Iban is { } iban ? banci[iban[4..8]] : null, SindicatId = a.Sindicat ? sindicat : null,
                },
                Incadrare = new DateIncadrare
                {
                    FunctieId = functii[a.Functie], LocMuncaId = locuri[a.Loc], RegimLucruId = regim8,
                    SalariuTarifar = a.Salariu, SalariuMartie2018 = a.SalariuMartie2018,
                },
                Vechime = new VechimeDate(a.AniVechime, 0, 0, a.DataAngajare),
                Sporuri = [.. (a.Sporuri ?? []).Select(s => new SporAcordatDate(sporuri[s], s == "conducere" ? 1500 : 0))],
            });
            marci[a.Nume] = fisa.Marca;
        }

        // Ce a introdus deja „colegul” în noiembrie.
        luna.SalveazaConcediu(marci["DUMITRU"], null, new ConcediuDate(co, new(2026, 11, 2), new(2026, 11, 6)));
        luna.SalveazaConcediu(marci["MOCANU"], null, new ConcediuDate(co, new(2026, 11, 23), new(2026, 11, 27)));
        luna.SalveazaConcediuMedical(marci["SANDU"], null, new ConcediuMedicalDate
        {
            TipConcediuMedicalId = cm01, Seria = "CCMAI", Numar = "4100235", DeLa = new(2026, 11, 3), PanaLa = new(2026, 11, 6),
            CodDiagnostic = "J06", BazaCalcul = 25800, ZileBazaCalcul = 124, LocPrescriere = LocPrescriere.MedicFamilie,
        });
        luna.SalveazaGarda(marci["GHEORGHE"], null, new GardaDate(garzi["Gardă în zi lucrătoare"], new(2026, 11, 5), 16));
        luna.SalveazaGarda(marci["GHEORGHE"], null, new GardaDate(garzi["Gardă în zi nelucrătoare"], new(2026, 11, 14), 24));
        luna.SalveazaGarda(marci["RADU"], null, new GardaDate(garzi["Gardă în zi lucrătoare"], new(2026, 11, 10), 16));
        luna.SalveazaGarda(marci["RADU"], null, new GardaDate(garzi["Gardă în zi nelucrătoare"], new(2026, 11, 21), 24));
        luna.SalveazaGarda(marci["MUNTEANU"], null, new GardaDate(garzi["Gardă în zi lucrătoare"], new(2026, 11, 18), 16));
        luna.SalveazaRetinere(marci["VLAD"], null, new RetinereDate(car, 250));
        luna.SalveazaRetinere(marci["TUDOR"], null, new RetinereDate(car, 400));
        return Angajati.Length;
    }

    /// <summary>Un CNP inventat, cu cifra de control corectă.</summary>
    public static string Cnp(int sexSecol, int an, int luna, int zi, int judet, int numar)
    {
        string baza = $"{sexSecol}{an % 100:00}{luna:00}{zi:00}{judet:00}{numar:000}";
        int suma = baza.Select((c, i) => (c - '0') * ("279146358279"[i] - '0')).Sum() % 11;
        return baza + (suma == 10 ? 1 : suma);
    }

    /// <summary>Un IBAN românesc inventat (banca, 4 caractere și 10 cifre), cu cifrele de control corecte.</summary>
    public static string Iban(string banca, string sucursala, string cont)
    {
        string bban = $"{banca}0{sucursala}0{cont}";
        string numeric = string.Concat((bban + "RO00").Select(c => char.IsLetter(c) ? (c - 'A' + 10).ToString(System.Globalization.CultureInfo.InvariantCulture) : c.ToString()));
        int rest = 0;
        foreach (char c in numeric)
        {
            rest = (rest * 10 + (c - '0')) % 97;
        }
        return $"RO{98 - rest:00}{bban}";
    }
}
