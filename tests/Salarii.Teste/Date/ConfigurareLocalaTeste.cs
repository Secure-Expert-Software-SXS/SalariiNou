using Salarii.Domeniu;

namespace Salarii.Teste.Date;

/// <summary>
/// Fișierul de setări: .env.local la dezvoltare, setari.env pe serverul unui spital, sau cel din SALARII_SETARI (scriptul
/// de instalare îl folosește pentru consolă). Fără variabile de mediu schimbate: testele rulează în paralel.
/// </summary>
public sealed class ConfigurareLocalaTeste : IDisposable
{
    private readonly string _radacina = Directory.CreateTempSubdirectory("salarii_setari_").FullName;

    public void Dispose() => Directory.Delete(_radacina, recursive: true);

    private string Scrie(string cale, params string[] linii)
    {
        // Căile din teste sunt scrise ca în Windows; pe Linux (fluxul GitHub) „\” ar intra în numele fișierului.
        var fisier = Path.Combine(_radacina, cale.Replace('\\', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(fisier)!);
        File.WriteAllLines(fisier, linii);
        return fisier;
    }

    [Fact]
    public void Env_local_din_dosar_sau_parinti_are_intaietate_fata_de_fisierul_serverului()
    {
        var server = Scrie(@"ProgramData\Salarii\setari.env", "DB_CONEXIUNE=server");
        var local = Scrie(@"proiect\.env.local", "DB_CONEXIUNE=dezvoltare");
        var adanc = Directory.CreateDirectory(Path.Combine(_radacina, "proiect", "src", "Salarii.Api")).FullName;

        Assert.Equal(local, ConfigurareLocala.Fisier(adanc, null, server));
        // Ca serviciu Windows dosarul curent e System32: fără .env.local, se ia fișierul serverului.
        var altundeva = Directory.CreateDirectory(Path.Combine(_radacina, "Windows", "System32")).FullName;
        Assert.Equal(server, ConfigurareLocala.Fisier(altundeva, null, server));
        Assert.Null(ConfigurareLocala.Fisier(altundeva, null, Path.Combine(_radacina, "nu-exista.env")));
    }

    [Fact]
    public void Fisierul_din_variabila_are_intaietate_iar_lipsa_lui_nu_trimite_la_altul()
    {
        var server = Scrie(@"ProgramData\Salarii\setari.env", "DB_CONEXIUNE=server");
        Scrie(@"proiect\.env.local", "DB_CONEXIUNE=dezvoltare");
        var ales = Scrie(@"instalare\setari.env", "DB_CONEXIUNE=ales");
        var proiect = Path.Combine(_radacina, "proiect");

        Assert.Equal(ales, ConfigurareLocala.Fisier(proiect, ales, server));
        Assert.Null(ConfigurareLocala.Fisier(proiect, Path.Combine(_radacina, "gresit.env"), server));
    }

    [Fact]
    public void Cheile_cu_doua_liniute_jos_devin_sectiuni_iar_comentariile_se_sar()
    {
        var fisier = Scrie("setari.env",
            "# Setările serverului",
            "DB_CONEXIUNE=Host=localhost;Port=5432",
            "Kestrel__Endpoints__Https__Url=https://*:443",
            "CHEI_CNP_DIR=\"C:\\ProgramData\\Salarii\\chei\"",
            "fara egal");

        var toate = ConfigurareLocala.Toate(fisier);

        Assert.Equal("Host=localhost;Port=5432", toate["DB_CONEXIUNE"]);
        Assert.Equal("https://*:443", toate["Kestrel:Endpoints:Https:Url"]);
        Assert.Equal(@"C:\ProgramData\Salarii\chei", toate["CHEI_CNP_DIR"]);
        Assert.Equal(3, toate.Count);
    }
}
