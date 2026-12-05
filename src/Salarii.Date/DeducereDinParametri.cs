using Salarii.Domeniu;
using C = Salarii.Calcul;

namespace Salarii.Date;

/// <summary>
/// Regulile deducerii personale și ale sumei neimpozabile pentru salariul minim, din parametrii legali valabili într-o
/// lună (<see cref="CoduriParametri"/>). O lege nouă înseamnă rânduri noi de parametri, cu data de la care se aplică.
/// </summary>
public static class DeducereDinParametri
{
    /// <summary>
    /// Parametrii legali valabili în prima zi a lunii (ca la calcul): la același cod, cel cu data de început cea mai
    /// recentă.
    /// </summary>
    public static Dictionary<string, decimal> ValabiliLa(IEnumerable<ParametruLegal> parametri, DateOnly luna)
    {
        return parametri.Where(p => p.ValabilDeLa <= luna && (p.ValabilPanaLa ?? DateOnly.MaxValue) >= luna)
            .GroupBy(p => p.Cod).ToDictionary(g => g.Key, g => g.OrderByDescending(p => p.ValabilDeLa).First().Valoare);
    }

    /// <summary>Deducerea personală a lunii; null dacă luna nu are parametrii ei (ex. înainte de 2023).</summary>
    public static C.RegulaDeducerePersonala? Regula(IReadOnlyDictionary<string, decimal> p, DateOnly luna)
    {
        if (!p.ContainsKey(CoduriParametri.DeducereProcent0Persoane))
        {
            return null;
        }
        decimal V(string cod) => p.TryGetValue(cod, out var v)
            ? v
            : throw new InvalidOperationException($"Lipsește parametrul legal „{cod}” pentru {luna:MM.yyyy}.");
        return new C.RegulaDeducerePersonala
        {
            ProcenteLaSalariuMinim =
            [
                V(CoduriParametri.DeducereProcent0Persoane), V(CoduriParametri.DeducereProcent1Persoana),
                V(CoduriParametri.DeducereProcent2Persoane), V(CoduriParametri.DeducereProcent3Persoane),
                V(CoduriParametri.DeducereProcent4Persoane),
            ],
            PasVenit = V(CoduriParametri.DeducerePasVenit),
            ScaderePeTransa = V(CoduriParametri.DeducereScaderePeTransa),
            VenitMaximPesteSalariuMinim = V(CoduriParametri.DeducereVenitMaximPesteSalariuMinim),
            ProcentTanar = V(CoduriParametri.DeducereProcentTanar),
            VarstaTanar = (int)V(CoduriParametri.DeducereVarstaTanar),
            DeducereCopilScoala = V(CoduriParametri.DeducereCopilScoala),
            VarstaCopil = (int)V(CoduriParametri.DeducereVarstaCopil),
        };
    }

    /// <summary>Suma neimpozabilă pentru salariul minim în lună (listă goală dacă nu se aplică).</summary>
    public static List<C.DeducereSalariuMinim> SalariuMinim(IReadOnlyDictionary<string, decimal> p, DateOnly luna)
    {
        if (!p.TryGetValue(CoduriParametri.SumaNeimpozabilaSalariuMinim, out var suma) || suma <= 0)
        {
            return [];
        }
        decimal plafon = p.TryGetValue(CoduriParametri.SumaNeimpozabilaPlafonVenit, out var v)
            ? v
            : throw new InvalidOperationException($"Lipsește parametrul legal „{CoduriParametri.SumaNeimpozabilaPlafonVenit}” pentru {luna:MM.yyyy}.");
        return
        [
            new C.DeducereSalariuMinim(luna, luna.AddMonths(1).AddDays(-1), suma, plafon)
            {
                VenitFaraNormaHrana = p.GetValueOrDefault(CoduriParametri.SumaNeimpozabilaFaraNormaHrana) == 1,
            },
        ];
    }
}
