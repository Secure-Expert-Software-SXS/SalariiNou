using System.Security.Claims;
using Salarii.Catalog;
using Salarii.Servicii;

namespace Salarii.Api;

/// <summary>
/// Fiecare rol vede doar ce-i trebuie (GDPR; auditul, S3). Datele personale întregi (CNP-ul angajatului și al copiilor,
/// contul bancar, diagnosticul de pe certificatele medicale) le văd doar administratorul spitalului și salarizarea, care
/// le și introduc. Consultarea și contabilitatea văd CNP-ul ca „1********1234” și contul bancar doar cu ultimele 4 cifre,
/// fără codurile medicale. Plata pe card și declarațiile, care cer datele întregi, rămân cu regulile lor (politica
/// „SpitalDeclaratii”).
/// </summary>
public static class DatePersonaleProtejate
{
    public static bool VedeTot(ClaimsPrincipal u) => u.IsInRole(Roluri.AdministratorSpital) || u.IsInRole(Roluri.Salarizare);

    /// <summary>Prima cifră (sexul și secolul) și ultimele 4; restul ascuns.</summary>
    public static string Cnp(string cnp) => cnp.Length switch
    {
        0 => "",
        > 5 => $"{cnp[0]}{new string('*', cnp.Length - 5)}{cnp[^4..]}",
        _ => new string('*', cnp.Length),
    };

    /// <summary>Doar ultimele 4 caractere, ca pe un card.</summary>
    public static string Cont(string cont) => cont.Length > 4 ? $"{new string('*', cont.Length - 4)}{cont[^4..]}" : cont;

    public static FisaAngajat Fisa(FisaAngajat f, ClaimsPrincipal u) => VedeTot(u) ? f : f with
    {
        Persoana = f.Persoana with
        {
            Cnp = Cnp(f.Persoana.Cnp),
            PersoaneIntretinere = f.Persoana.PersoaneIntretinere.Select(p => p with { Cnp = Cnp(p.Cnp) }).ToList(),
        },
        Contract = f.Contract with { ContBancar = Cont(f.Contract.ContBancar) },
    };

    public static LunaAngajat Luna(LunaAngajat l, ClaimsPrincipal u) => VedeTot(u) ? l : l with
    {
        ConcediiMedicale = l.ConcediiMedicale
            .Select(c => c with { CodDiagnostic = "", CodUrgenta = "", CodBoalaContagioasa = "", CnpCopil = Cnp(c.CnpCopil) })
            .ToList(),
    };

    public static List<CertificatD112Dto> Certificate(List<CertificatD112Dto> lista, ClaimsPrincipal u) => VedeTot(u) ? lista : lista
        .Select(c => c with { CodDiagnostic = "", CodUrgenta = "", CodBoalaContagioasa = "", CnpCopil = Cnp(c.CnpCopil) })
        .ToList();
}
