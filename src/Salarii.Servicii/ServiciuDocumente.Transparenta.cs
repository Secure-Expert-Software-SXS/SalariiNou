using Microsoft.EntityFrameworkCore;
using Salarii.Calcul;
using Salarii.Date;
using Salarii.Domeniu;
using Salarii.Servicii.Contabilitate;
using Salarii.Servicii.Documente;

namespace Salarii.Servicii;

// Transparența veniturilor salariale (Legea-cadru nr. 153/2017 art. 33 alin. 1): lista funcțiilor spitalului, publicată pe
// 31 martie și 30 septembrie, cu salariul de bază, sporurile și celelalte drepturi (tipul, baza de calcul, cota, valoarea
// brută și temeiul legal), indemnizația de hrană, voucherele de vacanță și limitările venitului. Pe funcții, fără nume
// (programul vechi scotea câte un rând pe angajat, cu numele, deci lista nu se putea publica așa).
public sealed partial class ServiciuDocumente
{
    /// <summary>
    /// Lista funcțiilor din calculul păstrat al lunii: un rând pe funcție și grad (la conducere) sau gradație, cu salariile de
    /// bază la normă întreagă (de la–până la) și drepturile plătite în lună celor cu acea funcție.
    /// </summary>
    private ListaLunara Transparenta(LunaContabila date, IReadOnlyList<ContractLuna> contracte, string filtru)
    {
        var l = date.Luna;
        var setari = SetariLuna.Curente(db.Setari.AsNoTracking().ToList());
        string Temei(string cod) => setari.Text(cod).Trim() is { Length: > 0 } t ? t : "temeiul legal nu e completat (Setări, Transparența veniturilor salariale)";
        var setariLuna = new SetariLuna(db.Setari.AsNoTracking().ToList(), l);
        decimal hranaLunara = decimal.TryParse(setariLuna.Text(SetariSpital.NormaHranaLunara), System.Globalization.NumberStyles.Number,
            System.Globalization.CultureInfo.InvariantCulture, out var h) ? h : 0;
        decimal procentOreDuble = decimal.TryParse(setariLuna.Text(SetariSpital.ProcentOreDuble), System.Globalization.NumberStyles.Number,
            System.Globalization.CultureInfo.InvariantCulture, out var pd) ? pd : 100;

        var dupaMarca = db.Contracte.AsNoTracking().Include(c => c.Incadrari).ToDictionary(c => c.Marca);
        var functii = db.Functii.AsNoTracking().ToDictionary(f => f.Id);
        var grade = db.Grade.AsNoTracking().ToDictionary(g => (long)g.Id, g => g.Denumire.Trim());
        var gradatii = db.Gradatii.AsNoTracking().ToDictionary(g => g.Id, g => g.Denumire.Trim());
        var sporuri = db.Sporuri.AsNoTracking().ToDictionary(s => s.Id);
        var tipuriGarda = db.TipuriGarda.AsNoTracking().ToDictionary(t => t.Id);

        // Funcția și treapta (gradul la conducere, gradația la execuție) de la sfârșitul lunii.
        (string Functie, string Treapta) Incadrare(ContractLuna c)
        {
            var inc = dupaMarca.TryGetValue(c.Marca, out var ct) ? LuniSpital.IncadrareLa(ct, l.AddMonths(1).AddDays(-1)) ?? LuniSpital.IncadrareLa(ct, l) : null;
            if (inc is null)
            {
                return ("Fără încadrare", "");
            }
            var f = inc.FunctieId is { } id ? functii.GetValueOrDefault(id) : null;
            string functie = Text.Prima(f?.Denumire.Trim() is { Length: > 0 } d ? d : inc.DenumireFunctie.Trim());
            string treapta = f?.Conducere == true ? grade.GetValueOrDefault(inc.GradId, "") : gradatii.GetValueOrDefault(inc.GradatieId, "");
            return (functie.Length > 0 ? functie : "Fără funcție", treapta);
        }

        var grupe = contracte.Select(c => (Contract: c, Inc: Incadrare(c)))
            .GroupBy(x => x.Inc)
            .OrderBy(g => g.Key.Functie, StringComparer.Create(Ro, ignoreCase: true))
            .ThenBy(g => g.Key.Treapta, StringComparer.Create(Ro, ignoreCase: true))
            .ToList();
        var randuri = new List<RandLista>();
        foreach (var g in grupe)
        {
            var rez = g.Select(x => x.Contract.Rezultat).ToList();
            var salarii = rez.Select(r => r.Plata.SalariuIncadrare).Where(s => s > 0).ToList();
            var drepturi = new List<string>();

            // Sporurile din nomenclator plătite în lună celor cu funcția: procentul din salariul de bază (valoarea la normă
            // întreagă, din salariul fiecăruia) sau suma fixă plătită.
            foreach (var sporId in rez.SelectMany(r => r.SporuriCalculate).Where(s => s.Valoare != 0).Select(s => s.SporId).Distinct())
            {
                var s = sporuri.GetValueOrDefault(sporId);
                string nume = s is null ? $"Sporul {sporId}" : Text.Prima(s.Denumire.Trim());
                string temei = s?.TemeiLegal.Trim() is { Length: > 0 } t ? t : "temeiul legal nu e completat (Nomenclatoare, Sporuri)";
                var cu = rez.Where(r => r.SporuriCalculate.Any(x => x.SporId == sporId && x.Valoare != 0)).ToList();
                string inBaza = s?.IntraInSalariulDeBaza == true ? ", inclus în salariul de bază" : "";
                if (s is not null && s.Procent > 0 && Vocabular.ModSpor(s.ModCalcul) == ModCalculSpor.ProcentDinSalariu)
                {
                    var valori = cu.Select(r => Rotunjire.LaLeu(s.Procent * r.Plata.SalariuIncadrare / 100)).Where(v => v > 0).ToList();
                    drepturi.Add($"{nume}: {Procent(s.Procent)} din salariul de bază, {Interval(valori)} lei pe lună{inBaza} ({temei})");
                }
                else
                {
                    var valori = cu.Select(r => r.SporuriCalculate.Where(x => x.SporId == sporId).Sum(x => x.Valoare)).ToList();
                    drepturi.Add($"{nume}: sumă fixă, {Interval(valori)} lei în luna {Luna(l)}{inBaza} ({temei})");
                }
            }

            // Gărzile: plata orei de gardă ca procent din tariful orar, cu sumele plătite în lună.
            var cuGarzi = rez.Where(r => r.Garzi > 0).ToList();
            if (cuGarzi.Count > 0)
            {
                // Baza gărzilor e salariul din martie 2018 al încadrării sau salariul de bază, după tipul gărzii.
                static string Baza(Domeniu.TipGarda t) => t.FormulaBaza.Trim().ToUpperInvariant() == "SALT201803"
                    ? "din tariful orar al salariului din martie 2018" : "din tariful orar al salariului de bază";
                var cote = cuGarzi.SelectMany(r => r.GarziCalculate).Where(x => x.Valoare > 0)
                    .Select(x => tipuriGarda.GetValueOrDefault(x.IdGarda)).OfType<Domeniu.TipGarda>().Where(t => t.Procent > 0)
                    .GroupBy(Baza).Select(gb => $"{string.Join(", ", gb.Select(t => t.Procent).Distinct().Order().Select(Procent))} {gb.Key}")
                    .ToList();
                string cota = cote.Count > 0 ? $"{string.Join("; ", cote)}, " : "";
                drepturi.Add($"Gărzi: {cota}{Interval(cuGarzi.Select(r => r.Garzi))} lei în luna {Luna(l)} ({Temei(SetariSpital.TransparentaTemeiGarzi)})");
            }
            void Ore(string text, Func<SubPerioada, decimal> suma, string cota, string temei)
            {
                var valori = rez.Select(r => r.SubPerioade.Sum(suma)).Where(v => v > 0).ToList();
                if (valori.Count > 0)
                {
                    drepturi.Add($"{text}: {cota}{Interval(valori)} lei în luna {Luna(l)} ({Temei(temei)})");
                }
            }
            Ore("Munca în zilele de repaus și de sărbătoare", p => p.ValoareOreDuble,
                $"{Procent(procentOreDuble)} din salariul de bază orar, ", SetariSpital.TransparentaTemeiOreDuble);
            Ore("Munca de noapte", p => p.SumaNoapte, "", SetariSpital.TransparentaTemeiOreNoapte);
            Ore("Orele suplimentare", p => p.SumaOreSuplimentare, "", SetariSpital.TransparentaTemeiOreSuplimentare);
            var oug63 = rez.Select(r => r.Oug63Garzi + r.Oug63Asistenti + r.Oug63ZileRepaus).Where(v => v > 0).ToList();
            if (oug63.Count > 0)
            {
                drepturi.Add($"Sumele din OUG 63/2023: {Interval(oug63)} lei în luna {Luna(l)} ({Temei(SetariSpital.TransparentaTemeiOug63)})");
            }
            if (rez.Any(r => r.NormaHrana > 0) && hranaLunara > 0)
            {
                drepturi.Add($"Indemnizația de hrană: {Lei(hranaLunara)} lei pe lună, {Lei(hranaLunara * 12)} lei pe an " +
                    $"({Temei(SetariSpital.TransparentaTemeiNormaHrana)})");
            }

            randuri.Add(new RandLista([(decimal)(randuri.Count + 1), g.Key.Functie, g.Key.Treapta, (decimal)g.Count(),
                salarii.Count > 0 ? Interval(salarii) : "", drepturi.Count > 0 ? string.Join("\n", drepturi) : "Nu are alte drepturi în lună."]));
        }

        string Setare(string cod, string gol) => setari.Text(cod).Trim() is { Length: > 0 } t ? t : gol;
        var toate = new List<RandLista>
        {
            new([null, "Voucherele de vacanță", "", null, "",
                Setare(SetariSpital.TransparentaVouchere, "De completat la Setări, Transparența veniturilor salariale (valoarea anuală și temeiul legal).")]),
            new([null, "Limitările venitului salarial", "", null, "",
                Setare(SetariSpital.TransparentaLimitari, "De completat la Setări, Transparența veniturilor salariale.")]),
        };
        return new ListaLunara(ListeLunare.Transparenta, "Transparența veniturilor salariale", l, date.DataCalcul, filtru,
            [
                new("Nr.", TipColoana.Numar, 10), new("Funcția", TipColoana.Text, 58), new("Gradul / gradația", TipColoana.Text, 28),
                new("Posturi ocupate", TipColoana.Numar, 16), new("Salariul de bază (lei)", TipColoana.Text, 26),
                new("Sporuri, indemnizații și alte drepturi: tipul, baza de calcul, cota, valoarea brută și temeiul legal", TipColoana.Text, 135),
            ],
            [new GrupaLista("", randuri, null), new GrupaLista("Pentru toate funcțiile", toate, null)],
            new RandLista([null, $"TOTAL ({(randuri.Count == 1 ? "o funcție" : $"{randuri.Count} funcții")})", "", (decimal)contracte.Count, "", ""]), Orizontal: true);
    }

    private static string Lei(decimal x) => x.ToString(x == decimal.Truncate(x) ? "N0" : "N2", Ro);

    private static string Procent(decimal x) => $"{x.ToString("0.##", Ro)}%";

    private static string Interval(IEnumerable<decimal> valori)
    {
        var v = valori.ToList();
        if (v.Count == 0)
        {
            return "0";
        }
        decimal min = v.Min(), max = v.Max();
        return min == max ? Lei(min) : $"{Lei(min)} – {Lei(max)}";
    }

    private static string Luna(DateOnly l) => l.ToString("MMMM yyyy", Ro);
}
