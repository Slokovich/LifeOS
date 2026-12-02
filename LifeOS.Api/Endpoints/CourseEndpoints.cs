using LifeOS.Api.Agents;              // LearningTools.StudiedMinutes: stesso conteggio dell'agente Apprendimento
using LifeOS.Api.Data;                // LifeOSDbContext
using LifeOS.Api.Dtos;                // CourseDto, AddYouTubeCourseRequest
using LifeOS.Api.Models;              // Course, CourseVideo
using LifeOS.Api.Services;            // YouTubeService, WatchHistoryImporter
using Microsoft.AspNetCore.Mvc;       // RequestSizeLimit
using Microsoft.EntityFrameworkCore;

namespace LifeOS.Api.Endpoints;

/// <summary>
/// Endpoint dei corsi (pagina /courses): elenco con avanzamento, aggiunta di un corso da una playlist di
/// YouTube e import della cronologia di YouTube esportata da Google Takeout.
/// Sono azioni chieste dall'utente dalla pagina (come l'import del CSV di Goodreads), non dagli agenti:
/// per questo scrivono subito, senza passare dalle proposte con conferma (§12.1 regola 2 vale per gli agenti).
/// </summary>
public static class CourseEndpoints
{
    /// <summary>Registra gli endpoint sotto /api/courses. Viene chiamato da Program.cs.</summary>
    public static void MapCourseEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/courses");

        // GET /api/courses → tutti i corsi con ore fatte (dalle sessioni di studio, come l'agente) e video visti.
        group.MapGet("/", async (LifeOSDbContext db) =>
        {
            var courses = await db.Courses.Include(c => c.Sessions).Include(c => c.Videos).OrderBy(c => c.Title).ToListAsync();
            return courses.Select(c => new CourseDto(
                c.Id, c.Title, c.Topic, c.Platform, c.TotalHours, c.IsCompleted,
                HoursDone: Math.Round(LearningTools.StudiedMinutes(c.Sessions) / 60.0, 1),
                Videos: c.Videos.Count,
                VideosWatched: c.Videos.Count(v => v.WatchedAt != null),
                c.YouTubePlaylistId));
        });

        // POST /api/courses/youtube { url, topic } → crea il corso dalla playlist: titolo, canale, video e durata
        // totale esatta (somma delle durate). La stessa playlist non si importa due volte (409).
        group.MapPost("/youtube", async (AddYouTubeCourseRequest request, YouTubeService youtube, LifeOSDbContext db) =>
        {
            var playlistId = YouTubeService.ParsePlaylistId(request.Url);
            if (playlistId is null)
                return Results.BadRequest("Link non valido: serve il link di una playlist (contiene \"list=\").");
            if (await db.Courses.AnyAsync(c => c.YouTubePlaylistId == playlistId))
                return Results.Conflict("Questa playlist è già tra i tuoi corsi.");

            YouTubeService.Playlist playlist;
            try { playlist = await youtube.GetPlaylistAsync(playlistId); }
            catch (Exception ex) { return Results.BadRequest(ex.Message); }
            if (playlist.Videos.Count == 0)
                return Results.BadRequest("La playlist non contiene video visibili.");

            var course = new Course
            {
                Title = Cut(playlist.Title, 300),
                Topic = Cut(string.IsNullOrWhiteSpace(request.Topic) ? playlist.Channel : request.Topic.Trim(), 100),
                Platform = "YouTube",
                TotalHours = Math.Round(playlist.Videos.Sum(v => v.DurationSeconds) / 3600.0, 1),
                YouTubePlaylistId = playlistId,
                Videos = playlist.Videos.Select(v => new CourseVideo
                {
                    YouTubeVideoId = v.VideoId, Title = Cut(v.Title, 300), Position = v.Position, DurationSeconds = v.DurationSeconds
                }).ToList()
            };
            db.Courses.Add(course);
            await db.SaveChangesAsync();
            return Results.Ok(new { course.Id, course.Title, course.Topic, course.TotalHours, videos = course.Videos.Count });
        });

        // POST /api/courses/youtube/history → riceve watch-history.json (Google Takeout, formato JSON) nel campo "file".
        // Limite 100 MB: la cronologia di anni può essere grande. DisableAntiforgery: vedi l'import di Goodreads (§8).
        group.MapPost("/youtube/history", async (IFormFile file, WatchHistoryImporter importer) =>
        {
            if (file.Length == 0) return Results.BadRequest("Il file è vuoto.");
            if (!file.FileName.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                return Results.BadRequest("Serve il file watch-history.json di Google Takeout (formato JSON, non HTML).");

            await using var stream = file.OpenReadStream();
            try { return Results.Ok(await importer.ImportAsync(stream)); }
            catch (System.Text.Json.JsonException) { return Results.BadRequest("Il file non è un JSON valido: in Takeout scegli il formato JSON per la cronologia."); }
        })
        .DisableAntiforgery()
        .WithMetadata(new RequestSizeLimitAttribute(100_000_000));
    }

    /// <summary>Accorcia un testo alla lunghezza massima della colonna (i titoli di YouTube arrivano fino a 100 caratteri, ma per sicurezza).</summary>
    private static string Cut(string text, int max) => text.Length <= max ? text : text[..max];
}
