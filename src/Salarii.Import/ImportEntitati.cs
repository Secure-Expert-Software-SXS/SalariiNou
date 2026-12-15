using System.Globalization;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using Salarii.Date;
using Salarii.Domeniu;
using Salarii.Import.Tabele;

namespace Salarii.Import;

/// <summary>Ce s-a importat și ce s-a lăsat deoparte (fără date personale).</summary>
public sealed class RaportImport
{
    public SortedDictionary<string, int> Importate { get; } = new(StringComparer.Ordinal);
    public List<string> Observatii { get; } = [];

    internal void Numara(string tabel, int n) => Importate[tabel] = Importate.GetValueOrDefault(tabel) + n;

    public override string ToString() =>
        string.Join(Environment.NewLine, Importate.Select(kv => $"{kv.Key}: {kv.Value}").Concat(Observatii));
}

/// <summary>
/// Transformă tabelele programului vechi în entitățile noului program (<see cref="DateSpital"/>). CNP-urile se
/// criptează. Regulile (ce se păstrează, ce se lasă deoparte) sunt în docs/08-model-date.md, „Migrarea”.
/// </summary>
public static partial class ImportEntitati
{
    private const string Lipsa = "(cod {0}, lipsă în programul vechi)";

    /// <summary>Parametrii deducerii personale și ai sumei neimpozabile (luați din șablonul național).</summary>
    public static bool EsteParametruDeducere(ParametruLegal p) =>
        p.Cod.StartsWith("Deducere", StringComparison.Ordinal) || p.Cod.StartsWith("SumaNeimpozabila", StringComparison.Ordinal);

    /// <summary>
    /// Parametrii pe care programul vechi nu-i avea în tabele (deducerea, suma neimpozabilă, CAS-ul angajatorului pentru
    /// condiții deosebite / speciale): importul îi ia din șablonul național, cu perioadele lor.
    /// </summary>
    public static bool EsteParametruDoarInSablon(ParametruLegal p) =>
        EsteParametruDeducere(p)
        || p.Cod is CoduriParametri.ProcentCasAngajatorDeosebite or CoduriParametri.ProcentCasAngajatorSpeciale
            // Programul vechi avea doar procentul (parlun.HANDSOC); pragul și suma erau scrise în cod.
            or CoduriParametri.FondHandicapProcentAngajati or CoduriParametri.FondHandicapPragAngajati
            or CoduriParametri.FondHandicapProcentSalariuMinim
            // Scrise în cod în programul vechi (auditul, I15).
            or CoduriParametri.OreSuplimentareProcent150 or CoduriParametri.OreSuplimentareProcent200
            or CoduriParametri.OreSuplimentareProcent300 or CoduriParametri.ConcediuMedicalPlafonSalariiMinime
        || p.Cod.StartsWith("Oug63", StringComparison.Ordinal);

    public static DateSpital Importa(DateLegacy d, ProtectieCnp protectie, out RaportImport raport)
    {
        var r = new RaportImport();
        raport = r;
        var luna = d.LunaCurenta;

        // ------------------------------------------------------------ nomenclatoare
        var covid = d.SporuriConfig
            .Where(c => c.UNIQUEID.Trim() == "SporAnulatBySporCovid" && c.NVALOARE == 1)
            .Select(c => (long)c.SPORID).ToHashSet();
        var sporuri = PrimulPeId(d.Sporuri, s => s.ID).Select(s => new Spor
        {
            Id = s.ID,
            Denumire = s.DENUMIRE.Trim(),
            Abreviere = s.ABREVIERE.Trim(),
            Tip = (int)s.TIP,
            ModCalcul = s.MODCALCUL.Trim(),
            Procent = s.PROCENT,
            Valoare = s.VALOARE,
            IntraInSalariulDeBaza = s.INTRASALBZ == 1,
            AnulatDeSporCovid = covid.Contains(s.ID),
        }).ToList();
        var idSporuri = sporuri.Select(s => s.Id).ToHashSet();

        var plafoane = d.Plafonari.GroupBy(p => p.IID).ToDictionary(g => g.Key, g => g.First());
        var plafonari = d.PlafonariCataloage
            .Where(c => plafoane.ContainsKey(c.PLAFONID) && idSporuri.Contains(c.CATALOGID))
            .Select(c => new PlafonareSpor
            {
                SporId = c.CATALOGID,
                ValabilDeLa = plafoane[c.PLAFONID].DATASTART,
                ValabilPanaLa = plafoane[c.PLAFONID].DATAEND,
                SumaBruta = plafoane[c.PLAFONID].SUMABRUTA,
            }).ToList();

        var functii = PrimulPeId(d.Functii, f => f.ID).Select(f => new Functie
        {
            Id = f.ID,
            Denumire = f.DENUMIRE.TrimEnd(),
            Conducere = f.CONDUCERE == 1,
            Umf = f.UMF == 1,
            NivelStudii = f.NIVSTID_M5,
            TipAngajatOug63 = f.TIPANG_O63.Trim(),
            // Programul vechi le rotunjea la leu când le folosea.
            SalariiPeGradatii = [.. new[] { f.SALGR0, f.SALGR1, f.SALGR2, f.SALGR3, f.SALGR4, f.SALGR5 }
                .Select(x => Math.Round(x, 0, MidpointRounding.AwayFromZero))],
        }).ToList();
        // Ca în programul vechi: prima funcție (în ordinea din tabel) cu exact aceeași denumire.
        var functiePeNume = new Dictionary<string, long>(StringComparer.Ordinal);
        foreach (var f in d.Functii)
        {
            functiePeNume.TryAdd(f.DENUMIRE.Trim(), f.ID);
        }

        var locuri = d.Fispers.GroupBy(f => f.IDLOCM).Select(g => new LocMunca
        {
            Id = g.Key,
            Denumire = g.First().DENLOCM.Trim(),
            Ordine = g.First().ORDLOCM.Trim(),
        }).OrderBy(l => l.Id).ToList();

        var regimuri = PrimulPeId(d.RegLuc, x => x.ID).Select(x => new RegimLucru
        {
            Id = x.ID,
            Descriere = x.DESCRIERE.Trim(),
            OrePeZi = x.ORE,
            Salariu8Ore = x.SAL_8_ORE,
            Norma = x.NORMA,
            SalariuIntregLaTimpPartial = x.SALINTDUBL,
        }).ToList();

        var categorii = d.ConcediiTip.GroupBy(t => t.IID).ToDictionary(g => g.Key, g => g.First().TIP.Trim().ToLowerInvariant() switch
        {
            "odihna" => CategorieConcediu.Odihna,
            "evenimente" => CategorieConcediu.Evenimente,
            "faraplata" => CategorieConcediu.FaraPlata,
            "zilibercopilsc" => CategorieConcediu.ZiLiberCopilScoala,
            _ => CategorieConcediu.Altul,
        });
        var tipuriConcediu = PrimulPeId(d.Concedii, c => c.ID).Select(c => new TipConcediu
        {
            Id = c.ID,
            Denumire = c.DENUMIRE.Trim(),
            Categorie = categorii.GetValueOrDefault(c.TIP, CategorieConcediu.Altul),
            Platit = c.PLATIT,
            IntraInVechime = c.SCADE_VECH,
        }).ToList();

        var scutitePrimaZi = ConversieCalcul.CoduriScutiteNeplataPrimaZi(d);
        var tipuriCm = PrimulPeId(d.ConcMed, c => c.ID).Select(c => new TipConcediuMedical
        {
            Id = c.ID,
            Denumire = c.NUME.Trim(),
            CodIndemnizatie = c.COD_INDEMN.Trim(),
            Bass = c.BASS,
            Faambp = c.FAAMBP,
            LuniBazaCalcul = c.LUNI_BC > 0 ? (int)c.LUNI_BC : 6,
            Categorie = c.UNIQUEID.Trim(),
            Activ = c.ACTIV != 0,
            ScutitNeplataPrimaZi = scutitePrimaZi.Contains(c.COD_INDEMN.Trim()),
        }).ToList();
        AdaugaLipsa(tipuriCm, d.Concmang.Select(c => c.ID),
            id => new TipConcediuMedical { Id = id, Denumire = string.Format(CultureInfo.InvariantCulture, Lipsa, id) }, "tipuri de concediu medical", r);
        var transeCm = d.ConfCM.Select(c => new TransaConcediuMedical
        {
            TipConcediuMedicalId = c.ID,
            ZiDeLa = (int)c.DE_LA,
            ZiPanaLa = (int)c.PANA_LA,
            TipZile = c.TIP_ZILE.Trim(),
            PlatitDe = c.PLATIT_DE.Trim(),
            Procent = c.PROCENT,
        }).Where(t => tipuriCm.Any(x => x.Id == t.TipConcediuMedicalId)).ToList();

        var tipuriGarda = PrimulPeId(d.Garzi, g => g.ID).Select(g => new TipGarda
        {
            Id = g.ID,
            Denumire = g.NUME.Trim(),
            Procent = g.PROCENT,
            FormulaBaza = g.FORMULA.Trim(),
            OreBaza = g.OREBAZAUID.Trim(),
        }).ToList();
        AdaugaLipsa(tipuriGarda, d.GarziAng.Select(g => g.ID_GARDA),
            id => new TipGarda { Id = id, Denumire = string.Format(CultureInfo.InvariantCulture, Lipsa, id) }, "tipuri de gardă", r);
        var oreGarda = PrimulPeId(d.GarziOre, o => o.ID).Select(o => new OreLunareGarda
        {
            Id = o.ID,
            OrePeZi = o.NR_ORE,
            OreLuna = o.VALOARE,
        }).ToList();

        var tipuriRetinere = PrimulPeId(d.Retineri, x => x.ID).Select(x => new TipRetinere
        {
            Id = x.ID,
            Denumire = x.DENUMIRE.Trim(),
            ModCalcul = x.MOD_CALCUL.Trim(),
            Procent = x.PROCENT,
            Avans = x.AVANS,
            AvansConcediu = x.AVANSCO,
            Tip = x.TIP.Trim(),
        }).ToList();
        AdaugaLipsa(tipuriRetinere, d.Retang.Select(x => x.ID),
            id => new TipRetinere { Id = id, Denumire = string.Format(CultureInfo.InvariantCulture, Lipsa, id) }, "tipuri de reținere", r);

        var sindicate = PrimulPeId(d.Sindicate, s => s.ID_SINDICA).Select(s => new Sindicat
        {
            Id = s.ID_SINDICA,
            Denumire = s.DENUMIRE.Trim(),
            Formula = s.FORMULA.Trim(),
            Plafon = s.SPLAFONARE,
        }).ToList();
        var grade = PrimulPeId(d.HandicapGrade, h => (long)h.IID).Select(h => new GradHandicap
        {
            Id = h.IID,
            Denumire = h.DENUMIRE.Trim(),
            InclusFondHandicap = h.INCLUS_FH,
            ScutitImpozit = h.SCUTIT_IMP,
            ScutitCas = h.SCUTITCAS,
            ScutitCass = h.SCUTITCASS,
        }).ToList();
        // Invaliditatea de gradul III se numără la cei 4% (Legea 448/2006, art. 77 alin. 2); programul vechi nu o avea.
        if (!grade.Any(g => g.Denumire.Contains("invalid", StringComparison.OrdinalIgnoreCase)))
        {
            var invalid = SablonNational.Incarca().GradeHandicap.Single(g => g.Denumire.StartsWith("Invaliditate", StringComparison.Ordinal));
            grade.Add(new GradHandicap
            {
                Id = grade.Select(g => g.Id).DefaultIfEmpty(0).Max() + 1,
                Denumire = invalid.Denumire,
                InclusFondHandicap = true,
            });
        }
        var burse = PrimulPeId(d.BurseTip, b => (long)b.IID).Select(b => new TipBursa
        {
            Id = b.IID,
            Denumire = b.DENUMIRE.Trim(),
            Cod = b.UNIQUEID.Trim(),
            ValoriPrestabilite = b.VALPRESTAB,
            Valoare = b.VALBURSA,
            Plafon = b.PLAFBURSA,
            SeAcorda = b.ACORDBURSA,
        }).ToList();
        var banci = PrimulPeId(d.Banci, b => (long)b.IID).Select(b => Banca(d, b)).ToList();
        var gradatii = PrimulPeId(d.Gradatii, g => (long)g.IID)
            .Select(g => new Gradatie { Id = g.IID, Denumire = g.DENUMIRE.Trim(), Tip = g.TIP, Numar = g.NGRADATIE }).ToList();
        var gradeConducere = PrimulPeId(d.Grade, g => (long)g.IID)
            .Select(g => new Grad { Id = g.IID, Denumire = g.DENUMIRE.Trim(), Tip = g.TIP, Numar = g.NGRAD }).ToList();
        var tipuriPrima = PrimulPeId(d.Prime, p => p.ID)
            .Select(p => new TipPrima { Id = p.ID, Denumire = p.DENUMIRE.Trim(), SumaBruta = p.SUMA_BRUTA }).ToList();
        AdaugaLipsa(tipuriPrima, d.PrimeAng.Select(p => p.ID),
            id => new TipPrima { Id = id, Denumire = string.Format(CultureInfo.InvariantCulture, Lipsa, id) }, "tipuri de primă", r);

        // ------------------------------------------------------------ parametri, grile, setări, calendar
        var parlun = d.Parlun.LastOrDefault()
            ?? throw new InvalidOperationException("parlun.dbf nu are niciun rând: lipsesc parametrii lunii.");
        var parametri = new List<ParametruLegal>();
        void Parametru(string cod, decimal valoare) =>
            parametri.Add(new ParametruLegal { Cod = cod, ValabilDeLa = luna, Valoare = valoare });
        // Deducerea personală, suma neimpozabilă și CAS-ul angajatorului pe condiții de muncă nu sunt în tabelele
        // programului vechi (erau scrise în cod): rândurile lor, cu perioadele legii, vin din șablonul național.
        parametri.AddRange(SablonNational.Incarca().ParametriLegali.Where(EsteParametruDoarInSablon));
        Parametru(CoduriParametri.SalariuMinim, parlun.SALMIN);
        Parametru(CoduriParametri.SalariuMediu, parlun.SALMED);
        Parametru(CoduriParametri.ProcentSomaj, parlun.SOMAJSAL);
        Parametru(CoduriParametri.ProcentCas, parlun.PENSSAL);
        Parametru(CoduriParametri.ProcentCass, parlun.CASSSAL);
        Parametru(CoduriParametri.ProcentImpozitTichete, parlun.IMP_BM);
        Parametru(CoduriParametri.ProcentSporNoapte, parlun.SPORNOAPTE);
        // CAM-ul unității (PR_CAMUNIT, ca în SumeUnitate); CAMMUNCA era „camera de muncă”, o contribuție desființată.
        Parametru(CoduriParametri.ProcentCam, parlun.PR_CAMUNIT);
        Parametru(CoduriParametri.OreNormaZi, parlun.ORELUCZI);
        if (d.ParametriLunari.FirstOrDefault(p => p.UNIQUEID.Trim() == "SalariuMinimEconomie_StudiiSup") is { } sm)
        {
            Parametru(CoduriParametri.SalariuMinimStudiiSuperioare, ConversieCalcul.Val(sm.VALOARE));
        }

        var grilaImpozit = d.Grilaimp.Select(g => new TransaImpozit
        {
            ValabilDeLa = luna,
            VenitDeLa = g.DE_LA,
            VenitPanaLa = g.PANA_LA,
            Procent = g.PROCENT,
        }).ToList();
        var grilaVechime = d.Sporvec.Select((v, i) => new TransaVechime
        {
            ValabilDeLa = luna,
            Ordine = i + 1,
            AniDeLa = (int)v.DE_LA,
            AniPanaLa = (int)v.PANA_LA,
            Procent = v.PROCENT,
            ProcentInclusInSalariu = v.PROC2009,
            GradatieId = v.GRADATIEID,
            GradId = v.GRADID,
        }).ToList();
        var setari = SetariDinProgramulVechi.Traduce(d, luna);
        var setariVechi = PrimulPeId(d.Setari, s => s.ID).Select(s => new SetareProgramVechi
        {
            Numar = (int)s.ID,
            Descriere = s.DESCRIERE.Trim(),
            ValoareNumerica = s.VAL_N,
            ValoareText = s.VAL_C.Trim(),
        }).ToList();

        // zile.dbf: un rând pe lună (primul câștigă); se păstrează fiecare zi a lunilor din tabel.
        var calendar = new List<ZiCalendar>();
        foreach (var z in d.Zile.GroupBy(z => ((int)z.ANUL, (int)z.LUNA)).Select(g => g.First()))
        {
            if (z.ANUL is < 1 or > 9999 || z.LUNA is < 1 or > 12)
            {
                continue;
            }
            int an = (int)z.ANUL, l = (int)z.LUNA;
            for (int zi = 1; zi <= DateTime.DaysInMonth(an, l); zi++)
            {
                calendar.Add(new ZiCalendar { Data = new DateOnly(an, l, zi), Lucratoare = z.EsteLucratoare(zi) });
            }
        }

        // Programul vechi nu folosește coloana INCHISA (e mereu falsă): luna curentă e ultima din Inchlun, iar toate cele
        // de dinaintea ei sunt închise (închiderea adaugă luna următoare). Fără asta luna de lucru ar ieși prima din istoric.
        var luni = d.Inchlun.Where(x => x.DATA is not null)
            .GroupBy(x => new DateOnly(x.DATA!.Value.Year, x.DATA.Value.Month, 1))
            .Select(g => new LunaCalcul { Luna = g.Key, Inchisa = g.Key < luna })
            .OrderBy(x => x.Luna).ToList();

        // ------------------------------------------------------------ persoane și contracte
        var fise = d.Fispers.OrderBy(f => f.MARCA).ToList();
        var marci = fise.Select(f => f.MARCA).ToHashSet();
        var contracte = new Dictionary<long, Contract>();
        var persoane = new List<Persoana>();
        foreach (var g in fise.GroupBy(f => f.CNP))
        {
            var f0 = g.First();
            var persoana = new Persoana
            {
                CnpCriptat = protectie.Cripteaza(TextCnp(f0.CNP)),
                CnpAmprenta = protectie.Amprenta(TextCnp(f0.CNP)),
                Nume = f0.NUME.Trim(),
                Prenume = f0.PRENUME.Trim(),
                NumeAnterior = f0.NUME_ANT.Trim(),
                Initiala = f0.INITIALA.Trim(),
                Sex = f0.SEX.Trim(),
                SerieActIdentitate = f0.SERIABI.Trim(),
                ActEliberatDe = f0.BIELIBERAT.Trim(),
                DataActIdentitate = f0.BIDATA,
                Strada = f0.STRADA.Trim(),
                Numar = f0.NR.Trim(),
                Bloc = f0.BLOC.Trim(),
                Scara = f0.SCARA.Trim(),
                Etaj = f0.ETAJ.Trim(),
                Apartament = f0.AP.Trim(),
                Localitate = f0.LOC.Trim(),
                Judet = f0.JUDET.Trim(),
                OficiuPostal = f0.OFPOSTAL.Trim(),
                Telefon = f0.TELEFON.Trim(),
                Pensionar = f0.PENSIONAR,
                // Programul vechi avea doar „Pensionar” și îl scutea de baza minimă pe oricare: „Da” = limită de vârstă.
                PensieLimitaVarsta = f0.PENSIONAR,
                GradHandicapId = grade.Any(x => x.Id == f0.HANDICAPID) ? f0.HANDICAPID : null,
            };
            if (g.Select(f => (f.PENSIONAR, f.HANDICAPID)).Distinct().Count() > 1)
            {
                r.Observatii.Add($"Mărcile {string.Join(", ", g.Select(f => f.MARCA))} au același CNP, dar pensionar/handicap diferit: s-a păstrat prima.");
            }
            foreach (var f in g)
            {
                var c = CreeazaContract(f, luna, functiePeNume, regimuri, banci, sindicate, burse, sporuri);
                c.CasaAsigurari = CasaSanatate(f, d, r);
                c.Incadrari[0].ConditiiMunca = ConditiiMunca(f, r);
                contracte[f.MARCA] = c;
                persoana.Contracte.Add(c);
            }
            persoane.Add(persoana);
        }
        r.Numara("persoane", persoane.Count);
        r.Numara("contracte", contracte.Count);

        // Persoanele în întreținere (dedang e pe marcă; se leagă de persoana mărcii).
        int orfane = 0;
        var persoanaMarcii = persoane.SelectMany(p => p.Contracte.Select(c => (c.Marca, p))).ToDictionary(x => x.Marca, x => x.p);
        foreach (var x in d.Dedang)
        {
            if (!persoanaMarcii.TryGetValue(x.MARCA, out var p))
            {
                orfane++;
                continue;
            }
            p.PersoaneIntretinere.Add(new PersoanaIntretinere
            {
                Nume = x.NUME.Trim(),
                Prenume = x.PRENUME.Trim(),
                CnpCriptat = protectie.Cripteaza(TextCnp(x.CNP)),
                Tip = x.TIP.Trim(),
                InIntretinere = x.PI,
                LaScoala = x.SCOALA == 1,
            });
            r.Numara("persoane_intretinere", 1);
        }

        // Valori de referință: câmpurile fișei folosite în formule și setări. Salariul din martie 2018 (SALT201803)
        // nu e aici: e o valoare a încadrării.
        var campuriFolosite = CampuriFolositeInFormule(d);
        campuriFolosite.Remove("SALT201803");
        foreach (var f in fise)
        {
            foreach (var p in CampuriNumerice.Where(p => campuriFolosite.Contains(p.Name)))
            {
                contracte[f.MARCA].ValoriReferinta.Add(new ValoareReferinta
                {
                    Cod = p.Name,
                    Valoare = Convert.ToDecimal(p.GetValue(f), CultureInfo.InvariantCulture),
                });
                r.Numara("valori_referinta", 1);
            }
        }

        // ------------------------------------------------------------ date pe contract
        Contract? Al(long marca)
        {
            if (contracte.TryGetValue(marca, out var c))
            {
                return c;
            }
            orfane++;
            return null;
        }

        int ordine = 0;
        foreach (var s in d.SalariiTarifare)
        {
            Al(s.MARCA)?.SalariiTarifare.Add(new SalariuTarifarContract
            {
                Ordine = ++ordine, ValabilDeLa = s.DE_LA, ValabilPanaLa = s.PANA_LA, Valoare = s.SALTARIFAR,
            });
        }
        ordine = 0;
        foreach (var s in d.Spang)
        {
            if (!idSporuri.Contains(s.ID))
            {
                continue; // fără rând în nomenclator: programul vechi nu îl folosește (nu există în copie)
            }
            Al(s.MARCA)?.Sporuri.Add(new SporAcordat
            {
                SporId = s.ID, Ordine = ++ordine, ValabilDeLa = s.DE_LA_DATA, ValabilPanaLa = s.PANA_LA_DA,
                Valoare = s.VALOARE, NrOre = s.NRORE,
            });
        }
        ordine = 0;
        foreach (var o in d.OreSpeciale)
        {
            Al(o.MARCA)?.OreSpeciale.Add(new OreSpecialeContract
            {
                Ordine = ++ordine, DeLa = o.DE_LA, PanaLa = o.PANA_LA, Ore150 = o.ORES150, Ore200 = o.ORES200,
                Ore300 = o.ORES300, OreNoapte = o.ORENOAPTE, ZileAbsente = o.OREABS, ZileAbsenteNemotivate = o.ZABSNEM,
                ZileNelucrate = o.Z_NELUCR, OrePenalizare = o.OREPEN, OreDuble = o.OREDUBLE, ZileRepaos = o.ZILEREPAOS,
            });
        }
        var idTipuriConcediu = tipuriConcediu.Select(t => t.Id).ToHashSet();
        foreach (var c in d.Concang)
        {
            if (!idTipuriConcediu.Contains(c.ID))
            {
                r.Observatii.Add($"Un concediu are tipul {c.ID}, inexistent în nomenclator: nu s-a importat.");
                continue;
            }
            Al(c.MARCA)?.Concedii.Add(new ConcediuContract
            {
                TipConcediuId = c.ID, DeLa = c.DE_LA, PanaLa = c.PANA_LA, NrZileLucratoare = (int)c.NRZILELUC,
                DinAnulTrecut = c.ANUL_TRECU, MarcaInlocuitor = c.MARCA_INL,
            });
        }
        foreach (var c in d.Concmang)
        {
            Al(c.MARCA)?.CertificateMedicale.Add(Certificat(c, protectie));
        }
        foreach (var g in d.GarziAng)
        {
            Al(g.MARCA)?.Garzi.Add(new GardaEfectuata
            {
                TipGardaId = g.ID_GARDA, Data = g.DATA, NrOre = g.NR_ORE, ValoareSuplimentara = g.VAL_SUPL,
                NrLiniiOug63 = g.NRLINIIO63, SpecialitateId = g.SPECID_M5, NrLinie = g.NRLINIE_M5, SpecialitateLinieId = g.SPECID_L3,
            });
        }
        foreach (var p in d.PrimeAng)
        {
            Al(p.MARCA)?.Prime.Add(new PrimaAcordata
            {
                TipPrimaId = p.ID == 0 ? null : p.ID, Data = p.DATA, Valoare = p.VALOARE, IdConcediu = p.ID_CO, LunaRetinere = p.LUNA_RET.Trim(),
            });
        }
        ordine = 0;
        foreach (var x in d.Retang)
        {
            Al(x.MARCA)?.Retineri.Add(new RetinereContract
            {
                TipRetinereId = x.ID == 0 ? null : x.ID, Ordine = ++ordine, DeLa = x.DE_LA, PanaLa = x.PANA_LA, Act = x.ACT.Trim(),
                Valoare = x.VAL1, Comision1 = x.COMISION1, Comision2 = x.COMISION2, Destinatie = x.DESTINATIE.Trim(),
                Destinatar = x.DESTINATAR.Trim(), IdConcediu = x.ID_CO, LunaRetinere = x.LUNA_RET.Trim(), MandatPostal = x.MAND_POSTA == 1,
            });
        }
        foreach (var a in d.AjDeces)
        {
            Al(a.MARCA)?.AjutoareDeces.Add(new AjutorDeces
            {
                Data = a.DATA, Valoare = a.VALOARE,
                CnpDecedatCriptat = a.CNP_D == 0 ? null : protectie.Cripteaza(TextCnp(a.CNP_D)),
                NumeDecedat = a.DEN_D.Trim(), NrAct = a.NR_ACT_D.Trim(), DataAct = a.DATA_D,
            });
        }
        var acum = DateTimeOffset.UtcNow;
        foreach (var f in fise)
        {
            contracte[f.MARCA].ValoriLuna.Add(ValoriLuna(f, luna));
            // Fișa păstrează rezultatele ultimului calcul al lunii curente: sunt sumele plătite cu programul vechi, cu care
            // se compară prima lună calculată în programul nou. Programul vechi calculează doar angajații activi; la
            // ceilalți fișa are valori vechi.
            if (f.ACTIV)
            {
                contracte[f.MARCA].SumeAnterioare.Add(new SumePlatiteAnterior
                {
                    Luna = luna, Sursa = SumePlatiteAnterior.SursaProgramVechi, DataIncarcarii = acum,
                    VenitBrut = f.VENITBRUT, Cas = f.SUMA5, Cass = f.SUMA7, Impozit = f.IMPOZIT, TotalRetineri = f.RETINERI,
                    DePlata = f.DEPLATA, Sindicat = f.R_SINDIC, DeducerePersonala = f.DEDPERS,
                });
            }
        }
        foreach (var i in d.Istoric)
        {
            Al(i.MARCA)?.Rezultate.Add(RezultatIstoric(i));
        }
        if (orfane > 0)
        {
            r.Observatii.Add($"{orfane} rânduri aparțin unor mărci care nu mai au fișă (nu s-au importat).");
        }
        foreach (var c in contracte.Values)
        {
            r.Numara("salarii_tarifare", c.SalariiTarifare.Count);
            r.Numara("sporuri_acordate", c.Sporuri.Count);
            r.Numara("ore_speciale", c.OreSpeciale.Count);
            r.Numara("concedii", c.Concedii.Count);
            r.Numara("certificate_medicale", c.CertificateMedicale.Count);
            r.Numara("garzi", c.Garzi.Count);
            r.Numara("prime", c.Prime.Count);
            r.Numara("retineri_contract", c.Retineri.Count);
            r.Numara("ajutoare_deces", c.AjutoareDeces.Count);
            r.Numara("valori_luna", c.ValoriLuna.Count);
            r.Numara("rezultate_luna (istoric)", c.Rezultate.Count);
            r.Numara("sume_platite_anterior", c.SumeAnterioare.Count);
        }

        return new DateSpital
        {
            Sporuri = sporuri,
            PlafonariSporuri = plafonari,
            Functii = functii,
            LocuriMunca = locuri,
            RegimuriLucru = regimuri,
            TipuriConcediu = tipuriConcediu,
            TipuriConcediuMedical = tipuriCm,
            TranseConcediuMedical = transeCm,
            // Programul vechi are grila 55% / 65% / 75% scrisă în cod (fp_cm.getprocentcm): se ia din șablonul național.
            ProcenteConcediuMedical = SablonNational.Incarca().ProcenteConcediuMedical,
            TipuriGarda = tipuriGarda,
            OreLunareGarda = oreGarda,
            TipuriRetinere = tipuriRetinere,
            Sindicate = sindicate,
            GradeHandicap = grade,
            TipuriBursa = burse,
            Banci = banci,
            Gradatii = gradatii,
            Grade = gradeConducere,
            TipuriPrima = tipuriPrima,
            ParametriLegali = parametri,
            GrilaImpozit = grilaImpozit,
            GrilaVechime = grilaVechime,
            Setari = setari,
            SetariProgramVechi = setariVechi,
            Calendar = calendar,
            Luni = luni,
            Persoane = persoane,
            RanduriNotaContabila = NotaContabila(d, sporuri, tipuriRetinere, r),
        };
    }

    private static Contract CreeazaContract(Fispers f, DateOnly luna, Dictionary<string, long> functiePeNume,
        List<RegimLucru> regimuri, List<Banca> banci, List<Sindicat> sindicate, List<TipBursa> burse, List<Spor> sporuri)
    {
        string banca = f.BANCA.Trim();
        return new Contract
        {
            Marca = f.MARCA,
            NrContract = (long)f.NRCONTRACT,
            TipContract = f.TIPCONTRAC.Trim(),
            TipLocMunca = f.TIPLOCM.Trim(),
            DataAngajare = f.DATACONTRA,
            DataIncetare = f.DATAINCETA,
            Temporar = f.TEMPORAR,
            SursaFinantare = f.SURSA_FIN.Trim(),
            CasaAsigurari = f.CASAASIGUR.Trim(),
            VechimeLaData = luna,
            VechimeAni = (int)f.VECH_ANI,
            VechimeLuni = (int)f.VECH_LUNI,
            VechimeZile = (int)f.VECH_ZILE,
            VechimeOre = f.VECH_ORE,
            BancaId = banci.FirstOrDefault(b => b.Nume == banca && banca != "")?.Id,
            DenumireBanca = banca,
            Sucursala = f.SUC.Trim(),
            NrCard = f.NRCARD.Trim(),
            MembruSindicat = f.MSINDICAT,
            SindicatId = sindicate.Any(s => s.Id == f.ID_SINDICA) ? f.ID_SINDICA : null,
            FaraImpozit = f.NCALCIMP == 1,
            VenitBrutDepasesteMinim = f.VBR_DEPMIN == 1,
            FaraBonuri = f.FARA_BONUR,
            TipBursaId = burse.Any(b => b.Id == f.TIPBURSAID) ? f.TIPBURSAID : null,
            CodRezident = f.CODREZ.Trim(),
            AnStudiu = f.ANSTUDIU.Trim(),
            Incadrari =
            [
                new IncadrareContract
                {
                    // Programul vechi nu păstrează istoricul încadrării: perioada începe „de oricând”.
                    ValabilDeLa = DateOnly.MinValue,
                    FunctieId = functiePeNume.TryGetValue(f.FUNCANG.Trim(), out var idFunctie) ? idFunctie : null,
                    DenumireFunctie = f.FUNCANG.Trim(),
                    LocMuncaId = f.IDLOCM,
                    RegimLucruId = regimuri.Any(x => x.Id == f.IDREGLUC) ? f.IDREGLUC : null,
                    OreRegimLucru = f.OREREGLUC,
                    Salariu8Ore = f.SAL_8_ORE,
                    GradId = f.GRADID,
                    GradatieId = f.GRADATIEID,
                    TipAngajatOug63 = f.TIPANG_O63.Trim(),
                    Specialitate = f.SPECIALIT.Trim(),
                    Grad = f.GRAD.Trim(),
                    Functionar = f.FUNCTIONAR,
                    SalariuMartie2018 = f.SALT201803,
                },
            ],
        };
    }

    /// <summary>
    /// Codul D112 al casei de sănătate: din case_asig.dbf (denumirea din fișă → COD_FNUASS), ca exportul D112 vechi;
    /// fără casă în fișă, casa unității.
    /// </summary>
    private static string CasaSanatate(Fispers f, DateLegacy d, RaportImport r)
    {
        string nume = f.CASAASIGUR.Trim();
        string cod = d.CaseAsig.FirstOrDefault(c => c.DESCRIERE.Trim().Equals(nume, StringComparison.OrdinalIgnoreCase))?.COD_FNUASS.Trim()
            ?? (nume.Length == 0 ? d.DateSoc.FirstOrDefault()?.CASAASIG.Trim() ?? "" : "");
        cod = cod.ToUpperInvariant();
        if (!NomenclatoareAnaf.EsteCasaSanatate(cod))
        {
            r.Observatii.Add($"Marca {f.MARCA}: casa de sănătate „{nume}” nu are cod D112; de ales în fișă.");
            return "";
        }
        return cod;
    }

    /// <summary>
    /// CAS_SOC din fișa veche: 3 = normale, 2 = deosebite, 1 = speciale (exportul D112 vechi trata orice altă valoare
    /// ca normale). Deosebitele devin indicativul general 19; la speciale indicativul nu se poate ști.
    /// </summary>
    private static int ConditiiMunca(Fispers f, RaportImport r)
    {
        if (f.CAS_SOC == 2)
        {
            return 19;
        }
        if (f.CAS_SOC == 1)
        {
            r.Observatii.Add($"Marca {f.MARCA}: lucrează în condiții speciale; alegeți indicativul condițiilor de muncă în fișă.");
        }
        return 0;
    }

    private static ValoriLunaContract ValoriLuna(Fispers f, DateOnly luna) => new()
    {
        Luna = luna,
        Activ = f.ACTIV,
        VechimeAni = (int)f.VECH_ANI,
        VechimeLuni = (int)f.VECH_LUNI,
        SporVechimeRecalculat = f.CALCSPVECH,
        SalariuIncadrare = f.SALINCADRA,
        Prima2 = f.PRIMA2,
        Premii = f.PREMII,
        Diferente = f.DIFERENTE,
        DiferenteNet = f.SPOR21,
        DiferentaCMUnitate = f.DIFCMSOC,
        DiferentaCMAsigurari = f.DIFCMASIG,
        SumCmp1802 = f.SUMCMP1802,
        CoPlatit = f.CO_PLATIT,
        ProcentSporSuplimentar = f.SP_15_PROC,
        SporSuplimentarFix = f.SP_15_VAL1,
        NormaHranaManuala = f.LNORMAHRAN,
        NormaHrana = f.NORMAHRANA,
        BonuriManual = f.BM_MANUAL,
        NrBonuriManual = f.NRBONURI,
        DreptBonuri = f.DREPT_BONU,
        ImpozitDiferenta = f.IMPOZITDIF,
        ImpozitNormaHranaSuplimentar = f.IMPNHSUPL,
        ImpozitBonuriSuplimentar = f.IMPBMSUPL,
        SumaCard = f.SUMACARD,
        DiferenteBursa = f.VALBURSA_D,
    };

    private static CertificatMedical Certificat(Concmang c, ProtectieCnp protectie) => new()
    {
        IdVechi = c.ID_CMA,
        TipConcediuMedicalId = c.ID == 0 ? null : c.ID,
        LunaPlata = DateOnly.TryParseExact(c.LUNA.Trim(), "yyyyMM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var l) ? l : null,
        DeLa = c.DE_LA,
        PanaLa = c.PANA_LA,
        PlataDeLa = c.XDE_LA,
        PlataPanaLa = c.XPANA_LA,
        Seria = c.SERIA.Trim(),
        Numar = c.NUMAR.Trim(),
        NrCertificat = (long)c.NRCERTIF,
        DataCertificat = c.DATACERTIF,
        Initial = c.INITIAL,
        SerieInitial = c.SERIE_INI.Trim(),
        NumarInitial = c.NUMAR_INI.Trim(),
        CodIndemnizatie = c.COD_INDEMN.Trim(),
        CodDiagnostic = c.COD_DIAG.Trim(),
        CodUrgenta = c.COD_URG.Trim(),
        CodBoalaContagioasa = c.COD_CONTAG.Trim(),
        Urgenta = c.URGENTA,
        ItmDsp = c.ITM_DSP,
        CnpCopilCriptat = string.IsNullOrWhiteSpace(c.CNP_COPIL) ? null : protectie.Cripteaza(c.CNP_COPIL),
        LocPrescriere = (int)c.LOC_PRES,
        NrAvizMedicExpert = c.ME_NR.Trim(),
        NumeMedic = c.NUME_CM.Trim(),
        PrescrisInSpital = c.CMSPITAL == 1,
        PrescrisInAmbulatoriu = c.CMAMB == 1,
        PrescrisPns = c.CMPNS == 1,
        SectieSpital = c.SECSPITAL.Trim(),
        NrZile = c.INRZILE,
        NrTotalZile = c.INRTOTALZI,
        ZileInitiale = c.ZILE_INI,
        ZileLucratoare = (int)c.ZI_LUCRAT,
        TotalZileLucratoare = (int)c.TOT_ZI_LUC,
        ProcentIndemnizatie = c.PROCINDEMN,
        MediaBrut = c.MEDIABRUT,
        BazaCalcul = c.BAZA_CALCU,
        ZileBazaCalcul = (int)c.ZILE_BAZA_,
        MedieZilnicaBaza = c.MED_ZI_BC,
        IndemnizatieZilnica = c.CUANT_INDE,
        RetinerePrimaZi = c.ACTRETZI1,
        MotivNeretinereZi1 = c.MOTNURTZI1.Trim(),
        DataStartSume = c.DATAS_SUME,
        DataSfarsitSume = c.DATAE_SUME,
        ZileAngajator = (int)c.ZILE_IND_A,
        SumaAngajator = c.SUMA_IND_A,
        ZileBuget = (int)c.ZILE_IND_B,
        SumaBuget = c.SUMA_IND_B,
        ZileFaambp = (int)c.ZILE_IND_F,
        SumaFaambp = c.SUMA_IND_F,
        ZileAngajatorLunaAnterioara = c.ZILEANGCM,
        SumaAngajatorLunaAnterioara = c.SUMAANGLA,
        ZileBugetLunaAnterioara = c.ZILEBUGCM,
        SumaBugetLunaAnterioara = c.SUMABUGLA,
        ZileLunaCurenta = c.ZILE_LC,
        ValoareLunaCurenta = c.VAL_LC,
    };

    /// <summary>
    /// O lună din istoric.dbf devine rezultatul unei luni închise. Se păstrează sumele (câmpurile numerice nenule),
    /// nu și datele personale din istoric (nume, CNP, adresă), care sunt deja pe persoană.
    /// </summary>
    private static RezultatLunaContract RezultatIstoric(Istoric i)
    {
        var sume = new SortedDictionary<string, decimal>(StringComparer.Ordinal);
        foreach (var p in CampuriNumericeIstoric)
        {
            if (p.Name is "MARCA" or "CNP")
            {
                continue;
            }
            decimal v = Convert.ToDecimal(p.GetValue(i), CultureInfo.InvariantCulture);
            if (v != 0)
            {
                sume[p.Name] = v;
            }
        }
        return new RezultatLunaContract
        {
            Luna = DateOnly.ParseExact(i.LUNA.Trim(), "yyyyMM", CultureInfo.InvariantCulture),
            SalariuBaza = i.SALBAZA,
            ZileLucrate = i.ORELUCRATE,
            ZileLucratoareLuna = i.ORELUCRATO,
            ZileConcediuOdihna = i.ORECO,
            ZileConcediuMedical = i.ORECM,
            VenitBrut = i.VENITBRUT,
            Cas = i.SUMA5,
            Cass = i.SUMA7,
            Somaj = i.SUMA1,
            VenitNet = i.VENITNET,
            DeducerePersonala = i.DEDPERS,
            BazaImpozit = i.BAZAIMP,
            Impozit = i.IMPOZIT,
            TotalRetineri = i.RETINERI,
            // Istoricul nu are totalul de plată: e cardul plus restul de plată (vezi RezultatPastrat.DePlata).
            DePlata = i.SUMACARD + i.RESTPLATA,
            SumaCard = i.SUMACARD,
            RestPlata = i.RESTPLATA,
            RezultatComplet = JsonSerializer.Serialize(new { Sursa = "istoric.dbf", Sume = sume }),
            VersiuneMotor = "program vechi (FoxPro)",
        };
    }

    private static readonly PropertyInfo[] CampuriNumerice = typeof(Fispers).GetProperties()
        .Where(p => p.PropertyType == typeof(decimal) || p.PropertyType == typeof(int) || p.PropertyType == typeof(long))
        .ToArray();

    private static readonly PropertyInfo[] CampuriNumericeIstoric = typeof(Istoric).GetProperties()
        .Where(p => p.PropertyType == typeof(decimal) || p.PropertyType == typeof(int) || p.PropertyType == typeof(long))
        .ToArray();

    /// <summary>
    /// Banca din programul vechi: codul din IBAN după nume, coloanele listei Excel din banci_cfg (expresiile FoxPro
    /// cunoscute; constantele vechiului fișier DBF al BCR nu se mai folosesc). BCR primește fișierul ei de salarii, cu
    /// contul spitalului din setarea 106 (sau 98) și convenția „OPM” din instrucțiunile BCR.
    /// </summary>
    private static Banca Banca(DateLegacy d, Tabele.Banci b)
    {
        var coloane = d.BanciCfg.Where(c => c.IID_BANCA == b.IID).OrderBy(c => c.ORDINE)
            .Select(c => CampDinExpresie(c.VALOARE) is { } camp ? new ColoanaListaBanca(c.NUME.Trim(), camp) : null)
            .OfType<ColoanaListaBanca>().ToList();
        string cod = CoduriBanci.DupaNume(b.NUME);
        bool bcr = cod == "RNCB";
        string cont = bcr ? new[] { 106, 98 }.Select(id => ContBancarVechi(d.Setare(id)?.VAL_C)).FirstOrDefault(x => x != "") ?? "" : "";
        return new Banca
        {
            Id = b.IID,
            Nume = b.NUME.Trim(),
            Card = b.CARD,
            CodIban = cod,
            FormatFisier = bcr ? FormatFisierBanca.Bcr : FormatFisierBanca.ListaExcel,
            ContPlatitor = cont,
            Conventie = bcr ? "OPM" : "",
            ColoaneLista = bcr || coloane.Count == 0 ? ColoanaListaBanca.Implicite() : coloane,
        };
    }

    private static string ContBancarVechi(string? text) =>
        new((text ?? "").Where(c => !char.IsWhiteSpace(c) && c != '-').Select(char.ToUpperInvariant).ToArray());

    /// <summary>Coloana listei din expresia FoxPro a programului vechi (ex. „alltrim(str(cnp,13,0))” → CNP).</summary>
    public static CampListaBanca? CampDinExpresie(string expresie)
    {
        string e = new(expresie.Where(c => !char.IsWhiteSpace(c)).Select(char.ToUpperInvariant).ToArray());
        return e switch
        {
            _ when e.Contains("NRCARD", StringComparison.Ordinal) => CampListaBanca.Iban,
            _ when e.Contains("CNP", StringComparison.Ordinal) => CampListaBanca.Cnp,
            _ when e.Contains("RECNO()", StringComparison.Ordinal) => CampListaBanca.NrCrt,
            "SUMA" => CampListaBanca.Suma,
            "MARCA" => CampListaBanca.Marca,
            "NUME" => CampListaBanca.Nume,
            "PRENUME" => CampListaBanca.Prenume,
            _ when e.Contains("PRENUME", StringComparison.Ordinal) && e.Replace("PRENUME", "", StringComparison.Ordinal).Contains("NUME", StringComparison.Ordinal)
                => CampListaBanca.NumeComplet,
            _ => null,
        };
    }

    /// <summary>
    /// Numele câmpurilor fișei care apar în formulele programului vechi: setările 51, 52, 78, 79, 80, formulele
    /// gărzilor și ale sindicatelor. Doar acestea se păstrează ca valori de referință ale contractului.
    /// </summary>
    private static HashSet<string> CampuriFolositeInFormule(DateLegacy d)
    {
        var texte = new List<string>();
        foreach (int id in new[] { 51, 52, 78, 79, 80 })
        {
            if (d.Setare(id) is { } s)
            {
                texte.Add(s.VAL_C);
            }
        }
        texte.AddRange(d.Garzi.Select(g => g.FORMULA));
        texte.AddRange(d.Sindicate.Select(s => s.FORMULA));
        var nume = CampuriNumerice.Select(p => p.Name).ToHashSet(StringComparer.Ordinal);
        return texte.SelectMany(t => Identificator().Matches(t.ToUpperInvariant()).Select(m => m.Value))
            .Where(nume.Contains)
            .ToHashSet(StringComparer.Ordinal);
    }

    [GeneratedRegex("[A-Z_][A-Z0-9_]*")]
    private static partial Regex Identificator();

    private static string TextCnp(decimal cnp) => cnp.ToString("0", CultureInfo.InvariantCulture);

    /// <summary>Ca TryAdd: la coduri repetate rămâne primul rând din tabel.</summary>
    private static IEnumerable<T> PrimulPeId<T>(IEnumerable<T> randuri, Func<T, long> id) =>
        randuri.GroupBy(id).Select(g => g.First());

    /// <summary>Codurile folosite în date dar absente din nomenclator primesc un rând „lipsă”, ca nimic să nu se piardă.</summary>
    private static void AdaugaLipsa<T>(List<T> nomenclator, IEnumerable<long> folosite, Func<long, T> creeaza, string ce, RaportImport r)
        where T : class
    {
        var existente = nomenclator.Select(x => (long)typeof(T).GetProperty("Id")!.GetValue(x)!).ToHashSet();
        var lipsa = folosite.Where(id => id != 0 && !existente.Contains(id)).Distinct().OrderBy(x => x).ToList();
        foreach (var id in lipsa)
        {
            nomenclator.Add(creeaza(id));
        }
        if (lipsa.Count > 0)
        {
            r.Observatii.Add($"{lipsa.Count} {ce} folosite în date nu existau în nomenclator: s-au adăugat ca „lipsă” ({string.Join(", ", lipsa)}).");
        }
    }
}
