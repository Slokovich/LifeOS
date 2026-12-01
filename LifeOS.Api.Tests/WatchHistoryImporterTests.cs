using System.Text;         // Encoding: per creare il file JSON in memoria
using LifeOS.Api.Models;   // CourseVideo
using LifeOS.Api.Services; // WatchHistoryImporter

namespace LifeOS.Api.Tests;

/// <summary>
/// Test dell'import della cronologia di Google Takeout: lettura del file e trasformazione in sessioni di studio.
/// Regole (decise per LifeOS): una sessione per corso e per giorno; minuti = somma delle durate dei video visti.
/// </summary>
public class WatchHistoryImporterTests
{
    // ─── 1. Lettura di watch-history.json ───

    [Fact]
    public async Task FileTakeout_LeggeVideoEOra_SaltaLeRigheSenzaLink()
    {
        // Prepara: lo stesso formato del file di Takeout (le righe senza "titleUrl" sono video eliminati).
        var json = """
            [
              { "header": "YouTube", "title": "Hai guardato Lezione 1", "titleUrl": "https://www.youtube.com/watch?v=abcdefghijk", "time": "2026-11-20T18:30:00.000Z" },
              { "header": "YouTube", "title": "Hai guardato un video che è stato rimosso", "time": "2026-11-19T10:00:00.000Z" }
            ]
            """;

        var entries = await WatchHistoryImporter.ParseAsync(new MemoryStream(Encoding.UTF8.GetBytes(json)));

        var entry = Assert.Single(entries);
        Assert.Equal("abcdefghijk", entry.VideoId);
        Assert.Equal(new DateTime(2026, 11, 20, 18, 30, 0, DateTimeKind.Utc), entry.WatchedAtUtc);
    }

    // ─── 2. Sessioni di studio ───

    [Fact]
    public void DueVideoStessoCorsoStessoGiorno_UnaSessioneConLaSommaDeiMinuti()
    {
        var videos = new List<CourseVideo>
        {
            Video(courseId: 1, seconds: 600, watched: new DateTime(2026, 11, 20, 18, 0, 0)), // 10 minuti
            Video(courseId: 1, seconds: 900, watched: new DateTime(2026, 11, 20, 21, 0, 0))  // 15 minuti
        };

        var sessions = WatchHistoryImporter.BuildSessions(videos);

        var session = Assert.Single(sessions);
        Assert.Equal(25, session.ActualMinutes);
        Assert.Equal(new DateTime(2026, 11, 20, 18, 0, 0), session.ScheduledStart); // ora del primo video del giorno
        Assert.True(session.IsCompleted);
    }

    [Fact]
    public void GiorniOCorsiDiversi_SessioniSeparate()
    {
        var videos = new List<CourseVideo>
        {
            Video(courseId: 1, seconds: 600, watched: new DateTime(2026, 11, 20, 18, 0, 0)),
            Video(courseId: 1, seconds: 600, watched: new DateTime(2026, 11, 21, 18, 0, 0)), // giorno dopo
            Video(courseId: 2, seconds: 600, watched: new DateTime(2026, 11, 20, 19, 0, 0))  // altro corso
        };

        Assert.Equal(3, WatchHistoryImporter.BuildSessions(videos).Count);
    }

    [Fact]
    public void VideoNonVisto_NessunaSessione()
    {
        var videos = new List<CourseVideo> { Video(courseId: 1, seconds: 600, watched: null) };

        Assert.Empty(WatchHistoryImporter.BuildSessions(videos));
    }

    /// <summary>Crea un video di prova in memoria (niente database, §7).</summary>
    private static CourseVideo Video(int courseId, int seconds, DateTime? watched) => new()
    {
        CourseId = courseId, YouTubeVideoId = Guid.NewGuid().ToString("N")[..11], Title = "Lezione",
        DurationSeconds = seconds, WatchedAt = watched
    };
}
