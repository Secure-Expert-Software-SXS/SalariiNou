using Microsoft.Extensions.DependencyInjection;
using Salarii.Catalog;
using Salarii.Catalog.Copii;
using Salarii.Date;
using Salarii.Domeniu;

namespace Salarii.Teste.MultiSpital;

/// <summary>
/// Copia de siguranță și refacerea pe bazele de test, cu pg_dump și pg_restore adevărate: copia conține catalogul și
/// ambele spitale, iar refacerea aduce datele înapoi (doar un spital sau tot), fără să lase baze temporare în urmă.
/// Se sare fără bază de date sau fără uneltele PostgreSQL.
/// </summary>
[Collection(ColectieMultiSpital.Nume)]
public class CopiiSigurantaBazaTeste(MediuMultiSpital mediu)
{
    private ServiciuCopii Serviciu(AsyncServiceScope scope, string dosarCopii) =>
        new(scope.ServiceProvider.GetRequiredService<CatalogDbContext>(), scope.ServiceProvider.GetRequiredService<OptiuniSalarii>(),
            new OptiuniCopii(dosarCopii, Path.Combine(mediu.DirChei, CheieCopii.NumeFisier), null),
            scope.ServiceProvider.GetRequiredService<IFurnizorCheiCnp>());

    private void SariDacaLipsesc()
    {
        mediu.SariDacaLipseste();
        Livrare.SkipWhen(UneltePostgres.CautaDosar(null) is null, "pg_dump nu e pe acest calculator.");
    }

    private int Persoane(AsyncServiceScope scope, string cod)
    {
        var spitale = scope.ServiceProvider.GetRequiredService<ServiciuSpitale>();
        using var db = spitale.DeschideBaza(spitale.Gaseste(cod), "test");
        return db.Persoane.Count();
    }

    private void AdaugaPersoana(AsyncServiceScope scope, string cod)
    {
        var spitale = scope.ServiceProvider.GetRequiredService<ServiciuSpitale>();
        using var db = spitale.DeschideBaza(spitale.Gaseste(cod), "test");
        db.Persoane.Add(new Persoana { CnpCriptat = [1], CnpAmprenta = [1], Nume = "DUPA", Prenume = "COPIE" });
        db.SaveChanges();
    }

    /// <summary>Orice s-ar întâmpla în test, celelalte teste din grup găsesc spitalele cum le-au lăsat.</summary>
    private async Task Curata()
    {
        await using var scope = mediu.Scope();
        var spitale = scope.ServiceProvider.GetRequiredService<ServiciuSpitale>();
        foreach (var cod in new[] { "alfa", "beta" })
        {
            using var db = spitale.DeschideBaza(spitale.Gaseste(cod), "test");
            db.Persoane.RemoveRange(db.Persoane.Where(p => p.Nume == "DUPA"));
            db.SaveChanges();
        }
        var catalog = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
        catalog.Spitale.Single(s => s.Cod == "beta").Nume = "Spitalul beta";
        catalog.SaveChanges();
    }

    /// <summary>
    /// Auditul, C5 și R13: cheia CNP a spitalului se verifică pe CNP-urile din baza lui; o cheie lipsă sau a altcuiva se
    /// vede la super-admin și la „migreaza”, nu abia la primul ecran cu CNP-uri. Copia pune cheile și în dosarul de rezervă,
    /// iar fără cheia copiilor, cu copii deja în dosar, nu face alta.
    /// </summary>
    [Fact]
    public async Task Cheile_se_verifica_si_se_pun_in_rezerva()
    {
        SariDacaLipsesc();
        var dosar = Directory.CreateTempSubdirectory("salarii_test_copii_").FullName;
        var rezerva = Path.Combine(dosar, "rezerva-chei");
        var cheieAlfa = Path.Combine(mediu.DirChei, "alfa.cheie");
        var pastrata = File.ReadAllText(cheieAlfa);
        try
        {
            await using var scope = mediu.Scope();
            var spitale = scope.ServiceProvider.GetRequiredService<ServiciuSpitale>();
            var alfa = spitale.Gaseste("alfa");
            Assert.Null(spitale.ProblemaCheieCnp(alfa));

            File.WriteAllText(cheieAlfa, ProtectieCnp.CheieNoua());
            Assert.Contains("nu deschide CNP-urile", spitale.ProblemaCheieCnp(alfa));
            File.Delete(cheieAlfa);
            Assert.Contains("Lipsește cheia CNP", spitale.ProblemaCheieCnp(alfa));
            File.WriteAllText(cheieAlfa, pastrata);

            var serviciu = new ServiciuCopii(scope.ServiceProvider.GetRequiredService<CatalogDbContext>(),
                scope.ServiceProvider.GetRequiredService<OptiuniSalarii>(),
                new OptiuniCopii(Path.Combine(dosar, "copii"), Path.Combine(mediu.DirChei, CheieCopii.NumeFisier), null, rezerva, mediu.DirChei),
                scope.ServiceProvider.GetRequiredService<IFurnizorCheiCnp>());
            var copie = serviciu.FaCopie(null, "test");
            Assert.Empty(copie.ProblemeRezervaChei);
            Assert.Equal(pastrata, File.ReadAllText(Path.Combine(rezerva, "alfa.cheie")));
            Assert.True(File.Exists(Path.Combine(rezerva, CheieCopii.NumeFisier)));

            File.Delete(Path.Combine(mediu.DirChei, CheieCopii.NumeFisier));
            var e = Assert.Throws<CopieException>(() => serviciu.FaCopie(null, "test"));
            Assert.Contains(rezerva, e.Message);
            Assert.Single(CopieGasita.DinDosar(Path.Combine(dosar, "copii")));
        }
        finally
        {
            File.WriteAllText(cheieAlfa, pastrata);
            Directory.Delete(dosar, recursive: true);
            File.Delete(Path.Combine(mediu.DirChei, CheieCopii.NumeFisier));
        }
    }

    [Fact]
    public async Task Copia_se_face_se_verifica_si_reface_un_spital_sau_tot()
    {
        SariDacaLipsesc();
        var dosar = Directory.CreateTempSubdirectory("salarii_test_copii_").FullName;
        try
        {
            RezultatCopie copie;
            await using (var scope = mediu.Scope())
            {
                copie = Serviciu(scope, dosar).FaCopie(null, "test", new DateTime(2026, 12, 12, 2, 0, 0));
            }
            Assert.True(copie.CheieNoua);
            // catalogul primul, apoi toate spitalele (alte teste din grup pot fi creat și altele)
            Assert.Null(copie.Baze[0].CodSpital);
            Assert.Contains(copie.Baze, b => b.CodSpital == "alfa");
            Assert.Contains(copie.Baze, b => b.CodSpital == "beta");
            Assert.Equal([copie.Fisier], CopieGasita.DinDosar(dosar).Select(c => c.Fisier));
            Assert.Empty(Directory.GetFiles(dosar, "*.partial"));
            // nimic necriptat: numele persoanelor din baze nu apar în fișier
            Assert.Equal(-1, File.ReadAllBytes(copie.Fisier).AsSpan().IndexOf("TEST"u8));

            // după copie: o persoană nouă în alfa și în beta, iar spitalul beta își schimbă numele (în catalog)
            await using (var scope = mediu.Scope())
            {
                AdaugaPersoana(scope, "alfa");
                AdaugaPersoana(scope, "beta");
                var catalog = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
                catalog.Spitale.Single(s => s.Cod == "beta").Nume = "Nume schimbat după copie";
                catalog.SaveChanges();
                Assert.Equal(3, Persoane(scope, "alfa"));
            }

            await using (var scope = mediu.Scope())
            {
                var serviciu = Serviciu(scope, dosar);
                Assert.Equal(copie.Baze, serviciu.Verifica(copie.Fisier).Baze);

                // proba: se reface tot în baze separate, care apoi se șterg; datele de acum nu se schimbă
                var proba = serviciu.Reface(copie.Fisier, null, proba: true);
                Assert.Contains(proba, m => m.StartsWith("Proba a reușit"));
                Assert.Equal(3, Persoane(scope, "alfa"));
                Assert.False(await mediu.BazaExista(mediu.NumeBaza("alfa") + "_refacere"));

                // doar alfa: beta și catalogul rămân cu schimbările de după copie
                var mesaje = serviciu.Reface(copie.Fisier, "alfa");
                Assert.Contains(mesaje, m => m.Contains("„alfa” a fost refăcut"));
            }
            await using (var scope = mediu.Scope())
            {
                Assert.Equal(2, Persoane(scope, "alfa"));
                Assert.Equal(2, Persoane(scope, "beta"));
                Assert.Equal("Nume schimbat după copie", scope.ServiceProvider.GetRequiredService<CatalogDbContext>().Spitale.Single(s => s.Cod == "beta").Nume);

                // tot: și beta, și catalogul revin
                Serviciu(scope, dosar).Reface(copie.Fisier, null);
            }
            await using (var scope = mediu.Scope())
            {
                Assert.Equal(2, Persoane(scope, "alfa"));
                Assert.Equal(1, Persoane(scope, "beta"));
                Assert.Equal("Spitalul beta", scope.ServiceProvider.GetRequiredService<CatalogDbContext>().Spitale.Single(s => s.Cod == "beta").Nume);
            }
            Assert.False(await mediu.BazaExista(mediu.NumeBaza("alfa") + "_refacere"));
            Assert.False(await mediu.BazaExista(mediu.NumeBaza("beta") + "_refacere"));
        }
        finally
        {
            await Curata();
            Directory.Delete(dosar, recursive: true);
            File.Delete(Path.Combine(mediu.DirChei, CheieCopii.NumeFisier));
        }
    }

    [Fact]
    public async Task O_copie_stricata_nu_atinge_bazele_de_acum()
    {
        SariDacaLipsesc();
        long inceput;
        await using (var scope = mediu.Scope())
        {
            inceput = scope.ServiceProvider.GetRequiredService<CatalogDbContext>().JurnalCopii.Max(e => (long?)e.Id) ?? 0;
        }
        var dosar = Directory.CreateTempSubdirectory("salarii_test_copii_").FullName;
        try
        {
            string fisier;
            await using (var scope = mediu.Scope())
            {
                fisier = Serviciu(scope, dosar).FaCopie(null, "test").Fisier;
            }
            // un octet schimbat spre sfârșitul copiei (stricăciunea se descoperă abia când se ajunge la el)
            var octeti = File.ReadAllBytes(fisier);
            octeti[^40] ^= 0x01;
            File.WriteAllBytes(fisier, octeti);

            await using (var scope = mediu.Scope())
            {
                AdaugaPersoana(scope, "alfa");
                var serviciu = Serviciu(scope, dosar);
                Assert.Throws<CopieException>(() => serviciu.Verifica(fisier));
                Assert.Throws<CopieException>(() => serviciu.Reface(fisier, null));
                Assert.Throws<CopieException>(() => serviciu.Proba(fisier, "test"));

                // Jurnalul din catalog are copia bună, refacerea și proba nereușite; starea spune că proba nu a reușit.
                var jurnal = scope.ServiceProvider.GetRequiredService<CatalogDbContext>().JurnalCopii
                    .Where(e => e.Id > inceput).OrderBy(e => e.Id).ToList();
                Assert.Equal([(FelCopie.Copie, true), (FelCopie.Refacere, false), (FelCopie.Proba, false)],
                    jurnal.Select(e => (e.Fel, e.Reusita)).ToList());
                Assert.Equal(Path.GetFileName(fisier), jurnal[0].Fisier);
                Assert.Equal(new FileInfo(fisier).Length, jurnal[0].Octeti);
                Assert.Contains("deteriorată", jurnal[2].Mesaj);
                var stare = await serviciu.StareAsync(DateTimeOffset.UtcNow, TestContext.Current.CancellationToken);
                Assert.True(stare.Configurat);
                Assert.Equal(jurnal[0].Data, stare.UltimaCopie);
                // aici nu e ales dosarul de rezervă al cheilor, deci și avertismentul lui (auditul, C5)
                Assert.Equal([FelAvertismentCopii.ProbaNereusita, FelAvertismentCopii.RezervaChei], stare.Avertismente.Select(a => a.Fel));
            }
            await using (var scope = mediu.Scope())
            {
                Assert.Equal(3, Persoane(scope, "alfa"));
            }
            Assert.False(await mediu.BazaExista(mediu.NumeBaza("alfa") + "_refacere"));
        }
        finally
        {
            await Curata();
            Directory.Delete(dosar, recursive: true);
            File.Delete(Path.Combine(mediu.DirChei, CheieCopii.NumeFisier));
        }
    }

    [Fact]
    public async Task Cu_alta_cheie_CNP_decat_a_datelor_refacerea_se_opreste_inainte_sa_inlocuiasca_ceva()
    {
        SariDacaLipsesc();
        var dosar = Directory.CreateTempSubdirectory("salarii_test_copii_").FullName;
        var cheieBeta = Path.Combine(mediu.DirChei, "beta.cheie");
        var pastrata = File.ReadAllText(cheieBeta);
        try
        {
            await using var scope = mediu.Scope();
            var serviciu = Serviciu(scope, dosar);
            var fisier = serviciu.FaCopie(null, "test").Fisier;
            File.WriteAllText(cheieBeta, ProtectieCnp.CheieNoua());
            var e = Assert.Throws<CopieException>(() => serviciu.Reface(fisier, null, proba: true));
            Assert.Contains("„beta”", e.Message);
            Assert.False(await mediu.BazaExista(mediu.NumeBaza("alfa") + "_refacere"));
            Assert.False(await mediu.BazaExista(mediu.NumeBaza("beta") + "_refacere"));
        }
        finally
        {
            File.WriteAllText(cheieBeta, pastrata);
            Directory.Delete(dosar, recursive: true);
            File.Delete(Path.Combine(mediu.DirChei, CheieCopii.NumeFisier));
        }
    }

    [Fact]
    public async Task Fara_cheia_CNP_a_spitalului_refacerea_nu_incepe()
    {
        SariDacaLipsesc();
        var dosar = Directory.CreateTempSubdirectory("salarii_test_copii_").FullName;
        var cheieBeta = Path.Combine(mediu.DirChei, "beta.cheie");
        var mutata = cheieBeta + ".mutata";
        try
        {
            await using var scope = mediu.Scope();
            var serviciu = Serviciu(scope, dosar);
            var fisier = serviciu.FaCopie(null, "test").Fisier;
            File.Move(cheieBeta, mutata);
            var e = Assert.Throws<CopieException>(() => serviciu.Reface(fisier, null));
            Assert.Contains("beta", e.Message);
            Assert.False(await mediu.BazaExista(mediu.NumeBaza("alfa") + "_refacere"));
        }
        finally
        {
            if (File.Exists(mutata))
            {
                File.Move(mutata, cheieBeta);
            }
            Directory.Delete(dosar, recursive: true);
            File.Delete(Path.Combine(mediu.DirChei, CheieCopii.NumeFisier));
        }
    }
}
