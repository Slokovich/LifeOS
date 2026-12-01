using LifeOS.Api.Agents;   // OrchestratorAgent: scrive il recap con gli agenti
using LifeOS.Api.Dtos;     // RecapDto

namespace LifeOS.Api.Services;

/// <summary>
/// Il recap mensile completo: lo fa scrivere all'orchestratore (agenti Libri e Apprendimento) e lo pubblica su
/// Notion tramite MCP. Sta in un servizio perché lo usano in due: l'endpoint POST /api/recap (a mano) e
/// RecapScheduler (in automatico il 1° del mese).
/// </summary>
public class RecapService(OrchestratorAgent orchestrator, NotionPublisher notion, ILogger<RecapService> logger)
{
    /// <summary>
    /// Genera il recap del mese e, se publish è true e Notion è configurato, lo pubblica (o aggiorna la pagina
    /// già esistente). Se la pubblicazione fallisce il recap si restituisce lo stesso, con il motivo in NotionError.
    /// </summary>
    public async Task<RecapDto> CreateAsync(int year, int month, bool publish, CancellationToken ct = default)
    {
        var recap = await orchestrator.RecapAsync(year, month);
        if (!publish || !notion.IsConfigured) return recap;

        try
        {
            // Titolo fisso deciso dal codice (serve identico per riconoscere i duplicati); nel contenuto si
            // toglie il titolo "# ..." scritto da Claude, che altrimenti comparirebbe due volte.
            var (page, created) = await notion.PublishAsync(OrchestratorAgent.RecapTitle(year, month), RemoveTitleLine(recap.Text), ct);
            return recap with { NotionUrl = page.Url, NotionReplaced = !created };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Pubblicazione del recap {Year}-{Month} su Notion fallita", year, month);
            return recap with { NotionError = $"{ex.GetType().Name}: {ex.Message}" };
        }
    }

    /// <summary>Toglie la prima riga se è un titolo Markdown "# ..." (il titolo va nel nome della pagina Notion).</summary>
    public static string RemoveTitleLine(string markdown)
    {
        var lines = markdown.Replace("\r\n", "\n").Split('\n');
        return lines.Length > 0 && lines[0].StartsWith("# ") ? string.Join('\n', lines.Skip(1)).Trim() : markdown.Trim();
    }
}
