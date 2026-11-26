// Il namespace corrisponde alla cartella LifeOS.Web/Models.
namespace LifeOS.Web.Models;

// Copie per il frontend dei record di LifeOS.Api/Dtos/ReadingStatsDto.cs (risposta di
// GET /api/stats/books). Se cambiano nell'API vanno aggiornate a mano (CLAUDE.md §9 #8).
// Stanno in un solo file perché servono solo alla pagina Stats.razor.

/// <summary>Statistiche di lettura di un anno.</summary>
public record ReadingStatsItem(int Year, PersonStatsItem Me, List<PersonStatsItem> Others, int? CountTarget,
    List<CompetitionItem> Competitions);

/// <summary>Letture di una persona: totali e libri per mese (12 numeri, solo quelli con data).</summary>
public record PersonStatsItem(string Name, int BooksRead, int Pages, decimal? AverageRating, int[] BooksByMonth, int Undated);

/// <summary>Punteggio di una sfida competitiva.</summary>
public record CompetitionItem(string Name, string Opponent, decimal MyScore, decimal OpponentScore, decimal PointsAvailable);
