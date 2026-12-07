using Salarii.Import.Dbf;
using Salarii.Import.Tabele;

namespace Salarii.Import;

/// <summary>
/// Datele programului vechi necesare calculului unei luni, citite din fișierele DBF.
/// Structura e cea din FoxPro; transformarea în entitățile noului program se face separat.
/// </summary>
public sealed record DateLegacy
{
    /// <summary>Prima zi a lunii curente (ultima înregistrare din Inchlun, ca în init.prg).</summary>
    public required DateOnly LunaCurenta { get; init; }

    public required IReadOnlyList<Fispers> Fispers { get; init; }
    public required IReadOnlyList<SalariiTarifare> SalariiTarifare { get; init; }
    public required IReadOnlyList<Spang> Spang { get; init; }
    public required IReadOnlyList<Sporuri> Sporuri { get; init; }
    public required IReadOnlyList<Sporvec> Sporvec { get; init; }
    public required IReadOnlyList<OreSpeciale> OreSpeciale { get; init; }
    public required IReadOnlyList<Concang> Concang { get; init; }
    public required IReadOnlyList<Concmang> Concmang { get; init; }
    public required IReadOnlyList<GarziAng> GarziAng { get; init; }
    public required IReadOnlyList<Retang> Retang { get; init; }
    public required IReadOnlyList<Dedang> Dedang { get; init; }
    public required IReadOnlyList<Parlun> Parlun { get; init; }
    public required IReadOnlyList<Setari> Setari { get; init; }
    public required IReadOnlyList<Grilaimp> Grilaimp { get; init; }
    public required IReadOnlyList<Inchlun> Inchlun { get; init; }
    public required IReadOnlyList<Zile> Zile { get; init; }
    public required IReadOnlyList<Concedii> Concedii { get; init; }
    public required IReadOnlyList<ConcediiTip> ConcediiTip { get; init; }
    public required IReadOnlyList<PrimeAng> PrimeAng { get; init; }
    public required IReadOnlyList<Plafonari> Plafonari { get; init; }
    public required IReadOnlyList<PlafonariCataloage> PlafonariCataloage { get; init; }
    public required IReadOnlyList<SporuriConfig> SporuriConfig { get; init; }
    public required IReadOnlyList<Istoric> Istoric { get; init; }
    public required IReadOnlyList<ConfCM> ConfCM { get; init; }
    public required IReadOnlyList<ConcMed> ConcMed { get; init; }
    public required IReadOnlyList<Garzi> Garzi { get; init; }
    public required IReadOnlyList<GarziOre> GarziOre { get; init; }
    public required IReadOnlyList<Functii> Functii { get; init; }
    public required IReadOnlyList<ParametriLunari> ParametriLunari { get; init; }
    public required IReadOnlyList<HandicapGrade> HandicapGrade { get; init; }
    public required IReadOnlyList<Sindicate> Sindicate { get; init; }
    public required IReadOnlyList<Retineri> Retineri { get; init; }
    public required IReadOnlyList<RegLuc> RegLuc { get; init; }
    public required IReadOnlyList<AjDeces> AjDeces { get; init; }
    public required IReadOnlyList<BurseTip> BurseTip { get; init; }
    public required IReadOnlyList<Prime> Prime { get; init; }
    public required IReadOnlyList<Banci> Banci { get; init; }
    /// <summary>Coloanele listei Excel a fiecărei bănci (lipsă în copiile vechi: atunci lista obișnuită).</summary>
    public IReadOnlyList<BanciCfg> BanciCfg { get; init; } = [];
    public required IReadOnlyList<Gradatii> Gradatii { get; init; }
    public required IReadOnlyList<Grade> Grade { get; init; }
    /// <summary>Datele unității (un rând): adrese, casa de sănătate, cine semnează declarațiile.</summary>
    public IReadOnlyList<DateSoc> DateSoc { get; init; } = [];
    public IReadOnlyList<CaseAsig> CaseAsig { get; init; } = [];
    /// <summary>Rândurile notei contabile (gol dacă spitalul nu le are).</summary>
    public IReadOnlyList<NoteContabileDefinire> NoteContabileDefinire { get; init; } = [];
    public IReadOnlyList<Articol> Articole { get; init; } = [];

    /// <summary>Setarea cu ID-ul dat (tabelul setari), sau null dacă nu există.</summary>
    public Setari? Setare(int id) => Setari.FirstOrDefault(s => s.ID == id);

    /// <summary>Încarcă toate tabelele din copia de date aflată în <paramref name="dataDir"/>.</summary>
    public static DateLegacy Incarca(string dataDir)
    {
        if (!Directory.Exists(dataDir))
        {
            throw new DirectoryNotFoundException($"Nu găsesc dosarul cu date: {dataDir}");
        }
        return Incarca(new DosarDbf(dataDir));
    }

    /// <summary>Încarcă toate tabelele dintr-un dosar sau dintr-o arhivă ZIP a programului vechi.</summary>
    public static DateLegacy Incarca(ISursaDbf sursa)
    {

        var inchlun = Citeste(sursa, Tabele.Inchlun.CaleRelativa, Tabele.Inchlun.Din);
        var ultima = inchlun.LastOrDefault()
            ?? throw new DbfException("Inchlun.dbf nu are nicio lună: nu pot stabili luna curentă.");
        var luna = ultima.DATA
            ?? throw new DbfException("Ultima înregistrare din Inchlun.dbf nu are dată.");

        return new DateLegacy
        {
            LunaCurenta = new DateOnly(luna.Year, luna.Month, 1),
            Inchlun = inchlun,
            Fispers = Citeste(sursa, Tabele.Fispers.CaleRelativa, Tabele.Fispers.Din),
            SalariiTarifare = Citeste(sursa, Tabele.SalariiTarifare.CaleRelativa, Tabele.SalariiTarifare.Din),
            Spang = Citeste(sursa, Tabele.Spang.CaleRelativa, Tabele.Spang.Din),
            Sporuri = Citeste(sursa, Tabele.Sporuri.CaleRelativa, Tabele.Sporuri.Din),
            Sporvec = Citeste(sursa, Tabele.Sporvec.CaleRelativa, Tabele.Sporvec.Din),
            OreSpeciale = Citeste(sursa, Tabele.OreSpeciale.CaleRelativa, Tabele.OreSpeciale.Din),
            Concang = Citeste(sursa, Tabele.Concang.CaleRelativa, Tabele.Concang.Din),
            Concmang = Citeste(sursa, Tabele.Concmang.CaleRelativa, Tabele.Concmang.Din),
            GarziAng = Citeste(sursa, Tabele.GarziAng.CaleRelativa, Tabele.GarziAng.Din),
            Retang = Citeste(sursa, Tabele.Retang.CaleRelativa, Tabele.Retang.Din),
            Dedang = Citeste(sursa, Tabele.Dedang.CaleRelativa, Tabele.Dedang.Din),
            Parlun = Citeste(sursa, Tabele.Parlun.CaleRelativa, Tabele.Parlun.Din),
            Setari = Citeste(sursa, Tabele.Setari.CaleRelativa, Tabele.Setari.Din),
            Grilaimp = Citeste(sursa, Tabele.Grilaimp.CaleRelativa, Tabele.Grilaimp.Din),
            Zile = Citeste(sursa, Tabele.Zile.CaleRelativa, Tabele.Zile.Din),
            Concedii = Citeste(sursa, Tabele.Concedii.CaleRelativa, Tabele.Concedii.Din),
            ConcediiTip = Citeste(sursa, Tabele.ConcediiTip.CaleRelativa, Tabele.ConcediiTip.Din),
            PrimeAng = Citeste(sursa, Tabele.PrimeAng.CaleRelativa, Tabele.PrimeAng.Din),
            Plafonari = Citeste(sursa, Tabele.Plafonari.CaleRelativa, Tabele.Plafonari.Din),
            PlafonariCataloage = Citeste(sursa, Tabele.PlafonariCataloage.CaleRelativa, Tabele.PlafonariCataloage.Din),
            SporuriConfig = Citeste(sursa, Tabele.SporuriConfig.CaleRelativa, Tabele.SporuriConfig.Din),
            Istoric = Citeste(sursa, Tabele.Istoric.CaleRelativa, Tabele.Istoric.Din),
            ConfCM = Citeste(sursa, Tabele.ConfCM.CaleRelativa, Tabele.ConfCM.Din),
            ConcMed = Citeste(sursa, Tabele.ConcMed.CaleRelativa, Tabele.ConcMed.Din),
            Garzi = Citeste(sursa, Tabele.Garzi.CaleRelativa, Tabele.Garzi.Din),
            GarziOre = Citeste(sursa, Tabele.GarziOre.CaleRelativa, Tabele.GarziOre.Din),
            Functii = Citeste(sursa, Tabele.Functii.CaleRelativa, Tabele.Functii.Din),
            ParametriLunari = Citeste(sursa, Tabele.ParametriLunari.CaleRelativa, Tabele.ParametriLunari.Din),
            HandicapGrade = Citeste(sursa, Tabele.HandicapGrade.CaleRelativa, Tabele.HandicapGrade.Din),
            Sindicate = Citeste(sursa, Tabele.Sindicate.CaleRelativa, Tabele.Sindicate.Din),
            Retineri = Citeste(sursa, Tabele.Retineri.CaleRelativa, Tabele.Retineri.Din),
            RegLuc = Citeste(sursa, Tabele.RegLuc.CaleRelativa, Tabele.RegLuc.Din),
            AjDeces = Citeste(sursa, Tabele.AjDeces.CaleRelativa, Tabele.AjDeces.Din),
            BurseTip = Citeste(sursa, Tabele.BurseTip.CaleRelativa, Tabele.BurseTip.Din),
            Prime = Citeste(sursa, Tabele.Prime.CaleRelativa, Tabele.Prime.Din),
            Banci = Citeste(sursa, Tabele.Banci.CaleRelativa, Tabele.Banci.Din),
            BanciCfg = CitesteDacaExista(sursa, Tabele.BanciCfg.CaleRelativa, Tabele.BanciCfg.Din),
            Gradatii = Citeste(sursa, Tabele.Gradatii.CaleRelativa, Tabele.Gradatii.Din),
            Grade = Citeste(sursa, Tabele.Grade.CaleRelativa, Tabele.Grade.Din),
            DateSoc = Citeste(sursa, Tabele.DateSoc.CaleRelativa, Tabele.DateSoc.Din),
            CaseAsig = Citeste(sursa, Tabele.CaseAsig.CaleRelativa, Tabele.CaseAsig.Din),
            NoteContabileDefinire = CitesteDacaExista(sursa, Tabele.NoteContabileDefinire.CaleRelativa, Tabele.NoteContabileDefinire.Din),
            Articole = CitesteDacaExista(sursa, Tabele.Articol.CaleRelativa, Tabele.Articol.Din),
        };
    }

    private static List<T> Citeste<T>(ISursaDbf sursa, string caleRelativa, Func<DbfRand, T> conversie) =>
        (sursa.Citeste(caleRelativa) ?? throw new FileNotFoundException(sursa.Lipseste(caleRelativa))).Randuri.Select(conversie).ToList();

    private static List<T> CitesteDacaExista<T>(ISursaDbf sursa, string caleRelativa, Func<DbfRand, T> conversie) =>
        sursa.Citeste(caleRelativa)?.Randuri.Select(conversie).ToList() ?? [];
}
