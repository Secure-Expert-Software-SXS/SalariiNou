using System.Security.Cryptography;
using Salarii.Catalog.Copii;

namespace Salarii.Teste.Date;

/// <summary>Criptarea copiilor de siguranță, structura din interiorul lor și regula de păstrare (fără bază de date).</summary>
public class CopiiSigurantaTeste
{
    private static readonly byte[] Cheie = RandomNumberGenerator.GetBytes(32);

    private static byte[] Cripteaza(byte[] date, byte[]? cheie = null)
    {
        var iesire = new MemoryStream();
        using (var c = new FluxCriptare(iesire, cheie ?? Cheie, lasaDeschis: true))
        {
            // în bucăți inegale, ca la pg_dump
            for (int i = 0; i < date.Length; i += 70_001)
            {
                c.Write(date, i, Math.Min(70_001, date.Length - i));
            }
        }
        return iesire.ToArray();
    }

    private static byte[] Decripteaza(byte[] criptat, byte[]? cheie = null)
    {
        using var d = new FluxDecriptare(new MemoryStream(criptat), cheie ?? Cheie);
        var iesire = new MemoryStream();
        d.CopyTo(iesire);
        return iesire.ToArray();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData((1 << 20) - 1)]
    [InlineData(1 << 20)]
    [InlineData((1 << 20) + 1)]
    [InlineData(3_500_000)]
    public void Ce_se_cripteaza_se_citeste_inapoi_exact(int lungime)
    {
        var date = RandomNumberGenerator.GetBytes(lungime);
        var criptat = Cripteaza(date);
        Assert.Equal(date, Decripteaza(criptat));
        if (lungime > 100)
        {
            // textul nu apare în fișier
            Assert.False(criptat.AsSpan().IndexOf(date.AsSpan(0, 100)) >= 0);
        }
    }

    [Fact]
    public void Aceleasi_date_dau_alt_fisier_la_fiecare_copie()
    {
        var date = new byte[1000];
        Assert.NotEqual(Cripteaza(date), Cripteaza(date));
    }

    [Fact]
    public void Cheia_gresita_se_recunoaste_ca_atare()
    {
        var criptat = Cripteaza(new byte[10]);
        var e = Assert.Throws<CopieException>(() => Decripteaza(criptat, RandomNumberGenerator.GetBytes(32)));
        Assert.Contains("Cheia copiilor", e.Message);
    }

    [Fact]
    public void Un_octet_schimbat_oriunde_se_descopera()
    {
        var criptat = Cripteaza(RandomNumberGenerator.GetBytes(2_500_000));
        foreach (int pozitie in new[] { 45, 1000, 1_500_000, criptat.Length - 1 })
        {
            var stricat = (byte[])criptat.Clone();
            stricat[pozitie] ^= 0x01;
            Assert.Throws<CopieException>(() => Decripteaza(stricat));
        }
    }

    [Fact]
    public void O_copie_taiata_se_descopera_chiar_la_marginea_unui_bloc()
    {
        var criptat = Cripteaza(RandomNumberGenerator.GetBytes(2_500_000));
        // fără ultimul bloc întreg: primele două blocuri sunt corecte, dar lipsește semnul de sfârșit
        int lungimeBloc = 5 + (1 << 20) + 16;
        int faraUltimul = 41 + 2 * lungimeBloc;
        var e = Assert.Throws<CopieException>(() => Decripteaza(criptat[..faraUltimul]));
        Assert.Contains("incompletă", e.Message);
        Assert.Throws<CopieException>(() => Decripteaza(criptat[..^1]));
        Assert.Throws<CopieException>(() => Decripteaza([.. criptat, 0]));
    }

    [Fact]
    public void Un_alt_fisier_nu_e_luat_drept_copie()
    {
        var e = Assert.Throws<CopieException>(() => Decripteaza("PK\u0003\u0004 o arhivă oarecare, nu o copie"u8.ToArray()));
        Assert.Contains("nu e o copie", e.Message);
    }

    [Fact]
    public void Bazele_din_copie_se_citesc_in_ordine_cu_continutul_lor()
    {
        var a = RandomNumberGenerator.GetBytes(300_000);
        var b = RandomNumberGenerator.GetBytes(5);
        var flux = new MemoryStream();
        var scriitor = new ScriitorCopie(flux);
        var continut = new ContinutCopie(new DateTimeOffset(2026, 12, 12, 2, 0, 0, TimeSpan.FromHours(2)), "test",
            [new("salarii_catalog", null), new("salarii_alfa", "alfa"), new("salarii_gol", "gol")]);
        scriitor.ScrieContinut(continut);
        Assert.Equal(a.Length, scriitor.ScrieBaza("salarii_catalog", s => { s.Write(a, 0, 1000); s.Write(a, 1000, a.Length - 1000); }));
        scriitor.ScrieBaza("salarii_alfa", s => s.Write(b));
        scriitor.ScrieBaza("salarii_gol", _ => { });
        scriitor.Incheie();

        flux.Position = 0;
        var cititor = new CititorCopie(flux);
        Assert.Equal(continut.Data, cititor.Continut.Data);
        Assert.Equal(continut.Baze, cititor.Continut.Baze);
        var (n1, d1) = cititor.Urmatoarea()!.Value;
        var citit = new MemoryStream();
        d1.CopyTo(citit);
        Assert.Equal("salarii_catalog", n1);
        Assert.Equal(a, citit.ToArray());
        // baza a doua nu se citește: cititorul trece singur peste ea
        Assert.Equal("salarii_alfa", cititor.Urmatoarea()!.Value.Baza);
        var (n3, d3) = cititor.Urmatoarea()!.Value;
        Assert.Equal("salarii_gol", n3);
        Assert.Equal(-1, d3.ReadByte());
        Assert.Null(cititor.Urmatoarea());
    }

    private static CopieGasita Copie(string data) => new($"c:\\copii\\{data}", DateTime.Parse(data), 1);

    [Fact]
    public void Se_pastreaza_30_de_zile_si_cate_una_pe_luna_un_an()
    {
        var acum = new DateTime(2026, 12, 12, 2, 0, 0);
        var copii = new List<CopieGasita>();
        for (var zi = new DateTime(2025, 6, 1, 2, 0, 0); zi <= acum; zi = zi.AddDays(1))
        {
            copii.Add(new CopieGasita($"c:\\copii\\{zi:yyyyMMdd}", zi, 1));
        }
        var sterse = PastrareCopii.DeSters(copii, acum).ToHashSet();
        var ramase = copii.Where(c => !sterse.Contains(c)).Select(c => c.Data).ToList();

        // ultimele 30 de zile: 13.11 – 12.12
        Assert.Equal(30, ramase.Count(d => d > acum.AddDays(-30)));
        // înainte: doar prima zi din fiecare lună, din ianuarie 2026 (12 luni cu decembrie)
        var vechi = ramase.Where(d => d <= acum.AddDays(-30)).ToList();
        Assert.All(vechi, d => Assert.Equal(1, d.Day));
        Assert.Equal(new DateTime(2026, 1, 1, 2, 0, 0), vechi.Min());
        Assert.Equal(11, vechi.Count);   // 1 ianuarie – 1 noiembrie; 1 decembrie e deja în ultimele 30 de zile
        Assert.DoesNotContain(new DateTime(2025, 12, 1, 2, 0, 0), ramase);
    }

    [Fact]
    public void Cea_mai_noua_copie_nu_se_sterge_niciodata()
    {
        // copiile s-au oprit acum un an și jumătate: ultima rămâne, chiar dacă e veche
        var copii = new[] { Copie("2025-05-01 02:00"), Copie("2025-05-02 02:00") };
        var sterse = PastrareCopii.DeSters(copii, new DateTime(2026, 12, 12));
        Assert.Equal([copii[0]], sterse);
    }

    [Fact]
    public void Doar_fisierele_cu_numele_copiilor_sunt_luate_in_seama()
    {
        var dosar = Directory.CreateTempSubdirectory("salarii_test_copii_").FullName;
        try
        {
            File.WriteAllText(Path.Combine(dosar, CopieGasita.NumeFisier(new DateTime(2026, 12, 11, 2, 0, 5))), "x");
            File.WriteAllText(Path.Combine(dosar, CopieGasita.NumeFisier(new DateTime(2026, 12, 12, 2, 0, 0))), "xy");
            File.WriteAllText(Path.Combine(dosar, "salarii-copie-2026-12-13_020000.copie.partial"), "neterminată");
            File.WriteAllText(Path.Combine(dosar, "salarii-copie-ceva.copie"), "alt nume");
            File.WriteAllText(Path.Combine(dosar, "jurnal-copii.txt"), "");
            var gasite = CopieGasita.DinDosar(dosar);
            Assert.Equal([new DateTime(2026, 12, 12, 2, 0, 0), new DateTime(2026, 12, 11, 2, 0, 5)], gasite.Select(g => g.Data));
            Assert.Equal(2, gasite[0].Octeti);
        }
        finally
        {
            Directory.Delete(dosar, recursive: true);
        }
    }
}
