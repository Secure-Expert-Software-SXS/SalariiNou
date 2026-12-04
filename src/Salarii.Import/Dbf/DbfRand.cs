namespace Salarii.Import.Dbf;

/// <summary>
/// Un rând dintr-un tabel DBF. Valorile se cer după numele coloanei, cu tipul așteptat;
/// dacă tipul din fișier nu se potrivește, se aruncă o eroare clară în loc să se ghicească.
/// O valoare .NULL. din FoxPro se întoarce ca valoarea „goală” a tipului (0, "", false, null).
/// </summary>
public sealed class DbfRand
{
    private readonly DbfTabel _tabel;
    private readonly object?[] _valori;

    internal DbfRand(DbfTabel tabel, int numarInregistrare, object?[] valori)
    {
        _tabel = tabel;
        NumarInregistrare = numarInregistrare;
        _valori = valori;
    }

    /// <summary>Poziția înregistrării în fișier (începe de la 1, ca RECNO() în FoxPro).</summary>
    public int NumarInregistrare { get; }

    public bool EsteNull(string coloana)
    {
        _tabel.Camp(coloana, out int i);
        return _valori[i] is null;
    }

    public string Text(string coloana) => (string?)Valoare(coloana, "C") ?? "";

    /// <summary>
    /// Câmp memo (tip M): textul e în fișierul .fpt alăturat, pe care importul nu îl citește încă.
    /// Întoarce mereu text gol; deocamdată niciun calcul nu are nevoie de memo-uri.
    /// </summary>
    public string Memo(string coloana)
    {
        _ = Valoare(coloana, "M");
        return "";
    }

    public decimal Numar(string coloana) => (decimal?)Valoare(coloana, "NFYB") ?? 0m;

    public long Intreg64(string coloana)
    {
        decimal v = Numar(coloana);
        if (v != decimal.Truncate(v))
        {
            throw Eroare(coloana, $"valoarea {v} nu e număr întreg");
        }
        return (long)v;
    }

    public int Intreg(string coloana) => (int?)Valoare(coloana, "I") ?? 0;

    public bool Logic(string coloana) => (bool?)Valoare(coloana, "L") ?? false;

    public DateOnly? Data(string coloana) => (DateOnly?)Valoare(coloana, "D");

    public DateTime? DataOra(string coloana) => (DateTime?)Valoare(coloana, "T");

    private object? Valoare(string coloana, string tipuriAcceptate)
    {
        var camp = _tabel.Camp(coloana, out int i);
        if (!tipuriAcceptate.Contains(camp.Tip))
        {
            throw Eroare(coloana, $"coloana are tipul '{camp.Tip}', nu unul din '{tipuriAcceptate}'");
        }
        return _valori[i];
    }

    private DbfException Eroare(string coloana, string motiv) =>
        new($"{_tabel.Nume}, înregistrarea {NumarInregistrare}, coloana {coloana}: {motiv}.");
}
