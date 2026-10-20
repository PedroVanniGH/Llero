using Llero.App.Modelos;
using Llero.Dominio.Entidades;
using Llero.App.Servicios.Api;

namespace Llero.App.Servicios;

/// <summary>
/// Tomas de un perfil: descargarlas y responderlas. Las respuestas funcionan sin conexión: si no hay red,
/// quedan en la cola y se mandan solas al volver.
/// </summary>
public interface IServicioTomas
{
    /// <summary>
    /// Se dispara cuando cambia alguna toma: la API aceptó una respuesta (también las de la cola) o una respuesta
    /// quedó guardada en la cola por falta de conexión. Quien programa las alarmas las vuelve a calcular, así
    /// no suena una toma que el usuario ya respondió.
    /// </summary>
    event EventHandler? TomasCambiaron;

    /// <summary>Tomas de las jornadas entre desde y hasta. Sin fechas: hoy y los dos días siguientes.</summary>
    /// <exception cref="ErrorDeApiException">Sin conexión (Estado null) o si la API rechaza el pedido.</exception>
    Task<IReadOnlyList<TomaInfo>> ListarAsync(Guid perfilId, DateOnly? desde = null, DateOnly? hasta = null);

    /// <summary>Responde la alarma: Tomada, NoTomada o Pospuesta.</summary>
    /// <returns>La respuesta de la API, o null si no había conexión y quedó en la cola.</returns>
    /// <exception cref="ErrorDeApiException">Si la API la rechaza (por ejemplo, fuera de los 15 minutos).</exception>
    Task<RespuestaTomaInfo?> ResponderAsync(Guid perfilId, Guid tomaId, EstadoToma estado);

    /// <summary>Registra que la tomó fuera de los 15 minutos, a la hora que indica el usuario.</summary>
    /// <returns>La respuesta de la API, o null si quedó en la cola.</returns>
    /// <exception cref="ErrorDeApiException">Si la API la rechaza.</exception>
    Task<RespuestaTomaInfo?> RegistrarTomaTardiaAsync(Guid perfilId, Guid tomaId, DateTimeOffset horaReal);

    /// <summary>Corrige una respuesta desde el historial (Tomada o NoTomada).</summary>
    /// <returns>La respuesta de la API, o null si quedó en la cola.</returns>
    /// <exception cref="ErrorDeApiException">Si la API la rechaza.</exception>
    Task<RespuestaTomaInfo?> CorregirAsync(Guid perfilId, Guid tomaId, EstadoToma estado);

    /// <summary>Reacomoda el resto de la jornada desde una toma respondida tarde. Necesita conexión.</summary>
    /// <returns>Las tomas que cambiaron de hora.</returns>
    /// <exception cref="ErrorDeApiException">Sin conexión (Estado null) o si la API lo rechaza.</exception>
    Task<IReadOnlyList<TomaInfo>> ReacomodarAsync(Guid perfilId, Guid tomaId);

    /// <summary>
    /// Vuelve las próximas jornadas de un medicamento a la hora configurada. Sin confirmar, si el intervalo
    /// queda más corto la API responde 409 (<see cref="ErrorDeApiException"/> con Estado 409 y el aviso
    /// en el mensaje): la pantalla lo muestra y, si el usuario acepta, repite con confirmado = true.
    /// </summary>
    /// <exception cref="ErrorDeApiException">Sin conexión (Estado null) o si la API lo rechaza o hace falta confirmar (409).</exception>
    Task<IReadOnlyList<TomaInfo>> VolverAlHorarioAsync(Guid perfilId, Guid medicamentoId, bool confirmado);

    /// <summary>Manda las respuestas guardadas sin conexión. No lanza excepciones: lo que no sale, queda.</summary>
    /// <returns>Cuántas aceptó la API.</returns>
    Task<int> EnviarPendientesAsync();
}
