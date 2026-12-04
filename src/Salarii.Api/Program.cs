// API-ul web. În etapa 1 doar pornește și răspunde că e în viață;
// autentificarea, rolurile, auditul și endpoint-urile vin în etapele următoare.
var builder = WebApplication.CreateBuilder(args);

var app = builder.Build();

app.UseHttpsRedirection();

app.MapGet("/stare", () => Results.Ok(new { stare = "ok" }));

app.Run();
