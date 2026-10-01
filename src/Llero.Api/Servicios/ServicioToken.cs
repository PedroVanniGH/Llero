using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Llero.Api.Datos;
using Microsoft.IdentityModel.Tokens;

namespace Llero.Api.Servicios;

/// <summary>
/// Genera los JWT que la app guarda en SecureStorage y manda en cada request.
/// El token va firmado con la clave de "Jwt:Clave" (User Secrets), así la API puede
/// verificar que lo emitió ella y que nadie lo modificó.
/// </summary>
public class ServicioToken
{
    // HMAC-SHA256 exige una clave de al menos 256 bits (32 bytes).
    public const int LargoMinimoClave = 32;

    private readonly SymmetricSecurityKey _clave;
    private readonly string _emisor;
    private readonly string _audiencia;
    private readonly int _minutosExpiracion;

    public ServicioToken(IConfiguration configuracion)
    {
        _clave = CrearClaveFirma(configuracion);
        _emisor = LeerObligatorio(configuracion, "Jwt:Emisor");
        _audiencia = LeerObligatorio(configuracion, "Jwt:Audiencia");
        _minutosExpiracion = configuracion.GetValue("Jwt:ExpiracionMinutos", 60);
    }

    /// <summary>
    /// Arma el token con los claims estándar (sub, email, jti) y un claim por cada rol.
    /// </summary>
    public string GenerarToken(UsuarioAplicacion usuario, IList<string> roles)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, usuario.Id),
            new(JwtRegisteredClaimNames.Email, usuario.Email ?? string.Empty),
            // jti: identificador único del token, distinto en cada login.
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        foreach (var rol in roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, rol));
        }

        var token = new JwtSecurityToken(
            issuer: _emisor,
            audience: _audiencia,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(_minutosExpiracion),
            signingCredentials: new SigningCredentials(_clave, SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    /// <summary>
    /// Devuelve la fecha de vencimiento (UTC) escrita dentro del token, para que coincida
    /// exactamente con la que valida la API.
    /// </summary>
    public DateTime ObtenerExpiracion(string token)
    {
        return new JwtSecurityTokenHandler().ReadJwtToken(token).ValidTo;
    }

    /// <summary>
    /// Crea la clave de firma a partir de "Jwt:Clave". La usan tanto este servicio (para firmar)
    /// como Program.cs (para validar), así las dos partes usan siempre la misma clave.
    /// </summary>
    public static SymmetricSecurityKey CrearClaveFirma(IConfiguration configuracion)
    {
        var clave = LeerObligatorio(configuracion, "Jwt:Clave");
        var bytes = Encoding.UTF8.GetBytes(clave);

        if (bytes.Length < LargoMinimoClave)
        {
            throw new InvalidOperationException(
                $"La clave \"Jwt:Clave\" debe tener al menos {LargoMinimoClave} caracteres.");
        }

        return new SymmetricSecurityKey(bytes);
    }

    private static string LeerObligatorio(IConfiguration configuracion, string nombre)
    {
        var valor = configuracion[nombre];

        if (string.IsNullOrWhiteSpace(valor))
        {
            throw new InvalidOperationException(
                $"Falta configurar \"{nombre}\". Cargalo con: dotnet user-secrets set \"{nombre}\" \"...\"");
        }

        return valor;
    }
}
