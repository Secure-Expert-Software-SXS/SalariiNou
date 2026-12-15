using Microsoft.EntityFrameworkCore;
using Npgsql;
using Salarii.Date;

namespace Salarii.Catalog.Copii;

/// <summary>
/// Setările copiilor de siguranță: dosarul lor (COPII_DIR, de preferat pe alt disc sau alt calculator din rețeaua
/// spitalului), cheia lor (CHEIE_COPII; implicit „copii-de-siguranta.cheie” lângă cheile CNP), dosarul „bin” al
/// PostgreSQL (PG_BIN, dacă nu e găsit singur) și al doilea loc al cheilor (CHEI_REZERVA_DIR, <see cref="RezervaChei"/>).
/// </summary>
public sealed record OptiuniCopii(string? Dosar, string? CaleCheie, string? DosarPostgres, string? DosarRezervaChei = null, string? DosarCheiCnp = null)
{
    public static OptiuniCopii DinConfigurare(Func<string, string?> setare) => new(
        Gol(setare("COPII_DIR")),
        Gol(setare("CHEIE_COPII")) ?? (Gol(setare("CHEI_CNP_DIR")) is { } chei ? Path.Combine(chei, CheieCopii.NumeFisier) : null),
        Gol(setare("PG_BIN")),
        Gol(setare("CHEI_REZERVA_DIR")),
        Gol(setare("CHEI_CNP_DIR")));

    public RezervaChei Rezerva => new(DosarRezervaChei, DosarCheiCnp, CaleCheie);

    private static string? Gol(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}

/// <param name="ProblemeRezervaChei">Ce nu e în ordine cu al doilea loc al cheilor (gol = cheile sunt și acolo).</param>
public sealed record RezultatCopie(string Fisier, long Octeti, List<BazaCopie> Baze, string CaleCheie, bool CheieNoua, List<CopieGasita> Sterse,
    List<string> ProblemeRezervaChei);

/// <summary>
/// Copiile de siguranță ale tuturor bazelor programului (catalogul și bazele spitalelor), într-un singur fișier criptat
/// pe noapte, și refacerea din ele. Datele nu ajung niciodată necriptate pe disc: exportul trece din pg_dump direct prin
/// criptare în fișier, iar la refacere din fișier prin decriptare direct în pg_restore. Cheile CNP nu sunt în copie
/// (se păstrează separat); bazele conțin CNP-urile tot criptate.
/// </summary>
public sealed class ServiciuCopii(CatalogDbContext catalog, OptiuniSalarii optiuni, OptiuniCopii copii, IFurnizorCheiCnp cheiCnp)
{
    private const string SufixRefacere = CodSpital.SufixRezervat;

    /// <summary>Bazele de acum, mutate deoparte cât le iau locul cele refăcute.</summary>
    private const string SufixDeDinainte = CodSpital.SufixRezervat + "_vechi";

    public string Dosar(string? dosar) => dosar ?? copii.Dosar
        ?? throw new CopieException("Nu e ales dosarul copiilor de siguranță: treceți COPII_DIR în setări sau dați --dosar.");

    private string CaleCheie => copii.CaleCheie
        ?? throw new CopieException("Nu știu unde e cheia copiilor de siguranță: treceți CHEIE_COPII (sau CHEI_CNP_DIR) în setări.");

    /// <summary>
    /// Copia tuturor bazelor, verificată după scriere; apoi se șterg copiile vechi (vezi <see cref="PastrareCopii"/>).
    /// Încercarea, reușită sau nu, se trece în jurnalul copiilor din catalog.
    /// </summary>
    public RezultatCopie FaCopie(string? dosar, string versiuneProgram, DateTime? acum = null)
    {
        try
        {
            var r = FaCopieFaraJurnal(dosar, versiuneProgram, acum);
            Noteaza(FelCopie.Copie, true, r.Fisier, r.Octeti, null, versiuneProgram);
            return r;
        }
        catch (Exception e)
        {
            Noteaza(FelCopie.Copie, false, null, null, e.Message, versiuneProgram);
            throw;
        }
    }

    /// <summary>
    /// Proba de refacere: copia verificată, refăcută în baze separate (inclusiv citirea CNP-urilor cu cheile de pe server)
    /// și ștearsă; trecută în jurnalul copiilor.
    /// </summary>
    public (ContinutCopie Continut, List<string> Mesaje) Proba(string fisier, string versiuneProgram)
    {
        try
        {
            var continut = Verifica(fisier);
            var mesaje = RefaceFaraJurnal(fisier, null, proba: true);
            Noteaza(FelCopie.Proba, true, fisier, new FileInfo(fisier).Length, null, versiuneProgram);
            return (continut, mesaje);
        }
        catch (Exception e)
        {
            Noteaza(FelCopie.Proba, false, fisier, null, e.Message, versiuneProgram);
            throw;
        }
    }

    /// <summary>Starea copiilor, din jurnalul din catalog (avertismentele: <see cref="RegulileCopiilor"/>).</summary>
    public async Task<StareCopii> StareAsync(DateTimeOffset acum, CancellationToken ct = default)
    {
        // Ajung ultimele luni (două evenimente pe zi): ultima copie, ultima probă și prima copie pentru regula probei.
        var evenimente = await catalog.JurnalCopii.AsNoTracking().OrderByDescending(e => e.Data).Take(400).ToListAsync(ct);
        // Cheile în al doilea loc contează doar unde copiile le face programul (la spital); în cloud, seiful de chei.
        var problemeChei = copii.Dosar is not null ? copii.Rezerva.Verifica() : [];
        return RegulileCopiilor.Stare(copii.Dosar is not null, evenimente, acum, problemeChei);
    }

    // Jurnalul nu are voie să strice copia: dacă nu se poate scrie (catalogul nu răspunde sau e încă la o versiune
    // veche, înaintea lui „migreaza”), rămâne jurnalul din dosarul copiilor și codul de ieșire al consolei.
    private void Noteaza(FelCopie fel, bool reusita, string? fisier, long? octeti, string? mesaj, string versiune)
    {
        try
        {
            catalog.ChangeTracker.Clear();
            catalog.JurnalCopii.Add(new EvenimentCopie
            {
                Data = DateTimeOffset.UtcNow,
                Fel = fel,
                Reusita = reusita,
                Fisier = fisier is null ? null : Path.GetFileName(fisier),
                Octeti = octeti,
                Mesaj = mesaj is { Length: > 1000 } ? mesaj[..1000] : mesaj,
                Versiune = versiune,
            });
            catalog.SaveChanges();
        }
        catch (Exception e) when (e is NpgsqlException or DbUpdateException or InvalidOperationException)
        {
            catalog.ChangeTracker.Clear();
        }
    }

    private RezultatCopie FaCopieFaraJurnal(string? dosar, string versiuneProgram, DateTime? acum)
    {
        var tinta = Dosar(dosar);
        var momentul = acum ?? DateTime.Now;
        var cheie = CheieCopii.CitesteSauCreeaza(CaleCheie, ExistaCopii(tinta), copii.Rezerva.CaleInRezerva(Path.GetFileName(CaleCheie)),
            out bool cheieNoua);
        // Înainte de copie: o cheie nouă ajunge imediat și în al doilea loc (o copie fără cheia ei nu valorează nimic).
        var problemeChei = copii.Rezerva.Salveaza();
        var unelte = UneltePostgres.Pregateste(copii.DosarPostgres, optiuni.ConexiuneServer);
        var baze = BazeleProgramului();

        Directory.CreateDirectory(tinta);
        var fisier = Path.Combine(tinta, CopieGasita.NumeFisier(momentul));
        if (File.Exists(fisier))
        {
            throw new CopieException($"Există deja copia {Path.GetFileName(fisier)}; încercați din nou peste o secundă.");
        }
        // Se scrie sub alt nume și se redenumește doar la sfârșit: o copie întreruptă nu arată niciodată ca una bună.
        var partial = fisier + ".partial";
        try
        {
            using (var f = new FileStream(partial, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 16))
            using (var criptat = new FluxCriptare(f, cheie))
            {
                var scriitor = new ScriitorCopie(criptat);
                scriitor.ScrieContinut(new ContinutCopie(new DateTimeOffset(momentul), versiuneProgram, baze));
                foreach (var b in baze)
                {
                    scriitor.ScrieBaza(b.Baza, s => unelte.Exporta(b.Baza, s));
                }
                scriitor.Incheie();
            }
            File.Move(partial, fisier);
        }
        catch
        {
            File.Delete(partial);
            throw;
        }

        Verifica(fisier, unelte, cheie);
        var sterse = PastrareCopii.DeSters(CopieGasita.DinDosar(tinta), momentul);
        foreach (var c in sterse)
        {
            File.Delete(c.Fisier);
        }
        return new RezultatCopie(fisier, new FileInfo(fisier).Length, baze, CaleCheie, cheieNoua, sterse, problemeChei);
    }

    /// <summary>
    /// În dosar sunt deja copii: atunci o cheie a copiilor lipsă nu se înlocuiește cu una nouă, fiindcă acele copii nu s-ar
    /// mai putea citi (pe un server refăcut, dosarul copiilor de pe NAS le are pe cele vechi).
    /// </summary>
    private static bool ExistaCopii(string dosar) => Directory.Exists(dosar) && CopieGasita.DinDosar(dosar).Count > 0;

    /// <summary>Citește toată copia (orice octet schimbat se descoperă) și verifică fiecare export cu pg_restore.</summary>
    public ContinutCopie Verifica(string fisier) =>
        Verifica(fisier, UneltePostgres.Pregateste(copii.DosarPostgres, optiuni.ConexiuneServer), CheieCopii.Citeste(CaleCheie));

    private static ContinutCopie Verifica(string fisier, UneltePostgres unelte, byte[] cheie)
    {
        using var citire = Deschide(fisier, cheie, out var cititor);
        var gasite = new List<string>();
        while (cititor.Urmatoarea() is var (baza, date))
        {
            unelte.VerificaExport(date);
            gasite.Add(baza);
        }
        if (!gasite.SequenceEqual(cititor.Continut.Baze.Select(b => b.Baza)))
        {
            throw new CopieException("Copia e incompletă: nu conține toate bazele din lista ei.");
        }
        return cititor.Continut;
    }

    /// <summary>Doar lista din copie (data, versiunea, bazele), fără să citească tot fișierul.</summary>
    public ContinutCopie Continut(string fisier)
    {
        using var citire = Deschide(fisier, CheieCopii.Citeste(CaleCheie), out var cititor);
        return cititor.Continut;
    }

    private static FluxDecriptare Deschide(string fisier, byte[] cheie, out CititorCopie cititor)
    {
        if (!File.Exists(fisier))
        {
            throw new CopieException($"Nu găsesc copia {fisier}.");
        }
        var flux = new FluxDecriptare(new FileStream(fisier, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16), cheie);
        try
        {
            cititor = new CititorCopie(flux);
            return flux;
        }
        catch
        {
            flux.Dispose();
            throw;
        }
    }

    /// <summary>
    /// Reface din copie toate bazele (sau doar a unui spital). Întâi fiecare bază se reface sub alt nume și se verifică
    /// (inclusiv că cheia CNP de pe server citește CNP-urile din ea); abia după ce toate au reușit, bazele de acum sunt
    /// înlocuite. Dacă ceva nu merge, bazele de acum rămân neatinse. Cu <paramref name="proba"/>, bazele refăcute se
    /// șterg la sfârșit, fără să înlocuiască nimic: dovada că din copie se poate reface tot.
    /// </summary>
    public List<string> Reface(string fisier, string? codSpital, bool proba = false)
    {
        if (proba)
        {
            return RefaceFaraJurnal(fisier, codSpital, proba: true);
        }
        string versiune = VersiuneProgram.Citeste();
        try
        {
            var mesaje = RefaceFaraJurnal(fisier, codSpital, proba: false);
            // Se trece în catalogul refăcut (sau în cel de acum, dacă s-a refăcut doar un spital).
            Noteaza(FelCopie.Refacere, true, fisier, null, codSpital is null ? "toate bazele" : $"spitalul {codSpital}", versiune);
            return mesaje;
        }
        catch (Exception e)
        {
            Noteaza(FelCopie.Refacere, false, fisier, null, e.Message, versiune);
            throw;
        }
    }

    private List<string> RefaceFaraJurnal(string fisier, string? codSpital, bool proba)
    {
        var cheie = CheieCopii.Citeste(CaleCheie);
        var unelte = UneltePostgres.Pregateste(copii.DosarPostgres, optiuni.ConexiuneServer);
        var mesaje = new List<string>();

        List<BazaCopie> alese;
        var refacute = new List<BazaCopie>();
        try
        {
            using (var citire = Deschide(fisier, cheie, out var cititor))
            {
                var continut = cititor.Continut;
                alese = codSpital is null
                    ? continut.Baze
                    : continut.Baze.Where(b => b.CodSpital == codSpital).ToList();
                if (alese.Count == 0)
                {
                    throw new CopieException($"Copia din {continut.Data:dd.MM.yyyy HH:mm} nu conține spitalul „{codSpital}”.");
                }
                // Cheile CNP nu sunt în copie: fără ele, datele refăcute ale unui spital nu s-ar putea folosi.
                var faraCheie = alese.Where(b => b.CodSpital is { } cod && !cheiCnp.Exista(cod)).Select(b => b.CodSpital).ToList();
                if (faraCheie.Count > 0)
                {
                    throw new CopieException($"Lipsește cheia CNP pentru: {string.Join(", ", faraCheie)}. Puneți întâi cheile de pe stick " +
                        "în dosarul cheilor; nu am schimbat nimic.");
                }

                while (cititor.Urmatoarea() is var (baza, date))
                {
                    var b = alese.FirstOrDefault(x => x.Baza == baza);
                    if (b is null)
                    {
                        continue;
                    }
                    var temporara = baza + SufixRefacere;
                    ExecutaSql($"drop database if exists {Nume(temporara)} with (force)");
                    ExecutaSql($"create database {Nume(temporara)} template template0");
                    refacute.Add(b);
                    unelte.Reface(temporara, date);
                    VerificaRefacuta(b, temporara);
                }
                if (refacute.Count != alese.Count)
                {
                    throw new CopieException("Copia e incompletă: nu conține toate bazele din lista ei.");
                }
                mesaje.Add($"Copia din {continut.Data:dd.MM.yyyy HH:mm} (programul {continut.Program}) a fost citită și verificată.");
            }
        }
        catch
        {
            StergeTemporare(refacute);
            throw;
        }

        if (proba)
        {
            StergeTemporare(refacute);
            mesaje.Add($"Proba a reușit: toate cele {alese.Count} baze s-au refăcut din copie, iar cheile CNP de pe server citesc " +
                "CNP-urile din ele. Bazele de probă au fost șterse; datele de acum nu au fost atinse.");
            return mesaje;
        }

        // Toate s-au refăcut: abia acum se înlocuiesc bazele de acum, totul sau nimic (auditul, R11). Întâi bazele de acum se
        // mută deoparte (redenumite), apoi cele refăcute le iau locul; la o greșeală, totul se pune la loc. Cele de dinainte se
        // șterg doar după ce toate au fost înlocuite.
        Inlocuieste(alese, refacute);
        foreach (var b in alese)
        {
            mesaje.Add(b.CodSpital is null ? $"Catalogul (conturile și lista spitalelor) a fost refăcut: {b.Baza}." : $"Spitalul „{b.CodSpital}” a fost refăcut: {b.Baza}.");
        }
        if (codSpital is null)
        {
            var dinCopie = alese.Select(b => b.Baza).ToHashSet();
            foreach (var ramasa in BazeleProgramului().Where(b => !dinCopie.Contains(b.Baza)))
            {
                mesaje.Add($"Baza {ramasa.Baza} nu era în copie și a rămas cum era.");
            }
        }
        return mesaje;
    }

    private void Inlocuieste(List<BazaCopie> alese, List<BazaCopie> refacute)
    {
        NpgsqlConnection.ClearAllPools();
        var existente = NumeleBazelor();
        var mutate = new List<BazaCopie>();
        var puse = new List<BazaCopie>();
        try
        {
            foreach (var b in alese.Where(b => existente.Contains(b.Baza)))
            {
                ExecutaSql($"drop database if exists {Nume(b.Baza + SufixDeDinainte)} with (force)");
                InchideConexiunile(b.Baza);
                ExecutaSql($"alter database {Nume(b.Baza)} rename to {Nume(b.Baza + SufixDeDinainte)}");
                mutate.Add(b);
            }
            foreach (var b in alese)
            {
                ExecutaSql($"alter database {Nume(b.Baza + SufixRefacere)} rename to {Nume(b.Baza)}");
                puse.Add(b);
            }
        }
        catch (Exception e)
        {
            var nepuse = new List<string>();
            foreach (var b in puse)
            {
                try { InchideConexiunile(b.Baza); ExecutaSql($"alter database {Nume(b.Baza)} rename to {Nume(b.Baza + SufixRefacere)}"); }
                catch (Exception) { nepuse.Add(b.Baza); }
            }
            foreach (var b in mutate)
            {
                try { ExecutaSql($"alter database {Nume(b.Baza + SufixDeDinainte)} rename to {Nume(b.Baza)}"); }
                catch (Exception) { nepuse.Add(b.Baza); }
            }
            if (nepuse.Count > 0)
            {
                throw new CopieException($"Refacerea s-a oprit la înlocuirea bazelor ({e.Message}), iar bazele de dinainte nu s-au putut pune " +
                    $"toate la loc: {string.Join(", ", nepuse)}. Datele de dinainte sunt în bazele „…{SufixDeDinainte}” de pe server; nu " +
                    "porniți programul și sunați firma care întreține programul.", e);
            }
            StergeTemporare(refacute);
            throw new CopieException($"Refacerea s-a oprit la înlocuirea bazelor ({e.Message}). Bazele de dinainte au fost puse la loc: " +
                "datele au rămas cum erau.", e);
        }
        foreach (var b in mutate)
        {
            ExecutaSql($"drop database if exists {Nume(b.Baza + SufixDeDinainte)} with (force)");
        }
    }

    private HashSet<string> NumeleBazelor()
    {
        var nume = new HashSet<string>();
        using var c = new NpgsqlConnection(ConexiuneBaza.PentruBaza(optiuni.ConexiuneServer, "postgres"));
        c.Open();
        using var cmd = new NpgsqlCommand("select datname from pg_database", c);
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            nume.Add(r.GetString(0));
        }
        return nume;
    }

    /// <summary>O bază nu se poate redenumi cât are conexiuni deschise (programul ar trebui să fie oprit; consola le închide).</summary>
    private void InchideConexiunile(string baza)
    {
        using var c = new NpgsqlConnection(ConexiuneBaza.PentruBaza(optiuni.ConexiuneServer, "postgres"));
        c.Open();
        using var cmd = new NpgsqlCommand("select pg_terminate_backend(pid) from pg_stat_activity where datname = @b and pid <> pg_backend_pid()", c);
        cmd.Parameters.AddWithValue("b", baza);
        cmd.ExecuteNonQuery();
    }

    private void StergeTemporare(IEnumerable<BazaCopie> refacute)
    {
        NpgsqlConnection.ClearAllPools();
        foreach (var b in refacute)
        {
            ExecutaSql($"drop database if exists {Nume(b.Baza + SufixRefacere)} with (force)");
        }
    }

    /// <summary>
    /// O bază refăcută se poate folosi: catalogul are lista spitalelor, iar la un spital cheia CNP de pe server
    /// decriptează un CNP din baza refăcută (altfel cheia nu e a acestor date).
    /// </summary>
    private void VerificaRefacuta(BazaCopie b, string temporara)
    {
        var conexiune = ConexiuneBaza.PentruBaza(optiuni.ConexiuneServer, temporara);
        if (b.CodSpital is null)
        {
            using var c = new NpgsqlConnection(conexiune);
            c.Open();
            using var cmd = new NpgsqlCommand("select count(*) from spitale", c);
            cmd.ExecuteScalar();
            return;
        }
        using var db = new SalariiDbContext(ConexiuneBaza.Optiuni(conexiune));
        var cnp = db.Persoane.Where(p => p.CnpCriptat.Length > 28).Select(p => p.CnpCriptat).FirstOrDefault();
        if (cnp is not null)
        {
            try
            {
                cheiCnp.Pentru(b.CodSpital).Decripteaza(cnp);
            }
            catch (CheieCnpException e)
            {
                throw new CopieException($"Cheia CNP a spitalului „{b.CodSpital}” de pe server nu citește CNP-urile din copie: nu e cheia " +
                    "acestor date. Puneți cheia potrivită de pe stick; nu am schimbat nimic.", e);
            }
        }
    }

    /// <summary>Catalogul și bazele tuturor spitalelor din catalog care există pe server (și cele dezactivate).</summary>
    private List<BazaCopie> BazeleProgramului()
    {
        var existente = new HashSet<string>();
        using (var c = new NpgsqlConnection(ConexiuneBaza.PentruBaza(optiuni.ConexiuneServer, "postgres")))
        {
            c.Open();
            using var cmd = new NpgsqlCommand("select datname from pg_database", c);
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                existente.Add(r.GetString(0));
            }
        }
        if (!existente.Contains(optiuni.BazaCatalog))
        {
            throw new CopieException($"Nu există catalogul programului ({optiuni.BazaCatalog}) pe server.");
        }
        var baze = new List<BazaCopie> { new(optiuni.BazaCatalog, null) };
        baze.AddRange(catalog.Spitale.OrderBy(s => s.Cod).AsEnumerable()
            .Where(s => existente.Contains(s.NumeBazaDate))
            .Select(s => new BazaCopie(s.NumeBazaDate, s.Cod)));
        return baze;
    }

    private void ExecutaSql(string sql)
    {
        using var c = new NpgsqlConnection(ConexiuneBaza.PentruBaza(optiuni.ConexiuneServer, "postgres"));
        c.Open();
        using var cmd = new NpgsqlCommand(sql, c);
        cmd.ExecuteNonQuery();
    }

    private static string Nume(string baza) => "\"" + baza.Replace("\"", "\"\"") + "\"";
}
