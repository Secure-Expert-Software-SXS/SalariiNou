using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace Salarii.Api;

/// <summary>Când expiră certificatul https al programului; peste <see cref="ZileAvertisment"/> zile nu se spune nimic.</summary>
public sealed record StareCertificat(DateTimeOffset ExpiraLa, int ZileRamase);

/// <summary>
/// Certificatul https din setări (<c>Kestrel:Endpoints:Https:Certificate:Path</c>, pus de instalare): după expirare
/// browserele nu mai deschid programul. Administratorii sunt avertizați cu o lună înainte, iar la pornire se scrie și în
/// jurnalul Windows (auditul, R15). Fără certificat în setări (dezvoltare, cloud în spatele unui proxy), nimic.
/// </summary>
public static class CertificatHttps
{
    public const int ZileAvertisment = 30;

    private static DateTimeOffset? _expiraLa;
    private static string? _citit;

    public static StareCertificat? Stare(IConfiguration config, DateTimeOffset acum)
    {
        string? cale = config["Kestrel:Endpoints:Https:Certificate:Path"];
        if (string.IsNullOrEmpty(cale) || !File.Exists(cale))
        {
            return null;
        }
        // Se citește o singură dată pe fișier (certificatul se schimbă doar cu repornirea programului).
        if (_citit != cale)
        {
            try
            {
                using var cert = X509CertificateLoader.LoadPkcs12FromFile(cale, config["Kestrel:Endpoints:Https:Certificate:Password"],
                    X509KeyStorageFlags.EphemeralKeySet);
                _expiraLa = new DateTimeOffset(cert.NotAfter.ToUniversalTime(), TimeSpan.Zero);
            }
            catch (CryptographicException)
            {
                _expiraLa = null;
            }
            _citit = cale;
        }
        if (_expiraLa is not { } la)
        {
            return null;
        }
        int zile = (int)Math.Floor((la - acum).TotalDays);
        return zile <= ZileAvertisment ? new StareCertificat(la, Math.Max(zile, 0)) : null;
    }

    /// <summary>La pornire: dacă certificatul expiră curând, un avertisment în jurnalul programului (jurnalul Windows la spital).</summary>
    public static void VerificaLaPornire(WebApplication app)
    {
        if (Stare(app.Configuration, DateTimeOffset.UtcNow) is { } s)
        {
            app.Logger.LogWarning("Certificatul https al programului expiră pe {Data:dd.MM.yyyy} (peste {Zile} zile). Pașii de înlocuire: CITESTE.md, „Certificatul https”.",
                s.ExpiraLa.ToLocalTime(), s.ZileRamase);
        }
    }
}
