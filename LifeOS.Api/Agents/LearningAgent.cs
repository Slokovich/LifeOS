using LifeOS.Api.Data;          // LifeOSDbContext (il database)
using LifeOS.Api.Dtos;          // ChatMessageDto, AgentReply, ProposalDto
using LifeOS.Api.Services;      // PendingActionService
using Microsoft.Agents.AI;       // ChatClientAgent: l'agente vero e proprio
using Microsoft.Extensions.AI;   // IChatClient, AIFunctionFactory, ChatMessage

namespace LifeOS.Api.Agents;

/// <summary>
/// Agente Apprendimento (PROTOTIPO): risponde su corsi e tempo di studio usando gli strumenti di
/// <see cref="LearningTools"/>, e registra corsi e sessioni solo con la conferma dell'utente.
/// Stessa struttura di <see cref="BookAgent"/>, ma più semplice (un solo nuovo tentativo).
/// </summary>
public class LearningAgent(IChatClient chat, LifeOSDbContext db, PendingActionService pending)
{
    /// <summary>Invia all'agente la conversazione (ultimo messaggio = la nuova domanda) e restituisce la risposta.</summary>
    public async Task<AgentReply> AskAsync(IEnumerable<ChatMessageDto> conversation)
    {
        var tools = new LearningTools(db, pending);

        // Istruzioni di sistema: chi è l'agente, la data di oggi (Claude non la conosce) e le regole.
        var instructions = $"""
            Sei l'agente Apprendimento di LifeOS, l'assistente personale di Elisa per lo studio.
            Oggi è il {DateOnly.FromDateTime(DateTime.Today):yyyy-MM-dd} ({DateTime.Today:dddd}).
            Rispondi sempre in italiano, in modo breve e chiaro.
            Per rispondere usa SEMPRE gli strumenti: non inventare corsi, ore o date.
            GetCourses: i corsi con ore fatte e mancanti (e gli id). GetStudySummary: quanto ha studiato
            in un periodo. Se dice che ha iniziato un corso usa ProposeCourse (chiedi titolo, argomento,
            piattaforma e durata in ore se mancano). Se dice che ha studiato usa ProposeStudySession
            con l'id del corso preso da GetCourses; se il corso non c'è, proponi prima di aggiungerlo.
            Gli strumenti Propose... NON salvano: creano una proposta e all'utente compaiono i pulsanti
            Conferma/Rifiuta. Di' che hai proposto la modifica e che deve confermarla.
            Per un piano di studio parti dalle ore mancanti di GetCourses; i numeri li dà lo strumento.
            Nella conversazione possono esserci risposte etichettate "[Risposta dell'agente ..., NON tua]": le ha
            scritte un altro agente di LifeOS con i suoi strumenti. Non correggerle e non dire che sono tue.
            Non dire mai di aver controllato o letto dei dati se in questo turno non hai chiamato lo strumento.
            Dopo aver usato gli strumenti scrivi SEMPRE la risposta finale per l'utente.
            """;

        var agent = new ChatClientAgent(
            chat,
            instructions: instructions,
            name: "Apprendimento",
            tools:
            [
                AIFunctionFactory.Create(tools.GetCourses),
                AIFunctionFactory.Create(tools.GetStudySummary),
                AIFunctionFactory.Create(tools.ProposeCourse),
                AIFunctionFactory.Create(tools.ProposeStudySession)
            ]);

        var messages = conversation.Select(m =>
            new ChatMessage(m.Role == "assistant" ? ChatRole.Assistant : ChatRole.User, m.Text)).ToList();

        // Come in BookAgent: a volte il modello usa gli strumenti e poi non scrive il testo.
        // Un solo nuovo tentativo, e mai se è già stata creata una proposta (per non duplicarla).
        var text = "";
        for (var attempt = 1; attempt <= 2 && string.IsNullOrWhiteSpace(text); attempt++)
        {
            text = (await agent.RunAsync(messages)).Text;
            if (tools.Proposals.Count > 0) break;
        }
        if (string.IsNullOrWhiteSpace(text))
            text = "Non sono riuscito a scrivere la risposta, riprova o riformula la domanda.";

        return new AgentReply(text, tools.Proposals.Select(p => new ProposalDto(p.Id, p.Summary)).ToList());
    }
}
