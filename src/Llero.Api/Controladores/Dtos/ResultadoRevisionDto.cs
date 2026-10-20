namespace Llero.Api.Controladores.Dtos;

/// <summary>
/// Qué hizo una pasada de /revisar-tomas. Sirve para ver en el historial de cron-job.org que anda.
/// </summary>
/// <param name="TomasGeneradas">Tomas nuevas guardadas para los próximos días.</param>
/// <param name="TomasSinConfirmar">Tomas vencidas que pasaron a "Sin confirmar".</param>
/// <param name="TomasReprogramadas">Tomas de jornadas siguientes que se atrasaron al reacomodar.</param>
public record ResultadoRevisionDto(int TomasGeneradas, int TomasSinConfirmar, int TomasReprogramadas);
