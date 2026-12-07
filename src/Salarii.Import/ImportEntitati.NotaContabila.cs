using System.Globalization;
using Salarii.Domeniu;
using Salarii.Import.Tabele;

namespace Salarii.Import;

public static partial class ImportEntitati
{
    /// <summary>
    /// Sumele notei vechi (UniqueId din notecontabile_struct.dbf, folosite în FORMULA) → codurile sumelor din noul program
    /// (<c>Salarii.Servicii.Contabilitate.SumeNota</c>). Sporurile și reținerile cu nume („SporTure”, „Oamr”) se
    /// traduc prin setările vechi care le dădeau tipul (<see cref="SporDinSetare"/>, <see cref="RetinereDinSetare"/>).
    /// Lista goală = suma nu mai există (contribuțiile desființate din 2018, suma compensatorie din 2018, CAS-ul pe
    /// norma de hrană, care acum e în CAS-ul salariaților).
    /// Sursa: legacy/forms/generare_state_plata.scx.txt (~225–310), unde se socoteau sumele.
    /// </summary>
    private static readonly Dictionary<string, string[]> SumeNotaVeche = new(StringComparer.OrdinalIgnoreCase)
    {
        ["SalarBaza"] = ["SalariiTarifare"],
        ["IndConducere"] = ["IndemnizatiiConducere"],
        ["SalMerit"] = ["SalariiMerit"],
        ["SporVechime"] = ["SporVechime"],
        // Restul sporurilor: cele care nu au rândul lor (și, dacă nu e rând de „spor 3 ture”, sporul suplimentar).
        ["AlteSporuri"] = ["spor:*"],
        // Val3Ture = Sp_15_Val, sporul suplimentar: în noul program e în „alte sporuri și rotunjiri”.
        ["Spor3Ture"] = ["SporuriAlte"],
        ["OreSuplimentare"] = ["OreSuplimentare"],
        ["OreMajorate"] = ["OreDublu"],
        ["OreNoapte"] = ["OreNoapte"],
        ["Garzi"] = ["Garzi"],
        ["Diverse"] = ["AlteVenituri"],
        // ValCO = IndCO + Val_CE + Val_CoZLCS: concediul de odihnă și zilele libere plătite.
        ["ConcediuOdihna"] = ["ConcediiOdihna", "ZileLiberePlatite"],
        ["Prime"] = ["Prime", "Premii"],
        ["DiferenteSalarii"] = ["Diferente"],
        ["CmUnitate"] = ["CmSpital"],
        ["CmAsigurari"] = ["CmFnuass"],
        ["CmFdAccident"] = ["CmFaambp"],
        ["NormaHranaAngajat"] = ["IndemnizatieHrana"],
        ["IndemnizatieGarzi_Oug63_2023"] = ["Oug63Garzi"],
        ["IndemnizatieAsistenti_Oug63_2023"] = ["Oug63Asistenti"],
        ["IndemnizatieZileRepaosSaptamanal_Oug63_2023"] = ["Oug63ZileRepaus"],
        ["SumaCompansatorie201802"] = [],

        ["CasAngajat"] = ["Cas"],
        ["CassAngajat"] = ["Cass"],
        ["SomajAngajat"] = ["Somaj"],
        ["CasAngajatNh"] = [],
        ["CassAngajatNh"] = [],
        ["SomajAngajatNh"] = [],
        ["ImpozitSalariuAngajat"] = ["Impozit"],
        ["ImpozitBmAngajat"] = ["ImpozitTichete"],
        ["ImpozitNhAngajat"] = ["ImpozitHrana"],
        ["Sindicat"] = ["Sindicat"],
        ["AlteRetineri"] = ["retinere:*", "AlteRetineri"],
        ["DiferenteNet"] = ["SumeAdaugate"],

        ["TicheteMasa"] = ["TicheteVouchere"],
        ["ContrUnitateAsiguratorieFdMunca"] = ["Cam"],
        ["CasUnitate_CondDeosebite"] = ["CasConditiiDeosebite"],
        ["CasUnitate_CondSpeciale"] = ["CasConditiiSpeciale"],
        ["CasAngajatorAferentAngajat"] = ["CasPlatitDeSpital"],
        ["CassAngajatorAferentAngajat"] = ["CassPlatitDeSpital"],
        ["CasUnitate"] = [],
        ["SomajUnitate"] = [],
        ["CassUnitate"] = [],
        ["FondAccidenteUnitate"] = [],
        ["FnuassUnitate"] = [],
        ["FondRiscUnitate"] = [],
        // Contribuția la fondul de handicap nu e încă socotită de program (docs/13-recapitulatie-si-nota-contabila.md).
        ["FondHandicap"] = [],
    };

    /// <summary>
    /// Sporurile cu rândul lor în nota veche: setările care dau tipul sporurilor adunate (Sp8a = sporurile cu tipul din
    /// setarea 54 etc.; tipul e coloana TIP din sporuri.dbf, nu codul sporului).
    /// </summary>
    private static readonly Dictionary<string, int[]> SporDinSetare = new(StringComparer.OrdinalIgnoreCase)
    {
        ["SporConditii"] = [54],
        ["SporTure"] = [55],
        ["TitluStiintific"] = [56],
        ["SporHandicap"] = [134],
        ["SporCond75"] = [136, 137],
        ["IndemnizatieClinica"] = [142],
    };

    /// <summary>
    /// Reținerile cu rândul lor: setările care le dădeau tipul, plus codurile scrise direct în programul vechi
    /// (popririle 11, pensia C 20, imobil 18, CEC 13).
    /// </summary>
    private static readonly Dictionary<string, (int[] Setari, long[] Coduri)> RetinereDinSetare = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Oamr"] = ([10, 97], []),
        ["Cmr"] = ([4], []),
        ["Dentisti"] = ([3], []),
        ["Fsmapr"] = ([12], []),
        ["Biologi"] = ([5], []),
        ["Popriri"] = ([7], [11]),
        ["PensiiM"] = ([1], []),
        ["PensiiC"] = ([], [20]),
        ["Car"] = ([2, 95], []),
        ["Chirii"] = ([9], []),
        ["Rate"] = ([65], []),
        ["Imobil"] = ([], [18]),
        ["RateCec"] = ([], [13]),
        ["PensieFacultativa"] = ([94], []),
    };

    /// <summary>
    /// Rândurile notei contabile ale spitalului, din programul vechi: explicația, conturile și articolul rămân ale
    /// spitalului; sumele se traduc în codurile noi. Ce nu se poate traduce se spune în raport: rândurile contribuțiilor
    /// desființate se lasă deoparte, iar CAS-ul și CASS-ul salariaților puse pe conturile celeilalte contribuții (431.02 e
    /// CAS, 431.04 e CASS) se mută pe contul lor. Fără rânduri vechi, spitalul pornește din șablonul național.
    /// </summary>
    private static List<RandNotaContabila> NotaContabila(DateLegacy d, List<Spor> sporuri, List<TipRetinere> tipuriRetinere, RaportImport r)
    {
        if (d.NoteContabileDefinire.Count == 0)
        {
            r.Observatii.Add("Nota contabilă: programul vechi nu are rânduri; spitalul pornește din șablonul național (ecranul „Notă contabilă”).");
            return [];
        }
        var articole = d.Articole.GroupBy(a => a.IID).ToDictionary(g => g.Key, g => g.First().ARTICOL.Trim());
        var idRetineri = tipuriRetinere.Select(t => t.Id).ToHashSet();
        long? IdSetare(int numar) => d.Setare(numar) is { } s
            ? s.VAL_N != 0 ? (long)s.VAL_N : long.TryParse(s.VAL_C.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out long v) ? v : null
            : null;

        var vechi = d.NoteContabileDefinire.OrderBy(x => x.ORDINE).ThenBy(x => x.IID).ToList();
        var toate = vechi.SelectMany(x => x.FORMULA.Split('+', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var randuri = new List<RandNotaContabila>();
        var faraCorespondent = new List<string>();
        var necunoscute = new List<string>();
        bool inversate = false;
        foreach (var x in vechi)
        {
            string explicatie = x.EXPLICATII.Trim(), formula = x.FORMULA.Trim();
            if (formula.IndexOfAny(['-', '*', '/', '(', ',', ';']) >= 0)
            {
                necunoscute.Add($"„{explicatie}” (formula {formula})");
                continue;
            }
            var sume = new List<string>();
            foreach (var bucata in formula.Split('+', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (SumeNotaVeche.TryGetValue(bucata, out var coduri))
                {
                    sume.AddRange(coduri);
                    if (bucata.Equals("AlteSporuri", StringComparison.OrdinalIgnoreCase) && !toate.Contains("Spor3Ture"))
                    {
                        sume.Add("SporuriAlte");
                    }
                }
                else if (SporDinSetare.TryGetValue(bucata, out var setari))
                {
                    var tipuri = setari.Select(IdSetare).OfType<long>().Where(t => t != 0).ToHashSet();
                    sume.AddRange(sporuri.Where(sp => tipuri.Contains(sp.Tip)).Select(sp => "spor:" + sp.Id));
                }
                else if (RetinereDinSetare.TryGetValue(bucata, out var ret))
                {
                    sume.AddRange(ret.Setari.Select(IdSetare).OfType<long>().Concat(ret.Coduri).Where(idRetineri.Contains)
                        .Select(id => "retinere:" + id));
                }
                else if (bucata.Equals("AvansAngajat", StringComparison.OrdinalIgnoreCase) || bucata.Equals("AvansCo", StringComparison.OrdinalIgnoreCase))
                {
                    bool co = bucata.Equals("AvansCo", StringComparison.OrdinalIgnoreCase);
                    sume.AddRange(tipuriRetinere.Where(t => co ? t.AvansConcediu : t.Avans).Select(t => "retinere:" + t.Id));
                }
                else
                {
                    necunoscute.Add($"„{explicatie}” (suma {bucata})");
                }
            }
            string credit = x.CONT_CR.Trim();
            // CAS-ul salariaților se înregistrează în 431.02, CASS-ul în 431.04 (planul de conturi al instituțiilor publice).
            if (sume is ["Cas"] && credit.StartsWith("431.04", StringComparison.Ordinal))
            {
                (sume[0], inversate) = ("Cass", true);
            }
            else if (sume is ["Cass"] && credit.StartsWith("431.02", StringComparison.Ordinal))
            {
                (sume[0], inversate) = ("Cas", true);
            }
            sume = sume.Distinct().ToList();
            if (sume.Count == 0)
            {
                faraCorespondent.Add($"„{explicatie}”");
                continue;
            }
            randuri.Add(new RandNotaContabila
            {
                Id = x.IID,
                Ordine = x.ORDINE,
                Explicatie = explicatie,
                ContDebit = x.CONT_DB.Trim(),
                ContCredit = credit,
                ArticolBugetar = articole.GetValueOrDefault(x.ARTICOLID, ""),
                Sume = sume,
            });
        }

        // O sumă se înregistrează într-un singur rând: rămâne în primul.
        var folosite = new HashSet<string>();
        foreach (var rand in randuri)
        {
            var dubluri = rand.Sume.Where(c => !folosite.Add(c)).ToList();
            if (dubluri.Count > 0)
            {
                rand.Sume = rand.Sume.Except(dubluri).ToList();
                r.Observatii.Add($"Nota contabilă: din rândul „{rand.Explicatie}” am scos sumele aflate deja într-un rând de mai sus ({string.Join(", ", dubluri)}).");
            }
        }
        foreach (var gol in randuri.Where(x => x.Sume.Count == 0).ToList())
        {
            randuri.Remove(gol);
            faraCorespondent.Add($"„{gol.Explicatie}”");
        }

        if (inversate)
        {
            r.Observatii.Add("Nota contabilă: în programul vechi, CAS-ul salariaților era adunat pe rândul contului 431.04 (CASS) și CASS-ul " +
                "pe rândul contului 431.02 (CAS); la import fiecare a fost pus pe contul lui.");
        }
        if (faraCorespondent.Count > 0)
        {
            r.Observatii.Add("Nota contabilă: rânduri lăsate deoparte, pentru sume care nu mai există (contribuții desființate din 2018, " +
                $"CAS-ul separat pe norma de hrană, fondul de handicap încă nesocotit): {string.Join(", ", faraCorespondent)}.");
        }
        if (necunoscute.Count > 0)
        {
            r.Observatii.Add($"Nota contabilă: sume pe care nu le-am putut traduce (verificați rândurile în ecran): {string.Join(", ", necunoscute)}.");
        }
        r.Numara("note_contabile_randuri", randuri.Count);
        return randuri;
    }
}
