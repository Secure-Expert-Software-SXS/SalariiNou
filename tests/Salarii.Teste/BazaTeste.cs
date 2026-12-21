using System.Runtime.CompilerServices;
using Salarii.Domeniu;

namespace Salarii.Teste;

/// <summary>
/// Testele fac și șterg baze de probă, deci lucrează pe serverul din <c>DB_CONEXIUNE_TESTE</c> (PostgreSQL-ul de pe
/// calculator) când setarea există, chiar dacă baza principală a programului e în altă parte (Supabase). Se pune ca
/// variabilă de mediu <c>DB_CONEXIUNE</c>, pe care o iau și API-ul pornit de testele prin interfață.
/// </summary>
internal static class BazaTeste
{
    public const string Setare = "DB_CONEXIUNE_TESTE";

    [ModuleInitializer]
    internal static void Alege()
    {
        if (ConfigurareLocala.Valoare(Setare) is { } conexiune)
        {
            Environment.SetEnvironmentVariable("DB_CONEXIUNE", conexiune);
        }
    }
}
