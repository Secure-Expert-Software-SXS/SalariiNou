using System.Buffers.Binary;
using System.Text;

namespace Salarii.Teste.Import;

/// <summary>Construiește în memorie un fișier DBF Visual FoxPro mic, pentru teste fără date reale.</summary>
internal sealed class DbfConstructor
{
    private readonly List<(string Nume, char Tip, int Lungime, int Zecimale, byte Steaguri)> _campuri = [];
    private readonly List<byte[]> _randuri = [];

    static DbfConstructor() => Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

    public DbfConstructor Camp(string nume, char tip, int lungime, int zecimale = 0, byte steaguri = 0)
    {
        _campuri.Add((nume, tip, lungime, zecimale, steaguri));
        return this;
    }

    /// <summary>Adaugă un rând; fiecare valoare e fie text (scris în Windows-1250, aliniat), fie octeți brut.</summary>
    public DbfConstructor Rand(bool sters, params object[] valori)
    {
        var rand = new List<byte> { (byte)(sters ? '*' : ' ') };
        for (int i = 0; i < _campuri.Count; i++)
        {
            var c = _campuri[i];
            byte[] b = valori[i] switch
            {
                byte[] brut => brut,
                string s when c.Tip is 'N' or 'F' => Encoding.ASCII.GetBytes(s.PadLeft(c.Lungime)),
                string s => Encoding.GetEncoding(1250).GetBytes(s.PadRight(c.Lungime)),
                int n => BitConverter.GetBytes(n),
                _ => throw new ArgumentException("valoare nesuportată"),
            };
            if (b.Length != c.Lungime)
            {
                throw new ArgumentException($"coloana {c.Nume}: {b.Length} octeți în loc de {c.Lungime}");
            }
            rand.AddRange(b);
        }
        _randuri.Add([.. rand]);
        return this;
    }

    public byte[] Construieste()
    {
        int lungimeAntet = 32 + 32 * _campuri.Count + 1 + 263; // VFP: 263 de octeți pentru legătura cu .dbc
        int lungimeRand = 1 + _campuri.Sum(c => c.Lungime);
        var b = new byte[lungimeAntet + lungimeRand * _randuri.Count + 1];
        b[0] = 0x30; // Visual FoxPro
        BinaryPrimitives.WriteUInt32LittleEndian(b.AsSpan(4), (uint)_randuri.Count);
        BinaryPrimitives.WriteUInt16LittleEndian(b.AsSpan(8), (ushort)lungimeAntet);
        BinaryPrimitives.WriteUInt16LittleEndian(b.AsSpan(10), (ushort)lungimeRand);
        b[29] = 0xC8; // cod pagină Windows-1250

        int p = 32;
        int deplasare = 1;
        foreach (var c in _campuri)
        {
            Encoding.ASCII.GetBytes(c.Nume).CopyTo(b, p);
            b[p + 11] = (byte)c.Tip;
            BinaryPrimitives.WriteUInt32LittleEndian(b.AsSpan(p + 12), (uint)deplasare);
            b[p + 16] = (byte)c.Lungime;
            b[p + 17] = (byte)c.Zecimale;
            b[p + 18] = c.Steaguri;
            deplasare += c.Lungime;
            p += 32;
        }
        b[p] = 0x0D;

        int r = lungimeAntet;
        foreach (var rand in _randuri)
        {
            rand.CopyTo(b, r);
            r += lungimeRand;
        }
        b[^1] = 0x1A;
        return b;
    }
}
