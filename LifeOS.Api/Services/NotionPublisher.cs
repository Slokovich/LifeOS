using System.Text.Json;                // JsonSerializer, JsonDocument: argomenti e risultati degli strumenti MCP
using ModelContextProtocol.Client;    // McpClient, StdioClientTransport: il CLIENT MCP
using ModelContextProtocol.Protocol;  // CallToolResult, TextContentBlock

namespace LifeOS.Api.Services;

/// <summary>
/// Pubblica una pagina su Notion tramite MCP (Model Context Protocol). LifeOS fa da CLIENT MCP:
/// avvia il server MCP ufficiale di Notion (@notionhq/notion-mcp-server, un programma Node.js) come
/// processo figlio e gli parla in JSON-RPC sullo standard input/output ("trasporto stdio").
/// Il server traduce le chiamate agli strumenti MCP in chiamate all'API di Notion con il token.
/// Usati due strumenti del server: API-post-page (crea la pagina) e API-update-page-markdown (ne scrive il testo).
/// Configurazione: Notion:Token (token della "dev connection") e Notion:ParentPageId (pagina "LifeOS recap",
/// condivisa con la connessione); in Docker arrivano dal .env (CLAUDE.md §5).
/// </summary>
public class NotionPublisher(IConfiguration config, ILoggerFactory loggerFactory)
{
    /// <summary>Una pagina di Notion: id (per modificarla) e indirizzo (da mostrare all'utente).</summary>
    public record NotionPage(string Id, string Url);

    /// <summary>Versione fissa del server MCP di Notion (§7: mai versioni "jolly"). Verificata il 2026-12-01.</summary>
    public const string ServerPackage = "@notionhq/notion-mcp-server@2.6.1";

    private string? Token => config["Notion:Token"];
    private string? ParentPageId => config["Notion:ParentPageId"];

    /// <summary>True se token e pagina sono configurati: senza, il recap si genera ma non si pubblica.</summary>
    public bool IsConfigured => !string.IsNullOrWhiteSpace(Token) && !string.IsNullOrWhiteSpace(ParentPageId);

    /// <summary>
    /// Cerca tra le sottopagine di "LifeOS recap" quella con questo titolo; null se non c'è.
    /// Usata dal recap automatico per non rigenerare (e pagare) un recap già pubblicato.
    /// </summary>
    public async Task<NotionPage?> FindPageAsync(string title, CancellationToken ct = default)
    {
        await using var client = await ConnectAsync(ct);
        return await FindChildPageAsync(client, title, ct);
    }

    /// <summary>
    /// Pubblica il recap come sottopagina di "LifeOS recap". Se esiste già una pagina con lo stesso titolo ne
    /// SOSTITUISCE il contenuto invece di crearne un'altra (niente duplicati, CLAUDE.md §9 #38).
    /// Created = true se la pagina è nuova. Lancia un'eccezione se il server MCP o Notion rispondono con un errore.
    /// </summary>
    public async Task<(NotionPage Page, bool Created)> PublishAsync(string title, string markdown, CancellationToken ct = default)
    {
        await using var client = await ConnectAsync(ct);

        // 1. C'è già? Allora si riusa quella pagina.
        var page = await FindChildPageAsync(client, title, ct);
        var created = page is null;

        // 2. Altrimenti si crea la pagina vuota sotto la pagina madre. Gli argomenti seguono lo schema dello
        //    strumento (stesso formato dell'API di Notion: parent + properties.title).
        if (page is null)
        {
            var result = await CallAsync(client, "API-post-page", new
            {
                parent = new { page_id = ParentPageId },
                properties = new { title = new { title = new[] { new { text = new { content = title } } } } }
            }, ct);
            page = new NotionPage(result.GetProperty("id").GetString()!, result.GetProperty("url").GetString()!);
        }

        // 3. Scrive (o riscrive) il contenuto in Markdown: lo strumento lo converte nei blocchi di Notion.
        await CallAsync(client, "API-update-page-markdown", new
        {
            page_id = page.Id,
            type = "replace_content",
            replace_content = new { new_str = markdown }
        }, ct);

        return (page, created);
    }

    /// <summary>
    /// Avvia il server MCP di Notion e si collega (handshake "initialize" del protocollo).
    /// Chi lo chiama usa "await using": alla fine il server viene spento, anche in caso di errore.
    /// </summary>
    private async Task<McpClient> ConnectAsync(CancellationToken ct)
    {
        if (!IsConfigured) throw new InvalidOperationException("Notion non configurato (Notion:Token e Notion:ParentPageId).");

        // Di default con "npx" (scarica il pacchetto la prima volta); in Docker il server è già installato
        // nell'immagine e Notion:McpCommand = "notion-mcp-server" evita il download.
        var command = config["Notion:McpCommand"];
        var transport = new StdioClientTransport(new StdioClientTransportOptions
        {
            Name = "Notion",
            Command = string.IsNullOrWhiteSpace(command) ? "npx" : command,
            Arguments = string.IsNullOrWhiteSpace(command) ? ["-y", ServerPackage] : [],
            // Il token passa come variabile d'ambiente del processo figlio, mai sulla riga di comando (si vedrebbe nei log).
            EnvironmentVariables = new Dictionary<string, string?> { ["NOTION_TOKEN"] = Token }
        });
        return await McpClient.CreateAsync(transport, loggerFactory: loggerFactory, cancellationToken: ct);
    }

    /// <summary>
    /// Scorre le sottopagine della pagina madre con lo strumento API-get-block-children (100 alla volta,
    /// seguendo next_cursor se ce ne sono di più) e restituisce quella con il titolo cercato.
    /// </summary>
    private async Task<NotionPage?> FindChildPageAsync(McpClient client, string title, CancellationToken ct)
    {
        string? cursor = null;
        do
        {
            var children = await CallAsync(client, "API-get-block-children", cursor is null
                ? new { block_id = ParentPageId, page_size = 100 }
                : (object)new { block_id = ParentPageId, page_size = 100, start_cursor = cursor }, ct);

            foreach (var block in children.GetProperty("results").EnumerateArray())
            {
                if (block.GetProperty("type").GetString() == "child_page"
                    && block.GetProperty("child_page").GetProperty("title").GetString() == title)
                {
                    // Il blocco non contiene l'indirizzo: lo chiediamo con API-retrieve-a-page.
                    var id = block.GetProperty("id").GetString()!;
                    var details = await CallAsync(client, "API-retrieve-a-page", new { page_id = id }, ct);
                    return new NotionPage(id, details.GetProperty("url").GetString()!);
                }
            }
            cursor = children.TryGetProperty("next_cursor", out var next) && next.ValueKind == JsonValueKind.String ? next.GetString() : null;
        } while (cursor is not null);
        return null;
    }

    /// <summary>
    /// Chiama uno strumento del server MCP e restituisce la risposta (JSON dell'API di Notion).
    /// Gli argomenti diventano JsonElement: il client MCP sa sempre come inviarli.
    /// </summary>
    private static async Task<JsonElement> CallAsync(McpClient client, string tool, object args, CancellationToken ct)
    {
        var element = JsonSerializer.SerializeToElement(args);
        var arguments = element.EnumerateObject().ToDictionary(p => p.Name, p => (object?)p.Value);

        CallToolResult result = await client.CallToolAsync(tool, arguments, cancellationToken: ct);
        var text = string.Concat(result.Content.OfType<TextContentBlock>().Select(c => c.Text));

        // Il server segnala gli errori di Notion (es. pagina non condivisa) con IsError o con "object": "error".
        using var doc = JsonDocument.Parse(text);
        if (result.IsError == true || (doc.RootElement.TryGetProperty("object", out var o) && o.GetString() == "error"))
            throw new InvalidOperationException($"Notion ({tool}): {text}");
        return doc.RootElement.Clone();
    }
}
