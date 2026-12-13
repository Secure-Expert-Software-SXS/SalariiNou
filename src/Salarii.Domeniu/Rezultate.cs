namespace Salarii.Domeniu;

/// <summary>
/// Rezultatul calculului unui contract într-o lună. Sumele principale sunt coloane (pentru liste, state, declarații);
/// rezultatul complet al motorului (toate sumele, inclusiv pe certificat, gardă, reținere) se păstrează ca JSON,
/// împreună cu versiunea motorului care l-a produs. După închiderea lunii rândul nu se mai modifică.
/// </summary>
public class RezultatLunaContract
{
    public long Id { get; set; }
    public long ContractId { get; set; }
    /// <summary>Prima zi a lunii.</summary>
    public DateOnly Luna { get; set; }

    public decimal SalariuBaza { get; set; }
    /// <summary>Zilele lucrate (folosite la media pentru concediul de odihnă din lunile următoare).</summary>
    public decimal ZileLucrate { get; set; }
    /// <summary>
    /// Zilele lucrătoare ale lunii, de concediu de odihnă și de concediu medical plătit (ORELUCRATO, ORECO, ORECM):
    /// intră în baza de calcul a concediilor medicale din lunile următoare.
    /// </summary>
    public decimal ZileLucratoareLuna { get; set; }
    public decimal ZileConcediuOdihna { get; set; }
    public decimal ZileConcediuMedical { get; set; }
    public decimal VenitBrut { get; set; }
    public decimal BazaCas { get; set; }
    public decimal Cas { get; set; }
    public decimal BazaCass { get; set; }
    public decimal Cass { get; set; }
    public decimal Somaj { get; set; }
    public decimal VenitNet { get; set; }
    public decimal DeducerePersonala { get; set; }
    public decimal BazaImpozit { get; set; }
    public decimal Impozit { get; set; }
    public decimal TotalRetineri { get; set; }
    public decimal DePlata { get; set; }
    public decimal SumaCard { get; set; }
    public decimal RestPlata { get; set; }

    /// <summary>Rezultatul complet al motorului de calcul, ca JSON.</summary>
    public string RezultatComplet { get; set; } = "{}";
    public string VersiuneMotor { get; set; } = "";
    public DateTimeOffset DataCalcul { get; set; }
}

/// <summary>
/// Ce a plătit spitalul unui contract într-o lună cu programul de dinainte (prima lună de verificare): se compară cu
/// calculul programului nou. Vine din programul vechi (rezultatele lunii curente, la import) sau dintr-un fișier Excel.
/// O sumă goală nu se compară.
/// </summary>
public class SumePlatiteAnterior
{
    public const string SursaProgramVechi = "Programul vechi", SursaExcel = "Fișier Excel";

    public long Id { get; set; }
    public long ContractId { get; set; }
    /// <summary>Prima zi a lunii.</summary>
    public DateOnly Luna { get; set; }
    public string Sursa { get; set; } = "";
    public DateTimeOffset DataIncarcarii { get; set; }

    public decimal? VenitBrut { get; set; }
    public decimal? Cas { get; set; }
    public decimal? Cass { get; set; }
    public decimal? Impozit { get; set; }
    public decimal? TotalRetineri { get; set; }
    public decimal? DePlata { get; set; }
    /// <summary>Doar din programul vechi: explică diferențele cunoscute (greșelile corectate după lege).</summary>
    public decimal? Sindicat { get; set; }
    public decimal? DeducerePersonala { get; set; }
}

/// <summary>O problemă semnalată la calculul lunii (gradație greșită, rest de plată negativ, marcă necalculată …).</summary>
public class ProblemaLuna
{
    public long Id { get; set; }
    public DateOnly Luna { get; set; }
    public long Marca { get; set; }
    public string Tip { get; set; } = "";
    public string Mesaj { get; set; } = "";
}

/// <summary>
/// Rândurile care nu sunt date salariale și nu intră în jurnalul modificărilor (de exemplu jurnalul copiilor de
/// siguranță, scris de program, nu de utilizatori).
/// </summary>
public interface IFaraJurnalAudit;

/// <summary>
/// O modificare de date: cine, când, ce tabel și rând, valorile vechi și noi (JSON). Rândurile se adaugă automat la
/// fiecare salvare și nu se modifică niciodată.
/// </summary>
public class JurnalAudit
{
    public long Id { get; set; }
    public DateTimeOffset Data { get; set; }
    public string Utilizator { get; set; } = "";
    public string Tabel { get; set; } = "";
    /// <summary>Cheia rândului (ex. „17”).</summary>
    public string Cheie { get; set; } = "";
    /// <summary>„Adaugare”, „Modificare” sau „Stergere”.</summary>
    public string Operatie { get; set; } = "";
    public string? ValoriVechi { get; set; }
    public string? ValoriNoi { get; set; }
}

/// <summary>
/// O declarație D112 descărcată din program (inițială sau rectificativă), ca rectificativa de mai târziu să arate ce
/// schimbă și să treacă CNP-ul sau numele declarate greșit. Rândul e el însuși o urmă a descărcării (cine, când), deci nu
/// mai intră în jurnalul de audit; nu schimbă calculul.
/// </summary>
public class DeclaratieD112Descarcata : IFaraJurnalAudit
{
    public long Id { get; set; }
    /// <summary>Prima zi a lunii declarate.</summary>
    public DateOnly Luna { get; set; }
    public bool Rectificativa { get; set; }
    /// <summary>Motivul rectificativei (tip_rec din structura ANAF); null la cea obișnuită și la inițială.</summary>
    public int? TipRec { get; set; }
    public DateTimeOffset Data { get; set; }
    public string Utilizator { get; set; } = "";
    public string NumeFisier { get; set; } = "";
    public decimal TotalPlata { get; set; }
    /// <summary>JSON: obligațiile de plată (cod, datorat, de plată).</summary>
    public string Obligatii { get; set; } = "[]";
    /// <summary>JSON: asigurații (mărcile, CNP-ul criptat, numele, prenumele, amprenta datelor declarate).</summary>
    public string Asigurati { get; set; } = "[]";
}
