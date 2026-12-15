namespace Salarii.Servicii;

// Ce trimite și ce primește ecranul pentru persoane și contracte (angajare, fișa angajatului, modificări).

/// <summary>Datele personale. CNP-ul se verifică (cifra de control) și se păstrează doar criptat.</summary>
public sealed class DatePersonale
{
    public string Cnp { get; init; } = "";
    public string Nume { get; init; } = "";
    public string Prenume { get; init; } = "";
    public string? NumeAnterior { get; init; }
    /// <summary>Inițiala tatălui.</summary>
    public string? Initiala { get; init; }
    public string? SerieActIdentitate { get; init; }
    public string? ActEliberatDe { get; init; }
    public DateOnly? DataActIdentitate { get; init; }
    public string? Strada { get; init; }
    public string? Numar { get; init; }
    public string? Bloc { get; init; }
    public string? Scara { get; init; }
    public string? Etaj { get; init; }
    public string? Apartament { get; init; }
    public string? Localitate { get; init; }
    public string? Judet { get; init; }
    public string? Telefon { get; init; }
    /// <summary>Are o pensie (oricare).</summary>
    public bool Pensionar { get; init; }
    /// <summary>Pensia e pentru limită de vârstă (scutește de baza minimă la timp parțial); implică <see cref="Pensionar"/>.</summary>
    public bool PensieLimitaVarsta { get; init; }
    /// <summary>Elev sau student într-o formă de școlarizare.</summary>
    public bool ElevStudent { get; init; }
    public long? GradHandicapId { get; init; }
    public List<PersoanaIntretinereDate> PersoaneIntretinere { get; init; } = [];
    /// <summary>Versiunea datelor din care a pornit formularul (gol = fără verificare): dacă între timp le-a schimbat altcineva, salvarea se oprește.</summary>
    public uint? Versiune { get; init; }
}

public sealed record PersoanaIntretinereDate(string Nume, string Prenume, string Cnp, RudaIntretinere Ruda,
    bool InIntretinere = true, bool LaScoala = false);

/// <summary>Datele contractului care nu țin de o perioadă.</summary>
public sealed class DateContract
{
    public long? NrContract { get; init; }
    public FelContract Fel { get; init; } = FelContract.ContractDeMunca;
    /// <summary>Deducerea personală se acordă doar la locul de muncă principal.</summary>
    public bool LocDeMuncaPrincipal { get; init; } = true;
    /// <summary>Contract pe perioadă determinată.</summary>
    public bool Temporar { get; init; }
    public string? SursaFinantare { get; init; }
    /// <summary>Codul casei de sănătate din D112 (ex. „_B”); gol la angajare = casa spitalului.</summary>
    public string? CasaAsigurari { get; init; }
    public long? BancaId { get; init; }
    /// <summary>Contul (IBAN) sau numărul cardului pe care se virează salariul.</summary>
    public string? ContBancar { get; init; }
    /// <summary>Sindicatul (gol = nu e membru).</summary>
    public long? SindicatId { get; init; }
    public bool FaraImpozit { get; init; }
    public bool FaraBonuri { get; init; }
    /// <summary>Versiunea datelor din care a pornit formularul (gol = fără verificare): dacă între timp le-a schimbat altcineva, salvarea se oprește.</summary>
    public uint? Versiune { get; init; }
}

/// <summary>Încadrarea și salariul, valabile de la o dată.</summary>
public sealed class DateIncadrare
{
    public long FunctieId { get; init; }
    public long LocMuncaId { get; init; }
    public long RegimLucruId { get; init; }
    public decimal SalariuTarifar { get; init; }
    /// <summary>
    /// Salariul tarifar din martie 2018 pentru post: baza gărzilor și a orelor suplimentare, de noapte și duble.
    /// 0 = necompletat (se cere doar la cei cu gărzi sau ore).
    /// </summary>
    public decimal SalariuMartie2018 { get; init; }
    /// <summary>Gol = categoria funcției.</summary>
    public CategorieOug63? CategorieOug63 { get; init; }
    public string? Specialitate { get; init; }
    /// <summary>Gradul profesional, ca text (ex. „principal”).</summary>
    public string? Grad { get; init; }
    /// <summary>Indicativul condițiilor de muncă din D112; 0 = condiții normale.</summary>
    public int ConditiiMunca { get; init; }
}

/// <summary>Vechimea în muncă la o dată (implicit data angajării).</summary>
public sealed record VechimeDate(int Ani, int Luni, int Zile, DateOnly? LaData = null);

/// <summary>Un spor acordat: suma (la sporurile cu sumă fixă) și perioada (gol = de la angajare / fără sfârșit).</summary>
public sealed record SporAcordatDate(long SporId, decimal Valoare = 0, DateOnly? DeLa = null, DateOnly? PanaLa = null);

public sealed class DateAngajare
{
    public DatePersonale Persoana { get; init; } = new();
    /// <summary>
    /// True când persoana are deja un contract în spital (cumul de funcții): se adaugă doar contractul, iar datele
    /// personale trimise se ignoră.
    /// </summary>
    public bool PersoanaExistenta { get; init; }
    /// <summary>Gol = următoarea marcă liberă.</summary>
    public long? Marca { get; init; }
    public DateOnly DataAngajare { get; init; }
    public DateContract Contract { get; init; } = new();
    public DateIncadrare Incadrare { get; init; } = new();
    public VechimeDate Vechime { get; init; } = new(0, 0, 0);
    public List<SporAcordatDate> Sporuri { get; init; } = [];
}

// ------------------------------------------------------------------ ce primește ecranul

public sealed record PersoanaIntretinereDto(long Id, string Nume, string Prenume, string Cnp, RudaIntretinere Ruda, bool InIntretinere, bool LaScoala);

public sealed record PersoanaDto(long Id, string Cnp, string Nume, string Prenume, string Sex, DateOnly? DataNasterii,
    string NumeAnterior, string Initiala, string SerieActIdentitate, string ActEliberatDe, DateOnly? DataActIdentitate,
    string Strada, string Numar, string Bloc, string Scara, string Etaj, string Apartament, string Localitate, string Judet,
    string Telefon, bool Pensionar, long? GradHandicapId, List<PersoanaIntretinereDto> PersoaneIntretinere)
{
    public bool PensieLimitaVarsta { get; init; }
    public bool ElevStudent { get; init; }
    /// <summary>Se trimite înapoi la modificare (<see cref="DatePersonale.Versiune"/>).</summary>
    public uint Versiune { get; init; }
}

public sealed record ContractDto(long NrContract, FelContract Fel, bool LocDeMuncaPrincipal, bool Temporar, DateOnly? DataAngajare,
    DateOnly? DataIncetare, string SursaFinantare, string CasaAsigurari, long? BancaId, string Banca, string ContBancar,
    long? SindicatId, bool FaraImpozit, bool FaraBonuri)
{
    /// <summary>Se trimite înapoi la modificare (<see cref="DateContract.Versiune"/>).</summary>
    public uint Versiune { get; init; }
}

public sealed record IncadrareDto(long Id, DateOnly DeLa, DateOnly? PanaLa, long? FunctieId, string Functie, long? LocMuncaId,
    long? RegimLucruId, decimal OrePeZi, CategorieOug63? CategorieOug63, string Specialitate, string Grad, int GradatieId, int GradId,
    int ConditiiMunca, decimal SalariuMartie2018);

public sealed record SalariuDto(long Id, DateOnly? DeLa, DateOnly? PanaLa, decimal Valoare);

public sealed record SporAcordatDto(long Id, long SporId, string Spor, decimal Valoare, DateOnly? DeLa, DateOnly? PanaLa);

public sealed record AltContractDto(long Marca, FelContract Fel, DateOnly? DataAngajare, DateOnly? DataIncetare);

public sealed record FisaAngajat(long Marca, PersoanaDto Persoana, ContractDto Contract, VechimeDate Vechime,
    List<IncadrareDto> Incadrari, List<SalariuDto> Salarii, List<SporAcordatDto> Sporuri, List<AltContractDto> AlteContracte);

public sealed record AngajatInLista(long Marca, string Nume, string Prenume, string Functie, string LocMunca, FelContract Fel,
    DateOnly? DataAngajare, DateOnly? DataIncetare);

/// <summary>Rezultatul căutării după CNP, înainte de angajare.</summary>
public sealed record PersoanaGasita(long Id, string Nume, string Prenume, List<AltContractDto> Contracte);
