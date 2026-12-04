using System.Security.Cryptography;
using System.Text;
using Salarii.Domeniu;

namespace Salarii.Date;

/// <summary>Cheia CNP lipsește, e greșită sau valoarea criptată a fost modificată.</summary>
public sealed class CheieCnpException(string mesaj, Exception? cauza = null) : Exception(mesaj, cauza);

/// <summary>
/// Criptarea CNP-urilor (AES-256-GCM) și amprenta lor (HMAC-SHA256), cu două chei obținute (HKDF) dintr-o cheie
/// principală a spitalului. Cheia principală stă în afara bazei de date: <c>CHEIE_CNP</c> (base64) sau fișierul din
/// <c>CHEIE_CNP_FISIER</c>. Vezi docs/08-model-date.md, „Cheia CNP”.
/// </summary>
public sealed class ProtectieCnp
{
    public const int LungimeCheie = 32;
    private const byte Versiune = 1;
    private const int LungimeNonce = 12;
    private const int LungimeEticheta = 16;

    private readonly byte[] _cheieCriptare;
    private readonly byte[] _cheieAmprenta;

    public ProtectieCnp(byte[] cheiePrincipala)
    {
        if (cheiePrincipala.Length != LungimeCheie)
        {
            throw new CheieCnpException($"Cheia CNP trebuie să aibă {LungimeCheie} de octeți (are {cheiePrincipala.Length}).");
        }
        _cheieCriptare = HKDF.DeriveKey(HashAlgorithmName.SHA256, cheiePrincipala, LungimeCheie, info: "salarii-cnp-criptare-v1"u8.ToArray());
        _cheieAmprenta = HKDF.DeriveKey(HashAlgorithmName.SHA256, cheiePrincipala, LungimeCheie, info: "salarii-cnp-amprenta-v1"u8.ToArray());
    }

    /// <summary>Cheia din configurare, sau null dacă nu e setată.</summary>
    public static ProtectieCnp? DinConfigurare()
    {
        var text = ConfigurareLocala.Valoare("CHEIE_CNP");
        if (text is null && ConfigurareLocala.Valoare("CHEIE_CNP_FISIER") is { } fisier)
        {
            if (!File.Exists(fisier))
            {
                throw new CheieCnpException("Fișierul cu cheia CNP (CHEIE_CNP_FISIER) nu există.");
            }
            text = File.ReadAllText(fisier).Trim();
        }
        return text is null ? null : new ProtectieCnp(DinText(text));
    }

    /// <summary>Citește cheia din textul base64 (fără să o afișeze în mesajele de eroare).</summary>
    public static byte[] DinText(string base64)
    {
        try
        {
            return Convert.FromBase64String(base64.Trim());
        }
        catch (FormatException e)
        {
            throw new CheieCnpException("Cheia CNP nu e un text base64 valid.", e);
        }
    }

    /// <summary>O cheie principală nouă, aleatoare (base64), pentru un spital sau pentru dezvoltare.</summary>
    public static string CheieNoua() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(LungimeCheie));

    /// <summary>CNP-ul ca text: doar cifrele, fără spații (ex. din DBF vine ca număr).</summary>
    public static string Normalizeaza(string cnp) => new(cnp.Where(char.IsAsciiDigit).ToArray());

    public byte[] Cripteaza(string cnp)
    {
        var text = Encoding.ASCII.GetBytes(Normalizeaza(cnp));
        var rezultat = new byte[1 + LungimeNonce + LungimeEticheta + text.Length];
        rezultat[0] = Versiune;
        var nonce = rezultat.AsSpan(1, LungimeNonce);
        RandomNumberGenerator.Fill(nonce);
        using var aes = new AesGcm(_cheieCriptare, LungimeEticheta);
        aes.Encrypt(nonce, text, rezultat.AsSpan(1 + LungimeNonce + LungimeEticheta), rezultat.AsSpan(1 + LungimeNonce, LungimeEticheta));
        return rezultat;
    }

    public string Decripteaza(byte[] criptat)
    {
        if (criptat.Length < 1 + LungimeNonce + LungimeEticheta || criptat[0] != Versiune)
        {
            throw new CheieCnpException("Valoarea criptată a CNP-ului are un format necunoscut.");
        }
        var text = new byte[criptat.Length - 1 - LungimeNonce - LungimeEticheta];
        try
        {
            using var aes = new AesGcm(_cheieCriptare, LungimeEticheta);
            aes.Decrypt(criptat.AsSpan(1, LungimeNonce), criptat.AsSpan(1 + LungimeNonce + LungimeEticheta),
                criptat.AsSpan(1 + LungimeNonce, LungimeEticheta), text);
        }
        catch (AuthenticationTagMismatchException e)
        {
            throw new CheieCnpException("CNP-ul nu se poate decripta: cheia nu e cea a acestui spital sau datele au fost modificate.", e);
        }
        return Encoding.ASCII.GetString(text);
    }

    /// <summary>Amprenta CNP-ului: aceeași pentru același CNP, dar CNP-ul nu se poate afla din ea fără cheie.</summary>
    public byte[] Amprenta(string cnp) => HMACSHA256.HashData(_cheieAmprenta, Encoding.ASCII.GetBytes(Normalizeaza(cnp)));
}
