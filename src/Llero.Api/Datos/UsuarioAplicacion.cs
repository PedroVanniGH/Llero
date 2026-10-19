using Microsoft.AspNetCore.Identity;

namespace Llero.Api.Datos;

/// <summary>
/// Usuario con cuenta en Llero. Hereda de IdentityUser ("es un" usuario de Identity),
/// que ya trae email, contraseña hasheada, bloqueo por intentos fallidos, etc.
/// Acá solo se agregan los datos propios de la aplicación. El nombre no está acá:
/// vive en el perfil propio de la cuenta, para no tenerlo guardado en dos lugares.
/// </summary>
public class UsuarioAplicacion : IdentityUser
{
    /// <summary>Fecha y hora (UTC) en que se creó la cuenta.</summary>
    public DateTime FechaRegistro { get; set; }
}
