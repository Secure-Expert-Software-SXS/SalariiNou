using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using Npgsql;

namespace Salarii.Catalog.Copii;

/// <summary>
/// pg_dump și pg_restore, uneltele PostgreSQL pentru export și refacere. Se caută în PG_BIN, apoi în dosarele
/// PostgreSQL din Program Files (cea mai nouă versiune), apoi în PATH. Serverul, utilizatorul și parola se dau prin
/// variabile de mediu ale procesului (PGHOST, PGPASSWORD...), nu pe linia de comandă, ca parola să nu apară în lista
/// proceselor.
/// </summary>
public sealed partial class UneltePostgres
{
    private readonly string _dosar;
    private readonly NpgsqlConnectionStringBuilder _conexiune;

    private UneltePostgres(string dosar, NpgsqlConnectionStringBuilder conexiune)
    {
        _dosar = dosar;
        _conexiune = conexiune;
    }

    private static string Exe(string nume) => OperatingSystem.IsWindows() ? nume + ".exe" : nume;

    public string PgDump => Path.Combine(_dosar, Exe("pg_dump"));
    public string PgRestore => Path.Combine(_dosar, Exe("pg_restore"));

    /// <summary>Dosarul cu pg_dump, sau null dacă nu se găsește.</summary>
    public static string? CautaDosar(string? pgBin)
    {
        if (!string.IsNullOrWhiteSpace(pgBin))
        {
            return File.Exists(Path.Combine(pgBin, Exe("pg_dump"))) ? pgBin : null;
        }
        var programFiles = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "PostgreSQL");
        if (Directory.Exists(programFiles))
        {
            var dinProgramFiles = Directory.EnumerateDirectories(programFiles)
                .Select(d => (Dosar: Path.Combine(d, "bin"), Versiune: int.TryParse(Path.GetFileName(d).Split('.')[0], out var v) ? v : 0))
                .Where(d => File.Exists(Path.Combine(d.Dosar, Exe("pg_dump"))))
                .OrderByDescending(d => d.Versiune)
                .Select(d => d.Dosar)
                .FirstOrDefault();
            if (dinProgramFiles is not null)
            {
                return dinProgramFiles;
            }
        }
        return (Environment.GetEnvironmentVariable("PATH") ?? "")
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .FirstOrDefault(d => File.Exists(Path.Combine(d, Exe("pg_dump"))));
    }

    /// <summary>Uneltele potrivite serverului (pg_dump nu poate exporta de pe un server mai nou decât el).</summary>
    public static UneltePostgres Pregateste(string? pgBin, string conexiuneServer)
    {
        var dosar = CautaDosar(pgBin) ?? throw new CopieException(string.IsNullOrWhiteSpace(pgBin)
            ? "Nu găsesc pg_dump (vine cu PostgreSQL). Treceți în setări PG_BIN, dosarul „bin” al PostgreSQL."
            : $"Nu găsesc pg_dump în dosarul din setarea PG_BIN ({pgBin}).");
        var unelte = new UneltePostgres(dosar, new NpgsqlConnectionStringBuilder(conexiuneServer));
        int versiuneUnelte = unelte.VersiuneMajora();
        int versiuneServer;
        using (var c = new NpgsqlConnection(Conexiune(conexiuneServer, "postgres")))
        {
            c.Open();
            using var cmd = new NpgsqlCommand("show server_version_num", c);
            versiuneServer = int.Parse((string)cmd.ExecuteScalar()!) / 10000;
        }
        if (versiuneUnelte < versiuneServer)
        {
            throw new CopieException($"pg_dump din {dosar} e de la PostgreSQL {versiuneUnelte}, iar serverul e PostgreSQL {versiuneServer}. " +
                $"Treceți în setări PG_BIN, dosarul „bin” al PostgreSQL {versiuneServer}.");
        }
        return unelte;
    }

    private static string Conexiune(string server, string baza) => new NpgsqlConnectionStringBuilder(server) { Database = baza }.ConnectionString;

    [GeneratedRegex(@"\) (\d+)")]
    private static partial Regex VersiuneDinText();

    private int VersiuneMajora()
    {
        var iesire = new MemoryStream();
        Ruleaza(PgDump, ["--version"], null, iesire);
        var m = VersiuneDinText().Match(Encoding.UTF8.GetString(iesire.ToArray()));
        return m.Success ? int.Parse(m.Groups[1].Value) : 0;
    }

    /// <summary>Exportul complet al bazei (formatul „custom”, comprimat) scris în <paramref name="iesire"/>.</summary>
    public void Exporta(string baza, Stream iesire) =>
        Ruleaza(PgDump, ["--format=custom", "--no-password", "--dbname", baza], null, iesire);

    /// <summary>Verifică un export fără să-l refacă (pg_restore citește cuprinsul).</summary>
    public void VerificaExport(Stream export) =>
        Ruleaza(PgRestore, ["--list"], export, Stream.Null);

    /// <summary>Reface exportul într-o bază goală (obiectele vor aparține utilizatorului programului).</summary>
    public void Reface(string baza, Stream export) =>
        Ruleaza(PgRestore, ["--no-password", "--no-owner", "--no-privileges", "--exit-on-error", "--dbname", baza], export, Stream.Null);

    private void Ruleaza(string exe, string[] argumente, Stream? intrare, Stream iesire)
    {
        var start = new ProcessStartInfo(exe)
        {
            RedirectStandardInput = intrare is not null,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (var a in argumente)
        {
            start.ArgumentList.Add(a);
        }
        start.Environment["PGHOST"] = _conexiune.Host;
        start.Environment["PGPORT"] = _conexiune.Port.ToString();
        start.Environment["PGUSER"] = _conexiune.Username;
        start.Environment["PGPASSWORD"] = _conexiune.Password;
        start.Environment["PGCONNECT_TIMEOUT"] = "30";
        start.Environment["PGAPPNAME"] = "salarii-copii";

        using var proces = Process.Start(start) ?? throw new CopieException($"{Path.GetFileName(exe)} nu a pornit.");
        var erori = proces.StandardError.ReadToEndAsync();
        var copiere = proces.StandardOutput.BaseStream.CopyToAsync(iesire);
        Exception? greseala = null;
        if (intrare is not null)
        {
            try
            {
                intrare.CopyTo(proces.StandardInput.BaseStream);
            }
            catch (IOException e)
            {
                // pg_restore s-a oprit înainte să citească tot (mesajul lui e mai clar decât al nostru)
                greseala = e;
            }
            catch (Exception)
            {
                // copia nu se poate citi: oprim pg_restore și dăm mai departe motivul
                try { proces.Kill(); } catch (InvalidOperationException) { }
                proces.WaitForExit();
                throw;
            }
            finally
            {
                try { proces.StandardInput.Close(); } catch (IOException) { }
            }
        }
        copiere.GetAwaiter().GetResult();
        proces.WaitForExit();
        var text = erori.GetAwaiter().GetResult().Trim();
        if (proces.ExitCode != 0)
        {
            throw new CopieException($"{Path.GetFileNameWithoutExtension(exe)} s-a oprit cu o greșeală: {(text.Length > 0 ? text : $"codul {proces.ExitCode}")}",
                greseala);
        }
    }
}
