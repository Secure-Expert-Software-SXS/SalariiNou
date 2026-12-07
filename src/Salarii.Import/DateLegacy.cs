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

        var inchlun = Citeste(dataDir, Tabele.Inchlun.CaleRelativa, Tabele.Inchlun.Din);
        var ultima = inchlun.LastOrDefault()
            ?? throw new DbfException("Inchlun.dbf nu are nicio lună: nu pot stabili luna curentă.");
        var luna = ultima.DATA
            ?? throw new DbfException("Ultima înregistrare din Inchlun.dbf nu are dată.");

        return new DateLegacy
        {
            LunaCurenta = new DateOnly(luna.Year, luna.Month, 1),
            Inchlun = inchlun,
            Fispers = Citeste(dataDir, Tabele.Fispers.CaleRelativa, Tabele.Fispers.Din),
            SalariiTarifare = Citeste(dataDir, Tabele.SalariiTarifare.CaleRelativa, Tabele.SalariiTarifare.Din),
            Spang = Citeste(dataDir, Tabele.Spang.CaleRelativa, Tabele.Spang.Din),
            Sporuri = Citeste(dataDir, Tabele.Sporuri.CaleRelativa, Tabele.Sporuri.Din),
            Sporvec = Citeste(dataDir, Tabele.Sporvec.CaleRelativa, Tabele.Sporvec.Din),
            OreSpeciale = Citeste(dataDir, Tabele.OreSpeciale.CaleRelativa, Tabele.OreSpeciale.Din),
            Concang = Citeste(dataDir, Tabele.Concang.CaleRelativa, Tabele.Concang.Din),
            Concmang = Citeste(dataDir, Tabele.Concmang.CaleRelativa, Tabele.Concmang.Din),
            GarziAng = Citeste(dataDir, Tabele.GarziAng.CaleRelativa, Tabele.GarziAng.Din),
            Retang = Citeste(dataDir, Tabele.Retang.CaleRelativa, Tabele.Retang.Din),
            Dedang = Citeste(dataDir, Tabele.Dedang.CaleRelativa, Tabele.Dedang.Din),
            Parlun = Citeste(dataDir, Tabele.Parlun.CaleRelativa, Tabele.Parlun.Din),
            Setari = Citeste(dataDir, Tabele.Setari.CaleRelativa, Tabele.Setari.Din),
            Grilaimp = Citeste(dataDir, Tabele.Grilaimp.CaleRelativa, Tabele.Grilaimp.Din),
            Zile = Citeste(dataDir, Tabele.Zile.CaleRelativa, Tabele.Zile.Din),
            Concedii = Citeste(dataDir, Tabele.Concedii.CaleRelativa, Tabele.Concedii.Din),
            ConcediiTip = Citeste(dataDir, Tabele.ConcediiTip.CaleRelativa, Tabele.ConcediiTip.Din),
            PrimeAng = Citeste(dataDir, Tabele.PrimeAng.CaleRelativa, Tabele.PrimeAng.Din),
            Plafonari = Citeste(dataDir, Tabele.Plafonari.CaleRelativa, Tabele.Plafonari.Din),
            PlafonariCataloage = Citeste(dataDir, Tabele.PlafonariCataloage.CaleRelativa, Tabele.PlafonariCataloage.Din),
            SporuriConfig = Citeste(dataDir, Tabele.SporuriConfig.CaleRelativa, Tabele.SporuriConfig.Din),
            Istoric = Citeste(dataDir, Tabele.Istoric.CaleRelativa, Tabele.Istoric.Din),
            ConfCM = Citeste(dataDir, Tabele.ConfCM.CaleRelativa, Tabele.ConfCM.Din),
            ConcMed = Citeste(dataDir, Tabele.ConcMed.CaleRelativa, Tabele.ConcMed.Din),
            Garzi = Citeste(dataDir, Tabele.Garzi.CaleRelativa, Tabele.Garzi.Din),
            GarziOre = Citeste(dataDir, Tabele.GarziOre.CaleRelativa, Tabele.GarziOre.Din),
            Functii = Citeste(dataDir, Tabele.Functii.CaleRelativa, Tabele.Functii.Din),
            ParametriLunari = Citeste(dataDir, Tabele.ParametriLunari.CaleRelativa, Tabele.ParametriLunari.Din),
            HandicapGrade = Citeste(dataDir, Tabele.HandicapGrade.CaleRelativa, Tabele.HandicapGrade.Din),
            Sindicate = Citeste(dataDir, Tabele.Sindicate.CaleRelativa, Tabele.Sindicate.Din),
            Retineri = Citeste(dataDir, Tabele.Retineri.CaleRelativa, Tabele.Retineri.Din),
            RegLuc = Citeste(dataDir, Tabele.RegLuc.CaleRelativa, Tabele.RegLuc.Din),
            AjDeces = Citeste(dataDir, Tabele.AjDeces.CaleRelativa, Tabele.AjDeces.Din),
            BurseTip = Citeste(dataDir, Tabele.BurseTip.CaleRelativa, Tabele.BurseTip.Din),
            Prime = Citeste(dataDir, Tabele.Prime.CaleRelativa, Tabele.Prime.Din),
            Banci = Citeste(dataDir, Tabele.Banci.CaleRelativa, Tabele.Banci.Din),
            BanciCfg = CitesteDacaExista(dataDir, Tabele.BanciCfg.CaleRelativa, Tabele.BanciCfg.Din),
            Gradatii = Citeste(dataDir, Tabele.Gradatii.CaleRelativa, Tabele.Gradatii.Din),
            Grade = Citeste(dataDir, Tabele.Grade.CaleRelativa, Tabele.Grade.Din),
            DateSoc = Citeste(dataDir, Tabele.DateSoc.CaleRelativa, Tabele.DateSoc.Din),
            CaseAsig = Citeste(dataDir, Tabele.CaseAsig.CaleRelativa, Tabele.CaseAsig.Din),
            NoteContabileDefinire = CitesteDacaExista(dataDir, Tabele.NoteContabileDefinire.CaleRelativa, Tabele.NoteContabileDefinire.Din),
            Articole = CitesteDacaExista(dataDir, Tabele.Articol.CaleRelativa, Tabele.Articol.Din),
        };
    }

    private static List<T> Citeste<T>(string dataDir, string caleRelativa, Func<DbfRand, T> conversie)
    {
        var cale = GasesteFisier(dataDir, caleRelativa);
        var tabel = DbfTabel.Citeste(cale);
        return tabel.Randuri.Select(conversie).ToList();
    }

    private static List<T> CitesteDacaExista<T>(string dataDir, string caleRelativa, Func<DbfRand, T> conversie)
    {
        try
        {
            return Citeste(dataDir, caleRelativa, conversie);
        }
        catch (FileNotFoundException)
        {
            return [];
        }
    }

    /// <summary>Caută fișierul fără să țină cont de litere mari/mici (în FoxPro numele variază: CONCANG.DBF, spang.dbf).</summary>
    private static string GasesteFisier(string dataDir, string caleRelativa)
    {
        var director = dataDir;
        var bucati = caleRelativa.Split('/');
        for (int i = 0; i < bucati.Length; i++)
        {
            bool ultima = i == bucati.Length - 1;
            var gasit = (ultima ? Directory.EnumerateFiles(director) : Directory.EnumerateDirectories(director))
                .FirstOrDefault(p => string.Equals(Path.GetFileName(p), bucati[i], StringComparison.OrdinalIgnoreCase));
            director = gasit ?? throw new FileNotFoundException($"Nu găsesc {caleRelativa} în {dataDir}.");
        }
        return director;
    }
}
