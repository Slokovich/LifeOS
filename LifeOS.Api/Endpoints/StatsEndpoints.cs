using LifeOS.Api.Data;      // LifeOSDbContext
using LifeOS.Api.Dtos;      // ReadingStatsDto, PersonStatsDto, CompetitionDto
using LifeOS.Api.Models;    // IReadingRecord, CountChallenge, CompetitiveChallenge
using LifeOS.Api.Services;  // ReadingQueries
using Microsoft.EntityFrameworkCore;

namespace LifeOS.Api.Endpoints;

/// <summary>
/// Endpoint di SOLA LETTURA per i grafici (CLAUDE.md §12.7): numeri calcolati dal codice, senza IA.
/// </summary>
public static class StatsEndpoints
{
    /// <summary>Registra GET /api/stats/books?year=2026. Richiamato da Program.cs.</summary>
    public static void MapStatsEndpoints(this WebApplication app)
    {
        app.MapGet("/api/stats/books", async (int? year, LifeOSDbContext db) =>
        {
            var y = year ?? DateTime.Today.Year; // senza anno: quello in corso
            if (y is < 1900 or > 2100) return Results.BadRequest("Anno non valido.");

            // Stesse regole dell'agente Libri: i numeri della pagina e della chat coincidono.
            var queries = new ReadingQueries(db);
            var me = Summarize("Tu", await queries.BooksReadIn(y));

            // Tutte le altre persone che hanno almeno un libro che conta per quest'anno.
            var others = new List<PersonStatsDto>();
            foreach (var reader in await db.Readers.OrderBy(r => r.Name).ToListAsync())
            {
                var books = await queries.ReaderBooksReadIn(reader.Id, y);
                if (books.Count > 0) others.Add(Summarize(reader.Name, books));
            }

            var challenges = await queries.LoadChallenges(y);
            var context = await queries.BuildContext(y, challenges);
            var competitions = challenges.OfType<CompetitiveChallenge>()
                .Select(c =>
                {
                    var (mine, theirs) = c.Scores(context);
                    return new CompetitionDto(c.Name, c.Opponent?.Name ?? "?", mine, theirs, c.Items.Sum(i => i.Points));
                }).ToList();
            var target = challenges.OfType<CountChallenge>().FirstOrDefault()?.TargetBooks;

            return Results.Ok(new ReadingStatsDto(y, me, others, target, competitions));
        });
    }

    /// <summary>Riassume i libri letti nell'anno da una persona: totali, voto medio, libri per mese.</summary>
    private static PersonStatsDto Summarize(string name, IReadOnlyList<IReadingRecord> books)
    {
        var byMonth = new int[12];
        foreach (var b in books)
            if (b.DateRead is { } d) byMonth[d.Month - 1]++;

        // Voto medio solo sui libri votati (0 = nessun voto) e calcolato in memoria (decimal in SQLite).
        var ratings = books.Select(b => b switch { Book x => x.MyRating, ReaderBook r => r.MyRating, _ => 0m })
                           .Where(r => r > 0).ToList();
        return new PersonStatsDto(
            name,
            books.Count,
            books.Sum(b => b.Pages ?? 0),
            ratings.Count > 0 ? Math.Round(ratings.Average(), 2) : null,
            byMonth,
            books.Count(b => b.DateRead is null));
    }
}
