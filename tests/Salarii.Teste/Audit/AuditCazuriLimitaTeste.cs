using Salarii.Calcul;
using Salarii.Teste.Calcul;

namespace Salarii.Teste.Audit;

/// <summary>
/// Teste scrise la auditul independent (docs/20-audit.md), nu de autorii programului. Fiecare test afirmă ce cere LEGEA
/// (sau bunul-simț al unui contabil), nu ce face programul; un test care pică aici e o constatare din raport, nu o
/// greșeală a testului. Septembrie 2026: 22 de zile lucrătoare, salariul minim 4.325 lei, suma netaxabilă 200 lei.
/// </summary>
public class AuditCazuriLimitaTeste(ITestOutputHelper iesire)
{
    private static readonly DateOnly Septembrie = new(2026, 9, 1);

    private sealed class CalendarLuniVineri : ICalendarLucru
    {
        public bool EsteZiLucratoare(DateOnly zi) => zi.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday);
    }

    private static DateOnly Zi(int zi) => new(2026, 9, zi);

    private static IntrareAngajat Angajat(decimal salariu = 6600, long marca = 1) => new()
    {
        Marca = marca,
        TipContract = "CONTRACT DE MUNCA",
        Salariu8Ore = true,
        VechimeAni = 0,
        Cnp = "1800101000000",
        SalariiTarifare = [new SalariuTarifar(new DateOnly(2024, 1, 1), null, salariu)],
        SalariuIncadrare = salariu,
        AreCard = true,
    };

    private const long Boala = 1, Maternitate = 8, CopilBolnav = 9, RiscMaternal = 15;

    private static ParametriLuna Parametri(DateOnly? luna = null) => new()
    {
        Luna = luna ?? Septembrie,
        Calendar = new CalendarLuniVineri(),
        SalariuMediu = 9192,
        Fiscal = new ParametriFiscali
        {
            SalariuMinim = 4325,
            SalariuMinimStudiiSuperioare = 4325,
            ProcentCas = 25,
            ProcentCass = 10,
            ProcentCam = 2.25m,
            GrilaImpozit = [new TransaImpozit(0, 999_999_999, 0.10m)],
            DeducerePersonala = LegeTest.Deducere,
            DeduceriSalariuMinim = LegeTest.SumaNeimpozabila(luna ?? Septembrie),
        },
        ConfigurareConcediiMedicale =
        [
            new TransaConcediuMedical(Boala, 0, 4, "Calendaristice", "Societate"),
            new TransaConcediuMedical(Boala, 5, 9999, "Calendaristice", "Asigurari"),
            new TransaConcediuMedical(Maternitate, 0, 126, "Lucratoare", "Asigurari"),
            new TransaConcediuMedical(CopilBolnav, 0, 9999, "Lucratoare", "Asigurari"),
            new TransaConcediuMedical(RiscMaternal, 0, 9999, "Lucratoare", "Asigurari"),
        ],
        TipuriConcediiMedicale = new Dictionary<long, TipConcediuMedical>
        {
            [Boala] = new(Bass: true, Faambp: false),
            [Maternitate] = new(Bass: true, Faambp: false, ScutitNeplataPrimaZi: true),
            [CopilBolnav] = new(Bass: true, Faambp: false),
            [RiscMaternal] = new(Bass: true, Faambp: false, ScutitNeplataPrimaZi: true),
        },
    };

    private void Scrie(string titlu, RezultatCalcul r)
    {
        var c = r.Contributii;
        iesire.WriteLine($"{titlu}: zile lucrate {r.ZileLucrate}, brut {r.VenitBrut}, CAS {c.Cas} (baza {c.BazaCas}, CM {c.BazaCasCm}), " +
            $"CASS {c.Cass} (baza {c.BazaCass}), CAS unitate {c.CasUnitate}, CASS unitate {c.CassUnitate}, deducere {c.DeducerePersonala}, " +
            $"baza impozit {c.BazaImpozit}, impozit {c.Impozit}, de plată {r.Plata.DePlata}");
    }

    // ------------------------------------------------------------------ pontaj

    /// <summary>
    /// Câmpul de pontaj „Zile absente” (în programul vechi „Zile Absente”; auditul l-a găsit etichetat „Ore absente”, deși
    /// calculul îl folosește ca zile). O zi absentă scade o zi de salariu: 6.600 / 22 = 300 lei.
    /// </summary>
    [Fact]
    public void O_zi_absenta_scade_o_zi_de_salariu()
    {
        var a = Angajat() with { OreSpeciale = [new OreSpecialePerioada(Zi(1), Zi(30), ZileAbsente: 1, ZileNelucrate: 0)] };
        var r = CalculSalariu.Calculeaza(a, Parametri());
        Scrie("o zi absentă", r);
        Assert.Equal(21m, r.ZileLucrate);
        Assert.Equal(6300m, r.SalariuBaza);
    }

    // ------------------------------------------------------------------ baza minimă de CAS/CASS (art. 146 alin. 5^6–5^7 CF)

    /// <summary>
    /// Pensionar pentru limită de vârstă, cu jumătate de normă și 2.000 lei: e exceptat prin lege (art. 146 alin. 5^7
    /// lit. d) de la baza minimă, deci spitalul nu are de plătit nicio diferență. Bifa „Pensionar” ar trebui să ajungă.
    /// </summary>
    [Fact]
    public void Pensionarul_cu_timp_partial_nu_are_baza_minima()
    {
        // Doar pensia pentru limită de vârstă scutește (art. 146 alin. 5^7 lit. d); în fișă e „Pensie pentru limită de vârstă”.
        var a = Angajat(2000) with { Salariu8Ore = false, OreRegimLucru = 4, Pensionar = true, PensionarLimitaVarsta = true };
        var r = CalculSalariu.Calculeaza(a, Parametri());
        Scrie("pensionar 4 ore", r);
        Assert.Equal(0m, r.Contributii.CasUnitate);
        Assert.Equal(0m, r.Contributii.CassUnitate);
    }

    /// <summary>
    /// Două contracte cu timp parțial ale aceleiași persoane, 1.000 lei fiecare (total 2.000, sub salariul minim): la
    /// fiecare contract contribuția se aduce la nivelul salariului minim (4.325 − 200 = 4.125 lei → CAS 1.031, CASS 413),
    /// deci spitalul suportă la fiecare 1.031 − 250 = 781 lei CAS și 413 − 100 = 313 lei CASS. Cele două contracte
    /// sunt identice, deci trebuie să dea aceleași sume.
    /// </summary>
    [Fact(Skip = "Audit I2: de reparat (docs/22-plan-reparatii-audit.md)")]
    public void Doua_contracte_identice_sub_minim_dau_aceeasi_diferenta_suportata_de_spital()
    {
        IntrareAngajat Contract(long marca, string loc) => Angajat(1000, marca) with
        {
            Salariu8Ore = false, OreRegimLucru = 2, TipLocMunca = loc, Cnp = "2800101000000",
        };
        var luna = CalculLuna.Calculeaza([Contract(1, "PRINCIPAL"), Contract(2, "SECUNDAR")], Parametri(), cumulPeCnp: true);
        var r1 = luna.Rezultate[0];
        var r2 = luna.Rezultate[1];
        Scrie("contract 1", r1);
        Scrie("contract 2", r2);
        Assert.Equal(781m, r1.Contributii.CasUnitate);
        Assert.Equal(313m, r1.Contributii.CassUnitate);
        Assert.Equal(r1.Contributii.CasUnitate, r2.Contributii.CasUnitate);
        Assert.Equal(r1.Contributii.CassUnitate, r2.Contributii.CassUnitate);
    }

    // ------------------------------------------------------------------ impozit pe indemnizațiile de concediu medical (art. 62 lit. c CF)

    private RezultatCalcul CuCertificat(long tip, string cod)
    {
        // Toată luna în concediu medical: 22 de zile × 200 lei = 4.400 lei indemnizație, fără salariu.
        var c = new ConcediuMedical(Zi(1), Zi(30), 30, cod) { IdCertificat = 1, TipId = tip, XDeLa = Zi(1), IndemnizatieZilnica = 200 };
        var a = Angajat() with
        {
            ConcediiMedicale = [c],
            ConcediiMedicaleDePlata = [c],
            ConcediiMedicaleSuprapuse = [new ConcediuMedicalLuna(1, "202609", Zi(30)) { CodIndemnizatieTip = cod }],
        };
        var r = CalculSalariu.Calculeaza(a, Parametri());
        Scrie($"concediu medical cod {cod} toată luna", r);
        return r;
    }

    [Fact]
    public void Indemnizatia_de_maternitate_cod_08_nu_are_impozit() => Assert.Equal(0m, CuCertificat(Maternitate, "08").Contributii.Impozit);

    /// <summary>
    /// Un cod adăugat în lista celor fără impozit se aplică doar de la luna lui: aceeași indemnizație de risc maternal are
    /// impozit în septembrie dacă scutirea e din octombrie și nu are dacă e din septembrie (recalcularea lunilor vechi).
    /// </summary>
    [Fact]
    public void Codul_fara_impozit_se_aplica_de_la_luna_lui()
    {
        decimal Impozit(DateOnly deLa)
        {
            var c = new ConcediuMedical(Zi(1), Zi(30), 30, "15") { IdCertificat = 1, TipId = RiscMaternal, XDeLa = Zi(1), IndemnizatieZilnica = 200 };
            var a = Angajat() with { ConcediiMedicale = [c], ConcediiMedicaleDePlata = [c] };
            var p = Parametri();
            p = p with { Fiscal = p.Fiscal with { ConcediiMedicaleFaraImpozit = [.. p.Fiscal.ConcediiMedicaleFaraImpozit, new("15", deLa)] } };
            return CalculSalariu.Calculeaza(a, p).Contributii.Impozit;
        }
        Assert.True(Impozit(new DateOnly(2026, 10, 1)) > 0);
        Assert.Equal(0m, Impozit(new DateOnly(2026, 9, 1)));
    }

    /// <summary>Art. 62 lit. c) CF: și indemnizația pentru îngrijirea copilului bolnav e venit neimpozabil.</summary>
    [Fact(Skip = "Audit I1: așteaptă răspunsul specialistului (docs/10, întrebarea 53); apoi codul se adaugă în ConcediiMedicaleFaraImpozit")]
    public void Indemnizatia_pentru_copilul_bolnav_cod_09_nu_are_impozit() => Assert.Equal(0m, CuCertificat(CopilBolnav, "09").Contributii.Impozit);

    /// <summary>Art. 62 lit. c) CF: și indemnizația de risc maternal e venit neimpozabil.</summary>
    [Fact(Skip = "Audit I1: așteaptă răspunsul specialistului (docs/10, întrebarea 53); apoi codul se adaugă în ConcediiMedicaleFaraImpozit")]
    public void Indemnizatia_de_risc_maternal_cod_15_nu_are_impozit() => Assert.Equal(0m, CuCertificat(RiscMaternal, "15").Contributii.Impozit);

    [Fact]
    public void Boala_obisnuita_cod_01_are_impozit_CAS_si_CASS()
    {
        var r = CuCertificat(Boala, "01");
        Assert.Equal(4400m, r.VenitBrut);
        Assert.Equal(1100m, r.Contributii.Cas);
        Assert.Equal(440m, r.Contributii.Cass);
    }

    /// <summary>
    /// Accidentul de muncă (02, 03) și boala profesională (04) nu au CAS pe indemnizație (le plătește FAAMBP); programul vechi
    /// punea CAS la 04 (auditul, T2).
    /// </summary>
    [Theory]
    [InlineData("02")]
    [InlineData("03")]
    [InlineData("04")]
    public void Accidentul_de_munca_si_boala_profesionala_nu_au_CAS_pe_indemnizatie(string cod)
    {
        var r = CuCertificat(Boala, cod);
        Assert.Equal(0m, r.Contributii.BazaCasCm);
        Assert.Equal(0m, r.Contributii.CasCm);
    }

    /// <summary>
    /// Două certificate în aceeași lună: CAS-ul pe indemnizații se rotunjește o singură dată, pe suma lunii (legea și D112:
    /// B4_8 = ROUND(B4_7 × 25%)), nu pe fiecare certificat, ca în programul vechi (auditul, T2). Sumele sunt alese așa încât
    /// cele două feluri de rotunjire să dea rezultate diferite.
    /// </summary>
    [Fact]
    public void CAS_ul_pe_doua_certificate_se_rotunjeste_o_singura_data()
    {
        ConcediuMedical Certificat(long id, int de, int pana) =>
            new(Zi(de), Zi(pana), pana - de + 1, "01") { IdCertificat = id, TipId = Boala, XDeLa = Zi(de), IndemnizatieZilnica = 101 };
        var a = Angajat() with
        {
            ConcediiMedicale = [Certificat(1, 7, 8), Certificat(2, 14, 15)],
            ConcediiMedicaleDePlata = [Certificat(1, 7, 8), Certificat(2, 14, 15)],
            ConcediiMedicaleSuprapuse =
            [
                new ConcediuMedicalLuna(1, "202609", Zi(8)) { CodIndemnizatieTip = "01" },
                new ConcediuMedicalLuna(2, "202609", Zi(15)) { CodIndemnizatieTip = "01" },
            ],
        };
        var r = CalculSalariu.Calculeaza(a, Parametri());
        Scrie("două certificate", r);
        var indemnizatii = r.ConcediiMedicale.Select(c => c.SumaIndemnizatieAngajator + c.SumaIndemnizatieBuget + c.SumaIndemnizatieFaambp).ToList();
        Assert.Equal(2, indemnizatii.Count);
        Assert.NotEqual(0m, DiferenteProgramVechi.RotunjireCasCm(r, 25));
        Assert.Equal(Rotunjire.LaLeu(indemnizatii.Sum() * 25 / 100), r.Contributii.CasCm);
    }

    // ------------------------------------------------------------------ scutiri

    /// <summary>Handicap grav / accentuat: scutit de impozit (art. 60 pct. 1 CF), dar CAS și CASS se rețin întregi.</summary>
    [Fact]
    public void Persoana_cu_handicap_e_scutita_doar_de_impozit()
    {
        var r = CalculSalariu.Calculeaza(Angajat() with { ScutitImpozit = true, ScutitCas = true, ScutitCass = true }, Parametri());
        Scrie("handicap", r);
        Assert.Equal(1650m, r.Contributii.Cas);
        Assert.Equal(660m, r.Contributii.Cass);
        Assert.Equal(0m, r.Contributii.Impozit);
        Assert.Equal(6600m - 1650m - 660m, r.Plata.DePlata);
    }

    // ------------------------------------------------------------------ angajare, încetare

    [Fact]
    public void Incetarea_in_15_septembrie_plateste_11_zile()
    {
        var r = CalculSalariu.Calculeaza(Angajat() with { DataIncetare = Zi(15) }, Parametri());
        Scrie("încetare 15.09", r);
        Assert.Equal(11m, r.ZileLucrate);
        Assert.Equal(3300m, r.VenitBrut);
    }

    [Fact]
    public void Angajat_si_plecat_in_aceeasi_luna()
    {
        var r = CalculSalariu.Calculeaza(Angajat() with { DataAngajare = Zi(7), DataIncetare = Zi(18) }, Parametri());
        Scrie("7–18.09", r);
        Assert.Equal(10m, r.ZileLucrate);
        Assert.Equal(3000m, r.VenitBrut);
    }

    // ------------------------------------------------------------------ venit zero, doar prime, rețineri mari

    [Fact]
    public void Toata_luna_fara_plata_da_zero_peste_tot_si_nu_retine_nimic()
    {
        var a = Angajat() with
        {
            Concedii = [new Concediu(Zi(1), Zi(30), 22, TipConcediu.FaraPlata)],
            Retineri = [new RetinereAngajat(5, 300, 0, 0) { Tip = "POPRIRI" }],
        };
        var r = CalculSalariu.Calculeaza(a, Parametri());
        Scrie("fără plată", r);
        Assert.Equal(0m, r.VenitBrut);
        Assert.Equal(0m, r.Contributii.Cas);
        Assert.Equal(0m, r.Contributii.CasUnitate);
        Assert.Equal(0m, r.Plata.TotalRetineri);
        Assert.Equal(0m, r.Plata.DePlata);
    }

    [Fact]
    public void Venit_doar_dintr_o_prima_are_contributii_si_impozit_pe_prima()
    {
        var a = Angajat() with
        {
            Concedii = [new Concediu(Zi(1), Zi(30), 22, TipConcediu.FaraPlata)],
            Prime = [new Prima(Zi(10), 1000)],
        };
        var r = CalculSalariu.Calculeaza(a, Parametri());
        Scrie("doar primă", r);
        Assert.Equal(1000m, r.VenitBrut);
        Assert.Equal(250m, r.Contributii.Cas);
        Assert.Equal(100m, r.Contributii.Cass);
    }

    /// <summary>
    /// Cod procedură civilă, art. 729: din salariul net se poate reține cel mult 1/3 pentru o datorie și cel mult 1/2
    /// pentru mai multe. Două popriri de câte 2.000 lei la un net de 3.861 lei ar trebui limitate la 1.930 lei în total.
    /// </summary>
    [Fact(Skip = "Audit I3: de reparat (docs/22-plan-reparatii-audit.md)")]
    public void Popririle_se_limiteaza_la_jumatate_din_salariul_net()
    {
        var a = Angajat() with
        {
            Retineri =
            [
                new RetinereAngajat(5, 2000, 0, 0) { Tip = "POPRIRI" },
                new RetinereAngajat(6, 2000, 0, 0) { Tip = "POPRIRI" },
            ],
        };
        var r = CalculSalariu.Calculeaza(a, Parametri());
        Scrie("două popriri", r);
        decimal net = r.Contributii.SalariuNetReal;
        iesire.WriteLine($"net {net}, popriri {r.Plata.Popriri}, de plată {r.Plata.DePlata}");
        Assert.True(r.Plata.Popriri <= Math.Floor(net / 2), $"Popriri {r.Plata.Popriri} din net {net}: peste jumătate.");
    }

    // ------------------------------------------------------------------ CNP-uri de străini

    /// <summary>
    /// CNP-urile rezidenților străini încep cu 7 sau 8 (orice secol) și cu 9 (străini). Un medic rezident străin născut în
    /// 2003 are 23 de ani și dreptul la deducerea pentru tineri (15% din salariul minim = 648 lei), la un venit de 5.000 lei.
    /// </summary>
    [Fact]
    public void Tanarul_cu_CNP_de_rezident_strain_primeste_deducerea_pentru_tineri()
    {
        var r = CalculSalariu.Calculeaza(Angajat(5000) with { Cnp = "7030515000000" }, Parametri());
        Scrie("CNP 7…, născut 2003", r);
        iesire.WriteLine($"vârsta socotită: {CalculSalariu.AniDinCnp("7030515000000", Septembrie)}");
        Assert.Equal(648m, r.Contributii.DeducerePersonalaTanar);
    }

    // ------------------------------------------------------------------ salariul minim

    [Fact]
    public void Salariul_exact_la_minim_are_200_lei_netaxabili_si_restul_taxat()
    {
        var r = CalculSalariu.Calculeaza(Angajat(4325), Parametri());
        Scrie("salariul minim", r);
        // (4.325 − 200) × 25% = 1.031,25 → 1.031; × 10% = 412,5 → 413.
        Assert.Equal(1031m, r.Contributii.Cas);
        Assert.Equal(413m, r.Contributii.Cass);
        // Net 2.881; deducere 20% × 4.325 = 865; baza = 2.881 − 865 − 200 = 1.816 → impozit 182.
        Assert.Equal(865m, r.Contributii.DeducerePersonala);
        Assert.Equal(182m, r.Contributii.Impozit);
    }

    /// <summary>Decembrie 2026 → ianuarie 2027: suma netaxabilă are rânduri doar până la 31.12.2026.</summary>
    [Fact]
    public void In_ianuarie_2027_sablonul_nu_mai_are_suma_netaxabila()
    {
        var reguli = LegeTest.SumaNeimpozabila(new DateOnly(2027, 1, 1));
        iesire.WriteLine($"Reguli pentru ianuarie 2027: {reguli.Count(x => x.PanaLa >= new DateOnly(2027, 1, 1))}");
        Assert.DoesNotContain(reguli, x => x.DeLa <= new DateOnly(2027, 1, 1) && x.PanaLa >= new DateOnly(2027, 1, 1));
    }
}
