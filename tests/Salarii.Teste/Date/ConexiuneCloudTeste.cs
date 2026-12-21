using Npgsql;
using Salarii.Date;

namespace Salarii.Teste.Date;

/// <summary>
/// Conexiunea la un server din cloud (Supabase): adresa „postgresql://...” se primește la fel ca forma obișnuită, iar la
/// Supabase legătura e mereu criptată. Valorile de aici sunt inventate.
/// </summary>
public class ConexiuneCloudTeste
{
    [Fact]
    public void Adresa_postgresql_se_transforma_in_conexiune()
    {
        var c = new NpgsqlConnectionStringBuilder(ConexiuneBaza.Normalizeaza(
            "postgresql://postgres.abcdef:parola%40inventata%23@aws-0-eu-central-1.pooler.supabase.com:5432/postgres"));
        Assert.Equal("aws-0-eu-central-1.pooler.supabase.com", c.Host);
        Assert.Equal(5432, c.Port);
        Assert.Equal("postgres.abcdef", c.Username);
        Assert.Equal("parola@inventata#", c.Password);
        Assert.Equal("postgres", c.Database);
        Assert.Equal(SslMode.Require, c.SslMode);
    }

    [Fact]
    public void Fara_port_si_baza_se_iau_cele_obisnuite_iar_sslmode_din_adresa_se_pastreaza()
    {
        var c = new NpgsqlConnectionStringBuilder(ConexiuneBaza.Normalizeaza("postgres://ion:secret@server.local?sslmode=verify-full"));
        Assert.Equal(5432, c.Port);
        Assert.Equal("postgres", c.Database);
        Assert.Equal(SslMode.VerifyFull, c.SslMode);
    }

    [Fact]
    public void Forma_obisnuita_ramane_la_fel_iar_la_Supabase_legatura_e_criptata()
    {
        var local = new NpgsqlConnectionStringBuilder(ConexiuneBaza.Normalizeaza("Host=localhost;Port=5433;Username=ion;Database=salarii"));
        Assert.Equal("localhost", local.Host);
        Assert.Equal(5433, local.Port);
        Assert.NotEqual(SslMode.Require, local.SslMode);

        var cloud = new NpgsqlConnectionStringBuilder(ConexiuneBaza.Normalizeaza("Host=db.abcdef.supabase.co;Username=postgres;Database=postgres"));
        Assert.Equal(SslMode.Require, cloud.SslMode);
    }
}
