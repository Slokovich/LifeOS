using LifeOS.Api.Services; // YouTubeService (funzioni statiche, senza rete)

namespace LifeOS.Api.Tests;

/// <summary>
/// Test della lettura di link e durate di YouTube. Le risposte attese vengono dal formato di YouTube
/// (link "list=", "watch?v=", "youtu.be/"; durate ISO 8601 dell'API), non da ciò che fa il codice.
/// </summary>
public class YouTubeServiceTests
{
    // ─── 1. Id della playlist ───

    [Theory]
    [InlineData("https://www.youtube.com/playlist?list=PLabc123_-XYZ", "PLabc123_-XYZ")]
    [InlineData("https://www.youtube.com/watch?v=dQw4w9WgXcQ&list=PLabc123_-XYZ&index=2", "PLabc123_-XYZ")] // link di un video della playlist
    [InlineData("PLabc123_-XYZ", "PLabc123_-XYZ")]                                                          // già un id
    public void LinkDiPlaylist_IdRiconosciuto(string link, string atteso)
    {
        Assert.Equal(atteso, YouTubeService.ParsePlaylistId(link));
    }

    [Theory]
    [InlineData("https://www.youtube.com/watch?v=dQw4w9WgXcQ")] // un video singolo non è una playlist
    [InlineData("")]
    public void LinkSenzaPlaylist_Null(string link)
    {
        Assert.Null(YouTubeService.ParsePlaylistId(link));
    }

    // ─── 2. Id del video (cronologia di Takeout) ───

    [Theory]
    [InlineData("https://www.youtube.com/watch?v=dQw4w9WgXcQ", "dQw4w9WgXcQ")]
    [InlineData("https://youtu.be/dQw4w9WgXcQ", "dQw4w9WgXcQ")]
    public void LinkDiVideo_IdRiconosciuto(string link, string atteso)
    {
        Assert.Equal(atteso, YouTubeService.ParseVideoId(link));
    }

    // ─── 3. Durate ───

    [Theory]
    [InlineData("PT1H2M3S", 3723)] // 1 ora + 2 minuti + 3 secondi
    [InlineData("PT15M", 900)]
    [InlineData("PT45S", 45)]
    [InlineData("", 0)]           // dato mancante: non deve far fallire l'import
    public void DurataIso_InSecondi(string durata, int secondi)
    {
        Assert.Equal(secondi, YouTubeService.ParseDuration(durata));
    }
}
