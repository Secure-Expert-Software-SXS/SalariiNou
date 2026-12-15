using Salarii.Calcul;

namespace Salarii.Servicii.Contabilitate;

/// <summary>Capitolul unei sume din nota contabilă.</summary>
public enum GrupaSuma
{
    /// <summary>Veniturile: adunate dau venitul brut.</summary>
    Venituri,
    /// <summary>Contribuțiile, impozitul și reținerile din salariu, plus sumele adăugate la plată.</summary>
    Retineri,
    /// <summary>Contribuțiile spitalului (ca în D112).</summary>
    Spital,
    /// <summary>Sume în afara salariului (tichetele și voucherele acordate).</summary>
    Altele,
}

/// <param name="Cod">Codul păstrat în rândurile notei („SalariiTarifare”, „spor:12”, „retinere:*”).</param>
/// <param name="Toate">Un cod „toate …” (sporurile sau reținerile care nu sunt alese în alt rând).</param>
public sealed record SumaNota(string Cod, string Denumire, GrupaSuma Grupa, bool Toate = false);

/// <summary>
/// Sumele lunii din care se alcătuiesc rândurile notei contabile. Fiecare leu al lunii e într-o singură sumă: veniturile
/// adunate dau venitul brut, iar reținerile (cu sumele adăugate la plată) dau diferența până la totalul de plată. Așa,
/// nota poate verifica că fiecare sumă e înregistrată o dată și doar o dată.
/// </summary>
public static class SumeNota
{
    public const string PrefixSpor = "spor:";
    public const string PrefixRetinere = "retinere:";
    public const string ToateSporurile = "spor:*";
    public const string ToateRetinerile = "retinere:*";

    /// <summary>Sumele fixe, în ordinea din ecran (sporurile și reținerile din nomenclator se adaugă la locul lor).</summary>
    public static readonly IReadOnlyList<SumaNota> Fixe =
    [
        new("SalariiTarifare", "Salarii tarifare (salariul de bază fără conducere și merit)", GrupaSuma.Venituri),
        new("IndemnizatiiConducere", "Indemnizații de conducere", GrupaSuma.Venituri),
        new("SalariiMerit", "Salarii de merit", GrupaSuma.Venituri),
        new("SporVechime", "Spor de vechime", GrupaSuma.Venituri),
        new(ToateSporurile, "Toate sporurile care nu sunt alese în alt rând", GrupaSuma.Venituri, Toate: true),
        new("SporuriAlte", "Alte sporuri și rotunjiri (ce nu se vede pe sporuri)", GrupaSuma.Venituri),
        new("OreSuplimentare", "Ore suplimentare", GrupaSuma.Venituri),
        new("OreNoapte", "Ore de noapte", GrupaSuma.Venituri),
        new("OreDublu", "Ore plătite dublu", GrupaSuma.Venituri),
        new("Garzi", "Gărzi", GrupaSuma.Venituri),
        new("ConcediiOdihna", "Indemnizații de concediu de odihnă", GrupaSuma.Venituri),
        new("ZileLiberePlatite", "Zile libere plătite (evenimente, zile libere pentru copii)", GrupaSuma.Venituri),
        new("Prime", "Prime", GrupaSuma.Venituri),
        new("Premii", "Premii", GrupaSuma.Venituri),
        new("Diferente", "Diferențe de salarii", GrupaSuma.Venituri),
        new("Oug63Garzi", "OUG 63/2023: pentru gărzi", GrupaSuma.Venituri),
        new("Oug63Asistenti", "OUG 63/2023: pentru asistenți, tehnicieni, moașe, surori medicale", GrupaSuma.Venituri),
        new("Oug63ZileRepaus", "OUG 63/2023: pentru zilele de repaus săptămânal", GrupaSuma.Venituri),
        new("IndemnizatieHrana", "Indemnizația de hrană", GrupaSuma.Venituri),
        new("AlteVenituri", "Alte venituri (restul venitului brut, ex. penalizări)", GrupaSuma.Venituri),
        new("CmSpital", "Concedii medicale suportate de spital", GrupaSuma.Venituri),
        new("CmFnuass", "Concedii medicale din FNUASS", GrupaSuma.Venituri),
        new("CmFaambp", "Concedii medicale din FAAMBP (accidente de muncă)", GrupaSuma.Venituri),

        new("Cas", "CAS reținut salariaților", GrupaSuma.Retineri),
        new("Cass", "CASS reținut salariaților", GrupaSuma.Retineri),
        new("Somaj", "Contribuția salariaților la șomaj", GrupaSuma.Retineri),
        new("AlteSumeScazute", "Alte sume scăzute din venitul brut", GrupaSuma.Retineri),
        new("Impozit", "Impozitul pe salarii", GrupaSuma.Retineri),
        new("ImpozitTichete", "Impozitul pe tichete și vouchere", GrupaSuma.Retineri),
        new("ImpozitHrana", "Impozitul pe indemnizația de hrană", GrupaSuma.Retineri),
        new("Sindicat", "Cotizațiile de sindicat", GrupaSuma.Retineri),
        new(ToateRetinerile, "Toate reținerile care nu sunt alese în alt rând", GrupaSuma.Retineri, Toate: true),
        new("AlteRetineri", "Alte rețineri (ce nu se vede pe tipurile de rețineri)", GrupaSuma.Retineri),
        new("SumeAdaugate", "Sume adăugate la plată (neimpozabile)", GrupaSuma.Retineri),

        new("Cam", "Contribuția asiguratorie pentru muncă (CAM)", GrupaSuma.Spital),
        new("CasConditiiDeosebite", "CAS pentru condiții deosebite de muncă", GrupaSuma.Spital),
        new("CasConditiiSpeciale", "CAS pentru condiții speciale de muncă", GrupaSuma.Spital),
        new("CasPlatitDeSpital", "CAS plătit de spital pentru salariați, până la baza minimă", GrupaSuma.Spital),
        new("CassPlatitDeSpital", "CASS plătit de spital pentru salariați, până la baza minimă", GrupaSuma.Spital),
        new("FondHandicap", "Vărsământul pentru persoanele cu handicap neîncadrate (D100)", GrupaSuma.Spital),

        new("TicheteVouchere", "Valoarea tichetelor și voucherelor acordate", GrupaSuma.Altele),
    ];

    private static readonly Dictionary<string, SumaNota> DupaCod = Fixe.ToDictionary(x => x.Cod);

    /// <summary>Toate sumele care se pot alege, cu sporurile și reținerile din nomenclatoarele spitalului.</summary>
    public static List<SumaNota> Lista(IReadOnlyDictionary<long, string> sporuri, IReadOnlyDictionary<long, string> retineri)
    {
        var lista = new List<SumaNota>();
        foreach (var s in Fixe)
        {
            if (s.Cod == ToateSporurile)
            {
                lista.AddRange(sporuri.OrderBy(x => x.Value, StringComparer.CurrentCulture)
                    .Select(x => new SumaNota(PrefixSpor + x.Key, x.Value, GrupaSuma.Venituri)));
            }
            if (s.Cod == ToateRetinerile)
            {
                lista.AddRange(retineri.OrderBy(x => x.Value, StringComparer.CurrentCulture)
                    .Select(x => new SumaNota(PrefixRetinere + x.Key, x.Value, GrupaSuma.Retineri)));
            }
            lista.Add(s);
        }
        return lista;
    }

    /// <summary>Codul există (o sumă fixă, un spor sau o reținere din nomenclator).</summary>
    public static bool Exista(string cod, IReadOnlyDictionary<long, string> sporuri, IReadOnlyDictionary<long, string> retineri) =>
        DupaCod.ContainsKey(cod)
        || (cod.StartsWith(PrefixSpor, StringComparison.Ordinal) && long.TryParse(cod[PrefixSpor.Length..], out long s) && sporuri.ContainsKey(s))
        || (cod.StartsWith(PrefixRetinere, StringComparison.Ordinal) && long.TryParse(cod[PrefixRetinere.Length..], out long r) && retineri.ContainsKey(r));

    /// <summary>
    /// Sumele unui contract pe coduri (fără codurile „toate”, care se rezolvă în notă). Veniturile adunate dau venitul
    /// brut; reținerile adunate dau venitul brut − totalul de plată. Indemnizația de hrană e mereu o cheltuială a ei: când
    /// nu intră în venitul brut (<paramref name="hranaInBrut"/> = Nu), veniturile dau brutul plus hrana, iar sumele adăugate
    /// la plată sunt fără ea (altfel „Alte venituri” ieșea cu minus hrana și hrana apărea de două ori; auditul, D14).
    /// </summary>
    public static Dictionary<string, decimal> PeContract(ContractLuna c, bool hranaInBrut = true)
    {
        var r = c.Rezultat;
        var k = r.Contributii;
        var p = r.Plata;
        var v = new Dictionary<string, decimal>();
        void Pune(string cod, decimal suma)
        {
            if (suma != 0)
            {
                v[cod] = v.GetValueOrDefault(cod) + suma;
            }
        }

        // Venituri (ca în recapitulație).
        static decimal Prorata(decimal suma, RezultatCalcul r) =>
            r.ZileLucratoareLuna == 0 ? 0 : Rotunjire.LaLeu(suma / r.ZileLucratoareLuna * r.ZileLucrate);
        decimal conducere = Prorata(r.IndemnizatieConducere, r), merit = Prorata(r.SalariuMerit, r);
        Pune("SalariiTarifare", r.SalariuBaza - conducere - merit);
        Pune("IndemnizatiiConducere", conducere);
        Pune("SalariiMerit", merit);
        Pune("SporVechime", r.SporVechime);
        foreach (var s in r.SporuriCalculate)
        {
            Pune(PrefixSpor + s.SporId, s.Valoare);
        }
        Pune("SporuriAlte", r.Spor2 + r.SporCFP + r.SporSuplimentar - r.SporuriCalculate.Sum(s => s.Valoare));
        Pune("OreSuplimentare", r.SumaOreSuplimentare);
        Pune("OreNoapte", r.SumaNoapte);
        Pune("OreDublu", r.ValoareOreDuble);
        Pune("Garzi", r.Garzi);
        Pune("ConcediiOdihna", r.IndemnizatieCO);
        Pune("ZileLiberePlatite", r.ValoareEvenimente + r.ValoareZileLibereCopii);
        Pune("Prime", r.Prime);
        Pune("Premii", r.Premii);
        Pune("Diferente", r.Diferente);
        Pune("Oug63Garzi", r.Oug63Garzi);
        Pune("Oug63Asistenti", r.Oug63Asistenti);
        Pune("Oug63ZileRepaus", r.Oug63ZileRepaus);
        Pune("IndemnizatieHrana", r.NormaHrana);
        Pune("CmSpital", r.CMUnitate);
        Pune("CmFnuass", r.CMAsigurari);
        Pune("CmFaambp", r.CMAccident);
        decimal hranaPeste = hranaInBrut ? 0 : r.NormaHrana;
        Pune("AlteVenituri", r.VenitBrut + hranaPeste - v.Values.Sum());

        // Rețineri (ca la fluturaș): venitul brut − rețineri + sumele adăugate = totalul de plată.
        Pune("Cas", k.Cas);
        Pune("Cass", k.Cass);
        Pune("Somaj", k.Somaj);
        Pune("AlteSumeScazute", r.VenitBrut - k.VenitNet - k.Cas - k.Cass - k.Somaj);
        Pune("Impozit", k.Impozit);
        bool cuRetineri = p.TotalRetineri != 0;
        decimal impTichete = cuRetineri ? k.ImpozitBonuri : 0, impHrana = cuRetineri ? k.ImpozitNormaHranaTotal : 0;
        Pune("ImpozitTichete", impTichete);
        Pune("ImpozitHrana", impHrana);
        Pune("Sindicat", p.Sindicat);
        foreach (var x in p.Retineri)
        {
            Pune(PrefixRetinere + x.Id, x.Valoare);
        }
        Pune("AlteRetineri", p.TotalRetineri - impTichete - impHrana - p.Sindicat - p.Retineri.Sum(x => x.Valoare));
        // Pozitivă = se adaugă la plată (ex. sume neimpozabile); rândurile notei o înregistrează cu semnul ei.
        Pune("SumeAdaugate", p.DePlata - (k.VenitNet - k.Impozit - p.TotalRetineri) - hranaPeste);

        var a = c.Angajator;
        Pune("Cam", a.Cam);
        Pune("CasConditiiDeosebite", a.CasConditiiDeosebite);
        Pune("CasConditiiSpeciale", a.CasConditiiSpeciale);
        Pune("CasPlatitDeSpital", a.CasPlatitDeSpital);
        Pune("CassPlatitDeSpital", a.CassPlatitDeSpital);
        Pune("FondHandicap", a.FondHandicap);
        Pune("TicheteVouchere", k.ValoareBonuri);
        return v;
    }

    /// <summary>Grupa unui cod (fix, spor sau reținere).</summary>
    public static GrupaSuma Grupa(string cod) =>
        DupaCod.TryGetValue(cod, out var s) ? s.Grupa
        : cod.StartsWith(PrefixSpor, StringComparison.Ordinal) ? GrupaSuma.Venituri
        : GrupaSuma.Retineri;
}
