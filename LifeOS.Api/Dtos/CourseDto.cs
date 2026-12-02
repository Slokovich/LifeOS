// Il namespace corrisponde alla cartella LifeOS.Api/Dtos.
namespace LifeOS.Api.Dtos;

/// <summary>
/// Un corso come lo vede la pagina /courses: dati del corso, ore fatte (somma delle sessioni di studio
/// completate, stesso calcolo dell'agente Apprendimento) e, per i corsi di YouTube, video visti su totali.
/// </summary>
public record CourseDto(int Id, string Title, string Topic, string Platform, double TotalHours, bool IsCompleted,
    double HoursDone, int Videos, int VideosWatched, string? YouTubePlaylistId);

/// <summary>Richiesta per aggiungere un corso da YouTube: il link della playlist e l'argomento (facoltativo, altrimenti il canale).</summary>
public record AddYouTubeCourseRequest(string Url, string? Topic);
