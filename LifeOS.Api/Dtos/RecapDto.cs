// Il namespace corrisponde alla cartella LifeOS.Api/Dtos.
namespace LifeOS.Api.Dtos;

/// <summary>
/// Il recap di un mese prodotto dall'orchestratore (POST /api/recap).
/// Text = il recap finale in Markdown; BooksPart e LearningPart = i riassunti dei due agenti da cui è
/// nato, restituiti anche loro per poter controllare a mano che il testo finale non abbia cambiato i numeri.
/// NotionUrl = indirizzo della pagina pubblicata su Notion (vuoto se Notion non è configurato o se non si pubblica);
/// NotionReplaced = true se la pagina c'era già ed è stata aggiornata invece di crearne un'altra;
/// NotionError = il motivo, se la pubblicazione è fallita (il recap resta comunque valido).
/// </summary>
public record RecapDto(int Year, int Month, string Text, string BooksPart, string LearningPart,
    string? NotionUrl = null, bool NotionReplaced = false, string? NotionError = null);
