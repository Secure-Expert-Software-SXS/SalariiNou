using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Salarii.Domeniu;

namespace Salarii.Date;

/// <summary>O valoare legală care se schimbă într-un spital la actualizarea centrală, scrisă ca pe ecran.</summary>
/// <param name="Ce">Parametrul („Salariul minim brut”) sau grila („Grila de impozit”).</param>
/// <param name="Inainte">Valoarea spitalului („—” = niciuna).</param>
/// <param name="Dupa">Valoarea centrală.</param>
public sealed record SchimbareParametruDto(string Ce, DateOnly DinLuna, string Inainte, string Dupa);

/// <summary>Ultima actualizare centrală a unui spital: când și ce s-a schimbat (pentru administratorul spitalului).</summary>
public sealed record ActualizareCentralaDto(DateTimeOffset Data, string Utilizator, List<SchimbareParametruDto> Schimbari);

/// <summary>Valorile legale centrale: șablonul național din program, cu valorile adăugate în administrare.</summary>
public sealed record ValoriCentrale(List<ParametruLegal> Parametri, List<TransaImpozit> GrilaImpozit, List<ProcentConcediuMedical> ProcenteConcediuMedical);

/// <summary>
/// Actualizarea centrală a parametrilor legali într-un spital: din prima lună deschisă, valorile spitalului (cele din
/// șablon, din import sau adăugate de spital) devin cele centrale; lunile închise nu se schimbă. Se trimit parametrii
/// din ecranul de parametri, grila de impozit și procentele concediului medical (pe codurile din șablon). Perioadele
/// de dinaintea valorilor centrale (ex. istoricul importat) rămân cum sunt.
/// </summary>
public static class ActualizareCentrala
{
    public const string Tabel = "parametri_legali";
    public const string Operatie = "Actualizare centrală a parametrilor legali";
    public const string Nimic = "—";

    private static readonly CultureInfo Ro = ValoriParametri.Ro;

    /// <summary>Prima zi care se poate schimba: după ultima lună închisă (fără luni închise: oricând).</summary>
    public static DateOnly PrimaZiDeschisa(SalariiDbContext db) =>
        db.Luni.AsNoTracking().Where(l => l.Inchisa).Max(l => (DateOnly?)l.Luna)?.AddMonths(1) ?? DateOnly.MinValue;

    /// <summary>
    /// Ce s-ar schimba în spital; cu <paramref name="scrie"/>, schimbările se fac (o singură salvare) și se notează
    /// într-un singur rând de jurnal, citit de ecranul parametrilor din spital.
    /// </summary>
    public static List<SchimbareParametruDto> Aplica(SalariiDbContext db, ValoriCentrale c, bool scrie, string utilizator)
    {
        var dinLuna = PrimaZiDeschisa(db);
        var schimbari = new List<SchimbareParametruDto>();
        bool modificat = false;

        var parametri = db.ParametriLegali.ToList().ToLookup(p => p.Cod);
        foreach (var def in DefinitiiParametri.Grupe.SelectMany(g => g.Parametri))
        {
            var central = c.Parametri.Where(p => p.Cod == def.Cod).ToList();
            if (central.Count == 0)
            {
                continue;
            }
            var spital = parametri[def.Cod].ToList();
            var din = Max(dinLuna, central.Min(p => p.ValabilDeLa));
            var dif = Perioade.Diferente(spital, central, din, p => Perioade.Cheie(p.Valoare));
            schimbari.AddRange(dif.Select(d => new SchimbareParametruDto(def.Denumire, d.DinLuna,
                d.Inainte.Count == 0 ? Nimic : ValoriParametri.Text(def, d.Inainte[0].Valoare),
                d.Dupa.Count == 0 ? Nimic : ValoriParametri.Text(def, d.Dupa[0].Valoare))));
            // O valoare pusă de spital se înlocuiește și când e aceeași (nu mai e „adăugată de spital”).
            bool marcate = spital.Any(p => p.AdaugatDeSpital && (p.ValabilPanaLa is null || p.ValabilPanaLa >= din));
            if (scrie && (dif.Count > 0 || marcate))
            {
                var (noi, scoase) = Perioade.Inlocuieste(spital, central, din,
                    p => $"{Perioade.Cheie(p.Valoare)}:{p.AdaugatDeSpital}",
                    p => new ParametruLegal { Cod = p.Cod, Valoare = p.Valoare });
                db.ParametriLegali.RemoveRange(scoase);
                db.ParametriLegali.AddRange(noi);
                modificat = true;
            }
        }

        if (c.GrilaImpozit.Count > 0)
        {
            var spital = db.GrilaImpozit.ToList();
            var din = Max(dinLuna, c.GrilaImpozit.Min(p => p.ValabilDeLa));
            var dif = Perioade.Diferente(spital, c.GrilaImpozit, din, CheieImpozit);
            schimbari.AddRange(dif.Select(d => new SchimbareParametruDto("Grila de impozit", d.DinLuna, Text(d.Inainte, TextImpozit), Text(d.Dupa, TextImpozit))));
            if (scrie && dif.Count > 0)
            {
                var (noi, scoase) = Perioade.Inlocuieste(spital, c.GrilaImpozit, din, CheieImpozit,
                    t => new TransaImpozit { VenitDeLa = t.VenitDeLa, VenitPanaLa = t.VenitPanaLa, Procent = t.Procent });
                db.GrilaImpozit.RemoveRange(scoase);
                db.GrilaImpozit.AddRange(noi);
                modificat = true;
            }
        }

        var procente = db.ProcenteConcediuMedical.ToList();
        foreach (var g in c.ProcenteConcediuMedical.GroupBy(p => p.CodIndemnizatie.Trim()).OrderBy(g => g.Key, StringComparer.Ordinal))
        {
            var central = g.ToList();
            var spital = procente.Where(p => p.CodIndemnizatie.Trim() == g.Key).ToList();
            var din = Max(dinLuna, central.Min(p => p.ValabilDeLa));
            var dif = Perioade.Diferente(spital, central, din, CheieProcentCm);
            schimbari.AddRange(dif.Select(d => new SchimbareParametruDto($"Procentele concediului medical, codul {g.Key}", d.DinLuna,
                Text(d.Inainte, TextProcentCm), Text(d.Dupa, TextProcentCm))));
            if (scrie && dif.Count > 0)
            {
                var (noi, scoase) = Perioade.Inlocuieste(spital, central, din, CheieProcentCm,
                    p => new ProcentConcediuMedical { CodIndemnizatie = p.CodIndemnizatie, ZileDeLa = p.ZileDeLa, ZilePanaLa = p.ZilePanaLa, Procent = p.Procent });
                db.ProcenteConcediuMedical.RemoveRange(scoase);
                db.ProcenteConcediuMedical.AddRange(noi);
                modificat = true;
            }
        }

        if (scrie && modificat)
        {
            // Valorile legale schimbate cer un calcul nou al lunilor deschise deja calculate: rândul de jurnal e o
            // modificare ca oricare alta pentru verificarea de la închidere.
            bool audit = db.AuditActiv;
            db.AuditActiv = false;
            db.SaveChanges();
            db.AuditActiv = audit;
            if (schimbari.Count == 0)
            {
                // S-a șters doar semnul „adăugat de spital” de pe valori egale cu cele centrale: calculul nu se schimbă.
                return schimbari;
            }
            db.Jurnal.Add(new JurnalAudit
            {
                Data = DateTimeOffset.UtcNow,
                Utilizator = utilizator,
                Tabel = Tabel,
                Cheie = dinLuna == DateOnly.MinValue ? "" : $"{dinLuna:yyyy-MM}",
                Operatie = Operatie,
                ValoriNoi = JsonSerializer.Serialize(schimbari),
            });
            db.SaveChanges();
        }
        return schimbari;
    }

    /// <summary>Ultima actualizare centrală care a schimbat ceva în spital (gol = niciuna).</summary>
    public static ActualizareCentralaDto? Ultima(SalariiDbContext db)
    {
        var j = db.Jurnal.AsNoTracking().Where(x => x.Tabel == Tabel && x.Operatie == Operatie).OrderByDescending(x => x.Id).FirstOrDefault();
        return j is null
            ? null
            : new ActualizareCentralaDto(j.Data, j.Utilizator, JsonSerializer.Deserialize<List<SchimbareParametruDto>>(j.ValoriNoi ?? "[]") ?? []);
    }

    private static DateOnly Max(DateOnly a, DateOnly b) => a > b ? a : b;

    private static string CheieImpozit(TransaImpozit t) =>
        $"{Perioade.Cheie(t.VenitDeLa)}-{Perioade.Cheie(t.VenitPanaLa)}:{Perioade.Cheie(t.Procent)}";

    private static string CheieProcentCm(ProcentConcediuMedical p) =>
        $"{p.CodIndemnizatie.Trim()}:{p.ZileDeLa}-{p.ZilePanaLa}:{Perioade.Cheie(p.Procent)}";

    private static string Text<T>(List<T> randuri, Func<T, string> text) => randuri.Count == 0 ? Nimic : string.Join("; ", randuri.Select(text));

    private static string TextImpozit(TransaImpozit t) =>
        $"{(t.Procent * 100).ToString("0.##", Ro)}% de la {t.VenitDeLa.ToString("#,##0", Ro)} la {t.VenitPanaLa.ToString("#,##0", Ro)} lei";

    private static string TextProcentCm(ProcentConcediuMedical p) =>
        $"{(p.Procent * 100).ToString("0.##", Ro)}% de la {p.ZileDeLa} la {p.ZilePanaLa} zile";
}
