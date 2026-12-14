using System.Buffers.Binary;
using System.Security.Cryptography;
using Salarii.Date;

namespace Salarii.Catalog.Copii;

/// <summary>O copie de siguranță care nu se poate citi: alt fișier, tăiată, deteriorată sau cu altă cheie.</summary>
public sealed class CopieException(string mesaj, Exception? cauza = null) : Exception(mesaj, cauza);

/// <summary>
/// Cheia copiilor de siguranță: un fișier separat de cheile CNP (32 de octeți aleatori, base64, ca ele). Fără ea, o copie
/// nu se poate citi; de aceea se păstrează pe stick, împreună cu cheile CNP, nu lângă copii.
/// </summary>
public static class CheieCopii
{
    public const string NumeFisier = "copii-de-siguranta.cheie";

    public static byte[] Citeste(string cale)
    {
        if (!File.Exists(cale))
        {
            throw new CopieException($"Lipsește cheia copiilor de siguranță ({cale}). Puneți fișierul înapoi de pe stick-ul cu chei.");
        }
        var cheie = ProtectieCnp.DinText(File.ReadAllText(cale));
        return cheie.Length == ProtectieCnp.LungimeCheie
            ? cheie
            : throw new CopieException($"Fișierul {cale} nu e o cheie a copiilor de siguranță.");
    }

    /// <summary>
    /// Cheia existentă sau, la prima copie, una nouă (o cheie existentă nu se înlocuiește niciodată). Dacă s-au mai făcut
    /// copii, o cheie lipsă e o greșeală de reparat, nu un motiv de cheie nouă: copiile vechi n-ar mai putea fi citite.
    /// </summary>
    /// <param name="existaCopii">S-au mai făcut copii de siguranță (cu cheia de până acum).</param>
    /// <param name="inRezerva">Unde e cheia în al doilea loc, dacă e acolo (pentru mesaj).</param>
    public static byte[] CitesteSauCreeaza(string cale, bool existaCopii, string? inRezerva, out bool noua)
    {
        noua = !File.Exists(cale);
        if (noua && existaCopii)
        {
            throw new CopieException($"Lipsește cheia copiilor de siguranță ({cale}), dar există copii făcute cu ea. Nu fac o cheie nouă: " +
                "copiile de până acum nu s-ar mai putea citi. Puneți fișierul înapoi " +
                (inRezerva is not null ? $"din dosarul de rezervă al cheilor ({inRezerva})." : "de pe stick-ul cu chei sau din dosarul de rezervă al cheilor."));
        }
        if (noua)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(cale))!);
            using var f = new FileStream(cale, FileMode.CreateNew, FileAccess.Write);
            using var w = new StreamWriter(f);
            w.Write(ProtectieCnp.CheieNoua());
        }
        return Citeste(cale);
    }
}

/// <summary>
/// Formatul fișierului criptat (AES-256-GCM pe blocuri, ca o copie mare să nu stea întreagă în memorie):
/// antetul „SALCOPIE”, versiunea, o sare aleatoare (din ea și din cheie se obține cheia fișierului, HKDF) și o amprentă a
/// cheii fișierului (ca o cheie greșită să se recunoască drept cheie greșită, nu drept copie stricată); apoi blocuri
/// [ultimul? 1 octet][lungime 4][text criptat][etichetă 16]. Fiecare bloc are numărul lui în nonce, iar antetul și
/// semnul „ultimul bloc” sunt autentificate: un bloc schimbat, mutat, scos sau o copie tăiată se descoperă la citire.
/// </summary>
internal static class FormatCriptare
{
    public static ReadOnlySpan<byte> Magic => "SALCOPIE"u8;
    public const byte Versiune = 1;
    public const int LungimeSare = 16;
    public const int LungimeAmprenta = 16;
    public const int LungimeAntet = 8 + 1 + LungimeSare + LungimeAmprenta;
    public const int MarimeBloc = 1 << 20;
    public const int LungimeEticheta = 16;

    public static byte[] CheieFisier(byte[] cheie, ReadOnlySpan<byte> sare) =>
        HKDF.DeriveKey(HashAlgorithmName.SHA256, cheie, 32, sare.ToArray(), "salarii-copie-v1"u8.ToArray());

    public static byte[] Amprenta(byte[] cheieFisier) =>
        HMACSHA256.HashData(cheieFisier, "salarii-copie-amprenta"u8)[..LungimeAmprenta];

    public static byte[] Nonce(long numar)
    {
        var n = new byte[12];
        BinaryPrimitives.WriteInt64BigEndian(n.AsSpan(4), numar);
        return n;
    }

    public static byte[] DateAutentificate(byte[] antet, bool ultimul)
    {
        var a = new byte[antet.Length + 1];
        antet.CopyTo(a, 0);
        a[^1] = ultimul ? (byte)1 : (byte)0;
        return a;
    }
}

/// <summary>Scrie o copie criptată; blocul final se scrie la <see cref="Stream.Dispose()"/>.</summary>
public sealed class FluxCriptare : Stream
{
    private readonly Stream _destinatie;
    private readonly bool _lasaDeschis;
    private readonly AesGcm _aes;
    private readonly byte[] _antet;
    private readonly byte[] _bloc = new byte[FormatCriptare.MarimeBloc];
    private int _ocupat;
    private long _numar;
    private bool _incheiat;

    public FluxCriptare(Stream destinatie, byte[] cheie, bool lasaDeschis = false)
    {
        _destinatie = destinatie;
        _lasaDeschis = lasaDeschis;
        var sare = RandomNumberGenerator.GetBytes(FormatCriptare.LungimeSare);
        var cheieFisier = FormatCriptare.CheieFisier(cheie, sare);
        _aes = new AesGcm(cheieFisier, FormatCriptare.LungimeEticheta);
        _antet = [.. FormatCriptare.Magic, FormatCriptare.Versiune, .. sare, .. FormatCriptare.Amprenta(cheieFisier)];
        _destinatie.Write(_antet);
    }

    public override void Write(byte[] buffer, int offset, int count) => Write(buffer.AsSpan(offset, count));

    public override void Write(ReadOnlySpan<byte> date)
    {
        ObjectDisposedException.ThrowIf(_incheiat, this);
        while (date.Length > 0)
        {
            if (_ocupat == _bloc.Length)
            {
                ScrieBloc(ultimul: false);
            }
            int n = Math.Min(date.Length, _bloc.Length - _ocupat);
            date[..n].CopyTo(_bloc.AsSpan(_ocupat));
            _ocupat += n;
            date = date[n..];
        }
    }

    private void ScrieBloc(bool ultimul)
    {
        var text = _bloc.AsSpan(0, _ocupat);
        var criptat = new byte[_ocupat];
        var eticheta = new byte[FormatCriptare.LungimeEticheta];
        _aes.Encrypt(FormatCriptare.Nonce(_numar++), text, criptat, eticheta, FormatCriptare.DateAutentificate(_antet, ultimul));
        Span<byte> cap = stackalloc byte[5];
        cap[0] = ultimul ? (byte)1 : (byte)0;
        BinaryPrimitives.WriteInt32LittleEndian(cap[1..], _ocupat);
        _destinatie.Write(cap);
        _destinatie.Write(criptat);
        _destinatie.Write(eticheta);
        _ocupat = 0;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && !_incheiat)
        {
            ScrieBloc(ultimul: true);
            _incheiat = true;
            _destinatie.Flush();
            _aes.Dispose();
            if (!_lasaDeschis)
            {
                _destinatie.Dispose();
            }
        }
        base.Dispose(disposing);
    }

    public override void Flush() { }
    public override bool CanRead => false;
    public override bool CanSeek => false;
    public override bool CanWrite => !_incheiat;
    public override long Length => throw new NotSupportedException();
    public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
    public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();
}

/// <summary>Citește o copie criptată; orice schimbare, tăietură sau cheie greșită dă <see cref="CopieException"/>.</summary>
public sealed class FluxDecriptare : Stream
{
    private readonly Stream _sursa;
    private readonly bool _lasaDeschis;
    private readonly AesGcm _aes;
    private readonly byte[] _antet;
    private byte[] _bloc = [];
    private int _pozitie;
    private long _numar;
    private bool _ultimulCitit;

    public FluxDecriptare(Stream sursa, byte[] cheie, bool lasaDeschis = false)
    {
        _sursa = sursa;
        _lasaDeschis = lasaDeschis;
        _antet = new byte[FormatCriptare.LungimeAntet];
        if (!CitesteTot(_antet) || !_antet.AsSpan(0, 8).SequenceEqual(FormatCriptare.Magic))
        {
            throw new CopieException("Fișierul nu e o copie de siguranță a programului de salarizare.");
        }
        if (_antet[8] != FormatCriptare.Versiune)
        {
            throw new CopieException("Copia a fost făcută de o versiune mai nouă a programului; folosiți acea versiune ca s-o citiți.");
        }
        var sare = _antet.AsSpan(9, FormatCriptare.LungimeSare);
        var cheieFisier = FormatCriptare.CheieFisier(cheie, sare);
        if (!CryptographicOperations.FixedTimeEquals(FormatCriptare.Amprenta(cheieFisier), _antet.AsSpan(9 + FormatCriptare.LungimeSare)))
        {
            throw new CopieException("Cheia copiilor de siguranță nu e cea cu care s-a făcut copia (alt server sau altă cheie).");
        }
        _aes = new AesGcm(cheieFisier, FormatCriptare.LungimeEticheta);
    }

    public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));

    public override int Read(Span<byte> destinatie)
    {
        while (_pozitie == _bloc.Length)
        {
            if (_ultimulCitit)
            {
                return 0;
            }
            CitesteBloc();
        }
        int n = Math.Min(destinatie.Length, _bloc.Length - _pozitie);
        _bloc.AsSpan(_pozitie, n).CopyTo(destinatie);
        _pozitie += n;
        return n;
    }

    private void CitesteBloc()
    {
        Span<byte> cap = stackalloc byte[5];
        if (!CitesteTot(cap))
        {
            throw new CopieException("Copia e incompletă: fișierul a fost tăiat (de exemplu, copierea lui nu s-a terminat).");
        }
        bool ultimul = cap[0] switch
        {
            0 => false,
            1 => true,
            _ => throw new CopieException("Copia e deteriorată: fișierul a fost modificat."),
        };
        int lungime = BinaryPrimitives.ReadInt32LittleEndian(cap[1..]);
        if (lungime is < 0 or > FormatCriptare.MarimeBloc)
        {
            throw new CopieException("Copia e deteriorată: fișierul a fost modificat.");
        }
        var criptat = new byte[lungime];
        var eticheta = new byte[FormatCriptare.LungimeEticheta];
        if (!CitesteTot(criptat) || !CitesteTot(eticheta))
        {
            throw new CopieException("Copia e incompletă: fișierul a fost tăiat (de exemplu, copierea lui nu s-a terminat).");
        }
        var text = new byte[lungime];
        try
        {
            _aes.Decrypt(FormatCriptare.Nonce(_numar++), criptat, eticheta, text, FormatCriptare.DateAutentificate(_antet, ultimul));
        }
        catch (AuthenticationTagMismatchException e)
        {
            throw new CopieException("Copia e deteriorată: fișierul a fost modificat sau stricat pe disc.", e);
        }
        _bloc = text;
        _pozitie = 0;
        if (ultimul)
        {
            _ultimulCitit = true;
            if (_sursa.ReadByte() != -1)
            {
                throw new CopieException("Copia e deteriorată: după sfârșitul ei urmează alte date.");
            }
        }
    }

    private bool CitesteTot(Span<byte> tinta)
    {
        int citit = 0;
        while (citit < tinta.Length)
        {
            int n = _sursa.Read(tinta[citit..]);
            if (n == 0)
            {
                return false;
            }
            citit += n;
        }
        return true;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _aes?.Dispose();
            if (!_lasaDeschis)
            {
                _sursa.Dispose();
            }
        }
        base.Dispose(disposing);
    }

    public override void Flush() { }
    public override bool CanRead => true;
    public override bool CanSeek => false;
    public override bool CanWrite => false;
    public override long Length => throw new NotSupportedException();
    public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
}
