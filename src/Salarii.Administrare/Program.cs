using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Salarii.Catalog;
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
//   dotnet run --project src/Salarii.Administrare -- import --spital <cod> [--reface]
//   dotnet run --project src/Salarii.Administrare -- migreaza
//   dotnet run --project src/Salarii.Administrare -- exersare [--cod <cod>] [--nume "<nume>"]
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
          import --spital <cod> [--reface]                     importă datele din programul vechi (DATA_DIR)
          migreaza                                             aduce la zi catalogul și bazele tuturor spitalelor
          exersare [--cod <cod>] [--nume "<nume>"]             spitalul de exersare pentru testul cu un om de la salarizare
                                                               (date inventate; implicit codul „exersare”)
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
            Console.WriteLine("Catalogul și bazele spitalelor active sunt la zi.");
            return 0;

        default:
            Console.Error.WriteLine($"Comandă necunoscută: {args[0]}. Rulează fără argumente pentru lista comenzilor.");
            return 1;
    }
}
catch (Exception e) when (e is CerereInvalidaException or ArgumentException or CheieCnpException or InvalidOperationException)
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
