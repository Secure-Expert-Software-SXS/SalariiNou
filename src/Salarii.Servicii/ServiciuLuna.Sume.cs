using Microsoft.EntityFrameworkCore;
using Salarii.Domeniu;

namespace Salarii.Servicii;

/// <summary>
/// Sumele lunii scrise de mână pentru un angajat (în programul vechi, câmpurile din fișa lunii): premii, diferențe de salariu
/// și de concediu medical, concediul de odihnă compensat, sporul suplimentar, diferențele la net și la bursă, corecțiile de
/// impozit și norma de hrană scrisă de mână. Stau în rândul contractului pentru lună (<see cref="ValoriLunaContract"/>).
/// </summary>
public sealed record SumeLunaDate(DateOnly Luna, decimal Premii, decimal Diferente, decimal CoCompensat, decimal ProcentSporSuplimentar,
    decimal SporSuplimentarFix, decimal DiferentaCMUnitate, decimal DiferentaCMAsigurari, decimal DiferenteNet, decimal DiferenteBursa,
    decimal ImpozitDiferenta, decimal ImpozitNormaHranaSuplimentar, bool NormaHranaManuala, decimal NormaHrana);

/// <param name="AreBursa">Angajatul are bursă de medic rezident (doar atunci se pot scrie diferențe la bursă).</param>
public sealed record SumeLunaDto(decimal Premii, decimal Diferente, decimal CoCompensat, decimal ProcentSporSuplimentar,
    decimal SporSuplimentarFix, decimal DiferentaCMUnitate, decimal DiferentaCMAsigurari, decimal DiferenteNet, decimal DiferenteBursa,
    decimal ImpozitDiferenta, decimal ImpozitNormaHranaSuplimentar, bool NormaHranaManuala, decimal NormaHrana, bool AreBursa);

public sealed partial class ServiciuLuna
{
    public LunaAngajat SalveazaSumeLuna(long marca, SumeLunaDate d)
    {
        var c = Contract(marca);
        var luna = LuniSpital.PrimaZiDinLuna(d.Luna);
        var v = new Validare();
        VerificaLunaDeschisa(v, luna, "luna");
        v.AruncaDacaAreProbleme();
        var rand = db.ValoriLuna.FirstOrDefault(x => x.ContractId == c.Id && x.Luna == luna);
        v.Verifica(rand is { Activ: true }, "luna", $"Marca {marca} nu e activă în {luna:MM.yyyy}: nu are salariu în această lună.");

        void Intregi(decimal suma, string camp) => v.Verifica(Lei.SuntIntregi(suma), camp, Lei.MesajIntregi);
        // Diferențele pot fi și negative (o sumă plătită în plus se scade); celelalte nu.
        foreach (var (suma, camp) in new[]
        {
            (d.Premii, "premii"), (d.CoCompensat, "coCompensat"), (d.SporSuplimentarFix, "sporSuplimentarFix"),
            (d.ImpozitNormaHranaSuplimentar, "impozitNormaHranaSuplimentar"), (d.NormaHrana, "normaHrana"),
        })
        {
            v.Verifica(suma >= 0, camp, "Suma nu poate fi negativă aici; doar diferențele pot avea minus.");
        }
        v.Verifica(d.ProcentSporSuplimentar is >= 0 and <= 100, "procentSporSuplimentar", "Procentul se scrie între 0 și 100.");
        foreach (var (suma, camp) in new[]
        {
            (d.Premii, "premii"), (d.Diferente, "diferente"), (d.CoCompensat, "coCompensat"), (d.SporSuplimentarFix, "sporSuplimentarFix"),
            (d.DiferentaCMUnitate, "diferentaCMUnitate"), (d.DiferentaCMAsigurari, "diferentaCMAsigurari"), (d.DiferenteNet, "diferenteNet"),
            (d.DiferenteBursa, "diferenteBursa"), (d.ImpozitDiferenta, "impozitDiferenta"),
            (d.ImpozitNormaHranaSuplimentar, "impozitNormaHranaSuplimentar"), (d.NormaHrana, "normaHrana"),
        })
        {
            Intregi(suma, camp);
        }
        v.Verifica(d.DiferenteBursa == 0 || c.TipBursaId is not null, "diferenteBursa",
            $"Marca {marca} nu are bursă de medic rezident (se alege în fișa angajatului).");
        v.Verifica(d.NormaHranaManuala || d.NormaHrana == 0, "normaHrana",
            "Bifați „Norma de hrană scrisă de mână” ca suma să fie folosită (altfel se calculează singură).");
        v.AruncaDacaAreProbleme();

        rand!.Premii = d.Premii;
        rand.Diferente = d.Diferente;
        rand.CoPlatit = d.CoCompensat;
        rand.ProcentSporSuplimentar = d.ProcentSporSuplimentar;
        rand.SporSuplimentarFix = d.SporSuplimentarFix;
        rand.DiferentaCMUnitate = d.DiferentaCMUnitate;
        rand.DiferentaCMAsigurari = d.DiferentaCMAsigurari;
        rand.DiferenteNet = d.DiferenteNet;
        rand.DiferenteBursa = d.DiferenteBursa;
        rand.ImpozitDiferenta = d.ImpozitDiferenta;
        rand.ImpozitNormaHranaSuplimentar = d.ImpozitNormaHranaSuplimentar;
        rand.NormaHranaManuala = d.NormaHranaManuala;
        rand.NormaHrana = d.NormaHranaManuala ? d.NormaHrana : 0;
        db.SaveChanges();
        return Rezultat(c, luna);
    }

    /// <summary>Sumele lunii, sau null dacă angajatul nu e activ în lună.</summary>
    private SumeLunaDto? SumeLuna(Contract c, DateOnly luna)
    {
        var r = db.ValoriLuna.AsNoTracking().FirstOrDefault(x => x.ContractId == c.Id && x.Luna == luna);
        return r is not { Activ: true }
            ? null
            : new SumeLunaDto(r.Premii, r.Diferente, r.CoPlatit, r.ProcentSporSuplimentar, r.SporSuplimentarFix, r.DiferentaCMUnitate,
                r.DiferentaCMAsigurari, r.DiferenteNet, r.DiferenteBursa, r.ImpozitDiferenta, r.ImpozitNormaHranaSuplimentar,
                r.NormaHranaManuala, r.NormaHrana, c.TipBursaId is not null);
    }
}
