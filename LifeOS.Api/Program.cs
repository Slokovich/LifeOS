// Program.cs — punto di avvio del backend LifeOS.Api.
// Quando esegui `dotnet run`, il programma parte da qui ed esegue le istruzioni dall'alto in basso:
//   1) prepara i servizi (database, documentazione, ...)
//   2) costruisce l'applicazione
//   3) definisce come rispondere alle richieste HTTP
//   4) avvia il server

// "using" rende disponibili classi di altri namespace senza scriverne il nome completo.
using System.Text.Json.Serialization; // JsonStringEnumConverter: scrive gli enum come parole nel JSON
using LifeOS.Api.Agents;              // contiene BookAgent (l'agente Libri)
using LifeOS.Api.Data;                // contiene LifeOSDbContext (il nostro database)
using LifeOS.Api.Endpoints;           // contiene MapBookEndpoints (gli endpoint dei libri)
using LifeOS.Api.Services;            // contiene GoodreadsImportService (import del CSV)
using Anthropic;                      // AnthropicClient: il client ufficiale per l'API di Claude
using Microsoft.Extensions.AI;        // IChatClient e AsIChatClient
using Microsoft.EntityFrameworkCore;  // contiene UseSqlite e gli altri strumenti di EF Core

// ─── 1. PREPARAZIONE DEI SERVIZI ────────────────────────────────────────────────
// Il "builder" è il cantiere dell'app: carica la configurazione (appsettings.json,
// user-secrets, variabili d'ambiente) e attiva i log.
var builder = WebApplication.CreateBuilder(args);

// OpenAPI: genera automaticamente una descrizione di tutti gli endpoint dell'API,
// utile per documentarli e provarli. Info: https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// Registra il database. Da ora, chi ha bisogno di LifeOSDbContext lo riceve già pronto
// ("dependency injection"). La stringa di connessione "LifeOS" è in appsettings.json
// (Data Source=lifeos.db → file SQLite nella cartella del progetto).
builder.Services.AddDbContext<LifeOSDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("LifeOS")));

// Servizio che importa il CSV di Goodreads. "Scoped" = ne viene creato uno per ogni richiesta,
// come il database che usa.
builder.Services.AddScoped<GoodreadsImportService>();

// Corsi da YouTube: lettura delle playlist con la YouTube Data API (Services/YouTubeService.cs, chiave YouTube:ApiKey)
// e import della cronologia esportata da Google Takeout (Services/WatchHistoryImporter.cs).
// AddHttpClient gestisce da solo le connessioni HTTP (non va creato un HttpClient a ogni richiesta).
builder.Services.AddHttpClient<YouTubeService>();
builder.Services.AddScoped<WatchHistoryImporter>();

// Client per Claude. Viene creato solo la prima volta che serve (così le altre funzioni
// dell'API restano utilizzabili anche senza chiave). La chiave sta negli user-secrets
// (Anthropic:ApiKey, mai nei file del progetto); il nome del modello è in appsettings.json.
builder.Services.AddSingleton<IChatClient>(_ =>
{
    var apiKey = builder.Configuration["Anthropic:ApiKey"]
        ?? throw new InvalidOperationException(
            "Chiave Anthropic mancante: eseguire 'dotnet user-secrets set \"Anthropic:ApiKey\" ...' (vedi CLAUDE.md §5).");
    var model = builder.Configuration["Anthropic:Model"]
        ?? throw new InvalidOperationException("Manca 'Anthropic:Model' in appsettings.json.");

    // Limite di token in uscita per ogni risposta (ragionamento interno del modello + testo).
    // Il predefinito della libreria è basso (circa 1000): con domande lunghe (es. un prospetto) il
    // modello esauriva il limite ragionando e la risposta arrivava vuota o tagliata (CLAUDE.md §9 #18).
    var maxTokens = builder.Configuration.GetValue("Anthropic:MaxOutputTokens", 8000);

    // AsIChatClient adatta il client Anthropic all'interfaccia standard IChatClient.
    return new AnthropicClient { ApiKey = apiKey }.AsIChatClient(model, maxTokens);
});

// Servizio delle modifiche proposte dagli agenti e confermate dall'utente (Services/PendingActionService.cs).
builder.Services.AddScoped<PendingActionService>();

// Agente Libri (Agents/BookAgent.cs). "Scoped" come il database che usa: uno per richiesta.
builder.Services.AddScoped<BookAgent>();

// Agente Apprendimento (Agents/LearningAgent.cs, prototipo) e orchestratore (Agents/OrchestratorAgent.cs),
// che sceglie a quale agente passare ogni domanda della chat.
builder.Services.AddScoped<LearningAgent>();
builder.Services.AddScoped<OrchestratorAgent>();

// Pubblicazione su Notion tramite MCP (Services/NotionPublisher.cs): LifeOS fa da client del server MCP di Notion.
builder.Services.AddScoped<NotionPublisher>();

// Recap mensile (Services/RecapService.cs), usato dall'endpoint POST /api/recap e dal servizio in background
// RecapScheduler, che lo pubblica da solo il 1° del mese se Recap:AutoPublish = true (solo in Docker).
builder.Services.AddScoped<RecapService>();
builder.Services.AddHostedService<RecapScheduler>();

// JSON: gli enum (es. ReadingStatus) viaggiano come parole ("Read") e non come numeri (2),
// in entrambe le direzioni. È coerente con il database, dove sono salvati come testo (CLAUDE.md §8).
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// CORS: per sicurezza il browser blocca le chiamate da un sito a un altro indirizzo.
// Qui l'API dichiara di fidarsi del frontend LifeOS.Web (stessi indirizzi di launchSettings.json
// del progetto Web), così il browser permette al frontend di chiamarla.
// La policy si chiama "Frontend" e viene attivata più sotto con app.UseCors.
builder.Services.AddCors(options =>
    options.AddPolicy("Frontend", policy => policy
        .WithOrigins("http://localhost:5222", "https://localhost:7232") // solo questi siti
        .AllowAnyHeader()    // qualunque intestazione HTTP (es. Content-Type per il JSON)
        .AllowAnyMethod())); // GET, POST, PUT, DELETE...

// ─── 2. COSTRUZIONE DELL'APP ────────────────────────────────────────────────────
// Chiude il cantiere: da qui in poi non si possono più registrare servizi.
var app = builder.Build();

// Migrazioni all'avvio, solo se richiesto in configurazione (Database:MigrateOnStartup).
// Docker lo attiva (docker-compose.yml): su un PC nuovo il database viene creato da solo,
// e dopo un aggiornamento del codice le tabelle vengono aggiornate. Con `dotnet run` resta
// spento: lì le migrazioni si applicano a mano con `dotnet ef database update` (CLAUDE.md §5).
if (app.Configuration.GetValue("Database:MigrateOnStartup", false))
{
    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<LifeOSDbContext>().Database.Migrate();
}

// ─── 3. PIPELINE DELLE RICHIESTE ────────────────────────────────────────────────
// Ogni richiesta HTTP attraversa, in ordine, i "middleware" aggiunti qui sotto.

// Solo in sviluppo: pubblica la descrizione OpenAPI su /openapi/v1.json.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Reindirizza le richieste http:// verso https://.
// Nota: avviando col profilo "http" compare un avviso nei log (vedi CLAUDE.md §9, punto 6).
app.UseHttpsRedirection();

// Attiva la policy CORS "Frontend" definita sopra. Va messo prima degli endpoint,
// altrimenti le loro risposte non riceverebbero le intestazioni CORS.
app.UseCors("Frontend");

// ─── ENDPOINT ───────────────────────────────────────────────────────────────────
// Libri: GET, POST e import CSV su /api/books (definiti in Endpoints/BookEndpoints.cs).
app.MapBookEndpoints();

// Altre persone che leggono (es. Fra): elenco e import del loro CSV, /api/readers (Endpoints/ReaderEndpoints.cs).
app.MapReaderEndpoints();

// Conferma/rifiuto delle modifiche proposte dagli agenti: /api/pending (Endpoints/PendingEndpoints.cs).
app.MapPendingEndpoints();

// Statistiche di lettura per i grafici (sola lettura): /api/stats/books (Endpoints/StatsEndpoints.cs).
app.MapStatsEndpoints();

// Corsi: elenco con avanzamento, aggiunta da playlist YouTube, import della cronologia di Takeout: /api/courses (Endpoints/CourseEndpoints.cs).
app.MapCourseEndpoints();

// Agenti IA: chat tramite l'orchestratore su /api/agents/chat, agente Libri diretto su /api/agents/books (Endpoints/AiEndpoints.cs).
app.MapAiEndpoints();

// ─── 4. AVVIO ───────────────────────────────────────────────────────────────────
// Avvia il server e resta in ascolto (http://localhost:5219) finché non premi Ctrl+C.
app.Run();
