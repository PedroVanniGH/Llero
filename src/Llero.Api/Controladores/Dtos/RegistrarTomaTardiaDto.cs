using System.ComponentModel.DataAnnotations;

namespace Llero.Api.Controladores.Dtos;

/// <summary>
/// Hora en que el paciente la tomó de verdad, fuera de los 15 minutos. Es DateTimeOffset para que la App
/// mande la hora con su zona (por ejemplo, "2026-10-05T12:40:00-03:00") y no haya dudas al pasarla a UTC.
/// </summary>
public record RegistrarTomaTardiaDto(
    [Required(ErrorMessage = "Falta la hora en que la tomaste.")]
    DateTimeOffset? HoraReal)
{
    /// <summary>La hora real en UTC, como se guardan todas las fechas de las tomas.</summary>
    public DateTime HoraRealUtc => HoraReal!.Value.UtcDateTime;
}
