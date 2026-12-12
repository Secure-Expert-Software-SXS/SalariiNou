using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Salarii.Catalog.Copii;

/// <summary>O bază de date din copie: catalogul (fără cod) sau baza unui spital.</summary>
public sealed record BazaCopie(string Baza, string? CodSpital);

/// <summary>Ce conține o copie: când s-a făcut, cu ce versiune a programului și ce baze (în ordinea din fișier).</summary>
public sealed record ContinutCopie(DateTimeOffset Data, string Program, List<BazaCopie> Baze);

[JsonSerializable(typeof(ContinutCopie))]
internal sealed partial class JsonCopie : JsonSerializerContext;

/// <summary>
/// Ce se află în interiorul criptării: conținutul (JSON), apoi, pentru fiecare bază, numele și exportul ei
/// (formatul „custom” al lui pg_dump) în bucăți [lungime][octeți] încheiate cu lungimea 0, apoi octetul 0 la sfârșit.
/// Bucățile permit scrierea direct din pg_dump, fără fișiere necriptate pe disc.
/// </summary>
public sealed class ScriitorCopie(Stream iesire)
{
    private readonly BinaryWriter _w = new(iesire, Encoding.UTF8, leaveOpen: true);

    public void ScrieContinut(ContinutCopie continut) => _w.Write(JsonSerializer.Serialize(continut, JsonCopie.Default.ContinutCopie));

    /// <summary>Scrie baza: <paramref name="scrie"/> primește fluxul în care pune exportul.</summary>
    public long ScrieBaza(string baza, Action<Stream> scrie)
    {
        _w.Write((byte)1);
        _w.Write(baza);
        _w.Flush();
        using var bucati = new FluxBucati(iesire);
        scrie(bucati);
        bucati.Incheie();
        return bucati.Octeti;
    }

    public void Incheie()
    {
        _w.Write((byte)0);
        _w.Flush();
    }

    private sealed class FluxBucati(Stream iesire) : Stream
    {
        public long Octeti { get; private set; }

        public override void Write(byte[] buffer, int offset, int count) => Write(buffer.AsSpan(offset, count));

        public override void Write(ReadOnlySpan<byte> date)
        {
            if (date.Length == 0)
            {
                return;
            }
            Span<byte> lungime = stackalloc byte[4];
            System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(lungime, date.Length);
            iesire.Write(lungime);
            iesire.Write(date);
            Octeti += date.Length;
        }

        public void Incheie() => iesire.Write(new byte[4]);

        public override void Flush() { }
        public override bool CanRead => false;
        public override bool CanSeek => false;
        public override bool CanWrite => true;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
    }
}

/// <summary>Citește ce a scris <see cref="ScriitorCopie"/>, bază cu bază, fără să țină o bază întreagă în memorie.</summary>
public sealed class CititorCopie
{
    private readonly Stream _intrare;
    private readonly BinaryReader _r;
    private FluxBucati? _curent;

    public CititorCopie(Stream intrare)
    {
        _intrare = intrare;
        _r = new BinaryReader(intrare, Encoding.UTF8, leaveOpen: true);
        try
        {
            Continut = JsonSerializer.Deserialize(_r.ReadString(), JsonCopie.Default.ContinutCopie)
                ?? throw new CopieException("Copia e deteriorată: lipsește lista bazelor.");
        }
        catch (Exception e) when (e is EndOfStreamException or JsonException or FormatException)
        {
            throw new CopieException("Copia e deteriorată: lista bazelor nu se poate citi.", e);
        }
    }

    public ContinutCopie Continut { get; }

    /// <summary>Următoarea bază (numele ei și fluxul cu exportul), sau null la sfârșitul copiei.</summary>
    public (string Baza, Stream Date)? Urmatoarea()
    {
        if (_curent is not null)
        {
            _curent.CopyTo(Stream.Null);   // restul bazei de dinainte, dacă nu s-a citit
            _curent = null;
        }
        try
        {
            switch (_r.ReadByte())
            {
                case 0:
                    return null;
                case 1:
                    var baza = _r.ReadString();
                    _curent = new FluxBucati(_intrare);
                    return (baza, _curent);
                default:
                    throw new CopieException("Copia e deteriorată: structura ei nu e cea așteptată.");
            }
        }
        catch (EndOfStreamException e)
        {
            throw new CopieException("Copia e incompletă.", e);
        }
    }

    private sealed class FluxBucati(Stream intrare) : Stream
    {
        private int _ramas;
        private bool _sfarsit;

        public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));

        public override int Read(Span<byte> tinta)
        {
            if (_sfarsit || tinta.Length == 0)
            {
                return 0;
            }
            if (_ramas == 0)
            {
                Span<byte> lungime = stackalloc byte[4];
                intrare.ReadExactly(lungime);
                _ramas = System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(lungime);
                if (_ramas < 0)
                {
                    throw new CopieException("Copia e deteriorată: structura ei nu e cea așteptată.");
                }
                if (_ramas == 0)
                {
                    _sfarsit = true;
                    return 0;
                }
            }
            int n = intrare.Read(tinta[..Math.Min(tinta.Length, _ramas)]);
            if (n == 0)
            {
                throw new CopieException("Copia e incompletă.");
            }
            _ramas -= n;
            return n;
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
}

/// <summary>O copie găsită în dosarul copiilor (după nume: salarii-copie-AAAA-LL-ZZ_HHmmss.copie).</summary>
public sealed record CopieGasita(string Fisier, DateTime Data, long Octeti)
{
    public const string Prefix = "salarii-copie-";
    public const string Extensie = ".copie";
    private const string FormatData = "yyyy-MM-dd_HHmmss";

    public static string NumeFisier(DateTime data) => Prefix + data.ToString(FormatData, CultureInfo.InvariantCulture) + Extensie;

    public static List<CopieGasita> DinDosar(string dosar)
    {
        if (!Directory.Exists(dosar))
        {
            return [];
        }
        var gasite = new List<CopieGasita>();
        foreach (var f in Directory.EnumerateFiles(dosar, Prefix + "*" + Extensie))
        {
            var nume = Path.GetFileName(f);
            var data = nume[Prefix.Length..^Extensie.Length];
            if (DateTime.TryParseExact(data, FormatData, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d))
            {
                gasite.Add(new CopieGasita(f, d, new FileInfo(f).Length));
            }
        }
        return [.. gasite.OrderByDescending(c => c.Data)];
    }
}

/// <summary>
/// Ce copii se păstrează: toate din ultimele 30 de zile, cea mai veche din fiecare lună din ultimele 12 luni și, oricum,
/// cea mai nouă (dacă copiile s-au oprit, ultima bună nu se șterge niciodată). Restul se șterg.
/// </summary>
public static class PastrareCopii
{
    public const int ZilePastrare = 30;
    public const int LuniPastrare = 12;

    public static List<CopieGasita> DeSters(IReadOnlyCollection<CopieGasita> copii, DateTime acum)
    {
        var pastrate = new HashSet<CopieGasita>();
        if (copii.Count > 0)
        {
            pastrate.Add(copii.MaxBy(c => c.Data)!);
        }
        pastrate.UnionWith(copii.Where(c => c.Data > acum.AddDays(-ZilePastrare)));
        var primaLuna = new DateTime(acum.Year, acum.Month, 1).AddMonths(-(LuniPastrare - 1));
        pastrate.UnionWith(copii
            .Where(c => c.Data >= primaLuna)
            .GroupBy(c => (c.Data.Year, c.Data.Month))
            .Select(g => g.MinBy(c => c.Data)!));
        return [.. copii.Where(c => !pastrate.Contains(c)).OrderBy(c => c.Data)];
    }
}
