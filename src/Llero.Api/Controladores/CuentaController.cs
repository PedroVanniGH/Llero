using Llero.Api.Datos;
using Llero.Api.Seguridad;
using Llero.Dominio.Entidades;
using Llero.Dominio.Reglas;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Llero.Api.Controladores;

/// <summary>
/// Roles de la cuenta. Paciente no aparece en las rutas para agregar o quitar: la ruta recibe un
/// TipoVinculo (Cuidador o Profesional), así que es imposible pedir que se quite Paciente.
/// </summary>
[ApiController]
[Authorize]
[Route("api/cuenta/roles")]
public class CuentaController : ControllerBase
{
    private readonly ContextoAplicacion _contexto;
    private readonly UserManager<UsuarioAplicacion> _usuarios;

    public CuentaController(ContextoAplicacion contexto, UserManager<UsuarioAplicacion> usuarios)
    {
        _contexto = contexto;
        _usuarios = usuarios;
    }

    /// <summary>Los roles de la cuenta (siempre incluye Paciente).</summary>
    [HttpGet]
    [ProducesResponseType<IList<string>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> MisRoles()
    {
        var usuario = await UsuarioActualAsync();
        return Ok(await _usuarios.GetRolesAsync(usuario));
    }

    /// <summary>Agrega Cuidador o Profesional. Si ya lo tiene, no hace nada. Agregar un rol no tiene reglas de dominio.</summary>
    [HttpPost("{rol}")]
    [ProducesResponseType<IList<string>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> AgregarRol(TipoVinculo rol)
    {
        var usuario = await UsuarioActualAsync();
        var nombreRol = NombresDeRoles.DeTipo(rol);

        if (!await _usuarios.IsInRoleAsync(usuario, nombreRol))
            await _usuarios.AddToRoleAsync(usuario, nombreRol);

        return Ok(await _usuarios.GetRolesAsync(usuario));
    }

    /// <summary>
    /// Quita Cuidador o Profesional. Si la cuenta tiene vínculos de ese tipo y no vino confirmar=true,
    /// el dominio lanza ConfirmacionRequeridaException (409 con los perfiles afectados) y no cambia nada.
    /// </summary>
    [HttpDelete("{rol}")]
    [ProducesResponseType<IList<string>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> QuitarRol(TipoVinculo rol, [FromQuery] bool confirmar = false)
    {
        var usuario = await UsuarioActualAsync();

        // Vínculos y rol se quitan juntos o ninguno.
        await using var transaccion = await _contexto.Database.BeginTransactionAsync();

        var perfilesVinculados = await _contexto.PerfilesVinculadosAsync(usuario.Id);
        ReglasDeRoles.QuitarRol(rol, usuario.Id, perfilesVinculados, confirmar);

        var nombreRol = NombresDeRoles.DeTipo(rol);
        if (await _usuarios.IsInRoleAsync(usuario, nombreRol))
            await _usuarios.RemoveFromRoleAsync(usuario, nombreRol);

        await _contexto.SaveChangesAsync();
        await transaccion.CommitAsync();

        return Ok(await _usuarios.GetRolesAsync(usuario));
    }

    private async Task<UsuarioAplicacion> UsuarioActualAsync()
    {
        return await _usuarios.FindByIdAsync(User.ObtenerUsuarioId())
            ?? throw new InvalidOperationException("La cuenta del token no existe.");
    }
}
