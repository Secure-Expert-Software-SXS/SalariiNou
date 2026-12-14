namespace Salarii.Calcul;

/// <summary>
/// Gărzile (<c>garzi_normal</c>, ~1573), sumele din OUG 63/2023 (<c>calculsume_oug632023</c>, ~3890), norma de hrană
/// (~9472), venitul brut și penalizările (~9489–9592).
/// </summary>
public static partial class CalculSalariu
{
    private static void CalculeazaGarzi(Stare s)
    {
        var a = s.Intrare;
        var set = s.Setari;
        var ultima = s.Perioade[^1];
        decimal oreReg = a.OreRegimLucru;
        // În FoxPro: m.ZileLuc și m.Ore_CMFP rămase de la ultima sub-perioadă.
        bool neplatite = ultima.ZileLuc == 0 || oreReg == 0 || ultima.ZileFaraPlata == s.ZileLunaL;

        var calculate = new List<GardaCalculata>();
        foreach (var g in a.Garzi.Where(g => s.Luna.Contine(g.Data)))
        {
            var tip = s.Parametri.TipuriGarda.GetValueOrDefault(g.IdGarda);
            decimal procent = tip?.Procent ?? 0;
            var formula = tip?.Formula ?? new ExpresieBaza("SalTarifar");
            string oreBaza = tip?.OreBaza.Trim() ?? "NrMediuOreLucratoare";

            decimal oreLuna;
            if (oreBaza.StartsWith("NrMediuOreLucratoare", StringComparison.Ordinal))
            {
                oreLuna = s.Parametri.OreLunareGarda
                    .FirstOrDefault(o => Rotunjire.LaLeu(o.OrePeZi) == Rotunjire.LaLeu(oreReg))?.OreLuna ?? 0;
            }
            else
            {
                oreLuna = oreReg * s.ZileLunaL;
            }
            var sub = s.Perioade.FirstOrDefault(p => p.Perioada.Contine(g.Data)) ?? ultima;
            decimal baza = ValoareCamp(s, sub, formula, g.NrOre > 0 && !neplatite);
            decimal valoareCalculata = oreLuna != 0 ? Rotunjire.LaLeu(baza / oreLuna * g.NrOre * procent / 100) : 0;
            decimal valoare = valoareCalculata + g.ValoareSuplimentara;
            bool neplatitaPenalizare = set.GarziNeplatiteSuntOrePenalizare && set.GarziNeplatite.Contains(g.IdGarda);
            if (neplatite || neplatitaPenalizare)
            {
                valoare = 0;
            }
            if (!neplatitaPenalizare)
            {
                s.OreGarda += g.NrOre;
            }
            calculate.Add(new GardaCalculata(g.Data, g.IdGarda, g.NrOre, valoareCalculata, valoare));
        }

        foreach (var p in s.Perioade)
        {
            p.Garzi = s.Perioade.Count > 1
                ? calculate.Where(g => p.Perioada.Contine(g.Data)).Sum(g => g.Valoare)
                : calculate.Sum(g => g.Valoare);
        }
        decimal total = neplatite ? 0 : s.Perioade.Sum(p => p.Garzi);
        // CORECTAT față de FoxPro: acolo totalul se scria și peste valoarea primei sub-perioade, așa că la o schimbare
        // de salariu în lună gărzile de după schimbare intrau de două ori în venitul brut. Aici fiecare sub-perioadă
        // își păstrează gărzile ei (decizie Andrei, decembrie 2026).
        s.Garzi = total;
        s.GarziCalculate = calculate;
    }

    /// <summary>Sumele din OUG 63/2023 (în FoxPro: „OG 42 / 2023”) pentru personalul medical.</summary>
    private static void CalculeazaOug63(Stare s)
    {
        var a = s.Intrare;
        var set = s.Setari;
        var sume = set.SumeOug63;
        string tip = a.TipAngajatOug63.Trim();
        decimal zileLucrate = s.ZileLucrate + (set.Oug63ZileCOSuntLucrate ? s.ZileCO + s.ZileCE : 0);

        const string PrimariSpecialisti = "PersonalSpecialitateMedical_MediciPrimariSpecialisti";
        const string Rezidenti = "PersonalSpecialitateMedical_MediciRezidenti";
        const string Biologi = "PersonalSpecialitateMedical_BiologiChimistiBiochimisti";
        bool garzi = tip is PrimariSpecialisti or Rezidenti or Biologi;
        bool asistenti = tip == "PersonalSpecialitateMedical_AsistentiTehnicieni";
        bool zileDuble = asistenti || tip == "PersonalSpecialitateMedical_Altul";

        if (garzi && tip is PrimariSpecialisti or Biologi && set.Oug63GarziDoarPersonalUnitate && !a.AreAltContractInUnitate)
        {
            garzi = false;
        }
        if (garzi)
        {
            int linii = a.Garzi.Where(g => s.Luna.Contine(g.Data)).Sum(g => g.NrLiniiOug63);
            s.Oug63Garzi = tip switch
            {
                PrimariSpecialisti => linii == 1 ? sume.MediciPrimariSpecialisti1Garda : linii >= 2 ? sume.MediciPrimariSpecialisti2Garzi : 0,
                Rezidenti => linii == 1 ? sume.MediciRezidenti1Garda : linii >= 2 ? sume.MediciRezidenti2Garzi : 0,
                _ => linii >= 2 ? sume.Biologi2Garzi : 0,
            };
        }
        if (asistenti)
        {
            s.Oug63Asistenti = set.Oug63AsistentiProportional
                ? Rotunjire.LaLeu(sume.AsistentiTehnicieni * (zileLucrate / s.ZileLunaL))
                : sume.AsistentiTehnicieni;
        }
        decimal zileRepaos = s.Perioade.Sum(p => p.ZileRepaos);
        if (zileDuble && zileRepaos > 0)
        {
            s.Oug63ZileRepaus = Math.Max(0, Math.Min(zileRepaos * sume.AltPersonalPeZiRepaus, sume.AltPersonalMaxim));
        }
    }

    /// <summary>FoxPro ~9472: norma de hrană, proporțional cu zilele lucrate (sau valoarea introdusă manual).</summary>
    private static void CalculeazaNormaHrana(Stare s)
    {
        var a = s.Intrare;
        if (a.FaraBonuri)
        {
            s.NormaHrana = 0;
            return;
        }
        s.NormaHrana = a.NormaHranaManuala
            ? a.NormaHrana
            : Rotunjire.LaLeu(s.Setari.NormaHranaLunara * s.ZileLucrate / s.ZileLunaL);
    }

    /// <summary>
    /// FoxPro ~9489: venitul brut se adună pe sub-perioade; prima sub-perioadă primește și sumele care există doar
    /// pe fișă (concediul de odihnă, premii, prime, concedii medicale, OUG 63, suma fixă SumCmp1802). Apoi se scad
    /// penalizările și se adaugă norma de hrană (setarea 131). Programul vechi aduna suma fixă pe fiecare sub-perioadă,
    /// deci de două ori la o schimbare de salariu în lună (ca gărzile; auditul, I7).
    /// </summary>
    private static void CalculeazaVenitBrut(Stare s)
    {
        var a = s.Intrare;
        for (int i = 0; i < s.Perioade.Count; i++)
        {
            var p = s.Perioade[i];
            bool prima = i == 0;
            p.VenitBrut1 = p.SalBaza + p.SumaOreSuplimentare + p.SumaNoapte + p.ValDuble + p.SporVechime
                + p.SporCFP + p.SporSuplimentar + p.Spor2 + p.ValCE + p.ValCoZLCS + p.Garzi
                + (prima ? a.SumCmp1802 + a.Premii + a.Diferente + s.IndCO + s.PrimeAngajat + s.Oug63Garzi + s.Oug63Asistenti + s.Oug63ZileRepaus : 0);
            p.VenitBrut = p.VenitBrut1 + (prima ? s.CM.Unitate + s.CM.Asigurari + s.CM.Accident : 0);
        }

        // Penalizări (FoxPro ~9526): pe ora lucrată, din venitul fără ore suplimentare și de noapte.
        decimal orePen = s.Perioade.Sum(p => p.OrePen);
        bool umf = orePen != 0 && a.FunctieUmf;
        decimal oreReg = (umf && !a.Salariu8Ore ? 2 : 1) * a.OreRegimLucru;
        decimal penalizare = 0;
        foreach (var p in s.Perioade)
        {
            p.SumaPen = 0;
            if (p.ZileLucrate != 0 && oreReg != 0)
            {
                decimal suma = (p.VenitBrut1 - p.SumaOreSuplimentare - p.SumaNoapte)
                    / (p.ZileLucrate + p.ZileCO + p.ZileCE + p.ZileCoZLCS) / oreReg * p.OrePen;
                penalizare += suma;
                p.SumaPen = Rotunjire.LaLeu(suma);
            }
        }
        penalizare = Rotunjire.LaLeu(penalizare);

        decimal venitBrut = Math.Max(0, Math.Max(0, s.Perioade.Sum(p => p.VenitBrut)) - penalizare);
        decimal venitBrut1 = Math.Max(0, Math.Max(0, s.Perioade.Sum(p => p.VenitBrut1)) - penalizare);
        decimal bazaCam = venitBrut1 + s.CM.Unitate;
        if (s.Setari.NormaHranaInVenitBrut)
        {
            venitBrut1 += s.NormaHrana;
            venitBrut += s.NormaHrana;
        }
        if (s.Setari.NormaHranaInBazaCam)
        {
            bazaCam += s.NormaHrana;
        }
        s.OrePenalizare = orePen;
        s.SumaPenalizare = penalizare;
        s.VenitBrut1 = venitBrut1;
        s.VenitBrut = venitBrut;
        s.BazaCam = bazaCam;
    }
}
