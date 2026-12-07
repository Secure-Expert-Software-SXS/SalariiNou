namespace Salarii.Domeniu;

/// <summary>
/// Un rând din definiția notei contabile de salarii a spitalului (notecontabile_definire.dbf): ce sume ale lunii adună
/// și pe ce conturi se înregistrează. Pornește din șablonul național și îl modifică contabilul; nu se șterge, se
/// dezactivează.
/// </summary>
public class RandNotaContabila
{
    public long Id { get; set; }
    /// <summary>Ordinea în notă.</summary>
    public int Ordine { get; set; }
    public string Explicatie { get; set; } = "";
    /// <summary>Contul debitor, cu analitice (ex. „641.00.00”).</summary>
    public string ContDebit { get; set; } = "";
    public string ContCredit { get; set; } = "";
    /// <summary>Articolul din clasificația bugetară (ex. „10.01.01”); gol dacă nu e cazul.</summary>
    public string ArticolBugetar { get; set; } = "";
    /// <summary>
    /// Codurile sumelor adunate (din lista <c>SumeNota</c>: „SalariiTarifare”, „Cas”, „spor:12”, „retinere:*” ...).
    /// </summary>
    public List<string> Sume { get; set; } = [];
    public bool Activ { get; set; } = true;
}
