using System.Buffers.Binary;
using System.Globalization;
using System.Text;

namespace Salarii.Import.Dbf;

/// <summary>Descrierea unei coloane dintr-un fișier DBF.</summary>
public sealed record DbfCamp(string Nume, char Tip, int Lungime, int Zecimale, bool PoateFiNull);

/// <summary>
/// Un tabel DBF (Visual FoxPro) citit integral în memorie.
/// Înregistrările marcate ca șterse sunt ignorate, ca în programul vechi (SET DELETED ON).
/// Textul se decodează din Windows-1250.
/// </summary>
public sealed partial class DbfTabel
{
    private readonly Dictionary<string, int> _indexCampuri;

    private DbfTabel(string nume, IReadOnlyList<DbfCamp> campuri, IReadOnlyList<DbfRand> randuri, Dictionary<string, int> indexCampuri)
    {
        Nume = nume;
        Campuri = campuri;
        Randuri = randuri;
        _indexCampuri = indexCampuri;
    }

    public string Nume { get; }
    public IReadOnlyList<DbfCamp> Campuri { get; }
    public IReadOnlyList<DbfRand> Randuri { get; }

    public bool AreCamp(string nume) => _indexCampuri.ContainsKey(nume);

    internal DbfCamp Camp(string nume, out int index)
    {
        if (!_indexCampuri.TryGetValue(nume, out index))
        {
            throw new DbfException($"Tabelul {Nume} nu are coloana {nume}.");
        }
        return Campuri[index];
    }

    static DbfTabel()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    private static Encoding Windows1250 => Encoding.GetEncoding(1250);

    public static DbfTabel Citeste(string cale)
    {
        if (!File.Exists(cale))
        {
            throw new DbfException($"Nu găsesc fișierul {cale}.");
        }
        // Textul câmpurilor memo e în fișierul .fpt cu același nume (literele mari/mici pot diferi).
        string baza = Path.GetFileNameWithoutExtension(cale);
        string? fpt = Directory.EnumerateFiles(Path.GetDirectoryName(Path.GetFullPath(cale))!)
            .FirstOrDefault(f => string.Equals(Path.GetFileName(f), baza + ".fpt", StringComparison.OrdinalIgnoreCase));
        return Citeste(File.ReadAllBytes(cale), baza, fpt is null ? null : File.ReadAllBytes(fpt));
    }

    /// <param name="memo">Conținutul fișierului .fpt (pentru câmpurile memo); fără el, memo-urile sunt goale.</param>
    public static DbfTabel Citeste(ReadOnlySpan<byte> octeti, string nume, byte[]? memo = null)
    {
        if (octeti.Length < 32)
        {
            throw new DbfException($"{nume}: fișierul e prea scurt pentru a fi DBF.");
        }

        uint nrDinAntet = BinaryPrimitives.ReadUInt32LittleEndian(octeti[4..]);
        int lungimeAntet = BinaryPrimitives.ReadUInt16LittleEndian(octeti[8..]);
        int lungimeInregistrare = BinaryPrimitives.ReadUInt16LittleEndian(octeti[10..]);

        // Antetul spune câte înregistrări sunt; înainte de a face loc pentru ele se verifică dacă fișierul chiar le are
        // (un antet greșit sau fals nu cere gigaocteți de memorie și nu dă eroare de program; auditul, M-10).
        if (lungimeInregistrare < 1 || lungimeAntet < 32)
        {
            throw new DbfException($"{nume}: antetul fișierului nu e valid (lungimea rândului sau a antetului).");
        }
        if (lungimeAntet + (long)nrDinAntet * lungimeInregistrare > octeti.Length)
        {
            throw new DbfException($"{nume}: antetul spune {nrDinAntet} înregistrări, dar fișierul se termină înainte de ele.");
        }
        int nrInregistrari = (int)nrDinAntet;

        // Descriptorii de coloană: câte 32 de octeți, începând de la poziția 32, până la octetul 0x0D.
        var toateCampurile = new List<(DbfCamp Camp, int Pozitie, bool Ascuns)>();
        int pozitieInRand = 1; // primul octet al fiecărui rând e marcajul de ștergere
        for (int p = 32; p < lungimeAntet && octeti[p] != 0x0D; p += 32)
        {
            if (p + 32 > octeti.Length)
            {
                throw new DbfException($"{nume}: antet incomplet.");
            }
            var d = octeti.Slice(p, 32);
            int sfarsitNume = d[..11].IndexOf((byte)0);
            string numeCamp = Encoding.ASCII.GetString(d[..(sfarsitNume < 0 ? 11 : sfarsitNume)]).Trim().ToUpperInvariant();
            char tip = (char)d[11];
            int lungime = d[16];
            int zecimale = d[17];
            byte steaguri = d[18];
            bool ascuns = (steaguri & 0x01) != 0 || tip == '0'; // coloană de sistem (ex. _NullFlags)
            bool poateFiNull = (steaguri & 0x02) != 0;
            toateCampurile.Add((new DbfCamp(numeCamp, tip, lungime, zecimale, poateFiNull), pozitieInRand, ascuns));
            pozitieInRand += lungime;
        }

        if (pozitieInRand != lungimeInregistrare)
        {
            throw new DbfException($"{nume}: suma lungimilor coloanelor ({pozitieInRand}) nu corespunde lungimii rândului ({lungimeInregistrare}).");
        }

        var vizibile = toateCampurile.Where(c => !c.Ascuns).ToList();
        var campuri = vizibile.Select(c => c.Camp).ToList();
        var index = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < campuri.Count; i++)
        {
            index[campuri[i].Nume] = i;
        }

        // Coloana ascunsă _NullFlags: câte un bit pentru fiecare coloană care poate fi .NULL., în ordine.
        var nullFlags = toateCampurile.FirstOrDefault(c => c.Ascuns && c.Camp.Nume == "_NULLFLAGS");
        var bitNull = new int[vizibile.Count];
        int bit = 0;
        for (int i = 0; i < vizibile.Count; i++)
        {
            bitNull[i] = vizibile[i].Camp.PoateFiNull ? bit++ : -1;
        }

        var enc = Windows1250;
        var randuri = new List<DbfRand>(nrInregistrari);
        var tabel = new DbfTabel(nume, campuri, randuri, index);
        for (int r = 0; r < nrInregistrari; r++)
        {
            int start = lungimeAntet + r * lungimeInregistrare;
            if (start + lungimeInregistrare > octeti.Length)
            {
                throw new DbfException($"{nume}: fișierul se termină înainte de înregistrarea {r + 1} din {nrInregistrari}.");
            }
            var rand = octeti.Slice(start, lungimeInregistrare);
            if (rand[0] == (byte)'*')
            {
                continue; // înregistrare ștearsă
            }

            var valori = new object?[vizibile.Count];
            for (int i = 0; i < vizibile.Count; i++)
            {
                var (camp, pozitie, _) = vizibile[i];
                if (bitNull[i] >= 0 && nullFlags.Camp is not null)
                {
                    var flags = rand.Slice(nullFlags.Pozitie, nullFlags.Camp.Lungime);
                    if ((flags[bitNull[i] / 8] & (1 << (bitNull[i] % 8))) != 0)
                    {
                        valori[i] = null;
                        continue;
                    }
                }
                try
                {
                    valori[i] = Decodeaza(camp, rand.Slice(pozitie, camp.Lungime), enc, memo);
                }
                catch (Exception ex)
                {
                    throw new DbfException($"{nume}, înregistrarea {r + 1}, coloana {camp.Nume}: {ex.Message}.", ex);
                }
            }
            randuri.Add(new DbfRand(tabel, r + 1, valori));
        }

        return tabel;
    }

    private static object? Decodeaza(DbfCamp camp, ReadOnlySpan<byte> b, Encoding enc, byte[]? memo)
    {
        switch (camp.Tip)
        {
            case 'C':
                return enc.GetString(b).TrimEnd(' ', '\0');

            case 'N':
            case 'F':
            {
                string text = Encoding.ASCII.GetString(b).Trim();
                if (text.Length == 0)
                {
                    return 0m; // în FoxPro un câmp numeric gol valorează 0
                }
                if (text.Contains('*'))
                {
                    throw new FormatException($"număr depășit, scris cu steluțe în fișier: \"{text}\"");
                }
                return decimal.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);
            }

            case 'I':
                return BinaryPrimitives.ReadInt32LittleEndian(b);

            case 'Y': // currency: întreg pe 64 de biți, cu 4 zecimale implicite
                return BinaryPrimitives.ReadInt64LittleEndian(b) / 10000m;

            case 'B': // double: îl transformăm imediat în decimal
                return (decimal)BinaryPrimitives.ReadDoubleLittleEndian(b);

            case 'L':
                return b[0] is (byte)'T' or (byte)'t' or (byte)'Y' or (byte)'y';

            case 'D':
            {
                string text = Encoding.ASCII.GetString(b).Trim();
                if (text.Length == 0)
                {
                    return null;
                }
                return DateOnly.ParseExact(text, "yyyyMMdd", CultureInfo.InvariantCulture);
            }

            case 'T': // data și ora: ziua iuliană + milisecunde de la miezul nopții
            {
                int ziIuliana = BinaryPrimitives.ReadInt32LittleEndian(b);
                int ms = BinaryPrimitives.ReadInt32LittleEndian(b[4..]);
                if (ziIuliana == 0)
                {
                    return null;
                }
                return new DateTime(1, 1, 1).AddDays(ziIuliana - 1721426).AddMilliseconds(ms);
            }

            case 'M': // memo: aici e numărul blocului din .fpt
                return Memo(b, memo, enc);

            default:
                throw new NotSupportedException($"tipul de coloană '{camp.Tip}' nu e suportat de import");
        }
    }
}

public sealed partial class DbfTabel
{
    /// <summary>
    /// Textul unui câmp memo: numărul blocului (4 octeți în Visual FoxPro, sau cifre în formatul vechi de 10 caractere)
    /// trimite în fișierul .fpt, unde blocul are tipul și lungimea (big-endian), apoi textul. Mărimea blocului e în antet.
    /// </summary>
    private static string? Memo(ReadOnlySpan<byte> b, byte[]? memo, Encoding enc)
    {
        if (memo is null || memo.Length < 8)
        {
            return null;
        }
        long bloc = b.Length == 4 ? BinaryPrimitives.ReadUInt32LittleEndian(b)
            : long.TryParse(Encoding.ASCII.GetString(b).Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out long n) ? n : 0;
        if (bloc == 0)
        {
            return "";
        }
        int marimeBloc = BinaryPrimitives.ReadUInt16BigEndian(memo.AsSpan(6));
        long pozitie = bloc * marimeBloc;
        if (marimeBloc == 0 || pozitie + 8 > memo.Length)
        {
            throw new DbfException($"blocul memo {bloc} e în afara fișierului .fpt");
        }
        long lungime = BinaryPrimitives.ReadUInt32BigEndian(memo.AsSpan((int)pozitie + 4));
        if (pozitie + 8 + lungime > memo.Length)
        {
            throw new DbfException($"textul memo din blocul {bloc} depășește fișierul .fpt");
        }
        return enc.GetString(memo, (int)pozitie + 8, (int)lungime).TrimEnd(' ');
    }
}

public sealed class DbfException : Exception
{
    public DbfException(string mesaj) : base(mesaj) { }
    public DbfException(string mesaj, Exception interior) : base(mesaj, interior) { }
}
