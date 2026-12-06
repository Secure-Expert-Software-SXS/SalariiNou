namespace Salarii.Calcul.D112;

/// <summary>
/// Regulile de verificare ANAF (structura D112 de la 07/2026, coloana „verificări”) aplicate cifrelor calculate,
/// înainte de depunere. Fiecare mesaj spune marca, câmpul și ce e greșit. Deocamdată: antetul asiguratului și
/// secțiunea A.
/// </summary>
public static class VerificareD112
{
    public static IEnumerable<string> Verifica(AsiguratD112 a, ParametriLuna p)
    {
        string cine = $"Marca {a.Marci[0]}";
        if (!Salarii.Domeniu.NomenclatoareAnaf.EsteCasaSanatate(a.CasaSn))
        {
            yield return $"{cine}: casa de sănătate lipsește sau nu e din lista ANAF (casaSn).";
        }
        if (a.DataSf is { } sf && (sf < a.DataAng || sf > p.Luna.AddMonths(1).AddDays(-1)))
        {
            yield return $"{cine}: data ieșirii e înainte de angajare sau după luna declarației (dataSf).";
        }
        if (a.A is not { } x)
        {
            yield break;
        }
        int nzl = 0;
        for (var zi = p.Luna; zi < p.Luna.AddMonths(1); zi = zi.AddDays(1))
        {
            nzl += p.Calendar.EsteZiLucratoare(zi) ? 1 : 0;
        }
        int orePeZi = x.A_3 == "N" ? x.A_4 : int.TryParse(x.A_3.AsSpan(1), out int i) ? i : 0;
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
}
