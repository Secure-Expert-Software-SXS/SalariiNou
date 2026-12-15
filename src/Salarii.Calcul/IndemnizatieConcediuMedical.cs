namespace Salarii.Calcul;

/// <summary>O lună închisă a angajatului, pentru baza de calcul a concediului medical (tabelul Istoric).</summary>
/// <param name="ZileLucratoare">Zilele lucrătoare ale lunii (ORELUCRATO).</param>
/// <param name="ZileLucrate">Zilele lucrate plus cele de concediu de odihnă și de concediu medical (ORELUCRATE + ORECO + ORECM).</param>
public sealed record LunaBazaConcediuMedical(DateOnly Luna, decimal ZileLucratoare, decimal ZileLucrate, decimal VenitBrut);

/// <param name="Baza">Suma veniturilor care intră în baza de calcul.</param>
/// <param name="Zile">Zilele corespunzătoare bazei (media zilnică = Baza / Zile).</param>
/// <param name="LuniGasite">Câte din lunile cerute (de obicei 6) au fost găsite în istoric.</param>
public sealed record BazaConcediuMedical(decimal Baza, decimal Zile, int LuniGasite);

/// <summary>O tranșă a tipului de concediu medical (CONFCM): procentul, după zilele certificatelor anterioare.</summary>
public sealed record TransaProcentConcediuMedical(int ZiDeLa, int ZiPanaLa, decimal Procent);

/// <summary>Grila de procente după durata concediului (ex. codul 01 din 1 august 2025), cu valabilitate.</summary>
public sealed record GrilaProcentConcediuMedical(DateOnly ValabilDeLa, DateOnly? ValabilPanaLa, int ZileDeLa, int ZilePanaLa, decimal Procent);

/// <summary>
/// Ce se calculează la introducerea unui certificat medical (fereastra <c>fp_cm</c> și procedura
/// <c>bazacalculcm</c> din programul vechi): baza de calcul din ultimele luni, procentul și indemnizația pe zi.
/// Plata lunară a certificatului (cine plătește fiecare zi) e în <c>CalculSalariu.ConcediiMedicale</c>.
/// </summary>
public static class IndemnizatieConcediuMedical
{
    /// <summary>Câte luni din istoric se parcurg cel mult, de la cea mai recentă (FoxPro: lnLuniMaximIstoric).</summary>
    public const int LuniMaximIstoric = 12;

    /// <summary>
    /// FoxPro <c>bazacalculcm</c> (fispers ~521). Zilele de atins sunt suma zilelor lucrătoare din cele
    /// <paramref name="nrLuni"/> luni dinaintea lunii certificatului; se adună apoi veniturile lunilor din istoric, de la
    /// cea mai recentă, până se strâng atâtea zile lucrate (ultima lună intră proporțional). Fiecare lună e plafonată
    /// la 12 salarii minime (proporțional cu zilele lucrate), iar baza totală la 12 salarii minime × 6 luni.
    /// </summary>
    /// <param name="luna">Prima zi a lunii certificatului; intră doar lunile dinaintea ei.</param>
    /// <param name="plafonSalariiMinime">Plafonul lunar în salarii minime (parametrul legal; 12 azi).</param>
    public static BazaConcediuMedical Baza(IEnumerable<LunaBazaConcediuMedical> istoric, DateOnly luna, int nrLuni, decimal salariuMinim,
        decimal plafonSalariiMinime = 12)
    {
        var anterioare = istoric.Where(x => x.Luna < luna).OrderByDescending(x => x.Luna).ToList();

        decimal zileDeAtins = 0;
        int luniGasite = 0;
        for (int i = nrLuni; i >= 1; i--)
        {
            var l = luna.AddMonths(-i);
            var dinLuna = anterioare.Where(x => x.Luna == l).ToList();
            if (dinLuna.Count > 0)
            {
                zileDeAtins += dinLuna.Min(x => x.ZileLucratoare);
                luniGasite++;
            }
        }

        decimal plafonLunar = salariuMinim * plafonSalariiMinime;
        decimal ramase = zileDeAtins, baza = 0, zile = 0;
        foreach (var m in anterioare.Take(LuniMaximIstoric))
        {
            decimal plafon = plafonLunar;
            if (m.ZileLucratoare > m.ZileLucrate)
            {
                plafon = m.ZileLucratoare != 0 ? plafonLunar * m.ZileLucrate / m.ZileLucratoare : 0;
            }
            decimal bazaLuna = 0, zileLuna = 0;
            bool gata = false;
            if (m.ZileLucrate > 0)
            {
                if (ramase - m.ZileLucrate > 0)
                {
                    ramase -= m.ZileLucrate;
                    zileLuna = m.ZileLucrate;
                    bazaLuna = m.VenitBrut;
                }
                else
                {
                    zileLuna = ramase;
                    bazaLuna = Rotunjire.LaLeu(m.VenitBrut * ramase / m.ZileLucrate);
                    gata = true;
                }
            }
            baza += Math.Min(bazaLuna, plafon);
            zile += zileLuna;
            if (gata)
            {
                break;
            }
        }
        // fp_cm.Init: baza propusă nu depășește 12 salarii minime × 6 luni.
        return new BazaConcediuMedical(Math.Min(baza, plafonLunar * 6), zile, luniGasite);
    }

    /// <summary>
    /// FoxPro <c>getprocentcm</c> (fp_cm ~348). Dacă tipul are o grilă după durată valabilă la data certificatului
    /// (data certificatului inițial, la continuare), procentul vine din ea, după zilele calendaristice ale concediului
    /// (cu cele anterioare); altfel din tranșa tipului în care cad zilele certificatelor anterioare.
    /// </summary>
    public static decimal Procent(IReadOnlyList<TransaProcentConcediuMedical> transe, IReadOnlyList<GrilaProcentConcediuMedical> grile,
        DateOnly dataCertificat, int zileAnterioare, int zileCalendaristice)
    {
        var grila = grile.Where(g => g.ValabilDeLa <= dataCertificat && (g.ValabilPanaLa ?? DateOnly.MaxValue) >= dataCertificat)
            .OrderBy(g => g.ZileDeLa).ToList();
        if (grila.Count > 0)
        {
            int durata = zileAnterioare + zileCalendaristice;
            // Ca în FoxPro (Otherwise): în afara grilei se aplică ultima tranșă.
            return (grila.FirstOrDefault(g => durata >= g.ZileDeLa && durata <= g.ZilePanaLa) ?? grila[^1]).Procent;
        }
        return transe.FirstOrDefault(t => zileAnterioare >= t.ZiDeLa && zileAnterioare <= t.ZiPanaLa)?.Procent ?? 0;
    }

    /// <summary>
    /// FoxPro <c>durata_cm</c> și <c>calcule</c>: media zilnică = baza / zile, cu 2 zecimale; indemnizația pe zi =
    /// media zilnică × procent, cu 2 zecimale.
    /// </summary>
    public static (decimal MedieZilnica, decimal IndemnizatieZilnica) PeZi(decimal baza, decimal zile, decimal procent)
    {
        decimal medie = zile != 0 ? Math.Round(baza / zile, 2, MidpointRounding.AwayFromZero) : 0;
        return (medie, Math.Round(medie * procent, 2, MidpointRounding.AwayFromZero));
    }
}
