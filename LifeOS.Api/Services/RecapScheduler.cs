using LifeOS.Api.Agents;   // OrchestratorAgent.RecapTitle

namespace LifeOS.Api.Services;

/// <summary>
/// Recap AUTOMATICO: servizio in background (BackgroundService) che parte con l'API e gira finché è accesa.
/// Ogni 6 ore controlla se il recap del mese scorso è già su Notion; se manca lo genera e lo pubblica.
/// Effetto: il recap di novembre esce nelle prime ore del 1° dicembre, e se quel giorno il container era
/// spento esce alla prima accensione successiva. Il controllo "c'è già?" evita duplicati e costi:
/// un recap già pubblicato non viene rigenerato (nessuna chiamata a Claude).
/// Attivo solo con Recap:AutoPublish = true (in docker-compose.yml) e Notion configurato: con dotnet run
/// resta spento, così due copie di LifeOS non pubblicano insieme.
/// </summary>
public class RecapScheduler(IServiceScopeFactory scopes, IConfiguration config, ILogger<RecapScheduler> logger) : BackgroundService
{
    /// <summary>Ogni quanto si controlla. Un controllo costa solo l'avvio del server MCP e una lettura su Notion.</summary>
    public static readonly TimeSpan Interval = TimeSpan.FromHours(6);

    /// <summary>Il ciclo principale: attende un minuto (l'API finisce di avviarsi), poi controlla ogni 6 ore.</summary>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!config.GetValue<bool>("Recap:AutoPublish"))
        {
            logger.LogInformation("Recap automatico spento (Recap:AutoPublish non è true)");
            return;
        }

        await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
        while (!stoppingToken.IsCancellationRequested)
        {
            // Un errore (Notion irraggiungibile, Claude occupato...) non deve fermare il servizio: si riprova al giro dopo.
            try { await RunOnceAsync(stoppingToken); }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(ex, "Recap automatico fallito, riprovo tra {Interval}", Interval);
            }
            await Task.Delay(Interval, stoppingToken);
        }
    }

    /// <summary>Un controllo: se manca il recap del mese scorso, lo genera e lo pubblica.</summary>
    private async Task RunOnceAsync(CancellationToken ct)
    {
        var lastMonth = DateOnly.FromDateTime(DateTime.Today).AddMonths(-1);

        // Il servizio vive quanto l'API, mentre agenti e database vivono una richiesta (scoped):
        // per ogni controllo si crea uno "scope", come fa ASP.NET Core per ogni richiesta HTTP.
        using var scope = scopes.CreateScope();
        var notion = scope.ServiceProvider.GetRequiredService<NotionPublisher>();
        if (!notion.IsConfigured) return;

        var title = OrchestratorAgent.RecapTitle(lastMonth.Year, lastMonth.Month);
        if (await notion.FindPageAsync(title, ct) is not null)
        {
            logger.LogInformation("{Title}: già su Notion, niente da fare", title);
            return;
        }

        logger.LogInformation("{Title}: non è ancora su Notion, lo genero", title);
        var recap = await scope.ServiceProvider.GetRequiredService<RecapService>()
            .CreateAsync(lastMonth.Year, lastMonth.Month, publish: true, ct);
        if (recap.NotionError is null)
            logger.LogInformation("{Title} pubblicato: {Url}", title, recap.NotionUrl);
        else
            logger.LogWarning("{Title} generato ma non pubblicato: {Error}", title, recap.NotionError);
    }
}
