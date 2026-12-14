using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using Salarii.Date;
using Salarii.Domeniu;

namespace Salarii.Servicii.ImportExcel;

/// <summary>Cum se scrie o coloană: textul simplu, textul exact (CNP, IBAN: Excel nu are voie să-l facă număr), numere, date, luni, Da/Nu.</summary>
public enum FelColoana { Text, TextExact, Numar, Data, Luna, DaNu }

/// <param name="Lista">Lista din care se alege valoarea (numele unei liste din <see cref="ListeSpital"/>), dacă e cazul.</param>
public sealed record ColoanaModel(string Titlu, string Explicatie, bool Obligatorie = false, FelColoana Fel = FelColoana.Text,
    double Latime = 18, string? Lista = null);

public sealed record FoaieModel(string Nume, string Explicatie, IReadOnlyList<ColoanaModel> Coloane);

/// <summary>
/// Modelul Excel pentru importul unui spital nou fără programul vechi: foile, coloanele și explicațiile lor. Aceleași
/// definiții fac fișierul descărcat (<see cref="Genereaza"/>) și îl citesc înapoi (<see cref="CitireExcel"/>), deci
/// coloanele se găsesc după titlu, nu după poziție.
/// </summary>
public static class ModelExcel
{
    public const string ListaFunctii = "Funcții";
    public const string ListaLocuri = "Locuri de muncă";
    public const string ListaRegimuri = "Regimuri de lucru";
    public const string ListaBanci = "Bănci";
    public const string ListaSindicate = "Sindicate";
    public const string ListaSporuri = "Sporuri";
    public const string ListaCase = "Case de sănătate";
    public const string ListaConditii = "Condiții de muncă";
    public const string ListaHandicap = "Grade de handicap";
    public const string ListaFelContract = "Felul contractului";
    public const string ListaRude = "Rude";
    public const string ListaOug63 = "Categorii OUG 63/2023";
    public const string ListaDaNu = "Da sau Nu";

    /// <summary>Câte rânduri au listele de alegere în fiecare foaie (un spital mare are ~1.500 de contracte).</summary>
    public const int RanduriCuListe = 5000;

    public static class Functii
    {
        public const string Denumirea = "Denumirea", Conducere = "Funcție de conducere", Studii = "Studii superioare", Oug63 = "Categoria OUG 63/2023";
    }

    public static class Locuri
    {
        public const string Denumirea = "Denumirea", Ordinea = "Ordinea în state";
    }

    public static class Angajati
    {
        public const string Marca = "Marca", Cnp = "CNP", Nume = "Numele", Prenume = "Prenumele", DataAngajarii = "Data angajării",
            Functia = "Funcția", Locul = "Locul de muncă", Regimul = "Regimul de lucru", Salariul = "Salariul tarifar",
            SalariulMartie2018 = "Salariul din martie 2018",
            Felul = "Felul contractului", FunctiaDeBaza = "Funcția de bază", Determinata = "Pe perioadă determinată",
            NrContract = "Numărul contractului", Specialitatea = "Specialitatea", Gradul = "Gradul profesional",
            Conditiile = "Condițiile de muncă", VechimeAni = "Vechimea: ani", VechimeLuni = "Vechimea: luni",
            VechimeZile = "Vechimea: zile", Banca = "Banca", Contul = "Contul (IBAN sau card)", Sindicatul = "Sindicatul",
            Casa = "Casa de sănătate", Pensionar = "Pensionar", PensieLimitaVarsta = "Pensie pentru limită de vârstă",
            ElevStudent = "Elev sau student", Handicap = "Gradul de handicap", ScutitImpozit = "Scutit de impozit",
            Sursa = "Sursa de finanțare";
    }

    public static class Sporuri
    {
        public const string Marca = "Marca", Sporul = "Sporul", Suma = "Suma", DeLa = "De la", PanaLa = "Până la";
    }

    public static class Intretinere
    {
        public const string Marca = "Marca angajatului", Nume = "Numele", Prenume = "Prenumele", Cnp = "CNP", Ruda = "Ruda", LaScoala = "La școală";
    }

    public static class Venituri
    {
        public const string Marca = "Marca", Luna = "Luna", SalariulDeBaza = "Salariul de bază", VenitulBrut = "Venitul brut",
            ZileLucratoare = "Zile lucrătoare ale lunii", ZileLucrate = "Zile lucrate", ZileCo = "Zile de concediu de odihnă",
            ZileCm = "Zile de concediu medical";
    }

    public static readonly FoaieModel FoaieFunctii = new("Funcții",
        "Funcțiile din spital, o dată fiecare. Cele care există deja în program sunt scrise; se pot corecta.",
        [
            new(Functii.Denumirea, "Denumirea funcției, cum apare pe statul de plată (ex. Asistent medical principal).", true, Latime: 45),
            new(Functii.Conducere, "Da, dacă e funcție de conducere (șef de secție, director ...). Gol = Nu.", Fel: FelColoana.DaNu, Lista: ListaDaNu),
            new(Functii.Studii, "Da, dacă funcția cere studii superioare (contează la salariul minim). Gol = Nu.", Fel: FelColoana.DaNu, Lista: ListaDaNu),
            new(Functii.Oug63, "Categoria de personal din OUG 63/2023 (contează la sumele din ordonanță). Gol = Niciuna.", Latime: 32, Lista: ListaOug63),
        ]);

    public static readonly FoaieModel FoaieLocuri = new("Locuri de muncă",
        "Secțiile, compartimentele și celelalte locuri de muncă. Cele care există deja în program sunt scrise.",
        [
            new(Locuri.Denumirea, "Denumirea locului de muncă (ex. Secția Chirurgie generală).", true, Latime: 45),
            new(Locuri.Ordinea, "Opțional: un cod după care se ordonează locurile în state și liste (ex. 01, 02 ...).", Fel: FelColoana.TextExact),
        ]);

    public static readonly FoaieModel FoaieAngajati = new("Angajați",
        "Un rând pentru fiecare contract în vigoare. O persoană cu două contracte (cumul) are două rânduri, cu același CNP și mărci diferite.",
        [
            new(Angajati.Marca, "Marca angajatului (un număr), diferită pe fiecare rând. Cu ea se leagă sporurile, persoanele în întreținere și veniturile.", true, FelColoana.Numar, 10),
            new(Angajati.Cnp, "CNP-ul, 13 cifre.", true, FelColoana.TextExact, 16),
            new(Angajati.Nume, "Numele de familie.", true, Latime: 20),
            new(Angajati.Prenume, "Prenumele.", true, Latime: 20),
            new(Angajati.DataAngajarii, "Data angajării pe acest contract, ca zz.ll.aaaa (ex. 15.03.2012).", true, FelColoana.Data, 14),
            new(Angajati.Functia, "Funcția, din foaia Funcții.", true, Latime: 32, Lista: ListaFunctii),
            new(Angajati.Locul, "Locul de muncă, din foaia Locuri de muncă.", true, Latime: 32, Lista: ListaLocuri),
            new(Angajati.Regimul, "Regimul de lucru (norma), din listă.", true, Latime: 26, Lista: ListaRegimuri),
            new(Angajati.Salariul, "Salariul tarifar (de încadrare), în lei întregi.", true, FelColoana.Numar, 14),
            new(Angajati.SalariulMartie2018, "Salariul tarifar din martie 2018 pentru acest post, în lei întregi: la el se calculează gărzile și orele suplimentare, de noapte și duble. Gol = nu are gărzi sau ore.", Fel: FelColoana.Numar, Latime: 16),
            new(Angajati.Felul, "Contract de muncă, Timp parțial sau Doar gărzi. Gol = Contract de muncă.", Latime: 20, Lista: ListaFelContract),
            new(Angajati.FunctiaDeBaza, "Nu, la al doilea contract al aceleiași persoane (cumul de funcții): deducerea personală se acordă doar la funcția de bază. Gol = Da.", Fel: FelColoana.DaNu, Lista: ListaDaNu),
            new(Angajati.Determinata, "Da, pentru contractele pe perioadă determinată. Gol = Nu.", Fel: FelColoana.DaNu, Lista: ListaDaNu),
            new(Angajati.NrContract, "Opțional: numărul contractului de muncă.", Fel: FelColoana.Numar, Latime: 12),
            new(Angajati.Specialitatea, "Opțional: specialitatea (ex. Chirurgie generală)."),
            new(Angajati.Gradul, "Opțional: gradul profesional (ex. principal)."),
            new(Angajati.Conditiile, "Condițiile de muncă din D112. Gol = Condiții normale.", Latime: 30, Lista: ListaConditii),
            new(Angajati.VechimeAni, "Vechimea în muncă la începutul primei luni lucrate în program: anii.", true, FelColoana.Numar, 10),
            new(Angajati.VechimeLuni, "Vechimea: lunile (0–11). Gol = 0.", Fel: FelColoana.Numar, Latime: 10),
            new(Angajati.VechimeZile, "Vechimea: zilele (0–30). Gol = 0.", Fel: FelColoana.Numar, Latime: 10),
            new(Angajati.Banca, "Banca la care primește salariul. Gol = plata în numerar.", Latime: 24, Lista: ListaBanci),
            new(Angajati.Contul, "IBAN-ul (24 de caractere) sau numărul cardului.", Fel: FelColoana.TextExact, Latime: 30),
            new(Angajati.Sindicatul, "Sindicatul, dacă e membru. Gol = nu e membru.", Latime: 24, Lista: ListaSindicate),
            new(Angajati.Casa, "Casa de sănătate a angajatului. Gol = casa spitalului (din setări).", Latime: 24, Lista: ListaCase),
            new(Angajati.Pensionar, "Da, dacă e pensionar (orice fel de pensie). Gol = Nu.", Fel: FelColoana.DaNu, Lista: ListaDaNu),
            new(Angajati.PensieLimitaVarsta, "Da, dacă pensia e pentru limită de vârstă: la timp parțial e scutit de baza minimă de CAS și CASS. Gol = Nu.",
                Fel: FelColoana.DaNu, Lista: ListaDaNu),
            new(Angajati.ElevStudent, "Da, pentru un elev sau student (sub 26 de ani e scutit de baza minimă de CAS și CASS). Gol = Nu.",
                Fel: FelColoana.DaNu, Lista: ListaDaNu),
            new(Angajati.Handicap, "Gradul de handicap, dacă are. Gol = fără handicap.", Latime: 20, Lista: ListaHandicap),
            new(Angajati.ScutitImpozit, "Da, dacă e scutit de impozit pe venit (ex. handicap grav sau accentuat). Gol = Nu.", Fel: FelColoana.DaNu, Lista: ListaDaNu),
            new(Angajati.Sursa, "Opțional: sursa de finanțare (pentru recapitulație)."),
        ]);

    public static readonly FoaieModel FoaieSporuri = new("Sporuri",
        "Sporurile acordate fiecărui angajat, un rând pentru fiecare spor. Sporurile (procentele și regulile lor) se pun întâi în program, la Nomenclatoare.",
        [
            new(Sporuri.Marca, "Marca angajatului, din foaia Angajați.", true, FelColoana.Numar, 10),
            new(Sporuri.Sporul, "Sporul, din listă.", true, Latime: 45, Lista: ListaSporuri),
            new(Sporuri.Suma, "Doar la sporurile cu sumă fixă: suma, în lei întregi. La cele în procent se lasă gol.", Fel: FelColoana.Numar, Latime: 12),
            new(Sporuri.DeLa, "Opțional: de când se acordă, zz.ll.aaaa. Gol = de la angajare.", Fel: FelColoana.Data, Latime: 14),
            new(Sporuri.PanaLa, "Opțional: până când se acordă, zz.ll.aaaa. Gol = fără sfârșit.", Fel: FelColoana.Data, Latime: 14),
        ]);

    public static readonly FoaieModel FoaieIntretinere = new("Persoane în întreținere",
        "Persoanele în întreținerea angajaților (pentru deducerea personală).",
        [
            new(Intretinere.Marca, "Marca angajatului, din foaia Angajați.", true, FelColoana.Numar, 12),
            new(Intretinere.Nume, "Numele persoanei în întreținere.", true, Latime: 20),
            new(Intretinere.Prenume, "Prenumele.", true, Latime: 20),
            new(Intretinere.Cnp, "CNP-ul, 13 cifre.", true, FelColoana.TextExact, 16),
            new(Intretinere.Ruda, "Copil, Soț / soție, Părinte sau Altă rudă.", true, Latime: 16, Lista: ListaRude),
            new(Intretinere.LaScoala, "Da, pentru un copil care merge la școală. Gol = Nu.", Fel: FelColoana.DaNu, Lista: ListaDaNu),
        ]);

    public static readonly FoaieModel FoaieVenituri = new("Venituri anterioare",
        "Opțional: veniturile din ultimele 6 luni dinaintea primei luni în program, de pe statele de plată vechi. Din ele se " +
        "calculează baza concediilor medicale și media pentru concediul de odihnă în primele luni. Un rând pentru fiecare angajat și lună.",
        [
            new(Venituri.Marca, "Marca angajatului, din foaia Angajați.", true, FelColoana.Numar, 10),
            new(Venituri.Luna, "Luna, ca ll.aaaa (ex. 08.2026). Doar luni dinaintea primei luni în program.", true, FelColoana.Luna, 10),
            new(Venituri.SalariulDeBaza, "Salariul de bază din luna aceea, în lei.", true, FelColoana.Numar, 14),
            new(Venituri.VenitulBrut, "Venitul brut din luna aceea, în lei.", true, FelColoana.Numar, 14),
            new(Venituri.ZileLucratoare, "Zilele lucrătoare ale lunii (ex. 21).", true, FelColoana.Numar, 12),
            new(Venituri.ZileLucrate, "Zilele lucrate efectiv, fără concedii.", true, FelColoana.Numar, 12),
            new(Venituri.ZileCo, "Zilele de concediu de odihnă. Gol = 0.", Fel: FelColoana.Numar, Latime: 12),
            new(Venituri.ZileCm, "Zilele de concediu medical plătite. Gol = 0.", Fel: FelColoana.Numar, Latime: 12),
        ]);

    public static readonly IReadOnlyList<FoaieModel> Foi = [FoaieFunctii, FoaieLocuri, FoaieAngajati, FoaieSporuri, FoaieIntretinere, FoaieVenituri];

    public static readonly IReadOnlyDictionary<FelContract, string> NumeFelContract = new Dictionary<FelContract, string>
    {
        [FelContract.ContractDeMunca] = "Contract de muncă",
        [FelContract.TimpPartial] = "Timp parțial",
        [FelContract.Garzi] = "Doar gărzi",
    };

    public static readonly IReadOnlyDictionary<RudaIntretinere, string> NumeRuda = new Dictionary<RudaIntretinere, string>
    {
        [RudaIntretinere.Copil] = "Copil",
        [RudaIntretinere.SotSotie] = "Soț / soție",
        [RudaIntretinere.Parinte] = "Părinte",
        [RudaIntretinere.Alta] = "Altă rudă",
    };

    public static readonly IReadOnlyDictionary<CategorieOug63, string> NumeOug63 = new Dictionary<CategorieOug63, string>
    {
        [CategorieOug63.Niciuna] = "Niciuna",
        [CategorieOug63.MediciPrimariSpecialisti] = "Medici primari și specialiști",
        [CategorieOug63.MediciRezidenti] = "Medici rezidenți",
        [CategorieOug63.BiologiChimistiBiochimisti] = "Biologi, chimiști, biochimiști",
        [CategorieOug63.AsistentiTehnicieni] = "Asistenți și tehnicieni",
        [CategorieOug63.AltPersonalMedical] = "Alt personal medical",
    };

    /// <summary>
    /// Cheia de comparare a unui text din Excel: fără diacritice (cu virgulă sau cu sedilă), fără „*”, litere mici,
    /// spațiile strânse. Așa „Funcția *”, „functia” și „FUNCŢIA” sunt aceeași coloană.
    /// </summary>
    public static string Cheie(string? text)
    {
        var d = (text ?? "").Replace('*', ' ').Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(d.Length);
        bool spatiu = false;
        foreach (char c in d)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }
            if (char.IsWhiteSpace(c))
            {
                spatiu = sb.Length > 0;
                continue;
            }
            if (spatiu)
            {
                sb.Append(' ');
                spatiu = false;
            }
            sb.Append(char.ToLowerInvariant(c));
        }
        return sb.ToString();
    }

    /// <summary>Fișierul model al unui spital: foile goale, cu listele de alegere din nomenclatoarele lui.</summary>
    public static byte[] Genereaza(SalariiDbContext db)
    {
        var liste = ListeSpital.Citeste(db);
        using var wb = new XLWorkbook();
        ScrieInstructiuni(wb.Worksheets.Add("Instrucțiuni"));
        var foi = Foi.ToDictionary(f => f, f => wb.Worksheets.Add(f.Nume));
        var wsListe = wb.Worksheets.Add("Liste");

        // Funcțiile și locurile de muncă pe care spitalul le are deja.
        var wsFunctii = foi[FoaieFunctii];
        int r = 2;
        foreach (var f in new ServiciuNomenclatoare(db).Functii())
        {
            wsFunctii.Cell(r, 1).Value = f.Denumire;
            wsFunctii.Cell(r, 2).Value = f.Conducere ? "Da" : "Nu";
            wsFunctii.Cell(r, 3).Value = f.StudiiSuperioare ? "Da" : "Nu";
            wsFunctii.Cell(r, 4).Value = NumeOug63[f.CategorieOug63];
            r++;
        }
        var wsLocuri = foi[FoaieLocuri];
        r = 2;
        foreach (var l in db.LocuriMunca.AsNoTracking().OrderBy(l => l.Ordine).ThenBy(l => l.Denumire).ToList())
        {
            wsLocuri.Cell(r, 1).Value = l.Denumire.Trim();
            wsLocuri.Cell(r, 2).Value = l.Ordine.Trim();
            r++;
        }

        // Listele de alegere: funcțiile și locurile din foile lor, restul în foaia ascunsă „Liste”.
        var intervale = new Dictionary<string, IXLRange>
        {
            [ListaFunctii] = wsFunctii.Range(2, 1, RanduriCuListe, 1),
            [ListaLocuri] = wsLocuri.Range(2, 1, RanduriCuListe, 1),
        };
        int col = 1;
        foreach (var (nume, valori) in liste.PentruModel())
        {
            wsListe.Cell(1, col).Value = nume;
            for (int i = 0; i < valori.Count; i++)
            {
                wsListe.Cell(i + 2, col).Value = valori[i];
            }
            if (valori.Count > 0)
            {
                intervale[nume] = wsListe.Range(2, col, valori.Count + 1, col);
            }
            col++;
        }
        wsListe.Hide();

        foreach (var (model, ws) in foi)
        {
            ScrieFoaie(ws, model, intervale);
        }
        wb.Worksheet(1).SetTabActive();

        using var flux = new MemoryStream();
        wb.SaveAs(flux);
        return flux.ToArray();
    }

    private static void ScrieFoaie(IXLWorksheet ws, FoaieModel model, Dictionary<string, IXLRange> intervale)
    {
        for (int i = 0; i < model.Coloane.Count; i++)
        {
            var c = model.Coloane[i];
            int col = i + 1;
            var cap = ws.Cell(1, col);
            cap.Value = c.Obligatorie ? c.Titlu + " *" : c.Titlu;
            cap.Style.Font.Bold = true;
            cap.Style.Fill.BackgroundColor = XLColor.FromHtml("#E8EEF4");
            cap.Style.Alignment.WrapText = true;
            ws.Column(col).Width = c.Latime;
            var date = ws.Range(2, col, RanduriCuListe, col);
            switch (c.Fel)
            {
                case FelColoana.TextExact:
                case FelColoana.Luna:
                    date.Style.NumberFormat.Format = "@";
                    break;
                case FelColoana.Data:
                    date.Style.NumberFormat.Format = "dd.mm.yyyy";
                    break;
            }
            if (c.Lista is { } lista && intervale.TryGetValue(lista, out var interval))
            {
                var dv = date.CreateDataValidation();
                dv.List(interval, true);
                dv.IgnoreBlanks = true;
                // Avertisment, nu oprire: o valoare scrisă altfel (ex. fără diacritice) se recunoaște la import.
                dv.ErrorStyle = XLErrorStyle.Warning;
                dv.ErrorTitle = "Valoare din afara listei";
                dv.ErrorMessage = $"Alegeți din listă ({lista}). La import se recunosc și valorile scrise fără diacritice.";
            }
        }
        ws.Row(1).Height = 32;
        ws.SheetView.FreezeRows(1);
    }

    private static void ScrieInstructiuni(IXLWorksheet ws)
    {
        string[] text =
        [
            "Modelul pentru importul angajaților în programul de salarizare",
            "",
            "1. Completați foile Funcții și Locuri de muncă (o dată fiecare funcție și fiecare loc de muncă).",
            "2. Completați foaia Angajați: un rând pentru fiecare contract în vigoare. Funcția, locul de muncă și celelalte liste se aleg din săgeata celulei.",
            "3. Opțional: Sporuri, Persoane în întreținere și Venituri anterioare (pentru concediile medicale din primele luni).",
            "4. Trimiteți fișierul completat. Programul arată întâi ce a găsit și ce trebuie corectat, rând cu rând, fără să scrie nimic.",
            "",
            "Coloanele cu * sunt obligatorii. Datele se scriu ca zz.ll.aaaa (ex. 15.03.2012), sumele în lei, fără „lei”.",
            "Nu schimbați numele foilor și titlurile coloanelor; ordinea coloanelor nu contează, iar coloanele în plus se ignoră.",
            "",
        ];
        for (int i = 0; i < text.Length; i++)
        {
            ws.Cell(i + 1, 1).Value = text[i];
        }
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 14;

        int r = text.Length + 1;
        string[] cap = ["Foaia", "Coloana", "Obligatorie", "Ce se scrie"];
        for (int i = 0; i < cap.Length; i++)
        {
            ws.Cell(r, i + 1).Value = cap[i];
        }
        ws.Range(r, 1, r, cap.Length).Style.Font.Bold = true;
        foreach (var f in Foi)
        {
            r++;
            ws.Cell(r, 1).Value = f.Nume;
            ws.Cell(r, 4).Value = f.Explicatie;
            ws.Range(r, 1, r, 4).Style.Font.Italic = true;
            foreach (var c in f.Coloane)
            {
                r++;
                ws.Cell(r, 1).Value = f.Nume;
                ws.Cell(r, 2).Value = c.Titlu;
                ws.Cell(r, 3).Value = c.Obligatorie ? "Da" : "";
                ws.Cell(r, 4).Value = c.Explicatie;
            }
        }
        ws.Column(1).Width = 24;
        ws.Column(2).Width = 30;
        ws.Column(3).Width = 12;
        ws.Column(4).Width = 110;
        ws.Column(4).Style.Alignment.WrapText = true;
    }
}

/// <summary>Listele spitalului din care se aleg valorile în model și după care se recunosc la import.</summary>
internal sealed class ListeSpital
{
    public required List<(string Nume, long Id)> Regimuri { get; init; }
    public required List<(string Nume, long Id)> Banci { get; init; }
    public required List<(string Nume, long Id)> Sindicate { get; init; }
    public required List<SporDto> Sporuri { get; init; }
    public required List<(string Nume, long Id)> Handicap { get; init; }

    public static ListeSpital Citeste(SalariiDbContext db) => new()
    {
        Regimuri = db.RegimuriLucru.AsNoTracking().OrderBy(r => r.Id).AsEnumerable().Select(r => (r.Descriere.Trim(), r.Id)).ToList(),
        Banci = db.Banci.AsNoTracking().OrderBy(b => b.Nume).AsEnumerable().Select(b => (b.Nume.Trim(), b.Id)).ToList(),
        Sindicate = db.Sindicate.AsNoTracking().OrderBy(s => s.Denumire).AsEnumerable().Select(s => (s.Denumire.Trim(), s.Id)).ToList(),
        Sporuri = new ServiciuNomenclatoare(db).Sporuri().Where(s => s.Fel != FelSpor.DinProgramulVechi).ToList(),
        Handicap = db.GradeHandicap.AsNoTracking().OrderBy(g => g.Id).AsEnumerable().Select(g => (g.Denumire.Trim(), g.Id)).ToList(),
    };

    public IEnumerable<(string Nume, List<string> Valori)> PentruModel()
    {
        yield return (ModelExcel.ListaDaNu, ["Da", "Nu"]);
        yield return (ModelExcel.ListaRegimuri, Regimuri.Select(x => x.Nume).ToList());
        yield return (ModelExcel.ListaFelContract, ModelExcel.NumeFelContract.Values.ToList());
        yield return (ModelExcel.ListaConditii, NomenclatoareAnaf.ConditiiMunca.Select(c => c.Denumire).ToList());
        yield return (ModelExcel.ListaBanci, Banci.Select(x => x.Nume).ToList());
        yield return (ModelExcel.ListaSindicate, Sindicate.Select(x => x.Nume).ToList());
        yield return (ModelExcel.ListaCase, NomenclatoareAnaf.CaseSanatate.Select(c => c.Denumire).ToList());
        yield return (ModelExcel.ListaHandicap, Handicap.Select(x => x.Nume).ToList());
        yield return (ModelExcel.ListaSporuri, Sporuri.Select(x => x.Denumire).ToList());
        yield return (ModelExcel.ListaRude, ModelExcel.NumeRuda.Values.ToList());
        yield return (ModelExcel.ListaOug63, ModelExcel.NumeOug63.Values.ToList());
    }
}
