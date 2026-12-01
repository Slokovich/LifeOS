// Il namespace corrisponde alla cartella LifeOS.Api/Dtos.
namespace LifeOS.Api.Dtos;

/// <summary>
/// Il recap di un mese prodotto dall'orchestratore (POST /api/recap).
/// Text = il recap finale in Markdown; BooksPart e LearningPart = i riassunti dei due agenti da cui è
/// nato, restituiti anche loro per poter controllare a mano che il testo finale non abbia cambiato i numeri.
/// </summary>
public record RecapDto(int Year, int Month, string Text, string BooksPart, string LearningPart);
