using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Salarii.Domeniu;

namespace Salarii.Catalog;

/// <param name="Stare">„Activ”, „Blocat” (de administrator) sau „BlocatTemporar” (după prea multe parole greșite).</param>
/// <param name="AccesProvizoriu">Are parola provizorie și nu și-a ales încă una.</param>
/// <param name="EsteEu">Contul celui care se uită la listă (nu se poate bloca sau schimba singur).</param>
public sealed record ContSpitalDto(string Id, string Email, string NumeComplet, string Rol, string Stare, DateTimeOffset? BlocatPanaLa,
    bool AccesProvizoriu, bool EsteEu);

public sealed record ContNouDate(string? Email, string? NumeComplet, string? Rol);

public sealed record ContDate(string? NumeComplet, string? Rol);

/// <summary>Contul și parola provizorie, arătată o singură dată administratorului, ca s-o dea colegului.</summary>
public sealed record ContCuParolaDto(ContSpitalDto Cont, string ParolaProvizorie);

/// <summary>
/// Conturile unui spital, administrate de administratorul spitalului: adăugare (cu parolă provizorie), nume și rol,
/// blocare și deblocare, parolă provizorie nouă pentru cine și-a uitat-o. Nimic nu se șterge: un cont care nu mai
/// trebuie se blochează. Administratorul nu își poate schimba singur rolul și nu se poate bloca, deci spitalul are mereu
/// cel puțin un administrator activ.
/// </summary>
public sealed class ServiciuConturiSpital(UserManager<Utilizator> conturi)
{
    /// <summary>Cât e bună o parolă provizorie: după aceea administratorul dă una nouă (auditul, S8).</summary>
    public static readonly TimeSpan ValabilitateParolaProvizorie = TimeSpan.FromDays(7);

    /// <summary>Parola provizorie a expirat (cele date înainte de această regulă nu au data și nu expiră).</summary>
    public static bool ParolaProvizorieExpirata(Utilizator u) =>
        u.AccesProvizoriu && u.ParolaProvizorieDeLa is { } de && DateTimeOffset.UtcNow - de > ValabilitateParolaProvizorie;

    public const string Activ = "Activ";
    public const string Blocat = "Blocat";
    public const string BlocatTemporar = "BlocatTemporar";

    /// <summary>Blocarea de către administrator: fără sfârșit (blocarea după parole greșite ține doar câteva minute).</summary>
    private static readonly DateTimeOffset BlocatDefinitiv = DateTimeOffset.MaxValue;

    public async Task<List<ContSpitalDto>> ListaAsync(Spital spital, string idEu)
    {
        var lista = await conturi.Users.Where(u => u.SpitalId == spital.Id).OrderBy(u => u.NumeComplet).ThenBy(u => u.Email).ToListAsync();
        var rez = new List<ContSpitalDto>();
        foreach (var u in lista)
        {
            rez.Add(await DtoAsync(u, idEu));
        }
        return rez;
    }

    public async Task<ContCuParolaDto> AdaugaAsync(Spital spital, string idEu, ContNouDate d)
    {
        if (spital.DataStergere is not null)
        {
            throw new CerereInvalidaException("Datele acestui spital au fost șterse definitiv: nu i se mai fac conturi.");
        }
        var v = new Validare();
        string email = (d.Email ?? "").Trim();
        v.Verifica(email.Length > 0, "email", "Scrieți adresa de e-mail a colegului.");
        v.Verifica(email.Length == 0 || System.Net.Mail.MailAddress.TryCreate(email, out _), "email", "Adresa de e-mail nu e validă.");
        VerificaNumeSiRol(v, d.NumeComplet, d.Rol);
        if (!v.AreProbleme && await conturi.FindByEmailAsync(email) is not null)
        {
            v.Adauga("email", "Există deja un cont cu acest e-mail.");
        }
        v.AruncaDacaAreProbleme();

        string parola = ParolaProvizorie();
        var u = await conturi.CreeazaContAsync(email, d.NumeComplet!, parola, d.Rol!, spital);
        u.AccesProvizoriu = true;
        u.ParolaProvizorieDeLa = DateTimeOffset.UtcNow;
        Verifica(await conturi.UpdateAsync(u));
        return new ContCuParolaDto(await DtoAsync(u, idEu), parola);
    }

    public async Task<ContSpitalDto> ModificaAsync(Spital spital, string idEu, string id, ContDate d)
    {
        var u = await AlCelorlaltiAsync(spital, idEu, id, "Rolul și numele propriului cont le schimbă alt administrator al spitalului.");
        var v = new Validare();
        VerificaNumeSiRol(v, d.NumeComplet, d.Rol);
        v.AruncaDacaAreProbleme();

        u.NumeComplet = d.NumeComplet!.Trim();
        Verifica(await conturi.UpdateAsync(u));
        var roluri = await conturi.GetRolesAsync(u);
        if (!roluri.SequenceEqual([d.Rol!]))
        {
            Verifica(await conturi.RemoveFromRolesAsync(u, roluri));
            Verifica(await conturi.AddToRoleAsync(u, d.Rol!));
            // Rolul nou se aplică și sesiunilor deschise (în cel mult câteva minute).
            Verifica(await conturi.UpdateSecurityStampAsync(u));
        }
        return await DtoAsync(u, idEu);
    }

    /// <summary>Contul nu mai poate intra în program; sesiunile lui deschise se închid în câteva minute.</summary>
    public async Task<ContSpitalDto> BlocheazaAsync(Spital spital, string idEu, string id)
    {
        var u = await AlCelorlaltiAsync(spital, idEu, id, "Propriul cont nu se poate bloca.");
        Verifica(await conturi.SetLockoutEnabledAsync(u, true));
        Verifica(await conturi.SetLockoutEndDateAsync(u, BlocatDefinitiv));
        Verifica(await conturi.UpdateSecurityStampAsync(u));
        return await DtoAsync(u, idEu);
    }

    /// <summary>Contul poate intra din nou (și după blocarea pentru parole greșite).</summary>
    public async Task<ContSpitalDto> DeblocheazaAsync(Spital spital, string idEu, string id)
    {
        var u = await AlCelorlaltiAsync(spital, idEu, id, "Propriul cont nu se poate debloca de aici.");
        Verifica(await conturi.SetLockoutEndDateAsync(u, null));
        Verifica(await conturi.ResetAccessFailedCountAsync(u));
        return await DtoAsync(u, idEu);
    }

    /// <summary>
    /// O parolă provizorie nouă, pentru cine și-a uitat parola; cea veche nu mai merge, iar la intrare utilizatorul
    /// își alege una nouă. Blocarea pentru parole greșite se ridică.
    /// </summary>
    public async Task<ContCuParolaDto> ParolaNouaAsync(Spital spital, string idEu, string id)
    {
        var u = await AlCelorlaltiAsync(spital, idEu, id, "Propria parolă se schimbă din „Parola mea”.");
        string parola = ParolaProvizorie();
        Verifica(await conturi.RemovePasswordAsync(u));
        Verifica(await conturi.AddPasswordAsync(u, parola));
        u.AccesProvizoriu = true;
        u.ParolaProvizorieDeLa = DateTimeOffset.UtcNow;
        Verifica(await conturi.UpdateAsync(u));
        Verifica(await conturi.UpdateSecurityStampAsync(u));
        if (!EsteBlocatDeAdministrator(u))
        {
            Verifica(await conturi.SetLockoutEndDateAsync(u, null));
        }
        Verifica(await conturi.ResetAccessFailedCountAsync(u));
        return new ContCuParolaDto(await DtoAsync(u, idEu), parola);
    }

    public static bool EsteBlocatDeAdministrator(Utilizator u) => u.LockoutEnd is { } p && p > DateTimeOffset.UtcNow.AddYears(10);

    /// <summary>
    /// O parolă provizorie ușor de dictat: 16 litere mici și cifre, fără cele care se confundă (l, 1, o, 0, i),
    /// în grupe de câte 4 („k7mq-3xtp-9fhr-w2ce”).
    /// </summary>
    public static string ParolaProvizorie()
    {
        const string litere = "abcdefghjkmnpqrstuvwxyz23456789";
        while (true)
        {
            var c = Enumerable.Range(0, 16).Select(_ => litere[RandomNumberGenerator.GetInt32(litere.Length)]).ToArray();
            if (c.Distinct().Count() >= 6)
            {
                return string.Join("-", c.Chunk(4).Select(g => new string(g)));
            }
        }
    }

    private static void VerificaNumeSiRol(Validare v, string? nume, string? rol)
    {
        v.Verifica(!string.IsNullOrWhiteSpace(nume), "numeComplet", "Scrieți numele și prenumele colegului.");
        v.Verifica(rol is not null && Roluri.DeSpital.Contains(rol), "rol", "Alegeți rolul.");
    }

    private async Task<Utilizator> AlCelorlaltiAsync(Spital spital, string idEu, string id, string mesajEu)
    {
        var u = await conturi.FindByIdAsync(id);
        if (u is null || u.SpitalId != spital.Id)
        {
            throw new CerereInvalidaException("Contul nu există la acest spital. Reîncărcați pagina.");
        }
        if (u.Id == idEu)
        {
            throw new CerereInvalidaException(mesajEu);
        }
        return u;
    }

    private async Task<ContSpitalDto> DtoAsync(Utilizator u, string idEu)
    {
        var rol = (await conturi.GetRolesAsync(u)).FirstOrDefault() ?? "";
        string stare = EsteBlocatDeAdministrator(u) ? Blocat
            : u.LockoutEnd is { } p && p > DateTimeOffset.UtcNow ? BlocatTemporar
            : Activ;
        return new ContSpitalDto(u.Id, u.Email ?? "", u.NumeComplet, rol, stare, stare == BlocatTemporar ? u.LockoutEnd : null,
            u.AccesProvizoriu, u.Id == idEu);
    }

    private static void Verifica(IdentityResult r)
    {
        if (!r.Succeeded)
        {
            throw new CerereInvalidaException(string.Join(" ", r.Errors.Select(e => e.Description)));
        }
    }
}
