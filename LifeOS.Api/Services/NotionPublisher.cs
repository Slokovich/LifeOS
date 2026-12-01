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
    /// <summary>Versione fissa del server MCP di Notion (§7: mai versioni "jolly"). Verificata il 2026-12-01.</summary>
    public const string ServerPackage = "@notionhq/notion-mcp-server@2.6.1";

    private string? Token => config["Notion:Token"];
    private string? ParentPageId => config["Notion:ParentPageId"];

    /// <summary>True se token e pagina sono configurati: senza, il recap si genera ma non si pubblica.</summary>
    public bool IsConfigured => !string.IsNullOrWhiteSpace(Token) && !string.IsNullOrWhiteSpace(ParentPageId);

    /// <summary>
    /// Crea una sottopagina di "LifeOS recap" con il titolo e il testo Markdown dati; restituisce l'indirizzo della pagina.
    /// Lancia un'eccezione se il server MCP o Notion rispondono con un errore.
    /// </summary>
    public async Task<string> PublishAsync(string title, string markdown, CancellationToken ct = default)
    {
        if (!IsConfigured) throw new InvalidOperationException("Notion non configurato (Notion:Token e Notion:ParentPageId).");

        // 1. Avvio del server MCP. Di default con "npx" (scarica il pacchetto la prima volta); in Docker
        //    il server è già installato nell'immagine e Notion:McpCommand = "notion-mcp-server" evita il download.
        var command = config["Notion:McpCommand"];
        var transport = new StdioClientTransport(new StdioClientTransportOptions
        {
            Name = "Notion",
            Command = string.IsNullOrWhiteSpace(command) ? "npx" : command,
            Arguments = string.IsNullOrWhiteSpace(command) ? ["-y", ServerPackage] : [],
            // Il token passa come variabile d'ambiente del processo figlio, mai sulla riga di comando (si vedrebbe nei log).
            EnvironmentVariables = new Dictionary<string, string?> { ["NOTION_TOKEN"] = Token }
        });
        await using var client = await McpClient.CreateAsync(transport, loggerFactory: loggerFactory, cancellationToken: ct);

        // 2. Crea la pagina vuota sotto la pagina madre. Gli argomenti seguono lo schema dello strumento
        //    (stesso formato dell'API di Notion: parent + properties.title).
        var created = await CallAsync(client, "API-post-page", new
        {
            parent = new { page_id = ParentPageId },
            properties = new { title = new { title = new[] { new { text = new { content = title } } } } }
        }, ct);
        var pageId = created.GetProperty("id").GetString()!;
        var url = created.GetProperty("url").GetString()!;

        // 3. Scrive il contenuto in Markdown (lo strumento lo converte nei blocchi di Notion).
        await CallAsync(client, "API-update-page-markdown", new
        {
            page_id = pageId,
            type = "replace_content",
            replace_content = new { new_str = markdown }
        }, ct);

        return url;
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
