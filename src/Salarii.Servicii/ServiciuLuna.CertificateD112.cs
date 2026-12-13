using Microsoft.EntityFrameworkCore;
using Salarii.Domeniu;

namespace Salarii.Servicii;

/// <summary>
/// Datele unui certificat medical care se declară în D112 (secțiunea D), dar nu schimbă banii: seria, numărul, data
/// acordării, CNP-ul copilului și codurile. Se pot corecta și într-o lună închisă, pentru o D112 rectificativă.
/// </summary>
/// <param name="DataInceputInitial">Prima zi a certificatului inițial, la un certificat în continuarea unuia care nu e în
/// program (D112: Data_CMI).</param>
public sealed record DateDeclarareCertificat(string Seria, string Numar, DateOnly? DataCertificat, string CnpCopil, string CodDiagnostic,
    string CodUrgenta, string CodBoalaContagioasa, string NrAvizMedicExpert, DateOnly? DataInceputInitial = null);

/// <summary>Un certificat medical plătit într-o lună, cu datele care se declară în D112.</summary>
/// <param name="CereCnpCopil">Tipul concediului cere CNP-ul copilului (îngrijirea copilului bolnav).</param>
/// <param name="CereDataInitial">E în continuarea unui certificat care nu e în program: data de început a celui inițial se
/// scrie de mână (<see cref="DataInceputInitial"/>).</param>
public sealed record CertificatD112Dto(long Id, long Marca, string Nume, string Tip, string CodIndemnizatie, DateOnly? DeLa, DateOnly? PanaLa,
    bool Continuare, string Seria, string Numar, DateOnly? DataCertificat, string CnpCopil, string CodDiagnostic, string CodUrgenta,
    string CodBoalaContagioasa, string NrAvizMedicExpert, bool CereCnpCopil, bool CereCodUrgenta, bool CereCodBoalaContagioasa,
    string SeriaInitial = "", string NumarInitial = "", bool CereDataInitial = false, DateOnly? DataInceputInitial = null);

public sealed partial class ServiciuLuna
{
    /// <summary>Certificatele medicale plătite în lună (cele care intră în D112 a lunii), în ordinea mărcilor.</summary>
    public List<CertificatD112Dto> CertificateD112(DateOnly luna)
    {
        var l = LuniSpital.PrimaZiDinLuna(luna);
        var tipuri = db.TipuriConcediuMedical.AsNoTracking().ToDictionary(t => t.Id);
        var contracte = db.Contracte.AsNoTracking().Select(c => new { c.Id, c.Marca, c.PersoanaId }).ToDictionary(c => c.Id);
        var persoane = db.Persoane.AsNoTracking().Select(p => new { p.Id, p.Nume, p.Prenume })
            .ToDictionary(p => p.Id, p => $"{p.Nume.Trim()} {p.Prenume.Trim()}");
        var certificate = db.CertificateMedicale.AsNoTracking().Where(m => m.LunaPlata == l).AsEnumerable()
            .Where(m => contracte.ContainsKey(m.ContractId)).ToList();
        // Certificatele inițiale din program ale persoanelor din listă (seria și numărul, pe persoană).
        var persoaneLuna = certificate.Select(m => contracte[m.ContractId].PersoanaId).ToHashSet();
        var contractePersoane = contracte.Values.Where(c => persoaneLuna.Contains(c.PersoanaId)).ToDictionary(c => c.Id, c => c.PersoanaId);
        var idContracte = contractePersoane.Keys.ToList();
        var inProgram = db.CertificateMedicale.AsNoTracking().Where(m => idContracte.Contains(m.ContractId))
            .Select(m => new { m.ContractId, m.Seria, m.Numar }).AsEnumerable()
            .Select(m => (contractePersoane[m.ContractId], m.Seria.Trim(), m.Numar.Trim())).ToHashSet();
        return certificate
            .Select(m =>
            {
                var c = contracte[m.ContractId];
                bool cereDataInitial = !m.Initial && m.SerieInitial.Trim() != "" && m.NumarInitial.Trim() != ""
                    && !inProgram.Contains((c.PersoanaId, m.SerieInitial.Trim(), m.NumarInitial.Trim()));
                var tip = m.TipConcediuMedicalId is { } t ? tipuri.GetValueOrDefault(t) : null;
                string categorie = tip?.Categorie ?? "";
                return new CertificatD112Dto(m.Id, c.Marca, persoane.GetValueOrDefault(c.PersoanaId, ""), tip?.Denumire.Trim() ?? "",
                    m.CodIndemnizatie.Trim(), m.DeLa, m.PanaLa, !m.Initial, m.Seria.Trim(), m.Numar.Trim(), m.DataCertificat,
                    m.CnpCopilCriptat is { Length: > 0 } cnp && protectie is not null ? protectie.Decripteaza(cnp) : "",
                    m.CodDiagnostic.Trim(), m.CodUrgenta.Trim(), m.CodBoalaContagioasa.Trim(), m.NrAvizMedicExpert.Trim(),
                    categorie.Contains("CopilBolnav", StringComparison.Ordinal), categorie.Contains("Urgenta", StringComparison.Ordinal),
                    categorie.Contains("BoalaInfectoContagioasa", StringComparison.Ordinal), m.SerieInitial.Trim(), m.NumarInitial.Trim(),
                    cereDataInitial, cereDataInitial ? DataInitialScrisa(m) : null);
            })
            .OrderBy(x => x.Marca).ThenBy(x => x.DeLa).ToList();
    }

    /// <summary>
    /// Corectează datele de declarat ale unui certificat, în orice lună (și închisă): banii nu se schimbă. Data acordării
    /// unui certificat inițial alege legea după care se socotește procentul; o dată care ar schimba-o nu se primește.
    /// </summary>
    public CertificatD112Dto CorecteazaCertificatD112(long id, DateDeclarareCertificat d)
    {
        var m = db.CertificateMedicale.SingleOrDefault(x => x.Id == id)
            ?? throw new CerereInvalidaException("Certificatul nu există (poate a fost șters). Reîncărcați pagina.");
        var tip = m.TipConcediuMedicalId is { } t ? db.TipuriConcediuMedical.AsNoTracking().SingleOrDefault(x => x.Id == t) : null;
        string categorie = tip?.Categorie ?? "";
        var v = new Validare();
        string seria = Text(d.Seria).ToUpperInvariant(), numar = Text(d.Numar);
        v.Verifica(seria.Length is > 0 and <= 7, "seria", "Scrieți seria certificatului (cel mult 7 caractere).");
        v.Verifica(numar.Length is > 0 and <= 10 && numar.All(char.IsAsciiDigit), "numar", "Scrieți numărul certificatului (cel mult 10 cifre).");
        if (seria.Length > 0 && numar.Length > 0)
        {
            var dublura = db.CertificateMedicale.AsNoTracking().Where(x => x.Id != id && x.Seria == seria && x.Numar == numar)
                .Select(x => db.Contracte.Where(c => c.Id == x.ContractId).Select(c => c.Marca).FirstOrDefault()).FirstOrDefault();
            v.Verifica(dublura == 0, "numar", $"Certificatul seria {seria} nr. {numar} e deja introdus (marca {dublura}).");
        }
        v.Verifica(d.DataCertificat is null || m.PanaLa is null || d.DataCertificat <= m.PanaLa, "dataCertificat",
            "Data acordării e după sfârșitul concediului.");
        v.Verifica(d.DataInceputInitial is null || m.DeLa is null || (d.DataInceputInitial < m.DeLa && d.DataInceputInitial >= m.DeLa.Value.AddYears(-2)),
            "dataInceputInitial", "Prima zi a certificatului inițial e o dată dinaintea acestui certificat.");
        if (m.Initial && d.DataCertificat is { } nou && nou != (m.DataCertificat ?? m.DeLa) && tip is not null)
        {
            var vechi = m.DataCertificat ?? m.DeLa ?? nou;
            string cod = tip.CodIndemnizatie.Trim();
            var grile = db.ProcenteConcediuMedical.AsNoTracking().Where(g => g.CodIndemnizatie == cod).ToList();
            string Grila(DateOnly z) => string.Join(",", grile.Where(g => g.ValabilDeLa <= z && (g.ValabilPanaLa ?? DateOnly.MaxValue) >= z)
                .Select(g => g.Id).Order());
            v.Verifica(Grila(vechi) == Grila(nou), "dataCertificat",
                "Cu această dată de acordare procentul indemnizației se socotește după alte reguli, deci s-ar schimba banii. "
                + "Corectați certificatul din luna de lucru sau prin diferențe la „Alte sume”.");
        }
        string cnpCopil = Cnp.Normalizeaza(d.CnpCopil);
        if (categorie.Contains("CopilBolnav", StringComparison.Ordinal))
        {
            v.Verifica(Cnp.Verifica(d.CnpCopil) is null, "cnpCopil",
                $"La îngrijirea copilului bolnav scrieți CNP-ul copilului. {Cnp.Verifica(d.CnpCopil)}".Trim());
        }
        else
        {
            v.Verifica(string.IsNullOrWhiteSpace(d.CnpCopil) || Cnp.Verifica(d.CnpCopil) is null, "cnpCopil", $"CNP-ul copilului: {Cnp.Verifica(d.CnpCopil)}");
        }
        v.Verifica(!categorie.Contains("Urgenta", StringComparison.Ordinal) || Text(d.CodUrgenta).Length > 0, "codUrgenta",
            "Scrieți codul de urgență medico-chirurgicală.");
        v.Verifica(!categorie.Contains("BoalaInfectoContagioasa", StringComparison.Ordinal) || Text(d.CodBoalaContagioasa).Length > 0,
            "codBoalaContagioasa", "Scrieți codul bolii infectocontagioase din grupa A.");
        v.AruncaDacaAreProbleme();
        if (cnpCopil.Length > 0 && protectie is null)
        {
            throw new InvalidOperationException("Serviciul lunii are nevoie de cheia CNP pentru CNP-ul copilului.");
        }

        // Certificatele în continuare țin seria și numărul celui inițial: se corectează odată cu el.
        if (m.Initial && (m.Seria.Trim() != seria || m.Numar.Trim() != numar))
        {
            string seriaVeche = m.Seria.Trim(), numarVechi = m.Numar.Trim();
            foreach (var x in db.CertificateMedicale.Where(x => x.ContractId == m.ContractId && !x.Initial).ToList()
                .Where(x => x.SerieInitial.Trim() == seriaVeche && x.NumarInitial.Trim() == numarVechi))
            {
                x.SerieInitial = seria;
                x.NumarInitial = numar;
            }
        }
        m.Seria = seria;
        m.Numar = numar;
        m.NrCertificat = long.TryParse(numar, out var nr) ? nr : 0;
        m.DataCertificat = d.DataCertificat ?? m.DataCertificat;
        m.CnpCopilCriptat = cnpCopil.Length > 0 ? protectie!.Cripteaza(cnpCopil) : null;
        m.CodDiagnostic = Text(d.CodDiagnostic);
        m.CodUrgenta = Text(d.CodUrgenta);
        m.CodBoalaContagioasa = Text(d.CodBoalaContagioasa);
        m.NrAvizMedicExpert = Text(d.NrAvizMedicExpert);
        // Prima zi a certificatului inițial care nu e în program: aceeași pe toate certificatele în continuarea lui.
        if (!m.Initial && d.DataInceputInitial is { } inceput)
        {
            string serie = m.SerieInitial.Trim(), nrInitial = m.NumarInitial.Trim();
            foreach (var x in db.CertificateMedicale.Where(x => x.ContractId == m.ContractId && !x.Initial).ToList()
                .Where(x => x.SerieInitial.Trim() == serie && x.NumarInitial.Trim() == nrInitial))
            {
                x.DataInceputInitial = inceput;
            }
            m.DataInceputInitial = inceput;
        }
        db.SaveChanges();
        return CertificateD112(m.LunaPlata ?? LuniSpital.PrimaZiDinLuna(m.DeLa ?? DateOnly.MinValue)).Single(x => x.Id == id);
    }

    /// <summary>Prima zi a certificatului inițial scrisă pe acest certificat sau pe altul în continuarea aceluiași inițial.</summary>
    private DateOnly? DataInitialScrisa(CertificatMedical m)
    {
        if (m.DataInceputInitial is { } d)
        {
            return d;
        }
        string serie = m.SerieInitial.Trim(), numar = m.NumarInitial.Trim();
        return db.CertificateMedicale.AsNoTracking().Where(x => x.ContractId == m.ContractId && x.DataInceputInitial != null)
            .AsEnumerable().Where(x => x.SerieInitial.Trim() == serie && x.NumarInitial.Trim() == numar)
            .Select(x => x.DataInceputInitial).FirstOrDefault();
    }
}
