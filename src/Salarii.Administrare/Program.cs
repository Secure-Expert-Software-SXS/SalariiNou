using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Salarii.Catalog;
using Salarii.Catalog.Copii;
using Salarii.Date;
using Salarii.Domeniu;
using Salarii.Import;
using Salarii.Servicii.Exersare;

// Consola de administrare, până când modulul de administrare din interfață e gata (etapa 4b). Aceleași operații ca
// acolo, prin același cod (ServiciuSpitale):
//
//   dotnet run --project src/Salarii.Administrare -- spitale
//   dotnet run --project src/Salarii.Administrare -- spital-nou --cod <cod> --nume "<nume>" [--cui <cui>] [--adresa "<adresa>"]
//   dotnet run --project src/Salarii.Administrare -- sablon --spital <cod>
//   dotnet run --project src/Salarii.Administrare -- super-admin --email <email> --nume "<nume complet>"
//   dotnet run --project src/Salarii.Administrare -- utilizator --spital <cod> --email <email> --nume "<nume complet>" --rol <rol>
//   dotnet run --project src/Salarii.Administrare -- parola --email <email>
//   dotnet run --project src/Salarii.Administrare -- import --spital <cod> [--reface]
//   dotnet run --project src/Salarii.Administrare -- migreaza
//   dotnet run --project src/Salarii.Administrare -- exersare [--cod <cod>] [--nume "<nume>"]
//   dotnet run --project src/Salarii.Administrare -- copie [--dosar <dosar>]
//   dotnet run --project src/Salarii.Administrare -- copii [--dosar <dosar>]
//   dotnet run --project src/Salarii.Administrare -- verifica-copie (--fisier <fisier> | --ultima) [--complet]
//   dotnet run --project src/Salarii.Administrare -- reface --fisier <fisier> [--spital <cod>] [--da]
//   dotnet run --project src/Salarii.Administrare -- migrare-postgres [--da]
//   dotnet run --project src/Salarii.Administrare -- copiaza-pe-server --setari <fisier> [--inlocuieste] [--da]
//
// Configurarea: DB_CONEXIUNE, CHEI_CNP_DIR (și DATA_DIR pentru import), din mediu sau din .env.local.
// Nu afișează date personale, parole sau chei.

Console.OutputEncoding = Encoding.UTF8;
if (args.Length == 0 || args[0] is "-h" or "--help" or "ajutor")
{
    Console.WriteLine("""
        Comenzi:
          spitale                                              lista spitalelor
          spital-nou --cod <cod> --nume "<nume>" [--cui ...] [--adresa "..."]
                                                               creează baza spitalului și cheia lui CNP
          sablon --spital <cod>                                configurează un spital nou din șablonul național
          conturi [--spital <cod>]                             conturile (fără parole); fără spital: toate
          super-admin --email <email> --nume "<nume complet>"  creează contul de super-admin (parola se tastează)
          utilizator --spital <cod> --email <email> --nume "<nume complet>" --rol <rol>
                                                               creează un cont al spitalului (parola se tastează); rolurile:
                                                               AdministratorSpital, Salarizare, Contabilitate, Consultare
          parola --email <email>                               parolă nouă pentru un cont existent (se tastează); deblochează
                                                               contul și închide sesiunile lui deschise
          import --spital <cod> [--reface [--da]]              importă datele din programul vechi (DATA_DIR); --reface
                                                               șterge întâi baza (cere confirmare, fără --da)
          migreaza                                             aduce la zi catalogul și bazele tuturor spitalelor
          exersare [--cod <cod>] [--nume "<nume>"]             spitalul de exersare pentru testul cu un om de la salarizare
                                                               (date inventate; implicit codul „exersare”)
          copie [--dosar <dosar>]                              copia de siguranță a tuturor bazelor (criptată, verificată);
                                                               șterge copiile vechi (păstrează 30 de zile + una pe lună, un an)
          copii [--dosar <dosar>]                              lista copiilor de siguranță
          verifica-copie (--fisier <fisier> | --ultima) [--complet]
                                                               citește toată copia (sau cea mai nouă din COPII_DIR) și verifică
                                                               fiecare bază din ea; cu --complet o și reface, de probă, în baze
                                                               separate (cu cheile CNP), apoi le șterge: datele de acum nu se ating
          reface --fisier <fisier> [--spital <cod>] [--da]     reface bazele din copie (toate sau doar a unui spital);
                                                               bazele de acum se înlocuiesc doar dacă refacerea a reușit
          migrare-postgres [--da]                              ca butonul „Migrare Postgre”: copiază toate bazele de pe serverul
                                                               principal pe PostgreSQL-ul din DB_CONEXIUNE_POSTGRES (le înlocuiește
                                                               pe cele de acolo) și le verifică
          copiaza-pe-server --setari <fisier> [--inlocuieste] [--da]
                                                               copiază catalogul și bazele tuturor spitalelor pe serverul
                                                               din fișierul de setări dat (ex. Supabase), unu la unu, și le
                                                               verifică; serverul de acum doar se citește
        """);
    return 0;
}

var servicii = new ServiceCollection();
servicii.AddLogging();
servicii.AddSingleton<IUtilizatorAudit>(new UtilizatorAuditFix($"consola ({Environment.UserName})"));
servicii.AdaugaCatalog(_ => ConfigurareLocala.Valoare);
await using var radacina = servicii.BuildServiceProvider();
await using var scope = radacina.CreateAsyncScope();
var spitale = scope.ServiceProvider.GetRequiredService<ServiciuSpitale>();

try
{
    switch (args[0])
    {
        case "spitale":
            spitale.PregatesteCatalog();
            var lista = scope.ServiceProvider.GetRequiredService<CatalogDbContext>().Spitale.OrderBy(s => s.Cod).ToList();
            if (lista.Count == 0)
            {
                Console.WriteLine("Nu există încă niciun spital. Creează unul cu: spital-nou --cod <cod> --nume \"<nume>\"");
            }
            foreach (var s in lista)
            {
                Console.WriteLine($"{s.Cod,-20} {(s.Activ ? "activ" : "dezactivat"),-11} {s.Nume}  (baza {s.NumeBazaDate})");
            }
            return 0;

        case "conturi":
        {
            var catalog = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
            var cod = Optiune("--spital");
            long? spitalId = cod is null ? null : spitale.Gaseste(cod).Id;
            var coduri = catalog.Spitale.ToDictionary(s => s.Id, s => s.Cod);
            var conturi = scope.ServiceProvider.GetRequiredService<UserManager<Utilizator>>();
            var gasite = catalog.Users.Where(u => spitalId == null || u.SpitalId == spitalId).OrderBy(u => u.SpitalId).ThenBy(u => u.Email).ToList();
            if (gasite.Count == 0)
            {
                Console.WriteLine("Nu există niciun cont.");
            }
            foreach (var u in gasite)
            {
                var roluri = string.Join(", ", await conturi.GetRolesAsync(u));
                bool blocat = u.LockoutEnd is { } sf && sf > DateTimeOffset.UtcNow;
                string spital = u.SpitalId is { } id ? coduri.GetValueOrDefault(id, "?") : "(toate)";
                Console.WriteLine($"{spital,-12} {u.Email,-36} {roluri,-20} {(blocat ? "blocat" : "activ")}");
            }
            return 0;
        }

        case "spital-nou":
        {
            spitale.PregatesteCatalog();
            var s = spitale.Creeaza(new SpitalNou(Necesar("--cod"), Necesar("--nume"), Optiune("--cui") ?? "", Optiune("--adresa") ?? ""));
            Console.WriteLine($"Spitalul „{s.Nume}” a fost creat: codul {s.Cod}, baza de date {s.NumeBazaDate}, cheia CNP {s.Cod}.cheie.");
            Console.WriteLine("Pasul următor: „sablon --spital <cod>” (spital nou) sau „import --spital <cod>” (date din programul vechi).");
            Console.WriteLine("Important: fă o copie a fișierului-cheie pe un suport separat, ținut în siguranță. Fără cheie, CNP-urile nu se mai pot citi.");
            return 0;
        }

        case "super-admin":
        {
            spitale.PregatesteCatalog();
            var email = Necesar("--email");
            var parola = CitesteParola("Parola (min. 12 caractere): ");
            if (CitesteParola("Repetă parola: ") != parola)
            {
                Console.Error.WriteLine("Parolele nu coincid. Nu am creat contul.");
                return 1;
            }
            var conturi = scope.ServiceProvider.GetRequiredService<UserManager<Utilizator>>();
            await conturi.CreeazaContAsync(email, Necesar("--nume"), parola, Roluri.SuperAdmin, null);
            Console.WriteLine($"Contul de super-admin {email} a fost creat.");
            return 0;
        }

        case "utilizator":
        {
            var s = spitale.Gaseste(Necesar("--spital"));
            var email = Necesar("--email");
            var rol = Necesar("--rol");
            if (rol == Roluri.SuperAdmin)
            {
                throw new CerereInvalidaException("Contul de super-admin se creează cu comanda „super-admin”.");
            }
            var parola = CitesteParola("Parola (min. 12 caractere): ");
            if (CitesteParola("Repetă parola: ") != parola)
            {
                Console.Error.WriteLine("Parolele nu coincid. Nu am creat contul.");
                return 1;
            }
            var conturi = scope.ServiceProvider.GetRequiredService<UserManager<Utilizator>>();
            await conturi.CreeazaContAsync(email, Necesar("--nume"), parola, rol, s);
            Console.WriteLine($"Contul {email} ({rol}) a fost creat în spitalul „{s.Nume}”.");
            return 0;
        }

        case "parola":
        {
            spitale.PregatesteCatalog();
            var email = Necesar("--email");
            var parola = CitesteParola("Parola nouă (min. 12 caractere): ");
            if (CitesteParola("Repetă parola: ") != parola)
            {
                Console.Error.WriteLine("Parolele nu coincid. Parola nu s-a schimbat.");
                return 1;
            }
            var conturi = scope.ServiceProvider.GetRequiredService<UserManager<Utilizator>>();
            bool eraBlocat = await conturi.PuneParolaAsync(email, parola);
            Console.WriteLine($"Parola contului {email.Trim()} a fost schimbată{(eraBlocat ? ", iar contul a fost deblocat" : "")}.");
            Console.WriteLine("Sesiunile deschise ale contului se închid; intrați din nou cu parola nouă.");
            return 0;
        }

        case "sablon":
        {
            var s = spitale.Gaseste(Necesar("--spital"));
            spitale.AplicaSablonNational(s, $"consola ({Environment.UserName})");
            Console.WriteLine($"Spitalul „{s.Nume}” a fost configurat din șablonul național (parametri legali, nomenclatoare, calendar).");
            return 0;
        }

        case "import":
            return Importa(spitale.Gaseste(Necesar("--spital")), args.Contains("--reface"));

        case "exersare":
        {
            spitale.PregatesteCatalog();
            var s = spitale.Creeaza(new SpitalNou(Optiune("--cod") ?? "exersare", Optiune("--nume") ?? "Spitalul de exersare",
                "11223342", "Str. Exersării nr. 1, Iași"));
            spitale.AplicaSablonNational(s, $"consola ({Environment.UserName})");
            int angajati;
            using (var db = spitale.DeschideBaza(s, $"consola ({Environment.UserName})"))
            {
                angajati = SpitalExersare.Completeaza(db, spitale.ProtectieCnp(s));
            }
            Console.WriteLine($"Spitalul de exersare „{s.Nume}” (codul {s.Cod}) e gata: {angajati} de angajați inventați, luna de lucru " +
                $"{SpitalExersare.Luna:MM.yyyy} începută.");
            Console.WriteLine("Pasul următor: din administrare (fișa spitalului, Conturi) faceți contul celui care testează, cu rolul Salarizare;");
            Console.WriteLine("parola provizorie apare o singură dată. Ghidul testului: docs/18-test-cu-utilizator.md.");
            return 0;
        }

        case "migreaza":
            foreach (var linie in spitale.MigreazaToate())
            {
                Console.WriteLine(linie);
            }
            Console.WriteLine("Catalogul și bazele spitalelor (și ale celor dezactivate) sunt la zi.");
            // Cheile: a fiecărui spital deschide CNP-urile din baza lui; toate sunt și în al doilea loc (auditul, C5 și R13).
            // Doar avertismente: o actualizare nu se oprește pentru ele, dar omul de IT le vede.
            var catalogMigrare = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
            foreach (var s in catalogMigrare.Spitale.Where(s => s.Activ && s.DataStergere == null).OrderBy(s => s.Cod).ToList())
            {
                if (spitale.ProblemaCheieCnp(s) is { } problemaCheie)
                {
                    Avertizeaza($"{s.Cod}: {problemaCheie}");
                }
            }
            var optiuniCopii = scope.ServiceProvider.GetRequiredService<OptiuniCopii>();
            if (optiuniCopii.Dosar is not null)
            {
                foreach (var p in optiuniCopii.Rezerva.Salveaza())
                {
                    Avertizeaza(p);
                }
            }
            return 0;

        case "copie":
            return FaCopie();

        case "copii":
        {
            var copii = scope.ServiceProvider.GetRequiredService<ServiciuCopii>();
            var dosar = copii.Dosar(Optiune("--dosar"));
            var gasite = CopieGasita.DinDosar(dosar);
            Console.WriteLine(gasite.Count == 0 ? $"Nu există copii în {dosar}." : $"Copiile din {dosar} (cea mai nouă prima):");
            foreach (var c in gasite)
            {
                Console.WriteLine($"  {c.Data:dd.MM.yyyy HH:mm}  {Marime(c.Octeti),10}  {Path.GetFileName(c.Fisier)}");
            }
            return 0;
        }

        case "verifica-copie":
            return VerificaCopie();

        case "reface":
        {
            var copii = scope.ServiceProvider.GetRequiredService<ServiciuCopii>();
            var fisier = Necesar("--fisier");
            var cod = Optiune("--spital");
            var continut = copii.Continut(fisier);
            Console.WriteLine($"Copia din {continut.Data:dd.MM.yyyy HH:mm} (programul {continut.Program}).");
            Console.WriteLine(cod is null
                ? "Se refac TOATE bazele programului (conturile, lista spitalelor și datele fiecărui spital) cum erau atunci."
                : $"Se refac datele spitalului „{cod}” cum erau atunci.");
            Console.WriteLine("Tot ce s-a lucrat după momentul copiei se pierde. Programul trebuie să fie oprit cât durează refacerea.");
            if (!args.Contains("--da"))
            {
                Console.Write("Scrieți REFAC ca să confirmați: ");
                if (Console.ReadLine()?.Trim() != "REFAC")
                {
                    Console.WriteLine("Nu am schimbat nimic.");
                    return 1;
                }
            }
            foreach (var linie in copii.Reface(fisier, cod))
            {
                Console.WriteLine(linie);
            }
            Console.WriteLine("Refacerea s-a încheiat. Dacă programul a fost actualizat între timp, rulați și „migreaza”.");
            return 0;
        }

        case "migrare-postgres":
        {
            var migrare = scope.ServiceProvider.GetRequiredService<ServiciuMigrarePostgres>();
            var stare = migrare.Stare();
            if (stare.Problema is not null)
            {
                throw new CerereInvalidaException(stare.Problema);
            }
            Console.WriteLine($"Copiez pe {stare.Server} (bazele de acolo se înlocuiesc):");
            foreach (var b in stare.Baze)
            {
                Console.WriteLine($"  {b.Baza}{(b.ExistaPePostgres ? " (există, se înlocuiește)" : "")}");
            }
            if (!args.Contains("--da"))
            {
                Console.Write("Scrieți COPIEZ ca să confirmați: ");
                if (Console.ReadLine()?.Trim() != "COPIEZ")
                {
                    Console.WriteLine("Nu am schimbat nimic.");
                    return 1;
                }
            }
            foreach (var linie in migrare.Migreaza().Linii)
            {
                Console.WriteLine(linie);
            }
            return 0;
        }

        case "copiaza-pe-server":
        {
            var fisierSetari = Necesar("--setari");
            if (!File.Exists(fisierSetari))
            {
                throw new CerereInvalidaException($"Nu găsesc fișierul de setări „{fisierSetari}”.");
            }
            var setariDestinatie = ConfigurareLocala.Toate(fisierSetari);
            var destinatie = OptiuniSalarii.DinConfigurare(k => setariDestinatie.TryGetValue(k, out var v) && !string.IsNullOrWhiteSpace(v) ? v : null);
            var copiere = new CopiereServer(scope.ServiceProvider.GetRequiredService<OptiuniSalarii>(), destinatie);
            var baze = copiere.Baze();
            Console.WriteLine($"Copiez pe {copiere.DescriereDestinatie}:");
            foreach (var (baza, spital) in baze)
            {
                Console.WriteLine($"  {baza}{(spital is null ? " (catalogul: spitalele și conturile)" : "")}");
            }
            var existente = copiere.ExistaPeDestinatie();
            if (existente.Count > 0)
            {
                Console.WriteLine($"Acolo există deja: {string.Join(", ", existente)}." + (args.Contains("--inlocuieste")
                    ? " Se ȘTERG și se înlocuiesc cu datele de aici." : ""));
            }
            if (!args.Contains("--da"))
            {
                Console.Write("Scrieți COPIEZ ca să confirmați: ");
                if (Console.ReadLine()?.Trim() != "COPIEZ")
                {
                    Console.WriteLine("Nu am schimbat nimic.");
                    return 1;
                }
            }
            foreach (var linie in copiere.Copiaza(args.Contains("--inlocuieste")))
            {
                Console.WriteLine(linie);
            }
            Console.WriteLine("Gata. Programul se leagă la serverul nou cu SALARII_SETARI = acest fișier de setări; cheile CNP rămân pe calculator.");
            return 0;
        }

        default:
            Console.Error.WriteLine($"Comandă necunoscută: {args[0]}. Rulează fără argumente pentru lista comenzilor.");
            return 1;
    }
}
catch (Exception e) when (e is CerereInvalidaException or ArgumentException or CheieCnpException or InvalidOperationException or CopieException
    or Npgsql.NpgsqlException or IOException or UnauthorizedAccessException)
{
    Console.Error.WriteLine($"Eroare: {e.Message}");
    return 2;
}

int Importa(Spital spital, bool reface)
{
    if (!spital.Activ)
    {
        throw new CerereInvalidaException($"Spitalul „{spital.Cod}” e dezactivat.");
    }
    var dataDir = CaleDate.Gaseste() ?? throw new CerereInvalidaException("Lipsește DATA_DIR (dosarul cu fișierele programului vechi).");
    var protectie = spitale.ProtectieCnp(spital);

    Console.WriteLine("Citesc fișierele programului vechi...");
    var legacy = DateLegacy.Incarca(dataDir);
    var date = ImportEntitati.Importa(legacy, protectie, out var raport);

    using var db = spitale.DeschideBaza(spital, "import");
    if (reface)
    {
        // Ștergerea bazei nu se face fără întrebare (auditul, R6): tot ce s-a lucrat în spital se pierde.
        Console.WriteLine($"Cu --reface, baza spitalului „{spital.Nume}” ({spital.NumeBazaDate}) se ȘTERGE cu tot ce s-a lucrat în ea și se");
        Console.WriteLine("refac doar datele din programul vechi. Faceți întâi o copie de siguranță („copie”), ca să le puteți aduce înapoi.");
        if (!args.Contains("--da"))
        {
            Console.Write("Scrieți STERG ca să confirmați: ");
            if (Console.ReadLine()?.Trim() != "STERG")
            {
                Console.WriteLine("Nu am schimbat nimic.");
                return 1;
            }
        }
        Console.WriteLine($"Șterg baza {spital.NumeBazaDate} și o refac (cheia CNP rămâne aceeași)...");
        db.Database.EnsureDeleted();
    }
    db.Database.Migrate();
    if (!reface)
    {
        ServiciuSpitale.VerificaBazaNeconfigurata(db, spital);
    }

    Console.WriteLine("Scriu în baza de date...");
    ServiciuImportVechi.Scrie(db, date, legacy.LunaCurenta, raport, "import");

    Console.WriteLine();
    Console.WriteLine($"Import încheiat în spitalul „{spital.Nume}” (luna curentă: {legacy.LunaCurenta:MM.yyyy}).");
    Console.WriteLine(raport);
    return 0;
}

// Copia de noapte (pornită de Windows, din programul de activități): fiecare încercare se trece și în jurnalul copiilor,
// lângă ele, ca omul de IT să vadă ce s-a întâmplat; o greșeală dă cod de ieșire diferit de 0 (se vede în programul de
// activități).
int FaCopie()
{
    var copii = scope.ServiceProvider.GetRequiredService<ServiciuCopii>();
    var dosar = copii.Dosar(Optiune("--dosar"));
    try
    {
        Console.WriteLine($"Fac copia de siguranță în {dosar}...");
        var r = copii.FaCopie(dosar, VersiuneProgram.Citeste());
        var mesaj = $"copie bună: {Path.GetFileName(r.Fisier)}, {Marime(r.Octeti)}, {r.Baze.Count} baze" +
            (r.Sterse.Count > 0 ? $"; șterse {r.Sterse.Count} copii vechi" : "");
        Jurnal(dosar, mesaj);
        Console.WriteLine($"Copia e făcută și verificată: {r.Fisier} ({Marime(r.Octeti)}).");
        Console.WriteLine($"Baze: {string.Join(", ", r.Baze.Select(b => b.CodSpital ?? "catalogul"))}.");
        foreach (var c in r.Sterse)
        {
            Console.WriteLine($"Ștearsă copia veche din {c.Data:dd.MM.yyyy HH:mm}.");
        }
        if (r.CheieNoua)
        {
            Console.WriteLine();
            Console.WriteLine($"Important: s-a făcut cheia copiilor de siguranță ({r.CaleCheie}).");
            Console.WriteLine("Copiați-o și pe stick-ul cu cheile CNP: fără ea, nicio copie nu se mai poate citi.");
        }
        foreach (var p in r.ProblemeRezervaChei)
        {
            Jurnal(dosar, $"ATENȚIE, cheile: {p}");
            Avertizeaza(p);
            JurnalWindows($"Copia de siguranță s-a făcut, dar cheile nu sunt în ordine: {p}", greseala: false);
        }
        return 0;
    }
    catch (Exception e)
    {
        Jurnal(dosar, $"COPIA NU S-A FĂCUT: {e.Message}");
        JurnalWindows($"Copia de siguranță a programului de salarizare NU S-A FĂCUT: {e.Message}", greseala: true);
        throw;
    }
}

// Verificarea unei copii (și proba lunară, pornită de Windows cu --ultima --complet), trecută și în jurnalul copiilor.
int VerificaCopie()
{
    var copii = scope.ServiceProvider.GetRequiredService<ServiciuCopii>();
    string? dosar = null;
    string fisier;
    if (args.Contains("--ultima"))
    {
        dosar = copii.Dosar(Optiune("--dosar"));
        fisier = CopieGasita.DinDosar(dosar).FirstOrDefault()?.Fisier
            ?? throw new CopieException($"Nu există nicio copie de siguranță în {dosar}.");
    }
    else
    {
        fisier = Necesar("--fisier");
    }
    bool complet = args.Contains("--complet");
    try
    {
        Console.WriteLine(complet ? $"Verific {fisier} și o refac, de probă, în baze separate..." : $"Verific {fisier}...");
        var (continut, mesaje) = complet ? copii.Proba(fisier, VersiuneProgram.Citeste()) : (copii.Verifica(fisier), []);
        Console.WriteLine($"Copia e bună: făcută la {continut.Data:dd.MM.yyyy HH:mm} cu programul {continut.Program}, " +
            $"{continut.Baze.Count} baze ({string.Join(", ", continut.Baze.Select(b => b.CodSpital ?? "catalogul"))}).");
        foreach (var linie in mesaje)
        {
            Console.WriteLine(linie);
        }
        if (dosar is not null)
        {
            Jurnal(dosar, $"{(complet ? "proba de refacere a reușit" : "copie verificată")}: {Path.GetFileName(fisier)}");
        }
        return 0;
    }
    catch (Exception e)
    {
        if (dosar is not null)
        {
            Jurnal(dosar, $"{(complet ? "PROBA DE REFACERE NU A REUȘIT" : "COPIA NU E BUNĂ")}: {Path.GetFileName(fisier)}: {e.Message}");
            JurnalWindows($"{(complet ? "Proba de refacere a copiei de siguranță NU A REUȘIT" : "Copia de siguranță NU E BUNĂ")} " +
                $"({Path.GetFileName(fisier)}): {e.Message}", greseala: true);
        }
        throw;
    }
}

// Copia de noapte și proba rulează nesupravegheate: o greșeală se scrie și în jurnalul Windows (Application, sursa
// „Salarii.Api”, făcută la instalare), unde o vede omul de IT sau programul lui de supraveghere (auditul, R12).
static void JurnalWindows(string mesaj, bool greseala)
{
    if (!OperatingSystem.IsWindows())
    {
        return;
    }
    try
    {
        System.Diagnostics.EventLog.WriteEntry("Salarii.Api", mesaj,
            greseala ? System.Diagnostics.EventLogEntryType.Error : System.Diagnostics.EventLogEntryType.Warning, greseala ? 1001 : 1002);
    }
    catch (Exception e) when (e is InvalidOperationException or System.Security.SecurityException or System.ComponentModel.Win32Exception or ArgumentException)
    {
        // fără drept de scriere în jurnalul Windows (rulare de mână, cont obișnuit): mesajul e oricum pe ecran și în jurnal-copii.txt
    }
}

static void Jurnal(string dosar, string mesaj)
{
    try
    {
        Directory.CreateDirectory(dosar);
        File.AppendAllText(Path.Combine(dosar, "jurnal-copii.txt"), $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  {mesaj}{Environment.NewLine}");
    }
    catch (Exception e) when (e is IOException or UnauthorizedAccessException)
    {
        // dosarul nu e accesibil: greșeala se vede oricum în codul de ieșire
    }
}

// Un avertisment pentru omul de IT, în galben (nu oprește comanda).
static void Avertizeaza(string mesaj)
{
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine($"Atenție: {mesaj}");
    Console.ResetColor();
}

static string Marime(long octeti) => octeti >= 1 << 20 ? $"{octeti / (1024.0 * 1024):0.#} MB" : $"{Math.Max(1, octeti / 1024)} KB";

string? Optiune(string nume)
{
    int i = Array.IndexOf(args, nume);
    return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
}

string Necesar(string nume) => Optiune(nume) ?? throw new CerereInvalidaException($"Lipsește {nume}.");

// Parola se tastează și nu apare pe ecran; nu se scrie nicăieri în afară de hash-ul din catalog.
static string CitesteParola(string mesaj)
{
    Console.Write(mesaj);
    if (Console.IsInputRedirected)
    {
        return Console.ReadLine() ?? "";
    }
    var sb = new StringBuilder();
    while (true)
    {
        var k = Console.ReadKey(intercept: true);
        if (k.Key == ConsoleKey.Enter)
        {
            Console.WriteLine();
            return sb.ToString();
        }
        if (k.Key == ConsoleKey.Backspace)
        {
            if (sb.Length > 0)
            {
                sb.Length--;
            }
        }
        else if (!char.IsControl(k.KeyChar))
        {
            sb.Append(k.KeyChar);
        }
    }
}
