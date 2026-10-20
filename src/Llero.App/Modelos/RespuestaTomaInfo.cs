namespace Llero.App.Modelos;

/// <summary>
/// Resultado de responder o corregir una toma (mismo formato que en Llero.Api).
/// </summary>
/// <param name="AvisoReposicion">true si hay que avisar que se reponga el medicamento.</param>
/// <param name="TomasReprogramadas">Tomas que cambiaron de hora: hay que reprogramar sus alarmas.</param>
public record RespuestaTomaInfo(TomaInfo Toma, bool AvisoReposicion, IReadOnlyList<TomaInfo> TomasReprogramadas);
