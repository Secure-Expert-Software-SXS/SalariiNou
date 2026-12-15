namespace Salarii.Teste.Golden;

/// <summary>
/// Teste golden pentru rețineri, suma de plată, suma pe card, salariul de încadrare, ajutorul de deces și bursa
/// rezidenților (septembrie 2026, copia pseudonimizată, toți angajații activi).
/// </summary>
public class PlataGoldenTeste(ITestOutputHelper iesire)
{
    /// <summary>
    /// La angajații cu greșeala de sindicat a programului vechi (vezi <see cref="Golden.SindicatDinIstoric"/>),
    /// diferența de cotizație se regăsește, cu semn schimbat, în reținerile totale, suma de plată și suma pe card;
    /// testul o scoade din comparație și o afișează separat.
    /// </summary>
    [Fact]
    public void Retineri_si_rest_de_plata_identice_cu_programul_vechi()
    {
        var (_, conversie) = Golden.DateSauSari();
        var explicate = new List<Diferenta>();
        Golden.VerificaIdentic(iesire, (d, f, r) =>
        {
            var p = r.Plata;
            decimal sindicat = 0;
            if (f.R_SINDIC != p.Sindicat && Golden.SindicatVechiDinIstoric(conversie, f, r) == f.R_SINDIC)
            {
                sindicat = f.R_SINDIC - p.Sindicat;
                explicate.Add(new Diferenta(f.MARCA, "R_SINDIC", f.R_SINDIC, p.Sindicat));
            }
            Golden.Compara(d, f, "AVANS", f.AVANS, p.Avans);
            Golden.Compara(d, f, "AVANSCO", f.AVANSCO, p.AvansConcediuOdihna);
            Golden.Compara(d, f, "R_SINDIC final", f.R_SINDIC - sindicat, p.Sindicat);
            Golden.Compara(d, f, "RETINERI", f.RETINERI - sindicat, p.TotalRetineri);
            Golden.Compara(d, f, "DEPLATA", f.DEPLATA + sindicat, p.DePlata);
            Golden.Compara(d, f, "SUMACARD", f.SUMACARD + (p.SumaCard != 0 ? sindicat : 0), p.SumaCard);
            Golden.Compara(d, f, "RESTPLATA", f.RESTPLATA, p.RestPlata);
            Golden.Compara(d, f, "SALINCADRA", f.SALINCADRA, p.SalariuIncadrare);
            Golden.Compara(d, f, "DECES", f.DECES, p.AjutorDeces);
            Golden.Compara(d, f, "VALBURSA_C", f.VALBURSA_C, p.BursaCalculata);
            Golden.Compara(d, f, "VALBURSA", f.VALBURSA, p.Bursa);
        });
        iesire.WriteLine($"Diferențe explicate (sindicat calculat de programul vechi din salariul de acum 3 luni): {explicate.Count}");
        foreach (var x in explicate)
        {
            iesire.WriteLine($"  marca {x.Marca}: sindicat vechi {x.Vechi}, nou {x.Nou}; de plată cu {x.Vechi - x.Nou} lei mai mult");
        }
    }

    /// <summary>Valoarea fiecărei rețineri, scrisă de programul vechi înapoi în RETANG.</summary>
    [Fact]
    public void Retinerile_pe_rand_identice_cu_programul_vechi()
    {
        var (date, _) = Golden.DateSauSari();
        int luna = date.LunaCurenta.Year * 100 + date.LunaCurenta.Month;
        int Nr(DateOnly? x) => x is { } v ? v.Year * 100 + v.Month : luna;
        var vechi = date.Retang
            .Where(x => luna >= Nr(x.DE_LA) && luna <= Nr(x.PANA_LA))
            .ToLookup(x => (x.MARCA, x.ID));
        var calcul = Golden.CalculeazaLunaSauSari();
        iesire.WriteLine($"Rețineri ale lunii: {calcul.Rezultate.Sum(x => x.Rezultat.Plata.Retineri.Count)}.");
        Golden.VerificaIdentic(iesire, (d, f, r) =>
        {
            foreach (var g in r.Plata.Retineri.GroupBy(x => x.Id))
            {
                Golden.Compara(d, f, $"RETANG.VALOARE [reținerea {g.Key}]",
                    vechi[(f.MARCA, g.Key)].Sum(x => x.VALOARE), g.Sum(x => x.Valoare));
            }
        });
    }

    /// <summary>Câte cazuri nenule are copia de date pentru sumele de mai sus.</summary>
    [Fact]
    public void Datele_contin_cazuri_de_plata()
    {
        var r = Golden.CalculeazaLunaSauSari().Rezultate.Select(x => x.Rezultat).ToList();
        var cazuri = new (string Ce, int Cati)[]
        {
            ("rețineri", r.Count(x => x.Plata.TotalRetineri != 0)),
            ("sumă pe card", r.Count(x => x.Plata.SumaCard != 0)),
            ("salariu net ≤ 0 (fără rețineri)", r.Count(x => x.Contributii.SalariuNetReal <= 0)),
            ("avans", r.Count(x => x.Plata.Avans != 0)),
            ("avans de concediu", r.Count(x => x.Plata.AvansConcediuOdihna != 0)),
            ("ajutor de deces", r.Count(x => x.Plata.AjutorDeces != 0)),
            ("bursă de rezident", r.Count(x => x.Plata.Bursa != 0)),
            ("avertisment salariu sub minim", r.Count(x => x.Plata.Avertismente.Count > 0)),
        };
        foreach (var (ce, cati) in cazuri)
        {
            iesire.WriteLine($"{ce}: {cati} angajați");
        }
        Assert.All(cazuri.Take(3), c => Assert.True(c.Cati > 0, $"Nu există niciun caz de „{c.Ce}” în date."));
    }
}
