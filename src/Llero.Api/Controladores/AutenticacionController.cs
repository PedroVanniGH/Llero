using Llero.Api.Controladores.Dtos;
using Llero.Api.Datos;
using Llero.Api.Servicios;
using Llero.Dominio.Entidades;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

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
    private readonly ContextoAplicacion _contexto;

    // Las dependencias llegan por inyección: se registran en Program.cs.
    public AutenticacionController(
        UserManager<UsuarioAplicacion> usuarios,
        SignInManager<UsuarioAplicacion> inicioSesion,
        ServicioToken servicioToken,
        ContextoAplicacion contexto)
    {
        _usuarios = usuarios;
        _inicioSesion = inicioSesion;
        _servicioToken = servicioToken;
        _contexto = contexto;
    }

    /// <summary>
    /// Crea la cuenta con el rol Paciente y su perfil propio, y devuelve el token, así la app queda
    /// logueada directamente. Todo va en una transacción: o se crea todo, o no queda nada a medias.
    /// </summary>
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
            FechaRegistro = DateTime.UtcNow
        };

        // UserManager usa este mismo contexto, así que la transacción abarca la cuenta, el rol y el perfil.
        // Si algo falla antes del Commit, al salir del método se deshace todo.
        await using var transaccion = await _contexto.Database.BeginTransactionAsync();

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

        // Toda cuenta es Paciente y ese rol no se puede quitar.
        // Solo falla si el rol no existe en la base (falta aplicar la migración): es un error del servidor.
        var resultadoRol = await _usuarios.AddToRoleAsync(usuario, NombresDeRoles.Paciente);
        if (!resultadoRol.Succeeded)
            throw new InvalidOperationException("No se pudo asignar el rol Paciente. ¿Está aplicada la migración de roles?");

        // Distinct: si la App manda el mismo rol dos veces, se agrega una sola.
        foreach (var rol in (datos.RolesAdicionales ?? []).Distinct())
            await _usuarios.AddToRoleAsync(usuario, NombresDeRoles.DeTipo(rol));

        var perfilPropio = Perfil.CrearPropio(usuario.Id, datos.NombreCompleto);
        _contexto.Perfiles.Add(perfilPropio);
        await _contexto.SaveChangesAsync();

        await transaccion.CommitAsync();

        var respuesta = await CrearRespuestaAsync(usuario, perfilPropio.Nombre);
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

        var nombre = await _contexto.Perfiles
            .Where(perfil => perfil.TitularUsuarioId == usuario.Id && !perfil.EsACargo)
            .Select(perfil => perfil.Nombre)
            .FirstOrDefaultAsync();

        return Ok(await CrearRespuestaAsync(usuario, nombre ?? string.Empty));
    }

    private async Task<TokenRespuestaDto> CrearRespuestaAsync(UsuarioAplicacion usuario, string nombre)
    {
        var roles = await _usuarios.GetRolesAsync(usuario);
        var token = _servicioToken.GenerarToken(usuario, roles);

        return new TokenRespuestaDto(
            token,
            _servicioToken.ObtenerExpiracion(token),
            usuario.Email ?? string.Empty,
            nombre);
    }

    private ObjectResult CredencialesInvalidas()
    {
        return Problem(
            detail: "El email o la contraseña no son correctos.",
            statusCode: StatusCodes.Status401Unauthorized);
    }
}
