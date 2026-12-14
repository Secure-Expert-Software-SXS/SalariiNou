namespace Salarii.Calcul;

/// <summary>O problemă găsită la calculul lunii (în programul vechi: lista crsProbleme / fișierul de erori).</summary>
public sealed record ProblemaCalcul(long Marca, string Tip, string Mesaj);

/// <summary>Rezultatul calculului pentru toți angajații: rezultatele în ordinea mărcilor și problemele găsite.</summary>
public sealed record RezultatLuna(IReadOnlyList<RezultatCalcul> Rezultate, IReadOnlyList<ProblemaCalcul> Probleme);

/// <summary>
/// Calculul salariilor pentru toți angajații (FoxPro <c>btnCalculTotal.Click</c> ~5282 și <c>btnCalcul.Click</c>
/// ~5391): fiecare angajat se calculează cu <see cref="CalculSalariu"/>, în ordinea mărcilor; la cumulul de funcții,
/// sumele contractelor deja calculate ale aceleiași persoane intră în calculul următoarelor. Un angajat cu date
/// greșite nu oprește calculul celorlalți: apare în lista de probleme.
/// </summary>
public static class CalculLuna
{
    public static class Tipuri
    {
        public const string Necalculat = "Angajați care nu au putut fi calculați";
        public const string RestPlataNegativ = "Rest de plată negativ";
        public const string SalariuSubMinim = "Salariul de încadrare sub nivelul salariului minim pe economie";
        public const string SporVechime = "Angajați care au schimbat sporul de vechime";
        public const string Gradatie = "Angajați cu grad / gradație eronată";
        public const string BazaLipsa = "Baze de calcul necompletate";
    }

    /// <param name="cumulPeCnp">Setarea 91: la cumulul de funcții contribuțiile se calculează pe CNP.</param>
    public static RezultatLuna Calculeaza(IEnumerable<IntrareAngajat> angajati, ParametriLuna parametri, bool cumulPeCnp)
    {
        var rezultate = new List<RezultatCalcul>();
        var probleme = new List<ProblemaCalcul>();
        var peCnp = new Dictionary<string, SumeContributiiCnp>();
        foreach (var a in angajati.OrderBy(x => x.Marca))
        {
            probleme.AddRange(VerificaInainteDeCalcul(a, parametri));
            var intrare = a;
            string cnp = a.Cnp.Trim();
            bool cumul = cumulPeCnp && cnp.Length > 0;
            if (cumul && peCnp.TryGetValue(cnp, out var anterioare))
            {
                intrare = a with { ContributiiAlteContracte = anterioare };
            }
            RezultatCalcul r;
            try
            {
                r = CalculSalariu.Calculeaza(intrare, parametri);
            }
            catch (Exception ex) when (ex is DateInvalideException or NotSupportedException)
            {
                probleme.Add(new ProblemaCalcul(a.Marca, Tipuri.Necalculat, ex.Message));
                continue;
            }
            if (r.BazeLipsa.Count > 0)
            {
                // Fără baza gărzilor sau a orelor, calculul ar fi sigur greșit (gărzile ar ieși 0): angajatul nu se calculează,
                // la fel ca la datele invalide, ca „problemă gravă” să însemne peste tot același lucru.
                probleme.AddRange(r.BazeLipsa.Select(camp => new ProblemaCalcul(a.Marca, Tipuri.BazaLipsa, MesajBazaLipsa(camp))));
                continue;
            }
            if (cumul)
            {
                peCnp[cnp] = peCnp.TryGetValue(cnp, out var suma) ? suma + r.PentruCumul() : r.PentruCumul();
            }
            rezultate.Add(r);
            probleme.AddRange(r.Plata.Avertismente.Select(m => new ProblemaCalcul(a.Marca, Tipuri.SalariuSubMinim, m)));
            if (r.Plata.SumaCard < 0 || r.Plata.RestPlata < 0)
            {
                probleme.Add(new ProblemaCalcul(a.Marca, Tipuri.RestPlataNegativ,
                    $"Rest de plată negativ: de plată {r.Plata.DePlata:0} lei, pe card {r.Plata.SumaCard:0} lei."));
            }
        }
        return new RezultatLuna(rezultate, probleme);
    }

    /// <summary>Mesajul pentru o bază de calcul necompletată (vezi <see cref="RezultatCalcul.BazeLipsa"/>).</summary>
    public static string MesajBazaLipsa(string camp) => camp == ExpresieBaza.SalariuMartie2018
        ? "Lipsește salariul tarifar din martie 2018, la care se calculează gărzile și orele (suplimentare, de noapte, " +
          "duble): ele au ieșit 0 lei. Completați-l în fișa angajatului, la „Încadrare și salariu”, cu „Schimbă încadrarea sau salariul”, " +
          "de la începutul lunii."
        : $"Câmpul „{camp}” al fișei, bază de calcul pentru ore sau gărzi, nu are valoare: sumele lui au ieșit 0 lei.";

    /// <summary>
    /// Verificările făcute de programul vechi înaintea calculului fiecărui angajat (~5470–5560): gradul / gradația
    /// după vechime și trecerea într-o nouă tranșă de vechime.
    /// </summary>
    public static IEnumerable<ProblemaCalcul> VerificaInainteDeCalcul(IntrareAngajat a, ParametriLuna p)
    {
        var set = p.Setari;
        var grila = p.GrilaVechime;
        int ani = a.VechimeAni;

        // Gradația (sau gradul, la funcțiile de conducere) din tranșa de vechime: De_La ≤ ani < Pana_La.
        // Programul vechi o corecta automat cu setarea 85; aici doar se semnalează.
        if (set.AvertizareGradatieEronata)
        {
            var transa = grila.FirstOrDefault(t => ani >= t.AniDeLa && ani < t.AniPanaLa);
            int corect = a.FunctieConducere ? transa?.GradId ?? 0 : transa?.GradatieId ?? 0;
            int actual = a.FunctieConducere ? a.GradId : a.GradatieId;
            if (actual != corect)
            {
                string ce = a.FunctieConducere ? "gradul" : "gradația";
                // Fără numerele interne ale gradațiilor (id 3 e „Gradația 2”): tranșa spune destul, iar butonul o pune.
                string transaText = transa is null ? "" : $" (tranșa {transa.AniDeLa}–{transa.AniPanaLa} ani)";
                yield return new ProblemaCalcul(a.Marca, Tipuri.Gradatie,
                    $"Pentru {ani} ani vechime{transaText}, {ce} din încadrare nu e cea din grila de vechime. " +
                    "Puneți-o cu butonul „Pune gradația nouă” de deasupra listei sau din fișă, la încadrare.");
            }
        }

        // ~5532: a împlinit exact anii de început ai unei tranșe (luni de vechime = 0).
        if (a.VechimeLuni == 0 && ani > 0 && !a.SporVechimeRecalculat)
        {
            int i = grila.ToList().FindIndex(t => t.AniDeLa == ani);
            if (i >= 0)
            {
                decimal nou = grila[i].ProcentInclusInSalariu;
                decimal vechi = i > 0 ? grila[i - 1].ProcentInclusInSalariu : nou;
                yield return new ProblemaCalcul(a.Marca, Tipuri.SporVechime,
                    $"S-a schimbat sporul de vechime de la {vechi:0.##}% la {nou:0.##}%.");
            }
        }
    }
}
