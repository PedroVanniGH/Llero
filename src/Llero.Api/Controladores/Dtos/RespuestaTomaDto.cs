using Llero.Dominio.Entidades;

namespace Llero.Api.Controladores.Dtos;

/// <summary>
/// Resultado de responder o corregir una toma.
/// </summary>
/// <param name="Toma">La toma con su estado nuevo.</param>
/// <param name="AvisoReposicion">true si el stock quedó en el umbral o menos: la App avisa que hay que reponer.</param>
/// <param name="TomasReprogramadas">
/// Tomas a las que la API les cambió la hora al reacomodar (por ejemplo, la jornada siguiente cuando la última
/// toma se registró tarde). La App tiene que reprogramar sus alarmas.
/// </param>
public record RespuestaTomaDto(TomaDto Toma, bool AvisoReposicion, IReadOnlyList<TomaDto> TomasReprogramadas)
{
    /// <summary>Arma el DTO. Las tomas tienen que venir con su medicamento cargado.</summary>
    public static RespuestaTomaDto Desde(Toma toma, bool avisoReposicion, IEnumerable<Toma> reprogramadas)
    {
        return new RespuestaTomaDto(
            TomaDto.Desde(toma),
            avisoReposicion,
            reprogramadas.Select(TomaDto.Desde).ToList());
    }
}
