using System.Text.Json;            // lettura delle risposte JSON dell'API
using System.Text.RegularExpressions;
using System.Xml;                  // XmlConvert.ToTimeSpan: legge le durate "PT1H2M3S"

namespace LifeOS.Api.Services;

/// <summary>
/// Legge le playlist pubbliche con la YouTube Data API v3 (chiave in YouTube:ApiKey, dal .env in Docker).
/// La chiave dà accesso solo a dati PUBBLICI (playlist, durate dei video): la cronologia di visione non
/// è disponibile nell'API dal 2016, per questo arriva a parte dall'export di Google Takeout (WatchHistoryImporter).
/// </summary>
public class YouTubeService(HttpClient http, IConfiguration config)
{
    /// <summary>Un video della playlist, già con la durata.</summary>
    public record PlaylistVideo(string VideoId, string Title, int Position, int DurationSeconds);

    /// <summary>Una playlist: titolo, canale e video (esclusi quelli privati o eliminati, che non hanno durata).</summary>
    public record Playlist(string Id, string Title, string Channel, List<PlaylistVideo> Videos);

    private string ApiKey => config["YouTube:ApiKey"] is { Length: > 0 } key
        ? key
        : throw new InvalidOperationException("Manca la chiave YouTube (YOUTUBE_API_KEY nel .env).");

    /// <summary>
    /// Scarica titolo, video e durate di una playlist. L'API restituisce al massimo 50 elementi per
    /// chiamata, quindi si scorre pagina per pagina (nextPageToken). Costo: circa 2 unità di quota ogni
    /// 50 video, su 10.000 gratuite al giorno.
    /// </summary>
    public async Task<Playlist> GetPlaylistAsync(string playlistId, CancellationToken ct = default)
    {
        // 1. Titolo della playlist e nome del canale.
        using var info = await GetJsonAsync($"playlists?part=snippet&id={playlistId}", ct);
        var items = info.RootElement.GetProperty("items");
        if (items.GetArrayLength() == 0)
            throw new InvalidOperationException("Playlist non trovata: controlla il link (deve essere pubblica o non in elenco).");
        var snippet = items[0].GetProperty("snippet");
        var title = snippet.GetProperty("title").GetString()!;
        var channel = snippet.GetProperty("channelTitle").GetString()!;

        // 2. Elenco dei video, 50 alla volta.
        var entries = new List<(string Id, string Title, int Position)>();
        string? page = null;
        do
        {
            var url = $"playlistItems?part=snippet&maxResults=50&playlistId={playlistId}" + (page is null ? "" : $"&pageToken={page}");
            using var doc = await GetJsonAsync(url, ct);
            foreach (var item in doc.RootElement.GetProperty("items").EnumerateArray())
            {
                var s = item.GetProperty("snippet");
                entries.Add((s.GetProperty("resourceId").GetProperty("videoId").GetString()!,
                             s.GetProperty("title").GetString()!, s.GetProperty("position").GetInt32()));
            }
            page = doc.RootElement.TryGetProperty("nextPageToken", out var next) ? next.GetString() : null;
        } while (page is not null);

        // 3. Durate, sempre 50 video per chiamata. I video privati o eliminati non tornano: restano fuori.
        var durations = new Dictionary<string, int>();
        foreach (var chunk in entries.Select(e => e.Id).Distinct().Chunk(50))
        {
            using var doc = await GetJsonAsync($"videos?part=contentDetails&id={string.Join(',', chunk)}", ct);
            foreach (var v in doc.RootElement.GetProperty("items").EnumerateArray())
                durations[v.GetProperty("id").GetString()!] = ParseDuration(v.GetProperty("contentDetails").GetProperty("duration").GetString());
        }

        var videos = entries
            .Where(e => durations.ContainsKey(e.Id))
            .DistinctBy(e => e.Id)
            .Select(e => new PlaylistVideo(e.Id, e.Title, e.Position, durations[e.Id]))
            .OrderBy(v => v.Position)
            .ToList();
        return new Playlist(playlistId, title, channel, videos);
    }

    /// <summary>Chiamata GET all'API con la chiave; in caso di errore riporta il messaggio di Google (senza la chiave).</summary>
    private async Task<JsonDocument> GetJsonAsync(string pathAndQuery, CancellationToken ct)
    {
        using var response = await http.GetAsync($"https://www.googleapis.com/youtube/v3/{pathAndQuery}&key={ApiKey}", ct);
        var body = await response.Content.ReadAsStringAsync(ct);
        if (!response.IsSuccessStatusCode)
        {
            var message = body;
            try { message = JsonDocument.Parse(body).RootElement.GetProperty("error").GetProperty("message").GetString() ?? body; } catch (JsonException) { }
            throw new InvalidOperationException($"YouTube API {(int)response.StatusCode}: {message}");
        }
        return JsonDocument.Parse(body);
    }

    // ─── Funzioni di supporto (statiche: si testano senza rete) ───

    /// <summary>
    /// Ricava l'id della playlist da un link ("...playlist?list=PLxxx", "...watch?v=abc&amp;list=PLxxx")
    /// o lo accetta così com'è se è già un id. null se non lo trova.
    /// </summary>
    public static string? ParsePlaylistId(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return null;
        input = input.Trim();
        var match = Regex.Match(input, @"[?&]list=([A-Za-z0-9_-]+)");
        if (match.Success) return match.Groups[1].Value;
        return Regex.IsMatch(input, @"^[A-Za-z0-9_-]{10,64}$") && !input.Contains('/') ? input : null;
    }

    /// <summary>Ricava l'id del video da un link "youtube.com/watch?v=..." o "youtu.be/..."; null se non lo trova.</summary>
    public static string? ParseVideoId(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return null;
        var match = Regex.Match(url, @"(?:[?&]v=|youtu\.be/)([A-Za-z0-9_-]{6,20})");
        return match.Success ? match.Groups[1].Value : null;
    }

    /// <summary>Durata ISO 8601 dell'API ("PT1H2M3S" = 1 ora, 2 minuti, 3 secondi) → secondi; 0 se non valida.</summary>
    public static int ParseDuration(string? iso)
    {
        if (string.IsNullOrWhiteSpace(iso)) return 0;
        try { return (int)XmlConvert.ToTimeSpan(iso).TotalSeconds; }
        catch (FormatException) { return 0; }
    }
}
