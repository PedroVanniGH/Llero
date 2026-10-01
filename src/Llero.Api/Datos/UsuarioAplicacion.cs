using Microsoft.AspNetCore.Identity;

namespace Llero.Api.Datos;

/// <summary>
/// Usuario con cuenta en Llero. Hereda de IdentityUser ("es un" usuario de Identity),
/// que ya trae email, contraseña hasheada, bloqueo por intentos fallidos, etc.
/// Acá solo se agregan los datos propios de la aplicación.
/// </summary>
public class UsuarioAplicacion : IdentityUser
{
    public string NombreCompleto { get; set; } = string.Empty;

    /// <summary>Fecha y hora (UTC) en que se creó la cuenta.</summary>
    public DateTime FechaRegistro { get; set; }
}
