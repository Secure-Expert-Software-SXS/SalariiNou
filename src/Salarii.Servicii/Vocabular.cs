namespace Salarii.Servicii;

// Vocabularul ecranelor: denumiri clare în locul codurilor din programul vechi. În baza de date rămân codurile
// vechi (textele și numerele pe care le folosește motorul de calcul), ca datele importate și cele introduse de mână
// să fie tratate identic. Traducerea în ambele sensuri e aici, într-un singur loc.

/// <summary>Felul unui spor (în programul vechi: „tipul” sporului, un număr, plus prescurtarea „SpDoctorat”).</summary>
public enum FelSpor
{
    Obisnuit,
    IndemnizatieConducere,
    SalariuMerit,
    ControlFinanciarPreventiv,
    Doctorat,
    /// <summary>Un fel din programul vechi care nu se mai creează (ex. sporul Covid); se păstrează neschimbat.</summary>
    DinProgramulVechi,
}

public enum ModCalculSpor
{
    SumaFixa,
    ProcentDinSalariu,
    /// <summary>Alt mod din programul vechi; se păstrează neschimbat.</summary>
    DinProgramulVechi,
}

public enum ModCalculRetinere
{
    SumaFixa,
    ProcentDinVenitulBrut,
    ProcentDinSalariulTarifar,
    ProcentDinSalariulZilelorLucrate,
    DinProgramulVechi,
}

public enum CategorieRetinere
{
    Alta,
    Poprire,
    Chirie,
    ComisionCec,
}

/// <summary>Categoria angajatului pentru sumele din OUG 63/2023.</summary>
public enum CategorieOug63
{
    Niciuna,
    MediciPrimariSpecialisti,
    MediciRezidenti,
    BiologiChimistiBiochimisti,
    AsistentiTehnicieni,
    AltPersonalMedical,
}

public enum FelContract
{
    ContractDeMunca,
    TimpPartial,
    /// <summary>Contract doar pentru gărzi (personal din afara unității sau cumul pe gărzi).</summary>
    Garzi,
}

/// <summary>Ce rudă e persoana din întreținere (persoane_intretinere.Tip).</summary>
public enum RudaIntretinere
{
    Copil,
    SotSotie,
    Parinte,
    Alta,
}

/// <summary>De ce se plătește și prima zi a concediului medical, când legea spune că nu se plătește (concmang.MOTNURTZI1).</summary>
public enum MotivPlataPrimaZi
{
    NuEsteCazul,
    /// <summary>Tipul de concediu e exclus de la neplata primei zile.</summary>
    ConcediuExclus,
    Spitalizare,
    /// <summary>Bolnav inclus într-un program național de sănătate.</summary>
    ProgramNationalSanatate,
}

/// <summary>Cine a prescris certificatul (ConcMed_LocPrescriere).</summary>
public enum LocPrescriere
{
    Nespecificat = 0,
    MedicFamilie = 1,
    Spital = 2,
    Ambulatoriu = 3,
    CasaDeAsigurari = 4,
}

public static class Vocabular
{
    public static MotivPlataPrimaZi MotivPlataPrimaZi(string text) => text.Trim() switch
    {
        "CmExcluse" => Servicii.MotivPlataPrimaZi.ConcediuExclus,
        "CmSpitalizare" => Servicii.MotivPlataPrimaZi.Spitalizare,
        "CmBoalaPns" => Servicii.MotivPlataPrimaZi.ProgramNationalSanatate,
        _ => Servicii.MotivPlataPrimaZi.NuEsteCazul,
    };

    public static string TextMotivPlataPrimaZi(MotivPlataPrimaZi m) => m switch
    {
        Servicii.MotivPlataPrimaZi.ConcediuExclus => "CmExcluse",
        Servicii.MotivPlataPrimaZi.Spitalizare => "CmSpitalizare",
        Servicii.MotivPlataPrimaZi.ProgramNationalSanatate => "CmBoalaPns",
        _ => "",
    };

    public static FelContract FelContract(string text) => text.Trim().ToUpperInvariant() switch
    {
        "CONTR. TIMP PARTIAL" => Servicii.FelContract.TimpPartial,
        "GARZI" => Servicii.FelContract.Garzi,
        _ => Servicii.FelContract.ContractDeMunca,
    };

    /// <summary>Textele din programul vechi; motorul recunoaște „CONTRACT DE MUNCA” și „GARZI”.</summary>
    public static string TextFelContract(FelContract f) => f switch
    {
        Servicii.FelContract.TimpPartial => "CONTR. TIMP PARTIAL",
        Servicii.FelContract.Garzi => "GARZI",
        _ => "CONTRACT DE MUNCA",
    };

    public const string LocMuncaPrincipal = "PRINCIPAL";
    public const string LocMuncaSecundar = "SECUNDAR";

    public static RudaIntretinere Ruda(string text) => text.Trim().ToUpperInvariant() switch
    {
        "C" => RudaIntretinere.Copil,
        "S" => RudaIntretinere.SotSotie,
        "P" => RudaIntretinere.Parinte,
        _ => RudaIntretinere.Alta,
    };

    public static string TextRuda(RudaIntretinere r) => r switch
    {
        RudaIntretinere.Copil => "C",
        RudaIntretinere.SotSotie => "S",
        RudaIntretinere.Parinte => "P",
        _ => "A",
    };

    /// <summary>Încadrarea fără categorie OUG 63 proprie: se ia categoria funcției.</summary>
    public const string Oug63ConformFunctie = "ConformFunctie";

    // Tipurile de spor din programul vechi pe care le folosește calculul.
    public const int TipConducere = 4;
    public const int TipMerit = 6;
    public const int TipCfp = 12;
    /// <summary>De la 50 în sus, sporul se plătește și în zilele de concediu de odihnă și pentru evenimente.</summary>
    public const int TipPlatitSiInConcediu = 50;
    public const int TipObisnuit = 1;
    public const int TipDoctorat = 83;
    public const string AbreviereDoctorat = "SpDoctorat";

    public static FelSpor Fel(int tip, string abreviere, IReadOnlySet<int> tipuriCovid) =>
        abreviere.Trim() == AbreviereDoctorat ? FelSpor.Doctorat
        : tip == TipConducere ? FelSpor.IndemnizatieConducere
        : tip == TipMerit ? FelSpor.SalariuMerit
        : tip == TipCfp ? FelSpor.ControlFinanciarPreventiv
        : tipuriCovid.Contains(tip) ? FelSpor.DinProgramulVechi
        : FelSpor.Obisnuit;

    /// <summary>Tipul vechi pentru un fel de spor; la un spor existent de același fel se păstrează tipul lui.</summary>
    public static int Tip(FelSpor fel, bool platitSiInConcediu, int? tipExistent, FelSpor? felExistent)
    {
        if (tipExistent is { } t && felExistent == fel && (fel != FelSpor.Obisnuit || (t >= TipPlatitSiInConcediu) == platitSiInConcediu))
        {
            return t;
        }
        return fel switch
        {
            FelSpor.IndemnizatieConducere => TipConducere,
            FelSpor.SalariuMerit => TipMerit,
            FelSpor.ControlFinanciarPreventiv => TipCfp,
            FelSpor.Doctorat => TipDoctorat,
            _ => platitSiInConcediu ? TipPlatitSiInConcediu : TipObisnuit,
        };
    }

    public static ModCalculSpor ModSpor(string text) => text.Trim().ToUpperInvariant() switch
    {
        "SUMA FIXA" => ModCalculSpor.SumaFixa,
        "PROCENT SALAR" => ModCalculSpor.ProcentDinSalariu,
        _ => ModCalculSpor.DinProgramulVechi,
    };

    public static string TextModSpor(ModCalculSpor mod) => mod switch
    {
        ModCalculSpor.SumaFixa => "Suma fixa",
        ModCalculSpor.ProcentDinSalariu => "Procent Salar",
        _ => throw new ArgumentOutOfRangeException(nameof(mod)),
    };

    public static ModCalculRetinere ModRetinere(string text) => text.Trim().ToUpperInvariant() switch
    {
        "SUMA FIXA" => ModCalculRetinere.SumaFixa,
        "PROCENT VENIT BRUT 1" => ModCalculRetinere.ProcentDinVenitulBrut,
        "PROCENT SAL TARIFAR" => ModCalculRetinere.ProcentDinSalariulTarifar,
        "PROCENT BAZA+COND+MERIT" => ModCalculRetinere.ProcentDinSalariulZilelorLucrate,
        _ => ModCalculRetinere.DinProgramulVechi,
    };

    public static string TextModRetinere(ModCalculRetinere mod) => mod switch
    {
        ModCalculRetinere.SumaFixa => "Suma Fixa",
        ModCalculRetinere.ProcentDinVenitulBrut => "Procent Venit Brut 1",
        ModCalculRetinere.ProcentDinSalariulTarifar => "Procent Sal Tarifar",
        ModCalculRetinere.ProcentDinSalariulZilelorLucrate => "Procent Baza+Cond+Merit",
        _ => throw new ArgumentOutOfRangeException(nameof(mod)),
    };

    public static CategorieRetinere CategorieRetinere(string text) => text.Trim().ToUpperInvariant() switch
    {
        "POPRIRI" => Servicii.CategorieRetinere.Poprire,
        "CHIRII" => Servicii.CategorieRetinere.Chirie,
        "COMISION CEC" => Servicii.CategorieRetinere.ComisionCec,
        _ => Servicii.CategorieRetinere.Alta,
    };

    public static string TextCategorieRetinere(CategorieRetinere c) => c switch
    {
        Servicii.CategorieRetinere.Poprire => "POPRIRI",
        Servicii.CategorieRetinere.Chirie => "CHIRII",
        Servicii.CategorieRetinere.ComisionCec => "COMISION CEC",
        _ => "ALTE",
    };

    private const string PrefixOug63 = "PersonalSpecialitateMedical_";

    public static CategorieOug63 CategorieOug63(string text) => text.Trim() switch
    {
        PrefixOug63 + "MediciPrimariSpecialisti" => Servicii.CategorieOug63.MediciPrimariSpecialisti,
        PrefixOug63 + "MediciRezidenti" => Servicii.CategorieOug63.MediciRezidenti,
        PrefixOug63 + "BiologiChimistiBiochimisti" => Servicii.CategorieOug63.BiologiChimistiBiochimisti,
        PrefixOug63 + "AsistentiTehnicieni" => Servicii.CategorieOug63.AsistentiTehnicieni,
        PrefixOug63 + "Altul" => Servicii.CategorieOug63.AltPersonalMedical,
        _ => Servicii.CategorieOug63.Niciuna,
    };

    public static string TextCategorieOug63(CategorieOug63 c) => c switch
    {
        Servicii.CategorieOug63.Niciuna => "",
        Servicii.CategorieOug63.AltPersonalMedical => PrefixOug63 + "Altul",
        _ => PrefixOug63 + c,
    };

    /// <summary>Nivelurile de studii (M500) socotite studii superioare de calcul.</summary>
    public static bool StudiiSuperioare(int nivel) => nivel is 1 or 2 or 6;
}
