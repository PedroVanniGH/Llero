using Llero.Dominio.Entidades;

namespace Llero.Dominio.Reglas;

/// <summary>
/// Los datos de una toma que hacen falta para programar su alarma. La App los arma con lo que descarga
/// de la API (no tiene las entidades), por eso es un record aparte y no una <see cref="Toma"/>.
/// </summary>
/// <param name="FechaHoraProgramada">En UTC.</param>
/// <param name="FechaHoraRespuesta">En UTC; en una toma Pospuesta, cuándo eligió "Ahora la tomo".</param>
public record TomaParaAlarma(Guid TomaId, DateTime FechaHoraProgramada, EstadoToma Estado, DateTime? FechaHoraRespuesta);
