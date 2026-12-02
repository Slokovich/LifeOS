// Il namespace raggruppa le classi; corrisponde alla cartella LifeOS.Api/Models.
namespace LifeOS.Api.Models;

/// <summary>
/// Un video di un corso preso da una playlist di YouTube (import con YouTubeService).
/// Serve a due cose: calcolare la durata esatta del corso e riconoscere, nella cronologia esportata da
/// Google Takeout, quali video del corso hai già visto (e quando). Ogni oggetto = una riga di CourseVideos.
/// </summary>
public class CourseVideo
{
    /// <summary>Identificativo unico, assegnato automaticamente dal database.</summary>
    public int Id { get; set; }

    /// <summary>Chiave esterna: il corso (la playlist) a cui appartiene il video.</summary>
    public int CourseId { get; set; }

    /// <summary>Il corso collegato (proprietà di navigazione, la riempie EF Core).</summary>
    public Course Course { get; set; } = null!;

    /// <summary>Id del video su YouTube, quello dopo "watch?v=" (11 caratteri, max 20).</summary>
    public required string YouTubeVideoId { get; set; }

    /// <summary>Titolo del video (max 300 caratteri).</summary>
    public required string Title { get; set; }

    /// <summary>Posizione nella playlist, da 0: l'ordine delle lezioni.</summary>
    public int Position { get; set; }

    /// <summary>Durata del video in secondi.</summary>
    public int DurationSeconds { get; set; }

    /// <summary>
    /// Prima volta che hai visto il video (dalla cronologia di Google Takeout, ora italiana); null = non ancora visto.
    /// Si riempie una volta sola: rivederlo non conta di nuovo come studio.
    /// </summary>
    public DateTime? WatchedAt { get; set; }
}
