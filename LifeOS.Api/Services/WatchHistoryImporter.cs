using System.Text.Json;              // lettura di watch-history.json
using LifeOS.Api.Data;               // LifeOSDbContext
using LifeOS.Api.Models;             // CourseVideo, StudySession
using Microsoft.EntityFrameworkCore;

namespace LifeOS.Api.Services;

/// <summary>
/// Importa la cronologia di YouTube esportata da Google Takeout (watch-history.json, formato JSON) e la
/// trasforma in STUDIO: i video visti che fanno parte di un corso importato da YouTube vengono segnati come
/// visti, e per ogni giorno e corso nasce una StudySession con i minuti dei video visti.
/// Così chat, agente Apprendimento e recap mensile vedono lo studio su YouTube senza modifiche.
/// Funziona come l'import del CSV di Goodreads: si può ripetere, conta solo i video visti per la prima volta.
/// La cronologia resta nel database solo come "visto il" dei video dei corsi: il resto viene ignorato.
/// </summary>
public class WatchHistoryImporter(LifeOSDbContext db)
{
    /// <summary>Una riga della cronologia: quale video e quando (in UTC, come nel file).</summary>
    public record Entry(string VideoId, DateTime WatchedAtUtc);

    /// <summary>Riepilogo dell'import, mostrato nella pagina /courses.</summary>
    public record Result(int EntriesRead, int NewlyWatched, int SessionsCreated, int MinutesAdded, int CoursesCompleted);

    /// <summary>Legge il file, segna i video dei corsi visti per la prima volta e crea le sessioni di studio.</summary>
    public async Task<Result> ImportAsync(Stream json, CancellationToken ct = default)
    {
        var entries = await ParseAsync(json, ct);

        // Per ogni video la PRIMA volta che è stato visto (rivederlo non è nuovo studio).
        var firstWatch = entries.GroupBy(e => e.VideoId).ToDictionary(g => g.Key, g => g.Min(e => e.WatchedAtUtc));
        var ids = firstWatch.Keys.ToList();

        // Solo i video dei corsi, ancora da vedere: la cronologia può avere migliaia di video estranei.
        var newlyWatched = await db.CourseVideos
            .Where(v => v.WatchedAt == null && ids.Contains(v.YouTubeVideoId))
            .ToListAsync(ct);
        foreach (var video in newlyWatched)
            video.WatchedAt = firstWatch[video.YouTubeVideoId].ToLocalTime(); // ora italiana (TZ in Docker)

        var sessions = BuildSessions(newlyWatched);
        db.StudySessions.AddRange(sessions);

        await db.SaveChangesAsync(ct);

        // Un corso è finito quando tutti i suoi video sono stati visti (controllo dopo il salvataggio,
        // così il database conosce già i "visto il" appena aggiunti).
        var courseIds = newlyWatched.Select(v => v.CourseId).Distinct().ToList();
        var completed = await db.Courses
            .Where(c => courseIds.Contains(c.Id) && !c.IsCompleted && c.Videos.All(v => v.WatchedAt != null))
            .ToListAsync(ct);
        completed.ForEach(c => c.IsCompleted = true);
        await db.SaveChangesAsync(ct);
        return new Result(entries.Count, newlyWatched.Count, sessions.Count, sessions.Sum(s => s.ActualMinutes ?? 0), completed.Count);
    }

    /// <summary>
    /// Legge watch-history.json: un elenco di oggetti con "titleUrl" (link al video) e "time" (data e ora UTC).
    /// Le righe senza link (video eliminati, annunci) si saltano. Lettura "a flusso": il file può essere grande.
    /// </summary>
    public static async Task<List<Entry>> ParseAsync(Stream json, CancellationToken ct = default)
    {
        var entries = new List<Entry>();
        await foreach (var item in JsonSerializer.DeserializeAsyncEnumerable<JsonElement>(json, cancellationToken: ct))
        {
            if (item.ValueKind != JsonValueKind.Object) continue;
            var videoId = item.TryGetProperty("titleUrl", out var url) ? YouTubeService.ParseVideoId(url.GetString()) : null;
            if (videoId is null || !item.TryGetProperty("time", out var time) || !time.TryGetDateTime(out var when)) continue;
            entries.Add(new Entry(videoId, when.ToUniversalTime()));
        }
        return entries;
    }

    /// <summary>
    /// Raggruppa i video visti per corso e per giorno: una StudySession per gruppo, con i minuti = somma delle
    /// durate dei video (approssimazione: un video aperto conta per intero) e l'ora del primo video del giorno.
    /// </summary>
    public static List<StudySession> BuildSessions(IEnumerable<CourseVideo> watched) =>
        watched
            .Where(v => v.WatchedAt is not null)
            .GroupBy(v => (v.CourseId, Day: v.WatchedAt!.Value.Date))
            .Select(g =>
            {
                var minutes = Math.Max(1, (int)Math.Round(g.Sum(v => v.DurationSeconds) / 60.0));
                return new StudySession
                {
                    CourseId = g.Key.CourseId,
                    ScheduledStart = g.Min(v => v.WatchedAt!.Value),
                    PlannedMinutes = minutes,
                    ActualMinutes = minutes,
                    IsCompleted = true,
                    Notes = $"YouTube (Takeout): {g.Count()} video"
                };
            })
            .OrderBy(s => s.ScheduledStart)
            .ToList();
}
