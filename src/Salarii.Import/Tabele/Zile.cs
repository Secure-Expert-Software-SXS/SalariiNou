namespace Salarii.Import.Tabele;

public sealed partial record Zile
{
    /// <summary>Valoarea coloanei ZI{zi} (ziua e lucrătoare).</summary>
    public bool EsteLucratoare(int zi) => zi switch
    {
        1 => ZI1, 2 => ZI2, 3 => ZI3, 4 => ZI4, 5 => ZI5, 6 => ZI6, 7 => ZI7, 8 => ZI8, 9 => ZI9, 10 => ZI10,
        11 => ZI11, 12 => ZI12, 13 => ZI13, 14 => ZI14, 15 => ZI15, 16 => ZI16, 17 => ZI17, 18 => ZI18, 19 => ZI19,
        20 => ZI20, 21 => ZI21, 22 => ZI22, 23 => ZI23, 24 => ZI24, 25 => ZI25, 26 => ZI26, 27 => ZI27, 28 => ZI28,
        29 => ZI29, 30 => ZI30, 31 => ZI31,
        _ => throw new ArgumentOutOfRangeException(nameof(zi)),
    };
}
