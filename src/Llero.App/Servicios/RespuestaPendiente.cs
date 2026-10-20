using Llero.Dominio.Entidades;

namespace Llero.App.Servicios;

/// <summary>
/// Una respuesta que no se pudo mandar por falta de conexión y espera en la cola.
/// </summary>
/// <param name="Estado">Estado pedido (en una toma tardía siempre es Tomada).</param>
/// <param name="HoraReal">Cuándo la tomó (solo en <see cref="TipoDeRespuesta.TomaTardia"/>).</param>
/// <param name="Creada">Cuándo tocó el botón el usuario.</param>
public record RespuestaPendiente(
    Guid PerfilId,
    Guid TomaId,
    TipoDeRespuesta Tipo,
    EstadoToma Estado,
    DateTimeOffset? HoraReal,
    DateTimeOffset Creada)
{
    /// <summary>
    /// Arma la respuesta pendiente de una alarma. "Tomada" se guarda como toma tardía con la hora del toque:
    /// la API usa su propia hora para controlar los 15 minutos, y si la respuesta llega una hora después
    /// la rechazaría aunque el usuario la haya tomado a tiempo.
    /// </summary>
    public static RespuestaPendiente ParaResponder(Guid perfilId, Guid tomaId, EstadoToma estado, DateTimeOffset ahora)
    {
        return estado == EstadoToma.Tomada
            ? new RespuestaPendiente(perfilId, tomaId, TipoDeRespuesta.TomaTardia, EstadoToma.Tomada, ahora, ahora)
            : new RespuestaPendiente(perfilId, tomaId, TipoDeRespuesta.Respuesta, estado, null, ahora);
    }
}
