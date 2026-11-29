using Microsoft.Playwright;                       // la libreria che pilota il browser
using static Microsoft.Playwright.Assertions;     // per Expect(...): le verifiche di Playwright

namespace LifeOS.E2E.Tests;

/// <summary>
/// Test end-to-end della pagina /books: un browser vero apre LifeOS (avviato con
/// docker-compose.e2e.yml, database usa e getta) e fa quello che farebbe una persona.
/// </summary>
public class BooksPageTests
{
    // Indirizzo del frontend: si può cambiare con la variabile d'ambiente E2E_BASE_URL.
    private static readonly string BaseUrl =
        Environment.GetEnvironmentVariable("E2E_BASE_URL") ?? "http://localhost:5222";

    [Fact]
    public async Task AggiungoUnLibro_CompareNellaTabella()
    {
        // Prepara: avvia Playwright e un browser Chromium senza finestra (headless)
        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync();
        // await using var browser = await playwright.Chromium.LaunchAsync(new() { Headless = false, SlowMo = 500 });  // per vederlo lentamente
        var page = await browser.NewPageAsync();

        // Titolo diverso a ogni esecuzione, così non si confonde con libri di prove precedenti
        var titolo = $"Libro E2E {Guid.NewGuid():N}";

        // Esegui: apro la pagina, compilo il modulo e clicco il pulsante
        await page.GotoAsync($"{BaseUrl}/books");
        await page.GetByPlaceholder("Titolo").FillAsync(titolo);
        await page.GetByPlaceholder("Autore").FillAsync("Autore di prova");
        await page.GetByRole(AriaRole.Button, new() { Name = "Aggiungi" }).ClickAsync();

        // Verifica: il libro compare in una cella della tabella
        await Expect(page.GetByRole(AriaRole.Cell, new() { Name = titolo })).ToBeVisibleAsync();
    }

    [Fact]
    public async Task PaginaStatistiche_SiCarica()
    {
        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync();
        // await using var browser = await playwright.Chromium.LaunchAsync(new() { Headless = false, SlowMo = 500 }); // per vederlo lentamente
        var page = await browser.NewPageAsync();

        await page.GotoAsync($"{BaseUrl}/stats");

        // Verifica: compare il titolo della pagina (quindi Blazor è partito, non è fermo su "Loading")
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Statistiche di lettura" })).ToBeVisibleAsync();
    }
}