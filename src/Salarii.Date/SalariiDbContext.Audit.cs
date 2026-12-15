namespace Salarii.Date;

// Jurnalul de audit al bazei spitalului (logica e în JurnalizareAudit, comună cu catalogul).
public partial class SalariiDbContext
{
    private JurnalizareAudit? _audit;
    private JurnalizareAudit Audit => _audit ??= new JurnalizareAudit(this);

    /// <summary>Utilizatorul care face modificările (se completează din autentificare; implicit „sistem”).</summary>
    public string Utilizator { get => Audit.Utilizator; set => Audit.Utilizator = value; }

    /// <summary>
    /// Se oprește doar la importul inițial din programul vechi (zeci de mii de rânduri), care scrie în schimb un singur
    /// rând de jurnal cu rezumatul importului.
    /// </summary>
    public bool AuditActiv { get => Audit.Activ; set => Audit.Activ = value; }

    public override int SaveChanges(bool acceptAllChangesOnSuccess) =>
        SalveazaCuBlocare(() => Audit.Salveaza(base.SaveChanges, acceptAllChangesOnSuccess));

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default) =>
        SalveazaCuBlocareAsync(() => Audit.SalveazaAsync(base.SaveChangesAsync, acceptAllChangesOnSuccess, cancellationToken), cancellationToken);
}
