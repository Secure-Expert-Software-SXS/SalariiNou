namespace Salarii.Calcul;

/// <summary>
/// Pașii 15–20: sporul suplimentar, orele de noapte, suplimentare și duble, concediul de odihnă, evenimentele,
/// zilele libere pentru copii, primele și corecția concediului de odihnă cu media din istoric.
/// Sursa: fispers.scx.txt, <c>btnCalculPag.Click</c> ~9158–9457 și <c>setvaloaresalariupentrucoistoric</c> (~3012).
/// </summary>
public static partial class CalculSalariu
{
    /// <summary>FoxPro ~9158: spor suplimentar (Sp_15) și partea lui din concediul de odihnă (CoSpNoapte).</summary>
    private static void CalculeazaSporSuplimentar(Stare s)
    {
        var a = s.Intrare;
        decimal procent = a.ProcentSporSuplimentar;
        int zileLuc = s.Perioade.Sum(p => p.ZileLuc);
        decimal procentZileLucrate = zileLuc != 0 ? s.Perioade.Sum(p => p.ZileLucrate) / zileLuc : 0;

        // Pe sub-perioade: aceeași formulă indiferent de setarea 63; suma fixă se adaugă pe fiecare.
        foreach (var p in s.Perioade)
        {
            p.SporSuplimentar = Rotunjire.LaLeu(p.SalBazaRlz * procentZileLucrate * procent / 100) + a.SporSuplimentarFix;
        }

        decimal valoare;
        if (s.Setari.SporNoapteSiLaCO)
        {
            valoare = Rotunjire.LaLeu(s.SalariuBazaRealizabil * procentZileLucrate * procent / 100) + a.SporSuplimentarFix;
            // În FoxPro se folosesc variabilele m.SalBazaRlz, m.ZileLuc, m.OreLucrate rămase de la ultima
            // sub-perioadă; zilele libere pentru copii sunt adunate de două ori (ca acolo). Neverificat pe date:
            // în copie niciun angajat nu are spor suplimentar.
            var ultima = s.Perioade[^1];
            decimal baza = ultima.ZileLuc == 0
                ? 0
                : ultima.SalBazaRlz / ultima.ZileLuc * (ultima.ZileLucrate + s.ZileCO + s.ZileCE + 2 * s.ZileCoZLCS);
            if (s.ZileCO > 0)
            {
                s.CoSpNoapte = Rotunjire.LaLeu(baza * procent / 100) - Rotunjire.LaLeu(s.SalariuBaza * procent / 100);
            }
        }
        else
        {
            valoare = Rotunjire.LaLeu(s.SalariuBaza * procent / 100) + a.SporSuplimentarFix;
        }
        s.SporSuplimentar = s.ContractGarzi ? 0 : valoare;
    }

    /// <summary>
    /// FoxPro ~9182: orele de noapte, cu procentul din parlun.SPORNOAPTE. La contractul doar pentru gărzi nu se plătesc,
    /// nici pe perioade: programul vechi le punea 0 doar pe fișă, dar le aduna în venitul brut (auditul, I10).
    /// </summary>
    private static void CalculeazaOreNoapte(Stare s)
    {
        decimal oreReg = s.Intrare.OreRegimLucru;
        foreach (var p in s.Perioade)
        {
            decimal peOra = 0;
            if (p.ZileLuc != 0 && oreReg != 0)
            {
                decimal baza = s.Setari.BazaOreNoapte is { } e ? ValoareCamp(s, p, e, p.OreNoapte > 0 && !s.ContractGarzi) : p.SalBazaRlz;
                peOra = baza / p.ZileLuc / oreReg;
            }
            p.SumaNoapte = s.ContractGarzi ? 0 : Rotunjire.LaLeu(peOra * (s.Parametri.ProcentSporNoapte / 100) * p.OreNoapte);
        }
        s.SumaNoapte = s.ContractGarzi ? 0 : s.Perioade.Sum(p => p.SumaNoapte);
    }

    /// <summary>FoxPro ~9214: orele suplimentare, plătite cu 175%, 200% și 250%.</summary>
    private static void CalculeazaOreSuplimentare(Stare s)
    {
        decimal oreReg = s.Intrare.OreRegimLucru;
        foreach (var p in s.Perioade)
        {
            decimal ore = p.Ore150 + p.Ore200 + p.Ore300;
            decimal peOra = 0;
            // Nu se plătesc dacă toată luna e concediu fără plată.
            if (p.ZileLuc != 0 && oreReg != 0 && s.ZileLunaL != p.ZileFaraPlata)
            {
                // Setarea 64 = 1: în FoxPro m.SalBazaRlz rămas de la ultima sub-perioadă (bucla orelor de noapte).
                decimal baza = s.Setari.OreSuplimentareLaSalariuBaza ? s.Perioade[^1].SalBazaRlz : p.SalariuTarifar;
                if (s.Setari.BazaOreSuplimentare is { } e)
                {
                    baza = ValoareCamp(s, p, e, ore > 0 && !s.ContractGarzi);
                }
                peOra = baza / p.ZileLuc / oreReg;
            }
            if (s.ContractGarzi)
            {
                peOra = 0;
                ore = 0;
            }
            var procente = s.Parametri.OreSuplimentare;
            p.ValOre150 = Rotunjire.LaLeu(peOra * p.Ore150 * procente.Ore150 / 100);
            p.ValOre200 = Rotunjire.LaLeu(peOra * p.Ore200 * procente.Ore200 / 100);
            p.ValOre300 = Rotunjire.LaLeu(peOra * p.Ore300 * procente.Ore300 / 100);
            p.SumaOreSuplimentare = p.ValOre150 + p.ValOre200 + p.ValOre300;
            p.OreSuplimentare = ore;
        }
        if (!s.ContractGarzi)
        {
            s.Ore150 = s.Perioade.Sum(p => p.Ore150);
            s.Ore200 = s.Perioade.Sum(p => p.Ore200);
            s.Ore300 = s.Perioade.Sum(p => p.Ore300);
            s.ValoareOre150 = s.Perioade.Sum(p => p.ValOre150);
            s.ValoareOre200 = s.Perioade.Sum(p => p.ValOre200);
            s.ValoareOre300 = s.Perioade.Sum(p => p.ValOre300);
        }
    }

    /// <summary>
    /// FoxPro ~9281: orele duble (lucrate în zilele de repaus), cu procentul din setarea 128. La contractul doar pentru
    /// gărzi nu se plătesc, nici pe perioade (ca orele de noapte; auditul, I10).
    /// </summary>
    private static void CalculeazaOreDuble(Stare s)
    {
        decimal oreReg = s.Intrare.OreRegimLucru;
        decimal procent = s.Setari.ProcentOreDuble == 0 ? 100 : s.Setari.ProcentOreDuble;
        foreach (var p in s.Perioade)
        {
            decimal peOra = 0;
            if (p.ZileLuc != 0 && oreReg != 0)
            {
                decimal baza = p.SalBazaRlz;
                int zileBaza = p.ZileLuc;
                if (s.Setari.BazaOreDuble is { } e)
                {
                    // Doar pentru salariul de bază se împarte la zilele sub-perioadei; altfel la zilele lunii.
                    // (FoxPro mai avea o excepție scrisă de mână pentru marca 52 în decembrie 2020.)
                    zileBaza = e.NumeCamp.Trim() is "SalBazaRlz" or "SalBazaZL" ? p.ZileLuc : s.ZileLunaL;
                    baza = ValoareCamp(s, p, e, p.OreDuble > 0 && !s.ContractGarzi);
                }
                peOra = baza / zileBaza / oreReg;
            }
            decimal valoare = Rotunjire.LaLeu(peOra * p.OreDuble);
            p.ValDuble = s.ContractGarzi ? 0 : Rotunjire.LaLeu(valoare * procent / 100);
        }
        s.ValoareOreDuble = s.ContractGarzi ? 0 : s.Perioade.Sum(p => p.ValDuble);
    }

    /// <summary>
    /// FoxPro ~9330: concediul de odihnă din salariu: salariul de bază realizabil cu sporul de vechime, pe zi,
    /// înmulțit cu zilele plătite. Pe fișă suma se rotunjește o singură dată, la final.
    /// </summary>
    private static void CalculeazaConcediuOdihna(Stare s)
    {
        decimal procentVechime = s.ProcentVechime;
        decimal total = 0;
        foreach (var p in s.Perioade)
        {
            decimal valoare = 0;
            if (p.ZileLuc != 0)
            {
                decimal peZi = p.SalBazaRlz * (1 + procentVechime / 100) / p.ZileLuc;
                valoare = peZi * Math.Max(0, p.ZileCO - p.ZileCONeplatit);
                p.ValCONeplatit = Rotunjire.LaLeu(p.ValCONeplatit + peZi * Math.Max(0, p.ZileCONeplatit));
            }
            total += valoare;
            p.IndCO = Rotunjire.LaLeu(p.IndCO + valoare);
        }
        s.IndCO = Rotunjire.LaLeu(s.IndCO + total + s.Intrare.CoPlatit + s.CoSpNoapte);
    }

    /// <summary>FoxPro ~9357: concediul pentru evenimente, ca la concediul de odihnă, rotunjit pe sub-perioadă.</summary>
    private static void CalculeazaEvenimente(Stare s)
    {
        foreach (var p in s.Perioade)
        {
            if (p.ZileLuc != 0)
            {
                p.ValCE += Rotunjire.LaLeu(p.SalBazaRlz * (1 + s.ProcentVechime / 100) / p.ZileLuc * p.ZileCE);
            }
        }
    }

    /// <summary>
    /// FoxPro ~9376: zilele libere pentru copii (școala online): 75% din salariul de bază pe zi, plafonat la
    /// 75% din salariul mediu brut.
    /// </summary>
    private static void CalculeazaZileLibereCopii(Stare s)
    {
        foreach (var p in s.Perioade)
        {
            p.ValCoZLCS += Rotunjire.LaLeu(p.SalBazaRlz / s.ZileLunaL * p.ZileCoZLCS * s.Setari.ProcentZileLibereCopii / 100);
        }
        decimal total = s.Perioade.Sum(p => p.ValCoZLCS);
        decimal procentPlafon = s.Setari.ProcentPlafonZileLibereCopii;
        if (procentPlafon != 0 && s.Parametri.SalariuMediu != 0)
        {
            total = Math.Min(total, Rotunjire.LaLeu(s.Parametri.SalariuMediu * procentPlafon / 100));
        }
        s.ValoareZileLibereCopii = total;
    }

    /// <summary>FoxPro ~9426: primele din PrimeAng cu data în luna de calcul, plus Prima2 de pe fișă.</summary>
    private static void CalculeazaPrime(Stare s)
    {
        var luna = s.Luna.DeLa;
        decimal prime = s.Intrare.Prime
            .Where(p => p.Data is { } d && d.Year == luna.Year && d.Month == luna.Month)
            .Sum(p => p.Valoare);
        s.PrimeAngajat = prime;
        s.Prime = prime + s.Intrare.Prima2;
    }

    /// <summary>
    /// FoxPro ~3012: dacă media zilnică din ultimele 3 luni închise (salariu de bază + sporuri permanente, împărțit
    /// la zilele lucrate) dă un concediu de odihnă mai mare, se plătește media.
    /// Diferență față de programul vechi: se iau doar lunile dinaintea lunii de calcul (FoxPro lua ultimele 3 din
    /// tabel; la momentul calculului acelea erau tot lunile anterioare, dar la recalcularea unei luni vechi nu).
    /// </summary>
    private static void CorecteazaConcediuOdihnaDinIstoric(Stare s)
    {
        var a = s.Intrare;
        if (s.ZileCO + s.ZileCE == 0)
        {
            return;
        }
        decimal valoareNeplatita = s.Perioade.Sum(p => p.ValCONeplatit);
        int curenta = AnLuna(s.Luna.DeLa);
        var luni = a.Istoric
            .Select(l => (Rand: l, Cod: int.TryParse(l.Luna.Trim(), out var n) ? n : 0))
            .Where(x => x.Cod > 200704 && x.Cod < curenta)
            .OrderByDescending(x => x.Rand.Luna.Trim(), StringComparer.Ordinal)
            .Take(3)
            .ToList();
        decimal sume = 0, zile = 0;
        foreach (var (l, cod) in luni)
        {
            decimal sporuri = s.Parametri.SporuriPermanenteIstoric?.Invoke(a.Marca, cod / 100, cod % 100) ?? 0;
            sume += l.SalariuBaza + sporuri;
            zile += l.ZileLucrate;
        }
        if (zile == 0)
        {
            zile = 1;
        }
        decimal salariuZi = Rotunjire.LaLeu(sume / zile);
        decimal valoareIstoric = Rotunjire.LaLeu(salariuZi * s.ZileCO);
        if (valoareIstoric > s.IndCO + valoareNeplatita - a.CoPlatit)
        {
            s.IndCO = salariuZi * s.ZileCO + a.CoPlatit;
            foreach (var p in s.Perioade)
            {
                p.IndCO = salariuZi * p.ZileCO;
            }
            s.IndCODinIstoric = true;
        }
    }

    /// <summary>
    /// Valoarea câmpului numit într-o setare (78, 79, 80), pentru o sub-perioadă. În FoxPro numele era evaluat
    /// ca expresie (<c>&amp;</c>) pe cursorul cFisPers; aici se acceptă doar nume de câmpuri.
    /// Un câmp al fișei cu valoarea 0, cerut pentru o sumă (<paramref name="necesar"/>), se notează ca bază lipsă.
    /// </summary>
    private static decimal ValoareCamp(Stare s, Lucru p, ExpresieBaza e, bool necesar)
    {
        string nume = e.NumeCamp.Trim().ToUpperInvariant();
        switch (nume)
        {
            case "SALBAZARLZ" or "SALBAZAZL":
                return p.SalBazaRlz;
            case "SALBAZA":
                return p.SalBaza;
            case "SALTARIFAR":
                return p.SalariuTarifar;
        }
        if (!s.Intrare.CampuriFisa.TryGetValue(nume, out var v))
        {
            throw new NotSupportedException(
                $"O setare cere ca bază de calcul câmpul „{e.NumeCamp.Trim()}”, pe care noul program nu îl cunoaște.");
        }
        if (v == 0 && necesar)
        {
            s.BazeLipsa.Add(nume);
        }
        return v;
    }
}
