// Il namespace corrisponde alla cartella LifeOS.Web/Models.
namespace LifeOS.Web.Models;

/// <summary>
/// Un corso come lo vede il frontend: copia di LifeOS.Api.Dtos.CourseDto (GET /api/courses).
/// Se cambia il DTO dell'API, aggiornare anche questa classe (CLAUDE.md §9 #8).
/// </summary>
public class CourseItem
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Topic { get; set; } = "";
    public string Platform { get; set; } = "";
    /// <summary>Durata totale in ore (per YouTube: somma esatta delle durate dei video).</summary>
    public double TotalHours { get; set; }
    public bool IsCompleted { get; set; }
    /// <summary>Ore studiate: somma delle sessioni di studio completate.</summary>
    public double HoursDone { get; set; }
    /// <summary>Numero di video (0 per i corsi non di YouTube).</summary>
    public int Videos { get; set; }
    public int VideosWatched { get; set; }
    public string? YouTubePlaylistId { get; set; }
}

/// <summary>Riepilogo dell'import della cronologia: copia di LifeOS.Api.Services.WatchHistoryImporter.Result.</summary>
public class WatchHistoryResultItem
{
    /// <summary>Righe lette dalla cronologia (tutti i video visti, anche quelli che non sono corsi).</summary>
    public int EntriesRead { get; set; }
    /// <summary>Video dei corsi visti per la prima volta.</summary>
    public int NewlyWatched { get; set; }
    public int SessionsCreated { get; set; }
    public int MinutesAdded { get; set; }
    public int CoursesCompleted { get; set; }
}
