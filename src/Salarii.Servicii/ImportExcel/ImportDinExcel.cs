using System.Text.Json;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using Salarii.Date;
using Salarii.Domeniu;
using A = Salarii.Servicii.ImportExcel.ModelExcel.Angajati;

namespace Salarii.Servicii.ImportExcel;

/// <param name="Ce">Ce s-a găsit (ex. „functii”, „contracte”), ca la importul din programul vechi.</param>
public sealed record CateImportate(string Ce, int Cate);

/// <summary>Ce a găsit importul în fișier și ce trebuie corectat; dacă nu e nimic de corectat, datele se pot scrie.</summary>
/// <param name="Luna">Prima lună de lucru în program (cea aleasă sau cea deja pornită).</param>
/// <param name="Angajati">Persoanele din foaia Angajați (un CNP o dată).</param>
public sealed record RezultatImportDinExcel(DateOnly Luna, int Angajati, List<CateImportate> Gasite, List<ProblemaImportExcel> Probleme,
    List<string> Observatii, bool Scris);

/// <summary>
/// Importul angajaților dintr-un fișier Excel completat după <see cref="ModelExcel"/>, într-un spital configurat din
/// șablon și fără angajați. Fișierul se citește întâi (fiecare celulă, cu greșelile pe foaie, rând și coloană); apoi,
/// într-o singură tranzacție, se pornește prima lună, se scriu funcțiile și locurile de muncă și se angajează fiecare
/// contract prin <see cref="ServiciuPersonal.Angajeaza"/>, cu exact verificările de la angajarea din ecran. La verificare
/// tranzacția se anulează mereu, deci ce arată verificarea e ce face importul; la import se păstrează doar dacă nu
/// există nicio problemă.
/// </summary>
public sealed partial class ImportDinExcel(SalariiDbContext db, ProtectieCnp protectie)
{
    public const string TipContinut = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    public static byte[] Model(SalariiDbContext db) => ModelExcel.Genereaza(db);

    public RezultatImportDinExcel Ruleaza(Stream fisier, DateOnly lunaCeruta, bool scrie, string utilizator)
    {
        XLWorkbook wb;
        try
        {
            wb = new XLWorkbook(fisier);
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            throw new FisierExcelInvalidException("Fișierul nu se poate citi ca fișier Excel (.xlsx). Folosiți modelul descărcat din " +
                "program și salvați-l din Excel ca „Registru de lucru Excel (*.xlsx)”.");
        }
        using (wb)
        {
            var probleme = new List<ProblemaImportExcel>();
            var observatii = new List<string>();
            var luni = new LuniSpital(db);
            bool pornita = db.Luni.Any();
            var luna = pornita ? luni.LunaDeLucru() : LuniSpital.PrimaZiDinLuna(lunaCeruta);
            if (pornita)
            {
                observatii.Add($"Spitalul are deja luna de lucru pornită ({luna:MM.yyyy}); importul o folosește pe aceea.");
            }
            var date = Citeste(wb, luna, probleme);
            var gasite = new List<CateImportate>
            {
                new("functii", date.Functii.Count),
                new("locuri_munca", date.Locuri.Count),
                new("persoane", date.Angajati.Select(x => x.Cnp).Distinct().Count()),
                new("contracte", date.Angajati.Count),
                new("sporuri_acordate", date.Sporuri.Count),
                new("persoane_intretinere", date.Intretinere.Count),
                new("venituri_anterioare", date.Venituri.Count),
            };
            int angajati = gasite[2].Cate;
            // Doar dacă foaia e chiar goală (rândurile cu greșeli nu intră în listă, dar au deja mesajul lor).
            if (date.Angajati.Count == 0 && probleme.Count == 0)
            {
                probleme.Add(new ProblemaImportExcel(ModelExcel.FoaieAngajati.Nume, null, null, "Foaia Angajați nu are niciun angajat completat."));
            }
            bool scris = false;
            if (probleme.Count == 0)
            {
                scris = Scrie(date, luna, pornita, scrie, utilizator, probleme);
            }
            var ordine = ModelExcel.Foi.Select((f, i) => (f.Nume, i)).ToDictionary(x => x.Nume, x => x.i);
            probleme = probleme.OrderBy(p => ordine.GetValueOrDefault(p.Foaie, -1)).ThenBy(p => p.Rand ?? 0).ToList();
            return new RezultatImportDinExcel(luna, angajati, gasite, probleme, observatii, scris);
        }
    }

    // ------------------------------------------------------------------ citirea fișierului

    private sealed record FunctieExcel(int Rand, string Denumire, bool Conducere, bool Studii, CategorieOug63 Categorie);
    private sealed record LocExcel(int Rand, string Denumire, string Ordine);
    private sealed record AngajatExcel(int Rand, long Marca, string Cnp, string Nume, string Prenume, DateOnly DataAngajare, string Functie,
        string Loc, long RegimId, decimal Salariu, decimal SalariuMartie2018, FelContract Fel, bool FunctiaDeBaza, bool Determinata, long? NrContract, string Specialitate,
        string Grad, int Conditii, int Ani, int Luni, int Zile, long? BancaId, string Cont, long? SindicatId, string? Casa, bool Pensionar,
        long? HandicapId, bool ScutitImpozit, string Sursa, bool PensieLimitaVarsta = false, bool ElevStudent = false);
    private sealed record SporExcel(int Rand, long Marca, long SporId, decimal Suma, DateOnly? DeLa, DateOnly? PanaLa);
    private sealed record IntretinereExcel(int Rand, long Marca, string Nume, string Prenume, string Cnp, RudaIntretinere Ruda, bool LaScoala);
    private sealed record VenitExcel(int Rand, long Marca, DateOnly Luna, decimal SalariuBaza, decimal Brut, decimal ZileLucratoare,
        decimal ZileLucrate, decimal Co, decimal Cm);

    private sealed record DateExcel(List<FunctieExcel> Functii, List<LocExcel> Locuri, List<AngajatExcel> Angajati, List<SporExcel> Sporuri,
        List<IntretinereExcel> Intretinere, List<VenitExcel> Venituri);

    private static Dictionary<string, T> Lista<T>(IEnumerable<(string Nume, T Valoare)> valori)
    {
        var d = new Dictionary<string, T>();
        foreach (var (nume, valoare) in valori)
        {
            d.TryAdd(ModelExcel.Cheie(nume), valoare);
        }
        return d;
    }

    private DateExcel Citeste(XLWorkbook wb, DateOnly luna, List<ProblemaImportExcel> probleme)
    {
        var liste = ListeSpital.Citeste(db);

        // Funcțiile: cele din foaie plus cele care există deja în program.
        var functii = new List<FunctieExcel>();
        var oug = Lista(ModelExcel.NumeOug63.Select(kv => (kv.Value, kv.Key)));
        var vazute = new Dictionary<string, int>();
        foreach (var r in FoaieCitita.Deschide(wb, ModelExcel.FoaieFunctii, probleme, obligatorie: false).Randuri())
        {
            var den = r.Obligatoriu(ModelExcel.Functii.Denumirea, "Scrieți denumirea funcției.");
            bool cond = r.DaNu(ModelExcel.Functii.Conducere, false), studii = r.DaNu(ModelExcel.Functii.Studii, false);
            var cat = r.DinLista(ModelExcel.Functii.Oug63, oug, ModelExcel.ListaOug63, false);
            if (den is null)
            {
                continue;
            }
            if (vazute.TryGetValue(ModelExcel.Cheie(den), out int primul))
            {
                r.Problema(ModelExcel.Functii.Denumirea, $"Funcția „{den}” e scrisă de două ori (și pe rândul {primul}).");
                continue;
            }
            vazute[ModelExcel.Cheie(den)] = r.Numar;
            functii.Add(new FunctieExcel(r.Numar, den, cond, studii, cat));
        }
        var numeFunctii = db.Functii.AsNoTracking().Select(f => f.Denumire).AsEnumerable().Select(ModelExcel.Cheie)
            .Concat(functii.Select(f => ModelExcel.Cheie(f.Denumire))).ToHashSet();

        var locuri = new List<LocExcel>();
        vazute.Clear();
        foreach (var r in FoaieCitita.Deschide(wb, ModelExcel.FoaieLocuri, probleme, obligatorie: false).Randuri())
        {
            var den = r.Obligatoriu(ModelExcel.Locuri.Denumirea, "Scrieți denumirea locului de muncă.");
            string ordine = r.Text(ModelExcel.Locuri.Ordinea);
            if (den is null)
            {
                continue;
            }
            if (vazute.TryGetValue(ModelExcel.Cheie(den), out int primul))
            {
                r.Problema(ModelExcel.Locuri.Denumirea, $"Locul de muncă „{den}” e scris de două ori (și pe rândul {primul}).");
                continue;
            }
            vazute[ModelExcel.Cheie(den)] = r.Numar;
            locuri.Add(new LocExcel(r.Numar, den, ordine));
        }
        var numeLocuri = db.LocuriMunca.AsNoTracking().Select(l => l.Denumire).AsEnumerable().Select(ModelExcel.Cheie)
            .Concat(locuri.Select(l => ModelExcel.Cheie(l.Denumire))).ToHashSet();

        // Angajații: un rând pe contract.
        var regimuri = Lista(liste.Regimuri);
        var banci = Lista(liste.Banci);
        var sindicate = Lista(liste.Sindicate);
        var handicap = Lista(liste.Handicap);
        var feluri = Lista(ModelExcel.NumeFelContract.Select(kv => (kv.Value, kv.Key)));
        var conditii = Lista(NomenclatoareAnaf.ConditiiMunca.Select(c => (c.Denumire, c.Cod)));
        var case_ = Lista(NomenclatoareAnaf.CaseSanatate.Select(c => (c.Denumire, c.Cod)).Concat(NomenclatoareAnaf.CaseSanatate.Select(c => (c.Cod, c.Cod))));
        var angajati = new List<AngajatExcel>();
        var marci = new Dictionary<long, int>();
        var persoane = new Dictionary<string, (int Rand, string Nume, string Prenume)>();
        foreach (var r in FoaieCitita.Deschide(wb, ModelExcel.FoaieAngajati, probleme, obligatorie: true).Randuri())
        {
            int inainte = probleme.Count;
            var marca = r.Intreg(A.Marca, true, "Scrieți marca angajatului.");
            var cnp = r.Obligatoriu(A.Cnp, "Scrieți CNP-ul.");
            var nume = r.Obligatoriu(A.Nume, "Scrieți numele.");
            var prenume = r.Obligatoriu(A.Prenume, "Scrieți prenumele.");
            var data = r.Data(A.DataAngajarii, true, "Scrieți data angajării.");
            var functie = r.Obligatoriu(A.Functia, "Alegeți funcția.");
            var loc = r.Obligatoriu(A.Locul, "Alegeți locul de muncă.");
            long regim = r.DinLista(A.Regimul, regimuri, ModelExcel.ListaRegimuri, true, "Alegeți regimul de lucru.");
            var salariu = r.Suma(A.Salariul, true, "Scrieți salariul tarifar.");
            var salariu2018 = r.Suma(A.SalariulMartie2018, false) ?? 0;
            var fel = r.DinLista(A.Felul, feluri, ModelExcel.ListaFelContract, false);
            bool deBaza = r.DaNu(A.FunctiaDeBaza, true), determinata = r.DaNu(A.Determinata, false);
            var nrContract = r.Intreg(A.NrContract, false);
            int cond = r.DinLista(A.Conditiile, conditii, ModelExcel.ListaConditii, false);
            var ani = r.Intreg(A.VechimeAni, true, "Scrieți vechimea în muncă (anii; 0 dacă nu are).");
            var luniV = r.Intreg(A.VechimeLuni, false) ?? 0;
            var zileV = r.Intreg(A.VechimeZile, false) ?? 0;
            long banca = r.DinLista(A.Banca, banci, ModelExcel.ListaBanci, false);
            string cont = r.Text(A.Contul);
            long sindicat = r.DinLista(A.Sindicatul, sindicate, ModelExcel.ListaSindicate, false);
            string? casa = r.DinLista(A.Casa, case_, ModelExcel.ListaCase, false);
            bool limita = r.DaNu(A.PensieLimitaVarsta, false), elev = r.DaNu(A.ElevStudent, false);
            bool pensionar = r.DaNu(A.Pensionar, false) || limita, scutit = r.DaNu(A.ScutitImpozit, false);
            long grad = r.DinLista(A.Handicap, handicap, ModelExcel.ListaHandicap, false);

            if (functie is not null && !numeFunctii.Contains(ModelExcel.Cheie(functie)))
            {
                r.Problema(A.Functia, $"Funcția „{functie}” nu e în foaia Funcții; adăugați-o acolo.");
            }
            if (loc is not null && !numeLocuri.Contains(ModelExcel.Cheie(loc)))
            {
                r.Problema(A.Locul, $"Locul de muncă „{loc}” nu e în foaia Locuri de muncă; adăugați-l acolo.");
            }
            if (marca is { } m)
            {
                if (m <= 0)
                {
                    r.Problema(A.Marca, "Marca trebuie să fie un număr mai mare ca 0.");
                }
                else if (marci.TryGetValue(m, out int primul))
                {
                    r.Problema(A.Marca, $"Marca {m} e scrisă de două ori (și pe rândul {primul}).");
                }
                else
                {
                    marci[m] = r.Numar;
                }
            }
            if (cnp is not null)
            {
                if (Cnp.Verifica(cnp) is { } e)
                {
                    r.Problema(A.Cnp, e);
                }
                else if (nume is not null && prenume is not null)
                {
                    cnp = Cnp.Normalizeaza(cnp);
                    if (!persoane.TryGetValue(cnp, out var p))
                    {
                        persoane[cnp] = (r.Numar, nume, prenume);
                    }
                    else if (ModelExcel.Cheie(p.Nume) != ModelExcel.Cheie(nume) || ModelExcel.Cheie(p.Prenume) != ModelExcel.Cheie(prenume))
                    {
                        r.Problema(A.Cnp, $"Același CNP e și pe rândul {p.Rand}, dar cu alt nume ({p.Nume} {p.Prenume}).");
                    }
                }
            }
            if (probleme.Count > inainte)
            {
                continue;
            }
            angajati.Add(new AngajatExcel(r.Numar, marca!.Value, cnp!, nume!, prenume!, data!.Value, functie!, loc!, regim, salariu!.Value, salariu2018, fel,
                deBaza, determinata, nrContract, r.Text(A.Specialitatea), r.Text(A.Gradul), cond, (int)Math.Clamp(ani!.Value, -1, 999),
                (int)Math.Clamp(luniV, -1, 999), (int)Math.Clamp(zileV, -1, 999), banca == 0 ? null : banca, cont,
                sindicat == 0 ? null : sindicat, casa, pensionar, grad == 0 ? null : grad, scutit, r.Text(A.Sursa), limita, elev));
        }

        // Sporurile, persoanele în întreținere și veniturile: legate de angajat prin marcă.
        bool MarcaCunoscuta(RandCitit r, string coloana, long? marca)
        {
            if (marca is { } m && !marci.ContainsKey(m))
            {
                r.Problema(coloana, $"Marca {m} nu e în foaia Angajați.");
                return false;
            }
            return marca is not null;
        }

        var sporuriLista = Lista(liste.Sporuri.Select(s => (s.Denumire, s.Id)));
        var sporuri = new List<SporExcel>();
        foreach (var r in FoaieCitita.Deschide(wb, ModelExcel.FoaieSporuri, probleme, obligatorie: false).Randuri())
        {
            int inainte = probleme.Count;
            var marca = r.Intreg(ModelExcel.Sporuri.Marca, true, "Scrieți marca angajatului.");
            long spor = r.DinLista(ModelExcel.Sporuri.Sporul, sporuriLista, ModelExcel.ListaSporuri, true, "Alegeți sporul.");
            var suma = r.Suma(ModelExcel.Sporuri.Suma, false);
            var deLa = r.Data(ModelExcel.Sporuri.DeLa, false);
            var panaLa = r.Data(ModelExcel.Sporuri.PanaLa, false);
            if (MarcaCunoscuta(r, ModelExcel.Sporuri.Marca, marca) && probleme.Count == inainte)
            {
                sporuri.Add(new SporExcel(r.Numar, marca!.Value, spor, suma ?? 0, deLa, panaLa));
            }
        }

        var rude = Lista(ModelExcel.NumeRuda.Select(kv => (kv.Value, kv.Key)));
        var intretinere = new List<IntretinereExcel>();
        foreach (var r in FoaieCitita.Deschide(wb, ModelExcel.FoaieIntretinere, probleme, obligatorie: false).Randuri())
        {
            int inainte = probleme.Count;
            var marca = r.Intreg(ModelExcel.Intretinere.Marca, true, "Scrieți marca angajatului.");
            var nume = r.Obligatoriu(ModelExcel.Intretinere.Nume, "Scrieți numele.");
            var prenume = r.Obligatoriu(ModelExcel.Intretinere.Prenume, "Scrieți prenumele.");
            var cnp = r.Obligatoriu(ModelExcel.Intretinere.Cnp, "Scrieți CNP-ul.");
            var ruda = r.DinLista(ModelExcel.Intretinere.Ruda, rude, ModelExcel.ListaRude, true, "Alegeți ruda.");
            bool scoala = r.DaNu(ModelExcel.Intretinere.LaScoala, false);
            if (MarcaCunoscuta(r, ModelExcel.Intretinere.Marca, marca) && probleme.Count == inainte)
            {
                intretinere.Add(new IntretinereExcel(r.Numar, marca!.Value, nume!, prenume!, cnp!, ruda, scoala));
            }
        }

        var venituri = new List<VenitExcel>();
        var luniVazute = new Dictionary<(long, DateOnly), int>();
        foreach (var r in FoaieCitita.Deschide(wb, ModelExcel.FoaieVenituri, probleme, obligatorie: false).Randuri())
        {
            int inainte = probleme.Count;
            var marca = r.Intreg(ModelExcel.Venituri.Marca, true, "Scrieți marca angajatului.");
            var l = r.Luna(ModelExcel.Venituri.Luna, true);
            decimal? Pozitiv(string coloana, bool obligatoriu, decimal maxim)
            {
                var v = r.Suma(coloana, obligatoriu);
                if (v is < 0 || v > maxim)
                {
                    r.Problema(coloana, v < 0 ? "Valoarea nu poate fi negativă." : $"Valoarea nu poate fi mai mare de {maxim:0}.");
                }
                return v;
            }
            var baza = Pozitiv(ModelExcel.Venituri.SalariulDeBaza, true, 10_000_000);
            var brut = Pozitiv(ModelExcel.Venituri.VenitulBrut, true, 10_000_000);
            var lucratoare = Pozitiv(ModelExcel.Venituri.ZileLucratoare, true, 31);
            var lucrate = Pozitiv(ModelExcel.Venituri.ZileLucrate, true, 31);
            var co = Pozitiv(ModelExcel.Venituri.ZileCo, false, 31) ?? 0;
            var cm = Pozitiv(ModelExcel.Venituri.ZileCm, false, 31) ?? 0;
            if (l is { } lv)
            {
                if (lv >= luna)
                {
                    r.Problema(ModelExcel.Venituri.Luna, $"Luna {lv:MM.yyyy} nu e înaintea primei luni în program ({luna:MM.yyyy}).");
                }
                else if (marca is { } m && luniVazute.TryGetValue((m, lv), out int primul))
                {
                    r.Problema(ModelExcel.Venituri.Luna, $"Luna {lv:MM.yyyy} a mărcii {m} e scrisă de două ori (și pe rândul {primul}).");
                }
                else if (marca is { } m2)
                {
                    luniVazute[(m2, lv)] = r.Numar;
                }
            }
            if (MarcaCunoscuta(r, ModelExcel.Venituri.Marca, marca) && probleme.Count == inainte)
            {
                venituri.Add(new VenitExcel(r.Numar, marca!.Value, l!.Value, baza!.Value, brut!.Value, lucratoare!.Value, lucrate!.Value, co, cm));
            }
        }

        return new DateExcel(functii, locuri, angajati, sporuri, intretinere, venituri);
    }

    // ------------------------------------------------------------------ scrierea

    private bool Scrie(DateExcel date, DateOnly luna, bool pornita, bool pastreaza, string utilizator, List<ProblemaImportExcel> probleme)
    {
        using var tranzactie = db.Database.BeginTransaction();
        db.AuditActiv = false;
        try
        {
            ScrieInTranzactie(date, luna, pornita, probleme);
            if (probleme.Count > 0 || !pastreaza)
            {
                tranzactie.Rollback();
                return false;
            }
            db.AuditActiv = true;
            db.Jurnal.Add(new JurnalAudit
            {
                Data = DateTimeOffset.UtcNow,
                Utilizator = utilizator,
                Tabel = "*",
                Cheie = $"{luna:yyyy-MM}",
                Operatie = "Import din Excel",
                ValoriNoi = JsonSerializer.Serialize(new
                {
                    Functii = date.Functii.Count,
                    LocuriMunca = date.Locuri.Count,
                    Contracte = date.Angajati.Count,
                    Sporuri = date.Sporuri.Count,
                    PersoaneIntretinere = date.Intretinere.Count,
                    VenituriAnterioare = date.Venituri.Count,
                }),
            });
            db.SaveChanges();
            tranzactie.Commit();
            return true;
        }
        finally
        {
            db.AuditActiv = true;
            db.ChangeTracker.Clear();
        }
    }

    private void ScrieInTranzactie(DateExcel date, DateOnly luna, bool pornita, List<ProblemaImportExcel> probleme)
    {
        const string FoaieLuna = "Prima lună";
        if (!pornita)
        {
            try
            {
                new ServiciuLuna(db, protectie).PornestePrimaLuna(luna);
            }
            catch (EroareValidare e)
            {
                probleme.AddRange(e.Probleme.Select(p => new ProblemaImportExcel(FoaieLuna, null, null, p.Mesaj)));
                return;
            }
        }

        // Funcțiile și locurile de muncă: cele noi se adaugă, cele existente se corectează dacă s-au schimbat.
        var nomenclatoare = new ServiciuNomenclatoare(db);
        var functiiExistente = nomenclatoare.Functii().GroupBy(f => ModelExcel.Cheie(f.Denumire)).ToDictionary(g => g.Key, g => g.First());
        foreach (var f in date.Functii)
        {
            var d = new FunctieDate(f.Denumire, f.Conducere, f.Studii, f.Categorie);
            var existenta = functiiExistente.GetValueOrDefault(ModelExcel.Cheie(f.Denumire));
            if (existenta is not null && (existenta.Conducere, existenta.StudiiSuperioare, existenta.CategorieOug63) == (f.Conducere, f.Studii, f.Categorie))
            {
                continue;
            }
            try
            {
                nomenclatoare.SalveazaFunctie(existenta?.Id, existenta is null ? d : d with { Denumire = existenta.Denumire, Umf = existenta.Umf });
            }
            catch (EroareValidare e)
            {
                probleme.AddRange(e.Probleme.Select(p => new ProblemaImportExcel(ModelExcel.FoaieFunctii.Nume, f.Rand, ModelExcel.Functii.Denumirea, p.Mesaj)));
            }
        }
        var locuriExistente = nomenclatoare.LocuriMunca().GroupBy(l => ModelExcel.Cheie(l.Denumire)).ToDictionary(g => g.Key, g => g.First());
        foreach (var l in date.Locuri)
        {
            var existent = locuriExistente.GetValueOrDefault(ModelExcel.Cheie(l.Denumire));
            if (existent is not null && (existent.Ordine.Trim() == l.Ordine || l.Ordine.Length == 0))
            {
                continue;
            }
            try
            {
                nomenclatoare.SalveazaLocMunca(existent?.Id, new LocMuncaDate(existent?.Denumire ?? l.Denumire, l.Ordine));
            }
            catch (EroareValidare e)
            {
                probleme.AddRange(e.Probleme.Select(p => new ProblemaImportExcel(ModelExcel.FoaieLocuri.Nume, l.Rand, ModelExcel.Locuri.Denumirea, p.Mesaj)));
            }
        }
        db.ChangeTracker.Clear();
        if (probleme.Count > 0)
        {
            return;
        }
        var functii = nomenclatoare.Functii().GroupBy(f => ModelExcel.Cheie(f.Denumire)).ToDictionary(g => g.Key, g => g.First().Id);
        var locuri = nomenclatoare.LocuriMunca().GroupBy(l => ModelExcel.Cheie(l.Denumire)).ToDictionary(g => g.Key, g => g.First().Id);

        // Angajările, în ordinea rândurilor. Al doilea contract al aceluiași CNP e „angajare pe încă un contract”; persoanele
        // în întreținere (scrise la oricare marcă a persoanei) merg pe persoană, la primul ei contract.
        var cnpMarca = date.Angajati.ToDictionary(a => a.Marca, a => a.Cnp);
        var intretinere = date.Intretinere.GroupBy(i => cnpMarca[i.Marca]).ToDictionary(g => g.Key, g => g.OrderBy(i => i.Rand).ToList());
        var sporuri = date.Sporuri.GroupBy(s => s.Marca).ToDictionary(g => g.Key, g => g.OrderBy(s => s.Rand).ToList());
        var personal = new ServiciuPersonal(db, protectie);
        var angajate = new HashSet<string>();
        var esuate = new HashSet<string>();
        foreach (var a in date.Angajati)
        {
            if (esuate.Contains(a.Cnp))
            {
                continue;
            }
            bool existenta = angajate.Contains(a.Cnp);
            var pi = existenta ? [] : intretinere.GetValueOrDefault(a.Cnp) ?? [];
            var sp = sporuri.GetValueOrDefault(a.Marca) ?? [];
            var d = new DateAngajare
            {
                Persoana = new DatePersonale
                {
                    Cnp = a.Cnp,
                    Nume = a.Nume,
                    Prenume = a.Prenume,
                    Pensionar = a.Pensionar,
                    PensieLimitaVarsta = a.PensieLimitaVarsta,
                    ElevStudent = a.ElevStudent,
                    GradHandicapId = a.HandicapId,
                    PersoaneIntretinere = pi.Select(i => new PersoanaIntretinereDate(i.Nume, i.Prenume, i.Cnp, i.Ruda, LaScoala: i.LaScoala)).ToList(),
                },
                PersoanaExistenta = existenta,
                Marca = a.Marca,
                DataAngajare = a.DataAngajare,
                Contract = new DateContract
                {
                    NrContract = a.NrContract,
                    Fel = a.Fel,
                    LocDeMuncaPrincipal = a.FunctiaDeBaza,
                    Temporar = a.Determinata,
                    SursaFinantare = a.Sursa,
                    CasaAsigurari = a.Casa,
                    BancaId = a.BancaId,
                    ContBancar = a.Cont,
                    SindicatId = a.SindicatId,
                    FaraImpozit = a.ScutitImpozit,
                },
                Incadrare = new DateIncadrare
                {
                    FunctieId = functii[ModelExcel.Cheie(a.Functie)],
                    LocMuncaId = locuri[ModelExcel.Cheie(a.Loc)],
                    RegimLucruId = a.RegimId,
                    SalariuTarifar = a.Salariu,
                    SalariuMartie2018 = a.SalariuMartie2018,
                    Specialitate = a.Specialitate,
                    Grad = a.Grad,
                    ConditiiMunca = a.Conditii,
                },
                Vechime = new VechimeDate(a.Ani, a.Luni, a.Zile, luna),
                Sporuri = sp.Select(s => new SporAcordatDate(s.SporId, s.Suma, s.DeLa, s.PanaLa)).ToList(),
            };
            try
            {
                personal.Angajeaza(d);
                angajate.Add(a.Cnp);
            }
            catch (EroareValidare e)
            {
                foreach (var p in e.Probleme)
                {
                    probleme.Add(Problema(p, a, pi, sp));
                }
                if (!existenta)
                {
                    esuate.Add(a.Cnp);
                }
            }
            db.ChangeTracker.Clear();
        }
        if (probleme.Count > 0)
        {
            return;
        }

        // Veniturile din lunile dinaintea primei luni: rezultatele unor luni închise, pentru baza concediilor medicale și
        // media concediului de odihnă (ca istoricul adus din programul vechi).
        var contracte = db.Contracte.AsNoTracking().Select(c => new { c.Marca, c.Id }).ToDictionary(c => c.Marca, c => c.Id);
        foreach (var v in date.Venituri)
        {
            db.Rezultate.Add(new RezultatLunaContract
            {
                ContractId = contracte[v.Marca],
                Luna = v.Luna,
                SalariuBaza = v.SalariuBaza,
                VenitBrut = v.Brut,
                ZileLucratoareLuna = v.ZileLucratoare,
                ZileLucrate = v.ZileLucrate,
                ZileConcediuOdihna = v.Co,
                ZileConcediuMedical = v.Cm,
                RezultatComplet = JsonSerializer.Serialize(new { Sursa = "import Excel" }),
                VersiuneMotor = "import Excel",
                DataCalcul = DateTimeOffset.UtcNow,
            });
        }
        db.SaveChanges();
    }

    /// <summary>O greșeală găsită la angajare (cheia câmpului din ecran) pusă la foaia, rândul și coloana ei din Excel.</summary>
    private static ProblemaImportExcel Problema(ProblemaValidare p, AngajatExcel a, List<IntretinereExcel> intretinere, List<SporExcel> sporuri)
    {
        var mi = CampIntretinere().Match(p.Camp);
        if (mi.Success && int.Parse(mi.Groups[1].Value) is int i && i < intretinere.Count)
        {
            string? col = mi.Groups[2].Value switch
            {
                "nume" => ModelExcel.Intretinere.Nume,
                "prenume" => ModelExcel.Intretinere.Prenume,
                "cnp" => ModelExcel.Intretinere.Cnp,
                _ => null,
            };
            return new ProblemaImportExcel(ModelExcel.FoaieIntretinere.Nume, intretinere[i].Rand, col, p.Mesaj);
        }
        if (p.Camp == "persoana.persoaneIntretinere" && intretinere.Count > 0)
        {
            return new ProblemaImportExcel(ModelExcel.FoaieIntretinere.Nume, intretinere[0].Rand, ModelExcel.Intretinere.Cnp, p.Mesaj);
        }
        var ms = CampSpor().Match(p.Camp);
        if (ms.Success && int.Parse(ms.Groups[1].Value) is int s && s < sporuri.Count)
        {
            string? col = ms.Groups[2].Value switch
            {
                "sporId" => ModelExcel.Sporuri.Sporul,
                "valoare" => ModelExcel.Sporuri.Suma,
                "deLa" => ModelExcel.Sporuri.DeLa,
                "panaLa" => ModelExcel.Sporuri.PanaLa,
                _ => null,
            };
            return new ProblemaImportExcel(ModelExcel.FoaieSporuri.Nume, sporuri[s].Rand, col, $"Marca {a.Marca}: {p.Mesaj}");
        }
        string? coloana = p.Camp switch
        {
            "marca" => A.Marca,
            "dataAngajare" => A.DataAngajarii,
            "persoana.cnp" => A.Cnp,
            "persoana.nume" => A.Nume,
            "persoana.prenume" => A.Prenume,
            "persoana.gradHandicapId" => A.Handicap,
            "contract.bancaId" => A.Banca,
            "contract.contBancar" => A.Contul,
            "contract.sindicatId" => A.Sindicatul,
            "contract.nrContract" => A.NrContract,
            "contract.casaAsigurari" => A.Casa,
            "incadrare.functieId" => A.Functia,
            "incadrare.locMuncaId" => A.Locul,
            "incadrare.regimLucruId" => A.Regimul,
            "incadrare.conditiiMunca" => A.Conditiile,
            "incadrare.salariuTarifar" => A.Salariul,
            "vechime.ani" => A.VechimeAni,
            "vechime.luni" => A.VechimeLuni,
            "vechime.zile" => A.VechimeZile,
            _ => null,
        };
        return new ProblemaImportExcel(ModelExcel.FoaieAngajati.Nume, a.Rand, coloana, p.Mesaj);
    }

    [GeneratedRegex(@"^persoana\.persoaneIntretinere\[(\d+)\]\.(\w+)$")]
    private static partial Regex CampIntretinere();

    [GeneratedRegex(@"^sporuri\[(\d+)\]\.(\w+)$")]
    private static partial Regex CampSpor();
}
