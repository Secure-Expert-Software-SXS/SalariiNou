namespace Salarii.Domeniu;

// Persoane și contracte. O persoană (un CNP) poate avea mai multe contracte (cumul de funcții); fiecare contract are
// o marcă, ca în programul vechi. Ce se schimbă în timp (încadrarea, salariul tarifar, sporurile) stă pe perioade.

/// <summary>
/// O persoană. CNP-ul se păstrează doar criptat; amprenta (HMAC) servește la căutare și la cumulul pe CNP, fără să
/// permită reconstituirea lui. Cheile stau în afara bazei de date.
/// </summary>
public class Persoana
{
    public long Id { get; set; }
    /// <summary>Versiunea rândului (în PostgreSQL coloana de sistem xmin): o salvare peste date mai vechi se oprește.</summary>
    public uint Versiune { get; set; }
    public byte[] CnpCriptat { get; set; } = [];
    public byte[] CnpAmprenta { get; set; } = [];
    public string Nume { get; set; } = "";
    public string Prenume { get; set; } = "";
    public string NumeAnterior { get; set; } = "";
    public string Initiala { get; set; } = "";
    public string Sex { get; set; } = "";

    public string SerieActIdentitate { get; set; } = "";
    public string ActEliberatDe { get; set; } = "";
    public DateOnly? DataActIdentitate { get; set; }

    public string Strada { get; set; } = "";
    public string Numar { get; set; } = "";
    public string Bloc { get; set; } = "";
    public string Scara { get; set; } = "";
    public string Etaj { get; set; } = "";
    public string Apartament { get; set; } = "";
    public string Localitate { get; set; } = "";
    public string Judet { get; set; } = "";
    public string OficiuPostal { get; set; } = "";
    public string Telefon { get; set; } = "";

    /// <summary>Are o pensie (oricare); nu e asigurat la șomaj.</summary>
    public bool Pensionar { get; set; }
    /// <summary>
    /// Pensia e pentru limită de vârstă (doar cu <see cref="Pensionar"/>): exceptat de la baza minimă de CAS/CASS la timp
    /// parțial (art. 146 alin. 5^7 lit. d CF). Programul vechi avea doar „Pensionar” și îl scutea pe oricare; la import, „Da”
    /// devine limită de vârstă.
    /// </summary>
    public bool PensieLimitaVarsta { get; set; }
    /// <summary>Elev sau student într-o formă de școlarizare; sub 26 de ani e exceptat de la baza minimă (lit. a).</summary>
    public bool ElevStudent { get; set; }
    public long? GradHandicapId { get; set; }

    public List<PersoanaIntretinere> PersoaneIntretinere { get; set; } = [];
    public List<Contract> Contracte { get; set; } = [];
}

/// <summary>O persoană în întreținere sau un copil (dedang.dbf), pentru deducerea personală.</summary>
public class PersoanaIntretinere
{
    public long Id { get; set; }
    public long PersoanaId { get; set; }
    public string Nume { get; set; } = "";
    public string Prenume { get; set; } = "";
    public byte[] CnpCriptat { get; set; } = [];
    /// <summary>Tipul din programul vechi (ex. copil, soț/soție).</summary>
    public string Tip { get; set; } = "";
    /// <summary>PI: e în întreținere (contează la deducerea personală).</summary>
    public bool InIntretinere { get; set; }
    /// <summary>SCOALA = 1: copil înscris la școală (deducerea pentru copii din 2023).</summary>
    public bool LaScoala { get; set; }
}

/// <summary>Un contract de muncă (o marcă). Câmpurile de aici nu depind de lună.</summary>
public class Contract
{
    public long Id { get; set; }
    /// <summary>Versiunea rândului (în PostgreSQL coloana de sistem xmin): o salvare peste date mai vechi se oprește.</summary>
    public uint Versiune { get; set; }
    public long PersoanaId { get; set; }
    /// <summary>Marca din programul vechi; unică în spital.</summary>
    public long Marca { get; set; }
    public long NrContract { get; set; }
    /// <summary>„CONTRACT DE MUNCA”, „GARZI” …, ca în programul vechi.</summary>
    public string TipContract { get; set; } = "";
    /// <summary>„PRINCIPAL” sau „SECUNDAR”: deducerea personală se dă doar la locul de muncă principal.</summary>
    public string TipLocMunca { get; set; } = "PRINCIPAL";
    public DateOnly? DataAngajare { get; set; }
    public DateOnly? DataIncetare { get; set; }
    public bool Temporar { get; set; }
    public string SursaFinantare { get; set; } = "";
    /// <summary>Codul casei de sănătate din D112 (<see cref="NomenclatoareAnaf.CaseSanatate"/>, ex. „_B”).</summary>
    public string CasaAsigurari { get; set; } = "";

    /// <summary>Vechimea în muncă la o dată de referință (din ea se află vechimea în orice lună).</summary>
    public DateOnly? VechimeLaData { get; set; }
    public int VechimeAni { get; set; }
    public int VechimeLuni { get; set; }
    public int VechimeZile { get; set; }
    /// <summary>Orele de gardă care nu fac încă o zi întreagă de vechime (VECH_ORE).</summary>
    public decimal VechimeOre { get; set; }

    public long? BancaId { get; set; }
    /// <summary>Banca așa cum e scrisă în fișa veche (BANCA), păstrată și când nu se găsește în nomenclator.</summary>
    public string DenumireBanca { get; set; } = "";
    public string Sucursala { get; set; } = "";
    public string NrCard { get; set; } = "";

    public bool MembruSindicat { get; set; }
    public long? SindicatId { get; set; }

    /// <summary>NCALCIMP = 1: nu se calculează impozit.</summary>
    public bool FaraImpozit { get; set; }
    /// <summary>VBR_DEPMIN = 1: unitatea nu suportă diferența de CAS/CASS până la salariul minim.</summary>
    public bool VenitBrutDepasesteMinim { get; set; }
    /// <summary>FARA_BONUR: fără normă de hrană / tichete.</summary>
    public bool FaraBonuri { get; set; }

    /// <summary>Medic rezident: tipul bursei (null = fără bursă).</summary>
    public long? TipBursaId { get; set; }
    public string CodRezident { get; set; } = "";
    public string AnStudiu { get; set; } = "";

    public List<IncadrareContract> Incadrari { get; set; } = [];
    public List<SalariuTarifarContract> SalariiTarifare { get; set; } = [];
    public List<SporAcordat> Sporuri { get; set; } = [];
    public List<ValoareReferinta> ValoriReferinta { get; set; } = [];

    public List<ConcediuContract> Concedii { get; set; } = [];
    public List<CertificatMedical> CertificateMedicale { get; set; } = [];
    public List<OreSpecialeContract> OreSpeciale { get; set; } = [];
    public List<GardaEfectuata> Garzi { get; set; } = [];
    public List<PrimaAcordata> Prime { get; set; } = [];
    public List<RetinereContract> Retineri { get; set; } = [];
    public List<AjutorDeces> AjutoareDeces { get; set; } = [];
    public List<ValoriLunaContract> ValoriLuna { get; set; } = [];
    public List<RezultatLunaContract> Rezultate { get; set; } = [];
    public List<SumePlatiteAnterior> SumeAnterioare { get; set; } = [];
}

/// <summary>Încadrarea unui contract pe o perioadă: funcția, locul de muncă, regimul de lucru, gradația.</summary>
public class IncadrareContract
{
    public long Id { get; set; }
    public long ContractId { get; set; }
    public DateOnly ValabilDeLa { get; set; }
    public DateOnly? ValabilPanaLa { get; set; }

    public long? FunctieId { get; set; }
    /// <summary>Denumirea funcției ca în fișa veche (FUNCANG), păstrată și când nu există în nomenclator.</summary>
    public string DenumireFunctie { get; set; } = "";
    public long? LocMuncaId { get; set; }
    public long? RegimLucruId { get; set; }
    /// <summary>Orele pe zi ale regimului de lucru (OREREGLUC).</summary>
    public decimal OreRegimLucru { get; set; } = 8;
    public bool Salariu8Ore { get; set; } = true;
    public int GradId { get; set; }
    public int GradatieId { get; set; }
    /// <summary>Categoria OUG 63/2023 (TIPANG_O63); „ConformFunctie” = cea din nomenclatorul de funcții.</summary>
    public string TipAngajatOug63 { get; set; } = "";
    public string Specialitate { get; set; } = "";
    public string Grad { get; set; } = "";
    public bool Functionar { get; set; }
    /// <summary>
    /// Indicativul condițiilor de muncă din D112 (<see cref="NomenclatoareAnaf.ConditiiMunca"/>): 0 = normale. Locul
    /// de muncă îl stabilește, deci ține de încadrare (cu perioada ei).
    /// </summary>
    public int ConditiiMunca { get; set; }
    /// <summary>
    /// Salariul tarifar din martie 2018 pentru postul acesta (SALT201803 în fișa veche): baza gărzilor și a orelor
    /// suplimentare, de noapte și duble. 0 = necompletat.
    /// </summary>
    public decimal SalariuMartie2018 { get; set; }
}

/// <summary>Salariul tarifar al unui contract pe o perioadă (SalariiTarifare). Ordinea contează, ca în tabelul vechi.</summary>
public class SalariuTarifarContract
{
    public long Id { get; set; }
    public long ContractId { get; set; }
    public int Ordine { get; set; }
    public DateOnly? ValabilDeLa { get; set; }
    public DateOnly? ValabilPanaLa { get; set; }
    public decimal Valoare { get; set; }
}

/// <summary>Un spor acordat unui contract pe o perioadă (spang.dbf). Ordinea contează, ca în tabelul vechi.</summary>
public class SporAcordat
{
    public long Id { get; set; }
    public long ContractId { get; set; }
    public long SporId { get; set; }
    public int Ordine { get; set; }
    public DateOnly? ValabilDeLa { get; set; }
    public DateOnly? ValabilPanaLa { get; set; }
    /// <summary>Suma fixă acordată (spang.VALOARE).</summary>
    public decimal Valoare { get; set; }
    /// <summary>Orele lucrate în condițiile sporului (spang.NRORE, la sporul Covid).</summary>
    public decimal NrOre { get; set; }
}

/// <summary>
/// O indexare aplicată, cu salariile de dinainte și de după (JSON), ca ultima să se poată anula dintr-o mișcare dacă
/// procentul a fost greșit (auditul, U9). Modificările de salarii rămân oricum și în jurnalul de audit.
/// </summary>
public class IndexareAplicata : IFaraJurnalAudit
{
    public long Id { get; set; }
    public DateTimeOffset Data { get; set; }
    public string Utilizator { get; set; } = "";
    /// <summary>Data de la care s-a aplicat indexarea.</summary>
    public DateOnly DeLa { get; set; }
    /// <summary>Ce s-a făcut, în cuvintele jurnalului („Indexare cu 5% de la 01.10.2026: 12 angajați”).</summary>
    public string Descriere { get; set; } = "";
    /// <summary>JSON: salariile tarifare ale contractelor indexate și salariile funcțiilor, înainte de indexare.</summary>
    public string Inainte { get; set; } = "{}";
    /// <summary>JSON: aceleași, după indexare (anularea verifică întâi că nu s-au schimbat între timp).</summary>
    public string Dupa { get; set; } = "{}";
    public DateTimeOffset? AnulataLa { get; set; }
}
