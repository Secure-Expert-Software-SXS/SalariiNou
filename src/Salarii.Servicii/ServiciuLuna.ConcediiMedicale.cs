using Microsoft.EntityFrameworkCore;
using Salarii.Calcul;
using Salarii.Domeniu;
using TipConcediuMedical = Salarii.Domeniu.TipConcediuMedical;
using TransaConcediuMedical = Salarii.Domeniu.TransaConcediuMedical;

namespace Salarii.Servicii;

/// <summary>
/// Certificatele de concediu medical (fereastra <c>fp_cm</c> din programul vechi). La introducere se stabilesc baza
/// de calcul (din veniturile ultimelor luni sau scrisă de mână), procentul și indemnizația pe zi; zilele și sumele pe
/// plătitori (unitate, buget, FAAMBP) se calculează la calculul lunii și se scriu atunci pe certificat.
/// </summary>
public sealed partial class ServiciuLuna
{
    /// <summary>
    /// Ce ar rezulta din certificat (baza, procentul, indemnizația pe zi), fără să se salveze nimic. Seria, numărul și
    /// datele cerute de felul concediului (CNP-ul copilului, codurile) nu schimbă sumele, deci nu se cer aici: ecranul
    /// arată calculul cât timp se completează certificatul.
    /// </summary>
    public CalculConcediuMedical CalculeazaConcediuMedical(long marca, long? id, ConcediuMedicalDate d)
    {
        var c = Contract(marca);
        return Pregateste(c, id is { } x ? Gaseste(c.CertificateMedicale, m => m.Id == x, "Certificatul") : null, d, doarCalcul: true).Calcul;
    }

    public LunaAngajat SalveazaConcediuMedical(long marca, long? id, ConcediuMedicalDate d)
    {
        var c = Contract(marca);
        var existent = id is { } x ? Gaseste(c.CertificateMedicale, m => m.Id == x, "Certificatul") : null;
        var p = Pregateste(c, existent, d);
        var k = p.Calcul;
        var luna = LuniSpital.PrimaZiDinLuna(d.DeLa);
        string cnpCopil = Cnp.Normalizeaza(d.CnpCopil);
        if (cnpCopil.Length > 0 && protectie is null)
        {
            throw new InvalidOperationException("Serviciul lunii are nevoie de cheia CNP pentru CNP-ul copilului.");
        }

        if (existent is null)
        {
            existent = new CertificatMedical();
            c.CertificateMedicale.Add(existent);
        }
        var m = existent;
        m.TipConcediuMedicalId = p.Tip.Id;
        m.CodIndemnizatie = p.Tip.CodIndemnizatie.Trim();
        m.LunaPlata = luna;
        m.DeLa = d.DeLa;
        m.PanaLa = d.PanaLa;
        m.PlataDeLa = luna;
        m.PlataPanaLa = LuniSpital.Sfarsit(luna);
        m.Seria = p.Seria;
        m.Numar = p.Numar;
        m.NrCertificat = long.TryParse(p.Numar, out var nr) ? nr : 0;
        m.DataCertificat = d.DataCertificat ?? d.DeLa;
        m.Initial = !k.Continuare;
        m.SerieInitial = k.SeriaInitial;
        m.NumarInitial = k.NumarInitial;
        m.DataInceputInitial = p.DinAfara ? d.DataInceputInitial : null;
        m.ZileInitiale = k.ZileAnterioare;
        m.CodDiagnostic = Text(d.CodDiagnostic);
        m.CodUrgenta = Text(d.CodUrgenta);
        m.CodBoalaContagioasa = Text(d.CodBoalaContagioasa);
        m.CnpCopilCriptat = cnpCopil.Length > 0 ? protectie!.Cripteaza(cnpCopil) : null;
        m.Urgenta = d.Urgenta;
        m.ItmDsp = d.ItmDsp;
        m.LocPrescriere = (int)d.LocPrescriere;
        m.PrescrisInAmbulatoriu = d.Ambulatoriu;
        m.PrescrisInSpital = d.Spitalizare;
        m.SectieSpital = d.Spitalizare ? Text(d.SectieSpital) : "";
        m.PrescrisPns = d.ProgramNationalSanatate;
        m.NrAvizMedicExpert = Text(d.NrAvizMedicExpert);
        m.NumeMedic = Text(d.NumeMedic);
        m.DiferentaLunaAnterioaraUnitate = d.DiferentaUnitate;
        m.DiferentaLunaAnterioaraAsigurari = d.DiferentaAsigurari;
        // Tipurile exceptate de lege de la neplata primei zile primesc motivul de la sine.
        m.MotivNeretinereZi1 = Vocabular.TextMotivPlataPrimaZi(
            d.MotivPlataPrimaZi == MotivPlataPrimaZi.NuEsteCazul && p.Tip.ScutitNeplataPrimaZi ? MotivPlataPrimaZi.ConcediuExclus : d.MotivPlataPrimaZi);
        m.NrZile = k.ZileCalendaristice;
        m.ZileLucratoare = k.ZileLucratoare;
        m.ProcentIndemnizatie = (int)Math.Round(k.Procent, MidpointRounding.AwayFromZero);
        m.MediaBrut = k.BazaCalcul;
        m.BazaCalcul = k.BazaCalcul;
        m.ZileBazaCalcul = k.ZileBazaCalcul;
        m.BazaScrisaDeMana = d.BazaCalcul is not null;
        m.NrTotalZile = k.ZileBazaCalcul;
        m.MedieZilnicaBaza = k.MedieZilnica;
        m.IndemnizatieZilnica = k.IndemnizatieZilnica;
        // Ce se calculează la calculul lunii se reface atunci.
        m.DataStartSume = null;
        m.DataSfarsitSume = null;
        m.ZileAngajator = m.ZileBuget = m.ZileFaambp = 0;
        m.SumaAngajator = m.SumaBuget = m.SumaFaambp = 0;
        db.SaveChanges();
        return Rezultat(c, luna);
    }

    public LunaAngajat StergeConcediuMedical(long marca, long id)
    {
        var c = Contract(marca);
        var m = Gaseste(c.CertificateMedicale, x => x.Id == id, "Certificatul");
        if (Continuarea(c, m) is { } urmator)
        {
            throw new CerereInvalidaException($"Certificatul are în continuare certificatul seria {urmator.Seria.Trim()} nr. {urmator.Numar.Trim()}; " +
                "ștergeți-l întâi pe acela.");
        }
        VerificaSiSterge(m.DeLa, m, db.CertificateMedicale, "Certificatul ține de o lună închisă și nu se mai șterge.");
        return Rezultat(c, LuniSpital.PrimaZiDinLuna(m.LunaPlata ?? m.DeLa ?? _luni.LunaDeLucru()));
    }

    // ------------------------------------------------------------------ verificări și calcul

    /// <param name="DinAfara">În continuarea unui certificat care nu e în program (datele celui inițial scrise de mână).</param>
    private sealed record PregatireConcediuMedical(TipConcediuMedical Tip, string Seria, string Numar, CalculConcediuMedical Calcul, bool DinAfara);

    private PregatireConcediuMedical Pregateste(Contract c, CertificatMedical? existent, ConcediuMedicalDate d, bool doarCalcul = false)
    {
        var v = new Validare();
        if (existent is not null)
        {
            VerificaModificabil(v, existent.DeLa, "Certificatul");
            if (Continuarea(c, existent) is { } urmator)
            {
                v.Adauga("id", $"Certificatul are în continuare certificatul seria {urmator.Seria.Trim()} nr. {urmator.Numar.Trim()}; " +
                    "modificați-l (sau ștergeți-l) întâi pe acela.");
            }
        }
        var tip = db.TipuriConcediuMedical.AsNoTracking().SingleOrDefault(t => t.Id == d.TipConcediuMedicalId);
        v.Verifica(tip is not null && (tip.Activ || existent?.TipConcediuMedicalId == tip.Id), "tipConcediuMedicalId",
            "Alegeți tipul concediului medical din listă.");
        string seria = Text(d.Seria).ToUpperInvariant(), numar = Text(d.Numar);
        if (!doarCalcul)
        {
            v.Verifica(seria.Length is > 0 and <= 7, "seria", "Scrieți seria certificatului (cel mult 7 caractere).");
            v.Verifica(numar.Length is > 0 and <= 10 && numar.All(char.IsAsciiDigit), "numar", "Scrieți numărul certificatului (cel mult 10 cifre).");
            if (seria.Length > 0 && numar.Length > 0)
            {
                var dublura = db.CertificateMedicale.AsNoTracking()
                    .Where(m => m.Id != (existent == null ? 0 : existent.Id) && m.Seria == seria && m.Numar == numar)
                    .Select(m => db.Contracte.Where(x => x.Id == m.ContractId).Select(x => x.Marca).FirstOrDefault()).FirstOrDefault();
                v.Verifica(dublura == 0, "numar", $"Certificatul seria {seria} nr. {numar} e deja introdus (marca {dublura}).");
            }
        }

        bool perioada = d.DeLa != default && d.PanaLa != default;
        v.Verifica(perioada, "deLa", "Scrieți perioada concediului medical.");
        if (perioada)
        {
            v.Verifica(d.DeLa <= d.PanaLa, "panaLa", "Data de sfârșit e înaintea celei de început.");
            v.Verifica(d.DeLa.Year == d.PanaLa.Year && d.DeLa.Month == d.PanaLa.Month, "panaLa",
                $"Un certificat cuprinde zile dintr-o singură lună. Pentru zilele din {LuniSpital.PrimaZiDinLuna(d.PanaLa):MM.yyyy} " +
                "introduceți certificatul în continuare.");
            VerificaLunaDeschisa(v, LuniSpital.PrimaZiDinLuna(d.DeLa), "deLa");
            VerificaInContract(v, c, d.DeLa, d.PanaLa, "deLa");
            VerificaSuprapuneri(v, c, d.DeLa, d.PanaLa, null, existent?.Id, "concediul medical");
        }

        // Datele cerute de felul concediului nu schimbă sumele: la calculul de dinainte nu se cer.
        if (tip is not null && !doarCalcul)
        {
            string categorie = tip.Categorie;
            if (categorie.Contains("CopilBolnav", StringComparison.Ordinal))
            {
                v.Verifica(Cnp.Verifica(d.CnpCopil) is null, "cnpCopil",
                    $"La îngrijirea copilului bolnav scrieți CNP-ul copilului. {Cnp.Verifica(d.CnpCopil)}".Trim());
            }
            v.Verifica(!categorie.Contains("Urgenta", StringComparison.Ordinal) || Text(d.CodUrgenta).Length > 0, "codUrgenta",
                "Scrieți codul de urgență medico-chirurgicală.");
            v.Verifica(!categorie.Contains("BoalaInfectoContagioasa", StringComparison.Ordinal) || Text(d.CodBoalaContagioasa).Length > 0,
                "codBoalaContagioasa", "Scrieți codul bolii infectocontagioase din grupa A.");
        }
        v.Verifica(doarCalcul || string.IsNullOrWhiteSpace(d.CnpCopil) || Cnp.Verifica(d.CnpCopil) is null, "cnpCopil",
            $"CNP-ul copilului: {Cnp.Verifica(d.CnpCopil)}");
        v.Verifica(!(d.Ambulatoriu && d.Spitalizare), "spitalizare", "Certificatul nu poate fi și din ambulatoriu, și din spitalizare.");
        foreach (var (suma, camp) in new[] { (d.DiferentaUnitate, "diferentaUnitate"), (d.DiferentaAsigurari, "diferentaAsigurari") })
        {
            v.Verifica(suma >= 0, camp, "Diferența pentru luna anterioară nu poate fi negativă (ANAF primește doar sume pozitive).");
            v.Verifica(Lei.SuntIntregi(suma), camp, Lei.MesajIntregi);
        }
        v.AruncaDacaAreProbleme();

        // Continuarea: un certificat al aceluiași contract care se termină în ziua dinainte.
        var anterior = Anterior(c, d.DeLa, existent?.Id);
        bool continuare = d.Continuare ?? (anterior is not null && Text(d.CodDiagnostic).Length > 0
            && anterior.CodDiagnostic.Trim() == Text(d.CodDiagnostic));
        // În continuarea unui certificat care nu e în program: datele celui inițial vin scrise de mână.
        bool cuInitialScris = d.SeriaInitial is not null || d.NumarInitial is not null || d.DataInceputInitial is not null;
        bool dinAfara = continuare && anterior is null && cuInitialScris;
        if (continuare && anterior is null && !dinAfara)
        {
            v.Adauga("continuare", $"Nu există în program niciun certificat care să se termine pe {d.DeLa.AddDays(-1):dd.MM.yyyy}. " +
                "Dacă certificatul anterior nu e în program (de la alt angajator sau de dinainte de acest program), alegeți " +
                "„Da, al unui certificat care nu e în program” și scrieți datele certificatului inițial.");
        }
        if (continuare && anterior is not null && cuInitialScris)
        {
            v.Adauga("continuare", $"Certificatul seria {anterior.Seria.Trim()} nr. {anterior.Numar.Trim()} din program se termină în ziua " +
                "dinainte: alegeți „Da” (în continuarea lui), fără datele certificatului inițial.");
        }
        string seriaAfara = Text(d.SeriaInitial).ToUpperInvariant(), numarAfara = Text(d.NumarInitial);
        if (dinAfara)
        {
            v.Verifica(seriaAfara.Length is > 0 and <= 7, "seriaInitial", "Scrieți seria certificatului inițial (cel mult 7 caractere).");
            v.Verifica(numarAfara.Length is > 0 and <= 10 && numarAfara.All(char.IsAsciiDigit), "numarInitial",
                "Scrieți numărul certificatului inițial (cel mult 10 cifre).");
            v.Verifica(d.DataInceputInitial is { } di && di < d.DeLa && di >= d.DeLa.AddYears(-2), "dataInceputInitial",
                "Scrieți prima zi a certificatului inițial: o dată dinaintea acestui certificat.");
            v.Verifica(!(seriaAfara == Text(d.Seria).ToUpperInvariant() && numarAfara == Text(d.Numar)), "numarInitial",
                "Certificatul inițial e altul decât acesta: scrieți seria și numărul certificatului inițial.");
        }
        var transe = db.TranseConcediuMedical.AsNoTracking().OrderBy(t => t.Id).ToList();
        var observatii = new List<string>();
        int zileAnterioare = 0;
        string seriaInitial = "", numarInitial = "";
        DateOnly dataCertificat = d.DataCertificat ?? d.DeLa;
        decimal baza;
        int zileBaza, luniIstoric = 0;
        bool dinIstoric = false;
        var lunaCm = LuniSpital.PrimaZiDinLuna(d.DeLa);
        if (continuare && anterior is not null)
        {
            // Zilele certificatelor anterioare, până la cel inițial (fiecare în zilele tipului lui). Dacă lanțul ajunge la
            // un certificat în continuarea unuia care nu e în program, se iau datele scrise pe el.
            var initial = anterior;
            CertificatMedical? dinAfaraLant = null;
            for (var x = anterior; x is not null;)
            {
                zileAnterioare += ZileCertificat(x, transe);
                initial = x;
                if (x.Initial)
                {
                    break;
                }
                var precedent = Anterior(c, x.DeLa!.Value, x.Id);
                if (precedent is null)
                {
                    zileAnterioare += x.ZileInitiale;
                    dinAfaraLant = x;
                }
                x = precedent;
            }
            if (dinAfaraLant is not null)
            {
                seriaInitial = dinAfaraLant.SerieInitial.Trim();
                numarInitial = dinAfaraLant.NumarInitial.Trim();
                dataCertificat = dinAfaraLant.DataInceputInitial ?? dinAfaraLant.DataCertificat ?? dinAfaraLant.DeLa ?? dataCertificat;
            }
            else
            {
                seriaInitial = initial.Seria.Trim();
                numarInitial = initial.Numar.Trim();
                dataCertificat = initial.DataCertificat ?? initial.DeLa ?? dataCertificat;
            }
            baza = anterior.BazaCalcul;
            zileBaza = anterior.ZileBazaCalcul;
            if ((d.BazaCalcul is { } b && b != baza) || (d.ZileBazaCalcul is { } z && z != zileBaza))
            {
                v.Adauga("bazaCalcul", $"La un certificat în continuare baza de calcul e cea a certificatului anterior " +
                    $"(seria {anterior.Seria.Trim()} nr. {anterior.Numar.Trim()}: {baza:0} lei, {zileBaza} zile).");
            }
        }
        else if (d.BazaCalcul is not null || d.ZileBazaCalcul is not null)
        {
            CertificatInitialDinAfara();
            baza = d.BazaCalcul ?? 0;
            zileBaza = d.ZileBazaCalcul ?? 0;
            v.Verifica(d.BazaCalcul is >= 0, "bazaCalcul", "Scrieți baza de calcul (suma veniturilor), împreună cu numărul de zile.");
            v.Verifica(d.ZileBazaCalcul is > 0 and <= 366, "zileBazaCalcul", "Scrieți numărul de zile al bazei de calcul (între 1 și 366).");
        }
        else
        {
            CertificatInitialDinAfara();
            if (dinAfara)
            {
                observatii.Add("La un certificat în continuare baza de calcul e cea a certificatului inițial. Dacă diferă de cea de " +
                    "mai jos, scrieți-o de mână (din certificatul inițial sau din adeverință).");
            }
            decimal? ParametruLa(string cod) => db.ParametriLegali.AsNoTracking()
                .Where(p => p.Cod == cod && p.ValabilDeLa <= lunaCm && (p.ValabilPanaLa == null || p.ValabilPanaLa >= lunaCm))
                .OrderByDescending(p => p.ValabilDeLa).Select(p => (decimal?)p.Valoare).FirstOrDefault();
            var salariuMinim = ParametruLa(CoduriParametri.SalariuMinim);
            var plafon = ParametruLa(CoduriParametri.ConcediuMedicalPlafonSalariiMinime) ?? 12;
            var istoric = db.Rezultate.AsNoTracking().Where(r => r.ContractId == c.Id && r.Luna < lunaCm).AsEnumerable()
                .Select(r => new LunaBazaConcediuMedical(r.Luna, r.ZileLucratoareLuna, r.ZileLucrate + r.ZileConcediuOdihna + r.ZileConcediuMedical, r.VenitBrut))
                .ToList();
            var calculata = IndemnizatieConcediuMedical.Baza(istoric, lunaCm, tip!.LuniBazaCalcul, salariuMinim ?? 0, plafon);
            baza = calculata.Baza;
            zileBaza = (int)Math.Round(calculata.Zile, MidpointRounding.AwayFromZero);
            luniIstoric = calculata.LuniGasite;
            dinIstoric = true;
            if (salariuMinim is null)
            {
                v.Adauga("deLa", $"Nu există salariul minim pentru {lunaCm:MM.yyyy}; completați parametrii legali.");
            }
            else if (zileBaza == 0)
            {
                v.Adauga("bazaCalcul", $"Marca {c.Marca} nu are venituri în program în cele {tip.LuniBazaCalcul} luni dinaintea concediului " +
                    $"({lunaCm.AddMonths(-tip.LuniBazaCalcul):MM.yyyy}–{lunaCm.AddMonths(-1):MM.yyyy}). Scrieți baza de calcul și numărul de " +
                    "zile (de exemplu din adeverința de la angajatorul anterior).");
            }
            else if (luniIstoric < tip.LuniBazaCalcul)
            {
                observatii.Add($"Baza e calculată din {luniIstoric} luni (din {tip.LuniBazaCalcul}): angajatul nu are venituri în program " +
                    "pentru toate lunile. Dacă a lucrat în altă parte, scrieți baza din adeverință.");
            }
        }
        v.AruncaDacaAreProbleme();

        int zileCalendaristice = d.PanaLa.DayNumber - d.DeLa.DayNumber + 1;
        int zileLucratoare = db.Calendar.Count(z => z.Data >= d.DeLa && z.Data <= d.PanaLa && z.Lucratoare);
        var transeTip = transe.Where(t => t.TipConcediuMedicalId == tip!.Id)
            .Select(t => new TransaProcentConcediuMedical(t.ZiDeLa, t.ZiPanaLa, t.Procent)).ToList();
        string cod = tip!.CodIndemnizatie.Trim();
        var grile = db.ProcenteConcediuMedical.AsNoTracking().Where(g => g.CodIndemnizatie == cod).AsEnumerable()
            .Select(g => new GrilaProcentConcediuMedical(g.ValabilDeLa, g.ValabilPanaLa, g.ZileDeLa, g.ZilePanaLa, g.Procent)).ToList();
        decimal procent = IndemnizatieConcediuMedical.Procent(transeTip, grile, dataCertificat, zileAnterioare, zileCalendaristice);
        var (medie, peZi) = IndemnizatieConcediuMedical.PeZi(baza, zileBaza, procent);
        if (procent == 0)
        {
            observatii.Add("Tipul acesta de concediu nu are procent de indemnizație: nu se plătește nimic.");
        }

        return new PregatireConcediuMedical(tip, seria, numar, new CalculConcediuMedical(continuare, seriaInitial, numarInitial,
            zileAnterioare, zileCalendaristice, zileLucratoare, baza, zileBaza, dinIstoric, luniIstoric, tip.LuniBazaCalcul, medie,
            procent * 100, peZi, observatii), dinAfara);

        // Zilele de la începutul certificatului inițial până în ziua dinaintea acestuia (certificatele în continuare se țin
        // lanț, fără pauze), în felul de zile al tipului.
        void CertificatInitialDinAfara()
        {
            if (!dinAfara || d.DataInceputInitial is not { } inceput)
            {
                return;
            }
            seriaInitial = seriaAfara;
            numarInitial = numarAfara;
            dataCertificat = inceput;
            bool calendaristice = transe.Where(t => t.TipConcediuMedicalId == tip!.Id).Any(t => t.TipZile.Trim().StartsWith('C'));
            zileAnterioare = ZileIntre(inceput, d.DeLa.AddDays(-1), calendaristice);
        }
    }

    /// <summary>Zilele dintre două date (inclusiv): calendaristice sau lucrătoare (din calendarul spitalului; în afara lui, luni–vineri).</summary>
    private int ZileIntre(DateOnly deLa, DateOnly panaLa, bool calendaristice)
    {
        if (panaLa < deLa)
        {
            return 0;
        }
        if (calendaristice)
        {
            return panaLa.DayNumber - deLa.DayNumber + 1;
        }
        var calendar = db.Calendar.AsNoTracking().Where(z => z.Data >= deLa && z.Data <= panaLa).ToDictionary(z => z.Data, z => z.Lucratoare);
        int zile = 0;
        for (var z = deLa; z <= panaLa; z = z.AddDays(1))
        {
            if (calendar.TryGetValue(z, out var lucratoare) ? lucratoare : z.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday))
            {
                zile++;
            }
        }
        return zile;
    }

    /// <summary>Certificatul aceluiași contract care se termină în ziua dinaintea datei date.</summary>
    private static CertificatMedical? Anterior(Contract c, DateOnly deLa, long? exceptId) =>
        c.CertificateMedicale.Where(m => m.Id != exceptId && m.PanaLa == deLa.AddDays(-1)).OrderByDescending(m => m.Id).FirstOrDefault();

    /// <summary>Certificatul în continuarea celui dat (începe a doua zi și nu e inițial).</summary>
    private static CertificatMedical? Continuarea(Contract c, CertificatMedical m) =>
        m.PanaLa is { } p ? c.CertificateMedicale.FirstOrDefault(x => x.Id != m.Id && !x.Initial && x.DeLa == p.AddDays(1)) : null;

    /// <summary>Zilele unui certificat, în felul de zile al tipului lui (calendaristice sau lucrătoare), ca la Zile_lc.</summary>
    private static int ZileCertificat(CertificatMedical m, List<TransaConcediuMedical> transe)
    {
        bool calendaristice = transe.Where(t => t.TipConcediuMedicalId == m.TipConcediuMedicalId)
            .Any(t => t.TipZile.Trim().StartsWith('C'));
        return calendaristice ? m.NrZile : m.ZileLucratoare;
    }

    private ConcediuMedicalDto ConcediuMedicalDto(Contract c, CertificatMedical m, Dictionary<long, string> tipuri, bool modificabil) => new(
        m.Id, m.TipConcediuMedicalId, m.TipConcediuMedicalId is { } t ? tipuri.GetValueOrDefault(t, "") : "", m.CodIndemnizatie.Trim(),
        m.Seria.Trim(), m.Numar.Trim(), m.DataCertificat, m.DeLa, m.PanaLa, !m.Initial, m.SerieInitial.Trim(), m.NumarInitial.Trim(),
        m.ZileInitiale, m.NrZile, m.ZileLucratoare, m.BazaCalcul, m.ZileBazaCalcul, m.MedieZilnicaBaza, m.ProcentIndemnizatie,
        m.IndemnizatieZilnica, m.CodDiagnostic.Trim(), m.CodUrgenta.Trim(), m.CodBoalaContagioasa.Trim(),
        m.CnpCopilCriptat is { Length: > 0 } cnp && protectie is not null ? protectie.Decripteaza(cnp) : "",
        Vocabular.MotivPlataPrimaZi(m.MotivNeretinereZi1), Enum.IsDefined((LocPrescriere)m.LocPrescriere) ? (LocPrescriere)m.LocPrescriere : LocPrescriere.Nespecificat,
        m.PrescrisInAmbulatoriu, m.PrescrisInSpital, m.SectieSpital.Trim(), m.PrescrisPns, m.NrAvizMedicExpert.Trim(), m.NumeMedic.Trim(),
        m.ItmDsp, m.Urgenta, m.ZileAngajator, m.SumaAngajator, m.ZileBuget, m.SumaBuget, m.ZileFaambp, m.SumaFaambp, modificabil,
        !m.Initial && m.DeLa is { } deLa && Anterior(c, deLa, m.Id) is null, m.DataInceputInitial,
        m.DiferentaLunaAnterioaraUnitate, m.DiferentaLunaAnterioaraAsigurari, m.BazaScrisaDeMana);

    private static string Text(string? s) => (s ?? "").Trim();
}
