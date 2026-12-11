using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Salarii.Domeniu;

namespace Salarii.Date;

/// <summary>
/// Toate datele unui spital, în memorie: nomenclatoarele, parametrii, setările, calendarul și persoanele cu
/// contractele lor (inclusiv datele lunare și istoricul). Se obține din importul programului vechi sau din baza de
/// date și se scrie în baza de date dintr-o singură bucată.
/// </summary>
public sealed class DateSpital
{
    public List<Spor> Sporuri { get; init; } = [];
    public List<PlafonareSpor> PlafonariSporuri { get; init; } = [];
    public List<Functie> Functii { get; init; } = [];
    public List<LocMunca> LocuriMunca { get; init; } = [];
    public List<RegimLucru> RegimuriLucru { get; init; } = [];
    public List<TipConcediu> TipuriConcediu { get; init; } = [];
    public List<TipConcediuMedical> TipuriConcediuMedical { get; init; } = [];
    public List<TransaConcediuMedical> TranseConcediuMedical { get; init; } = [];
    public List<TipGarda> TipuriGarda { get; init; } = [];
    public List<OreLunareGarda> OreLunareGarda { get; init; } = [];
    public List<TipRetinere> TipuriRetinere { get; init; } = [];
    public List<Sindicat> Sindicate { get; init; } = [];
    public List<GradHandicap> GradeHandicap { get; init; } = [];
    public List<TipBursa> TipuriBursa { get; init; } = [];
    public List<Banca> Banci { get; init; } = [];
    public List<RandNotaContabila> RanduriNotaContabila { get; init; } = [];
    public List<Gradatie> Gradatii { get; init; } = [];
    public List<Grad> Grade { get; init; } = [];
    public List<TipPrima> TipuriPrima { get; init; } = [];

    public List<ParametruLegal> ParametriLegali { get; init; } = [];
    public List<TransaImpozit> GrilaImpozit { get; init; } = [];
    public List<ProcentConcediuMedical> ProcenteConcediuMedical { get; init; } = [];
    public List<TransaVechime> GrilaVechime { get; init; } = [];
    public List<Setare> Setari { get; init; } = [];
    public List<SetareProgramVechi> SetariProgramVechi { get; init; } = [];
    public List<ZiCalendar> Calendar { get; init; } = [];
    public List<LunaCalcul> Luni { get; init; } = [];

    public List<Persoana> Persoane { get; init; } = [];

    public IEnumerable<Contract> Contracte => Persoane.SelectMany(p => p.Contracte);

    /// <summary>Scrie totul într-o bază goală (o singură salvare, deci o singură tranzacție).</summary>
    public void ScrieIn(SalariiDbContext db)
    {
        db.Sporuri.AddRange(Sporuri);
        db.PlafonariSporuri.AddRange(PlafonariSporuri);
        db.Functii.AddRange(Functii);
        db.LocuriMunca.AddRange(LocuriMunca);
        db.RegimuriLucru.AddRange(RegimuriLucru);
        db.TipuriConcediu.AddRange(TipuriConcediu);
        db.TipuriConcediuMedical.AddRange(TipuriConcediuMedical);
        db.TranseConcediuMedical.AddRange(TranseConcediuMedical);
        db.TipuriGarda.AddRange(TipuriGarda);
        db.OreLunareGarda.AddRange(OreLunareGarda);
        db.TipuriRetinere.AddRange(TipuriRetinere);
        db.Sindicate.AddRange(Sindicate);
        db.GradeHandicap.AddRange(GradeHandicap);
        db.TipuriBursa.AddRange(TipuriBursa);
        db.Banci.AddRange(Banci);
        db.RanduriNotaContabila.AddRange(RanduriNotaContabila);
        db.Gradatii.AddRange(Gradatii);
        db.Grade.AddRange(Grade);
        db.TipuriPrima.AddRange(TipuriPrima);
        db.ParametriLegali.AddRange(ParametriLegali);
        db.GrilaImpozit.AddRange(GrilaImpozit);
        db.ProcenteConcediuMedical.AddRange(ProcenteConcediuMedical);
        db.GrilaVechime.AddRange(GrilaVechime);
        db.Setari.AddRange(Setari);
        db.SetariProgramVechi.AddRange(SetariProgramVechi);
        db.Calendar.AddRange(Calendar);
        db.Luni.AddRange(Luni);
        db.Persoane.AddRange(Persoane);
        db.SaveChanges();
    }

    /// <summary>Un rând de rezultat cu toate câmpurile, în afară de <see cref="RezultatLunaContract.RezultatComplet"/> („{}”).</summary>
    private static readonly Expression<Func<RezultatLunaContract, RezultatLunaContract>> FaraRezultatComplet = Proiectie();

    private static Expression<Func<RezultatLunaContract, RezultatLunaContract>> Proiectie()
    {
        var r = Expression.Parameter(typeof(RezultatLunaContract), "r");
        var campuri = typeof(RezultatLunaContract).GetProperties()
            .Where(x => x.CanWrite && x.Name != nameof(RezultatLunaContract.RezultatComplet))
            .Select(x => Expression.Bind(x, Expression.Property(r, x)));
        return Expression.Lambda<Func<RezultatLunaContract, RezultatLunaContract>>(
            Expression.MemberInit(Expression.New(typeof(RezultatLunaContract)), campuri), r);
    }

    /// <summary>
    /// Citește totul din baza de date. Listele care țin de ordinea din programul vechi se citesc în ordinea în care
    /// au fost introduse (Id crescător) sau după câmpul Ordine. Rezultatele lunilor se citesc fără rezultatul complet
    /// (vezi <see cref="FaraRezultatComplet"/>).
    /// </summary>
    public static DateSpital CitesteDin(SalariiDbContext db)
    {
        // Fiecare tabel se citește o dată, apoi rândurile se pun la contractul (persoana) lor: de câteva ori mai repede
        // decât aceleași date cerute împreună (Include), unde baza repetă legăturile pentru fiecare tabel.
        var persoane = db.Persoane.AsNoTracking().OrderBy(p => p.Id).ToList();
        var intretinere = db.PersoaneIntretinere.AsNoTracking().ToLookup(x => x.PersoanaId);
        var contracte = db.Contracte.AsNoTracking().ToLookup(x => x.PersoanaId);
        var incadrari = db.Incadrari.AsNoTracking().ToLookup(x => x.ContractId);
        var salarii = db.SalariiTarifare.AsNoTracking().ToLookup(x => x.ContractId);
        var sporuri = db.SporuriAcordate.AsNoTracking().ToLookup(x => x.ContractId);
        var referinta = db.ValoriReferinta.AsNoTracking().ToLookup(x => x.ContractId);
        var concedii = db.Concedii.AsNoTracking().ToLookup(x => x.ContractId);
        var certificate = db.CertificateMedicale.AsNoTracking().ToLookup(x => x.ContractId);
        var oreSpeciale = db.OreSpeciale.AsNoTracking().ToLookup(x => x.ContractId);
        var garzi = db.Garzi.AsNoTracking().ToLookup(x => x.ContractId);
        var prime = db.Prime.AsNoTracking().ToLookup(x => x.ContractId);
        var retineri = db.Retineri.AsNoTracking().ToLookup(x => x.ContractId);
        var ajutoare = db.AjutoareDeces.AsNoTracking().ToLookup(x => x.ContractId);
        var valoriLuna = db.ValoriLuna.AsNoTracking().ToLookup(x => x.ContractId);
        // Rezultatele lunilor calculate, fără rezultatul complet (JSON-ul, cel mai mare câmp al bazei, crește cu fiecare
        // lună): motorul folosește din lunile trecute doar câteva sume, iar documentele citesc rezultatul complet direct.
        var rezultate = db.Rezultate.AsNoTracking().Select(FaraRezultatComplet).ToLookup(r => r.ContractId);
        foreach (var p in persoane)
        {
            p.PersoaneIntretinere.AddRange(intretinere[p.Id]);
            p.Contracte.AddRange(contracte[p.Id]);
            foreach (var c in p.Contracte)
            {
                c.Incadrari.AddRange(incadrari[c.Id]);
                c.SalariiTarifare.AddRange(salarii[c.Id]);
                c.Sporuri.AddRange(sporuri[c.Id]);
                c.ValoriReferinta.AddRange(referinta[c.Id]);
                c.Concedii.AddRange(concedii[c.Id]);
                c.CertificateMedicale.AddRange(certificate[c.Id]);
                c.OreSpeciale.AddRange(oreSpeciale[c.Id]);
                c.Garzi.AddRange(garzi[c.Id]);
                c.Prime.AddRange(prime[c.Id]);
                c.Retineri.AddRange(retineri[c.Id]);
                c.AjutoareDeces.AddRange(ajutoare[c.Id]);
                c.ValoriLuna.AddRange(valoriLuna[c.Id]);
                c.Rezultate.AddRange(rezultate[c.Id]);
            }
        }
        foreach (var p in persoane)
        {
            p.PersoaneIntretinere.Sort((a, b) => a.Id.CompareTo(b.Id));
            p.Contracte.Sort((a, b) => a.Id.CompareTo(b.Id));
            foreach (var c in p.Contracte)
            {
                c.Incadrari.Sort((a, b) => a.ValabilDeLa.CompareTo(b.ValabilDeLa));
                c.SalariiTarifare.Sort((a, b) => (a.Ordine, a.Id).CompareTo((b.Ordine, b.Id)));
                c.Sporuri.Sort((a, b) => (a.Ordine, a.Id).CompareTo((b.Ordine, b.Id)));
                c.OreSpeciale.Sort((a, b) => (a.Ordine, a.Id).CompareTo((b.Ordine, b.Id)));
                c.Retineri.Sort((a, b) => (a.Ordine, a.Id).CompareTo((b.Ordine, b.Id)));
                c.ValoriReferinta.Sort((a, b) => a.Id.CompareTo(b.Id));
                c.Concedii.Sort((a, b) => a.Id.CompareTo(b.Id));
                c.CertificateMedicale.Sort((a, b) => a.Id.CompareTo(b.Id));
                c.Garzi.Sort((a, b) => a.Id.CompareTo(b.Id));
                c.Prime.Sort((a, b) => a.Id.CompareTo(b.Id));
                c.AjutoareDeces.Sort((a, b) => a.Id.CompareTo(b.Id));
                c.ValoriLuna.Sort((a, b) => a.Luna.CompareTo(b.Luna));
                c.Rezultate.Sort((a, b) => a.Luna.CompareTo(b.Luna));
            }
        }

        return new DateSpital
        {
            Sporuri = db.Sporuri.AsNoTracking().OrderBy(x => x.Id).ToList(),
            PlafonariSporuri = db.PlafonariSporuri.AsNoTracking().OrderBy(x => x.Id).ToList(),
            Functii = db.Functii.AsNoTracking().OrderBy(x => x.Id).ToList(),
            LocuriMunca = db.LocuriMunca.AsNoTracking().OrderBy(x => x.Id).ToList(),
            RegimuriLucru = db.RegimuriLucru.AsNoTracking().OrderBy(x => x.Id).ToList(),
            TipuriConcediu = db.TipuriConcediu.AsNoTracking().OrderBy(x => x.Id).ToList(),
            TipuriConcediuMedical = db.TipuriConcediuMedical.AsNoTracking().OrderBy(x => x.Id).ToList(),
            TranseConcediuMedical = db.TranseConcediuMedical.AsNoTracking().OrderBy(x => x.Id).ToList(),
            TipuriGarda = db.TipuriGarda.AsNoTracking().OrderBy(x => x.Id).ToList(),
            OreLunareGarda = db.OreLunareGarda.AsNoTracking().OrderBy(x => x.Id).ToList(),
            TipuriRetinere = db.TipuriRetinere.AsNoTracking().OrderBy(x => x.Id).ToList(),
            Sindicate = db.Sindicate.AsNoTracking().OrderBy(x => x.Id).ToList(),
            GradeHandicap = db.GradeHandicap.AsNoTracking().OrderBy(x => x.Id).ToList(),
            TipuriBursa = db.TipuriBursa.AsNoTracking().OrderBy(x => x.Id).ToList(),
            Banci = db.Banci.AsNoTracking().OrderBy(x => x.Id).ToList(),
            RanduriNotaContabila = db.RanduriNotaContabila.AsNoTracking().OrderBy(x => x.Id).ToList(),
            Gradatii = db.Gradatii.AsNoTracking().OrderBy(x => x.Id).ToList(),
            Grade = db.Grade.AsNoTracking().OrderBy(x => x.Id).ToList(),
            TipuriPrima = db.TipuriPrima.AsNoTracking().OrderBy(x => x.Id).ToList(),
            ParametriLegali = db.ParametriLegali.AsNoTracking().OrderBy(x => x.Id).ToList(),
            GrilaImpozit = db.GrilaImpozit.AsNoTracking().OrderBy(x => x.Id).ToList(),
            ProcenteConcediuMedical = db.ProcenteConcediuMedical.AsNoTracking().OrderBy(x => x.Id).ToList(),
            GrilaVechime = db.GrilaVechime.AsNoTracking().OrderBy(x => x.Ordine).ThenBy(x => x.Id).ToList(),
            Setari = db.Setari.AsNoTracking().OrderBy(x => x.Id).ToList(),
            SetariProgramVechi = db.SetariProgramVechi.AsNoTracking().OrderBy(x => x.Numar).ToList(),
            Calendar = db.Calendar.AsNoTracking().OrderBy(x => x.Data).ToList(),
            Luni = db.Luni.AsNoTracking().OrderBy(x => x.Luna).ToList(),
            Persoane = persoane,
        };
    }
}
