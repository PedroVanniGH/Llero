using Llero.App.Modelos;

namespace Llero.App.Servicios;

/// <summary>
/// Recetas de un perfil. Las reglas (quién emite, aplica o anula) las aplica la API; si algo no se permite,
/// llega Api.ErrorDeApiException con el mensaje para el usuario (403 si no tiene permiso, 400 si hay un bloqueo).
/// </summary>
public interface IServicioRecetas
{
    /// <summary>El profesional emite una receta para el perfil.</summary>
    Task<RecetaInfo> EmitirAsync(Guid perfilId, IReadOnlyList<DatosIndicacionReceta> indicaciones, string? observaciones);

    /// <summary>Todas las recetas del perfil, las más nuevas primero (incluidas las anuladas, como historial).</summary>
    Task<IReadOnlyList<RecetaInfo>> ListarAsync(Guid perfilId);

    Task<RecetaInfo> ObtenerAsync(Guid perfilId, Guid recetaId);

    /// <summary>
    /// Los avisos antes de aplicar (solo el titular). Si algo impide aplicarla, lanza Api.ErrorDeApiException
    /// con el motivo (por ejemplo, que al pastillero le falta un momento).
    /// </summary>
    Task<RevisionDeReceta> RevisarAsync(Guid perfilId, Guid recetaId);

    /// <summary>El titular aplica la receta: crea sus medicamentos ya ubicados y actualiza las alarmas del teléfono.</summary>
    Task<RecetaInfo> AplicarAsync(Guid perfilId, Guid recetaId);

    /// <summary>El profesional que la emitió la anula: sus medicamentos se dan de baja y se actualizan las alarmas.</summary>
    Task AnularAsync(Guid perfilId, Guid recetaId);
}
