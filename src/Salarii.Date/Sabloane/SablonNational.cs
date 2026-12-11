using System.Text.Json;
using System.Text.Json.Serialization;
using Salarii.Domeniu;

namespace Salarii.Date;

/// <summary>
/// Șablonul național (fișierul <c>Sabloane/sablon-national.json</c>, inclus în program): valorile legale și
/// nomenclatoarele naționale cu care pornește un spital nou, plus calendarul cu sărbătorile legale. Nu conține nimic
/// dintr-un spital anume; restul (secții, funcții, sporuri, rețineri, sindicate) îl configurează spitalul.
/// </summary>
public sealed class SablonNational
{
    /// <summary>Data de la care sunt valabile valorile din șablon.</summary>
    public DateOnly ValabilDeLa { get; init; }

    public List<ParametruLegal> ParametriLegali { get; init; } = [];
    public List<TransaImpozit> GrilaImpozit { get; init; } = [];
    public List<TransaVechime> GrilaVechime { get; init; } = [];
    public List<Gradatie> Gradatii { get; init; } = [];
    public List<Grad> Grade { get; init; } = [];
    public List<TipConcediu> TipuriConcediu { get; init; } = [];
    public List<TipConcediuMedical> TipuriConcediuMedical { get; init; } = [];
    public List<TransaConcediuMedical> TranseConcediuMedical { get; init; } = [];
    /// <summary>Grilele de procente după durata concediului, cu datele lor de valabilitate (scrise în șablon).</summary>
    public List<ProcentConcediuMedical> ProcenteConcediuMedical { get; init; } = [];
    public List<GradHandicap> GradeHandicap { get; init; } = [];
    public List<RegimLucru> RegimuriLucru { get; init; } = [];
    public List<TipGarda> TipuriGarda { get; init; } = [];
    public List<OreLunareGarda> OreLunareGarda { get; init; } = [];
    public List<TipBursa> TipuriBursa { get; init; } = [];
    public List<TipPrima> TipuriPrima { get; init; } = [];
    /// <summary>Băncile din România, cu codul din IBAN; contul spitalului la fiecare se completează în spital.</summary>
    public List<Banca> Banci { get; init; } = [];
    /// <summary>
    /// Rândurile notei contabile de salarii, cu conturile din planul de conturi al instituțiilor publice (OMFP 1917/2005,
    /// cu modificările din OMFP 1176/2018) și articolele bugetare uzuale; contabilul spitalului le verifică și le modifică.
    /// </summary>
    public List<RandNotaContabila> NotaContabila { get; init; } = [];
    /// <summary>Valorile legale ale unor setări (cod → valoare); restul setărilor au valoarea implicită.</summary>
    public Dictionary<string, string> Setari { get; init; } = [];

    /// <summary>Până în ce an se completează calendarul (ca în programul vechi, care avea zilele până în 2099).</summary>
    public const int UltimulAnCalendar = 2099;

    private static readonly JsonSerializerOptions Optiuni = new()
    {
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        Converters = { new JsonStringEnumConverter() },
    };

    /// <summary>Citește șablonul inclus în program (de fiecare dată o copie nouă, care se poate modifica).</summary>
    public static SablonNational Incarca()
    {
        using var s = typeof(SablonNational).Assembly.GetManifestResourceStream("sablon-national.json")
            ?? throw new InvalidOperationException("Șablonul național lipsește din program.");
        var sablon = JsonSerializer.Deserialize<SablonNational>(s, Optiuni)
            ?? throw new InvalidOperationException("Șablonul național e gol.");
        foreach (var p in sablon.ParametriLegali.Where(p => p.ValabilDeLa == default))
        {
            // Rândurile fără dată proprie sunt valorile lunii șablonului.
            p.ValabilDeLa = sablon.ValabilDeLa;
        }
        foreach (var g in sablon.GrilaImpozit)
        {
            g.ValabilDeLa = sablon.ValabilDeLa;
        }
        foreach (var v in sablon.GrilaVechime)
        {
            v.ValabilDeLa = sablon.ValabilDeLa;
        }
        foreach (var (cod, valoare) in sablon.Setari)
        {
            if (!SetariSpital.Exista(cod) || SetariSpital.Verifica(cod, valoare) is { } eroare)
            {
                throw new InvalidOperationException($"Șablonul național are o setare greșită: {cod} = „{valoare}”.");
            }
        }
        return sablon;
    }

    /// <summary>Toate setările spitalului: valoarea legală din șablon sau, dacă nu e, cea implicită.</summary>
    public List<Setare> SetariSpitalNou() => SetariSpital.Toate.Select(d => new Setare
    {
        Cod = d.Cod,
        ValabilDeLa = ValabilDeLa,
        Valoare = Setari.GetValueOrDefault(d.Cod) ?? d.ValoareImplicita,
    }).ToList();

    /// <summary>
    /// Calendarul: toate zilele de la începutul anului dinaintea șablonului până în <see cref="UltimulAnCalendar"/>,
    /// cu weekendurile și sărbătorile legale nelucrătoare. Spitalul poate marca apoi alte zile libere (ex. zile
    /// declarate libere prin hotărâre de guvern).
    /// </summary>
    public List<ZiCalendar> Calendar()
    {
        var zile = new List<ZiCalendar>();
        for (var zi = new DateOnly(ValabilDeLa.Year - 1, 1, 1); zi.Year <= UltimulAnCalendar; zi = zi.AddDays(1))
        {
            zile.Add(new ZiCalendar { Data = zi, Lucratoare = SarbatoriLegale.EsteZiLucratoare(zi) });
        }
        return zile;
    }

    /// <summary>Adaugă tot conținutul șablonului în datele (goale) ale unui spital.</summary>
    public void AdaugaIn(DateSpital date)
    {
        date.ParametriLegali.AddRange(ParametriLegali);
        date.GrilaImpozit.AddRange(GrilaImpozit);
        date.GrilaVechime.AddRange(GrilaVechime);
        date.Gradatii.AddRange(Gradatii);
        date.Grade.AddRange(Grade);
        date.TipuriConcediu.AddRange(TipuriConcediu);
        date.TipuriConcediuMedical.AddRange(TipuriConcediuMedical);
        date.TranseConcediuMedical.AddRange(TranseConcediuMedical);
        date.ProcenteConcediuMedical.AddRange(ProcenteConcediuMedical);
        date.GradeHandicap.AddRange(GradeHandicap);
        date.RegimuriLucru.AddRange(RegimuriLucru);
        date.TipuriGarda.AddRange(TipuriGarda);
        date.OreLunareGarda.AddRange(OreLunareGarda);
        date.TipuriBursa.AddRange(TipuriBursa);
        date.TipuriPrima.AddRange(TipuriPrima);
        date.Banci.AddRange(Banci);
        date.RanduriNotaContabila.AddRange(NotaContabila);
        date.Setari.AddRange(SetariSpitalNou());
        date.Calendar.AddRange(Calendar());
    }
}

/// <summary>Sărbătorile legale nelucrătoare (Codul muncii, art. 139), cu anul din care se aplică fiecare.</summary>
public static class SarbatoriLegale
{
    public static bool EsteZiLucratoare(DateOnly zi) =>
        zi.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday) && !Lista(zi.Year).Contains(zi);

    public static IReadOnlySet<DateOnly> Lista(int an) => Denumiri(an).Keys.ToHashSet();

    /// <summary>Sărbătorile anului, cu numele lor (două sărbători în aceeași zi au numele despărțite prin „și”).</summary>
    public static IReadOnlyDictionary<DateOnly, string> Denumiri(int an)
    {
        var paste = PasteOrtodox(an);
        var zile = new Dictionary<DateOnly, string>();
        void Adauga(DateOnly zi, string nume) => zile[zi] = zile.TryGetValue(zi, out var altul) ? $"{altul} și {nume}" : nume;
        Adauga(new(an, 1, 1), "Anul Nou");
        Adauga(new(an, 1, 2), "Anul Nou");
        if (an >= 2024)
        {
            Adauga(new(an, 1, 6), "Boboteaza");
            Adauga(new(an, 1, 7), "Sfântul Ioan Botezătorul");
        }
        if (an >= 2017)
        {
            Adauga(new(an, 1, 24), "Ziua Unirii Principatelor Române");
        }
        if (an >= 2018)
        {
            Adauga(paste.AddDays(-2), "Vinerea Mare");
        }
        Adauga(paste, "Paștele");
        Adauga(paste.AddDays(1), "a doua zi de Paște");
        Adauga(new(an, 5, 1), "Ziua Muncii");
        if (an >= 2017)
        {
            Adauga(new(an, 6, 1), "Ziua Copilului");
        }
        Adauga(paste.AddDays(49), "Rusaliile");
        Adauga(paste.AddDays(50), "a doua zi de Rusalii");
        Adauga(new(an, 8, 15), "Adormirea Maicii Domnului");
        Adauga(new(an, 11, 30), "Sfântul Andrei");
        Adauga(new(an, 12, 1), "Ziua Națională");
        Adauga(new(an, 12, 25), "Crăciunul");
        Adauga(new(an, 12, 26), "a doua zi de Crăciun");
        return zile;
    }

    /// <summary>Paștele ortodox (algoritmul lui Meeus, calendarul iulian, plus 13 zile; valabil 1900–2099).</summary>
    public static DateOnly PasteOrtodox(int an)
    {
        if (an is < 1900 or > 2099)
        {
            throw new ArgumentOutOfRangeException(nameof(an), "Calculul Paștelui e valabil doar pentru anii 1900–2099.");
        }
        int a = an % 4, b = an % 7, c = an % 19;
        int d = (19 * c + 15) % 30;
        int e = (2 * a + 4 * b - d + 34) % 7;
        int luna = (d + e + 114) / 31;
        int zi = (d + e + 114) % 31 + 1;
        return new DateOnly(an, luna, zi).AddDays(13);
    }
}
