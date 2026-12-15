using Microsoft.EntityFrameworkCore;
using Salarii.Domeniu;

namespace Salarii.Date;

// Lucrul a doi oameni în același timp (auditul, R1–R5). Operațiile pe toată luna (calculul, închiderea, indexarea...) iau
// blocarea spitalului în mod exclusiv; orice altă salvare o ia partajat. Deci un calcul nu citește date pe jumătate
// salvate și nicio salvare nu se strecoară între citirea datelor și rândul de jurnal al calculului.
public partial class SalariiDbContext
{
    // Cheile blocărilor PostgreSQL (pg_advisory_xact_lock cu două numere): (1, 0) e spitalul (fiecare spital are baza lui),
    // (2, contract) e un contract.

    /// <summary>
    /// Blocarea exclusivă a spitalului până la sfârșitul tranzacției în curs: celelalte salvări și operațiile pe lună
    /// așteaptă. Se ia la începutul tranzacției, înainte de verificări și de citirea datelor.
    /// </summary>
    public void BlocheazaSpitalul()
    {
        if (Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("Blocarea spitalului se ia într-o tranzacție.");
        }
        Database.ExecuteSqlRaw("select pg_advisory_xact_lock(1, 0)");
    }

    private int SalveazaCuBlocare(Func<int> salveaza)
    {
        if (!ChangeTracker.HasChanges())
        {
            return salveaza();
        }
        if (Database.CurrentTransaction is not null)
        {
            BlocarePartajata();
            return salveaza();
        }
        using var tranzactie = Database.BeginTransaction();
        BlocarePartajata();
        int n = salveaza();
        tranzactie.Commit();
        return n;
    }

    private async Task<int> SalveazaCuBlocareAsync(Func<Task<int>> salveaza, CancellationToken ct)
    {
        if (!ChangeTracker.HasChanges())
        {
            return await salveaza();
        }
        if (Database.CurrentTransaction is not null)
        {
            BlocarePartajata();
            return await salveaza();
        }
        await using var tranzactie = await Database.BeginTransactionAsync(ct);
        BlocarePartajata();
        int n = await salveaza();
        await tranzactie.CommitAsync(ct);
        return n;
    }

    private void BlocarePartajata()
    {
        // Același proces poate lua blocarea de mai multe ori (o operație pe lună, care are deja blocarea exclusivă, salvează și ea).
        Database.ExecuteSqlRaw("select pg_advisory_xact_lock_shared(1, 0)");
        VerificaRanduriNoi();
    }

    /// <summary>
    /// Un rând nou (salariu, pontaj, concediu, certificat medical, gardă) al unui contract existent: dacă între timp
    /// altcineva a salvat același rând (aceeași dată sau o perioadă care se suprapune), salvarea se oprește. Verificările
    /// din program s-au făcut pe datele citite la începutul cererii; aici se refac cu contractul blocat.
    /// </summary>
    private void VerificaRanduriNoi()
    {
        var noi = ChangeTracker.Entries().Where(e => e.State == EntityState.Added).ToList();
        if (noi.Count == 0)
        {
            return;
        }
        var contracteNoi = noi.Where(e => e.Entity is Contract).Select(e => ((Contract)e.Entity).Id).ToHashSet();
        bool ContractExistent(long id) => id > 0 && !contracteNoi.Contains(id);
        var cunoscute = ChangeTracker.Entries().Where(e => e.State != EntityState.Added && e.Entity is SalariuTarifarContract or
                OreSpecialeContract or ConcediuContract or CertificatMedical or GardaEfectuata)
            .Select(e => (e.Metadata.ClrType, Id: (long)e.Property("Id").CurrentValue!)).ToHashSet();
        bool Necunoscut<T>(long id) => !cunoscute.Contains((typeof(T), id));

        var blocate = new HashSet<long>();
        void Blocheaza(long contract)
        {
            if (blocate.Add(contract))
            {
                Database.ExecuteSql($"select pg_advisory_xact_lock(2, {unchecked((int)contract)})");
            }
        }

        foreach (var e in noi)
        {
            bool dublu = false;
            switch (e.Entity)
            {
                case SalariuTarifarContract s when ContractExistent(s.ContractId) && s.ValabilDeLa is { } de:
                    Blocheaza(s.ContractId);
                    dublu = SalariiTarifare.AsNoTracking().Where(x => x.ContractId == s.ContractId && x.ValabilDeLa == de)
                        .Select(x => x.Id).AsEnumerable().Any(Necunoscut<SalariuTarifarContract>);
                    break;
                case OreSpecialeContract o when ContractExistent(o.ContractId) && o.DeLa is { } de:
                    Blocheaza(o.ContractId);
                    dublu = OreSpeciale.AsNoTracking().Where(x => x.ContractId == o.ContractId && x.DeLa == de)
                        .Select(x => x.Id).AsEnumerable().Any(Necunoscut<OreSpecialeContract>);
                    break;
                case ConcediuContract k when ContractExistent(k.ContractId) && k.DeLa is { } de:
                    Blocheaza(k.ContractId);
                    dublu = SeSuprapune(k.ContractId, de, k.PanaLa ?? de, Necunoscut<ConcediuContract>, Necunoscut<CertificatMedical>);
                    break;
                case CertificatMedical m when ContractExistent(m.ContractId) && m.DeLa is { } de:
                    Blocheaza(m.ContractId);
                    dublu = SeSuprapune(m.ContractId, de, m.PanaLa ?? de, Necunoscut<ConcediuContract>, Necunoscut<CertificatMedical>);
                    break;
                case GardaEfectuata g when ContractExistent(g.ContractId) && g.Data is { } zi:
                    Blocheaza(g.ContractId);
                    dublu = Garzi.AsNoTracking().Where(x => x.ContractId == g.ContractId && x.Data == zi)
                        .Select(x => x.Id).AsEnumerable().Any(Necunoscut<GardaEfectuata>);
                    break;
            }
            if (dublu)
            {
                throw new ModificatIntreTimpException();
            }
        }
    }

    private bool SeSuprapune(long contract, DateOnly de, DateOnly pana, Func<long, bool> concediuNecunoscut, Func<long, bool> certificatNecunoscut) =>
        Concedii.AsNoTracking().Where(x => x.ContractId == contract && x.DeLa <= pana && (x.PanaLa ?? x.DeLa) >= de)
            .Select(x => x.Id).AsEnumerable().Any(concediuNecunoscut)
        || CertificateMedicale.AsNoTracking().Where(x => x.ContractId == contract && x.DeLa <= pana && (x.PanaLa ?? x.DeLa) >= de)
            .Select(x => x.Id).AsEnumerable().Any(certificatNecunoscut);
}
