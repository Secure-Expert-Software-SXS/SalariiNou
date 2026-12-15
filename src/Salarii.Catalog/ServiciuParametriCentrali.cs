using Microsoft.EntityFrameworkCore;
using Salarii.Date;
using Salarii.Domeniu;

namespace Salarii.Catalog;

/// <param name="DinAdministrare">Valoarea a adăugat-o super-adminul (nu vine încă din șablonul programului).</param>
public sealed record PerioadaCentralaDto(DateOnly ValabilDeLa, DateOnly? ValabilPanaLa, decimal Valoare, bool DinAdministrare);

/// <param name="Valoare">Valoarea din luna curentă (gol = nu se aplică acum).</param>
public sealed record ParametruCentralDto(string Cod, string Denumire, string Unitate, decimal? Valoare, List<PerioadaCentralaDto> Istoric);

public sealed record GrupaParametriCentraliDto(string Titlu, List<ParametruCentralDto> Parametri);

/// <param name="Luna">Luna curentă (după ea se arată valoarea de acum).</param>
/// <param name="UltimaTrimitere">Când s-au trimis ultima dată valorile la spitale (gol = niciodată).</param>
public sealed record ParametriCentraliDto(DateOnly Luna, DateOnly InceputSablon, List<GrupaParametriCentraliDto> Grupe,
    DateTimeOffset? UltimaTrimitere, string? TrimisDe);

/// <param name="Valoare">Numărul, ca text („4.325”, „2,25”); pentru da/nu: 1 sau 0.</param>
/// <param name="DinLuna">Prima zi a lunii de la care se aplică.</param>
public sealed record ParametruCentralNouDate(string? Valoare, DateOnly? DinLuna);

/// <summary>Ce primește un spital la trimitere.</summary>
/// <param name="DinLuna">Prima lună deschisă a spitalului (gol = nu are luni închise).</param>
/// <param name="Observatie">De ce nu primește nimic (dezactivat, neconfigurat).</param>
public sealed record SpitalTrimitereDto(string Cod, string Nume, DateOnly? DinLuna, List<SchimbareParametruDto> Schimbari, string? Observatie);

public sealed record TrimitereDto(List<SpitalTrimitereDto> Spitale, DateTimeOffset? Data);

/// <summary>
/// Parametrii legali centrali (decizia din 2026-12-06, varianta C; pasul 5 al administrării, varianta B): valorile din
/// șablonul național al programului, plus cele adăugate de super-admin în ecranul de administrare, trimise la toate
/// spitalele active și configurate. La trimitere, fiecare spital primește valorile centrale din prima lui lună deschisă
/// (<see cref="ActualizareCentrala"/>); înainte, super-adminul vede pe fiecare spital ce se schimbă.
/// </summary>
public sealed class ServiciuParametriCentrali(CatalogDbContext catalog, ServiciuSpitale spitale)
{
    public const string TabelTrimitere = "trimitere_parametri";

    /// <summary>
    /// Valorile centrale: șablonul, cu valorile din administrare aplicate în ordinea în care s-au adăugat. Valorile din
    /// administrare sunt marcate cu <see cref="ParametruLegal.AdaugatDeSpital"/> (doar pentru ecranul de administrare).
    /// </summary>
    public ValoriCentrale Valori() => Valori(catalog);

    public static ValoriCentrale Valori(CatalogDbContext catalog)
    {
        var sablon = SablonNational.Incarca();
        var parametri = sablon.ParametriLegali;
        foreach (var p in parametri)
        {
            p.AdaugatDeSpital = false;
        }
        foreach (var a in catalog.ValoriParametriCentrale.AsNoTracking().OrderBy(a => a.Id).ToList())
        {
            // AdaugatDeSpital marchează aici valorile din administrare; la trimitere, spitalele le primesc nemarcate.
            var (noi, scoase) = Perioade.AdaugaValoare(parametri.Where(p => p.Cod == a.Cod).ToList(), a.Cod, a.DinLuna, a.Valoare, marcheaza: true);
            parametri.RemoveAll(scoase.Contains);
            parametri.AddRange(noi);
        }
        return new ValoriCentrale(parametri, sablon.GrilaImpozit, sablon.ProcenteConcediuMedical);
    }

    public ParametriCentraliDto Parametri()
    {
        var acum = DateOnly.FromDateTime(DateTime.Today);
        var luna = new DateOnly(acum.Year, acum.Month, 1);
        var valori = Valori().Parametri.ToLookup(p => p.Cod);
        var trimitere = UltimaTrimitere();
        return new ParametriCentraliDto(luna, SablonNational.Incarca().ValabilDeLa,
            DefinitiiParametri.Grupe.Select(g => new GrupaParametriCentraliDto(g.Titlu, g.Parametri.Select(d =>
            {
                var randuri = valori[d.Cod].OrderByDescending(p => p.ValabilDeLa).ToList();
                return new ParametruCentralDto(d.Cod, d.Denumire, d.Unitate, randuri.FirstOrDefault(p => p.ValabilLa(luna))?.Valoare,
                    randuri.Select(p => new PerioadaCentralaDto(p.ValabilDeLa, p.ValabilPanaLa, p.Valoare, p.AdaugatDeSpital)).ToList());
            }).ToList())).ToList(),
            trimitere?.Data, trimitere?.Utilizator);
    }

    /// <summary>
    /// O valoare nouă pentru toate spitalele, din luna aleasă (de la începutul șablonului încolo): ține până la următoarea
    /// schimbare deja programată. Ajunge în spitale doar la trimitere.
    /// </summary>
    public ParametruCentralDto AdaugaValoare(string cod, ParametruCentralNouDate d, string utilizator)
    {
        var def = ValoriParametri.Definitie(cod) ?? throw new CerereInvalidaException("Parametrul nu există. Reîncărcați pagina.");
        var inceput = SablonNational.Incarca().ValabilDeLa;
        var v = new Validare();
        decimal valoare = 0;
        if (ValoriParametri.CitesteNumar(d.Valoare) is not { } numar)
        {
            v.Adauga("valoare", def.Unitate == DefinitiiParametri.DaNu ? "Alegeți Da sau Nu." : "Scrieți un număr.");
        }
        else if (ValoriParametri.Verifica(def, numar) is { } eroare)
        {
            v.Adauga("valoare", eroare);
        }
        else
        {
            valoare = numar;
        }
        if (d.DinLuna is not { } dinLuna)
        {
            v.Adauga("dinLuna", "Alegeți luna de la care se aplică.");
        }
        else if (dinLuna.Day != 1 || dinLuna < inceput)
        {
            v.Adauga("dinLuna", $"Alegeți o lună din {inceput:MM.yyyy} încolo (de atunci are programul valorile legale).");
        }
        v.AruncaDacaAreProbleme();

        catalog.UtilizatorCurent = utilizator;
        catalog.ValoriParametriCentrale.Add(new ValoareParametruCentrala
        {
            Cod = cod, DinLuna = d.DinLuna!.Value, Valoare = valoare, Utilizator = utilizator, Data = DateTimeOffset.UtcNow,
        });
        catalog.SaveChanges();
        return Parametri().Grupe.SelectMany(g => g.Parametri).Single(p => p.Cod == cod);
    }

    /// <summary>Ce s-ar schimba în fiecare spital, fără să se scrie nimic.</summary>
    public TrimitereDto Verifica() => Ruleaza(scrie: false, "verificare");

    /// <summary>Trimite valorile centrale la toate spitalele active și configurate (fiecare spital într-o tranzacție).</summary>
    public TrimitereDto Trimite(string utilizator)
    {
        var r = Ruleaza(scrie: true, utilizator);
        catalog.UtilizatorCurent = utilizator;
        catalog.Jurnal.Add(new JurnalAudit
        {
            Data = r.Data!.Value,
            Utilizator = utilizator,
            Tabel = TabelTrimitere,
            Cheie = "",
            Operatie = $"Parametrii legali trimiși la spitale: {r.Spitale.Count(s => s.Schimbari.Count > 0)} cu schimbări, " +
                       $"{r.Spitale.Count(s => s.Observatie is null && s.Schimbari.Count == 0)} la zi",
        });
        catalog.SaveChanges();
        return r;
    }

    private TrimitereDto Ruleaza(bool scrie, string utilizator)
    {
        var valori = Valori();
        // Valorile adăugate în administrare ajung în spitale nemarcate (marcajul e doar al valorilor puse de spital).
        foreach (var p in valori.Parametri)
        {
            p.AdaugatDeSpital = false;
        }
        var lista = new List<SpitalTrimitereDto>();
        foreach (var s in catalog.Spitale.AsNoTracking().OrderBy(s => s.Nume).ToList())
        {
            if (!s.Activ)
            {
                lista.Add(new SpitalTrimitereDto(s.Cod, s.Nume, null, [],
                    s.DataStergere is null ? "Dezactivat: nu primește valorile." : "Datele au fost șterse."));
                continue;
            }
            // Un spital cu baza nefuncțională nu le mai oprește pe celelalte (auditul, R6): apare în listă cu motivul, iar o
            // trimitere nouă, după reparare, îl aduce la zi (operația se poate repeta).
            try
            {
                using var db = spitale.DeschideBaza(s, utilizator);
                if (!db.ParametriLegali.Any())
                {
                    lista.Add(new SpitalTrimitereDto(s.Cod, s.Nume, null, [],
                        "Nu e configurat încă: primește valorile centrale la configurarea din șablon sau la import."));
                    continue;
                }
                var din = ActualizareCentrala.PrimaZiDeschisa(db);
                using var tranzactie = scrie ? db.Database.BeginTransaction() : null;
                var schimbari = ActualizareCentrala.Aplica(db, valori, scrie, utilizator);
                tranzactie?.Commit();
                lista.Add(new SpitalTrimitereDto(s.Cod, s.Nume, din == DateOnly.MinValue ? null : din, schimbari, null));
            }
            catch (Exception e) when (e is Npgsql.NpgsqlException or InvalidOperationException or DbUpdateException)
            {
                lista.Add(new SpitalTrimitereDto(s.Cod, s.Nume, null, [],
                    "Baza spitalului nu a răspuns, deci nu a primit valorile. După ce se repară, trimiteți din nou (cele trimise rămân)."));
            }
        }
        return new TrimitereDto(lista, scrie ? DateTimeOffset.UtcNow : null);
    }

    private JurnalAudit? UltimaTrimitere() =>
        catalog.Jurnal.AsNoTracking().Where(j => j.Tabel == TabelTrimitere).OrderByDescending(j => j.Id).FirstOrDefault();
}
