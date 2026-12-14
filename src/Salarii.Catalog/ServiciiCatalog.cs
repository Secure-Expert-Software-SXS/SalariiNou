using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Salarii.Date;
using Salarii.Domeniu;

namespace Salarii.Catalog;

/// <summary>Cine face modificarea (pentru jurnalul de audit al catalogului).</summary>
public interface IUtilizatorAudit
{
    string Nume { get; }
}

public sealed class UtilizatorAuditFix(string nume) : IUtilizatorAudit
{
    public string Nume => nume;
}

/// <summary>
/// Înregistrarea comună a catalogului, folosită și de API, și de consola de administrare: baza catalogului, conturile
/// (ASP.NET Identity, cu regulile de parolă și blocare de mai jos), cheile CNP, serviciul spitalelor și copiile de siguranță.
/// Configurarea se citește abia când e nevoie de ea, din <paramref name="setare"/>.
/// </summary>
public static class ServiciiCatalog
{
    public const int LungimeMinimaParola = 12;
    public const int IncercariGresitePanaLaBlocare = 5;
    public static readonly TimeSpan DurataBlocare = TimeSpan.FromMinutes(15);

    public static IdentityBuilder AdaugaCatalog(this IServiceCollection s, Func<IServiceProvider, Func<string, string?>> setare)
    {
        s.AddSingleton(sp => OptiuniSalarii.DinConfigurare(setare(sp)));
        s.AddSingleton(sp => FurnizorCheiCnp.DinConfigurare(setare(sp)));
        s.AddScoped(sp =>
        {
            var db = new CatalogDbContext(sp.GetRequiredService<OptiuniSalarii>().OptiuniCatalog());
            if (sp.GetService<IUtilizatorAudit>() is { } audit)
            {
                db.UtilizatorDin(() => audit.Nume);
            }
            return db;
        });
        s.AddScoped<ServiciuSpitale>();
        s.AddScoped<ServiciuConturiSpital>();
        s.AddScoped<ServiciuAdministrare>();
        s.AddScoped<ServiciuParametriCentrali>();
        s.AddSingleton(sp => Copii.OptiuniCopii.DinConfigurare(setare(sp)));
        s.AddScoped<Copii.ServiciuCopii>();

        return s.AddIdentityCore<Utilizator>(o =>
            {
                // Lungimea contează mai mult decât combinațiile de caractere (recomandarea actuală NIST).
                o.Password.RequiredLength = LungimeMinimaParola;
                o.Password.RequiredUniqueChars = 4;
                o.Password.RequireDigit = false;
                o.Password.RequireLowercase = false;
                o.Password.RequireUppercase = false;
                o.Password.RequireNonAlphanumeric = false;
                o.Lockout.AllowedForNewUsers = true;
                o.Lockout.MaxFailedAccessAttempts = IncercariGresitePanaLaBlocare;
                o.Lockout.DefaultLockoutTimeSpan = DurataBlocare;
                o.User.RequireUniqueEmail = true;
            })
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<CatalogDbContext>();
    }

    /// <summary>Creează un cont (numele de utilizator = e-mailul) cu un rol; erorile Identity devin un mesaj clar.</summary>
    public static async Task<Utilizator> CreeazaContAsync(
        this UserManager<Utilizator> conturi, string email, string numeComplet, string parola, string rol, Spital? spital)
    {
        if (!Roluri.Toate.Contains(rol))
        {
            throw new CerereInvalidaException($"Rol necunoscut: „{rol}”.");
        }
        if ((rol == Roluri.SuperAdmin) != (spital is null))
        {
            throw new CerereInvalidaException(rol == Roluri.SuperAdmin
                ? "Super-adminul nu aparține unui spital."
                : "Un cont de spital trebuie să aparțină unui spital.");
        }
        var u = new Utilizator { UserName = email.Trim(), Email = email.Trim(), NumeComplet = numeComplet.Trim(), SpitalId = spital?.Id };
        Verifica(await conturi.CreateAsync(u, parola));
        Verifica(await conturi.AddToRoleAsync(u, rol));
        return u;
    }

    private static void Verifica(IdentityResult r)
    {
        if (!r.Succeeded)
        {
            throw new CerereInvalidaException(string.Join(" ", r.Errors.Select(e => TraducereEroare(e))));
        }
    }

    public static string TraducereEroare(IdentityError e) => e.Code switch
    {
        nameof(IdentityErrorDescriber.PasswordTooShort) => $"Parola trebuie să aibă cel puțin {LungimeMinimaParola} caractere.",
        nameof(IdentityErrorDescriber.PasswordRequiresUniqueChars) => "Parola trebuie să conțină cel puțin 4 caractere diferite.",
        nameof(IdentityErrorDescriber.DuplicateUserName) or nameof(IdentityErrorDescriber.DuplicateEmail) => "Există deja un cont cu acest e-mail.",
        nameof(IdentityErrorDescriber.InvalidEmail) => "Adresa de e-mail nu e validă.",
        _ => e.Description,
    };
}
