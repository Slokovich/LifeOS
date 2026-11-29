using LifeOS.Api.Dtos;          // ChatMessageDto, AgentReply
using Microsoft.Extensions.AI;   // IChatClient, ChatMessage, ChatOptions

namespace LifeOS.Api.Agents;

/// <summary>
/// Orchestratore (PROTOTIPO, versione "router"): l'unico punto d'ingresso della chat (CLAUDE.md §6).
/// Per ogni domanda fa una chiamata brevissima a Claude per decidere QUALE agente è competente,
/// poi passa la conversazione a quell'agente e ne restituisce la risposta.
/// Limite voluto: sceglie un solo agente per domanda e non combina le risposte di più agenti
/// (versione futura: gli agenti come strumenti dell'orchestratore, con AsAIFunction).
/// </summary>
public class OrchestratorAgent(IChatClient chat, BookAgent books, LearningAgent learning)
{
    /// <summary>I nomi che il classificatore può rispondere: uno per agente.</summary>
    public const string Books = "libri", Learning = "apprendimento";

    /// <summary>Sceglie l'agente e gli passa la conversazione. Nella risposta indica chi ha risposto.</summary>
    public async Task<AgentReply> AskAsync(IReadOnlyList<ChatMessageDto> conversation)
    {
        var route = await RouteAsync(conversation);
        var history = ForAgent(conversation, route);
        var reply = route == Learning
            ? await learning.AskAsync(history)
            : await books.AskAsync(history);
        return reply with { Agent = route };
    }

    /// <summary>
    /// CONTESTO CONDIVISO: tutti gli agenti ricevono la stessa cronologia, ma un agente crede che ogni
    /// risposta "assistant" sia sua. Senza etichette, l'agente Apprendimento vedeva una risposta sui libri,
    /// pensava di averla inventata (non ha strumenti sui libri) e la "correggeva". Qui le risposte scritte
    /// da un ALTRO agente vengono etichettate; quelle senza agente (vecchie) restano come sono.
    /// </summary>
    public static List<ChatMessageDto> ForAgent(IEnumerable<ChatMessageDto> conversation, string agent) =>
        conversation.Select(m => m.Role == "assistant" && m.Agent is { } author && author != agent
            ? new ChatMessageDto
              {
                  Role = m.Role, Agent = author,
                  Text = $"[Risposta dell'agente {author}, NON tua: non correggerla e non attribuirtela]\n{m.Text}"
              }
            : m).ToList();

    /// <summary>
    /// Classifica l'ultima domanda (con il messaggio precedente come contesto, per capire "e nel 2024?").
    /// Senza strumenti e con risposta di poche parole: costa una frazione di centesimo.
    /// Se la risposta non è riconosciuta si usa l'agente Libri, il più completo.
    /// </summary>
    public async Task<string> RouteAsync(IReadOnlyList<ChatMessageDto> conversation)
    {
        // Per ogni risposta indichiamo anche l'agente che l'ha scritta: aiuta con le domande di seguito ("e nel 2024?").
        var context = string.Join("\n", conversation.TakeLast(3).Select(m =>
            m.Agent is null ? $"{m.Role}: {m.Text}" : $"{m.Role} (agente {m.Agent}): {m.Text}"));
        var prompt = new List<ChatMessage>
        {
            new(ChatRole.System, $"""
                Sei lo smistatore di LifeOS. Decidi quale agente deve rispondere all'ULTIMO messaggio dell'utente.
                - "{Books}": libri, letture, reading challenge, Goodreads, Fra, consigli di lettura.
                - "{Learning}": corsi, studio, lezioni, ore di studio, piani di studio.
                Rispondi con UNA SOLA parola: {Books} oppure {Learning}.
                """),
            new(ChatRole.User, context)
        };
        var answer = (await chat.GetResponseAsync(prompt, new ChatOptions { MaxOutputTokens = 10 })).Text;
        return ParseRoute(answer);
    }

    /// <summary>Riconosce il nome dell'agente nella risposta del classificatore (in qualsiasi forma: "Apprendimento.", " libri").</summary>
    public static string ParseRoute(string? answer) =>
        answer?.Contains(Learning, StringComparison.OrdinalIgnoreCase) == true ? Learning : Books;
}
