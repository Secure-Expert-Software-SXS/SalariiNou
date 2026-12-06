using System.Text.Json;
using System.Text.Json.Nodes;
using Salarii.Calcul;
using Salarii.Date;
using Salarii.Import;

namespace Salarii.Teste.Golden;

/// <summary>
/// Importul în entitățile noului program nu pierde și nu schimbă nimic din ce folosește calculul: pentru fiecare
/// angajat activ, intrările motorului obținute prin entități sunt identice cu cele obținute direct din DBF, iar
/// rezultatele calculului sunt identice. (Cheia CNP e una de test, generată aici.)
/// </summary>
public class ImportEntitatiGoldenTeste(ITestOutputHelper iesire)
{
    private static readonly ProtectieCnp Protectie = new(ProtectieCnp.DinText(ProtectieCnp.CheieNoua()));

    private static readonly Lazy<(DateSpital Date, RaportImport Raport)> Import = new(() =>
    {
        var (legacy, _) = Golden.DateSauSari();
        var date = ImportEntitati.Importa(legacy, Protectie, out var raport);
        return (date, raport);
    });

    internal static readonly JsonSerializerOptions Json = new() { WriteIndented = false };

    [Fact]
    public void Raportul_de_import()
    {
        Golden.DateSauSari();
        var (date, raport) = Import.Value;
        iesire.WriteLine(raport.ToString());
        Assert.Equal(Golden.DateSauSari().Date.Fispers.Count, date.Contracte.Count());
    }

    [Fact]
    public void Casa_de_sanatate_si_conditiile_de_munca_vin_din_fisa_veche_cu_codurile_D112()
    {
        var (legacy, _) = Golden.DateSauSari();
        var contracte = Import.Value.Date.Contracte.ToDictionary(c => c.Marca);
        var case_ = legacy.CaseAsig.ToDictionary(c => c.DESCRIERE.Trim().ToUpperInvariant(), c => c.COD_FNUASS.Trim().ToUpperInvariant());
        string casaSpital = legacy.DateSoc.Single().CASAASIG.Trim().ToUpperInvariant();
        foreach (var f in legacy.Fispers)
        {
            var c = contracte[(long)f.MARCA];
            string nume = f.CASAASIGUR.Trim().ToUpperInvariant();
            string asteptat = nume.Length == 0 ? casaSpital : case_.GetValueOrDefault(nume, "");
            Assert.Equal(Salarii.Domeniu.NomenclatoareAnaf.EsteCasaSanatate(asteptat) ? asteptat : "", c.CasaAsigurari);
            Assert.Equal(f.CAS_SOC == 2 ? 19 : 0, c.Incadrari[0].ConditiiMunca);
        }
        // Copia are angajați cu fiecare dintre cele două feluri de case din programul vechi și angajați în condiții deosebite.
        Assert.Contains(contracte.Values, c => c.Incadrari[0].ConditiiMunca == 19);
        Assert.Contains(contracte.Values, c => c.CasaAsigurari == "_A");
    }

    [Fact]
    public void Datele_spitalului_pentru_declaratii_vin_din_date_soc()
    {
        var (legacy, _) = Golden.DateSauSari();
        var setari = Import.Value.Date.Setari.ToDictionary(s => s.Cod, s => s.Valoare);
        var soc = legacy.DateSoc.Single();
        Assert.Equal(soc.CASAASIG.Trim().ToUpperInvariant(), setari[Salarii.Domeniu.SetariSpital.CasaSanatateSpital]);
        Assert.Equal(soc.SNUME.Trim(), setari[Salarii.Domeniu.SetariSpital.DeclarantNume]);
        // Fiecare valoare importată trece verificarea ecranului de setări (cele greșite rămân goale).
        Assert.All(Import.Value.Date.Setari, s =>
            Assert.Null(Salarii.Domeniu.SetariSpital.Verifica(s.Cod, s.Valoare)));
    }

    [Fact]
    public void Parametrii_lunii_sunt_identici()
    {
        var (legacy, conversie) = Golden.DateSauSari();
        var nou = new ConversieMotor(Import.Value.Date, legacy.LunaCurenta, Protectie).Parametri;

        Assert.Equal(Text(conversie.Parametri with { Calendar = nou.Calendar }), Text(nou));
        for (var zi = legacy.LunaCurenta.AddYears(-2); zi < legacy.LunaCurenta.AddYears(1); zi = zi.AddDays(1))
        {
            Assert.True(conversie.Parametri.Calendar.EsteZiLucratoare(zi) == nou.Calendar.EsteZiLucratoare(zi), $"Calendarul diferă la {zi}.");
        }
    }

    [Fact]
    public void Intrarile_motorului_sunt_identice_pentru_fiecare_angajat_activ()
    {
        var (legacy, conversie) = Golden.DateSauSari();
        var nou = new ConversieMotor(Import.Value.Date, legacy.LunaCurenta, Protectie);
        var contracte = nou.ContracteActive.ToDictionary(c => c.Marca);
        var activi = legacy.Fispers.Where(f => f.ACTIV).ToList();
        Assert.Equal(activi.Select(f => f.MARCA).Order(), contracte.Keys.Order());

        var diferente = new List<string>();
        foreach (var f in activi)
        {
            var vechi = JsonSerializer.SerializeToNode(conversie.Intrare(f) with { CampuriFisa = new Dictionary<string, decimal>() }, Json)!.AsObject();
            var intrare = nou.Intrare(contracte[f.MARCA]);
            var noua = JsonSerializer.SerializeToNode(intrare with { CampuriFisa = new Dictionary<string, decimal>() }, Json)!.AsObject();
            foreach (var (camp, valoare) in vechi)
            {
                if (!JsonNode.DeepEquals(valoare, noua[camp]))
                {
                    diferente.Add($"marca {f.MARCA}, {camp}");
                }
            }
            // Câmpurile fișei folosite în formule au aceeași valoare.
            foreach (var (camp, valoare) in intrare.CampuriFisa)
            {
                if (conversie.Intrare(f).CampuriFisa[camp] != valoare)
                {
                    diferente.Add($"marca {f.MARCA}, CampuriFisa.{camp}");
                }
            }
        }
        foreach (var g in diferente.GroupBy(d => d[(d.IndexOf(", ", StringComparison.Ordinal) + 2)..]))
        {
            iesire.WriteLine($"{g.Key}: {g.Count()} angajați (ex. {g.First()})");
        }
        Assert.Empty(diferente);
    }

    [Fact]
    public void Calculul_prin_entitati_da_aceleasi_rezultate()
    {
        var (legacy, _) = Golden.DateSauSari();
        var asteptat = Golden.CalculeazaLunaSauSari();
        var luna = CalculeazaPrinEntitati(Import.Value.Date, legacy, Protectie);

        Assert.Equal(asteptat.Rezultate.Count, luna.Rezultate.Count);
        var vechi = asteptat.Rezultate.ToDictionary(x => x.Rezultat.Marca, x => Text(x.Rezultat));
        var diferite = luna.Rezultate.Where(r => vechi[r.Marca] != Text(r)).Select(r => r.Marca).ToList();
        iesire.WriteLine($"Rezultate identice: {luna.Rezultate.Count - diferite.Count} din {luna.Rezultate.Count}");
        Assert.Empty(diferite);
        Assert.Equal(asteptat.Probleme.Count, luna.Probleme.Count);
    }

    /// <summary>Calculul lunii pe datele din entități, cu aceeași presupunere despre carduri ca testele golden.</summary>
    internal static RezultatLuna CalculeazaPrinEntitati(DateSpital date, DateLegacy legacy, ProtectieCnp protectie)
    {
        var conversie = new ConversieMotor(date, legacy.LunaCurenta, protectie);
        bool faraCarduri = legacy.Fispers.All(f => string.IsNullOrWhiteSpace(f.NRCARD));
        var intrari = conversie.ContracteActive.Select(c =>
        {
            var intrare = conversie.Intrare(c);
            return faraCarduri ? intrare with { AreCard = true } : intrare;
        });
        return CalculLuna.Calculeaza(intrari, conversie.Parametri, conversie.CumulPeCnp);
    }

    /// <summary>
    /// JSON-ul valorii, cu numerele scrise la fel indiferent de zecimale (baza de date întoarce 5000.00, memoria 5000).
    /// </summary>
    internal static string Text<T>(T valoare) => Normalizeaza(JsonSerializer.SerializeToNode(valoare, Json))?.ToJsonString() ?? "null";

    /// <summary>Primul câmp care diferă între două valori (pentru mesajele testelor).</summary>
    internal static string? PrimaDiferenta<T>(T a, T b, string cale = "")
    {
        var x = JsonNode.Parse(Text(a));
        var y = JsonNode.Parse(Text(b));
        return Diferenta(x, y, cale);
    }

    private static string? Diferenta(JsonNode? x, JsonNode? y, string cale)
    {
        if (x is JsonObject ox && y is JsonObject oy)
        {
            return ox.Select(kv => Diferenta(kv.Value, oy[kv.Key], $"{cale}.{kv.Key}")).FirstOrDefault(d => d is not null);
        }
        if (x is JsonArray ax && y is JsonArray ay && ax.Count == ay.Count)
        {
            return ax.Select((v, i) => Diferenta(v, ay[i], $"{cale}[{i}]")).FirstOrDefault(d => d is not null);
        }
        return JsonNode.DeepEquals(x, y) ? null : $"{cale}: {x?.ToJsonString()} ≠ {y?.ToJsonString()}";
    }

    private static JsonNode? Normalizeaza(JsonNode? n)
    {
        switch (n)
        {
            case JsonObject o:
                foreach (var k in o.Select(kv => kv.Key).ToList())
                {
                    o[k] = Normalizeaza(o[k]?.DeepClone());
                }
                return o;
            case JsonArray a:
                for (int i = 0; i < a.Count; i++)
                {
                    a[i] = Normalizeaza(a[i]?.DeepClone());
                }
                return a;
            case JsonValue v when v.GetValueKind() == JsonValueKind.Number:
                return JsonValue.Create(v.GetValue<decimal>() / 1.000000000000000000000000000000000m);
            default:
                return n;
        }
    }
}
