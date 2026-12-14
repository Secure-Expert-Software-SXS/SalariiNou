namespace Salarii.Calcul.D112;

/// <summary>
/// Regulile de verificare ANAF (structura D112 de la 07/2026, coloana „verificări”) aplicate cifrelor calculate,
/// înainte de depunere. Fiecare mesaj spune marca (sau „Spitalul”), câmpul și ce e greșit: asigurații aici, partea
/// angajatorului în <c>VerificareD112.Angajator.cs</c>.
/// </summary>
public static partial class VerificareD112
{
    /// <summary>
    /// Tipurile de asigurat primite de ANAF în secțiunea A (A_1) și în B1 (B1_1), din structura de la 07/2026. Tipul 26
    /// (studii superioare și vechime peste 1 an) e în nomenclator, dar nu mai e primit.
    /// </summary>
    private static readonly HashSet<int> TipuriA =
        [1, 2, 3, 4, 5, 6, 8, 9, 10, 11, 12, 13, 14, 15, 18, 19, 20, 21, 22, 25, 27, 28, 29, 30, 34, 36, 40, 46, 48, 51, 52, 54];
    private static readonly HashSet<int> TipuriB =
        [1, 2, 3, 4, 5, 6, .. Enumerable.Range(8, 18), 27, 28, 29, 30, 31, 40, 42, 44, 46, 48, 51, 52, 54];

    private static int OrePeZi(string tipContract, int oreNorma) =>
        tipContract == "N" ? oreNorma : int.TryParse(tipContract.AsSpan(1), out int i) ? i : 0;

    private static int ZileLucratoare(ParametriLuna p)
    {
        int nzl = 0;
        for (var zi = p.Luna; zi < p.Luna.AddMonths(1); zi = zi.AddDays(1))
        {
            nzl += p.Calendar.EsteZiLucratoare(zi) ? 1 : 0;
        }
        return nzl;
    }

    public static IEnumerable<string> Verifica(AsiguratD112 a, ParametriLuna p)
    {
        string cine = $"Marca {a.Marci[0]}";
        if (!Salarii.Domeniu.NomenclatoareAnaf.EsteCasaSanatate(a.CasaSn))
        {
            yield return $"{cine}: casa de sănătate lipsește sau nu e din lista ANAF; completați-o în fișă sau „Casa de sănătate a spitalului” în Setări (casaSn).";
        }
        if (a.DataSf is { } sf && (sf < a.DataAng || sf > p.Luna.AddMonths(1).AddDays(-1)))
        {
            yield return $"{cine}: data ieșirii e înainte de angajare sau după luna declarației (dataSf).";
        }
        if (a.B is { } b)
        {
            foreach (var g in VerificaB(cine, b, p))
            {
                yield return g;
            }
        }
        foreach (var g in VerificaD(cine, a, p))
        {
            yield return g;
        }
        foreach (var g in VerificaE(cine, a))
        {
            yield return g;
        }
        if (a.A is not { } x)
        {
            yield break;
        }
        int nzl = ZileLucratoare(p);
        int orePeZi = OrePeZi(x.A_3, x.A_4);
        if (!TipuriA.Contains(x.A_1))
        {
            yield return $"{cine}: tipul de asigurat {x.A_1} nu e primit de ANAF în secțiunea A.";
        }
        if (x.A_4 is < 6 or > 8)
        {
            yield return $"{cine}: orele normei pe zi trebuie să fie 6, 7 sau 8 (A_4 = {x.A_4}).";
        }
        if (x.A_3 != "N" && (orePeZi < 1 || orePeZi >= x.A_4))
        {
            yield return $"{cine}: timpul parțial trebuie să aibă mai puține ore pe zi decât norma (A_3 = {x.A_3}, A_4 = {x.A_4}).";
        }
        if (x.A_6 + x.A_7 > nzl * orePeZi)
        {
            yield return $"{cine}: orele lucrate și suspendate ({x.A_6} + {x.A_7}) depășesc programul lunii ({nzl} zile × {orePeZi} ore).";
        }
        if (x.A_8 > nzl)
        {
            yield return $"{cine}: zilele lucrate ({x.A_8}) depășesc zilele lucrătoare ale lunii ({nzl}).";
        }
        if (x.A_12 != Rotunjire.LaLeu(x.A_11 * p.Fiscal.ProcentCass / 100))
        {
            yield return $"{cine}: CASS ({x.A_12}) nu e {p.Fiscal.ProcentCass}% din baza CASS ({x.A_11}).";
        }
        if (x.A_14 != Rotunjire.LaLeu(x.A_13 * p.Fiscal.ProcentCas / 100))
        {
            yield return $"{cine}: CAS ({x.A_14}) nu e {p.Fiscal.ProcentCas}% din baza CAS ({x.A_13}).";
        }
        if (x.A_8 > 0 && x.A_13 == 0 && x.A_1 != 3)
        {
            yield return $"{cine}: are zile lucrate, dar baza CAS e 0.";
        }
        if (x.A_13P > 0 && x.A_14D != x.A_14P - x.A_14)
        {
            yield return $"{cine}: CAS suportată de angajator ({x.A_14D}) nu e diferența {x.A_14P} − {x.A_14}.";
        }
        if (x.A_1 == 51 ? x.A_13S is <= 0 or > 300 : x.A_13S != 0)
        {
            yield return $"{cine}: suma netaxabilă ({x.A_13S}) nu se potrivește cu tipul de asigurat {x.A_1}.";
        }
    }

    private static IEnumerable<string> VerificaB(string cine, SectiuneB b, ParametriLuna p)
    {
        int nzl = ZileLucratoare(p);
        var f = p.Fiscal;
        if (b.B1.Count is 0 or > 5)
        {
            yield return $"{cine}: secțiunea B poate avea între 1 și 5 contracte (are {b.B1.Count}).";
        }
        foreach (var r in b.B1)
        {
            string m = $"Marca {r.Marca}";
            int ore = OrePeZi(r.B1_3, r.B1_4);
            if (!TipuriB.Contains(r.B1_1))
            {
                yield return $"{m}: tipul de asigurat {r.B1_1} nu e primit de ANAF în secțiunea B.";
            }
            if (r.B1_4 is < 6 or > 8)
            {
                yield return $"{m}: orele normei pe zi trebuie să fie 6, 7 sau 8 (B1_4 = {r.B1_4}).";
            }
            if (r.B1_3 != "N" && (ore < 1 || ore >= r.B1_4))
            {
                yield return $"{m}: timpul parțial trebuie să aibă mai puține ore pe zi decât norma (B1_3 = {r.B1_3}, B1_4 = {r.B1_4}).";
            }
            if (r.B1_1 is 51 or 52 && r.B1_3 != "N")
            {
                yield return $"{m}: suma netaxabilă la salariul minim se dă doar cu normă întreagă (B1_1 = {r.B1_1}, B1_3 = {r.B1_3}).";
            }
            if (r.B1_6 + r.B1_7 > nzl * ore)
            {
                yield return $"{m}: orele lucrate și suspendate ({r.B1_6} + {r.B1_7}) depășesc programul lunii ({nzl} zile × {ore} ore).";
            }
            if (r.B1_15 > nzl)
            {
                yield return $"{m}: zilele lucrate ({r.B1_15}) depășesc zilele lucrătoare ale lunii ({nzl}).";
            }
        }
        bool tip51 = b.B1.Any(r => r.B1_1 is 51 or 52);
        if (b.B2 is { } b2)
        {
            if (b2.B2_1 is { } cod && Salarii.Domeniu.NomenclatoareAnaf.Conditii(cod) is not { Categorie: not Salarii.Domeniu.CategorieConditiiMunca.Normale })
            {
                yield return $"{cine}: indicativul condițiilor de muncă {cod} nu e în lista ANAF (B2_1).";
            }
            foreach (var (camp, suma) in new[] { ("B2_5S", b2.B2_5S), ("B2_6S", b2.B2_6S), ("B2_7S", b2.B2_7S) })
            {
                if (tip51 ? suma is < 0 or > 300 : suma != 0)
                {
                    yield return $"{cine}: suma netaxabilă {camp} ({suma}) nu se potrivește cu tipul de asigurat.";
                }
            }
        }
        if (b.B3 is { } b3)
        {
            if (b3.B3_7 != b3.B3_12 + b3.B3_13 - b3.B3_7S)
            {
                yield return $"{cine}: baza CAS pe concediile medicale ({b3.B3_7}) nu e {b3.B3_12} + {b3.B3_13} − {b3.B3_7S} (B3_7).";
            }
            // ANAF V88 și V50: zilele pe condiții de muncă sunt zilele de sănătate plus cele de accident de muncă.
            if (b3.B3_1 + b3.B3_2 + b3.B3_3 != b3.B3_6 + b3.B3_8 || b3.B3_6 + b3.B3_4 > b3.B3_1 + b3.B3_2 + b3.B3_3)
            {
                yield return $"{cine}: zilele de concediu medical pe condiții de muncă ({b3.B3_1 + b3.B3_2 + b3.B3_3}) nu sunt "
                    + $"zilele de boală ({b3.B3_6}) plus cele de accident de muncă ({b3.B3_8}) (B3_1–B3_3, B3_6, B3_8).";
            }
            if (b3.B3_11 != b3.B3_9 + b3.B3_10)
            {
                yield return $"{cine}: venitul din indemnizațiile de accident de muncă ({b3.B3_11}) nu e {b3.B3_9} + {b3.B3_10} (B3_11).";
            }
        }
        var b4 = b.B4;
        if (b4.B4_1 > nzl)
        {
            yield return $"{cine}: zilele lucrate ({b4.B4_1}) depășesc zilele lucrătoare ale lunii ({nzl}) (B4_1).";
        }
        decimal bazaCas = (b.B2?.B2_5 ?? 0) + (b.B2?.B2_6 ?? 0) + (b.B2?.B2_7 ?? 0) + (b.B3?.B3_7 ?? 0);
        if (b4.B4_7 != bazaCas)
        {
            yield return $"{cine}: baza CAS totală ({b4.B4_7}) nu e suma bazelor din B2 și B3 ({bazaCas}) (B4_7).";
        }
        if (b4.B4_8 != Rotunjire.LaLeu(b4.B4_7 * f.ProcentCas / 100))
        {
            yield return $"{cine}: CAS ({b4.B4_8}) nu e {f.ProcentCas}% din baza CAS ({b4.B4_7}) (B4_8).";
        }
        if (b4.B4_6 > Rotunjire.LaLeu(b4.B4_5 * f.ProcentCass / 100))
        {
            yield return $"{cine}: CASS ({b4.B4_6}) e mai mare decât {f.ProcentCass}% din baza CASS ({b4.B4_5}) (B4_6).";
        }
        // B4_8D e CAS-ul plătit de spital din calcul, nu formula ANAF B4_8P − B4_8 (care cuprinde și CAS-ul pe concediile
        // medicale; auditul, D1): poate fi cel mult CAS-ul pe baza minimă și nu poate fi negativ (schema: IntPoz15SType).
        if (b4.B4_8D < 0 || b4.B4_8D > b4.B4_8P)
        {
            yield return $"{cine}: CAS suportată de angajator ({b4.B4_8D}) trebuie să fie între 0 și CAS-ul pe baza minimă ({b4.B4_8P}) (B4_8D).";
        }
    }

    /// <summary>Codurile de indemnizație primite în D_9 (schema XSD de la 07/2026).</summary>
    private static readonly HashSet<string> CoduriIndemnizatie = [.. Enumerable.Range(1, 15).Select(i => $"{i:00}")];

    /// <summary>
    /// Excepțiile de la diminuarea cu o zi (OUG 91/2025, modificată prin Legea 64/2026): boala cu izolare (51), riscul
    /// maternal (15), maternitatea (08), îngrijirea pacientului oncologic (17), programele naționale (D_9a = 1),
    /// spitalizarea (D_10 = 2) și certificatele în continuare (se scade o singură zi pe episod).
    /// </summary>
    private static string? MotivFaraDiminuare(SectiuneD d) =>
        d.D_9 is "51" or "15" or "08" or "17" ? $"codul {d.D_9}"
        : d.D_9a == 1 ? "program național de sănătate"
        : d.D_10 == 2 ? "spitalizare"
        : d.D_3 != "" || d.D_4 != "" ? "certificat în continuare"
        : null;

    private static IEnumerable<string> VerificaD(string cine, AsiguratD112 a, ParametriLuna p)
    {
        if (a.D.Count == 0)
        {
            yield break;
        }
        if (a.A is not null)
        {
            yield return $"{cine}: certificatele medicale (secțiunea D) nu pot fi declarate cu secțiunea A.";
        }
        if (a.D.Count > 10)
        {
            yield return $"{cine}: are {a.D.Count} certificate medicale; D112 primește cel mult 10 pe asigurat.";
        }
        foreach (var dubla in a.D.GroupBy(d => (d.D_1, d.D_2)).Where(g => g.Count() > 1))
        {
            yield return $"{cine}: certificatul medical {dubla.Key.D_1} {dubla.Key.D_2} apare de două ori.";
        }
        int nzl = ZileLucratoare(p);
        var sfarsitLuna = p.Luna.AddMonths(1).AddDays(-1);
        decimal limita17 = 12 * (p.Fiscal.SalariiMinimeUltimele6Luni.Count == 6
            ? p.Fiscal.SalariiMinimeUltimele6Luni.Sum()
            : 6 * p.Fiscal.SalariuMinim);
        foreach (var d in a.D)
        {
            string cm = $"{cine}: certificatul medical {d.D_1} {d.D_2}";
            bool continuare = d.D_3 != "" || d.D_4 != "";
            if (d.D_1 == "" || d.D_2 == "")
            {
                yield return $"{cine}: un certificat medical nu are seria sau numărul (D_1, D_2).";
            }
            if (continuare && (d.D_3, d.D_4) == (d.D_1, d.D_2))
            {
                yield return $"{cm} are ca certificat inițial chiar seria și numărul lui (D_3, D_4).";
            }
            if (d.D_3 != "" && d.D_4 == "")
            {
                yield return $"{cm}: lipsește numărul certificatului inițial (D_4).";
            }
            if (d.D_3 != "" && d.D_4 != "" && d.Data_CMI is null)
            {
                yield return $"{cm}: e în continuare, dar nu se știe data de început a certificatului inițial (Data_CMI). " +
                    "Dacă certificatul inițial nu e în program, scrieți data lui de început la corectarea certificatului (Declarația D112, " +
                    "Certificatele medicale declarate); altfel introduceți și certificatul inițial.";
            }
            if (d.D_5 is null)
            {
                yield return $"{cm}: lipsește data acordării (D_5).";
            }
            if (d.D_6 is not { } de || d.D_7 is not { } pana || de < p.Luna || de > sfarsitLuna || pana < de || pana > sfarsitLuna)
            {
                yield return $"{cm}: perioada certificatului trebuie să fie în luna declarației (D_6, D_7).";
            }
            else
            {
                if (!continuare && d.D_5 is { } acordat && acordat < de)
                {
                    yield return $"{cm}: un certificat inițial nu poate fi acordat înainte de prima lui zi (D_5 < D_6).";
                }
                int zileCalendaristice = pana.DayNumber - de.DayNumber + 1;
                if (d.D_10 == 1 && (d.D_9 is "01" or "04" || (d.D_9 == "05" && d.D_12 != "35")) && zileCalendaristice > 10)
                {
                    yield return $"{cm}: medicul de familie nu poate da mai mult de 10 zile calendaristice.";
                }
                if (d.D_10 is 1 or 3 && d.D_9 == "06" && zileCalendaristice > 5)
                {
                    yield return $"{cm}: concediul pentru urgență dat în ambulatoriu nu poate depăși 5 zile calendaristice.";
                }
            }
            if (d.D_9 is "09" or "91" or "92" && Salarii.Domeniu.Cnp.Verifica(d.D_8) is not null)
            {
                yield return $"{cm}: la codul {d.D_9} trebuie trecut CNP-ul corect al copilului (D_8).";
            }
            if (d.D_9 == "17" && Salarii.Domeniu.Cnp.Verifica(d.D_8a) is not null)
            {
                yield return $"{cm}: la codul 17 trebuie trecut CNP-ul corect al pacientului îngrijit (D_8a).";
            }
            if (!CoduriIndemnizatie.Contains(d.D_9))
            {
                yield return $"{cm}: codul de indemnizație „{d.D_9}” nu e primit de ANAF (D_9).";
            }
            if (d.D_10 is < 1 or > 4)
            {
                yield return $"{cm}: lipsește locul prescrierii (D_10).";
            }
            if (d.D_11 != "" && d.D_12 != "")
            {
                yield return $"{cm}: codul de urgență și codul de boală infecto-contagioasă nu se completează împreună (D_11, D_12).";
            }
            if (d.D_9 == "06" && d.D_11 == "")
            {
                yield return $"{cm}: la codul 06 trebuie trecut codul de urgență medico-chirurgicală (D_11).";
            }
            if (d.D_9 is "05" or "51" && d.D_12 == "")
            {
                yield return $"{cm}: la codul {d.D_9} trebuie trecut codul bolii infecto-contagioase (D_12).";
            }
            if (d.D_9 == "10" && d.D_13 == "")
            {
                yield return $"{cm}: la codul 10 trebuie trecut numărul avizului medicului expert (D_13).";
            }
            if (d.D_9b == 1 && MotivFaraDiminuare(d) is { } motiv)
            {
                yield return $"{cm}: prima zi nu se scade ({motiv}), dar indemnizația a fost diminuată cu o zi. " +
                    "Alegeți motivul pentru care se plătește prima zi.";
            }
            if (d.D_14a > 5 && d.D_9 is not ("05" or "51" or "07"))
            {
                yield return $"{cm}: angajatorul suportă cel mult 5 zile (D_14a = {d.D_14a}).";
            }
            if (d.D_14 > d.D_14a || d.D_15 > d.D_15a || d.D_16a != d.D_14a + d.D_15a || d.D_16 != d.D_14 + d.D_15)
            {
                yield return $"{cm}: zilele plătite nu se potrivesc cu zilele de prestații (D_14–D_16).";
            }
            if (d.D_16a > nzl)
            {
                yield return $"{cm}: zilele de concediu medical ({d.D_16a}) depășesc zilele lucrătoare ale lunii ({nzl}) (D_16a).";
            }
            if (!continuare && d.D_17 > limita17)
            {
                yield return $"{cm}: suma veniturilor din ultimele 6 luni ({d.D_17}) depășește 12 salarii minime pe lună ({limita17}) (D_17).";
            }
            if (d.D_18 is < 0 or > 132 || (d.D_17 == 0 && d.D_18 > 0))
            {
                yield return $"{cm}: numărul de zile al bazei de calcul ({d.D_18}) e greșit (D_18).";
            }
            decimal media = d.D_18 > 0 ? Math.Round(d.D_17 / d.D_18, 2, MidpointRounding.AwayFromZero) : 0;
            if (d.D_19 != media)
            {
                yield return $"{cm}: media zilnică ({d.D_19}) nu e suma veniturilor împărțită la zile ({media}) (D_19).";
            }
            if (d.D_9 is "08" or "09" or "91" or "92" or "10" or "15" or "17" && d.D_20 != 0)
            {
                yield return $"{cm}: la codul {d.D_9} indemnizația se plătește doar din FNUASS, nu de angajator (D_20).";
            }
            if (d.D_23 == "" || (d.D_9 == "15" && d.D_23 != "RM"))
            {
                yield return $"{cm}: lipsește codul de boală (diagnosticul) (D_23).";
            }
            if (d.D_28 is not null && d.D_9 != "01")
            {
                yield return $"{cm}: procentul (D_28) se trece doar la codul 01.";
            }
        }
        // Sumele din D se regăsesc în B3 (indemnizațiile de sănătate ale persoanei).
        if (a.B?.B3 is { } b3 && (a.D.Sum(d => d.D_20) != b3.B3_12 || a.D.Sum(d => d.D_21) != b3.B3_13))
        {
            yield return $"{cine}: indemnizațiile din certificate (D_20, D_21) nu se potrivesc cu totalurile din B3 (B3_12, B3_13).";
        }
        // ANAF: B3_6 = suma zilelor plătite din certificate (D_16); prima zi neplătită nu intră.
        if (a.B?.B3 is { } b3z && a.D.Sum(d => d.D_16) != b3z.B3_6)
        {
            yield return $"{cine}: zilele de concediu medical ({b3z.B3_6}) nu sunt zilele plătite din certificate ({a.D.Sum(d => d.D_16)}) (B3_6, D_16).";
        }
    }

    private static IEnumerable<string> VerificaE(string cine, AsiguratD112 a)
    {
        if (a.E3.Count is 0 or > 20)
        {
            yield return $"{cine}: secțiunea E3 (impozitul) trebuie să aibă între 1 și 20 de rânduri, are {a.E3.Count}.";
            yield break;
        }
        string sectiune = a.A is not null ? "A" : "B";
        var tipuri = a.A is { } x ? [x.A_1] : a.B?.B1.Select(r => r.B1_1).ToHashSet() ?? [];
        if (!tipuri.ToHashSet().SetEquals(a.E3.Select(e => e.E3_2)))
        {
            yield return $"{cine}: tipurile de asigurat din impozit (E3_2) nu sunt aceleași ca în secțiunea {sectiune}.";
        }
        foreach (var e in a.E3)
        {
            string rand = $"{cine}: impozitul {(e.E3_3 == 1 ? "la funcția de bază" : "în afara funcției de bază")}";
            if (e.E3_1 != sectiune)
            {
                yield return $"{rand}: secțiunea (E3_1 = {e.E3_1}) nu e cea a asiguratului ({sectiune}).";
            }
            if (e.E3_3 is < 1 or > 3 || (e.E3_2 is 51 or 52 or 54 && e.E3_3 != 1))
            {
                yield return $"{rand}: tipul de asigurat {e.E3_2} se declară doar la funcția de bază (E3_3).";
            }
            if (e.E3_4 is not ("P" or "A") || (e.E3_4 == "P" && (e.E3_5 != "" || e.E3_6 != "")))
            {
                yield return $"{rand}: perioada venitului e greșită (E3_4–E3_6).";
            }
            if (e.E3_8 < e.E3_61 + e.E3_59 + e.E3_60 + e.E3_69 + e.E3_90 || e.E3_60 < e.E3_10)
            {
                yield return $"{rand}: părțile venitului brut (prime, avantaje, tichete) depășesc venitul brut (E3_8).";
            }
            if (e.E3_3 != 1 && (e.E3_11 != 0 || e.E3_12 != 0 || e.E3_13 != 0))
            {
                yield return $"{rand}: persoanele în întreținere și deducerile se trec doar la funcția de bază (E3_11–E3_13).";
            }
            if (e.E3_12 != e.E3_121 + e.E3_122 || e.E3_122 != e.E3_1221 + e.E3_1222)
            {
                yield return $"{rand}: deducerea personală nu e suma părților ei (E3_12).";
            }
            if ((e.E3_23 == 0) != (e.E3_24 == 0))
            {
                yield return $"{rand}: venitul și impozitul scutite se completează împreună (E3_23, E3_24).";
            }
            if (e.E3_14 < 0 || e.E3_14 > e.E3_8)
            {
                yield return $"{rand}: baza impozitului ({e.E3_14}) e mai mare decât venitul brut ({e.E3_8}) (E3_14).";
            }
            if (e.E3_15 < 0 || e.E3_15 > e.E3_14)
            {
                yield return $"{rand}: impozitul ({e.E3_15}) e mai mare decât baza lui ({e.E3_14}) (E3_15).";
            }
        }
        var baza = a.E3.Where(e => e.E3_3 == 1).ToList();
        var inAfara = a.E3.Where(e => e.E3_3 == 2).ToList();
        if ((baza.Count > 0) != (a.E1 is not null) || (inAfara.Count > 0) != (a.E2 is not null))
        {
            yield return $"{cine}: totalurile impozitului (E1, E2) nu corespund rândurilor din E3.";
        }
        if (a.E1 is { } e1 && (e1.E1_1 != baza.Sum(e => e.E3_8) || e1.E1_6 != baza.Sum(e => e.E3_14)
            || e1.E1_7 != baza.Sum(e => e.E3_15) || e1.E1_4 != e1.E1_41 + e1.E1_42 || e1.E1_42 != e1.E1_421 + e1.E1_422))
        {
            yield return $"{cine}: totalurile de la funcția de bază (E1) nu se potrivesc cu E3.";
        }
        if (a.E2 is { } e2 && (e2.E2_1 != inAfara.Sum(e => e.E3_8) || e2.E2_3 != inAfara.Sum(e => e.E3_14)
            || e2.E2_4 != inAfara.Sum(e => e.E3_15)))
        {
            yield return $"{cine}: totalurile din afara funcției de bază (E2) nu se potrivesc cu E3.";
        }
    }
}
