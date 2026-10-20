namespace Llero.App.Servicios.Dtos;

/// <summary>
/// Resultado de responder o corregir una toma (mismo formato que en Llero.Api).
/// </summary>
/// <param name="AvisoReposicion">true si hay que avisar que se reponga el medicamento.</param>
/// <param name="TomasReprogramadas">Tomas que cambiaron de hora: hay que reprogramar sus alarmas.</param>
public record RespuestaTomaDto(TomaDto Toma, bool AvisoReposicion, IReadOnlyList<TomaDto> TomasReprogramadas);
