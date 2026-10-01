using Llero.Api.Controladores.Dtos;
using Llero.Api.Datos;
using Llero.Api.Servicios;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Llero.Api.Controladores;

/// <summary>
/// Registro e inicio de sesión. Son los únicos endpoints públicos: todo lo demás
/// va a requerir el JWT que devuelven estos dos.
/// </summary>
[ApiController]
[Route("api/autenticacion")]
public class AutenticacionController : ControllerBase
{
    private readonly UserManager<UsuarioAplicacion> _usuarios;
    private readonly SignInManager<UsuarioAplicacion> _inicioSesion;
    private readonly ServicioToken _servicioToken;

    // Las dependencias llegan por inyección: se registran en Program.cs.
    public AutenticacionController(
        UserManager<UsuarioAplicacion> usuarios,
        SignInManager<UsuarioAplicacion> inicioSesion,
        ServicioToken servicioToken)
    {
        _usuarios = usuarios;
        _inicioSesion = inicioSesion;
        _servicioToken = servicioToken;
    }

    /// <summary>Crea la cuenta y devuelve el token, así la app queda logueada directamente.</summary>
    [HttpPost("registrar")]
    [ProducesResponseType<TokenRespuestaDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Registrar(RegistrarUsuarioDto datos)
    {
        var usuario = new UsuarioAplicacion
        {
            // El email se usa también como nombre de usuario para el login.
            UserName = datos.Email,
            Email = datos.Email,
            NombreCompleto = datos.NombreCompleto.Trim(),
            FechaRegistro = DateTime.UtcNow
        };

        // CreateAsync hashea la contraseña y valida las reglas de Identity
        // (largo mínimo, email repetido, etc.).
        var resultado = await _usuarios.CreateAsync(usuario, datos.Contrasena);

        if (!resultado.Succeeded)
        {
            foreach (var error in resultado.Errors)
            {
                ModelState.AddModelError(error.Code, error.Description);
            }

            return ValidationProblem(ModelState);
        }

        var respuesta = await CrearRespuestaAsync(usuario);
        return StatusCode(StatusCodes.Status201Created, respuesta);
    }

    /// <summary>Valida email y contraseña; si son correctos devuelve un token nuevo.</summary>
    [HttpPost("ingresar")]
    [ProducesResponseType<TokenRespuestaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Ingresar(IngresarDto datos)
    {
        var usuario = await _usuarios.FindByEmailAsync(datos.Email);

        // Mismo mensaje si el email no existe o la contraseña es incorrecta,
        // para no revelar qué emails están registrados.
        if (usuario is null)
        {
            return CredencialesInvalidas();
        }

        // lockoutOnFailure: true bloquea la cuenta un rato después de varios intentos fallidos.
        var resultado = await _inicioSesion.CheckPasswordSignInAsync(
            usuario, datos.Contrasena, lockoutOnFailure: true);

        if (resultado.IsLockedOut)
        {
            return Problem(
                detail: "La cuenta está bloqueada temporalmente por demasiados intentos fallidos. Probá de nuevo en unos minutos.",
                statusCode: StatusCodes.Status401Unauthorized);
        }

        if (!resultado.Succeeded)
        {
            return CredencialesInvalidas();
        }

        return Ok(await CrearRespuestaAsync(usuario));
    }

    private async Task<TokenRespuestaDto> CrearRespuestaAsync(UsuarioAplicacion usuario)
    {
        var roles = await _usuarios.GetRolesAsync(usuario);
        var token = _servicioToken.GenerarToken(usuario, roles);

        return new TokenRespuestaDto(
            token,
            _servicioToken.ObtenerExpiracion(token),
            usuario.Email ?? string.Empty,
            usuario.NombreCompleto);
    }

    private ObjectResult CredencialesInvalidas()
    {
        return Problem(
            detail: "El email o la contraseña no son correctos.",
            statusCode: StatusCodes.Status401Unauthorized);
    }
}
