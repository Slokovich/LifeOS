using LifeOS.Api.Agents; // OrchestratorAgent, LearningTools
using LifeOS.Api.Dtos;   // ChatMessageDto
using LifeOS.Api.Models; // StudySession

namespace LifeOS.Api.Tests;

/// <summary>
/// Test delle parti DETERMINISTICHE del prototipo multi-agente (senza chiamare l'IA):
/// come l'orchestratore legge la risposta del classificatore e come si contano i minuti di studio.
/// </summary>
public class LearningTests
{
    // ─── 1. Orchestratore: lettura della risposta del classificatore ───

    [Theory] // [Theory] + [InlineData] = lo stesso test ripetuto con dati diversi
    [InlineData("apprendimento", "apprendimento")]
    [InlineData(" Apprendimento.", "apprendimento")] // maiuscole, spazi e punto non contano
    [InlineData("libri", "libri")]
    [InlineData("non lo so", "libri")]              // risposta strana → agente Libri (il predefinito)
    [InlineData(null, "libri")]                     // nessuna risposta → agente Libri
    public void ParseRoute_RiconosceLAgente(string? rispostaClassificatore, string agenteAtteso)
    {
        Assert.Equal(agenteAtteso, OrchestratorAgent.ParseRoute(rispostaClassificatore));
    }

    [Fact]
    public void ForAgent_EtichettaSoloLeRisposteDegliAltriAgenti()
    {
        var conversazione = new List<ChatMessageDto>
        {
            new() { Role = "user", Text = "Quanti libri ho letto?" },
            new() { Role = "assistant", Agent = "libri", Text = "36 libri." },
            new() { Role = "user", Text = "Quali corsi seguo?" },
            new() { Role = "assistant", Agent = "apprendimento", Text = "Nessun corso." },
            new() { Role = "assistant", Text = "Risposta vecchia senza agente." }
        };

        var perApprendimento = OrchestratorAgent.ForAgent(conversazione, "apprendimento");

        Assert.StartsWith("[Risposta dell'agente libri, NON tua", perApprendimento[1].Text); // di un altro → etichettata
        Assert.Equal("Nessun corso.", perApprendimento[3].Text);                            // sua → invariata
        Assert.Equal("Risposta vecchia senza agente.", perApprendimento[4].Text);           // senza agente → invariata
        Assert.Equal("Quanti libri ho letto?", perApprendimento[0].Text);                   // utente → invariata
    }

    // ─── 2. Minuti di studio ───

    [Fact]
    public void MinutiStudiati_UsaGliEffettiviEIgnoraLeSessioniNonCompletate()
    {
        var sessioni = new[]
        {
            new StudySession { PlannedMinutes = 60, ActualMinutes = 45, IsCompleted = true },   // conta 45 (effettivi)
            new StudySession { PlannedMinutes = 30, ActualMinutes = null, IsCompleted = true }, // conta 30 (previsti)
            new StudySession { PlannedMinutes = 90, ActualMinutes = null, IsCompleted = false } // non conta (non fatta)
        };

        Assert.Equal(75, LearningTools.StudiedMinutes(sessioni));
    }
}
