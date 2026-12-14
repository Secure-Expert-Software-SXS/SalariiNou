namespace Salarii.Calcul;

/// <summary>
/// Concediile medicale: împărțirea zilelor și a sumelor între unitate și asigurări (<c>concediimedicale</c>, ~606)
/// și reducerea timpului de lucru cu 1/4, codul 10 (<c>calcul_cm_cod_10</c>, ~2009).
/// Indemnizația pe zi (CUANT_INDE) vine din certificat: se calculează la introducerea lui, nu aici.
/// </summary>
public static partial class CalculSalariu
{
    /// <summary>Un rând din cursorul cConcMed / crsConcMAngCod10.</summary>
    private sealed class RandCM(ConcediuMedical cm)
    {
        public ConcediuMedical Certificat { get; } = cm;
        public bool Cod10 => Certificat.CodIndemnizatie.Trim() == "10";
        public DateOnly DataStartSume { get; set; }
        public int ZileAnterioare { get; set; }
        public int ZileAsigurari { get; set; }
        public int ZileUnitate { get; set; }
        public decimal ValoareAsigurari { get; set; }
        public decimal ValoareUnitate { get; set; }
        public int ZileIndAng { get; set; }
        public decimal SumaIndAng { get; set; }
        public int ZileIndBug { get; set; }
        public decimal SumaIndBug { get; set; }
        public int ZileIndFas { get; set; }
        public decimal SumaIndFas { get; set; }
        public decimal SalariuBazaCm { get; set; }

        public RezultatConcediuMedical CaRezultat() => new()
        {
            IdCertificat = Certificat.IdCertificat,
            TipId = Certificat.TipId,
            CodIndemnizatie = Certificat.CodIndemnizatie.Trim(),
            DataStartSume = DataStartSume,
            ZileAnterioare = ZileAnterioare,
            ZileAsigurari = ZileAsigurari,
            ZileUnitate = ZileUnitate,
            ValoareAsigurari = ValoareAsigurari,
            ValoareUnitate = ValoareUnitate,
            ZileIndemnizatieAngajator = ZileIndAng,
            SumaIndemnizatieAngajator = SumaIndAng,
            ZileIndemnizatieBuget = ZileIndBug,
            SumaIndemnizatieBuget = SumaIndBug,
            ZileIndemnizatieFaambp = ZileIndFas,
            SumaIndemnizatieFaambp = SumaIndFas,
            DiferentaUnitate = Certificat.DiferentaUnitate,
            DiferentaAsigurari = Certificat.DiferentaAsigurari,
        };
    }

    private static void CalculeazaConcediiMedicale(Stare s)
    {
        var a = s.Intrare;
        var set = s.Setari;
        var luna = s.Luna;
        // Setările 156–157: în perioada dată prima zi a certificatelor inițiale nu se plătește.
        bool neplataZi1 = set.NeplataZi1DeLa is { } nd && set.NeplataZi1PanaLa is { } np
            && AnLuna(luna.DeLa) >= AnLuna(nd) && AnLuna(luna.DeLa) <= AnLuna(np);

        var randuri = a.ConcediiMedicaleDePlata
            .Select((c, i) => (c, i))
            .OrderBy(x => x.c.DeLa ?? DateOnly.MinValue).ThenBy(x => x.i)
            .Select(x => new RandCM(x.c))
            .ToList();
        foreach (var r in randuri)
        {
            var c = r.Certificat;
            if (c.DeLa is not { } deLa || c.PanaLa is not { } panaLa)
            {
                throw new DateInvalideException(a.Marca, "concediu medical fără perioadă completă.");
            }
            if (neplataZi1)
            {
                // Tipurile exceptate de lege (07, 08, 15) își plătesc prima zi și fără motiv ales pe certificat.
                bool scutit = s.Parametri.TipuriConcediiMedicale.GetValueOrDefault(c.TipId)?.ScutitNeplataPrimaZi == true;
                r.DataStartSume = string.IsNullOrWhiteSpace(c.MotivNeretinereZi1) && c.Initial && !scutit ? deLa.AddDays(1) : deLa;
            }
            else
            {
                // Altfel programul vechi folosește data salvată la calculul anterior (gol = începutul certificatului).
                r.DataStartSume = c.DataStartSume ?? deLa;
            }
            CalculeazaZileConcediuMedical(s, r, panaLa);
        }

        // FoxPro ~771: pe fișă, fără tipul 6 și fără codul 10.
        var deAdunat = randuri.Where(r => r.Certificat.TipId != 6 && !r.Cod10).ToList();
        s.CM = new SumeCM
        {
            ZileUnitate = deAdunat.Sum(r => r.ZileUnitate),
            ZileAsigurari = deAdunat.Sum(r => r.ZileAsigurari - r.ZileIndFas),
            ZileAccident = deAdunat.Sum(r => r.ZileIndFas),
            Unitate = deAdunat.Sum(r => r.ValoareUnitate) + a.DiferentaCMUnitate,
            Asigurari = deAdunat.Sum(r => r.ValoareAsigurari - r.SumaIndFas) + a.DiferentaCMAsigurari,
            Accident = deAdunat.Sum(r => r.SumaIndFas),
        };
        s.CM = s.CM with { ZilePlatite = s.CM.ZileUnitate + s.CM.ZileAsigurari + s.CM.ZileAccident };
        s.RanduriCM = randuri;
    }

    /// <summary>FoxPro ~690: zilele din lună ale unui certificat, pe plătitor, după transele din CONFCM.</summary>
    private static void CalculeazaZileConcediuMedical(Stare s, RandCM r, DateOnly panaLa)
    {
        var c = r.Certificat;
        var luna = s.Luna;
        var transe = s.Parametri.ConfigurareConcediiMedicale.Where(t => t.TipId == c.TipId).ToList();
        bool lucratoare = transe.Count > 0 && PrimaLitera(transe[0].TipZile) == 'L';

        var deLa = r.DataStartSume;
        var start = DataExtensii.Max(deLa, luna.DeLa);
        var sfarsit = DataExtensii.Min(panaLa, luna.PanaLa);

        // Zilele deja trecute ale certificatului (continuare + zilele din lunile anterioare).
        int zileAnterioare = c.Initial ? 0 : c.ZileInitiale;
        if (start > deLa)
        {
            var anterior = new Perioada(deLa, luna.DeLa.AddDays(-1));
            zileAnterioare += lucratoare ? anterior.ZileLucratoare(s.Calendar) : Math.Max(anterior.PanaLa.DayNumber - anterior.DeLa.DayNumber + 1, 0);
        }
        r.ZileAnterioare = zileAnterioare;

        // Ziua se numără la plătitor doar dacă certificatul începe în aceeași lună în care se plătește (XDE_LA).
        bool numaraZile = c.XDeLa is { } x && x.Month == deLa.Month;
        decimal valoareA = 0, valoareS = 0;
        int ziuaCertificat = -1;
        for (var zi = start; zi <= sfarsit; zi = zi.AddDays(1))
        {
            bool zilucratoare = s.Calendar.EsteZiLucratoare(zi);
            if (lucratoare && !zilucratoare)
            {
                continue;
            }
            ziuaCertificat++;
            int nr = zileAnterioare + ziuaCertificat;
            var transa = transe.FirstOrDefault(t => nr >= t.ZiDeLa && nr <= t.ZiPanaLa);
            char platitor = transa is null ? 'A' : PrimaLitera(transa.PlatitDe);
            if (!zilucratoare)
            {
                continue;
            }
            decimal peZi = Math.Round(c.IndemnizatieZilnica, 8, MidpointRounding.AwayFromZero);
            if (platitor == 'A')
            {
                r.ZileAsigurari += numaraZile ? 1 : 0;
                valoareA += peZi;
            }
            else
            {
                r.ZileUnitate += numaraZile ? 1 : 0;
                valoareS += peZi;
            }
        }
        // Diferența pentru luna anterioară, scrisă pe certificat, se plătește cu el: intră în suma fiecărui plătitor, deci în
        // contribuții (CAS, CASS după codul certificatului), în totalurile lunii și în D112 (auditul, I17).
        r.ValoareAsigurari = Rotunjire.LaLeu(valoareA) + c.DiferentaAsigurari;
        r.ValoareUnitate = Rotunjire.LaLeu(valoareS) + c.DiferentaUnitate;

        var tip = s.Parametri.TipuriConcediiMedicale.GetValueOrDefault(c.TipId) ?? new TipConcediuMedical(false, false);
        r.ZileIndAng = r.ZileUnitate;
        r.SumaIndAng = r.ValoareUnitate;
        if (tip.Bass)
        {
            r.ZileIndBug = r.ZileAsigurari;
            r.SumaIndBug = r.ValoareAsigurari;
        }
        if (tip.Faambp)
        {
            r.ZileIndFas = r.ZileAsigurari;
            r.SumaIndFas = r.ValoareAsigurari;
        }
        if (r.Cod10)
        {
            r.ZileIndAng = r.ZileIndBug = r.ZileIndFas = 0;
            r.SumaIndAng = r.SumaIndBug = r.SumaIndFas = 0;
        }
    }

    private static char PrimaLitera(string text) => char.ToUpperInvariant(text.Trim().FirstOrDefault(' '));

    /// <summary>
    /// FoxPro ~2009, codul 10 (reducerea timpului de lucru cu 1/4): în zilele certificatului se plătesc 3/4 din
    /// salariul de bază, iar 1/4 e indemnizație (cel mult 25% din media zilnică a bazei de calcul).
    /// Neverificat pe date: în copie nu există certificate cu codul 10.
    /// </summary>
    private static void CalculeazaConcediuMedicalCod10(Stare s)
    {
        if (!s.Cod10)
        {
            return;
        }
        var a = s.Intrare;
        const decimal procent = 25;
        var randuri = s.RanduriCM.Where(r => r.Certificat.TipId != 6).ToList();
        var valoareCm = randuri.ToDictionary(r => r, r =>
            Rotunjire.LaLeu(r.Certificat.MedieZilnicaBaza * procent / 100 * (r.ZileAsigurari + r.ZileUnitate)));
        var cod10 = randuri.Where(r => r.Cod10).ToList();

        decimal per25 = 0; // în FoxPro rămâne de la iterația anterioară și se adună chiar dacă perioada nu se suprapune
        foreach (var p in s.Perioade)
        {
            int zileCm = 0;
            decimal salariu75 = 0;
            int zileSalariu = p.Perioada.ZileLucratoare(s.Calendar);
            decimal salariuZi = zileSalariu > 0 ? p.SalBazaRlz / zileSalariu : 0;
            foreach (var r in cod10)
            {
                var deLa = DataExtensii.Max(p.Perioada.DeLa, r.Certificat.DeLa!.Value);
                var panaLa = DataExtensii.Min(p.Perioada.PanaLa, r.Certificat.PanaLa!.Value);
                int zile = deLa <= panaLa ? new Perioada(deLa, panaLa).ZileLucratoare(s.Calendar) : 0;
                if (zile > 0)
                {
                    zileCm += zile;
                    decimal perioada = Rotunjire.LaLeu(salariuZi * zile);
                    per25 = Rotunjire.LaLeu(salariuZi * zile * procent / 100);
                    salariu75 += perioada - per25;
                }
                r.SalariuBazaCm += per25;
                r.ZileIndBug += zile;
            }
            decimal zileLucrate = Math.Max(p.ZileLucrate - zileCm, 0);
            p.SalBaza = Rotunjire.LaLeu(salariuZi * zileLucrate + salariu75);
        }
        // Doar certificatele cu codul 10. Programul vechi (Replace All, fără condiție) dădea și celorlalte certificate din lună
        // Min(valoare, 0) = 0 la buget, deci suma lor de recuperat de la casa de sănătate se pierdea (auditul, I12).
        foreach (var r in cod10)
        {
            r.SumaIndBug = Math.Min(valoareCm[r], r.SalariuBazaCm);
        }

        s.Spor2 = s.Perioade.Sum(p => p.Spor2);
        var cm = new SumeCM
        {
            ZileUnitate = randuri.Sum(r => r.ZileIndAng),
            ZileAsigurari = randuri.Sum(r => r.ZileIndBug),
            ZileAccident = randuri.Sum(r => r.ZileIndFas),
            Unitate = randuri.Sum(r => r.SumaIndAng) + a.DiferentaCMUnitate,
            Asigurari = randuri.Sum(r => r.SumaIndBug) + a.DiferentaCMAsigurari,
            Accident = randuri.Sum(r => r.SumaIndFas),
            ZileCod10 = cod10.Sum(r => r.ZileIndAng + r.ZileIndBug + r.ZileIndFas),
        };
        // Ca în FoxPro: la zilele plătite se adună suma de accident de muncă, nu zilele.
        s.CM = cm with { ZilePlatite = cm.ZileUnitate + cm.ZileAsigurari + (int)cm.Accident };
    }

    /// <summary>Sumele de concediu medical de pe fișă (și de pe prima sub-perioadă).</summary>
    private sealed record SumeCM
    {
        public int ZileUnitate { get; init; }      // OreCMSoc
        public int ZileAsigurari { get; init; }    // OreCmAsig
        public int ZileAccident { get; init; }     // ZileCmAcc
        public int ZilePlatite { get; init; }      // OreCM
        public decimal Unitate { get; init; }      // CmSoc
        public decimal Asigurari { get; init; }    // CmAsig
        public decimal Accident { get; init; }     // CmAcc
        public int ZileCod10 { get; init; }        // ZiCm_Cod10
    }
}
