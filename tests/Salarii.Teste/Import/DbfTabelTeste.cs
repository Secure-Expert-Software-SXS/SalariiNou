using Salarii.Import.Dbf;

namespace Salarii.Teste.Import;

public class DbfTabelTeste
{
    private static DbfTabel TabelExemplu() => DbfTabel.Citeste(
        new DbfConstructor()
            .Camp("MARCA", 'N', 10)
            .Camp("NUME", 'C', 20)
            .Camp("SALBAZA", 'N', 10, 2)
            .Camp("DATA_INCET", 'D', 8)
            .Camp("ACTIV", 'L', 1)
            .Camp("GRADID", 'I', 4)
            // Windows-1250 are doar Ş/Ţ cu sedilă (nu Ș/Ț cu virgulă): așa sunt scrise în datele vechi.
            .Rand(false, "17", "Ştefănescu Ţicu", "4567.50", "20260930", "T", 7)
            .Rand(true, "99", "Șters", "1", "", "F", 0)
            .Rand(false, "", "", "", "", " ", -3)
            .Construieste(),
        "exemplu");

    /// <summary>
    /// Câmpurile memo: numărul blocului e în rând, textul în fișierul .fpt (antet de 512 octeți, blocuri de 64; fiecare
    /// bloc începe cu tipul și lungimea, scrise big-endian). Blocul 0 = memo gol; fără .fpt, memo-ul e gol.
    /// </summary>
    [Fact]
    public void Citeste_textul_memo_din_fisierul_fpt()
    {
        var dbf = new DbfConstructor().Camp("IID", 'I', 4).Camp("FORMULA", 'M', 4)
            .Rand(false, 1, 8).Rand(false, 2, 0).Construieste();
        var fpt = new byte[512 + 64];
        System.Buffers.Binary.BinaryPrimitives.WriteUInt16BigEndian(fpt.AsSpan(6), 64);
        var text = System.Text.Encoding.GetEncoding(1250).GetBytes("AvansAngajat+AvansCo");
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(fpt.AsSpan(512), 1);
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(fpt.AsSpan(516), (uint)text.Length);
        text.CopyTo(fpt, 520);

        var t = DbfTabel.Citeste(dbf, "note", fpt);
        Assert.Equal(["AvansAngajat+AvansCo", ""], t.Randuri.Select(r => r.Memo("FORMULA")));
        Assert.Equal(["", ""], DbfTabel.Citeste(dbf, "note").Randuri.Select(r => r.Memo("FORMULA")));
    }

    [Fact]
    public void Citeste_coloanele_cu_tipurile_lor()
    {
        var t = TabelExemplu();
        Assert.Equal(["MARCA", "NUME", "SALBAZA", "DATA_INCET", "ACTIV", "GRADID"], t.Campuri.Select(c => c.Nume));
        Assert.Equal(new DbfCamp("SALBAZA", 'N', 10, 2, false), t.Campuri[2]);
    }

    [Fact]
    public void Ignora_inregistrarile_sterse_ca_FoxPro()
    {
        var t = TabelExemplu();
        Assert.Equal(2, t.Randuri.Count);
        Assert.Equal([1, 3], t.Randuri.Select(r => r.NumarInregistrare));
    }

    [Fact]
    public void Decodeaza_valorile_inclusiv_diacriticele()
    {
        var r = TabelExemplu().Randuri[0];
        Assert.Equal(17L, r.Intreg64("MARCA"));
        Assert.Equal("Ştefănescu Ţicu", r.Text("NUME"));
        Assert.Equal(4567.50m, r.Numar("SALBAZA"));
        Assert.Equal(new DateOnly(2026, 9, 30), r.Data("DATA_INCET"));
        Assert.True(r.Logic("ACTIV"));
        Assert.Equal(7, r.Intreg("GRADID"));
    }

    [Fact]
    public void Valorile_goale_devin_zero_text_gol_fals_sau_fara_data()
    {
        var r = TabelExemplu().Randuri[1];
        Assert.Equal(0L, r.Intreg64("MARCA"));
        Assert.Equal("", r.Text("NUME"));
        Assert.Equal(0m, r.Numar("SALBAZA"));
        Assert.Null(r.Data("DATA_INCET"));
        Assert.False(r.Logic("ACTIV"));
        Assert.Equal(-3, r.Intreg("GRADID"));
    }

    [Fact]
    public void Numele_coloanei_nu_tine_cont_de_litere_mari_mici()
    {
        Assert.Equal(17L, TabelExemplu().Randuri[0].Intreg64("marca"));
    }

    [Fact]
    public void Tipul_gresit_sau_coloana_lipsa_dau_eroare_clara()
    {
        var r = TabelExemplu().Randuri[0];
        var e1 = Assert.Throws<DbfException>(() => r.Text("SALBAZA"));
        Assert.Contains("SALBAZA", e1.Message);
        var e2 = Assert.Throws<DbfException>(() => r.Numar("NU_EXISTA"));
        Assert.Contains("NU_EXISTA", e2.Message);
    }

    [Fact]
    public void Numar_cu_zecimale_cerut_ca_intreg_da_eroare()
    {
        var r = TabelExemplu().Randuri[0];
        Assert.Throws<DbfException>(() => r.Intreg64("SALBAZA"));
    }

    [Fact]
    public void Numar_depasit_scris_cu_stelute_da_eroare_cu_locul_exact()
    {
        var octeti = new DbfConstructor().Camp("SUMA", 'N', 5).Rand(false, "*****").Construieste();
        var e = Assert.Throws<DbfException>(() => DbfTabel.Citeste(octeti, "t"));
        Assert.Contains("înregistrarea 1", e.Message);
        Assert.Contains("SUMA", e.Message);
    }

    [Fact]
    public void Coloanele_null_din_FoxPro_sunt_recunoscute()
    {
        // A doua coloană poate fi .NULL. (steag 0x02); _NullFlags are bitul 0 aprins în primul rând.
        var octeti = new DbfConstructor()
            .Camp("A", 'N', 3)
            .Camp("B", 'N', 3, steaguri: 0x02)
            .Camp("_NullFlags", '0', 1, steaguri: 0x05)
            .Rand(false, "1", "2", new byte[] { 0x01 })
            .Rand(false, "1", "2", new byte[] { 0x00 })
            .Construieste();
        var t = DbfTabel.Citeste(octeti, "t");
        Assert.Equal(["A", "B"], t.Campuri.Select(c => c.Nume));
        Assert.True(t.Randuri[0].EsteNull("B"));
        Assert.Equal(0m, t.Randuri[0].Numar("B"));
        Assert.False(t.Randuri[1].EsteNull("B"));
        Assert.Equal(2m, t.Randuri[1].Numar("B"));
    }

    [Fact]
    public void Fisier_trunchiat_da_eroare()
    {
        var octeti = new DbfConstructor().Camp("A", 'C', 4).Rand(false, "abcd").Construieste();
        var e = Assert.Throws<DbfException>(() => DbfTabel.Citeste(octeti.AsSpan(0, octeti.Length - 4), "t"));
        Assert.Contains("se termină", e.Message);
    }

    [Theory]
    [InlineData(uint.MaxValue)]
    [InlineData(4u)]
    public void Un_antet_cu_mai_multe_inregistrari_decat_are_fisierul_da_eroare_clara_fara_memorie_ceruta(uint nrDinAntet)
    {
        var octeti = new DbfConstructor().Camp("MARCA", 'N', 10).Rand(false, "1").Construieste();
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(octeti.AsSpan(4), nrDinAntet);
        var e = Assert.Throws<DbfException>(() => DbfTabel.Citeste(octeti, "fals"));
        Assert.Contains($"antetul spune {nrDinAntet} înregistrări", e.Message);
    }
}
