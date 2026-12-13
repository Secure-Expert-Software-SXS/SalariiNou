namespace Salarii.Calcul;

/// <summary>
/// Reținerile lunii, restul de plată și suma pe card (FoxPro ~10187–10270), salariul de încadrare (~10286), verificarea
/// salariului minim (~10310), ajutorul de deces (~10370) și bursa medicilor rezidenți (<c>calcul_bursa_rezident</c>
/// ~2135).
/// </summary>
public static partial class CalculSalariu
{
    private static void CalculeazaPlata(Stare s)
    {
        var a = s.Intrare;
        var set = s.Setari;
        var c = s.Contributii;

        // Reținerile valorizate în bucla contribuțiilor (ultima trecere). Ca în FoxPro (LEFT JOIN cu nomenclatorul),
        // o reținere poate fi și avans, și avans de concediu, și atunci se numără la amândouă.
        var retineri = c.Retineri;
        var dupaId = a.Retineri.GroupBy(r => r.Id).ToDictionary(g => g.Key, g => g.First());
        RetinereAngajat? Nomenclator(RetinereCalculata r) => dupaId.GetValueOrDefault(r.Id);
        bool EsteAvans(RetinereCalculata r) => Nomenclator(r)?.Avans == true;
        bool EsteAvansCO(RetinereCalculata r) => Nomenclator(r)?.AvansConcediu == true;

        decimal avans = retineri.Where(EsteAvans).Sum(r => r.Valoare);
        decimal avansCO = retineri.Where(EsteAvansCO).Sum(r => r.Valoare);
        decimal alte = retineri.Where(r => !EsteAvans(r) && !EsteAvansCO(r)).Sum(r => r.Valoare);
        decimal sindicat = c.Sindicat;
        // FoxPro ~10197: în „Rețineri” intră și sindicatul și impozitele pe tichete și pe norma de hrană.
        decimal totalRetineri = alte + avans + avansCO + sindicat + c.ImpozitBonuri + a.ImpozitBonuriSuplimentar
            + c.ImpozitNormaHranaTotal;

        decimal salariuNetReal = c.SalariuNetReal;
        if (salariuNetReal <= 0)
        {
            // Fără salariu net nu se reține nimic în luna asta.
            sindicat = 0;
            avans = 0;
            avansCO = 0;
            totalRetineri = 0;
            retineri = retineri.Select(r => r with { Valoare = 0 }).ToList();
        }

        // Defalcarea afișată pe fișă (~10218): chirii, garanții, popriri, comision CEC, alte rețineri.
        decimal PeTip(string tip) => retineri
            .Where(r => !EsteAvans(r) && !EsteAvansCO(r)
                        && (Nomenclator(r)?.Tip ?? "").Trim().ToUpperInvariant().StartsWith(tip, StringComparison.Ordinal))
            .Sum(r => r.Valoare);
        // FoxPro ~10115: _valsalnet = baza de impozit (înainte de scutire) − impozit + deducere + concedii medicale.
        bool areNet = c.BazaImpozitInainteDeScutire - c.Impozit + c.DeducerePersonala
            + s.CM.Unitate + s.CM.Asigurari + s.CM.Accident > 0;
        decimal chirii = areNet ? PeTip("CHIRII") : 0;
        decimal garantii = areNet ? PeTip("GARANTII") : 0;
        decimal popriri = areNet ? PeTip("POPRIRI") : 0;
        decimal comisionCec = areNet ? PeTip("COMISION CEC") : 0;
        decimal alteRetineri = areNet
            ? retineri.Where(r => !EsteAvans(r) && !EsteAvansCO(r)).Sum(r => r.Valoare) - chirii - garantii - popriri - comisionCec
            : 0;

        // ~10215: de plată = venit net − impozit − rețineri + diferențe de net (Spor21), plus norma de hrană dacă nu e
        // inclusă în venitul brut (setarea 131).
        decimal dePlata = c.VenitNet - c.Impozit - totalRetineri + a.DiferenteNet
            + (set.NormaHranaInVenitBrut ? 0 : s.NormaHrana);

        // ~10245: suma pe card. Cu setarea 102 se recalculează mereu; altfel se păstrează o sumă introdusă manual.
        decimal sumaCard = set.SumaCardEgalaCuDePlata ? 0 : a.SumaCard;
        if (a.AreCard)
        {
            if (sumaCard == 0)
            {
                sumaCard = dePlata;
            }
        }
        else
        {
            sumaCard = 0;
        }

        decimal bursa = BursaRezident(s);
        s.Plata = new RezultatPlata
        {
            Retineri = retineri,
            Avans = avans,
            AvansConcediuOdihna = avansCO,
            Sindicat = sindicat,
            TotalRetineri = totalRetineri,
            Chirii = chirii,
            Garantii = garantii,
            Popriri = popriri,
            ComisionCec = comisionCec,
            AlteRetineri = alteRetineri,
            DePlata = dePlata,
            SumaCard = sumaCard,
            RestPlata = dePlata - sumaCard,
            SalariuIncadrare = SalariuIncadrare(s),
            AjutorDeces = a.AjutorDeces,
            BursaCalculata = bursa,
            Bursa = bursa + a.DiferenteBursa,
            Avertismente = Avertismente(s),
        };
        if (a.AjutorDeces != 0)
        {
            s.Activ = true;
        }
    }

    /// <summary>
    /// FoxPro ~10286: salariul tarifar adus la norma întreagă (ore pe zi ale normei / ore pe zi ale angajatului), dacă
    /// regimul de lucru cere asta (RegLuc.SalIntDubl); altfel salariul tarifar.
    /// </summary>
    private static decimal SalariuIncadrare(Stare s)
    {
        var a = s.Intrare;
        decimal tarifar = SalariuTarifarFisa(a, s.Luna, s.Perioade.Count, s.Neangajat, s.SalariuTarifar);
        if (a.OreRegimLucru == 0)
        {
            return 0;
        }
        return a.SalariuIntregLaTimpPartial
            ? Rotunjire.LaLeu(a.OreNormaZi / a.OreRegimLucru * tarifar)
            : Rotunjire.LaLeu(tarifar);
    }

    /// <summary>
    /// FoxPro ~10310: salariul de încadrare sub salariul minim (doar un avertisment, calculul continuă). Nu se dă la un
    /// contract doar pentru gărzi: acolo „salariul” e baza gărzilor (salariul din martie 2018), nu un salariu lunar, deci
    /// comparația cu salariul minim nu are sens (programul vechi o făcea; aici avertismentul oprește închiderea lunii).
    /// </summary>
    private static List<string> Avertismente(Stare s)
    {
        var a = s.Intrare;
        var fisc = s.Parametri.Fiscal;
        var lista = new List<string>();
        if (a.TipContract.Contains("GARZI", StringComparison.Ordinal))
        {
            return lista;
        }
        bool studiiSuperioare = s.Parametri.Luna >= new DateOnly(2019, 1, 1) && a.SalariuMinimStudiiSuperioare;
        decimal salariuMinim = studiiSuperioare ? fisc.SalariuMinimStudiiSuperioare : fisc.SalariuMinim;
        decimal incadrare = SalariuTarifarFisa(a, s.Luna, s.Perioade.Count, s.Neangajat, s.SalariuTarifar)
            * (a.Salariu8Ore ? 1 : 2);
        int zileFaraPlata = s.Perioade.Sum(p => p.ZileFaraPlata);
        if (s.Activ && zileFaraPlata != s.ZileLunaL && incadrare < salariuMinim)
        {
            string motiv = studiiSuperioare ? " – persoană cu vechime peste 1 an și cu studii superioare" : "";
            lista.Add($"Salariul de încadrare al angajatului ({incadrare:0}) este sub nivelul salariului minim pe economie ({salariuMinim:0}){motiv}.");
        }
        return lista;
    }

    /// <summary>
    /// FoxPro <c>calcul_bursa_rezident</c> (~2135): bursa pentru medicii rezidenți, dacă venitul brut fără gărzi nu
    /// depășește plafonul; proporțional cu zilele lucrate. Valoarea și plafonul vin din tipul bursei sau, dacă tipul
    /// folosește valorile prestabilite, din setările 103 și 104.
    /// </summary>
    private static decimal BursaRezident(Stare s)
    {
        if (s.Intrare.Bursa is not { } bursa)
        {
            return 0;
        }
        var set = s.Setari;
        decimal valoare = set.ValoareBursaRezident;
        decimal plafon = set.PlafonBursaRezident;
        if (!bursa.ValoriPrestabilite)
        {
            valoare = bursa.Valoare >= 0 ? bursa.Valoare : valoare;
            plafon = bursa.Plafon >= 0 ? bursa.Plafon : plafon;
        }
        if (!bursa.SeAcorda)
        {
            valoare = 0;
            plafon = 0;
        }
        if (s.VenitBrut - s.Garzi > plafon)
        {
            valoare = 0;
        }
        decimal zileLucrate = s.Neangajat ? 0 : s.ZileLucrate;
        if (zileLucrate < s.ZileLunaL)
        {
            valoare = Rotunjire.LaLeu(valoare / s.ZileLunaL * zileLucrate);
        }
        return valoare;
    }
}
