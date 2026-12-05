using Salarii.Calcul;
using Salarii.Date;

namespace Salarii.Teste.Calcul;

/// <summary>
/// Regulile legii pentru testele motorului, citite din șablonul național (aceleași date pe care le primește un spital
/// nou), nu scrise din nou în teste.
/// </summary>
public static class LegeTest
{
    private static readonly DateOnly Septembrie2026 = new(2026, 9, 1);

    public static RegulaDeducerePersonala Deducere { get; } = DeducereDinParametri.Regula(Parametri(Septembrie2026), Septembrie2026)!;

    /// <summary>Suma neimpozabilă pentru salariul minim, așa cum e în șablon pentru luna dată.</summary>
    public static List<DeducereSalariuMinim> SumaNeimpozabila(DateOnly luna) => DeducereDinParametri.SalariuMinim(Parametri(luna), luna);

    private static Dictionary<string, decimal> Parametri(DateOnly luna) =>
        DeducereDinParametri.ValabiliLa(SablonNational.Incarca().ParametriLegali, luna);
}
