using LifeOS.Api.Agents;   // OrchestratorAgent.RecapTitle
using LifeOS.Api.Services; // RecapService.RemoveTitleLine

namespace LifeOS.Api.Tests;

/// <summary>
/// Test delle parti senza IA del recap mensile. Il titolo conta più di quanto sembri: è con il titolo che
/// RecapScheduler e NotionPublisher riconoscono un recap già pubblicato (niente duplicati, CLAUDE.md §9 #38).
/// </summary>
public class RecapServiceTests
{
    // ─── 1. Titolo del recap ───

    [Theory]
    [InlineData(2026, 11, "Recap di novembre 2026")]
    [InlineData(2027, 1, "Recap di gennaio 2027")]   // primo mese: l'indice dei nomi parte da 0
    [InlineData(2026, 12, "Recap di dicembre 2026")] // ultimo mese
    public void TitoloDelRecap_MeseInItaliano(int anno, int mese, string atteso)
    {
        Assert.Equal(atteso, OrchestratorAgent.RecapTitle(anno, mese));
    }

    // ─── 2. Pulizia del testo prima di Notion ───

    [Fact]
    public void TestoConTitolo_IlTitoloVieneTolto()
    {
        var testo = "# Recap di novembre 2026\n\n## Letture\n- 1 libro";

        var pulito = RecapService.RemoveTitleLine(testo);

        Assert.Equal("## Letture\n- 1 libro", pulito); // il titolo va nel nome della pagina, non nel contenuto
    }

    [Fact]
    public void TestoSenzaTitolo_RestaUguale()
    {
        var testo = "## Letture\n- 1 libro";

        Assert.Equal(testo, RecapService.RemoveTitleLine(testo)); // un "##" non è il titolo principale
    }

    [Fact]
    public void TestoConAcapoWindows_IlTitoloVieneTolto()
    {
        var testo = "# Recap di novembre 2026\r\n\r\n## Studio";

        Assert.Equal("## Studio", RecapService.RemoveTitleLine(testo));
    }
}
