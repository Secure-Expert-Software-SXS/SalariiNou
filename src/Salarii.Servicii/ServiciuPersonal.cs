using Microsoft.EntityFrameworkCore;
using Salarii.Date;
using Salarii.Domeniu;

namespace Salarii.Servicii;

/// <summary>
/// Persoanele și contractele unui spital: angajarea, fișa angajatului, modificarea datelor personale și ale
/// contractului, schimbarea încadrării sau a salariului de la o dată, sporurile acordate și încetarea contractului.
/// Ce se schimbă în timp (încadrarea, salariul, sporurile) se scrie pe perioade, ca în programul vechi; perioadele
/// din lunile închise nu se mai modifică.
/// </summary>
public sealed class ServiciuPersonal(SalariiDbContext db, ProtectieCnp protectie)
{
    // ------------------------------------------------------------------ citire

    /// <summary>Caută persoana după CNP (înainte de angajare: e deja în spital?). Null dacă nu există.</summary>
    public PersoanaGasita? CautaCnp(string cnp)
    {
        if (Cnp.Verifica(cnp) is { } eroare)
        {
            throw new EroareValidare([new ProblemaValidare("cnp", eroare)]);
        }
        var p = PersoanaCuCnp(Cnp.Normalizeaza(cnp), tracking: false);
        return p is null ? null : new PersoanaGasita(p.Id, p.Nume, p.Prenume, p.Contracte.OrderBy(c => c.Marca).Select(AltContract).ToList());
    }

    /// <summary>Angajații (contractele), după marcă; doar cei activi în luna de lucru, dacă se cere.</summary>
    public List<AngajatInLista> Lista(bool doarActivi)
    {
        var luna = LunaDeLucru();
        var functii = db.Functii.AsNoTracking().ToDictionary(f => f.Id, f => f.Denumire.Trim());
        var locuri = db.LocuriMunca.AsNoTracking().ToDictionary(l => l.Id, l => l.Denumire.Trim());
        var persoane = db.Persoane.AsNoTracking().Select(p => new { p.Id, p.Nume, p.Prenume }).ToDictionary(p => p.Id);
        return db.Contracte.AsNoTracking().Include(c => c.Incadrari).OrderBy(c => c.Marca).AsEnumerable()
            .Where(c => !doarActivi || ActivInLuna(c, luna))
            .Select(c =>
            {
                var inc = IncadrareLa(c, Sfarsit(luna));
                var p = persoane[c.PersoanaId];
                return new AngajatInLista(c.Marca, p.Nume.Trim(), p.Prenume.Trim(),
                    inc?.FunctieId is { } f && functii.TryGetValue(f, out var df) ? df : inc?.DenumireFunctie.Trim() ?? "",
                    inc?.LocMuncaId is { } l && locuri.TryGetValue(l, out var dl) ? dl : "",
                    Vocabular.FelContract(c.TipContract), c.DataAngajare, c.DataIncetare);
            })
            .ToList();
    }

    public FisaAngajat Fisa(long marca)
    {
        var c = db.Contracte.AsNoTracking()
            .Include(x => x.Incadrari).Include(x => x.SalariiTarifare).Include(x => x.Sporuri)
            .SingleOrDefault(x => x.Marca == marca) ?? throw NuExista(marca);
        var p = db.Persoane.AsNoTracking().Include(x => x.PersoaneIntretinere).Include(x => x.Contracte).Single(x => x.Id == c.PersoanaId);
        var functii = db.Functii.AsNoTracking().ToDictionary(f => f.Id, f => f.Denumire.Trim());
        var sporuri = db.Sporuri.AsNoTracking().ToDictionary(s => s.Id, s => s.Denumire.Trim());
        return new FisaAngajat(
            c.Marca,
            PersoanaDto(p),
            new ContractDto(c.NrContract, Vocabular.FelContract(c.TipContract), c.TipLocMunca.Trim() != Vocabular.LocMuncaSecundar,
                c.Temporar, c.DataAngajare, c.DataIncetare, c.SursaFinantare.Trim(), c.CasaAsigurari.Trim(), c.BancaId,
                c.DenumireBanca.Trim(), c.NrCard.Trim(), c.MembruSindicat ? c.SindicatId : null, c.FaraImpozit, c.FaraBonuri),
            new VechimeDate(c.VechimeAni, c.VechimeLuni, c.VechimeZile, c.VechimeLaData),
            c.Incadrari.OrderBy(i => i.ValabilDeLa).Select(i => new IncadrareDto(i.Id, i.ValabilDeLa, i.ValabilPanaLa, i.FunctieId,
                i.FunctieId is { } f && functii.TryGetValue(f, out var df) ? df : i.DenumireFunctie.Trim(), i.LocMuncaId, i.RegimLucruId,
                i.OreRegimLucru, i.TipAngajatOug63 == Vocabular.Oug63ConformFunctie ? null : Vocabular.CategorieOug63(i.TipAngajatOug63),
                i.Specialitate.Trim(), i.Grad.Trim(), i.GradatieId, i.GradId)).ToList(),
            c.SalariiTarifare.OrderBy(s => s.ValabilDeLa ?? DateOnly.MinValue).ThenBy(s => s.Ordine)
                .Select(s => new SalariuDto(s.Id, s.ValabilDeLa, s.ValabilPanaLa, s.Valoare)).ToList(),
            c.Sporuri.OrderBy(s => s.Ordine).Select(s => new SporAcordatDto(s.Id, s.SporId, sporuri.GetValueOrDefault(s.SporId, ""), s.Valoare,
                s.ValabilDeLa, s.ValabilPanaLa)).ToList(),
            p.Contracte.Where(x => x.Marca != marca).OrderBy(x => x.Marca).Select(AltContract).ToList());
    }

    // ------------------------------------------------------------------ angajare

    public FisaAngajat Angajeaza(DateAngajare d)
    {
        var v = new Validare();
        string cnp = Cnp.Normalizeaza(d.Persoana.Cnp);
        Persoana? persoana = null;
        if (Cnp.Verifica(d.Persoana.Cnp) is { } eroareCnp)
        {
            v.Adauga("persoana.cnp", eroareCnp);
        }
        else
        {
            persoana = PersoanaCuCnp(cnp, tracking: true);
            if (persoana is not null && !d.PersoanaExistenta)
            {
                v.Adauga("persoana.cnp", $"Există deja o persoană cu acest CNP: {persoana.Nume.Trim()} {persoana.Prenume.Trim()} " +
                    $"(marca {string.Join(", ", persoana.Contracte.Select(c => c.Marca).Order())}). Pentru încă un contract al aceleiași " +
                    "persoane alegeți „angajare pe încă un contract”.");
            }
            else if (persoana is null && d.PersoanaExistenta)
            {
                v.Adauga("persoana.cnp", "Nu există nicio persoană cu acest CNP în spital; completați datele personale.");
            }
        }
        if (!d.PersoanaExistenta)
        {
            VerificaPersoana(v, d.Persoana, cnp, "persoana.");
        }
        if (d.Marca is { } m)
        {
            v.Verifica(m > 0, "marca", "Marca trebuie să fie un număr mai mare ca 0.");
            v.Verifica(m <= 0 || !db.Contracte.Any(c => c.Marca == m), "marca", $"Marca {m} e deja folosită.");
        }
        v.Verifica(d.DataAngajare != default, "dataAngajare", "Scrieți data angajării.");
        var (banca, sindicat) = VerificaContract(v, d.Contract, "contract.");
        var (functie, regim) = VerificaIncadrare(v, d.Incadrare, d.Contract.Fel, "incadrare.");
        VerificaVechime(v, d.Vechime, "vechime.");
        var inceput = d.DataAngajare == default ? default : Max(d.DataAngajare, PrimaZiModificabila());
        var sporuri = VerificaSporuriNoi(v, d.Sporuri, inceput, null, [], "sporuri");
        v.AruncaDacaAreProbleme();

        if (persoana is null)
        {
            persoana = new Persoana { CnpCriptat = protectie.Cripteaza(cnp), CnpAmprenta = protectie.Amprenta(cnp) };
            CompleteazaPersoana(persoana, d.Persoana, cnp);
            db.Persoane.Add(persoana);
        }
        var c = new Contract
        {
            Marca = d.Marca ?? (db.Contracte.Max(x => (long?)x.Marca) ?? 0) + 1,
            DataAngajare = d.DataAngajare,
            VechimeLaData = d.Vechime.LaData ?? d.DataAngajare,
            VechimeAni = d.Vechime.Ani,
            VechimeLuni = d.Vechime.Luni,
            VechimeZile = d.Vechime.Zile,
        };
        CompleteazaContract(c, d.Contract, banca, sindicat);
        c.Incadrari.Add(Incadrare(new IncadrareContract { ValabilDeLa = inceput }, d.Incadrare, functie!, regim!, c));
        c.SalariiTarifare.Add(new SalariuTarifarContract { Ordine = 1, ValabilDeLa = inceput, Valoare = d.Incadrare.SalariuTarifar });
        int ordine = 0;
        foreach (var (date, spor) in sporuri)
        {
            c.Sporuri.Add(SporAcordat(date, spor, ++ordine, inceput));
        }
        persoana.Contracte.Add(c);
        ActualizeazaLunileDeschise(c);
        db.SaveChanges();
        return Fisa(c.Marca);
    }

    // ------------------------------------------------------------------ modificări

    public PersoanaDto ModificaPersoana(long persoanaId, DatePersonale d)
    {
        var p = db.Persoane.Include(x => x.PersoaneIntretinere).SingleOrDefault(x => x.Id == persoanaId)
            ?? throw new CerereInvalidaException("Persoana nu există (poate a fost modificată de altcineva). Reîncărcați fișa.");
        var v = new Validare();
        string cnp = Cnp.Normalizeaza(d.Cnp);
        if (Cnp.Verifica(d.Cnp) is { } eroare)
        {
            v.Adauga("cnp", eroare);
        }
        else if (PersoanaCuCnp(cnp, tracking: false) is { } alta && alta.Id != p.Id)
        {
            v.Adauga("cnp", $"CNP-ul aparține altei persoane din spital: {alta.Nume.Trim()} {alta.Prenume.Trim()}.");
        }
        VerificaPersoana(v, d, cnp, "");
        v.AruncaDacaAreProbleme();

        if (protectie.Decripteaza(p.CnpCriptat) != cnp)
        {
            p.CnpCriptat = protectie.Cripteaza(cnp);
            p.CnpAmprenta = protectie.Amprenta(cnp);
        }
        CompleteazaPersoana(p, d, cnp);
        db.SaveChanges();
        return PersoanaDto(db.Persoane.AsNoTracking().Include(x => x.PersoaneIntretinere).Single(x => x.Id == p.Id));
    }

    public FisaAngajat ModificaContract(long marca, DateContract d)
    {
        var c = Contract(marca);
        var v = new Validare();
        var (banca, sindicat) = VerificaContract(v, d, "");
        v.AruncaDacaAreProbleme();
        CompleteazaContract(c, d, banca, sindicat);
        db.SaveChanges();
        return Fisa(marca);
    }

    /// <summary>Corectează vechimea; gradația încadrării din luna de lucru se potrivește cu vechimea nouă.</summary>
    public FisaAngajat CorecteazaVechimea(long marca, VechimeDate d)
    {
        var c = Contract(marca);
        var v = new Validare();
        VerificaVechime(v, d, "");
        v.AruncaDacaAreProbleme();
        c.VechimeLaData = d.LaData ?? c.DataAngajare;
        c.VechimeAni = d.Ani;
        c.VechimeLuni = d.Luni;
        c.VechimeZile = d.Zile;
        var luna = LunaDeLucru();
        if (IncadrareLa(c, luna) is { } inc && inc.ValabilDeLa >= PrimaZiModificabila())
        {
            PuneGradatia(inc, c, luna);
        }
        ActualizeazaLunileDeschise(c, vechimeNoua: true);
        db.SaveChanges();
        return Fisa(marca);
    }

    /// <summary>
    /// Încadrarea și salariul se schimbă de la o dată: perioada veche se încheie în ziua dinainte. O schimbare de la
    /// aceeași dată ca una existentă o corectează pe aceea. Calculul unei luni folosește încadrarea de la începutul
    /// lunii (ca programul vechi), iar salariul pe zile, cu schimbarea în timpul lunii.
    /// </summary>
    public FisaAngajat SchimbaIncadrarea(long marca, DateOnly deLa, DateIncadrare d)
    {
        var c = Contract(marca);
        var v = new Validare();
        VerificaDataModificare(v, c, deLa, "deLa");
        v.Verifica(c.Incadrari.All(i => i.ValabilDeLa <= deLa), "deLa",
            $"Există deja o încadrare de la o dată ulterioară ({c.Incadrari.Select(i => i.ValabilDeLa).DefaultIfEmpty().Max():dd.MM.yyyy}); modificați-o pe aceea.");
        v.Verifica(c.SalariiTarifare.All(s => (s.ValabilDeLa ?? DateOnly.MinValue) <= deLa), "deLa",
            "Există deja un salariu de la o dată ulterioară; modificați-l pe acela.");
        var (functie, regim) = VerificaIncadrare(v, d, Vocabular.FelContract(c.TipContract), "");
        v.AruncaDacaAreProbleme();

        var inc = c.Incadrari.SingleOrDefault(i => i.ValabilDeLa == deLa);
        if (inc is null)
        {
            foreach (var vechi in c.Incadrari.Where(i => i.ValabilPanaLa is null || i.ValabilPanaLa >= deLa))
            {
                vechi.ValabilPanaLa = deLa.AddDays(-1);
            }
            inc = new IncadrareContract { ValabilDeLa = deLa };
            c.Incadrari.Add(inc);
        }
        Incadrare(inc, d, functie!, regim!, c);

        var salariu = c.SalariiTarifare.FirstOrDefault(s => s.ValabilDeLa == deLa);
        if (salariu is null)
        {
            foreach (var vechi in c.SalariiTarifare.Where(s => s.ValabilPanaLa is null || s.ValabilPanaLa >= deLa))
            {
                vechi.ValabilPanaLa = deLa.AddDays(-1);
            }
            salariu = new SalariuTarifarContract { ValabilDeLa = deLa, Ordine = c.SalariiTarifare.Select(s => s.Ordine).DefaultIfEmpty(0).Max() + 1 };
            c.SalariiTarifare.Add(salariu);
        }
        salariu.Valoare = d.SalariuTarifar;
        ActualizeazaLunileDeschise(c);
        db.SaveChanges();
        return Fisa(marca);
    }

    public FisaAngajat AcordaSpor(long marca, SporAcordatDate d)
    {
        var c = Contract(marca);
        var v = new Validare();
        var inceput = Max(c.DataAngajare ?? DateOnly.MinValue, PrimaZiModificabila());
        var sporuri = VerificaSporuriNoi(v, [d], inceput, c.DataIncetare, c.Sporuri, "");
        v.AruncaDacaAreProbleme();
        var (date, spor) = sporuri.Single();
        c.Sporuri.Add(SporAcordat(date, spor, c.Sporuri.Select(s => s.Ordine).DefaultIfEmpty(0).Max() + 1, inceput));
        db.SaveChanges();
        return Fisa(marca);
    }

    /// <summary>Modifică un spor acordat (suma, perioada) sau îl încheie (data de sfârșit).</summary>
    public FisaAngajat ModificaSporAcordat(long marca, long id, SporAcordatDate d)
    {
        var c = Contract(marca);
        var acordat = c.Sporuri.SingleOrDefault(s => s.Id == id)
            ?? throw new CerereInvalidaException("Sporul acordat nu există (poate a fost modificat de altcineva). Reîncărcați fișa.");
        var v = new Validare();
        var primaZi = PrimaZiModificabila();
        bool platitInLuniInchise = (acordat.ValabilDeLa ?? DateOnly.MinValue) < primaZi;
        v.Verifica(d.SporId == acordat.SporId, "sporId", "Sporul nu se poate schimba cu altul; încheiați-l și acordați sporul nou.");
        var deLa = d.DeLa ?? acordat.ValabilDeLa;
        if (platitInLuniInchise)
        {
            v.Verifica(deLa == acordat.ValabilDeLa, "deLa", $"Sporul a fost plătit în luni închise; data de început nu se mai poate schimba.");
            v.Verifica(d.Valoare == acordat.Valoare, "valoare", $"Sporul a fost plătit în luni închise. Pentru o sumă nouă, " +
                $"încheiați-l în ziua dinaintea schimbării și acordați-l din nou de la data schimbării (cel mai devreme {primaZi:dd.MM.yyyy}).");
        }
        else if (deLa is { } x)
        {
            VerificaDataModificare(v, c, x, "deLa");
        }
        v.Verifica(d.PanaLa is null || d.PanaLa >= ZiuaDinainte(primaZi), "panaLa",
            $"Sporul nu se poate încheia într-o lună închisă; cel mai devreme pe {ZiuaDinainte(primaZi):dd.MM.yyyy}.");
        v.Verifica(d.PanaLa is null || deLa is null || d.PanaLa >= deLa, "panaLa", "Data de sfârșit e înaintea celei de început.");
        var spor = db.Sporuri.AsNoTracking().Single(s => s.Id == acordat.SporId);
        VerificaSuma(v, spor, d.Valoare, "valoare");
        VerificaSuprapunere(v, c.Sporuri.Where(s => s.Id != id), spor, deLa, d.PanaLa, "deLa");
        v.AruncaDacaAreProbleme();

        acordat.ValabilDeLa = deLa;
        acordat.ValabilPanaLa = d.PanaLa;
        acordat.Valoare = EsteSumaFixa(spor) ? d.Valoare : 0;
        db.SaveChanges();
        return Fisa(marca);
    }

    /// <summary>Încetarea contractului (ultima zi lucrată); fără dată, anulează o încetare greșită.</summary>
    public FisaAngajat Inceteaza(long marca, DateOnly? data)
    {
        var c = Contract(marca);
        var v = new Validare();
        var primaZi = PrimaZiModificabila();
        if (data is { } x)
        {
            v.Verifica(c.DataAngajare is null || x >= c.DataAngajare, "dataIncetare",
                $"Data încetării e înaintea datei angajării ({c.DataAngajare:dd.MM.yyyy}).");
            v.Verifica(x >= ZiuaDinainte(primaZi), "dataIncetare",
                $"Luna {x:MM.yyyy} e închisă; contractul poate înceta cel mai devreme pe {ZiuaDinainte(primaZi):dd.MM.yyyy}.");
        }
        else
        {
            v.Verifica(c.DataIncetare is null || c.DataIncetare >= ZiuaDinainte(primaZi), "dataIncetare",
                "Încetarea a fost deja folosită într-o lună închisă și nu se mai poate anula. Faceți o angajare nouă.");
        }
        v.AruncaDacaAreProbleme();
        c.DataIncetare = data;
        ActualizeazaLunileDeschise(c);
        db.SaveChanges();
        return Fisa(marca);
    }

    // ------------------------------------------------------------------ verificări

    private void VerificaPersoana(Validare v, DatePersonale d, string cnp, string p)
    {
        v.Verifica(!string.IsNullOrWhiteSpace(d.Nume), p + "nume", "Scrieți numele.");
        v.Verifica(!string.IsNullOrWhiteSpace(d.Prenume), p + "prenume", "Scrieți prenumele.");
        if (d.GradHandicapId is { } g)
        {
            v.Verifica(db.GradeHandicap.Any(x => x.Id == g), p + "gradHandicapId", "Alegeți gradul de handicap din listă.");
        }
        for (int i = 0; i < d.PersoaneIntretinere.Count; i++)
        {
            var pi = d.PersoaneIntretinere[i];
            string camp = $"{p}persoaneIntretinere[{i}].";
            string nume = $"{pi.Nume} {pi.Prenume}".Trim();
            v.Verifica(!string.IsNullOrWhiteSpace(pi.Nume), camp + "nume", "Scrieți numele persoanei din întreținere.");
            v.Verifica(!string.IsNullOrWhiteSpace(pi.Prenume), camp + "prenume", "Scrieți prenumele persoanei din întreținere.");
            if (Cnp.Verifica(pi.Cnp) is { } e)
            {
                v.Adauga(camp + "cnp", $"{(nume.Length > 0 ? nume : "Persoana din întreținere")}: {e}");
            }
            else
            {
                v.Verifica(Cnp.Normalizeaza(pi.Cnp) != cnp, camp + "cnp", "Persoana din întreținere are același CNP cu angajatul.");
            }
        }
        var dubluri = d.PersoaneIntretinere.Select(x => Cnp.Normalizeaza(x.Cnp)).Where(x => x.Length == 13)
            .GroupBy(x => x).Where(g => g.Count() > 1).Any();
        v.Verifica(!dubluri, p + "persoaneIntretinere", "Aceeași persoană din întreținere e scrisă de două ori.");
    }

    private (Banca?, Sindicat?) VerificaContract(Validare v, DateContract d, string p)
    {
        Banca? banca = null;
        Sindicat? sindicat = null;
        if (d.BancaId is { } b)
        {
            banca = db.Banci.AsNoTracking().SingleOrDefault(x => x.Id == b);
            v.Verifica(banca is not null, p + "bancaId", "Alegeți banca din listă.");
        }
        string cont = ContBancar.Normalizeaza(d.ContBancar);
        if (ContBancar.Verifica(cont) is { } eroare)
        {
            v.Adauga(p + "contBancar", eroare);
        }
        v.Verifica(cont.Length == 0 || d.BancaId is not null, p + "bancaId", "Alegeți banca la care e contul.");
        if (d.SindicatId is { } s)
        {
            sindicat = db.Sindicate.AsNoTracking().SingleOrDefault(x => x.Id == s);
            v.Verifica(sindicat is not null, p + "sindicatId", "Alegeți sindicatul din listă.");
        }
        v.Verifica(d.NrContract is null or >= 0, p + "nrContract", "Numărul contractului nu poate fi negativ.");
        return (banca, sindicat);
    }

    private (Functie?, RegimLucru?) VerificaIncadrare(Validare v, DateIncadrare d, FelContract fel, string p)
    {
        var functie = db.Functii.AsNoTracking().SingleOrDefault(f => f.Id == d.FunctieId);
        v.Verifica(functie is not null, p + "functieId", "Alegeți funcția din listă.");
        v.Verifica(db.LocuriMunca.Any(l => l.Id == d.LocMuncaId), p + "locMuncaId", "Alegeți locul de muncă din listă.");
        var regim = db.RegimuriLucru.AsNoTracking().SingleOrDefault(r => r.Id == d.RegimLucruId);
        v.Verifica(regim is not null, p + "regimLucruId", "Alegeți regimul de lucru din listă.");
        v.Verifica(regim is null || regim.OrePeZi > 0 || fel == FelContract.Garzi, p + "regimLucruId",
            "Regimul de lucru ales nu are ore pe zi; alegeți alt regim.");
        if (fel == FelContract.Garzi)
        {
            v.Verifica(d.SalariuTarifar >= 0, p + "salariuTarifar", "Salariul tarifar nu poate fi negativ.");
        }
        else
        {
            v.Verifica(d.SalariuTarifar > 0, p + "salariuTarifar", "Scrieți salariul tarifar (de încadrare).");
        }
        v.Verifica(d.SalariuTarifar < 1_000_000 && decimal.Round(d.SalariuTarifar, 2) == d.SalariuTarifar, p + "salariuTarifar",
            "Salariul tarifar nu pare corect (cel mult 2 zecimale).");
        return (functie, regim);
    }

    private static void VerificaVechime(Validare v, VechimeDate d, string p)
    {
        v.Verifica(d.Ani is >= 0 and <= 60, p + "ani", "Anii de vechime trebuie să fie între 0 și 60.");
        v.Verifica(d.Luni is >= 0 and <= 11, p + "luni", "Lunile de vechime trebuie să fie între 0 și 11.");
        v.Verifica(d.Zile is >= 0 and <= 30, p + "zile", "Zilele de vechime trebuie să fie între 0 și 30.");
    }

    /// <summary>Sporurile noi: existente în nomenclator, cu suma potrivită, fără suprapuneri.</summary>
    private List<(SporAcordatDate Date, Spor Spor)> VerificaSporuriNoi(Validare v, IReadOnlyList<SporAcordatDate> noi, DateOnly inceput,
        DateOnly? incetare, IEnumerable<SporAcordat> existente, string p)
    {
        var rezultat = new List<(SporAcordatDate, Spor)>();
        var nomenclator = db.Sporuri.AsNoTracking().ToDictionary(s => s.Id);
        var covid = TipuriCovid();
        var acordate = existente.ToList();
        for (int i = 0; i < noi.Count; i++)
        {
            var d = noi[i];
            string camp = noi.Count == 1 && p.Length == 0 ? "" : $"{p}[{i}].";
            if (!nomenclator.TryGetValue(d.SporId, out var spor))
            {
                v.Adauga(camp + "sporId", "Alegeți sporul din listă.");
                continue;
            }
            string ce = $"Sporul „{spor.Denumire.Trim()}”";
            v.Verifica(Vocabular.Fel(spor.Tip, spor.Abreviere, covid) != FelSpor.DinProgramulVechi, camp + "sporId",
                $"{ce} e din programul vechi și nu se mai acordă.");
            VerificaSuma(v, spor, d.Valoare, camp + "valoare");
            var deLa = d.DeLa ?? inceput;
            v.Verifica(deLa >= inceput, camp + "deLa", $"{ce} poate începe cel mai devreme pe {inceput:dd.MM.yyyy}.");
            v.Verifica(d.PanaLa is null || d.PanaLa >= deLa, camp + "panaLa", $"{ce}: data de sfârșit e înaintea celei de început.");
            v.Verifica(incetare is null || deLa <= incetare, camp + "deLa", $"{ce} începe după încetarea contractului.");
            VerificaSuprapunere(v, acordate, spor, deLa, d.PanaLa, camp + "deLa");
            acordate.Add(new SporAcordat { SporId = spor.Id, ValabilDeLa = deLa, ValabilPanaLa = d.PanaLa });
            rezultat.Add((d, spor));
        }
        return rezultat;
    }

    private static void VerificaSuma(Validare v, Spor spor, decimal valoare, string camp)
    {
        if (EsteSumaFixa(spor))
        {
            v.Verifica(valoare > 0 && decimal.Round(valoare, 2) == valoare, camp, $"Scrieți suma sporului „{spor.Denumire.Trim()}”.");
        }
    }

    private static void VerificaSuprapunere(Validare v, IEnumerable<SporAcordat> acordate, Spor spor, DateOnly? deLa, DateOnly? panaLa, string camp)
    {
        var de = deLa ?? DateOnly.MinValue;
        var pana = panaLa ?? DateOnly.MaxValue;
        var suprapus = acordate.FirstOrDefault(a => a.SporId == spor.Id
            && (a.ValabilDeLa ?? DateOnly.MinValue) <= pana && (a.ValabilPanaLa ?? DateOnly.MaxValue) >= de);
        if (suprapus is not null)
        {
            v.Adauga(camp, $"Sporul „{spor.Denumire.Trim()}” e deja acordat în această perioadă" +
                (suprapus.ValabilDeLa is { } x ? $" (de la {x:dd.MM.yyyy})." : "."));
        }
    }

    /// <summary>O schimbare cu perioadă: după angajare, înainte de încetare și nu într-o lună închisă.</summary>
    private void VerificaDataModificare(Validare v, Contract c, DateOnly data, string camp)
    {
        var primaZi = PrimaZiModificabila();
        v.Verifica(data != default, camp, "Scrieți data de la care se aplică schimbarea.");
        v.Verifica(data >= primaZi, camp, $"Luna {data:MM.yyyy} e închisă; schimbarea poate începe cel mai devreme pe {primaZi:dd.MM.yyyy}.");
        v.Verifica(c.DataAngajare is null || data >= c.DataAngajare, camp, $"Data e înaintea angajării ({c.DataAngajare:dd.MM.yyyy}).");
        v.Verifica(c.DataIncetare is null || data <= c.DataIncetare, camp, $"Data e după încetarea contractului ({c.DataIncetare:dd.MM.yyyy}).");
    }

    // ------------------------------------------------------------------ scriere

    private void CompleteazaPersoana(Persoana p, DatePersonale d, string cnp)
    {
        static string T(string? s) => string.Join(' ', (s ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries));
        p.Nume = T(d.Nume);
        p.Prenume = T(d.Prenume);
        p.Sex = Cnp.Sex(cnp);
        p.NumeAnterior = T(d.NumeAnterior);
        p.Initiala = T(d.Initiala);
        p.SerieActIdentitate = T(d.SerieActIdentitate);
        p.ActEliberatDe = T(d.ActEliberatDe);
        p.DataActIdentitate = d.DataActIdentitate;
        p.Strada = T(d.Strada);
        p.Numar = T(d.Numar);
        p.Bloc = T(d.Bloc);
        p.Scara = T(d.Scara);
        p.Etaj = T(d.Etaj);
        p.Apartament = T(d.Apartament);
        p.Localitate = T(d.Localitate);
        p.Judet = T(d.Judet);
        p.Telefon = T(d.Telefon);
        p.Pensionar = d.Pensionar;
        p.GradHandicapId = d.GradHandicapId;

        // Persoanele din întreținere: se păstrează rândurile celor care rămân (după CNP), restul se înlocuiesc.
        var existente = p.PersoaneIntretinere.GroupBy(x => protectie.Decripteaza(x.CnpCriptat)).ToDictionary(g => g.Key, g => g.First());
        var noi = new List<PersoanaIntretinere>();
        foreach (var x in d.PersoaneIntretinere)
        {
            string c = Cnp.Normalizeaza(x.Cnp);
            var rand = existente.GetValueOrDefault(c) ?? new PersoanaIntretinere { CnpCriptat = protectie.Cripteaza(c) };
            rand.Nume = T(x.Nume);
            rand.Prenume = T(x.Prenume);
            rand.Tip = Vocabular.TextRuda(x.Ruda);
            rand.InIntretinere = x.InIntretinere;
            rand.LaScoala = x.LaScoala;
            noi.Add(rand);
        }
        foreach (var vechi in p.PersoaneIntretinere.Except(noi).ToList())
        {
            p.PersoaneIntretinere.Remove(vechi);
            db.PersoaneIntretinere.Remove(vechi);
        }
        foreach (var nou in noi.Except(p.PersoaneIntretinere).ToList())
        {
            p.PersoaneIntretinere.Add(nou);
        }
    }

    private static void CompleteazaContract(Contract c, DateContract d, Banca? banca, Sindicat? sindicat)
    {
        // Textul vechi al felului de contract se păstrează dacă felul nu se schimbă.
        if (Vocabular.FelContract(c.TipContract) != d.Fel || c.TipContract.Trim().Length == 0)
        {
            c.TipContract = Vocabular.TextFelContract(d.Fel);
        }
        c.NrContract = d.NrContract ?? c.NrContract;
        c.TipLocMunca = d.LocDeMuncaPrincipal ? Vocabular.LocMuncaPrincipal : Vocabular.LocMuncaSecundar;
        c.Temporar = d.Temporar;
        c.SursaFinantare = d.SursaFinantare?.Trim() ?? c.SursaFinantare;
        c.CasaAsigurari = d.CasaAsigurari?.Trim() ?? c.CasaAsigurari;
        c.BancaId = banca?.Id;
        c.DenumireBanca = banca?.Nume.Trim() ?? "";
        c.NrCard = ContBancar.Normalizeaza(d.ContBancar);
        c.MembruSindicat = sindicat is not null;
        c.SindicatId = sindicat?.Id;
        c.FaraImpozit = d.FaraImpozit;
        c.FaraBonuri = d.FaraBonuri;
    }

    private IncadrareContract Incadrare(IncadrareContract inc, DateIncadrare d, Functie functie, RegimLucru regim, Contract c)
    {
        inc.FunctieId = functie.Id;
        // Motorul caută funcția după denumire (salariul minim pentru studii superioare), deci denumirea exactă.
        inc.DenumireFunctie = functie.Denumire;
        inc.LocMuncaId = d.LocMuncaId;
        inc.RegimLucruId = regim.Id;
        inc.OreRegimLucru = regim.OrePeZi;
        inc.Salariu8Ore = regim.Salariu8Ore;
        inc.TipAngajatOug63 = d.CategorieOug63 is { } cat ? Vocabular.TextCategorieOug63(cat) : Vocabular.Oug63ConformFunctie;
        inc.Specialitate = d.Specialitate?.Trim() ?? "";
        inc.Grad = d.Grad?.Trim() ?? "";
        PuneGradatia(inc, c, Max(PrimaZiDinLuna(inc.ValabilDeLa), LunaDeLucru()));
        return inc;
    }

    /// <summary>Gradația (și gradul, la funcțiile de conducere) din grila de vechime, pentru vechimea din luna dată.</summary>
    private void PuneGradatia(IncadrareContract inc, Contract c, DateOnly luna)
    {
        var (ani, _) = VechimeLa(c, luna);
        var transa = db.GrilaVechime.AsNoTracking()
            .Where(t => t.ValabilDeLa <= luna && (t.ValabilPanaLa == null || t.ValabilPanaLa >= luna))
            .OrderBy(t => t.Ordine).AsEnumerable()
            .FirstOrDefault(t => ani >= t.AniDeLa && ani < t.AniPanaLa);
        inc.GradatieId = transa?.GradatieId ?? 0;
        inc.GradId = transa?.GradId ?? 0;
    }

    private static SporAcordat SporAcordat(SporAcordatDate d, Spor spor, int ordine, DateOnly inceput) => new()
    {
        SporId = spor.Id,
        Ordine = ordine,
        ValabilDeLa = d.DeLa ?? inceput,
        ValabilPanaLa = d.PanaLa,
        Valoare = EsteSumaFixa(spor) ? d.Valoare : 0,
    };

    /// <summary>
    /// Lunile deschise (pornite, neînchise) au un rând cu starea contractului (activ, vechimea, salariul de
    /// încadrare). După o angajare sau o schimbare, rândul se creează sau se actualizează.
    /// </summary>
    private void ActualizeazaLunileDeschise(Contract c, bool vechimeNoua = false)
    {
        var luni = db.Luni.AsNoTracking().Where(l => !l.Inchisa).Select(l => l.Luna).ToList();
        if (luni.Count == 0)
        {
            return;
        }
        if (c.Id != 0)
        {
            db.Entry(c).Collection(x => x.ValoriLuna).Query().Where(x => luni.Contains(x.Luna)).Load();
        }
        foreach (var luna in luni)
        {
            var rand = c.ValoriLuna.FirstOrDefault(x => x.Luna == luna);
            bool activ = ActivInLuna(c, luna);
            if (rand is null)
            {
                if (!activ)
                {
                    continue;
                }
                rand = new ValoriLunaContract { Luna = luna };
                c.ValoriLuna.Add(rand);
                vechimeNoua = true;
            }
            rand.Activ = activ;
            if (vechimeNoua)
            {
                (rand.VechimeAni, rand.VechimeLuni) = VechimeLa(c, luna);
            }
            rand.SalariuIncadrare = SalariuIncadrare(c, luna);
        }
    }

    /// <summary>
    /// Salariul tarifar adus la norma întreagă, ca la calcul (CalculSalariu.SalariuIncadrare și
    /// ConversieMotor.RegimLucru): îl folosește facilitatea pentru salariul minim.
    /// </summary>
    private decimal SalariuIncadrare(Contract c, DateOnly luna)
    {
        var sfarsit = Sfarsit(luna);
        var tarifar = c.SalariiTarifare.Where(s => (s.ValabilDeLa ?? DateOnly.MinValue) <= sfarsit)
            .OrderBy(s => s.ValabilDeLa ?? DateOnly.MinValue).ThenBy(s => s.Ordine).LastOrDefault()?.Valoare ?? 0;
        var inc = IncadrareLa(c, luna);
        if (inc is null || inc.OreRegimLucru == 0)
        {
            return 0;
        }
        var regim = inc.RegimLucruId is { } r ? db.RegimuriLucru.AsNoTracking().SingleOrDefault(x => x.Id == r) : null;
        decimal norma;
        bool intreg;
        if (regim is not null && regim.Norma >= 0 && regim.Norma <= 24)
        {
            (norma, intreg) = (regim.Norma, regim.SalariuIntregLaTimpPartial);
        }
        else
        {
            var o = db.ParametriLegali.AsNoTracking()
                .Where(p => p.Cod == CoduriParametri.OreNormaZi && p.ValabilDeLa <= luna && (p.ValabilPanaLa == null || p.ValabilPanaLa >= luna))
                .OrderByDescending(p => p.ValabilDeLa).Select(p => (decimal?)p.Valoare).FirstOrDefault();
            (norma, intreg) = (o is >= 1 and <= 12 ? o.Value : 8, true);
        }
        return intreg ? Math.Round(norma / inc.OreRegimLucru * tarifar, 0, MidpointRounding.AwayFromZero) : Math.Round(tarifar, 0, MidpointRounding.AwayFromZero);
    }

    // ------------------------------------------------------------------ ajutătoare

    /// <summary>
    /// Vechimea (ani, luni) la începutul unei luni: cea scrisă în fișă la data ei, plus timpul trecut de atunci.
    /// Calculul exact lună de lună (fără zilele de suspendare) se face la trecerea în luna următoare.
    /// </summary>
    public static (int Ani, int Luni) VechimeLa(Contract c, DateOnly luna)
    {
        int luni = c.VechimeAni * 12 + c.VechimeLuni;
        int zile = c.VechimeZile;
        if (c.VechimeLaData is { } de && luna > de)
        {
            luni += (luna.Year - de.Year) * 12 + luna.Month - de.Month;
            zile += luna.Day - de.Day;
            if (zile < 0)
            {
                luni--;
                zile += 30;
            }
        }
        luni += zile / 30;
        return (luni / 12, luni % 12);
    }

    /// <summary>Prima zi care se mai poate modifica: după ultima lună închisă.</summary>
    private DateOnly PrimaZiModificabila() =>
        db.Luni.AsNoTracking().Where(l => l.Inchisa).Max(l => (DateOnly?)l.Luna)?.AddMonths(1) ?? DateOnly.MinValue;

    /// <summary>Luna în care se lucrează: prima lună deschisă, altfel cea de după ultima închisă, altfel luna curentă.</summary>
    private DateOnly LunaDeLucru() =>
        db.Luni.AsNoTracking().Where(l => !l.Inchisa).Min(l => (DateOnly?)l.Luna)
        ?? db.Luni.AsNoTracking().Max(l => (DateOnly?)l.Luna)?.AddMonths(1)
        ?? PrimaZiDinLuna(DateOnly.FromDateTime(DateTime.Today));

    private static DateOnly PrimaZiDinLuna(DateOnly d) => new(d.Year, d.Month, 1);
    private static DateOnly ZiuaDinainte(DateOnly d) => d == DateOnly.MinValue ? d : d.AddDays(-1);
    private static DateOnly Sfarsit(DateOnly luna) => luna.AddMonths(1).AddDays(-1);
    private static DateOnly Max(DateOnly a, DateOnly b) => a > b ? a : b;

    private static bool ActivInLuna(Contract c, DateOnly luna) =>
        (c.DataAngajare ?? DateOnly.MinValue) <= Sfarsit(luna) && (c.DataIncetare ?? DateOnly.MaxValue) >= luna;

    private static IncadrareContract? IncadrareLa(Contract c, DateOnly data) =>
        c.Incadrari.Where(i => i.ValabilDeLa <= data).MaxBy(i => i.ValabilDeLa) ?? c.Incadrari.MinBy(i => i.ValabilDeLa);

    private static bool EsteSumaFixa(Spor s) => Vocabular.ModSpor(s.ModCalcul) == ModCalculSpor.SumaFixa;

    private HashSet<int> TipuriCovid()
    {
        var setari = new SetariLuna(db.Setari.AsNoTracking().ToList(), LunaDeLucru());
        return new[] { setari.Id(SetariSpital.TipSporCovidZile), setari.Id(SetariSpital.TipSporCovidGarzi) }
            .Where(t => t != 0).Select(t => (int)t).ToHashSet();
    }

    private Persoana? PersoanaCuCnp(string cnp, bool tracking)
    {
        var amprenta = protectie.Amprenta(cnp);
        var q = db.Persoane.Include(p => p.Contracte).Include(p => p.PersoaneIntretinere).Where(p => p.CnpAmprenta == amprenta);
        return (tracking ? q : q.AsNoTracking()).SingleOrDefault();
    }

    private Contract Contract(long marca) =>
        db.Contracte.Include(c => c.Incadrari).Include(c => c.SalariiTarifare).Include(c => c.Sporuri)
            .SingleOrDefault(c => c.Marca == marca) ?? throw NuExista(marca);

    private static CerereInvalidaException NuExista(long marca) => new($"Nu există niciun angajat cu marca {marca}.");

    private static AltContractDto AltContract(Contract c) => new(c.Marca, Vocabular.FelContract(c.TipContract), c.DataAngajare, c.DataIncetare);

    private PersoanaDto PersoanaDto(Persoana p)
    {
        string cnp = protectie.Decripteaza(p.CnpCriptat);
        return new PersoanaDto(p.Id, cnp, p.Nume.Trim(), p.Prenume.Trim(), p.Sex.Trim(), Cnp.DataNasterii(cnp),
            p.NumeAnterior.Trim(), p.Initiala.Trim(), p.SerieActIdentitate.Trim(), p.ActEliberatDe.Trim(), p.DataActIdentitate,
            p.Strada.Trim(), p.Numar.Trim(), p.Bloc.Trim(), p.Scara.Trim(), p.Etaj.Trim(), p.Apartament.Trim(), p.Localitate.Trim(),
            p.Judet.Trim(), p.Telefon.Trim(), p.Pensionar, p.GradHandicapId,
            p.PersoaneIntretinere.OrderBy(x => x.Id).Select(x => new PersoanaIntretinereDto(x.Id, x.Nume.Trim(), x.Prenume.Trim(),
                protectie.Decripteaza(x.CnpCriptat), Vocabular.Ruda(x.Tip), x.InIntretinere, x.LaScoala)).ToList());
    }
}

/// <summary>Contul pe care se virează salariul: IBAN (verificat cu cifrele de control) sau număr de card.</summary>
public static class ContBancar
{
    public static string Normalizeaza(string? text) => new((text ?? "").Where(c => !char.IsWhiteSpace(c) && c != '-').Select(char.ToUpperInvariant).ToArray());

    public static string? Verifica(string cont)
    {
        if (cont.Length == 0)
        {
            return null;
        }
        if (cont.All(char.IsAsciiDigit))
        {
            return cont.Length is >= 12 and <= 19 ? null : "Numărul cardului trebuie să aibă între 12 și 19 cifre.";
        }
        if (cont.Length < 15 || cont.Length > 34 || !char.IsAsciiLetter(cont[0]) || !char.IsAsciiLetter(cont[1]) || !cont.All(char.IsAsciiLetterOrDigit))
        {
            return "Contul trebuie să fie un IBAN (ex. RO49 AAAA 1B31 0075 9384 0000) sau un număr de card.";
        }
        if (cont.StartsWith("RO", StringComparison.Ordinal) && cont.Length != 24)
        {
            return "Un IBAN românesc are 24 de caractere.";
        }
        // Cifrele de control: primele 4 caractere la sfârșit, literele ca numere (A = 10), restul împărțirii la 97 = 1.
        int rest = 0;
        foreach (char ch in cont[4..] + cont[..4])
        {
            int val = char.IsAsciiDigit(ch) ? ch - '0' : ch - 'A' + 10;
            rest = val >= 10 ? (rest * 100 + val) % 97 : (rest * 10 + val) % 97;
        }
        return rest == 1 ? null : "IBAN-ul nu e corect (cifrele de control nu se potrivesc). Verificați-l.";
    }
}
