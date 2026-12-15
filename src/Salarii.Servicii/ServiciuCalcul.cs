using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Salarii.Calcul;
using Salarii.Date;
using Salarii.Domeniu;

namespace Salarii.Servicii;

/// <param name="Grava">Angajatul nu poate fi calculat (sau calculul lui ar fi greșit) până nu se repară.</param>
public sealed record ProblemaDto(long Marca, string Nume, string Tip, string Mesaj, bool Grava);

/// <param name="Angajati">Contractele active în lună (cele care se calculează).</param>
public sealed record VerificareLuna(DateOnly Luna, int Angajati, int ProblemeGrave, List<ProblemaDto> Probleme);

public sealed record CalculLunaDto(DateOnly Luna, DateTimeOffset DataCalcul, int Calculati, int Necalculati, decimal TotalVenitBrut,
    decimal TotalDePlata, List<ProblemaDto> Probleme);

/// <summary>
/// Un rând al statului de plată (un contract), cu sumele calculate. Coloanele de la SalariuBaza la AlteVenituri
/// adunate dau venitul brut (AlteVenituri e restul: norma de hrană, penalizări, alte sume).
/// </summary>
/// <param name="Sporuri">Sporurile acordate, sporul CFP și sporul suplimentar (fără sporul de vechime).</param>
/// <param name="OreSuplimentare">Orele suplimentare, de noapte și dublate.</param>
/// <param name="IndemnizatieConcediu">Concediul de odihnă, evenimentele și zilele libere pentru copii.</param>
/// <param name="Prime">Primele, premiile, diferențele și sumele din OUG 63/2023.</param>
/// <param name="Retineri">Toate reținerile (avansul, popririle, sindicatul și celelalte).</param>
/// <param name="VenitNet">Venitul brut minus CAS, CASS (și șomajul, unde e cazul), înainte de impozit.</param>
/// <param name="SumeAdaugate">Ce se adaugă la plată fără să fie în venitul brut (diferențele de net, indemnizația de hrană
/// când nu intră în brut): cu ea rândul se închide la vedere, venit net − impozit − rețineri + sume adăugate = de plată
/// (auditul, D13).</param>
public sealed record RandStat(long Marca, string Nume, string Functie, decimal SalariuTarifar, decimal ZileLucrate, decimal SalariuBaza,
    decimal SporVechime, decimal Sporuri, decimal OreSuplimentare, decimal Garzi, decimal IndemnizatieConcediu, decimal ConcediiMedicale,
    decimal Prime, decimal AlteVenituri, decimal VenitBrut, decimal Cas, decimal Cass, decimal DeducerePersonala, decimal Impozit, decimal Retineri, decimal DePlata,
    decimal Card, decimal RestPlata, decimal VenitNet = 0, decimal BazaImpozit = 0, decimal Avans = 0, decimal Popriri = 0, decimal Sindicat = 0,
    decimal AlteRetineri = 0, decimal SumeAdaugate = 0);

public sealed record GrupaStat(string LocMunca, List<RandStat> Randuri, RandStat Total);

/// <param name="Filtru">Ce angajați cuprinde statul: null = tot spitalul, altfel „locul de muncă …, sursa de finanțare …”.</param>
/// <param name="Locuri">Locurile de muncă cu angajați calculați în lună (pentru alegere).</param>
/// <param name="Surse">Sursele de finanțare ale angajaților calculați în lună (pentru alegere; la o lună închisă, cele de atunci).</param>
public sealed record StatDePlata(DateOnly Luna, DateTimeOffset? DataCalcul, List<GrupaStat> Grupe, RandStat Total, List<ProblemaDto> Probleme)
{
    public string? Filtru { get; init; }
    public List<string> Locuri { get; init; } = [];
    public List<string> Surse { get; init; } = [];
}

/// <summary>
/// Calculul lunii: verificarea dinainte (lista de problemelor, fără să se scrie nimic), calculul tuturor angajaților
/// (rezultatele și problemele se păstrează pentru lună) și statul de plată din rezultatele păstrate.
/// </summary>
public sealed class ServiciuCalcul(SalariiDbContext db, ProtectieCnp protectie)
{
    private readonly LuniSpital _luni = new(db);

    /// <summary>Ce ar ieși la calcul, fără să se scrie nimic: problemele de date și cele găsite de motor.</summary>
    public VerificareLuna Verifica(DateOnly? luna = null)
    {
        var l = LunaDeCalcul(luna);
        var r = Ruleaza(l);
        return new VerificareLuna(l, r.Active.Count, Necalculati(r.Probleme), r.Probleme);
    }

    /// <summary>
    /// Calculează luna pentru toți angajații activi. Un angajat cu date greșite nu oprește calculul celorlalți: apare
    /// în lista de probleme, fără rezultat. Un calcul nou înlocuiește rezultatele anterioare ale lunii.
    /// </summary>
    public CalculLunaDto Calculeaza(DateOnly? luna = null)
    {
        // Blocarea spitalului înainte de orice citire (auditul, R1–R4): salvările colegilor așteaptă până se scrie rândul de
        // jurnal al calculului, deci verificarea „datele s-au schimbat după calcul” le vede pe toate; un al doilea calcul
        // așteaptă și calculează pe datele de după primul; o închidere pornită între timp nu mai lasă calculul să scrie.
        using var tranzactie = db.Database.BeginTransaction();
        db.BlocheazaSpitalul();
        var l = LunaDeCalcul(luna);
        var rulare = Ruleaza(l);
        var (rezultat, probleme, date) = (rulare.Rezultat, rulare.Probleme, rulare.Date);
        // Trunchiat la microsecunde, cât păstrează PostgreSQL: răspunsul și statul arată aceeași oră.
        var acum = DateTimeOffset.UtcNow;
        acum = acum.AddTicks(-(acum.Ticks % 10));
        string versiune = typeof(CalculSalariu).Assembly.GetName().Version?.ToString() ?? "";
        var contracte = date.Contracte.ToDictionary(c => c.Marca, c => c.Id);

        // Rezultatele sunt calculate, nu introduse: în jurnal intră un singur rând pentru tot calculul.
        db.AuditActiv = false;
        db.Rezultate.Where(r => r.Luna == l).ExecuteDelete();
        db.Probleme.Where(p => p.Luna == l).ExecuteDelete();
        foreach (var r in rezultat.Rezultate)
        {
            var c = r.Contributii;
            db.Rezultate.Add(new RezultatLunaContract
            {
                ContractId = contracte[r.Marca],
                Luna = l,
                SalariuBaza = r.SalariuBaza,
                ZileLucrate = r.ZileLucrate,
                ZileLucratoareLuna = r.ZileLucratoareLuna,
                ZileConcediuOdihna = r.ZileConcediuOdihna,
                ZileConcediuMedical = r.ZileCMPlatite,
                VenitBrut = r.VenitBrut,
                BazaCas = c.BazaCas,
                Cas = c.Cas,
                BazaCass = c.BazaCass,
                Cass = c.Cass,
                Somaj = c.Somaj,
                VenitNet = c.VenitNet,
                DeducerePersonala = c.DeducerePersonala,
                BazaImpozit = c.BazaImpozit,
                Impozit = c.Impozit,
                TotalRetineri = r.Plata.TotalRetineri,
                DePlata = r.Plata.DePlata,
                SumaCard = r.Plata.SumaCard,
                RestPlata = r.Plata.RestPlata,
                RezultatComplet = JsonSerializer.Serialize(r),
                VersiuneMotor = versiune,
                DataCalcul = acum,
            });
        }
        // Ca programul vechi (concmang): zilele și sumele fiecărui certificat plătit în lună, pe plătitori.
        var certificate = db.CertificateMedicale.Where(m => m.LunaPlata == l).ToList().ToLookup(m => (m.ContractId, ConversieMotor.IdCertificat(m)));
        foreach (var r in rezultat.Rezultate)
        {
            foreach (var cm in r.ConcediiMedicale)
            {
                foreach (var m in certificate[(contracte[r.Marca], cm.IdCertificat)])
                {
                    m.DataStartSume = cm.DataStartSume;
                    m.ZileAngajator = cm.ZileIndemnizatieAngajator;
                    m.SumaAngajator = cm.SumaIndemnizatieAngajator;
                    m.ZileBuget = cm.ZileIndemnizatieBuget;
                    m.SumaBuget = cm.SumaIndemnizatieBuget;
                    m.ZileFaambp = cm.ZileIndemnizatieFaambp;
                    m.SumaFaambp = cm.SumaIndemnizatieFaambp;
                }
            }
        }
        db.Probleme.AddRange(probleme.Select(p => new ProblemaLuna { Luna = l, Marca = p.Marca, Tip = p.Tip, Mesaj = p.Mesaj }));
        // Ca programul vechi (SALINCADRA în fișă): salariul de încadrare calculat rămâne pe rândul lunii.
        var incadrare = rezultat.Rezultate.ToDictionary(r => contracte[r.Marca], r => r.Plata.SalariuIncadrare);
        foreach (var v in db.ValoriLuna.Where(v => v.Luna == l).ToList())
        {
            if (incadrare.TryGetValue(v.ContractId, out var s))
            {
                v.SalariuIncadrare = s;
            }
        }
        db.SaveChanges();
        db.AuditActiv = true;
        db.Jurnal.Add(new JurnalAudit
        {
            Data = acum,
            Utilizator = db.Utilizator,
            Tabel = "rezultate_luna",
            Cheie = $"{l:yyyy-MM}",
            Operatie = $"Calcul luna {l:MM.yyyy}: {rezultat.Rezultate.Count} angajați calculați, {Necalculati(probleme)} necalculați",
        });
        db.SaveChanges();
        tranzactie.Commit();

        return new CalculLunaDto(l, acum, rezultat.Rezultate.Count, Necalculati(probleme),
            rezultat.Rezultate.Sum(r => r.VenitBrut), rezultat.Rezultate.Sum(r => r.Plata.DePlata), probleme);
    }

    /// <summary>Statul de plată din rezultatele păstrate ale lunii, pe locuri de muncă, cu totaluri.</summary>
    /// <summary>
    /// Statul de plată al lunii, din rezultatele păstrate: tot spitalul sau doar un loc de muncă și/sau o sursă de finanțare
    /// (cum îl cere trezoreria pe fiecare sursă). Sursa e cea a lunii (la o lună închisă, cea păstrată la închidere).
    /// </summary>
    public StatDePlata Stat(DateOnly? luna = null, string? locMunca = null, string? sursa = null)
    {
        var l = LuniSpital.PrimaZiDinLuna(luna ?? _luni.LunaDeLucru());
        var rezultate = db.Rezultate.AsNoTracking().Where(r => r.Luna == l).ToList();
        var laInchidere = db.ValoriLuna.AsNoTracking().Where(v => v.Luna == l && v.DateLaInchidere != null)
            .Select(v => new { v.ContractId, v.DateLaInchidere }).AsEnumerable()
            .ToDictionary(v => v.ContractId, v => v.DateLaInchidere!.SursaFinantare.Trim());
        var contracte = db.Contracte.AsNoTracking().Include(c => c.Incadrari).ToDictionary(c => c.Id);
        var persoane = db.Persoane.AsNoTracking().Select(p => new { p.Id, p.Nume, p.Prenume }).ToDictionary(p => p.Id);
        var functii = db.Functii.AsNoTracking().ToDictionary(f => f.Id, f => f.Denumire.Trim());
        var locuri = db.LocuriMunca.AsNoTracking().ToDictionary(x => x.Id, x => (x.Denumire.Trim(), x.Ordine));

        var randuri = rezultate.Select(r =>
        {
            var c = contracte[r.ContractId];
            var p = persoane[c.PersoanaId];
            var inc = LuniSpital.IncadrareLa(c, l);
            var loc = inc?.LocMuncaId is { } idl && locuri.TryGetValue(idl, out var x) ? x : ("Fără loc de muncă", "~");
            string functie = inc?.FunctieId is { } f && functii.TryGetValue(f, out var df) ? df : inc?.DenumireFunctie.Trim() ?? "";
            string sursaContract = laInchidere.TryGetValue(c.Id, out var si) ? si : c.SursaFinantare.Trim();
            return (Loc: loc, Sursa: sursaContract, Rand: Rand(c.Marca, $"{p.Nume.Trim()} {p.Prenume.Trim()}", functie, r));
        }).ToList();
        var locuriLuna = randuri.Select(x => x.Loc).Distinct().OrderBy(x => x.Item2, StringComparer.Ordinal)
            .ThenBy(x => x.Item1, StringComparer.CurrentCulture).Select(x => x.Item1).Distinct().ToList();
        var surseLuna = randuri.Select(x => x.Sursa).Where(x => x.Length > 0).Distinct().Order(StringComparer.CurrentCulture).ToList();
        var filtru = new List<string>();
        if (!string.IsNullOrWhiteSpace(locMunca))
        {
            randuri = randuri.Where(x => x.Loc.Item1 == locMunca.Trim()).ToList();
            filtru.Add($"locul de muncă {locMunca.Trim()}");
        }
        if (!string.IsNullOrWhiteSpace(sursa))
        {
            randuri = randuri.Where(x => x.Sursa == sursa.Trim()).ToList();
            filtru.Add($"sursa de finanțare {sursa.Trim()}");
        }

        var grupe = randuri.GroupBy(x => x.Loc).OrderBy(g => g.Key.Item2, StringComparer.Ordinal).ThenBy(g => g.Key.Item1, StringComparer.CurrentCulture)
            .Select(g =>
            {
                var lista = g.Select(x => x.Rand).OrderBy(x => x.Marca).ToList();
                return new GrupaStat(g.Key.Item1, lista, Total($"Total {g.Key.Item1}", lista));
            }).ToList();
        var probleme = db.Probleme.AsNoTracking().Where(p => p.Luna == l).OrderBy(p => p.Marca).ToList();
        var nume = Nume();
        return new StatDePlata(l, rezultate.Select(r => (DateTimeOffset?)r.DataCalcul).Max(), grupe,
            Total("Total general", randuri.Select(x => x.Rand).ToList()),
            probleme.Select(p => new ProblemaDto(p.Marca, nume.GetValueOrDefault(p.Marca, ""), p.Tip, p.Mesaj, EsteGrava(p.Tip))).ToList())
        {
            Filtru = filtru.Count == 0 ? null : string.Join(", ", filtru),
            Locuri = locuriLuna,
            Surse = surseLuna,
        };
    }

    // ------------------------------------------------------------------ calculul

    private DateOnly LunaDeCalcul(DateOnly? luna)
    {
        var l = LuniSpital.PrimaZiDinLuna(luna ?? _luni.LunaDeLucru());
        if (!_luni.EsteDeschisa(l))
        {
            throw new CerereInvalidaException(db.Luni.Any(x => x.Luna == l && x.Inchisa)
                ? $"Luna {l:MM.yyyy} e închisă; nu se mai calculează."
                : $"Luna {l:MM.yyyy} nu e pornită.");
        }
        return l;
    }

    /// <summary>Un calcul al lunii făcut în memorie, cu tot ce trebuie pentru D112.</summary>
    internal sealed record Rulare(DateSpital Date, ConversieMotor Conversie, List<Contract> Active, List<IntrareAngajat> Intrari,
        RezultatLuna Rezultat, List<ProblemaDto> Probleme);

    /// <summary>Verificările de date și calculul motorului, în memorie (nu verifică dacă luna e deschisă).</summary>
    internal Rulare Ruleaza(DateOnly luna)
    {
        var date = DateSpital.CitesteDin(db);
        var conversie = new ConversieMotor(date, luna, protectie);
        var active = conversie.ContracteActive.ToList();
        var nume = Nume();
        var probleme = new List<ProblemaCalcul>();
        var intrari = new List<IntrareAngajat>();
        foreach (var c in active)
        {
            var lipsuri = VerificaDate(c, luna);
            if (lipsuri.Count > 0)
            {
                probleme.AddRange(lipsuri.Select(m => new ProblemaCalcul(c.Marca, CalculLuna.Tipuri.Necalculat, m)));
                continue;
            }
            intrari.Add(conversie.Intrare(c));
        }
        foreach (var c in date.Contracte.Where(c => LuniSpital.ActivInLuna(c, luna) && c.ValoriLuna.All(v => v.Luna != luna)))
        {
            probleme.Add(new ProblemaCalcul(c.Marca, CalculLuna.Tipuri.Necalculat,
                $"Marca {c.Marca} e angajată în {luna:MM.yyyy}, dar nu are rândul lunii. Salvați din nou fișa angajatului."));
        }
        var rezultat = CalculLuna.Calculeaza(intrari, conversie.Parametri, conversie.CumulPeCnp);
        probleme.AddRange(rezultat.Probleme);
        probleme.AddRange(ProblemeD112(conversie, active, intrari, rezultat));
        foreach (var c in active.Where(c => string.IsNullOrWhiteSpace(c.NrCard)))
        {
            probleme.Add(new ProblemaCalcul(c.Marca, TipFaraCont, "Nu are cont bancar: salariul se plătește în numerar (pe card 0 lei)."));
        }
        var lista = probleme.OrderBy(p => p.Marca).ThenBy(p => p.Tip)
            .Select(p => new ProblemaDto(p.Marca, nume.GetValueOrDefault(p.Marca, ""), p.Tip, p.Mesaj, EsteGrava(p.Tip))).ToList();
        return new Rulare(date, conversie, active, intrari, rezultat, lista);
    }

    /// <summary>
    /// D112 a lunii din rezultatele calculului, cu regulile ANAF: o greșeală aici ar face ANAF să respingă declarația,
    /// deci oprește închiderea lunii (<see cref="ServiciuInchidere.ProblemeCareOpresc"/>).
    /// </summary>
    private static IEnumerable<ProblemaCalcul> ProblemeD112(ConversieMotor conversie, List<Contract> active, List<IntrareAngajat> intrari,
        RezultatLuna rezultat)
    {
        try
        {
            return Salarii.Calcul.D112.VerificareD112.ProblemeLuna(ContracteD112(conversie, active, intrari, rezultat), conversie.Parametri);
        }
        catch (InvalidOperationException e)
        {
            return [new ProblemaCalcul(0, Salarii.Calcul.D112.VerificareD112.TipProbleme, $"Declarația D112 nu s-a putut calcula: {e.Message}")];
        }
    }

    /// <summary>Datele D112 ale contractelor calculate (cele cu rezultat).</summary>
    internal static List<Salarii.Calcul.D112.ContractD112> ContracteD112(ConversieMotor conversie, List<Contract> active,
        List<IntrareAngajat> intrari, RezultatLuna rezultat)
    {
        var dupaMarca = rezultat.Rezultate.ToDictionary(r => r.Marca);
        var intrare = intrari.ToDictionary(i => i.Marca);
        return active.Where(c => dupaMarca.ContainsKey(c.Marca))
            .Select(c => conversie.ContractD112(c, intrare[c.Marca], dupaMarca[c.Marca]))
            .ToList();
    }

    /// <summary>
    /// Mărcile la care calculul de acum nu mai dă sumele păstrate la ultimul calcul al lunii (statul de plată). Într-o
    /// lună deschisă înseamnă date schimbate după calcul; într-una închisă nu ar trebui să existe. Declarațiile și
    /// documentele contabile trebuie să fie la fel cu statul de plată.
    /// </summary>
    internal List<long> MarciSchimbate(DateOnly l, Rulare rulare)
    {
        var marci = rulare.Date.Contracte.ToDictionary(c => c.Id, c => c.Marca);
        var pastrate = db.Rezultate.AsNoTracking().Where(r => r.Luna == l).AsEnumerable()
            .Where(r => marci.ContainsKey(r.ContractId))
            .ToDictionary(r => marci[r.ContractId], r => (r.VenitBrut, r.Cas, r.Cass, r.Impozit, r.DePlata));
        var acum = rulare.Rezultat.Rezultate.ToDictionary(r => r.Marca,
            r => (r.VenitBrut, r.Contributii.Cas, r.Contributii.Cass, r.Contributii.Impozit, r.Plata.DePlata));
        return pastrate.Keys.Union(acum.Keys).Order()
            .Where(m => !pastrate.TryGetValue(m, out var vechi) || !acum.TryGetValue(m, out var nou) || vechi != nou)
            .ToList();
    }

    public const string TipFaraCont = "Angajați fără cont bancar";

    /// <summary>
    /// Problemele „grave”: angajatul nu se calculează până nu se repară datele, iar luna nu se poate închide
    /// (<see cref="ServiciuInchidere.ProblemeCareOpresc"/> le cuprinde). Aceeași regulă pentru ecranul de calcul, statul de
    /// plată, D112 și închidere.
    /// </summary>
    public static readonly IReadOnlyList<string> TipuriGrave = [CalculLuna.Tipuri.Necalculat, CalculLuna.Tipuri.BazaLipsa];

    internal static bool EsteGrava(string tip) => TipuriGrave.Contains(tip);

    /// <summary>Câți angajați (mărci diferite) nu s-au putut calcula.</summary>
    internal static int Necalculati(IEnumerable<ProblemaDto> probleme) => probleme.Where(p => p.Grava).Select(p => p.Marca).Distinct().Count();

    /// <summary>Lipsurile care fac calculul unui angajat imposibil sau sigur greșit.</summary>
    private static List<string> VerificaDate(Contract c, DateOnly luna)
    {
        var lipsuri = new List<string>();
        var sfarsit = LuniSpital.Sfarsit(luna);
        if (c.Incadrari.Count == 0)
        {
            lipsuri.Add($"Marca {c.Marca} nu are încadrare (funcție, loc de muncă, regim de lucru).");
        }
        bool areSalariu = c.SalariiTarifare.Any(s => (s.ValabilDeLa ?? DateOnly.MinValue) <= sfarsit && (s.ValabilPanaLa ?? DateOnly.MaxValue) >= luna);
        if (!areSalariu && Vocabular.FelContract(c.TipContract) != FelContract.Garzi)
        {
            lipsuri.Add($"Marca {c.Marca} nu are salariu tarifar în {luna:MM.yyyy}. Completați-l în fișă (schimbare de încadrare).");
        }
        return lipsuri;
    }

    internal Dictionary<long, string> Nume()
    {
        var persoane = db.Persoane.AsNoTracking().Select(p => new { p.Id, p.Nume, p.Prenume }).ToDictionary(p => p.Id);
        return db.Contracte.AsNoTracking().Select(c => new { c.Marca, c.PersoanaId }).AsEnumerable()
            .ToDictionary(c => c.Marca, c => persoane.TryGetValue(c.PersoanaId, out var p) ? $"{p.Nume.Trim()} {p.Prenume.Trim()}" : "");
    }

    // ------------------------------------------------------------------ statul de plată

    private static RandStat Rand(long marca, string nume, string functie, RezultatLunaContract r)
    {
        using var json = JsonDocument.Parse(r.RezultatComplet);
        var e = json.RootElement;
        // O lună adusă din programul vechi are sumele sub numele vechi (auditul, D11).
        bool altaSursa = RezultatPastrat.DinAltaSursa(e);
        decimal V(params string[] cale)
        {
            if (altaSursa)
            {
                return cale.Length == 1 ? RezultatPastrat.Suma(e, cale[0]) : 0;
            }
            var x = e;
            foreach (var p in cale)
            {
                if (x.ValueKind != JsonValueKind.Object || !x.TryGetProperty(p, out x))
                {
                    return 0;
                }
            }
            return x.ValueKind == JsonValueKind.Number ? x.GetDecimal() : 0;
        }
        decimal sporVechime = V("SporVechime");
        decimal sporuri = V("Spor2") + V("SporCFP") + V("SporSuplimentar");
        decimal ore = V("SumaOreSuplimentare") + V("SumaNoapte") + V("ValoareOreDuble");
        decimal garzi = V("Garzi");
        decimal concediu = V("IndemnizatieCO") + V("ValoareEvenimente") + V("ValoareZileLibereCopii");
        decimal medicale = V("CMUnitate") + V("CMAsigurari") + V("CMAccident");
        decimal prime = V("Prime") + V("Premii") + V("Diferente") + V("Oug63Garzi") + V("Oug63Asistenti") + V("Oug63ZileRepaus");
        decimal alte = r.VenitBrut - r.SalariuBaza - sporVechime - sporuri - ore - garzi - concediu - medicale - prime;
        decimal dePlata = altaSursa ? RezultatPastrat.DePlata(r) : r.DePlata;
        // Reținerile pe feluri (ca pe fișa veche): avansul (și cel de concediu), popririle, sindicatul; restul la „alte”.
        decimal avans = V("Plata", "Avans") + V("Plata", "AvansConcediuOdihna");
        decimal popriri = V("Plata", "Popriri");
        decimal sindicat = V("Plata", "Sindicat");
        // O lună adusă din programul vechi fără venitul net nu are cum să arate sumele adăugate.
        decimal adaugate = altaSursa && r.VenitNet == 0 ? 0 : dePlata - (r.VenitNet - r.Impozit - r.TotalRetineri);
        return new RandStat(marca, nume, functie, V("SalariuTarifar"), r.ZileLucrate, r.SalariuBaza, sporVechime, sporuri, ore, garzi,
            concediu, medicale, prime, alte, r.VenitBrut, r.Cas, r.Cass, r.DeducerePersonala, r.Impozit, r.TotalRetineri,
            dePlata, r.SumaCard, r.RestPlata, r.VenitNet, r.BazaImpozit, avans, popriri, sindicat,
            r.TotalRetineri - avans - popriri - sindicat, adaugate);
    }

    private static RandStat Total(string titlu, List<RandStat> r) => new(0, titlu, "",
        r.Sum(x => x.SalariuTarifar), r.Sum(x => x.ZileLucrate), r.Sum(x => x.SalariuBaza), r.Sum(x => x.SporVechime), r.Sum(x => x.Sporuri),
        r.Sum(x => x.OreSuplimentare), r.Sum(x => x.Garzi), r.Sum(x => x.IndemnizatieConcediu), r.Sum(x => x.ConcediiMedicale),
        r.Sum(x => x.Prime), r.Sum(x => x.AlteVenituri), r.Sum(x => x.VenitBrut),
        r.Sum(x => x.Cas), r.Sum(x => x.Cass), r.Sum(x => x.DeducerePersonala), r.Sum(x => x.Impozit), r.Sum(x => x.Retineri),
        r.Sum(x => x.DePlata), r.Sum(x => x.Card), r.Sum(x => x.RestPlata), r.Sum(x => x.VenitNet), r.Sum(x => x.BazaImpozit),
        r.Sum(x => x.Avans), r.Sum(x => x.Popriri), r.Sum(x => x.Sindicat), r.Sum(x => x.AlteRetineri), r.Sum(x => x.SumeAdaugate));
}
