using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace Llero.Api.Seguridad;

/// <summary>
/// Lee del token quién hizo el pedido. Es un método de extensión: se usa como User.ObtenerUsuarioId()
/// desde cualquier controlador.
/// </summary>
public static class UsuarioActualExtensiones
{
    public static string ObtenerUsuarioId(this ClaimsPrincipal usuario)
    {
        // ASP.NET renombra el claim "sub" del JWT a NameIdentifier al leerlo; se aceptan los dos.
        return usuario.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? usuario.FindFirstValue(JwtRegisteredClaimNames.Sub)
            ?? throw new InvalidOperationException("El token no tiene el Id del usuario.");
    }
}
