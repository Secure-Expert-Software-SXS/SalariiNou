using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Salarii.Date;
using Salarii.Domeniu;
using Salarii.Servicii.Contabilitate;

namespace Salarii.Servicii;

public sealed record RandNotaDto(long Id, int Ordine, string Explicatie, string ContDebit, string ContCredit, string ArticolBugetar,
    List<string> Sume, bool Activ);

public sealed record RandNotaDate(string Explicatie, string ContDebit, string ContCredit, string? ArticolBugetar, List<string>? Sume,
    bool Activ = true);

/// <param name="Sume">Sumele care se pot alege, în ordinea din ecran (cu sporurile și reținerile spitalului).</param>
public sealed record DefinitieNotaDto(List<RandNotaDto> Randuri, List<SumaNota> Sume);

/// <summary>
/// Rândurile notei contabile de salarii ale spitalului: le modifică contabilul (explicația, conturile, articolul bugetar,
/// sumele adunate). Nu se șterg: un rând scos din notă rămâne, dezactivat. O sumă poate fi într-un singur rând activ,
/// altfel s-ar înregistra de două ori.
/// </summary>
public sealed partial class ServiciuNotaContabila(SalariiDbContext db)
{
    public DefinitieNotaDto Definitie()
    {
        var (sporuri, retineri) = Nomenclatoare();
        return new DefinitieNotaDto(Randuri(), SumeNota.Lista(sporuri, retineri));
    }

    public List<RandNotaDto> Randuri() =>
        db.RanduriNotaContabila.AsNoTracking().OrderBy(r => r.Ordine).ThenBy(r => r.Id).AsEnumerable().Select(Dto).ToList();

    public RandNotaDto Salveaza(long? id, RandNotaDate d)
    {
        var v = new Validare();
        var existent = id is { } x
            ? db.RanduriNotaContabila.Find(x) ?? throw new CerereInvalidaException("Rândul nu există (poate a fost modificat de altcineva). Reîncărcați lista.")
            : null;
        string explicatie = (d.Explicatie ?? "").Trim();
        v.Verifica(explicatie.Length > 0, "explicatie", "Scrieți explicația rândului (ex. „Personal – salarii de bază”).");
        v.Verifica(explicatie.Length <= 200, "explicatie", "Explicația poate avea cel mult 200 de litere.");
        string debit = (d.ContDebit ?? "").Trim(), credit = (d.ContCredit ?? "").Trim(), articol = (d.ArticolBugetar ?? "").Trim();
        v.Verifica(Cont().IsMatch(debit), "contDebit", "Scrieți contul debitor cu cifre și puncte (ex. 641.00.00).");
        v.Verifica(Cont().IsMatch(credit), "contCredit", "Scrieți contul creditor cu cifre și puncte (ex. 421.00.00.00).");
        v.Verifica(debit != credit || debit.Length == 0, "contCredit", "Contul creditor trebuie să fie altul decât cel debitor.");
        v.Verifica(articol.Length == 0 || Articol().IsMatch(articol), "articolBugetar",
            "Scrieți articolul bugetar ca în clasificație (ex. 10.01.01) sau lăsați-l gol.");

        var sume = (d.Sume ?? []).Select(c => c.Trim()).Where(c => c.Length > 0).Distinct().ToList();
        var (sporuri, retineri) = Nomenclatoare();
        v.Verifica(sume.Count > 0, "sume", "Alegeți cel puțin o sumă pe care o adună rândul.");
        foreach (var c in sume.Where(c => !SumeNota.Exista(c, sporuri, retineri)))
        {
            v.Adauga("sume", $"Suma „{c}” nu mai există (poate sporul sau reținerea a fost redenumită). Scoateți-o din listă.");
        }
        if (d.Activ)
        {
            var denumiri = SumeNota.Lista(sporuri, retineri).ToDictionary(s => s.Cod, s => s.Denumire);
            var altele = db.RanduriNotaContabila.AsNoTracking().Where(r => r.Activ && r.Id != (id ?? 0)).ToList();
            foreach (var c in sume)
            {
                if (altele.FirstOrDefault(r => r.Sume.Contains(c)) is { } alt)
                {
                    v.Adauga("sume", $"„{denumiri.GetValueOrDefault(c, c)}” e deja în rândul „{alt.Explicatie}”. " +
                        "O sumă se înregistrează într-un singur rând: scoateți-o de acolo sau de aici.");
                }
            }
        }
        v.AruncaDacaAreProbleme();

        var r = existent ?? NouRand();
        r.Explicatie = explicatie;
        r.ContDebit = debit;
        r.ContCredit = credit;
        r.ArticolBugetar = articol;
        r.Sume = sume;
        r.Activ = d.Activ;
        db.SaveChanges();
        return Dto(r);
    }

    /// <summary>Mută un rând cu o poziție mai sus sau mai jos în notă.</summary>
    public List<RandNotaDto> Muta(long id, bool sus)
    {
        var toate = db.RanduriNotaContabila.OrderBy(r => r.Ordine).ThenBy(r => r.Id).ToList();
        int i = toate.FindIndex(r => r.Id == id);
        if (i < 0)
        {
            throw new CerereInvalidaException("Rândul nu există (poate a fost modificat de altcineva). Reîncărcați lista.");
        }
        int j = sus ? i - 1 : i + 1;
        if (j >= 0 && j < toate.Count)
        {
            (toate[i], toate[j]) = (toate[j], toate[i]);
            // Ordinea se renumerotează din 10 în 10, ca un rând nou să poată fi pus oriunde.
            for (int k = 0; k < toate.Count; k++)
            {
                if (toate[k].Ordine != (k + 1) * 10)
                {
                    toate[k].Ordine = (k + 1) * 10;
                }
            }
            db.SaveChanges();
        }
        return Randuri();
    }

    /// <summary>
    /// Pune rândurile din șablonul național, pentru un spital care nu are încă nota (cele făcute înaintea ei). Cu rânduri
    /// existente nu face nimic: șablonul nu înlocuiește ce a lucrat contabilul.
    /// </summary>
    public List<RandNotaDto> PornesteDinSablon()
    {
        if (db.RanduriNotaContabila.Any())
        {
            throw new CerereInvalidaException("Nota are deja rânduri; șablonul se folosește doar la o notă goală.");
        }
        foreach (var r in SablonNational.Incarca().NotaContabila)
        {
            db.RanduriNotaContabila.Add(new RandNotaContabila
            {
                Id = r.Id, Ordine = r.Ordine, Explicatie = r.Explicatie, ContDebit = r.ContDebit, ContCredit = r.ContCredit,
                ArticolBugetar = r.ArticolBugetar, Sume = [.. r.Sume], Activ = r.Activ,
            });
        }
        db.SaveChanges();
        return Randuri();
    }

    private RandNotaContabila NouRand()
    {
        var existente = db.RanduriNotaContabila.Select(x => new { x.Id, x.Ordine }).ToList();
        var r = new RandNotaContabila
        {
            Id = existente.Select(x => x.Id).DefaultIfEmpty(0).Max() + 1,
            Ordine = existente.Select(x => x.Ordine).DefaultIfEmpty(0).Max() + 10,
        };
        db.RanduriNotaContabila.Add(r);
        return r;
    }

    private (Dictionary<long, string> Sporuri, Dictionary<long, string> Retineri) Nomenclatoare() =>
        (db.Sporuri.AsNoTracking().Select(s => new { s.Id, s.Denumire }).AsEnumerable().ToDictionary(s => s.Id, s => Text.Prima(s.Denumire.Trim())),
         db.TipuriRetinere.AsNoTracking().Select(s => new { s.Id, s.Denumire }).AsEnumerable().ToDictionary(s => s.Id, s => Text.Prima(s.Denumire.Trim())));

    private static RandNotaDto Dto(RandNotaContabila r) =>
        new(r.Id, r.Ordine, r.Explicatie, r.ContDebit, r.ContCredit, r.ArticolBugetar, [.. r.Sume], r.Activ);

    [GeneratedRegex(@"^\d{3,4}(\.\d{1,4})*$")]
    private static partial Regex Cont();

    [GeneratedRegex(@"^\d{2}(\.\d{2}){1,3}$")]
    private static partial Regex Articol();
}
