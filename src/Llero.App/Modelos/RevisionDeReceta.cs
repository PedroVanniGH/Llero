namespace Llero.App.Modelos;

/// <summary>
/// Los avisos para mostrarle al paciente antes de aplicar una receta. Si algo impide aplicarla, la API no
/// devuelve esto: el servicio lanza ErrorDeApiException con el motivo, para mostrarlo como error.
/// </summary>
public record RevisionDeReceta(IReadOnlyList<string> Advertencias);
