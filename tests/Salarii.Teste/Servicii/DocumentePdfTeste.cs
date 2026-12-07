using System.Diagnostics;
using PdfSharp.Pdf.IO;
using Salarii.Servicii;
using Salarii.Servicii.Documente;

namespace Salarii.Teste.Servicii;

/// <summary>
/// Documentele PDF fără bază de date: un stat de plată mare (cât un spital de ~1.100 de angajați) încape pe pagini A4
/// orizontale cu antetul repetat și se face repede. Numele și sumele sunt inventate.
/// </summary>
public sealed class DocumentePdfTeste(ITestOutputHelper iesire)
{
    private static RandStat Rand(long marca, string nume, decimal brut) => new(marca, nume, "Asistent medical", brut, 22, brut, 0, 0, 0, 0, 0, 0, 0, 0,
        brut, Math.Round(brut * 0.25m), Math.Round(brut * 0.10m), 0, 300, 50, brut - Math.Round(brut * 0.35m) - 350, brut - Math.Round(brut * 0.35m) - 350, 0);

    private static RandStat Total(string titlu, IReadOnlyList<RandStat> r) => new(0, titlu, "", r.Sum(x => x.SalariuTarifar), 0,
        r.Sum(x => x.SalariuBaza), 0, 0, 0, 0, 0, 0, 0, 0, r.Sum(x => x.VenitBrut), r.Sum(x => x.Cas), r.Sum(x => x.Cass), 0,
        r.Sum(x => x.Impozit), r.Sum(x => x.Retineri), r.Sum(x => x.DePlata), r.Sum(x => x.Card), 0);

    [Fact]
    public void Statul_unui_spital_mare_are_multe_pagini_si_se_face_repede()
    {
        long marca = 0;
        var grupe = Enumerable.Range(1, 40).Select(g =>
        {
            var randuri = Enumerable.Range(1, 28).Select(i => Rand(++marca, $"NUME{marca} Prenume", 4000 + marca * 7)).ToList();
            return new GrupaStat($"Secția {g}", randuri, Total($"Total Secția {g}", randuri));
        }).ToList();
        var stat = new StatDePlata(new DateOnly(2026, 9, 1), DateTimeOffset.Now, grupe,
            Total("Total general", grupe.SelectMany(g => g.Randuri).ToList()), []);
        var antet = new AntetDocument("Spitalul de test", "Str. Testului 1", [("Manager", "Ion Pavel"), ("", ""), ("Întocmit", "Ana Dinu"), ("", "")]);

        var ceas = Stopwatch.StartNew();
        byte[] pdf = StatPlataPdf.Scrie(stat, antet);
        iesire.WriteLine($"{marca} angajați: {pdf.Length / 1024} KB în {ceas.ElapsedMilliseconds} ms");
        // Primele trei secții (câteva pagini), ca să poată fi văzute de om: în dosarul temporar.
        var mic = stat with { Grupe = grupe.Take(3).ToList(), Total = Total("Total general", grupe.Take(3).SelectMany(g => g.Randuri).ToList()) };
        File.WriteAllBytes(Path.Combine(Path.GetTempPath(), "salarii_stat_trei_sectii.pdf"), StatPlataPdf.Scrie(mic, antet));

        using var flux = new MemoryStream(pdf);
        int pagini = PdfReader.Open(flux, PdfDocumentOpenMode.Import).PageCount;
        iesire.WriteLine($"{pagini} pagini");
        // 1.120 de rânduri pe două linii, plus titlurile și totalurile secțiilor: câteva zeci de pagini.
        Assert.InRange(pagini, 40, 120);
        Assert.True(ceas.Elapsed < TimeSpan.FromSeconds(60), $"Statul s-a făcut în {ceas.Elapsed}.");
    }
}
