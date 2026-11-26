using LifeOS.Api.Data;          // LifeOSDbContext (il database)
using LifeOS.Api.Models;        // Book, ReaderBook, Challenge…
using Microsoft.EntityFrameworkCore;

namespace LifeOS.Api.Services;

/// <summary>
/// Le letture del database usate in più punti: dagli strumenti dell'agente Libri (BookTools) e
/// dalla pagina delle statistiche (StatsEndpoints). Stanno qui, in un solo posto, così le regole
/// ("cosa conta come letto nell'anno") sono le stesse ovunque e i numeri coincidono.
/// </summary>
public class ReadingQueries(LifeOSDbContext db)
{
    /// <summary>I tuoi libri finiti in un anno, in ordine di data.</summary>
    public Task<List<Book>> BooksReadIn(int year)
    {
        // Confrontiamo le date invece di usare .Year perché è più sicuro con SQLite.
        var from = new DateOnly(year, 1, 1);
        var to = new DateOnly(year, 12, 31);
        return db.Books
            .Where(b => b.Status == ReadingStatus.Read && b.DateRead >= from && b.DateRead <= to)
            .OrderBy(b => b.DateRead)
            .ToListAsync();
    }

    /// <summary>
    /// Libri finiti in un anno da un'altra persona, in ordine di data. Quelli senza data di fine
    /// contano per l'anno in cui sono stati registrati (DateAdded), tranne quelli ad anno sconosciuto.
    /// </summary>
    public Task<List<ReaderBook>> ReaderBooksReadIn(int readerId, int year)
    {
        var from = new DateOnly(year, 1, 1);
        var to = new DateOnly(year, 12, 31);
        return db.ReaderBooks
            .Where(b => b.ReaderId == readerId && b.Status == ReadingStatus.Read
                        && ((b.DateRead >= from && b.DateRead <= to)
                            || (b.DateRead == null && !b.ReadYearUnknown && b.DateAdded >= from && b.DateAdded <= to)))
            .OrderBy(b => b.DateRead)
            .ToListAsync();
    }

    /// <summary>Le challenge di un anno, con lista e avversaria già caricate per quelle competitive.</summary>
    public Task<List<Challenge>> LoadChallenges(int year) =>
        db.Challenges
            .Include(c => ((CompetitiveChallenge)c).Items)
            .Include(c => ((CompetitiveChallenge)c).Opponent)
            .Where(c => c.Year == year).OrderBy(c => c.Id).ToListAsync();

    /// <summary>Prepara i dati per calcolare le challenge: i tuoi libri dell'anno e quelli delle avversarie coinvolte.</summary>
    public async Task<ChallengeContext> BuildContext(int year, IEnumerable<Challenge> challenges)
    {
        var readers = new Dictionary<int, IReadOnlyList<ReaderBook>>();
        foreach (var opponentId in challenges.OfType<CompetitiveChallenge>().Select(c => c.OpponentId).Distinct())
            readers[opponentId] = await ReaderBooksReadIn(opponentId, year);
        return new ChallengeContext(await BooksReadIn(year), readers, DateOnly.FromDateTime(DateTime.Today));
    }
}
