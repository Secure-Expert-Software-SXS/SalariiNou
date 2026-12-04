using Microsoft.EntityFrameworkCore;
using Salarii.Date;
using Salarii.Domeniu;
using Salarii.Import;

// Importul datelor din programul vechi (fișierele DBF) în baza de date PostgreSQL a unui spital.
//
//   dotnet run --project src/Salarii.Migrare            importă într-o bază goală
//   dotnet run --project src/Salarii.Migrare -- --reface  șterge baza și o reface din fișierele DBF
//
// Citește DATA_DIR (dosarul cu fișierele vechi), DB_CONEXIUNE (baza) și CHEIE_CNP (cheia de criptare) din mediu
// sau din .env.local. Nu afișează date personale: doar numărul de rânduri importate și observațiile.

Console.OutputEncoding = System.Text.Encoding.UTF8;
bool reface = args.Contains("--reface");
try
{
    var dataDir = CaleDate.Gaseste() ?? throw new InvalidOperationException("Lipsește DATA_DIR (dosarul cu fișierele programului vechi).");
    var conexiune = ConexiuneBaza.Gaseste() ?? throw new InvalidOperationException("Lipsește DB_CONEXIUNE (conexiunea la baza de date).");
    var protectie = ProtectieCnp.DinConfigurare()
        ?? throw new InvalidOperationException("Lipsește cheia CNP (CHEIE_CNP). Pe calculatorul de dezvoltare: powershell -File tools/genereaza_cheie_cnp.ps1");

    Console.WriteLine("Citesc fișierele programului vechi...");
    var legacy = DateLegacy.Incarca(dataDir);
    var date = ImportEntitati.Importa(legacy, protectie, out var raport);

    using var db = new SalariiDbContext(ConexiuneBaza.Optiuni(conexiune)) { Utilizator = "import" };
    if (reface)
    {
        Console.WriteLine("Șterg baza de date și o refac...");
        db.Database.EnsureDeleted();
    }
    db.Database.Migrate();
    if (db.Contracte.Any())
    {
        Console.WriteLine("Baza de date are deja angajați. Ca să o refaci din fișierele vechi, rulează cu --reface.");
        return 1;
    }

    Console.WriteLine("Scriu în baza de date...");
    db.AuditActiv = false;
    date.ScrieIn(db);
    db.AuditActiv = true;
    db.Jurnal.Add(new JurnalAudit
    {
        Data = DateTimeOffset.UtcNow,
        Utilizator = "import",
        Tabel = "*",
        Cheie = $"{legacy.LunaCurenta:yyyy-MM}",
        Operatie = "Import din programul vechi",
        ValoriNoi = System.Text.Json.JsonSerializer.Serialize(raport.Importate),
    });
    db.SaveChanges();

    Console.WriteLine();
    Console.WriteLine($"Import încheiat (luna curentă: {legacy.LunaCurenta:MM.yyyy}).");
    Console.WriteLine(raport);
    return 0;
}
catch (Exception e)
{
    Console.Error.WriteLine($"Eroare: {e.Message}");
    return 2;
}
