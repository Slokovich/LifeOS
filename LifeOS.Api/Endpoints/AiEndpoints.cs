using LifeOS.Api.Agents;       // BookAgent, OrchestratorAgent
using LifeOS.Api.Dtos;         // ChatMessageDto
using LifeOS.Api.Services;     // NotionPublisher

namespace LifeOS.Api.Endpoints;

/// <summary>
/// Endpoint degli agenti IA: la chat tramite l'orchestratore (pagina /chat) e l'agente Libri diretto.
/// </summary>
public static class AiEndpoints
{
    /// <summary>Registra gli endpoint IA sotto /api. Viene chiamato da Program.cs.</summary>
    public static void MapAiEndpoints(this IEndpointRouteBuilder app)
    {
        // POST /api/agents/chat → la chat passa dall'ORCHESTRATORE, che sceglie l'agente giusto
        // (Libri o Apprendimento) e risponde { answer, proposals, agent }. Usato dalla pagina /chat.
        app.MapPost("/api/agents/chat", async (List<ChatMessageDto> messages, OrchestratorAgent orchestrator) =>
        {
            if (Validate(messages) is string error) return Results.BadRequest(error);
            try { return Results.Ok(await orchestrator.AskAsync(Trim(messages))); }
            catch (Exception ex) { return Results.Problem($"{ex.GetType().Name}: {ex.Message}"); }
        });

        // POST /api/recap?month=2026-11 → recap del mese scritto dagli agenti Libri e Apprendimento e unito
        // dall'orchestratore (OrchestratorAgent.RecapAsync), poi pubblicato su Notion via MCP (NotionPublisher).
        // POST e non GET perché costa token (3+ chiamate a Claude) e crea una pagina su Notion.
        // Senza "month" usa il mese scorso; publish=false genera il recap senza pubblicarlo (per le prove).
        app.MapPost("/api/recap", async (string? month, bool? publish, OrchestratorAgent orchestrator, NotionPublisher notion) =>
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            var target = today.AddMonths(-1);
            if (month is not null && !DateOnly.TryParseExact(month + "-01", "yyyy-MM-dd", out target))
                return Results.BadRequest("Il mese va scritto come anno-mese, per esempio 2026-11.");
            if (target > today)
                return Results.BadRequest("Il mese non può essere nel futuro.");
            RecapDto recap;
            try { recap = await orchestrator.RecapAsync(target.Year, target.Month); }
            catch (Exception ex) { return Results.Problem($"{ex.GetType().Name}: {ex.Message}"); }

            // Pubblicazione: se fallisce il recap si restituisce lo stesso, con il motivo in NotionError.
            if (publish != false && notion.IsConfigured)
            {
                // Il titolo della pagina è la prima riga "# ..." del recap; il resto diventa il contenuto.
                var lines = recap.Text.Split('\n').ToList();
                var hasTitle = lines.Count > 0 && lines[0].StartsWith("# ");
                var title = hasTitle ? lines[0][2..].Trim() : $"Recap {target:yyyy-MM}";
                var body = hasTitle ? string.Join('\n', lines.Skip(1)).Trim() : recap.Text;
                try { recap = recap with { NotionUrl = await notion.PublishAsync(title, body) }; }
                catch (Exception ex) { recap = recap with { NotionError = $"{ex.GetType().Name}: {ex.Message}" }; }
            }
            return Results.Ok(recap);
        });

        // POST /api/agents/books → conversazione DIRETTA con l'agente Libri, senza orchestratore
        // (com'era prima del 2026-11-29; resta per le prove). Il corpo è la lista dei messaggi finora,
        // l'ultimo è la nuova domanda dell'utente. Ogni chiamata costa pochi centesimi.
        app.MapPost("/api/agents/books", async (List<ChatMessageDto> messages, BookAgent agent) =>
        {
            if (Validate(messages) is string error) return Results.BadRequest(error);
            try { return Results.Ok(await agent.AskAsync(Trim(messages))); }
            catch (Exception ex) { return Results.Problem($"{ex.GetType().Name}: {ex.Message}"); }
        });
    }

    /// <summary>Controlli sui messaggi ricevuti (il frontend non è mai "fidato"): null se vanno bene, altrimenti l'errore.</summary>
    private static string? Validate(List<ChatMessageDto> messages)
    {
        if (messages.Count == 0 || messages[^1].Role != "user")
            return "L'ultimo messaggio deve essere una domanda dell'utente.";
        if (messages.Any(m => m.Role is not ("user" or "assistant")))
            return "Messaggi non validi (ruolo sconosciuto).";
        // L'agente di una risposta arriva dal browser e finisce nelle etichette di OrchestratorAgent.ForAgent: solo nomi noti.
        if (messages.Any(m => m.Agent is not (null or OrchestratorAgent.Books or OrchestratorAgent.Learning)))
            return "Messaggi non validi (agente sconosciuto).";
        // La domanda nuova dell'utente deve essere non vuota e al massimo di 4000 caratteri.
        if (string.IsNullOrWhiteSpace(messages[^1].Text) || messages[^1].Text.Length > 4000)
            return "La domanda è vuota o supera i 4000 caratteri.";
        return null;
    }

    /// <summary>
    /// CRONOLOGIA: le risposte dell'agente non vanno rifiutate (le ha scritte lui, non l'utente):
    /// quelle vuote si scartano, quelle troppo lunghe (es. i prospetti) si accorciano a 4000 caratteri.
    /// Per contenere i costi teniamo solo gli ultimi 20 messaggi, partendo sempre da uno dell'utente
    /// (l'API di Claude richiede che la conversazione inizi con l'utente).
    /// </summary>
    private static List<ChatMessageDto> Trim(List<ChatMessageDto> messages) =>
        messages
            .Where(m => !string.IsNullOrWhiteSpace(m.Text))
            .Select(m => m.Text.Length > 4000 ? new ChatMessageDto { Role = m.Role, Text = m.Text[..4000], Agent = m.Agent } : m)
            .TakeLast(20).SkipWhile(m => m.Role != "user").ToList();
}
