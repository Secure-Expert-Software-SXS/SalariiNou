using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Salarii.Calcul;
using Salarii.Date;
using Salarii.Domeniu;

namespace Salarii.Servicii;

/// <summary>
/// Ce se vede înainte de închiderea lunii.
/// </summary>
/// <param name="Probleme">Ce oprește închiderea: luna necalculată, date schimbate după calcul, problemele calculului
/// (angajați necalculați, rest de plată negativ, salariu sub minim, grad / gradație greșită, greșelile D112), lipsa parametrilor legali
/// ai lunii următoare. O lună cu probleme nu se închide (decizie decembrie 2026: problemele ar ajunge în D112).</param>
public sealed record VerificareInchidere(DateOnly Luna, DateOnly LunaUrmatoare, int Angajati, List<string> Probleme)
{
    public bool SePoateInchide => Probleme.Count == 0;
}

public sealed record InchidereLunaDto(DateOnly LunaInchisa, DateOnly LunaNoua, int Contracte, StareLuni Stare);

/// <summary>
/// Închiderea lunii de lucru și deschiderea lunii următoare (în programul vechi: „Inițializare program”, perlucr.scx).
/// La închidere: luna nu se mai modifică și nu se mai calculează, vechimea fiecărui contract crește cu luna închisă
/// (<see cref="VechimeLunara"/>), iar luna următoare se deschide cu rândul fiecărui contract activ. Rezultatele și
/// datele lunii rămân (ele sunt istoricul). O lună închisă nu se redeschide și nu se închide cu probleme (decizii
/// decembrie 2026).
/// </summary>
public sealed class ServiciuInchidere(SalariiDbContext db)
{
    /// <summary>
    /// Problemele calculului care opresc închiderea: toate cele grave (angajați necalculați, <see cref="ServiciuCalcul.TipuriGrave"/>),
    /// plus cele care lasă calculul greșit sau declarația respinsă. Schimbarea sporului de vechime e doar o înștiințare.
    /// </summary>
    public static readonly IReadOnlyList<string> ProblemeCareOpresc =
        [.. ServiciuCalcul.TipuriGrave, CalculLuna.Tipuri.RestPlataNegativ, CalculLuna.Tipuri.SalariuSubMinim, CalculLuna.Tipuri.Gradatie,
            Salarii.Calcul.D112.VerificareD112.TipProbleme];

    private readonly LuniSpital _luni = new(db);

    public VerificareInchidere Verifica()
    {
        var luna = LunaDeInchis();
        var urmatoare = luna.AddMonths(1);
        var probleme = new List<string>();

        var calcul = db.Jurnal.AsNoTracking()
            .Where(j => j.Tabel == "rezultate_luna" && j.Cheie == $"{luna:yyyy-MM}")
            .OrderByDescending(j => j.Id).FirstOrDefault();
        if (calcul is null)
        {
            probleme.Add($"Luna {luna:MM.yyyy} nu a fost calculată. Calculați luna înainte de închidere.");
        }
        else
        {
            // Datele spitalului din declarații (CAEN, declarantul...), băncile (contul spitalului, lista pentru bancă) și
            // rândurile notei contabile și sumele plătite înainte (pentru comparare) nu schimbă calculul.
            var coduri = SetariSpital.DoarPentruDeclaratii.ToList();
            var setariDeclaratii = db.Setari.AsNoTracking().Where(x => coduri.Contains(x.Cod)).Select(x => x.Id).AsEnumerable()
                .Select(id => id.ToString(System.Globalization.CultureInfo.InvariantCulture)).ToList();
            var dupa = db.Jurnal.AsNoTracking().Where(j => j.Id > calcul.Id && !(j.Tabel == "setari" && setariDeclaratii.Contains(j.Cheie)) && j.Tabel != "banci"
                && j.Tabel != "note_contabile_randuri" && j.Tabel != PrimaLuna.ServiciuComparare.TabelJurnal);
            // Corecturile datelor de declarat ale certificatelor din lunile închise (pentru D112 rectificativă) nu schimbă luna.
            var schimbari = dupa.Select(j => new { j.Id, j.Tabel, j.Cheie, j.Data, j.Utilizator }).ToList();
            var certificate = schimbari.Where(j => j.Tabel == "certificate_medicale" && long.TryParse(j.Cheie, out _))
                .Select(j => long.Parse(j.Cheie, System.Globalization.CultureInfo.InvariantCulture)).Distinct().ToList();
            var dinLuniInchise = db.CertificateMedicale.AsNoTracking().Where(c => certificate.Contains(c.Id) && c.LunaPlata < luna)
                .Select(c => c.Id).AsEnumerable().Select(id => id.ToString(System.Globalization.CultureInfo.InvariantCulture)).ToHashSet();
            schimbari.RemoveAll(j => j.Tabel == "certificate_medicale" && dinLuniInchise.Contains(j.Cheie));
            int modificari = schimbari.Count;
            if (modificari > 0)
            {
                var ultima = schimbari.MaxBy(j => j.Id)!;
                probleme.Add($"Datele s-au schimbat după ultimul calcul ({(modificari == 1 ? "o modificare" : $"{modificari} modificări")}, ultima pe " +
                             $"{ultima.Data.ToLocalTime():dd.MM.yyyy HH:mm}, de {ultima.Utilizator}). Calculați luna din nou.");
            }
            var tipuri = ProblemeCareOpresc.ToList();
            foreach (var p in db.Probleme.AsNoTracking().Where(p => p.Luna == luna && tipuri.Contains(p.Tip)).OrderBy(p => p.Marca).ThenBy(p => p.Id))
            {
                // Mesajul angajatului necalculat începe deja cu marca.
                probleme.Add(p.Tip switch
                {
                    CalculLuna.Tipuri.Necalculat => $"Necalculat: {p.Mesaj}",
                    Salarii.Calcul.D112.VerificareD112.TipProbleme => p.Marca == 0 ? $"D112, spitalul: {p.Mesaj}" : $"D112, marca {p.Marca}: {p.Mesaj}",
                    _ => $"Marca {p.Marca}: {p.Mesaj}",
                });
            }
        }

        if (!db.ParametriLegali.Any(p => p.ValabilDeLa <= urmatoare && (p.ValabilPanaLa == null || p.ValabilPanaLa >= urmatoare)))
        {
            probleme.Add($"Nu există parametrii legali pentru {urmatoare:MM.yyyy} (salariul minim, contribuțiile). " +
                       "Completați-i înainte de închidere.");
        }

        int angajati = db.ValoriLuna.Count(v => v.Luna == luna && v.Activ);
        return new VerificareInchidere(luna, urmatoare, angajati, probleme);
    }

    /// <param name="protectie">Cheia CNP a spitalului: vărsământul pentru handicap se socotește din datele lunii.</param>
    public InchidereLunaDto Inchide(ProtectieCnp protectie)
    {
        // Blocarea spitalului înainte de verificare (auditul, R2, R3): o a doua închidere pornită în același timp așteaptă,
        // apoi găsește luna închisă; un calcul în curs se termină înainte, iar unul pornit după nu mai poate scrie în luna închisă.
        using var tranzactie = db.Database.BeginTransaction();
        db.BlocheazaSpitalul();
        var v = Verifica();
        var validare = new Validare();
        foreach (var p in v.Probleme)
        {
            validare.Adauga("luna", p);
        }
        if (v.Probleme.Count > 0)
        {
            validare.Adauga("luna", $"Luna {v.Luna:MM.yyyy} nu se poate închide cât are probleme.");
        }
        validare.AruncaDacaAreProbleme();

        var luna = v.Luna;
        var urmatoare = v.LunaUrmatoare;
        // Ce nu are istoric în datele lunii se păstrează acum, ca D100, nota și recapitulația să nu se mai schimbe (D7, D12).
        var fond = new ConversieMotor(DateSpital.CitesteDin(db), luna, protectie).FondHandicap();
        var randuriNota = db.RanduriNotaContabila.AsNoTracking().OrderBy(r => r.Ordine).ThenBy(r => r.Id).ToList();
        var acum = DateTimeOffset.UtcNow;
        acum = acum.AddTicks(-(acum.Ticks % 10));

        // Vechimea se schimbă la fiecare contract: în jurnal intră un singur rând pentru toată închiderea.
        db.AuditActiv = false;
        CompleteazaCalendarul(urmatoare);

        var faraVechime = db.TipuriConcediu.AsNoTracking().Where(t => !t.IntraInVechime).Select(t => t.Id).ToHashSet();
        var sfarsit = LuniSpital.Sfarsit(luna);
        var contracte = db.Contracte
            .Include(c => c.Incadrari).Include(c => c.SalariiTarifare)
            .Include(c => c.Concedii.Where(x => x.DeLa <= sfarsit && x.PanaLa >= luna))
            .Include(c => c.Garzi.Where(x => x.Data >= luna && x.Data <= sfarsit))
            .AsSplitQuery()
            .ToList();
        int actualizate = 0;
        foreach (var c in contracte.Where(c => LuniSpital.ActivInLuna(c, luna)))
        {
            var inainte = VechimeLaInceput(c, luna);
            int zileFara = VechimeLunara.ZileInConcedii(
                c.Concedii.Where(x => faraVechime.Contains(x.TipConcediuId)).Select(x => (x.DeLa, x.PanaLa)), luna);
            decimal oreGarda = c.Garzi.Where(g => g.NrOre > 0).Sum(g => g.NrOre);
            decimal oreZi = LuniSpital.IncadrareLa(c, luna)?.OreRegimLucru ?? 8;
            var dupa = VechimeLunara.DupaLuna(inainte, luna, c.DataAngajare, c.DataIncetare, zileFara, oreGarda, oreZi);
            (c.VechimeAni, c.VechimeLuni, c.VechimeZile, c.VechimeOre, c.VechimeLaData) = (dupa.Ani, dupa.Luni, dupa.Zile, dupa.Ore, urmatoare);
            actualizate++;
        }

        PastreazaDateleFaraIstoric(luna, contracte);

        var randLuna = db.Luni.Single(l => l.Luna == luna);
        randLuna.Inchisa = true;
        randLuna.DataInchiderii = acum;
        randLuna.FondHandicapLaInchidere = fond is null ? null : JsonSerializer.Serialize(fond);
        randLuna.RanduriNotaLaInchidere = randuriNota.Any(r => r.Activ) ? JsonSerializer.Serialize(randuriNota) : null;
        if (!db.Luni.Any(l => l.Luna == urmatoare))
        {
            db.Luni.Add(new LunaCalcul { Luna = urmatoare });
        }
        db.SaveChanges();
        foreach (var c in contracte)
        {
            _luni.ActualizeazaContract(c, vechimeNoua: true);
        }
        db.SaveChanges();

        db.AuditActiv = true;
        db.Jurnal.Add(new JurnalAudit
        {
            Data = acum,
            Utilizator = db.Utilizator,
            Tabel = "luni_calcul",
            Cheie = $"{luna:yyyy-MM}",
            Operatie = $"Închidere luna {luna:MM.yyyy}: vechimea actualizată la {actualizate} contracte, deschisă luna {urmatoare:MM.yyyy}",
        });
        db.SaveChanges();
        tranzactie.Commit();

        return new InchidereLunaDto(luna, urmatoare, actualizate, new ServiciuLuna(db).Stare());
    }

    /// <summary>
    /// Datele contractelor care nu au istoric (persoanele în întreținere, pensionar, handicap, casa de sănătate, sindicatul,
    /// sursa de finanțare ...) se păstrează în rândul lunii, ca D112, D100, nota contabilă și recapitulația lunii închise
    /// să rămână cele de la închidere și după o modificare în fișă (auditul, C2).
    /// </summary>
    private void PastreazaDateleFaraIstoric(DateOnly luna, List<Contract> contracte)
    {
        var setari = new SetariLuna(db.Setari.AsNoTracking().ToList(), luna);
        var handicap = db.GradeHandicap.AsNoTracking().ToDictionary(x => x.Id);
        var sindicate = db.Sindicate.AsNoTracking().ToDictionary(x => x.Id);
        var persoane = db.Persoane.AsNoTracking().Include(p => p.PersoaneIntretinere).ToDictionary(p => p.Id);
        var randuri = db.ValoriLuna.Where(v => v.Luna == luna && v.Activ).ToDictionary(v => v.ContractId);
        foreach (var c in contracte)
        {
            if (randuri.TryGetValue(c.Id, out var rand))
            {
                rand.DateLaInchidere = ConversieMotor.DateDeAcum(c, persoane[c.PersoanaId], handicap, sindicate, setari);
            }
        }
    }

    /// <summary>Luna de închis: prima lună deschisă (lunile se închid în ordine).</summary>
    private DateOnly LunaDeInchis()
    {
        var deschise = _luni.LuniDeschise();
        if (deschise.Count == 0)
        {
            throw new CerereInvalidaException($"Nu există o lună pornită de închis (luna de lucru: {_luni.LunaDeLucru():MM.yyyy}).");
        }
        return deschise[0];
    }

    /// <summary>
    /// Vechimea exactă la începutul lunii. Fișa o are la data ei (după o închidere: începutul lunii; la angajare: data
    /// scrisă atunci); dacă data e mai veche decât luna, se adaugă timpul trecut, socotit cu luni întregi.
    /// </summary>
    private static VechimeMunca VechimeLaInceput(Contract c, DateOnly luna)
    {
        if (c.VechimeLaData is not { } de || de >= luna)
        {
            return new VechimeMunca(c.VechimeAni, c.VechimeLuni, c.VechimeZile, c.VechimeOre);
        }
        // Ca LuniSpital.VechimeLa, dar păstrând și zilele.
        int luni = c.VechimeAni * 12 + c.VechimeLuni + (luna.Year - de.Year) * 12 + luna.Month - de.Month;
        int zile = c.VechimeZile + luna.Day - de.Day;
        if (zile < 0)
        {
            luni--;
            zile += 30;
        }
        luni += zile / 30;
        return new VechimeMunca(luni / 12, luni % 12, zile % 30, c.VechimeOre);
    }

    /// <summary>Calendarul lunii următoare, dacă lipsește (ex. spital importat): zilele lucrătoare din lege.</summary>
    private void CompleteazaCalendarul(DateOnly luna)
    {
        var sfarsit = LuniSpital.Sfarsit(luna);
        var existente = db.Calendar.Where(z => z.Data >= luna && z.Data <= sfarsit).Select(z => z.Data).ToHashSet();
        for (var zi = luna; zi <= sfarsit; zi = zi.AddDays(1))
        {
            if (!existente.Contains(zi))
            {
                db.Calendar.Add(new ZiCalendar { Data = zi, Lucratoare = SarbatoriLegale.EsteZiLucratoare(zi) });
            }
        }
    }
}
