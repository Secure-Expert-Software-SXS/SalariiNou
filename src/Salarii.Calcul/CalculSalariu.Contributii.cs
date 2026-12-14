namespace Salarii.Calcul;

/// <summary>
/// Contribuțiile angajatului (șomaj, CAS, CASS), venitul net, deducerea personală, sindicatul, impozitul și
/// anularea normei de hrană (FoxPro ~9612–10183). Totul rulează într-o buclă: dacă salariul net depășește plafonul
/// din setarea 149, norma de hrană se anulează (se scade și din venitul brut) și calculul se reia.
/// </summary>
public static partial class CalculSalariu
{
    private static void CalculeazaContributiiSiImpozit(Stare s)
    {
        var a = s.Intrare;
        var set = s.Setari;
        var fisc = s.Parametri.Fiscal;
        var ant = a.ContributiiAlteContracte ?? new SumeContributiiCnp();
        var r = new RezultatContributii();

        // FoxPro ~8539: salariul minim al angajatului (cu studii superioare, dacă e cazul).
        decimal salariuMinim = a.SalariuMinimStudiiSuperioare ? fisc.SalariuMinimStudiiSuperioare : fisc.SalariuMinim;
        bool contractBaza = a.TipContract.Trim() == "CONTRACT DE MUNCA" && a.TipLocMunca.Trim() == "PRINCIPAL";
        bool platitorImpozit = !a.FaraImpozit && !a.ScutitImpozit;
        // m.VenitBrut1 din FoxPro: formula sindicatului îl folosește pe cel dinaintea anulării normei de hrană.
        decimal venitBrut1PentruSindicat = s.VenitBrut1;

        // FoxPro ~9633: suma neimpozabilă pentru salariul minim (doar în perioadele din lege).
        decimal deducereSalMin = a.SalariuIncadrare == salariuMinim ? DeducereSalariuMinimLuna(s, salariuMinim) : 0;
        // Suma nu intră nici în baza CAM: OUG 89/2025 art. III alin. (1) face derogare și de la art. 220^4 alin. (1) din
        // Codul fiscal („nu se datorează impozit pe venit şi contribuţii sociale obligatorii”). Programul vechi o lăsa în baza CAM.
        s.BazaCam = Math.Max(0, s.BazaCam - deducereSalMin);

        // Concediile medicale care ating luna: partea plătită de unitate (scade din baza CAS pe CM) și baza CASS pe CM.
        var cmLuna = ConcediiMedicaleSuprapuse(s);
        decimal cmUnitateCertificate = cmLuna.Sum(c => c.SumaAngajator);
        decimal bazaCassCm = BazaCassConcediiMedicale(s, cmLuna);
        // FoxPro ~9880: indemnizațiile de maternitate (cod 08) plătite în lună scad din baza de impozit; lista codurilor fără
        // impozit e regula legală ConcediiMedicaleFaraImpozit (auditul, I1).
        decimal reducereMaternitate = s.RanduriCM
            .Where(c => fisc.FaraImpozit(c.Certificat.CodIndemnizatie, s.Parametri.Luna))
            .Sum(c => c.SumaIndAng + c.SumaIndBug + c.SumaIndFas);

        // FoxPro ~9596: tichete de masă (numărul se stabilește înainte de buclă).
        decimal nrBonuri = a.BonuriManual
            ? a.NrBonuriManual
            : Math.Min(Math.Min(s.ZileLunaL, Rotunjire.LaLeu(s.ZileLucrate)), a.FaraBonuri ? 0 : a.DreptBonuri);
        decimal valoareBonuri = Math.Round(nrBonuri * set.ValoareTichet, 2, MidpointRounding.AwayFromZero);
        decimal impozitBonuri = platitorImpozit ? Rotunjire.LaLeu(valoareBonuri * fisc.ProcentImpozitTichete / 100) : 0;

        // Salariul minim proporțional cu timpul lucrat (pentru CAS/CASS suportate de unitate).
        decimal oreReg = a.OreRegimLucru;
        decimal zileGarda = oreReg != 0 ? Rotunjire.LaLeu(s.OreGarda / oreReg) : 0;
        zileGarda += zileGarda == 0 && s.OreGarda != 0 ? 1 : 0;
        // Cât timp există suma netaxabilă la salariul minim, salariul minim folosit ca bază minimă de CAS/CASS scade cu
        // suma netaxabilă, pentru toți cei la care se aplică baza minimă (OUG 168/2022 art. XXXVII alin. 5, OUG 156/2024
        // art. LXVI alin. 5; ANAF, structura D112: „sm = sm − 300” la A_13P și A_11P). Programul vechi nu scădea suma.
        decimal sumaNetaxabilaLuna = fisc.DeduceriSalariuMinim
            .FirstOrDefault(d => s.Parametri.Luna >= d.DeLa && s.Parametri.Luna <= d.PanaLa)?.Suma ?? 0;
        decimal salMinProportional = (salariuMinim - sumaNetaxabilaLuna) / s.ZileLunaL
            * (s.ZileLucrate + s.ZileCO + s.ZileCE + s.ZileCoZLCS + zileGarda);

        bool nhInVenitBrut = set.NormaHranaInVenitBrut;
        bool nhInContributii = set.NormaHranaInContributii && !nhInVenitBrut;
        bool anulata = false;
        bool exceptat = false;
        // Exceptați de la baza minimă (art. 146 alin. 5^7 CF): gradul de handicap, pensionarii pentru limită de vârstă,
        // elevii și studenții sub 26 de ani. Programul vechi scutea orice pensionar (~9689); legea, doar limita de vârstă.
        bool scutitCas = a.ScutitCas || a.PensionarLimitaVarsta || a.ElevStudentSub26;
        bool scutitCass = a.ScutitCass || a.PensionarLimitaVarsta || a.ElevStudentSub26;
        while (true)
        {
            decimal nh = s.NormaHrana;
            var cm = s.CM;

            // ---- Șomaj (~9703)
            decimal bazaSomaj = s.VenitBrut - a.Prima2 - cm.Asigurari - cm.Accident - deducereSalMin
                + (nhInContributii ? nh : 0) + (set.Prima2InBazaSomaj ? a.Prima2 : 0);
            decimal somaj = Somaj(fisc, bazaSomaj);
            if (a.Pensionar)
            {
                bazaSomaj = 0;
                somaj = 0;
            }
            decimal somajNh = nhInVenitBrut ? Somaj(fisc, nh) : 0;

            // ---- CAS (~9725)
            decimal bazaCas = s.VenitBrut - cm.Unitate - cm.Asigurari - cm.Accident - deducereSalMin + (nhInContributii ? nh : 0);
            decimal casNh = nhInVenitBrut ? Procent(fisc.ProcentCas, nh) : 0;
            decimal bazaCasCm = Math.Max(cm.Unitate + cm.Asigurari - cmUnitateCertificate, 0);
            decimal bazaCasMarca = bazaCas + bazaCasCm;
            decimal bazaCasCnpAnterior = ant.BazaCas + ant.BazaCasCm;
            if (fisc.NrSalariiMediiPlafonareCas > 0)
            {
                decimal plafon = fisc.NrSalariiMediiPlafonareCas * s.Parametri.SalariuMediu;
                if (bazaCasCnpAnterior + bazaCasMarca > plafon)
                {
                    bazaCasMarca = plafon - bazaCasCnpAnterior;
                    bazaCas = bazaCasMarca - bazaCasCm;
                }
            }
            decimal casCm = Procent(fisc.ProcentCas, bazaCasCm);
            decimal bazaCasTotal = bazaCasMarca + bazaCasCnpAnterior;
            decimal cas = Procent(fisc.ProcentCas, bazaCasTotal) - (ant.CasSalariu + ant.CasCm);
            decimal casSalariu = Math.Max(cas - casCm, 0);
            decimal bazaCasUnitate = Math.Max(salMinProportional - bazaCas, 0);
            decimal casUnitate = 0;
            int casSubMinim = 0;
            if (bazaCasUnitate > 0)
            {
                // Ca în FoxPro: se scade CASS-ul (nu CAS-ul) suportat de unitate pe celelalte contracte.
                casUnitate = Procent(fisc.ProcentCas, salMinProportional) - casSalariu - ant.CassUnitate;
                casSubMinim = 1;
            }
            bool subMinimCas = bazaCasUnitate > 0 && s.VenitBrut != 0 && bazaCasTotal <= salMinProportional;
            if (a.VenitBrutDepasesteMinim || scutitCas || s.VenitBrut == 0 || bazaCasTotal > salMinProportional)
            {
                bazaCasUnitate = 0;
                casUnitate = 0;
                if (!a.VenitBrutDepasesteMinim || scutitCas)
                {
                    casSubMinim = 0;
                }
            }
            // Valorile de mai sus (BazaCasCmN, CasAngCmNp) intră în cumulul pe CNP; pe fișă rămân cele recalculate
            // pe fiecare certificat (FoxPro PlafonareCas_201801_201806, ~2578).
            decimal bazaCasCmInitiala = bazaCasCm;
            decimal casCmInitial = casCm;
            if (s.RanduriCM.Count > 0)
            {
                (bazaCasCm, casCm) = CasPeCertificate(s);
                cas = casSalariu + casCm;
            }

            // ---- CASS (~9808)
            decimal bazaCass = s.VenitBrut - cm.Unitate - cm.Asigurari - cm.Accident - deducereSalMin
                + bazaCassCm + (nhInContributii ? nh : 0);
            decimal cassNh = nhInVenitBrut ? Procent(fisc.ProcentCass, nh) : 0;
            decimal cassTichete = set.CassPeTichete && valoareBonuri != 0 ? Procent(fisc.ProcentCass, valoareBonuri) : 0;
            decimal bazaCassNp = bazaCass;
            decimal bazaCassCnp = bazaCass + ant.BazaCass;
            if (fisc.NrSalariiMediiPlafonareCass > 0)
            {
                decimal plafon = fisc.NrSalariiMediiPlafonareCass * s.Parametri.SalariuMediu;
                if (bazaCassCnp > plafon)
                {
                    bazaCassCnp = plafon;
                    bazaCass = bazaCassCnp - ant.BazaCass;
                }
            }
            decimal cassTotal = Procent(fisc.ProcentCass, bazaCassCnp);
            decimal cass = cassTotal - ant.Cass;
            decimal bazaCassUnitate = Math.Max(salMinProportional - bazaCassCnp, 0);
            decimal cassUnitate = 0;
            int cassSubMinim = 0;
            if (bazaCassUnitate > 0)
            {
                // Ca în FoxPro: se scade CAS-ul (nu CASS-ul) suportat de unitate pe celelalte contracte.
                cassUnitate = Procent(fisc.ProcentCass, salMinProportional) - cassTotal - ant.CasUnitate;
                cassSubMinim = 1;
            }
            bool subMinimCass = bazaCassUnitate > 0 && s.VenitBrut != 0;
            // Exceptatul nu plătește diferența, dar D112 îl declară „exceptat” (asigExc 1) cu motivul lui.
            exceptat = !a.VenitBrutDepasesteMinim && (subMinimCas && scutitCas || subMinimCass && scutitCass);
            if (a.VenitBrutDepasesteMinim || scutitCass || s.VenitBrut == 0)
            {
                bazaCassUnitate = 0;
                cassUnitate = 0;
                if (!a.VenitBrutDepasesteMinim || scutitCas)
                {
                    cassSubMinim = 0;
                }
            }
            cass += cassTichete;

            // ---- Venit net (~9886), rețineri (~9890)
            decimal venitNet = s.VenitBrut - somaj - cas - cass;
            var retineri = CalculeazaRetineri(s);

            // ---- Deducerea personală (~3725)
            var deducere = DeducerePersonala(s, contractBaza, nhInVenitBrut ? s.VenitBrut : s.VenitBrut + nh);

            // ---- Sindicat (~9946) și rețineri deductibile (SMSR, FSMAPR)
            decimal sindicat = CotizatieSindicat(s, venitBrut1PentruSindicat);
            var retineriLuna = s.Neangajat ? retineri.Where(x => x.Id == set.IdRetinereAvans).ToList() : retineri;
            decimal smsr = set.SmsrDeductibil ? retineriLuna.Where(x => x.Id == set.IdRetinereSmsr).Sum(x => x.Valoare) : 0;
            if (set.SmsrAnuleazaSindicat && retineriLuna.Any(x => x.Id == set.IdRetinereSmsr))
            {
                sindicat = 0;
            }
            decimal fsmapr = set.FsmaprDeductibil ? retineriLuna.Where(x => x.Id == set.IdRetinereFsmapr).Sum(x => x.Valoare) : 0;
            if (set.FsmaprAnuleazaSindicat && retineriLuna.Any(x => x.Id == set.IdRetinereFsmapr))
            {
                sindicat = 0;
            }

            // ---- Impozit (~10069)
            // Codul fiscal, art. 78 alin. (2): cotizația sindicală (și reținerile deductibile ca ea) se scade doar la
            // funcția de bază; la celelalte contracte baza e venitul brut minus contribuțiile. Programul vechi le scădea
            // la orice contract.
            decimal alteDeduceri = contractBaza ? (a.Sindicat.Membru ? sindicat : 0) + smsr + fsmapr : 0;
            decimal bazaImpozitInitiala = Math.Max(venitNet - deducere.Total - reducereMaternitate - alteDeduceri, 0);
            bazaImpozitInitiala = Rotunjire.LaLeu(bazaImpozitInitiala);
            decimal bazaImpozitInainteDeScutire = bazaImpozitInitiala;
            if (!platitorImpozit)
            {
                bazaImpozitInitiala = 0;
            }
            decimal bazaCalculImpozit = bazaImpozitInitiala - deducereSalMin;
            decimal impozit = 0;
            if (!(bazaCalculImpozit == 0 && s.VenitBrut == 0))
            {
                // Diferența de impozit scrisă de mână („Alte sume”: „se adaugă la impozitul calculat”). Programul vechi o aduna
                // doar la cumulul pe CNP, deci la un singur contract nu avea efect (auditul, I8).
                impozit = Impozit(fisc, bazaCalculImpozit + (nhInVenitBrut ? 0 : nh)) - Impozit(fisc, nh) + a.ImpozitDiferenta;
                if (ant.BazaImpozit != 0)
                {
                    decimal bazaAnt = ant.BazaImpozit;
                    decimal nhAnt = ant.NormaHrana;
                    if (!nhInVenitBrut)
                    {
                        bazaAnt += nhAnt;
                        nhAnt = 0;
                    }
                    decimal impozitTotal = Impozit(fisc, bazaCalculImpozit + nh + bazaAnt) - Impozit(fisc, nh + nhAnt);
                    impozit = impozitTotal - ant.Impozit + (nhInVenitBrut ? 1 : -1) * ant.ImpozitNormaHrana
                        + a.ImpozitDiferenta;
                }
            }
            decimal bazaImpozit = Math.Max(bazaCalculImpozit - (nhInVenitBrut ? nh : 0), 0);
            impozit = Math.Max(impozit, 0);

            // ---- Impozitul pe norma de hrană (~10142)
            decimal impozitNh = platitorImpozit ? Rotunjire.LaLeu(nh * fisc.ProcentImpozitTichete / 100) : 0;
            decimal impozitNhTotal = impozitNh + a.ImpozitNormaHranaSuplimentar;

            r = new RezultatContributii
            {
                DeducereSalariuMinim = deducereSalMin,
                BazaSomaj = bazaSomaj,
                Somaj = somaj,
                SomajNormaHrana = somajNh,
                BazaCas = bazaCas,
                BazaCasCm = bazaCasCm,
                BazaCasCmInitiala = bazaCasCmInitiala,
                Cas = cas,
                CasSalariu = casSalariu,
                CasCm = casCm,
                CasCmInitial = casCmInitial,
                // Câmpuri întregi în tabelul vechi: valoarea se rotunjește la salvare.
                BazaCasUnitate = Rotunjire.LaLeu(bazaCasUnitate),
                CasUnitate = casUnitate,
                CasSubSalariuMinim = casSubMinim,
                ExceptatBazaMinima = exceptat,
                CasNormaHrana = casNh,
                BazaCassFaraPlafon = bazaCassNp,
                BazaCass = bazaCass,
                Cass = cass,
                CassTichete = cassTichete,
                BazaCassUnitate = Rotunjire.LaLeu(bazaCassUnitate),
                CassUnitate = cassUnitate,
                CassSubSalariuMinim = cassSubMinim,
                CassNormaHrana = cassNh,
                VenitNet = venitNet,
                DeducerePersonalaBaza = deducere.Baza,
                DeducerePersonalaTanar = deducere.Tanar,
                DeducerePersonalaCopii = deducere.Copii,
                DeducerePersonala = deducere.Total,
                ReducereMaternitate = reducereMaternitate,
                Sindicat = sindicat,
                RetinereSmsr = smsr,
                RetinereFsmapr = fsmapr,
                AlteDeduceri = alteDeduceri,
                BazaImpozit = bazaImpozit,
                BazaImpozitInainteDeScutire = bazaImpozitInainteDeScutire,
                Impozit = impozit,
                SalariuNetReal = venitNet - impozit,
                NrBonuri = nrBonuri,
                ValoareBonuri = valoareBonuri,
                ImpozitBonuri = impozitBonuri,
                ImpozitNormaHrana = impozitNh,
                ImpozitNormaHranaTotal = impozitNhTotal,
                NormaHranaAnulata = anulata,
                Retineri = retineri,
            };

            // ---- Anularea normei de hrană (~10161)
            decimal salariuNet = s.VenitBrut - cass - cas - somaj - impozit - impozitNhTotal - impozitBonuri;
            if (nh == 0 || salariuNet <= set.PlafonAnulareNormaHrana)
            {
                break;
            }
            anulata = true;
            s.VenitBrut1 -= nh;
            s.VenitBrut -= nh;
            s.BazaCam -= nh;
            s.NormaHrana = 0;
        }
        s.Contributii = r;
    }

    /// <summary>FoxPro <c>Calcul_Contributie_Angajat</c> (proced.prg ~2155): procent rotunjit la leu.</summary>
    private static decimal Procent(decimal procent, decimal baza) => Rotunjire.LaLeu(baza * procent / 100);

    /// <summary>Șomajul: dacă baza e pozitivă și rezultatul rotunjit e 0 (cu procent nenul), se reține 1 leu.</summary>
    private static decimal Somaj(ParametriFiscali f, decimal baza)
    {
        decimal v = Procent(f.ProcentSomaj, baza);
        return baza > 0 && v == 0 && f.ProcentSomaj != 0 ? 1 : v;
    }

    /// <summary>Impozitul: prima tranșă din grilă care conține baza (fără tranșă: 0).</summary>
    private static decimal Impozit(ParametriFiscali f, decimal baza)
    {
        var transa = f.GrilaImpozit.FirstOrDefault(t => baza >= t.DeLa && baza <= t.PanaLa);
        return transa is null ? 0 : Rotunjire.LaLeu(baza * transa.Procent);
    }

    /// <summary>
    /// După FoxPro <c>PlafonareCas_201801_201806</c> (~2578), care rulează în orice lună: baza CAS pe concediile medicale
    /// plătite în lună devine suma indemnizațiilor de sănătate (OUG 158/2005). Diferențe față de programul vechi, după
    /// lege și structura D112 (B3_7 = D_20 + D_21, B4_8 = ROUND(B4_7 × 25%)):
    /// - CAS-ul se calculează o singură dată, pe suma indemnizațiilor (programul vechi rotunjea pe fiecare certificat,
    ///   iar la mai multe certificate ieșea uneori cu 1 leu mai mult decât primește ANAF);
    /// - certificatele de accident de muncă și boală profesională (02, 03 și 04, plătite din FAAMBP, Legea 346/2002)
    ///   nu au CAS (programul vechi scotea doar 02 și 03).
    /// Plafonarea propriu-zisă din 2018 (35% din salariul minim de atunci) privește doar certificatele începute în 2018
    /// și nu e implementată.
    /// </summary>
    private static (decimal Baza, decimal Cas) CasPeCertificate(Stare s)
    {
        decimal baza = s.RanduriCM
            .Where(r => !EsteAccidentDeMunca(r.Certificat.CodIndemnizatie))
            .Sum(r => r.SumaIndAng + r.SumaIndBug + r.SumaIndFas);
        return (baza, Procent(s.Parametri.Fiscal.ProcentCas, Math.Max(baza, 0)));
    }

    /// <summary>Concediile pentru accident de muncă și boală profesională (FAAMBP, Legea 346/2002): codurile 02, 03, 04.</summary>
    public static bool EsteAccidentDeMunca(string codIndemnizatie) => codIndemnizatie.Trim() is "02" or "03" or "04";

    /// <summary>
    /// Salariul de bază al lunii pentru toată perioada contractului (SalBazaZL: tarifar proporțional + indemnizația
    /// de conducere + salariul de merit, adunate pe sub-perioade).
    /// </summary>
    private static decimal SalariuBazaZileLucratoare(Stare s) => s.Perioade.Sum(p => p.SalBazaRlz);

    /// <summary>Certificatele care ating luna, cu sumele calculate acum pentru cele plătite în luna de calcul.</summary>
    private static List<ConcediuMedicalLuna> ConcediiMedicaleSuprapuse(Stare s)
    {
        string luna = $"{s.Parametri.Luna:yyyyMM}";
        var calculate = s.RanduriCM.GroupBy(c => c.Certificat.IdCertificat).ToDictionary(g => g.Key, g => g.Last());
        return s.Intrare.ConcediiMedicaleSuprapuse
            .Select(c => c.Luna.Trim() == luna && calculate.TryGetValue(c.IdCertificat, out var rc)
                ? c with { SumaAngajator = rc.SumaIndAng, SumaBuget = rc.SumaIndBug, SumaFaambp = rc.SumaIndFas }
                : c)
            .ToList();
    }

    /// <summary>FoxPro <c>getbazacasscm_angajatcurent</c> (~4087): concediile medicale care intră în baza CASS.</summary>
    private static decimal BazaCassConcediiMedicale(Stare s, List<ConcediuMedicalLuna> cm)
    {
        var regula = s.Parametri.Fiscal.CassConcediiMedicale;
        if (s.Parametri.Luna < regula.AplicabilDeLa)
        {
            return 0;
        }
        decimal Suma(ConcediuMedicalLuna c) => c.SumaAngajator + c.SumaBuget + c.SumaFaambp;
        // O dată de sfârșit goală e mai mică decât orice dată (ca în FoxPro).
        bool Inainte(ConcediuMedicalLuna c) => (c.PanaLa ?? DateOnly.MinValue) < regula.DataSchimbare;
        decimal exclus = Math.Max(cm.Where(c => Inainte(c) && !regula.CoduriExcluseInainte.Contains(c.CodIndemnizatieTip.Trim())).Sum(Suma), 0);
        decimal inclus = Math.Max(cm.Where(c => !Inainte(c) && regula.CoduriIncluseDupa.Contains(c.CodIndemnizatieTip.Trim())).Sum(Suma), 0);
        return exclus + inclus;
    }

    /// <summary>FoxPro <c>getsumadeduceresuplimentarasalminim</c> (~4206).</summary>
    private static decimal DeducereSalariuMinimLuna(Stare s, decimal salariuMinim)
    {
        var a = s.Intrare;
        var regula = s.Parametri.Fiscal.DeduceriSalariuMinim
            .FirstOrDefault(d => s.Parametri.Luna >= d.DeLa && s.Parametri.Luna <= d.PanaLa);
        if (regula is null)
        {
            return 0;
        }
        decimal venit = s.VenitBrut;
        if (s.Setari.NormaHranaInVenitBrut && regula.VenitFaraNormaHrana)
        {
            venit -= s.NormaHrana;
        }
        else if (!s.Setari.NormaHranaInVenitBrut && !regula.VenitFaraNormaHrana)
        {
            venit += s.NormaHrana;
        }
        if (!(a.TipContract.Trim() == "CONTRACT DE MUNCA" && a.Salariu8Ore && a.TipLocMunca.Trim() == "PRINCIPAL"
              && a.SalariuIncadrare == salariuMinim && venit <= regula.PlafonVenitBrut))
        {
            return 0;
        }
        decimal zile = Math.Min(s.ZileLucrate + s.ZileCO + s.ZileCE + s.CM.ZileUnitate + s.CM.ZileAsigurari + s.CM.ZileAccident,
            s.ZileLunaL);
        return zile < s.ZileLunaL ? Rotunjire.LaLeu(regula.Suma * (zile / s.ZileLunaL)) : regula.Suma;
    }

    private sealed record Deducere(decimal Baza, decimal Tanar, decimal Copii)
    {
        public decimal Total => Math.Max(Baza + Tanar + Copii, 0);
    }

    /// <summary>FoxPro <c>setdeducerepersonala_2023</c> (~3725) și <c>setdeduceresuplimentara</c> (~3829).</summary>
    private static Deducere DeducerePersonala(Stare s, bool contractBaza, decimal venitBrut)
    {
        var a = s.Intrare;
        var fisc = s.Parametri.Fiscal;
        var regula = fisc.DeducerePersonala
            ?? throw new NotSupportedException(
                $"Lipsesc parametrii legali ai deducerii personale pentru {s.Parametri.Luna:MM.yyyy} (deducerea dinainte de 2023 nu e implementată).");
        if (!contractBaza)
        {
            return new Deducere(0, 0, 0);
        }
        decimal sm = fisc.SalariuMinim;
        int persoane = Math.Clamp(a.PersoaneIntretinere, 0, regula.ProcenteLaSalariuMinim.Count - 1);
        decimal procentInitial = regula.ProcenteLaSalariuMinim[persoane];
        decimal? procent = null;
        if (venitBrut >= 1 && venitBrut <= sm)
        {
            procent = procentInitial;
        }
        else
        {
            int transe = (int)(regula.VenitMaximPesteSalariuMinim / regula.PasVenit);
            for (int k = 1; k <= transe; k++)
            {
                // Tranșele au limite întregi, ca în programul vechi: SM+1 – SM+50, SM+51 – SM+100 …
                decimal deLa = sm + 1 + regula.PasVenit * (k - 1);
                decimal panaLa = sm + regula.PasVenit * k;
                if (venitBrut >= deLa && venitBrut <= panaLa)
                {
                    procent = procentInitial - regula.ScaderePeTransa * k;
                    break;
                }
            }
        }
        // Trunchiere, ca în programul vechi (Int după Round).
        decimal baza = procent is { } p ? decimal.Truncate(sm * p / 100) : 0;

        decimal tanar = 0;
        if (AniDinCnp(a.Cnp, s.Parametri.Luna) < regula.VarstaTanar && venitBrut <= sm + regula.VenitMaximPesteSalariuMinim)
        {
            tanar = decimal.Truncate(sm * regula.ProcentTanar / 100);
        }
        int copii = a.CnpCopiiScoala.Count(c => AniDinCnp(c, s.Parametri.Luna) < regula.VarstaCopil);
        return new Deducere(baza, tanar, regula.DeducereCopilScoala * copii);
    }

    /// <summary>
    /// FoxPro <c>AniFromCNP</c> (proced.prg ~2364): anii împliniți, din secol (prima cifră), anul și luna nașterii.
    /// Ca acolo, în luna nașterii persoana e socotită încă de vârsta anterioară.
    /// </summary>
    public static int AniDinCnp(string cnp, DateOnly luna)
    {
        cnp = cnp.Trim();
        int Cifre(int start, int lungime)
        {
            if (start >= cnp.Length)
            {
                return 0;
            }
            string bucata = cnp.Substring(start, Math.Min(lungime, cnp.Length - start));
            return int.TryParse(bucata, out int v) ? v : 0;
        }
        // Rezidenții străini (7, 8) și străinii (9) nu au secolul în cod: se ia cel care dă un an din trecut față de luna
        // calculului, ca în Salarii.Domeniu.Cnp (programul vechi îi socotea mereu din 1900; auditul, I11). Față de lună, nu
        // de azi, ca recalcularea unei luni vechi să dea același rezultat.
        int secol = Cifre(0, 1) switch
        {
            3 or 4 => 1800,
            5 or 6 => 2000,
            7 or 8 or 9 => 2000 + Cifre(1, 2) <= luna.Year ? 2000 : 1900,
            _ => 1900,
        };
        int an = secol + Cifre(1, 2);
        int lunaNasterii = Cifre(3, 2);
        int ani = Math.Max(luna.Year - an, 0);
        if (luna.Month <= lunaNasterii)
        {
            ani--;
        }
        return ani;
    }

    /// <summary>Mărimile calculului pe care le poate folosi formula cotizației de sindicat.</summary>
    public static readonly IReadOnlySet<string> CampuriFormulaSindicat =
        new HashSet<string>(["VENITBRUT1", "VENITBRUT", "PRIMA2", "SALBAZAZL", "SALBAZARLZ"]);

    /// <summary>
    /// Ce e greșit în formula cotizației de sindicat (gol = e bună): se verifică la salvarea sindicatului, nu abia la
    /// calculul lunii. Câmpurile fișei din programul vechi nu se acceptă în formule noi.
    /// </summary>
    public static string? VerificaFormulaSindicat(string formula)
    {
        try
        {
            FormulaSimpla.Evalueaza(formula, camp => CampuriFormulaSindicat.Contains(camp) ? 1
                : throw new NotSupportedException($"Formula folosește „{camp}”, pe care programul nu îl cunoaște. " +
                    "Se pot folosi: VenitBrut1 (venitul brut fără concediile medicale), SalBazaZl (salariul de bază al zilelor lucrate), " +
                    "numere și + − * / ( )."));
            return null;
        }
        catch (NotSupportedException e)
        {
            return e.Message;
        }
        catch (DivideByZeroException)
        {
            return "Formula împarte la zero.";
        }
        catch (OverflowException)
        {
            return "Formula dă un număr prea mare.";
        }
    }

    /// <summary>
    /// FoxPro ~9946: cotizația de sindicat, după formulă. În FoxPro numele din formulă sunt variabilele de memorie
    /// ale calculului (de ex. SalBazaZl = salariul de bază calculat acum, nu cel salvat pe fișă).
    /// CORECTAT față de FoxPro: când angajatul are concediu de odihnă, programul vechi citea istoricul pe ultimele
    /// 3 luni și variabila SalBazaZl rămânea, din greșeală, cu salariul de acum 3 luni.
    /// </summary>
    private static decimal CotizatieSindicat(Stare s, decimal venitBrut1)
    {
        var a = s.Intrare;
        string formula = a.Sindicat.Formula;
        if (s.Setari.SindicatFaraPrima2)
        {
            formula = formula.ToUpperInvariant().Replace("VENITBRUT1", "(VENITBRUT1-PRIMA2)", StringComparison.Ordinal);
        }
        decimal v = Rotunjire.LaLeu(FormulaSimpla.Evalueaza(formula, camp => camp switch
        {
            "VENITBRUT1" => venitBrut1,
            "VENITBRUT" => s.VenitBrut,
            "PRIMA2" => a.Prima2,
            "SALBAZAZL" or "SALBAZARLZ" => SalariuBazaZileLucratoare(s),
            _ when a.CampuriFisa.TryGetValue(camp, out var x) => x,
            _ => throw new NotSupportedException(
                $"Formula sindicatului „{a.Sindicat.Formula}” folosește câmpul „{camp}”, pe care noul program nu îl cunoaște."),
        }));
        // FoxPro mai are „dacă e între 0 și 1, devine 1”, dar după rotunjire nu se poate întâmpla.
        if (a.TipContract.Trim() == "GARZI" || s.VenitBrut1 == 0)
        {
            v = 0;
        }
        if (a.Sindicat.Plafon > 0)
        {
            v = Math.Min(v, a.Sindicat.Plafon);
        }
        return v;
    }

    /// <summary>FoxPro ~9890: valoarea lunară a fiecărei rețineri.</summary>
    private static List<RetinereCalculata> CalculeazaRetineri(Stare s)
    {
        var rezultat = new List<RetinereCalculata>();
        bool areBrut = s.VenitBrut > 0;
        decimal salBazaZl = SalariuBazaZileLucratoare(s);
        foreach (var ret in s.Intrare.Retineri)
        {
            string mod = ret.ModCalcul.Trim().ToUpperInvariant();
            decimal v;
            if (mod.StartsWith('P'))
            {
                // În FoxPro „=” compară doar începutul textului.
                v = mod.StartsWith("PROCENT VENIT BRUT 1", StringComparison.Ordinal) ? s.VenitBrut * ret.Procent
                    : mod.StartsWith("PROCENT SAL TARIFAR", StringComparison.Ordinal) ? (areBrut ? s.SalariuTarifar * ret.Procent : 0)
                    : mod.StartsWith("PROCENT BAZA+COND+MERIT", StringComparison.Ordinal) ? (areBrut ? salBazaZl * ret.Procent : 0)
                    : mod.StartsWith("PROCENT INCADRARE", StringComparison.Ordinal) ? (areBrut ? s.SalariuTarifar * ret.Procent : 0)
                    : s.SalariuTarifar * ret.Procent;
                v = Rotunjire.LaLeu(v);
            }
            else
            {
                v = Rotunjire.LaLeu(ret.Val1 + ret.Comision1 + ret.Comision2);
            }
            if (s.Neangajat && ret.Id != s.Setari.IdRetinereAvans)
            {
                v = 0;
            }
            rezultat.Add(new RetinereCalculata(ret.Id, v));
        }
        return rezultat;
    }
}
