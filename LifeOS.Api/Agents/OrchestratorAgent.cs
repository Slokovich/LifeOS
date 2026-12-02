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

    // ─── RECAP MENSILE ───

    /// <summary>Nomi dei mesi in italiano scritti a mano: nel container Docker la cultura "it-IT" potrebbe mancare.</summary>
    private static readonly string[] MonthNames =
        ["gennaio", "febbraio", "marzo", "aprile", "maggio", "giugno",
         "luglio", "agosto", "settembre", "ottobre", "novembre", "dicembre"];

    /// <summary>Il mese in italiano, es. "novembre 2026".</summary>
    public static string PeriodName(int year, int month) => $"{MonthNames[month - 1]} {year}";

    /// <summary>
    /// Titolo del recap e della sua pagina su Notion, es. "Recap di novembre 2026". Lo decide il codice e non Claude:
    /// serve sempre identico per riconoscere un recap già pubblicato (niente duplicati).
    /// </summary>
    public static string RecapTitle(int year, int month) => $"Recap di {PeriodName(year, month)}";

    /// <summary>
    /// Recap di un mese con PIÙ AGENTI che collaborano (catena in 3 passi):
    /// 1. l'agente Libri riassume le letture del mese (con GetMonthSummary e GetChallengeProgress);
    /// 2. l'agente Apprendimento riassume lo studio del mese (con GetStudySummary e GetCourses);
    /// 3. una chiamata senza strumenti unisce i due riassunti in un unico testo, senza aggiungere dati.
    /// I passi 1 e 2 sono uno dopo l'altro e non in parallelo: i due agenti usano lo stesso
    /// LifeOSDbContext, che non regge due operazioni contemporanee.
    /// </summary>
    public async Task<RecapDto> RecapAsync(int year, int month)
    {
        var period = PeriodName(year, month);
        var lastDay = DateTime.DaysInMonth(year, month);

        // 1. Agente Libri. Gli chiediamo solo dati e di non proporre modifiche: è un riassunto, non una conversazione.
        var booksPart = await books.AskAsync([new ChatMessageDto { Role = "user", Text = $"""
            Riassumi le mie letture di {period} per un recap mensile. Usa GetMonthSummary(year={year}, month={month})
            e GetChallengeProgress(year={year}). Scrivi un elenco puntato con: libri finiti (titolo, autore, voto),
            pagine totali, voto medio e a che punto sono le challenge. Solo i dati degli strumenti,
            nessun consiglio e NON usare gli strumenti Propose...
            """ }]);

        // 2. Agente Apprendimento, stesso schema.
        var learningPart = await learning.AskAsync([new ChatMessageDto { Role = "user", Text = $"""
            Riassumi il mio studio di {period} per un recap mensile. Usa GetStudySummary dal {year}-{month:00}-01
            al {year}-{month:00}-{lastDay:00} e GetCourses. Scrivi un elenco puntato con: minuti/ore studiate in totale,
            ore per corso e corsi con le ore che mancano. Solo i dati degli strumenti,
            nessun consiglio e NON usare gli strumenti Propose...
            """ }]);

        // 3. Unione: nessuno strumento, solo riscrittura. Il prompt vieta di cambiare o aggiungere numeri,
        // perché qui il modello non può verificarli.
        var prompt = new List<ChatMessage>
        {
            new(ChatRole.System, $"""
                Scrivi il recap mensile di LifeOS per Elisa ({period}) in Markdown, in italiano.
                Struttura: un titolo "# Recap di {period}", una sezione "## Letture", una sezione "## Studio"
                e una frase finale di bilancio. Massimo 250 parole.
                Usa SOLO le informazioni dei due riassunti che ricevi: non cambiare, arrotondare o aggiungere numeri,
                titoli o date. Se un riassunto dice che non ci sono dati, scrivilo.
                """),
            new(ChatRole.User, $"RIASSUNTO DELL'AGENTE LIBRI:\n{booksPart.Answer}\n\nRIASSUNTO DELL'AGENTE APPRENDIMENTO:\n{learningPart.Answer}")
        };
        var text = (await chat.GetResponseAsync(prompt)).Text;

        return new RecapDto(year, month, text, booksPart.Answer, learningPart.Answer);
    }

    /// <summary>Riconosce il nome dell'agente nella risposta del classificatore (in qualsiasi forma: "Apprendimento.", " libri").</summary>
    public static string ParseRoute(string? answer) =>
        answer?.Contains(Learning, StringComparison.OrdinalIgnoreCase) == true ? Learning : Books;
}
