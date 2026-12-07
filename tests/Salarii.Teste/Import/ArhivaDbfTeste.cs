using System.IO.Compression;
using Salarii.Import;

namespace Salarii.Teste.Import;

/// <summary>Citirea tabelelor programului vechi dintr-o arhivă ZIP (importul din ecranul de administrare), fără date reale.</summary>
public class ArhivaDbfTeste
{
    private static byte[] Tabel(string text) => new DbfConstructor().Camp("A", 'C', 8).Rand(false, text).Construieste();

    private static MemoryStream Zip(params (string Nume, byte[] Continut)[] fisiere)
    {
        var ms = new MemoryStream();
        using (var z = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (nume, continut) in fisiere)
            {
                using var s = z.CreateEntry(nume).Open();
                s.Write(continut);
            }
        }
        ms.Position = 0;
        return ms;
    }

    [Fact]
    public void Gaseste_dosarul_programului_oriunde_in_arhiva_si_ia_copia_de_sus()
    {
        using var zip = Zip(
            ("Spitalul X/Salarii/Istoric/2026_08/Data/Model/fispers.dbf", Tabel("istoric")),
            ("Spitalul X/Salarii/DATA/MODEL/FISPERS.DBF", Tabel("acum")),
            ("Spitalul X/Salarii/Inchlun.dbf", Tabel("luna")));
        using var a = ArhivaDbf.Deschide(zip);

        Assert.Equal("acum", a.Citeste("Data/Model/fispers.dbf")!.Randuri[0].Text("A").Trim());
        Assert.Equal("luna", a.Citeste("inchlun.dbf")!.Randuri[0].Text("A").Trim());
        Assert.Null(a.Citeste("Data/Model/spang.dbf"));
    }

    [Fact]
    public void Un_tabel_lipsa_spune_ce_lipseste()
    {
        using var zip = Zip(("Data/Model/fispers.dbf", Tabel("x")));
        using var a = ArhivaDbf.Deschide(zip);
        var e = Assert.Throws<FileNotFoundException>(() => DateLegacy.Incarca(a));
        Assert.Contains("În arhivă lipsește fișierul Inchlun.dbf", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Arhiva_gresita_are_mesaj_pentru_utilizator()
    {
        var e = Assert.Throws<ArhivaInvalidaException>(() => ArhivaDbf.Deschide(new MemoryStream("nu e zip"u8.ToArray())));
        Assert.Contains("nu e o arhivă ZIP", e.Message, StringComparison.Ordinal);

        using var faraDate = Zip(("documente/scrisoare.txt", "salut"u8.ToArray()));
        e = Assert.Throws<ArhivaInvalidaException>(() => ArhivaDbf.Deschide(faraDate));
        Assert.Contains("lipsește Data/Model/fispers.dbf", e.Message, StringComparison.Ordinal);
    }
}
