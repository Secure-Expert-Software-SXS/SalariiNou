using Salarii.Domeniu;

namespace Salarii.Calcul.D112;

public static partial class VerificareD112
{
    /// <summary>Tipul problemelor D112 în lista lunii; opresc închiderea lunii (nu și calculul).</summary>
    public const string TipProbleme = "Greșeli în declarația D112";

    /// <summary>
    /// Toate problemele D112 ale lunii, după calcul: regulile ANAF pe asigurați și pe spital și schema XSD (fără
    /// abaterile cunoscute ale schemei). Datele de identificare ale spitalului (CUI, CAEN, declarant) nu se verifică
    /// aici: le verifică ecranul D112, care le are. Problemele spitalului au marca 0.
    /// </summary>
    public static IReadOnlyList<ProblemaCalcul> ProblemeLuna(IEnumerable<ContractD112> contracte, ParametriLuna p)
    {
        var asigurati = CalculD112.Asigurati(contracte, p);
        var angajator = CalculD112.Angajator(asigurati, p);
        var probleme = new List<ProblemaCalcul>();
        foreach (var a in asigurati)
        {
            probleme.AddRange(Verifica(a, p).Select(m => new ProblemaCalcul(a.Marci[0], TipProbleme, FaraPrefix(m))));
        }
        probleme.AddRange(VerificaAngajator(angajator, asigurati, p).Select(m => new ProblemaCalcul(0, TipProbleme, FaraPrefix(m))));

        // Identitatea e doar ca fișierul să se poată scrie; problemele ei (antet, elementul „angajator”) nu se rețin.
        var doc = FisierD112.Scrie(new DeclaratieD112
        {
            Luna = p.Luna,
            NumeDeclar = "-",
            PrenumeDeclar = "-",
            FunctieDeclar = "-",
            Identitate = new IdentitateAngajator { Cif = "1", Den = "-", Caen = "8610", CasaAng = "_B" },
            Angajator = angajator,
            Asigurati = asigurati,
        });
        // Un câmp pe care verificările ANAF de mai sus l-au semnalat deja nu se mai spune o dată din schemă.
        bool Semnalat(ProblemaSchema x) =>
            probleme.Any(q => q.Marca == (x.Marca ?? 0) && q.Mesaj.Contains($"({x.Camp})", StringComparison.Ordinal));
        probleme.AddRange(FisierD112.VerificaSchema(doc, asigurati)
            .Where(x => !x.AbatereSchema && x.Element is not ("declaratieUnica" or "angajator") && !Semnalat(x))
            .Select(x => new ProblemaCalcul(x.Marca ?? 0, TipProbleme, FaraPrefix(x.ToString()))));
        return probleme.Distinct().ToList();
    }

    /// <summary>Mesajul fără „Marca N: ” sau „Spitalul: ” de la început (lista lunii are coloană pentru marcă).</summary>
    private static string FaraPrefix(string mesaj)
    {
        int i = mesaj.IndexOf(": ", StringComparison.Ordinal);
        return i > 0 && (mesaj.StartsWith("Marca ", StringComparison.Ordinal) || mesaj.StartsWith("Spitalul", StringComparison.Ordinal))
            ? char.ToUpperInvariant(mesaj[i + 2]) + mesaj[(i + 3)..]
            : mesaj;
    }

    /// <summary>
    /// Regulile ANAF pentru partea angajatorului: fiecare total se compară cu suma din secțiunile asiguraților
    /// („corelație dublă”), iar obligațiile de plată cu formulele lor. Mesajele încep cu „Spitalul:”.
    /// </summary>
    public static IEnumerable<string> VerificaAngajator(AngajatorD112 ang, IReadOnlyList<AsiguratD112> asigurati, ParametriLuna p)
    {
        const string cine = "Spitalul";
        var f = p.Fiscal;
        var cuA = asigurati.Where(x => x.A is not null).Select(x => x.A!).ToList();
        var cuB = asigurati.Where(x => x.B is not null).Select(x => x.B!).ToList();
        var b3 = cuB.Where(b => b.B3 is not null).Select(b => b.B3!).ToList();

        // ---------------------------------------------------------------- C4 (CAM)
        decimal bazaCam = cuA.Sum(a => a.A_5) + cuB.Sum(b => b.B4.B4_14);
        if (ang.C4.C4_baza != bazaCam)
        {
            yield return $"{cine}: baza CAM ({ang.C4.C4_baza}) nu e suma bazelor CAM ale asiguraților ({bazaCam}) (C4_baza).";
        }
        if (ang.C4.C4_ct != Rotunjire.LaLeu(ang.C4.C4_baza * f.ProcentCam / 100))
        {
            yield return $"{cine}: CAM ({ang.C4.C4_ct}) nu e {f.ProcentCam}% din baza CAM ({ang.C4.C4_baza}) (C4_ct).";
        }
        if (ang.DatCAM is not (0 or 1) || (ang.DatCAM == 0 && ang.C4.C4_ct != 0))
        {
            yield return $"{cine}: „datorează CAM” trebuie să fie 1 când se plătește CAM (datCAM).";
        }

        // ---------------------------------------------------------------- C1 (CAS pe condiții de muncă)
        var b2 = cuB.Where(b => b.B2 is not null).Select(b => b.B2!).ToList();
        decimal c111 = cuA.Sum(a => a.A_13 + a.A_13S) + b2.Sum(x => x.B2_5 + x.B2_5S);
        decimal c121 = b2.Sum(x => x.B2_6 + x.B2_6S), c131 = b2.Sum(x => x.B2_7 + x.B2_7S);
        decimal bazaCm = b3.Sum(x => x.B3_7 + x.B3_7S);
        var c1 = ang.C1;
        if (c1 is null ? c111 + c121 + c131 + bazaCm != 0
            : c1.C1_11 != c111 || c1.C1_21 != c121 || c1.C1_31 != c131 || c1.C1_T2 != bazaCm)
        {
            yield return $"{cine}: veniturile pe condiții de muncă nu sunt suma bazelor CAS din secțiunile A și B (C1_11–C1_32).";
        }
        decimal casDeosebite = 0, casSpeciale = 0;
        if (c1 is not null)
        {
            casDeosebite = (c1.C1_21 + c1.C1_22 - b2.Sum(x => x.B2_6S)) * f.ProcentCasAngajatorDeosebite / 100;
            casSpeciale = (c1.C1_31 + c1.C1_32 - b2.Sum(x => x.B2_7S)) * f.ProcentCasAngajatorSpeciale / 100;
            // „C1_T3 diferă de suma calculată ± 5 lei” (B3_7S e 0: suma netaxabilă nu se aplică indemnizațiilor).
            if (Math.Abs(c1.C1_T3 - Rotunjire.LaLeu(casDeosebite + casSpeciale)) > 5)
            {
                yield return $"{cine}: CAS-ul spitalului pentru condiții deosebite și speciale ({c1.C1_T3}) nu se potrivește cu bazele lui (C1_T3).";
            }
            if (c1.C1_7 != (ang.C3?.C3_suma ?? 0))
            {
                yield return $"{cine}: suma de recuperat pentru accidentele de muncă ({c1.C1_7}) nu e cea din C3 (C1_7).";
            }
        }

        // ---------------------------------------------------------------- C3 (accidente de muncă)
        decimal accTotal = b3.Sum(x => x.B3_9 + x.B3_10), accBas = b3.Sum(x => x.B3_9);
        if ((ang.C3?.C3_total ?? 0) != accTotal || (ang.C3?.C3_suma ?? 0) != accBas)
        {
            yield return $"{cine}: indemnizațiile pentru accidente de muncă nu sunt suma celor din B3 (C3_total = {accTotal}, C3_suma = {accBas}).";
        }
        if (ang.C3 is { } c3 && new[] { c3.Rd1, c3.Rd2, c3.Rd3, c3.Rd4 }.Any(r => r.SumaBas > r.SumaTotala))
        {
            yield return $"{cine}: suma suportată din bugetul pentru accidente depășește suma totală (C3_14).";
        }

        // ---------------------------------------------------------------- C2 (concedii medicale)
        var d = asigurati.SelectMany(x => x.D).ToList();
        if ((ang.C2 is null) != (d.Count == 0))
        {
            yield return $"{cine}: secțiunea C2 (concedii medicale) trebuie completată exact când există certificate în secțiunea D.";
        }
        if (ang.C2 is { } c2)
        {
            var d1 = d.Where(x => x.D_9 is "01" or "02" or "03" or "04" or "05" or "51" or "06" or "12" or "13" or "14" or "16").ToList();
            if (c2.Rd1.Cazuri != d1.Count || c2.Rd1.Zile != d1.Sum(x => x.D_16) || c2.Rd1.ZileAngajator != d1.Sum(x => x.D_14)
                || c2.Rd1.ZileFnuass != d1.Sum(x => x.D_15) || c2.Rd1.SumaAngajator != d1.Sum(x => x.D_20)
                || c2.Rd1.SumaFnuass != d1.Sum(x => x.D_21))
            {
                yield return $"{cine}: rândul 1 al concediilor medicale (boală) nu e suma certificatelor din secțiunea D (C2_11–C2_16).";
            }
            foreach (var (rand, nume) in new[] { (c2.Rd1, "1"), (c2.Rd1_1, "1.1"), (c2.Rd1_2, "1.2"), (c2.Rd1_3, "1.3"), (c2.Rd1_4, "1.4") })
            {
                if (rand.Zile < rand.ZileFnuass)
                {
                    yield return $"{cine}: la rândul {nume} al concediilor medicale, zilele din FNUASS depășesc totalul zilelor (C2).";
                }
            }
            if (c2.Rd2.Zile != c2.Rd2.ZileAngajator + c2.Rd2.ZileFnuass || c2.Rd2_2.Zile != c2.Rd2_2.ZileAngajator + c2.Rd2_2.ZileFnuass)
            {
                yield return $"{cine}: la prevenirea îmbolnăvirilor, zilele nu sunt suma celor de la angajator și din FNUASS (C2_22).";
            }
            foreach (var (rand, nume) in new[] { (c2.Rd3, "sarcină și lăuzie"), (c2.Rd4, "îngrijirea copilului"), (c2.Rd4_1, "însoțirea copilului"), (c2.Rd5, "risc maternal") })
            {
                if (rand.ZileFnuass != rand.Zile || rand.SumaAngajator != 0)
                {
                    yield return $"{cine}: concediile pentru {nume} se plătesc doar din FNUASS (C2).";
                }
            }
            decimal fnuass = b3.Sum(x => x.B3_13);
            if (c2.C2_T6 != fnuass)
            {
                yield return $"{cine}: totalul suportat din FNUASS ({c2.C2_T6}) nu e suma din B3 a asiguraților ({fnuass}) (C2_T6).";
            }
        }

        // ---------------------------------------------------------------- B (indicatori)
        var b = ang.B;
        int cuSomaj = asigurati.Count(x => x.AsigSO == 1);
        int cuCas = asigurati.Count(x => (x.A?.A_14 ?? 0) > 0 || (x.B?.B4.B4_8 ?? 0) + (x.B?.B4.B4_20 ?? 0) > 0);
        int salariati = asigurati.Count(x => x.A is not null || x.B is not null);
        decimal brut = accTotal - accBas + asigurati.Where(x => x.AsigCI == 1).Sum(x => (x.A?.A_11 ?? 0) + (x.B?.B4.B4_5 ?? 0));
        if (b.B_cnp != cuSomaj)
        {
            yield return $"{cine}: numărul de asigurați la șomaj ({b.B_cnp}) nu e {cuSomaj} (B_cnp).";
        }
        if (b.B_sanatate != asigurati.Count(x => x.AsigCI == 1))
        {
            yield return $"{cine}: numărul de asigurați pentru concedii și indemnizații ({b.B_sanatate}) e greșit (B_sanatate).";
        }
        if (b.B_pensie != cuCas)
        {
            yield return $"{cine}: numărul de asigurați care datorează CAS ({b.B_pensie}) nu e {cuCas} (B_pensie).";
        }
        if (b.B_sal != salariati)
        {
            yield return $"{cine}: numărul de salariați ({b.B_sal}) nu e {salariati} (B_sal).";
        }
        if (b.B_brutSalarii != brut)
        {
            yield return $"{cine}: fondul de salarii brute ({b.B_brutSalarii}) nu e {brut} (B_brutSalarii).";
        }

        // ---------------------------------------------------------------- F1 (impozitul sediului principal)
        decimal impozit = asigurati.Sum(x => x.E3.Sum(e => e.E3_15));
        if ((ang.F1?.F1_suma ?? 0) != impozit)
        {
            yield return $"{cine}: impozitul sediului principal ({ang.F1?.F1_suma ?? 0}) nu e impozitul reținut asiguraților ({impozit}) (F1_suma).";
        }
        if (ang.F1 is { F1_deplata: < 0 })
        {
            yield return $"{cine}: impozitul de plată al sediului principal e negativ (F1_deplata).";
        }

        // ---------------------------------------------------------------- A (obligațiile de plată)
        if (ang.A.Count is 0 or > 41)
        {
            yield return $"{cine}: obligațiile de plată trebuie să aibă între 1 și 41 de rânduri, au {ang.A.Count} (angajatorA).";
        }
        foreach (var cod in ang.A.GroupBy(o => o.A_codOblig).Where(g => g.Count() > 1).Select(g => g.Key))
        {
            yield return $"{cine}: obligația {cod} apare de mai multe ori (A_codOblig).";
        }
        var asteptat = new Dictionary<string, decimal>
        {
            // „A_datorat − A_scutit (602) = E3_15”.
            ["602"] = impozit,
            ["412"] = cuA.Sum(a => a.A_14) + cuB.Sum(x => x.B4.B4_8 + x.B4.B4_20),
            ["481"] = Rotunjire.LaLeu(casDeosebite),
            ["482"] = Rotunjire.LaLeu(casSpeciale),
            ["432"] = cuA.Sum(a => a.A_12) + cuB.Sum(x => x.B4.B4_6),
            ["480"] = ang.C4.C4_ct,
            ["458"] = cuA.Sum(a => a.A_14D) + cuB.Sum(x => x.B4.B4_8D),
            ["459"] = cuA.Sum(a => a.A_12D) + cuB.Sum(x => x.B4.B4_6D),
        };
        foreach (var o in ang.A)
        {
            string obl = $"{cine}: obligația {o.A_codOblig}";
            var nomenclator = NomenclatoareAnaf.ObligatiiPlata.FirstOrDefault(n => n.Cod == o.A_codOblig);
            if (nomenclator is null)
            {
                yield return $"{obl} nu e o obligație a salariilor unui spital (A_codOblig).";
                continue;
            }
            if (o.A_codBugetar != nomenclator.CodBugetar)
            {
                yield return $"{obl}: codul bugetar trebuie să fie {nomenclator.CodBugetar} (A_codBugetar).";
            }
            if (o.A_deductibil < 0 || o.A_deductibil > o.A_datorat || (o.A_deductibil > 0 && o.A_codOblig is not ("602" or "412")))
            {
                yield return $"{obl}: suma deductibilă ({o.A_deductibil}) nu e permisă (A_deductibil).";
            }
            if (o.A_scutit < 0 || o.A_scutit > o.A_datorat || (o.A_scutit > 0 && o.A_codOblig is not ("602" or "432")))
            {
                yield return $"{obl}: suma scutită ({o.A_scutit}) nu e permisă (A_scutit).";
            }
            if (o.A_plata < 0)
            {
                yield return $"{obl}: suma de plată e negativă (A_plata).";
            }
        }
        foreach (var (cod, suma) in asteptat)
        {
            var o = ang.A.FirstOrDefault(x => x.A_codOblig == cod);
            decimal datorat = o is null ? 0 : cod == "602" ? o.A_datorat - o.A_scutit : o.A_datorat;
            if (datorat != suma)
            {
                string nume = NomenclatoareAnaf.ObligatiiPlata.First(n => n.Cod == cod).Denumire;
                yield return $"{cine}: obligația {cod} ({nume}) trebuie să fie {suma}, e {datorat} (A_datorat).";
            }
        }
        // „A_datorat(602) = F1_suma + F2_suma”, cu deductibilul și scutirea din F1.
        if (ang.A.FirstOrDefault(x => x.A_codOblig == "602") is { } imp && ang.F1 is { } f1
            && (imp.A_datorat != f1.F1_suma || imp.A_deductibil != f1.F1_suma_ded || imp.A_scutit != f1.F1_suma_scut))
        {
            yield return $"{cine}: impozitul din obligațiile de plată (602) nu e cel al sediului principal (F1).";
        }
        if (ang.TotalPlata_A != ang.A.Sum(o => o.A_plata))
        {
            yield return $"{cine}: totalul obligațiilor de plată ({ang.TotalPlata_A}) nu e suma lor ({ang.A.Sum(o => o.A_plata)}) (totalPlata_A).";
        }
    }
}
