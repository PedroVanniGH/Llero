using Llero.App.Modelos;
using Llero.Dominio.Entidades;

namespace Llero.App.Servicios;

/// <summary>
/// Códigos de invitación, vínculos y roles de la cuenta. Los roles están acá porque quitar un rol
/// es desvincularse: es el mismo tema. Los errores llegan como Api.ErrorDeApiException o sus hijas
/// (ConfirmacionNecesariaException, RolFaltanteException).
/// </summary>
public interface IServicioVinculos
{
    /// <summary>Genera un código para compartir. Solo el titular del perfil.</summary>
    Task<CodigoInvitacionInfo> GenerarCodigoAsync(Guid perfilId, TipoVinculo tipo);

    /// <summary>Acepta un código (se puede escribir con guiones o espacios). Devuelve el perfil al que quedó vinculada.</summary>
    /// <exception cref="Api.RolFaltanteException">Si la cuenta no tiene el rol que pide el código.</exception>
    Task<PerfilResumen> AceptarInvitacionAsync(string codigo);

    /// <summary>Quiénes están vinculados a un perfil. Solo el titular.</summary>
    Task<IReadOnlyList<VinculoInfo>> ObtenerVinculosAsync(Guid perfilId);

    /// <summary>Quita un vínculo: el titular quita a cualquiera; la persona vinculada se quita a sí misma.</summary>
    Task DesvincularAsync(Guid perfilId, string usuarioId);

    /// <summary>Los roles de la cuenta (siempre incluye Paciente).</summary>
    Task<IReadOnlyList<string>> ObtenerRolesAsync();

    Task<IReadOnlyList<string>> AgregarRolAsync(TipoVinculo rol);

    /// <summary>
    /// Quita un rol. Si hay vínculos de ese tipo y <paramref name="confirmado"/> es false, no cambia nada
    /// y lanza ConfirmacionNecesariaException con los perfiles afectados, para mostrar el cartel.
    /// </summary>
    /// <exception cref="Api.ConfirmacionNecesariaException">Si hace falta confirmar.</exception>
    Task<IReadOnlyList<string>> QuitarRolAsync(TipoVinculo rol, bool confirmado);
}
