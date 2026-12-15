using Microsoft.EntityFrameworkCore;
using Salarii.Date;
using Salarii.Domeniu;

namespace Salarii.Servicii;

/// <summary>
/// Luna de lucru a unui spital: pornirea primei luni și datele lunare ale fiecărui angajat (pontajul cu orele
/// speciale, concediile, concediile medicale, gărzile, reținerile, primele). Se scrie doar în lunile deschise; ce ține de o lună închisă
/// rămâne neschimbat. O ștergere greșită se vede în jurnalul de audit.
/// </summary>
/// <param name="protectie">Cheia CNP a spitalului, pentru CNP-ul copilului din certificatele medicale.</param>
public sealed partial class ServiciuLuna(SalariiDbContext db, ProtectieCnp? protectie = null)
{
    private readonly LuniSpital _luni = new(db);

    // ------------------------------------------------------------------ luna

    public StareLuni Stare()
    {
        var luna = _luni.LunaDeLucru();
        bool pornita = db.Luni.AsNoTracking().Any(l => l.Luna == luna && !l.Inchisa);
        var ultimaInchisa = db.Luni.AsNoTracking().Where(l => l.Inchisa).Max(l => (DateOnly?)l.Luna);
        return new StareLuni(luna, pornita, ultimaInchisa, !db.Luni.Any());
    }

    /// <summary>
    /// Pornește prima lună a unui spital nou: fiecare contract activ primește rândul lunii (vechimea, salariul de
    /// încadrare). Lunile următoare se deschid la închiderea lunii.
    /// </summary>
    public StareLuni PornestePrimaLuna(DateOnly luna)
    {
        // Importul din Excel pornește luna în tranzacția lui (verificarea o anulează la sfârșit).
        using var tranzactie = db.Database.CurrentTransaction is null ? db.Database.BeginTransaction() : null;
        db.BlocheazaSpitalul();
        var v = new Validare();
        v.Verifica(luna.Day == 1 && luna.Year >= 2000, "luna", "Alegeți luna (prima zi a lunii).");
        v.Verifica(!db.Luni.Any(), "luna", "Spitalul are deja luni pornite; luna următoare se deschide la închiderea lunii curente.");
        var sfarsit = LuniSpital.Sfarsit(luna);
        v.Verifica(db.ParametriLegali.Any(p => p.Cod == CoduriParametri.SalariuMinim && p.ValabilDeLa <= luna && (p.ValabilPanaLa == null || p.ValabilPanaLa >= luna)), "luna",
            $"Nu există parametrii legali pentru {luna:MM.yyyy} (salariul minim, contribuțiile). Configurați întâi spitalul din șablon.");
        v.Verifica(db.Calendar.Count(z => z.Data >= luna && z.Data <= sfarsit) == sfarsit.Day, "luna",
            $"Calendarul nu are toate zilele lunii {luna:MM.yyyy}.");
        v.AruncaDacaAreProbleme();

        db.Luni.Add(new LunaCalcul { Luna = luna });
        db.SaveChanges();
        foreach (var c in db.Contracte.Include(x => x.Incadrari).Include(x => x.SalariiTarifare).ToList())
        {
            _luni.ActualizeazaContract(c, vechimeNoua: true);
        }
        db.SaveChanges();
        tranzactie?.Commit();
        return Stare();
    }

    // ------------------------------------------------------------------ citire

    /// <summary>Datele unui angajat într-o lună (implicit luna de lucru).</summary>
    public LunaAngajat LunaAngajat(long marca, DateOnly? luna = null) => Rezultat(Contract(marca), LuniSpital.PrimaZiDinLuna(luna ?? _luni.LunaDeLucru()));

    // ------------------------------------------------------------------ pontaj (ore speciale)

    /// <summary>Scrie orele speciale pentru o lună (sau o parte a ei); un rând existent pentru aceeași parte se înlocuiește.</summary>
    public LunaAngajat SalveazaOreSpeciale(long marca, OreSpecialeDate d)
    {
        var c = Contract(marca);
        var luna = LuniSpital.PrimaZiDinLuna(d.Luna);
        var v = new Validare();
        VerificaLunaDeschisa(v, luna, "luna");
        v.Verifica(LuniSpital.ActivInLuna(c, luna), "luna", $"Marca {marca} nu e angajată în {luna:MM.yyyy}.");
        foreach (var (camp, valoare, max) in new[]
        {
            ("oreNoapte", d.OreNoapte, 744m), ("ore150", d.Ore150, 744m), ("ore200", d.Ore200, 744m), ("ore300", d.Ore300, 744m),
            ("oreDuble", d.OreDuble, 744m), ("zileAbsente", d.ZileAbsente, 31m), ("orePenalizare", d.OrePenalizare, 744m),
            ("zileAbsenteNemotivate", d.ZileAbsenteNemotivate, 31m), ("zileNelucrate", d.ZileNelucrate, 31m), ("zileRepaos", d.ZileRepaos, 31m),
        })
        {
            v.Verifica(valoare >= 0 && valoare <= max && decimal.Round(valoare, 2) == valoare, camp, $"Valoarea trebuie să fie între 0 și {max:0}.");
        }
        var perioade = PerioadePontaj(c, luna);
        PerioadaDto? perioada = null;
        if (d.DeLa is null && d.PanaLa is null)
        {
            if (perioade.Count == 1)
            {
                perioada = perioade[0];
            }
            else
            {
                v.Adauga("deLa", $"Marca {marca}: în {luna:MM.yyyy} salariul se schimbă în timpul lunii; introduceți orele separat pentru " +
                    string.Join(" și ", perioade.Select(Interval)) + ".");
            }
        }
        else
        {
            var deLa = d.DeLa ?? luna;
            var panaLa = d.PanaLa ?? LuniSpital.Sfarsit(luna);
            var parte = perioade.FirstOrDefault(p => deLa >= p.DeLa && panaLa <= p.PanaLa);
            v.Verifica(deLa <= panaLa, "panaLa", "Data de sfârșit e înaintea celei de început.");
            if (parte is null)
            {
                v.Adauga("deLa", $"Perioada trebuie să fie în una din părțile lunii: {string.Join(", ", perioade.Select(Interval))}.");
            }
            else
            {
                perioada = new PerioadaDto(deLa, panaLa);
            }
        }
        if (perioada is not null)
        {
            int zileLucratoare = ZileIntre(perioada.DeLa, perioada.PanaLa, calendaristice: false);
            v.Verifica(d.ZileAbsente <= zileLucratoare, "zileAbsente",
                $"Marca {marca}: {Interval(perioada)} are {zileLucratoare} zile lucrătoare; absențele nu pot fi mai multe ({d.ZileAbsente:0.##} scrise).");
        }
        v.Verifica(d.ZileAbsenteNemotivate <= d.ZileAbsente, "zileAbsenteNemotivate",
            $"Marca {marca}: zilele de absență nemotivată ({d.ZileAbsenteNemotivate:0.##}) nu pot fi mai multe decât toate zilele absente ({d.ZileAbsente:0.##}).");
        v.AruncaDacaAreProbleme();

        var parteLunii = perioade.First(p => perioada!.DeLa >= p.DeLa && perioada.PanaLa <= p.PanaLa);
        var rand = c.OreSpeciale.FirstOrDefault(o => o.DeLa is { } x && x >= parteLunii.DeLa && x <= parteLunii.PanaLa);
        if (rand is null)
        {
            rand = new OreSpecialeContract { Ordine = c.OreSpeciale.Select(o => o.Ordine).DefaultIfEmpty(0).Max() + 1 };
            c.OreSpeciale.Add(rand);
        }
        rand.DeLa = perioada!.DeLa;
        rand.PanaLa = perioada.PanaLa;
        rand.OreNoapte = d.OreNoapte;
        rand.Ore150 = d.Ore150;
        rand.Ore200 = d.Ore200;
        rand.Ore300 = d.Ore300;
        rand.OreDuble = d.OreDuble;
        rand.ZileAbsente = d.ZileAbsente;
        rand.ZileAbsenteNemotivate = d.ZileAbsenteNemotivate;
        rand.ZileNelucrate = d.ZileNelucrate;
        rand.OrePenalizare = d.OrePenalizare;
        rand.ZileRepaos = d.ZileRepaos;
        db.SaveChanges();
        return Rezultat(c, luna);
    }

    public LunaAngajat StergeOreSpeciale(long marca, long id)
    {
        var c = Contract(marca);
        var rand = Gaseste(c.OreSpeciale, o => o.Id == id, "Orele");
        VerificaSiSterge(rand.DeLa, rand, db.OreSpeciale);
        return Rezultat(c, LuniSpital.PrimaZiDinLuna(rand.DeLa ?? _luni.LunaDeLucru()));
    }

    // ------------------------------------------------------------------ concedii

    public LunaAngajat SalveazaConcediu(long marca, long? id, ConcediuDate d)
    {
        var c = Contract(marca);
        var existent = id is { } x ? Gaseste(c.Concedii, k => k.Id == x, "Concediul") : null;
        var v = new Validare();
        if (existent is not null)
        {
            VerificaModificabil(v, existent.DeLa, "Concediul");
        }
        var tip = db.TipuriConcediu.AsNoTracking().SingleOrDefault(t => t.Id == d.TipConcediuId);
        v.Verifica(tip is not null, "tipConcediuId", "Alegeți tipul concediului din listă.");
        v.Verifica(d.DeLa != default && d.PanaLa != default, "deLa", "Scrieți perioada concediului.");
        v.Verifica(d.DeLa <= d.PanaLa, "panaLa", "Data de sfârșit e înaintea celei de început.");
        v.Verifica(d.PanaLa.DayNumber - d.DeLa.DayNumber < 366, "panaLa", "Un concediu nu poate fi mai lung de un an; împărțiți-l.");
        VerificaData(v, d.DeLa, "deLa");
        VerificaInContract(v, c, d.DeLa, d.PanaLa, "deLa");
        int zile = d.DeLa <= d.PanaLa ? db.Calendar.Count(z => z.Data >= d.DeLa && z.Data <= d.PanaLa && z.Lucratoare) : 0;
        v.Verifica(d.DeLa > d.PanaLa || zile > 0, "deLa", "Perioada nu are nicio zi lucrătoare.");
        if (d.MarcaInlocuitor is { } mi)
        {
            v.Verifica(mi != marca && db.Contracte.Any(x => x.Marca == mi), "marcaInlocuitor", $"Nu există angajatul cu marca {mi}.");
        }
        VerificaSuprapuneri(v, c, d.DeLa, d.PanaLa, existent?.Id, null, "concediul");
        v.AruncaDacaAreProbleme();

        if (existent is null)
        {
            existent = new ConcediuContract();
            c.Concedii.Add(existent);
        }
        existent.TipConcediuId = d.TipConcediuId;
        existent.DeLa = d.DeLa;
        existent.PanaLa = d.PanaLa;
        existent.NrZileLucratoare = zile;
        existent.DinAnulTrecut = d.DinAnulTrecut;
        existent.MarcaInlocuitor = d.MarcaInlocuitor ?? 0;
        db.SaveChanges();
        return Rezultat(c, LuniSpital.PrimaZiDinLuna(d.DeLa));
    }

    public LunaAngajat StergeConcediu(long marca, long id)
    {
        var c = Contract(marca);
        var rand = Gaseste(c.Concedii, k => k.Id == id, "Concediul");
        VerificaSiSterge(rand.DeLa, rand, db.Concedii);
        return Rezultat(c, LuniSpital.PrimaZiDinLuna(rand.DeLa ?? _luni.LunaDeLucru()));
    }

    // ------------------------------------------------------------------ gărzi

    public LunaAngajat SalveazaGarda(long marca, long? id, GardaDate d)
    {
        var c = Contract(marca);
        var existent = id is { } x ? Gaseste(c.Garzi, g => g.Id == x, "Garda") : null;
        var v = new Validare();
        if (existent is not null)
        {
            VerificaModificabil(v, existent.Data, "Garda");
        }
        v.Verifica(db.TipuriGarda.Any(t => t.Id == d.TipGardaId), "tipGardaId", "Alegeți tipul gărzii din listă.");
        VerificaLunaDeschisa(v, d.Data, "data");
        VerificaInContract(v, c, d.Data, d.Data, "data");
        v.Verifica(d.NrOre > 0 && d.NrOre <= 24 && decimal.Round(d.NrOre, 2) == d.NrOre, "nrOre", "Numărul de ore al gărzii trebuie să fie între 0 și 24.");
        decimal alteOre = c.Garzi.Where(g => g.Data == d.Data && g.Id != existent?.Id).Sum(g => g.NrOre);
        v.Verifica(d.NrOre <= 0 || alteOre + d.NrOre <= 24, "nrOre",
            $"Marca {marca}: pe {d.Data:dd.MM.yyyy} are deja {alteOre:0.##} ore de gardă; împreună depășesc 24 de ore.");
        v.Verifica(d.ValoareSuplimentara >= 0, "valoareSuplimentara", "Suma suplimentară nu poate fi negativă.");
        v.Verifica(d.ValoareSuplimentara < 0 || Lei.SuntIntregi(d.ValoareSuplimentara), "valoareSuplimentara", Lei.MesajIntregi);
        v.Verifica(d.NrLiniiOug63 is >= 0 and <= 10, "nrLiniiOug63", "Numărul de linii de gardă trebuie să fie între 0 și 10.");
        v.AruncaDacaAreProbleme();

        if (existent is null)
        {
            existent = new GardaEfectuata();
            c.Garzi.Add(existent);
        }
        existent.TipGardaId = d.TipGardaId;
        existent.Data = d.Data;
        existent.NrOre = d.NrOre;
        existent.ValoareSuplimentara = d.ValoareSuplimentara;
        existent.NrLiniiOug63 = d.NrLiniiOug63;
        db.SaveChanges();
        return Rezultat(c, LuniSpital.PrimaZiDinLuna(d.Data));
    }

    public LunaAngajat StergeGarda(long marca, long id)
    {
        var c = Contract(marca);
        var rand = Gaseste(c.Garzi, g => g.Id == id, "Garda");
        VerificaSiSterge(rand.Data, rand, db.Garzi);
        return Rezultat(c, LuniSpital.PrimaZiDinLuna(rand.Data ?? _luni.LunaDeLucru()));
    }

    // ------------------------------------------------------------------ rețineri

    /// <summary>
    /// O reținere lunară, de la o lună până la alta (sau până se încheie). Una începută într-o lună închisă se poate
    /// doar încheia; pentru o sumă nouă se încheie și se adaugă alta.
    /// </summary>
    public LunaAngajat SalveazaRetinere(long marca, long? id, RetinereDate d)
    {
        var c = Contract(marca);
        var existent = id is { } x ? Gaseste(c.Retineri, r => r.Id == x, "Reținerea") : null;
        var v = new Validare();
        var primaZi = _luni.PrimaZiModificabila();
        var deLa = d.DeLa ?? existent?.DeLa ?? _luni.LunaDeLucru();
        var tip = db.TipuriRetinere.AsNoTracking().SingleOrDefault(t => t.Id == d.TipRetinereId);
        v.Verifica(tip is not null, "tipRetinereId", "Alegeți tipul reținerii din listă.");
        bool procent = tip is not null && Vocabular.ModRetinere(tip.ModCalcul) is not (ModCalculRetinere.SumaFixa or ModCalculRetinere.DinProgramulVechi);
        if (existent is not null && (existent.DeLa ?? DateOnly.MinValue) < primaZi)
        {
            const string mesaj = "Reținerea a fost făcută în luni închise; se poate doar încheia (data de sfârșit). Pentru o sumă nouă, încheiați-o și adăugați alta.";
            v.Verifica(d.TipRetinereId == existent.TipRetinereId && deLa == existent.DeLa && (procent || d.Valoare == existent.Valoare)
                && d.Comision == existent.Comision1, "valoare", mesaj);
        }
        else
        {
            VerificaData(v, deLa, "deLa");
        }
        if (!procent)
        {
            v.Verifica(d.Valoare > 0 && decimal.Round(d.Valoare, 2) == d.Valoare, "valoare", "Scrieți suma reținută în fiecare lună.");
        }
        v.Verifica(d.Comision >= 0, "comision", "Comisionul nu poate fi negativ.");
        v.Verifica(d.PanaLa is null || d.PanaLa >= deLa, "panaLa", "Data de sfârșit e înaintea celei de început.");
        v.Verifica(d.PanaLa is null || d.PanaLa >= LuniSpital.ZiuaDinainte(primaZi), "panaLa",
            $"Reținerea nu se poate încheia într-o lună închisă; cel mai devreme pe {LuniSpital.ZiuaDinainte(primaZi):dd.MM.yyyy}.");
        VerificaInContract(v, c, deLa, deLa, "deLa");
        v.AruncaDacaAreProbleme();

        if (existent is null)
        {
            existent = new RetinereContract { Ordine = c.Retineri.Select(r => r.Ordine).DefaultIfEmpty(0).Max() + 1 };
            c.Retineri.Add(existent);
        }
        existent.TipRetinereId = d.TipRetinereId;
        existent.DeLa = deLa;
        existent.PanaLa = d.PanaLa;
        existent.Valoare = procent ? 0 : d.Valoare;
        existent.Comision1 = d.Comision;
        existent.Act = d.Act?.Trim() ?? existent.Act;
        existent.Destinatar = d.Destinatar?.Trim() ?? existent.Destinatar;
        db.SaveChanges();
        return Rezultat(c, Max(LuniSpital.PrimaZiDinLuna(deLa), _luni.LunaDeLucru()));
    }

    public LunaAngajat StergeRetinere(long marca, long id)
    {
        var c = Contract(marca);
        var rand = Gaseste(c.Retineri, r => r.Id == id, "Reținerea");
        VerificaSiSterge(rand.DeLa, rand, db.Retineri, "O reținere făcută în luni închise nu se șterge; încheiați-o (data de sfârșit).");
        return Rezultat(c, _luni.LunaDeLucru());
    }

    // ------------------------------------------------------------------ prime

    public LunaAngajat SalveazaPrima(long marca, long? id, PrimaDate d)
    {
        var c = Contract(marca);
        var existent = id is { } x ? Gaseste(c.Prime, p => p.Id == x, "Prima") : null;
        var v = new Validare();
        if (existent is not null)
        {
            VerificaModificabil(v, existent.Data, "Prima");
        }
        v.Verifica(db.TipuriPrima.Any(t => t.Id == d.TipPrimaId), "tipPrimaId", "Alegeți tipul primei din listă.");
        VerificaLunaDeschisa(v, d.Data, "data");
        v.Verifica(d.Valoare > 0, "valoare", "Scrieți suma primei.");
        v.Verifica(d.Valoare <= 0 || Lei.SuntIntregi(d.Valoare), "valoare", Lei.MesajIntregi);
        v.AruncaDacaAreProbleme();

        if (existent is null)
        {
            existent = new PrimaAcordata();
            c.Prime.Add(existent);
        }
        existent.TipPrimaId = d.TipPrimaId;
        existent.Data = d.Data;
        existent.Valoare = d.Valoare;
        db.SaveChanges();
        return Rezultat(c, LuniSpital.PrimaZiDinLuna(d.Data));
    }

    public LunaAngajat StergePrima(long marca, long id)
    {
        var c = Contract(marca);
        var rand = Gaseste(c.Prime, p => p.Id == id, "Prima");
        VerificaSiSterge(rand.Data, rand, db.Prime);
        return Rezultat(c, LuniSpital.PrimaZiDinLuna(rand.Data ?? _luni.LunaDeLucru()));
    }

    // ------------------------------------------------------------------ verificări

    /// <summary>Datele unei luni se introduc doar într-o lună pornită și neînchisă.</summary>
    private void VerificaLunaDeschisa(Validare v, DateOnly data, string camp)
    {
        if (data == default)
        {
            v.Adauga(camp, "Scrieți data.");
        }
        else if (!_luni.EsteDeschisa(data))
        {
            var stare = Stare();
            v.Adauga(camp, data < _luni.PrimaZiModificabila()
                ? $"Luna {data:MM.yyyy} e închisă."
                : $"Luna {data:MM.yyyy} nu e pornită; acum se lucrează în {stare.LunaDeLucru:MM.yyyy}" +
                  (stare.Pornita ? "." : ", care trebuie pornită întâi."));
        }
    }

    /// <summary>O perioadă poate începe în luna de lucru sau mai târziu (concedii planificate), nu într-o lună închisă.</summary>
    private void VerificaData(Validare v, DateOnly data, string camp)
    {
        var primaZi = _luni.PrimaZiModificabila();
        v.Verifica(data >= primaZi, camp, $"Luna {data:MM.yyyy} e închisă; cel mai devreme pe {primaZi:dd.MM.yyyy}.");
    }

    private void VerificaModificabil(Validare v, DateOnly? data, string ce) =>
        v.Verifica((data ?? DateOnly.MinValue) >= _luni.PrimaZiModificabila(), "id", $"{ce} ține de o lună închisă și nu se mai modifică.");

    private static void VerificaInContract(Validare v, Contract c, DateOnly deLa, DateOnly panaLa, string camp)
    {
        v.Verifica(c.DataAngajare is null || deLa >= c.DataAngajare, camp, $"Marca {c.Marca}: data e înaintea angajării ({c.DataAngajare:dd.MM.yyyy}).");
        v.Verifica(c.DataIncetare is null || panaLa <= c.DataIncetare, camp, $"Marca {c.Marca}: data e după încetarea contractului ({c.DataIncetare:dd.MM.yyyy}).");
    }

    /// <summary>Un concediu (sau concediu medical) nu se suprapune cu alt concediu sau concediu medical al aceluiași contract.</summary>
    private void VerificaSuprapuneri(Validare v, Contract c, DateOnly deLa, DateOnly panaLa, long? exceptConcediuId, long? exceptCertificatId,
        string subiect)
    {
        var tipuri = db.TipuriConcediu.AsNoTracking().ToDictionary(t => t.Id, t => t.Denumire.Trim());
        var alte = c.Concedii.Where(k => k.Id != exceptConcediuId && k.DeLa is not null)
            .Select(k => (De: k.DeLa!.Value, Pana: k.PanaLa ?? k.DeLa!.Value, Ce: Mic(tipuri.GetValueOrDefault(k.TipConcediuId, "alt concediu"))))
            .Concat(c.CertificateMedicale.Where(m => m.Id != exceptCertificatId && m.DeLa is not null && m.PanaLa is not null)
                .Select(m => (De: m.DeLa!.Value, Pana: m.PanaLa!.Value, Ce: "concediul medical")))
            .Distinct();
        foreach (var (de, pana, ce) in alte)
        {
            if (de <= panaLa && pana >= deLa)
            {
                v.Adauga("deLa", $"Marca {c.Marca}: {subiect} se suprapune cu {ce} ({Interval(new(de, pana))}) pe " +
                    $"{Interval(new(Max(de, deLa), Min(pana, panaLa)))}.");
            }
        }
    }

    private void VerificaSiSterge<T>(DateOnly? data, T rand, DbSet<T> set, string? mesaj = null) where T : class
    {
        if ((data ?? DateOnly.MinValue) < _luni.PrimaZiModificabila())
        {
            throw new CerereInvalidaException(mesaj ?? "Rândul ține de o lună închisă și nu se mai șterge.");
        }
        set.Remove(rand);
        db.SaveChanges();
    }

    // ------------------------------------------------------------------ ajutătoare

    /// <summary>
    /// Părțile lunii pentru pontaj: luna se împarte la fiecare schimbare de salariu din timpul ei (ca sub-perioadele
    /// calculului); orele speciale se iau câte un rând pe parte.
    /// </summary>
    public static List<PerioadaDto> PerioadePontaj(Contract c, DateOnly luna)
    {
        var sfarsit = LuniSpital.Sfarsit(luna);
        var inceputuri = c.SalariiTarifare
            .Where(s => (s.ValabilDeLa ?? DateOnly.MinValue) <= sfarsit && (s.ValabilPanaLa ?? DateOnly.MaxValue) >= luna)
            .Select(s => Max(s.ValabilDeLa ?? luna, luna)).Distinct().Order().Skip(1).ToList();
        var rezultat = new List<PerioadaDto>();
        var deLa = luna;
        foreach (var start in inceputuri)
        {
            rezultat.Add(new PerioadaDto(deLa, start.AddDays(-1)));
            deLa = start;
        }
        rezultat.Add(new PerioadaDto(deLa, sfarsit));
        return rezultat;
    }

    private LunaAngajat Rezultat(Contract c, DateOnly luna)
    {
        var sfarsit = LuniSpital.Sfarsit(luna);
        var primaZi = _luni.PrimaZiModificabila();
        bool Mod(DateOnly? d) => (d ?? DateOnly.MinValue) >= primaZi;
        bool InLuna(DateOnly? d) => d is { } x && x >= luna && x <= sfarsit;
        int nr(DateOnly d) => d.Year * 100 + d.Month;
        var tipuriConcediu = db.TipuriConcediu.AsNoTracking().ToDictionary(t => t.Id, t => t.Denumire.Trim());
        var tipuriCm = db.TipuriConcediuMedical.AsNoTracking().ToDictionary(t => t.Id, t => t.Denumire.Trim());
        var tipuriGarda = db.TipuriGarda.AsNoTracking().ToDictionary(t => t.Id, t => t.Denumire.Trim());
        var tipuriRetinere = db.TipuriRetinere.AsNoTracking().ToDictionary(t => t.Id);
        var tipuriPrima = db.TipuriPrima.AsNoTracking().ToDictionary(t => t.Id, t => t.Denumire.Trim());
        var persoana = db.Persoane.AsNoTracking().Where(p => p.Id == c.PersoanaId).Select(p => new { p.Nume, p.Prenume }).Single();

        return new LunaAngajat(c.Marca, $"{persoana.Nume.Trim()} {persoana.Prenume.Trim()}", luna, _luni.EsteDeschisa(luna),
            PerioadePontaj(c, luna),
            c.OreSpeciale.Where(o => InLuna(o.DeLa)).OrderBy(o => o.DeLa).Select(o => new OreSpecialeDto(o.Id, o.DeLa, o.PanaLa,
                o.OreNoapte, o.Ore150, o.Ore200, o.Ore300, o.OreDuble, o.ZileAbsente, o.ZileAbsenteNemotivate, o.ZileNelucrate,
                o.OrePenalizare, o.ZileRepaos, Mod(o.DeLa))).ToList(),
            c.Concedii.Where(k => (k.DeLa ?? DateOnly.MinValue) <= sfarsit && (k.PanaLa ?? k.DeLa ?? DateOnly.MaxValue) >= luna)
                .OrderBy(k => k.DeLa).Select(k => new ConcediuDto(k.Id, k.TipConcediuId, tipuriConcediu.GetValueOrDefault(k.TipConcediuId, ""),
                    k.DeLa, k.PanaLa, k.NrZileLucratoare, k.DinAnulTrecut, k.MarcaInlocuitor == 0 ? null : k.MarcaInlocuitor, Mod(k.DeLa))).ToList(),
            // Certificatele plătite în lună și cele care ating luna.
            c.CertificateMedicale.Where(m => m.LunaPlata == luna || ((m.DeLa ?? DateOnly.MaxValue) <= sfarsit && (m.PanaLa ?? DateOnly.MinValue) >= luna))
                .OrderBy(m => m.DeLa).Select(m => ConcediuMedicalDto(c, m, tipuriCm, Mod(m.DeLa))).ToList(),
            c.Garzi.Where(g => InLuna(g.Data)).OrderBy(g => g.Data).Select(g => new GardaDto(g.Id, g.TipGardaId,
                tipuriGarda.GetValueOrDefault(g.TipGardaId, ""), g.Data, g.NrOre, g.ValoareSuplimentara, g.NrLiniiOug63, Mod(g.Data))).ToList(),
            // Ca la calcul: reținerea ține pe luni întregi; o dată lipsă înseamnă luna curentă.
            c.Retineri.Where(r => nr(r.DeLa ?? luna) <= nr(luna) && nr(r.PanaLa ?? luna) >= nr(luna)).OrderBy(r => r.Ordine)
                .Select(r =>
                {
                    var tip = r.TipRetinereId is { } t ? tipuriRetinere.GetValueOrDefault(t) : null;
                    return new RetinereDto(r.Id, r.TipRetinereId, tip?.Denumire.Trim() ?? "", Vocabular.ModRetinere(tip?.ModCalcul ?? ""),
                        r.Valoare, r.DeLa, r.PanaLa, r.Comision1, r.Act.Trim(), r.Destinatar.Trim(), Mod(r.DeLa));
                }).ToList(),
            c.Prime.Where(p => InLuna(p.Data)).OrderBy(p => p.Data).Select(p => new PrimaDto(p.Id, p.TipPrimaId,
                p.TipPrimaId is { } t ? tipuriPrima.GetValueOrDefault(t, "") : "", p.Data, p.Valoare, Mod(p.Data))).ToList(),
            SumeLuna(c, luna));
    }

    private Contract Contract(long marca) =>
        db.Contracte
            .Include(c => c.SalariiTarifare).Include(c => c.OreSpeciale).Include(c => c.Concedii).Include(c => c.CertificateMedicale)
            .Include(c => c.Garzi).Include(c => c.Retineri).Include(c => c.Prime)
            .AsSplitQuery()
            .SingleOrDefault(c => c.Marca == marca) ?? throw new CerereInvalidaException($"Nu există niciun angajat cu marca {marca}.");

    private static T Gaseste<T>(IEnumerable<T> randuri, Func<T, bool> conditie, string ce) =>
        randuri.FirstOrDefault(conditie) ?? throw new CerereInvalidaException($"{ce} nu există (poate a fost modificat de altcineva). Reîncărcați luna.");

    private static string Interval(PerioadaDto p) => p.DeLa.Year == p.PanaLa.Year
        ? $"{p.DeLa:dd.MM}–{p.PanaLa:dd.MM.yyyy}"
        : $"{p.DeLa:dd.MM.yyyy}–{p.PanaLa:dd.MM.yyyy}";

    private static string Mic(string text) => text.Length == 0 ? text : char.ToLowerInvariant(text[0]) + text[1..];
    private static DateOnly Max(DateOnly a, DateOnly b) => a > b ? a : b;
    private static DateOnly Min(DateOnly a, DateOnly b) => a < b ? a : b;
}
