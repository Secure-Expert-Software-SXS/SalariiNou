using System.Net.Http.Json;
using System.Text.Json;

namespace Salarii.Api;

/// <summary>Răspunsul Supabase la o parolă: e-mailul contului (dacă parola e bună) sau motivul refuzului.</summary>
public sealed record RaspunsSupabase(string? Email, bool EmailNeconfirmat = false);

/// <summary>
/// A doua cale de intrare în cont, pentru instalarea din cloud: conturile din Supabase („Authentication”). Serverul trimite
/// e-mailul și parola la Supabase (cererea „token?grant_type=password”, cu cheia publică a proiectului) și află dacă sunt
/// bune; rolul și spitalul rămân ale contului din program cu același e-mail (fără el, nu se intră). Setările
/// <c>SUPABASE_URL</c> și <c>SUPABASE_CHEIE_PUBLICA</c>; fără ele (ex. la un spital, instalat local) calea nu există.
/// </summary>
public sealed class LogareSupabase(HttpClient http, IConfiguration config)
{
    private string? Adresa => config["SUPABASE_URL"] is { Length: > 0 } a ? a.TrimEnd('/') : null;
    private string? Cheie => config["SUPABASE_CHEIE_PUBLICA"] is { Length: > 0 } c ? c : null;

    public bool Activa => Adresa is not null && Cheie is not null;

    public async Task<RaspunsSupabase> VerificaAsync(string email, string parola, CancellationToken ct)
    {
        if (!Activa || email.Length == 0 || parola.Length == 0)
        {
            return new(null);
        }
        using var cerere = new HttpRequestMessage(HttpMethod.Post, $"{Adresa}/auth/v1/token?grant_type=password")
        {
            Content = JsonContent.Create(new { email, password = parola }),
        };
        cerere.Headers.Add("apikey", Cheie);
        HttpResponseMessage r;
        try
        {
            r = await http.SendAsync(cerere, ct);
        }
        catch (HttpRequestException)
        {
            return new(null);
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        {
            return new(null);
        }
        using (r)
        {
            JsonElement corp;
            try
            {
                corp = await r.Content.ReadFromJsonAsync<JsonElement>(ct);
            }
            catch (JsonException)
            {
                return new(null);
            }
            if (!r.IsSuccessStatusCode)
            {
                bool neconfirmat = corp.ValueKind == JsonValueKind.Object && corp.TryGetProperty("error_code", out var cod)
                    && cod.ValueKind == JsonValueKind.String && cod.GetString() == "email_not_confirmed";
                return new(null, neconfirmat);
            }
            // Contul e cel cu e-mailul din răspuns (Supabase îl dă cu litere mici), nu cel scris în formular.
            if (corp.TryGetProperty("access_token", out var token) && token.ValueKind == JsonValueKind.String
                && corp.TryGetProperty("user", out var u) && u.TryGetProperty("email", out var e) && e.GetString() is { Length: > 0 } gasit
                && string.Equals(gasit, email, StringComparison.OrdinalIgnoreCase))
            {
                return new(gasit);
            }
            return new(null);
        }
    }
}
