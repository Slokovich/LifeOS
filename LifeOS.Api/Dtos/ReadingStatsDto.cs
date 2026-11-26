// Il namespace corrisponde alla cartella LifeOS.Api/Dtos.
namespace LifeOS.Api.Dtos;

/// <summary>
/// Statistiche di lettura di un anno per la pagina /stats: tu, le altre persone e le challenge.
/// Non è una tabella: viene calcolato al momento da StatsEndpoints. I record collegati
/// (PersonStatsDto, CompetitionDto) stanno in questo file perché servono solo qui.
/// </summary>
public record ReadingStatsDto(
    int Year,
    PersonStatsDto Me,
    List<PersonStatsDto> Others,
    int? CountTarget,                 // obiettivo della challenge a numero, se esiste
    List<CompetitionDto> Competitions);

/// <summary>Le letture di una persona nell'anno.</summary>
/// <param name="BooksByMonth">12 numeri: libri finiti a gennaio, febbraio… (solo quelli con data).</param>
/// <param name="Undated">Libri che contano per l'anno ma senza data di fine: non si possono mettere in un mese.</param>
public record PersonStatsDto(string Name, int BooksRead, int Pages, decimal? AverageRating, int[] BooksByMonth, int Undated);

/// <summary>Punteggio di una sfida competitiva.</summary>
public record CompetitionDto(string Name, string Opponent, decimal MyScore, decimal OpponentScore, decimal PointsAvailable);
