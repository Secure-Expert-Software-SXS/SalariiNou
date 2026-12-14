using Microsoft.EntityFrameworkCore;
using Salarii.Date;
using Salarii.Domeniu;

namespace Salarii.Servicii;

// Nomenclatoarele unui spital: ce se citește (toate) și ce configurează spitalul (funcții, locuri de muncă, sporuri,
// tipuri de reținere, sindicate, bănci, tipuri de primă). Nimic nu se șterge: un rând folosit nu poate dispărea.

/// <param name="SalariiPeGradatii">Salariul funcției la normă întreagă, pe gradații (0 = bază, 1–5) sau, la conducere, pe
/// grade (1 = gradul I, 2 = gradul II); 0 = nestabilit.</param>
public sealed record FunctieDto(long Id, string Denumire, bool Conducere, bool StudiiSuperioare, CategorieOug63 CategorieOug63, bool Umf,
    decimal[] SalariiPeGradatii);
/// <param name="SalariiPeGradatii">Șase sume în lei întregi; lipsă = rămân cele de acum.</param>
public sealed record FunctieDate(string Denumire, bool Conducere, bool StudiiSuperioare, CategorieOug63 CategorieOug63 = CategorieOug63.Niciuna, bool Umf = false,
    decimal[]? SalariiPeGradatii = null);

public sealed record LocMuncaDto(long Id, string Denumire, string Ordine);
public sealed record LocMuncaDate(string Denumire, string? Ordine = null);

/// <param name="ValoareImplicita">Suma propusă la acordare (sporurile cu sumă fixă au suma pe fiecare angajat).</param>
/// <param name="SePlatesteSiInConcediu">Se alege doar la sporurile obișnuite; la celelalte o hotărăște felul sporului.</param>
public sealed record SporDto(long Id, string Denumire, string DenumireScurta, FelSpor Fel, ModCalculSpor ModCalcul, decimal Procent,
    decimal ValoareImplicita, bool SePlatesteSiInConcediu, bool IntraInSalariulDeBaza, string TemeiLegal = "");
/// <param name="TemeiLegal">Temeiul legal al sporului (pentru transparența veniturilor salariale); gol = necompletat.</param>
public sealed record SporDate(string Denumire, string? DenumireScurta, FelSpor Fel, ModCalculSpor ModCalcul, decimal Procent = 0,
    decimal ValoareImplicita = 0, bool SePlatesteSiInConcediu = false, bool IntraInSalariulDeBaza = false, string? TemeiLegal = null);

/// <param name="Procent">În procente (1 = 1%).</param>
public sealed record TipRetinereDto(long Id, string Denumire, ModCalculRetinere ModCalcul, decimal Procent, CategorieRetinere Categorie,
    bool EsteAvans, bool EsteAvansConcediu);
public sealed record TipRetinereDate(string Denumire, ModCalculRetinere ModCalcul, decimal Procent = 0,
    CategorieRetinere Categorie = CategorieRetinere.Alta, bool EsteAvans = false, bool EsteAvansConcediu = false);

public sealed record SindicatDto(long Id, string Denumire, string Formula, decimal Plafon);
public sealed record SindicatDate(string Denumire, string Formula, decimal Plafon = 0);

public sealed record BancaDto(long Id, string Nume, bool Card, string CodIban, FormatFisierBanca FormatFisier, string ContPlatitor,
    string Conventie, List<ColoanaListaBanca> ColoaneLista, string ValutaCont = "");
public sealed record BancaDate(string Nume, bool Card = true, string CodIban = "", FormatFisierBanca FormatFisier = FormatFisierBanca.ListaExcel,
    string ContPlatitor = "", string Conventie = "", List<ColoanaListaBanca>? ColoaneLista = null, string ValutaCont = "");

public sealed record TipPrimaDto(long Id, string Denumire, bool SumaBruta);
public sealed record TipPrimaDate(string Denumire, bool SumaBruta = true);

/// <summary>Un rând dintr-un nomenclator doar de citit (din șablonul național): id și denumire.</summary>
public sealed record ElementDto(long Id, string Denumire);

/// <param name="Categorie">Felul concediului: spune ce mai cere certificatul (CNP-ul copilului, codul de urgență ...).</param>
/// <param name="ScutitNeplataPrimaZi">Tip exceptat de lege de la neplata primei zile.</param>
public sealed record TipConcediuMedicalDto(long Id, string Denumire, string Categorie, bool ScutitNeplataPrimaZi);

public sealed class ServiciuNomenclatoare(SalariiDbContext db)
{
    // ------------------------------------------------------------------ citire

    public List<FunctieDto> Functii() => db.Functii.AsNoTracking().OrderBy(f => f.Denumire).AsEnumerable()
        .Select(f => new FunctieDto(f.Id, f.Denumire.Trim(), f.Conducere, Vocabular.StudiiSuperioare(f.NivelStudii), Vocabular.CategorieOug63(f.TipAngajatOug63), f.Umf,
            f.SalariiPeGradatii))
        .ToList();

    public List<LocMuncaDto> LocuriMunca() => db.LocuriMunca.AsNoTracking().OrderBy(l => l.Ordine).ThenBy(l => l.Denumire)
        .Select(l => new LocMuncaDto(l.Id, l.Denumire, l.Ordine)).ToList();

    public List<SporDto> Sporuri()
    {
        var covid = TipuriCovid();
        return db.Sporuri.AsNoTracking().OrderBy(s => s.Denumire).AsEnumerable().Select(s => SporDto(s, covid)).ToList();
    }

    public List<TipRetinereDto> TipuriRetinere() => db.TipuriRetinere.AsNoTracking().OrderBy(r => r.Denumire).AsEnumerable()
        .Select(RetinereDto).ToList();

    public List<SindicatDto> Sindicate() => db.Sindicate.AsNoTracking().OrderBy(s => s.Denumire)
        .Select(s => new SindicatDto(s.Id, s.Denumire, s.Formula, s.Plafon)).ToList();

    public List<BancaDto> Banci() => db.Banci.AsNoTracking().OrderBy(b => b.Nume).AsEnumerable().Select(Dto).ToList();

    private static BancaDto Dto(Banca b) => new(b.Id, b.Nume, b.Card, b.CodIban, b.FormatFisier, b.ContPlatitor, b.Conventie, b.ColoaneLista, b.ValutaCont);

    public List<TipPrimaDto> TipuriPrima() => db.TipuriPrima.AsNoTracking().OrderBy(p => p.Denumire)
        .Select(p => new TipPrimaDto(p.Id, p.Denumire, p.SumaBruta)).ToList();

    public List<ElementDto> RegimuriLucru() => db.RegimuriLucru.AsNoTracking().OrderBy(r => r.Id).Select(r => new ElementDto(r.Id, r.Descriere)).ToList();
    public List<ElementDto> TipuriConcediu() => db.TipuriConcediu.AsNoTracking().OrderBy(r => r.Id).Select(r => new ElementDto(r.Id, r.Denumire)).ToList();
    public List<TipConcediuMedicalDto> TipuriConcediuMedical() => db.TipuriConcediuMedical.AsNoTracking().Where(r => r.Activ).OrderBy(r => r.CodIndemnizatie)
        .Select(r => new TipConcediuMedicalDto(r.Id, r.Denumire, r.Categorie, r.ScutitNeplataPrimaZi)).ToList();
    public List<ElementDto> TipuriGarda() => db.TipuriGarda.AsNoTracking().OrderBy(r => r.Id).Select(r => new ElementDto(r.Id, r.Denumire)).ToList();
    public List<ElementDto> GradeHandicap() => db.GradeHandicap.AsNoTracking().OrderBy(r => r.Id).Select(r => new ElementDto(r.Id, r.Denumire)).ToList();
    public List<ElementDto> Gradatii() => db.Gradatii.AsNoTracking().OrderBy(r => r.Id).Select(r => new ElementDto(r.Id, r.Denumire)).ToList();
    public List<ElementDto> Grade() => db.Grade.AsNoTracking().OrderBy(r => r.Id).Select(r => new ElementDto(r.Id, r.Denumire)).ToList();

    // ------------------------------------------------------------------ adăugare și modificare

    public FunctieDto SalveazaFunctie(long? id, FunctieDate d)
    {
        var v = new Validare();
        string denumire = Denumire(v, d.Denumire, db.Functii.Where(f => f.Id != id).Select(f => f.Denumire), "funcție");
        if (d.SalariiPeGradatii is { } sal)
        {
            v.Verifica(sal.Length == 6, "salariiPeGradatii", "Trimiteți câte un salariu pentru fiecare gradație (bază și 1–5).");
            for (int i = 0; i < sal.Length; i++)
            {
                v.Verifica(sal[i] >= 0 && sal[i] < 1_000_000, $"salariiPeGradatii[{i}]", "Scrieți o sumă pozitivă (sau 0 dacă nu e stabilită).");
                v.Verifica(Lei.SuntIntregi(sal[i]), $"salariiPeGradatii[{i}]", Lei.MesajIntregi);
            }
        }
        v.AruncaDacaAreProbleme();
        var f = id is { } x ? Gaseste(db.Functii, x, "Funcția") : Nou(db.Functii, new Functie());
        f.Denumire = denumire;
        f.Conducere = d.Conducere;
        // Nivelul de studii exact (pentru declarația M500) se păstrează cât timp nu contrazice bifa.
        if (Vocabular.StudiiSuperioare(f.NivelStudii) != d.StudiiSuperioare)
        {
            f.NivelStudii = d.StudiiSuperioare ? 1 : 0;
        }
        f.TipAngajatOug63 = Vocabular.TextCategorieOug63(d.CategorieOug63);
        f.Umf = d.Umf;
        if (d.SalariiPeGradatii is { } s)
        {
            f.SalariiPeGradatii = s;
        }
        db.SaveChanges();
        return Functii().Single(x => x.Id == f.Id);
    }

    public LocMuncaDto SalveazaLocMunca(long? id, LocMuncaDate d)
    {
        var v = new Validare();
        string denumire = Denumire(v, d.Denumire, db.LocuriMunca.Where(l => l.Id != id).Select(l => l.Denumire), "loc de muncă");
        v.AruncaDacaAreProbleme();
        var l = id is { } x ? Gaseste(db.LocuriMunca, x, "Locul de muncă") : Nou(db.LocuriMunca, new LocMunca());
        l.Denumire = denumire;
        l.Ordine = d.Ordine?.Trim() ?? l.Ordine;
        db.SaveChanges();
        return new LocMuncaDto(l.Id, l.Denumire, l.Ordine);
    }

    /// <summary>
    /// Auditul, I9: motorul socotește indemnizația de conducere doar în procent din salariu (ca programul vechi); în sumă fixă
    /// ar ieși 0 lei, fără avertisment. Până la răspunsul specialistului (docs/10, întrebarea 61) nu se primește.
    /// </summary>
    internal const string MesajConducereSumaFixa = "Indemnizația de conducere se dă în procent din salariul de bază. În sumă fixă " +
        "programul n-ar plăti nimic; alegeți „procent din salariu”.";

    public SporDto SalveazaSpor(long? id, SporDate d)
    {
        var v = new Validare();
        string denumire = Denumire(v, d.Denumire, db.Sporuri.Where(s => s.Id != id).Select(s => s.Denumire), "spor");
        var existent = id is { } x ? Gaseste(db.Sporuri, x, "Sporul") : null;
        var covid = TipuriCovid();
        var felExistent = existent is null ? (FelSpor?)null : Vocabular.Fel(existent.Tip, existent.Abreviere, covid);
        v.Verifica(d.Fel != FelSpor.DinProgramulVechi || felExistent == FelSpor.DinProgramulVechi, "fel",
            "Alegeți felul sporului din listă.");
        v.Verifica(d.ModCalcul != ModCalculSpor.DinProgramulVechi || (existent is not null && Vocabular.ModSpor(existent.ModCalcul) == ModCalculSpor.DinProgramulVechi),
            "modCalcul", "Alegeți modul de calcul: sumă fixă sau procent din salariu.");
        v.Verifica(!(d.Fel == FelSpor.IndemnizatieConducere && d.ModCalcul == ModCalculSpor.SumaFixa), "modCalcul",
            MesajConducereSumaFixa);
        v.Verifica(d.ModCalcul != ModCalculSpor.ProcentDinSalariu || d.Procent is > 0 and <= 1000, "procent",
            "La un spor în procente, procentul trebuie să fie între 0 și 1000.");
        v.Verifica(d.ValoareImplicita >= 0, "valoareImplicita", "Suma nu poate fi negativă.");
        v.Verifica((d.TemeiLegal?.Trim().Length ?? 0) <= 300, "temeiLegal", "Temeiul legal are cel mult 300 de caractere.");
        v.AruncaDacaAreProbleme();

        var s = existent ?? Nou(db.Sporuri, new Spor());
        s.Denumire = denumire;
        s.Tip = Vocabular.Tip(d.Fel, d.SePlatesteSiInConcediu, existent?.Tip, felExistent);
        s.Abreviere = d.Fel == FelSpor.Doctorat ? Vocabular.AbreviereDoctorat
            : (d.DenumireScurta?.Trim() is { Length: > 0 } scurt ? scurt : s.Abreviere is { Length: > 0 } a && a != Vocabular.AbreviereDoctorat ? a : Scurtat(denumire));
        if (d.ModCalcul != ModCalculSpor.DinProgramulVechi)
        {
            s.ModCalcul = Vocabular.TextModSpor(d.ModCalcul);
        }
        s.Procent = d.ModCalcul == ModCalculSpor.SumaFixa ? 0 : d.Procent;
        s.Valoare = d.ValoareImplicita;
        s.IntraInSalariulDeBaza = d.IntraInSalariulDeBaza;
        // Fără câmp (ecrane sau scripturi vechi), temeiul rămâne cel de dinainte.
        if (d.TemeiLegal is not null)
        {
            s.TemeiLegal = d.TemeiLegal.Trim();
        }
        db.SaveChanges();
        return SporDto(s, covid);
    }

    public TipRetinereDto SalveazaTipRetinere(long? id, TipRetinereDate d)
    {
        var v = new Validare();
        string denumire = Denumire(v, d.Denumire, db.TipuriRetinere.Where(r => r.Id != id).Select(r => r.Denumire), "tip de reținere");
        var existent = id is { } x ? Gaseste(db.TipuriRetinere, x, "Tipul de reținere") : null;
        bool procent = d.ModCalcul is not (ModCalculRetinere.SumaFixa or ModCalculRetinere.DinProgramulVechi);
        v.Verifica(d.ModCalcul != ModCalculRetinere.DinProgramulVechi || (existent is not null && Vocabular.ModRetinere(existent.ModCalcul) == ModCalculRetinere.DinProgramulVechi),
            "modCalcul", "Alegeți modul de calcul din listă.");
        v.Verifica(!procent || d.Procent is > 0 and <= 100, "procent", "Procentul trebuie să fie între 0 și 100.");
        v.Verifica(!(d.EsteAvans && d.EsteAvansConcediu), "esteAvans", "O reținere e fie avans, fie avans de concediu, nu amândouă.");
        v.AruncaDacaAreProbleme();

        var r = existent ?? Nou(db.TipuriRetinere, new TipRetinere());
        r.Denumire = denumire;
        if (d.ModCalcul != ModCalculRetinere.DinProgramulVechi)
        {
            r.ModCalcul = Vocabular.TextModRetinere(d.ModCalcul);
        }
        r.Procent = procent ? d.Procent / 100 : 0;
        r.Tip = Vocabular.TextCategorieRetinere(d.Categorie);
        r.Avans = d.EsteAvans;
        r.AvansConcediu = d.EsteAvansConcediu;
        db.SaveChanges();
        return RetinereDto(r);
    }

    public SindicatDto SalveazaSindicat(long? id, SindicatDate d)
    {
        var v = new Validare();
        string denumire = Denumire(v, d.Denumire, db.Sindicate.Where(s => s.Id != id).Select(s => s.Denumire), "sindicat");
        var existent = id is { } x ? Gaseste(db.Sindicate, x, "Sindicatul") : null;
        string formula = (d.Formula ?? "").Trim();
        v.Verifica(formula.Length > 0, "formula", "Scrieți formula cotizației (ex. VenitBrut1 * 1 / 100) sau 0.");
        // O formulă venită din programul vechi, lăsată neschimbată, rămâne cum e (poate folosi câmpuri ale fișei).
        if (formula.Length > 0 && formula != existent?.Formula.Trim() && Salarii.Calcul.CalculSalariu.VerificaFormulaSindicat(formula) is { } greseala)
        {
            v.Adauga("formula", greseala);
        }
        v.Verifica(d.Plafon >= 0, "plafon", "Plafonul nu poate fi negativ.");
        v.AruncaDacaAreProbleme();
        var s = existent ?? Nou(db.Sindicate, new Sindicat());
        s.Denumire = denumire;
        s.Formula = formula;
        s.Plafon = d.Plafon;
        db.SaveChanges();
        return new SindicatDto(s.Id, s.Denumire, s.Formula, s.Plafon);
    }

    public BancaDto SalveazaBanca(long? id, BancaDate d)
    {
        var v = new Validare();
        string nume = Denumire(v, d.Nume, db.Banci.Where(b => b.Id != id).Select(b => b.Nume), "bancă", "nume");
        string cod = (d.CodIban ?? "").Trim().ToUpperInvariant();
        v.Verifica(cod.Length == 0 || (cod.Length == 4 && cod.All(char.IsAsciiLetter)), "codIban",
            "Codul băncii din IBAN are 4 litere (caracterele 5–8 ale IBAN-ului, ex. RNCB la BCR).");
        string cont = ContBancar.Normalizeaza(d.ContPlatitor);
        if (cont.Length > 0)
        {
            v.Verifica(cont.StartsWith("RO", StringComparison.Ordinal) && ContBancar.Verifica(cont) is null, "contPlatitor",
                ContBancar.Verifica(cont) ?? "Contul spitalului trebuie să fie un IBAN românesc (RO...).");
        }
        v.Verifica(Enum.IsDefined(d.FormatFisier), "formatFisier", "Alegeți fișierul pentru bancă din listă.");
        string conventie = (d.Conventie ?? "").Trim();
        v.Verifica(conventie.Length <= 20 && !conventie.Contains('|'), "conventie", "Numele convenției are cel mult 20 de caractere, fără „|”.");
        string valuta = (d.ValutaCont ?? "").Trim().ToUpperInvariant();
        v.Verifica(valuta.Length == 0 || (valuta.Length == 3 && valuta.All(char.IsAsciiLetterUpper)), "valutaCont",
            "Valuta are 3 litere (ex. RON sau ROL, cum cere banca).");
        var coloane = (d.ColoaneLista ?? ColoanaListaBanca.Implicite()).Select(c => c with { Titlu = (c.Titlu ?? "").Trim() }).ToList();
        v.Verifica(coloane.All(c => c.Titlu.Length is > 0 and <= 50), "coloaneLista", "Fiecare coloană are nevoie de un titlu (cel mult 50 de caractere).");
        v.Verifica(coloane.All(c => Enum.IsDefined(c.Camp)), "coloaneLista", "Alegeți ce conține fiecare coloană din listă.");
        v.Verifica(coloane.Any(c => c.Camp == CampListaBanca.Iban) && coloane.Any(c => c.Camp == CampListaBanca.Suma), "coloaneLista",
            "Lista pentru bancă trebuie să aibă cel puțin contul (IBAN) și suma.");
        v.AruncaDacaAreProbleme();
        var b = id is { } x ? Gaseste(db.Banci, x, "Banca") : Nou(db.Banci, new Banca());
        b.Nume = nume;
        b.Card = d.Card;
        b.CodIban = cod;
        b.FormatFisier = d.FormatFisier;
        b.ContPlatitor = cont;
        b.Conventie = conventie;
        b.ValutaCont = valuta;
        b.ColoaneLista = coloane;
        db.SaveChanges();
        return Dto(b);
    }

    public TipPrimaDto SalveazaTipPrima(long? id, TipPrimaDate d)
    {
        var v = new Validare();
        string denumire = Denumire(v, d.Denumire, db.TipuriPrima.Where(p => p.Id != id).Select(p => p.Denumire), "tip de primă");
        v.AruncaDacaAreProbleme();
        var p = id is { } x ? Gaseste(db.TipuriPrima, x, "Tipul de primă") : Nou(db.TipuriPrima, new TipPrima());
        p.Denumire = denumire;
        p.SumaBruta = d.SumaBruta;
        db.SaveChanges();
        return new TipPrimaDto(p.Id, p.Denumire, p.SumaBruta);
    }

    // ------------------------------------------------------------------ ajutătoare

    private HashSet<int> TipuriCovid()
    {
        var setari = new SetariLuna(db.Setari.AsNoTracking().ToList(), LunaDeReferinta());
        return new[] { setari.Id(SetariSpital.TipSporCovidZile), setari.Id(SetariSpital.TipSporCovidGarzi) }
            .Where(t => t != 0).Select(t => (int)t).ToHashSet();
    }

    private DateOnly LunaDeReferinta() =>
        db.Luni.AsNoTracking().OrderByDescending(l => l.Luna).Select(l => (DateOnly?)l.Luna).FirstOrDefault()
        ?? new DateOnly(DateTime.Today.Year, DateTime.Today.Month, 1);

    private static SporDto SporDto(Spor s, IReadOnlySet<int> covid) => new(s.Id, s.Denumire.Trim(), s.Abreviere.Trim(),
        Vocabular.Fel(s.Tip, s.Abreviere, covid), Vocabular.ModSpor(s.ModCalcul), s.Procent, s.Valoare,
        s.Tip >= Vocabular.TipPlatitSiInConcediu, s.IntraInSalariulDeBaza, s.TemeiLegal.Trim());

    private static TipRetinereDto RetinereDto(TipRetinere r) => new(r.Id, r.Denumire.Trim(), Vocabular.ModRetinere(r.ModCalcul),
        r.Procent * 100, Vocabular.CategorieRetinere(r.Tip), r.Avans, r.AvansConcediu);

    /// <summary>Denumirea, fără spații la capete, obligatorie și unică în nomenclator (fără a ține cont de litere mari).</summary>
    private static string Denumire(Validare v, string? text, IQueryable<string> existente, string ce, string camp = "denumire")
    {
        string d = text?.Trim() ?? "";
        if (d.Length == 0)
        {
            v.Adauga(camp, $"Scrieți denumirea ({ce}).");
        }
        else if (existente.AsEnumerable().Any(e => string.Equals(e.Trim(), d, StringComparison.CurrentCultureIgnoreCase)))
        {
            v.Adauga(camp, $"Există deja un {ce} cu denumirea „{d}”.");
        }
        return d;
    }

    private static T Gaseste<T>(DbSet<T> set, long id, string ce) where T : class =>
        set.Find(id) ?? throw new CerereInvalidaException($"{ce} nu există (poate a fost modificat de altcineva). Reîncărcați lista.");

    /// <summary>Codurile din nomenclatoare se păstrează (setările le folosesc), deci un rând nou primește următorul cod.</summary>
    private T Nou<T>(DbSet<T> set, T rand) where T : class
    {
        long id = set.AsEnumerable().Select(x => db.Entry(x).Property<long>("Id").CurrentValue).DefaultIfEmpty(0).Max() + 1;
        db.Entry(rand).Property<long>("Id").CurrentValue = id;
        set.Add(rand);
        return rand;
    }

    private static string Scurtat(string denumire) => denumire.Length <= 12 ? denumire : denumire[..12].TrimEnd();
}
