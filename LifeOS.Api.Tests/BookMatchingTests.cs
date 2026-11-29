using LifeOS.Api.Models; // per usare BookMatching, Book e ChallengeListItem dell'API

namespace LifeOS.Api.Tests;

/// <summary>
/// Test di BookMatching: la classe che decide se un libro letto corrisponde a un libro
/// della lista della sfida. Le risposte attese vengono dalle REGOLE della sfida
/// (CLAUDE.md §4, tabella ChallengeListItem), non da ciò che il codice fa oggi.
/// Ogni test segue lo schema: Prepara (i dati) → Esegui (il metodo) → Verifica (il risultato).
/// </summary>
public class BookMatchingTests
{
    /// <summary>Crea un libro letto con titolo e autore: gli altri campi qui non servono.</summary>
    private static Book LibroLetto(string titolo, string autore) =>
        new() { Title = titolo, Author = autore };

    // ─── 1. Casi semplici: titolo senza autore nella lista ───

    [Fact] // [Fact] = "questo metodo è un test"
    public void TitoloIdentico_Coincide()
    {
        // Prepara
        var letto = LibroLetto("Il nome della rosa", "Umberto Eco");

        // Esegui: nella lista c'è solo il titolo, senza autore (null)
        var risultato = BookMatching.Matches("Il nome della rosa", null, letto);

        // Verifica: mi aspetto "vero"
        Assert.True(risultato);
    }

    [Fact]
    public void MaiuscoleDiverse_Coincide()
    {
        var letto = LibroLetto("Il nome della rosa", "Umberto Eco");

        var risultato = BookMatching.Matches("il NOME della ROSA", null, letto);

        Assert.True(risultato); // le maiuscole non contano
    }

    [Fact]
    public void AccentiDiversi_Coincide()
    {
        var letto = LibroLetto("Perche", "Autore Qualsiasi");

        var risultato = BookMatching.Matches("Perché", null, letto);

        Assert.True(risultato); // gli accenti non contano
    }

    // ─── 2. Titolo + autore nella lista ───

    [Fact]
    public void AggiunteDiGoodreadsTraParentesi_Coincide()
    {
        // Goodreads aggiunge la serie tra parentesi: deve valere lo stesso
        var letto = LibroLetto("Jurassic Park (Jurassic Park, #1)", "Michael Crichton");

        var risultato = BookMatching.Matches("Jurassic Park", "Michael Crichton", letto);

        Assert.True(risultato);
    }

    [Fact]
    public void StessoTitoloAutoreDiverso_NonCoincide()
    {
        // Regola dell'utente: il Ben-Hur per ragazzi di Dirk Maggs NON vale per quello di Lew Wallace
        var letto = LibroLetto("Ben-Hur", "Dirk Maggs");

        var risultato = BookMatching.Matches("Ben-Hur", "Lew Wallace", letto);

        Assert.False(risultato); // qui mi aspetto "falso"
    }

    // ─── 3. Voce "un libro qualsiasi di questo autore" ───

    [Fact]
    public void LibroQualsiasiDellAutore_Coincide()
    {
        // Elemento della lista che vale per qualunque libro di Asimov
        var voceLista = new ChallengeListItem
        {
            Title = "Un libro qualsiasi di Isaac Asimov",
            Author = "Isaac Asimov",
            AnyBookByAuthor = true,
        };
        var letto = LibroLetto("Io, robot", "Isaac Asimov");

        var risultato = BookMatching.Matches(voceLista, letto);

        Assert.True(risultato); // il titolo non conta, basta l'autore
    }
}
