using Salarii.Import;

namespace Salarii.Teste.Import;

public class CaleDateTeste
{
    [Fact]
    public void Citeste_DATA_DIR_din_env_local_aflat_intr_un_dosar_parinte()
    {
        var radacina = Directory.CreateTempSubdirectory("salarii-test-");
        try
        {
            File.WriteAllLines(Path.Combine(radacina.FullName, ".env.local"),
            [
                "# comentariu",
                "ALTCEVA=1",
                "DATA_DIR = \"D:\\date copie\"",
            ]);
            var copil = Directory.CreateDirectory(Path.Combine(radacina.FullName, "a", "b"));

            Assert.Equal("D:\\date copie", CaleDate.DinFisierEnv(copil.FullName));
        }
        finally
        {
            radacina.Delete(recursive: true);
        }
    }

    [Fact]
    public void Fara_env_local_intoarce_null()
    {
        var dir = Directory.CreateTempSubdirectory("salarii-test-");
        try
        {
            // Dosarul temporar nu are .env.local (și nici părinții lui, în mod normal).
            Assert.Null(CaleDate.DinFisierEnv(dir.FullName));
        }
        finally
        {
            dir.Delete();
        }
    }
}
