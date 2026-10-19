using Llero.Api.Controladores.Dtos;
using Llero.Api.Datos;
using Llero.Api.Seguridad;
using Llero.Dominio.Entidades;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Llero.Api.Controladores;

/// <summary>
/// "Mis perfiles" y la administración de perfiles a cargo. Las reglas (quién puede renombrar o borrar)
/// las decide el dominio; acá solo se buscan los datos, se llama al dominio y se guarda.
/// Si el dominio lanza una excepción, la traduce ManejadorDeExcepcionesDeDominio.
/// </summary>
[ApiController]
[Authorize]
[Route("api/perfiles")]
public class PerfilesController : ControllerBase
{
    private readonly ContextoAplicacion _contexto;

    public PerfilesController(ContextoAplicacion contexto)
    {
        _contexto = contexto;
    }

    /// <summary>
    /// Los perfiles de la cuenta: el propio, los a cargo y aquellos a los que está vinculada,
    /// cada uno con su nivel de acceso. Es la lista del selector de la App.
    /// </summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<PerfilDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> MisPerfiles()
    {
        var usuarioId = User.ObtenerUsuarioId();
        var perfiles = await _contexto.PerfilesDeLaCuentaAsync(usuarioId);

        // Primero el propio, después los a cargo y al final los vinculados; dentro de cada grupo, por nombre.
        var respuesta = perfiles
            .Select(perfil => PerfilDto.Desde(perfil, usuarioId))
            .OrderBy(perfil => perfil.Vinculo is not null)
            .ThenBy(perfil => perfil.EsACargo)
            .ThenBy(perfil => perfil.Nombre)
            .ToList();

        return Ok(respuesta);
    }

    /// <summary>Crea un perfil a cargo (sin cuenta propia) administrado por quien lo pide.</summary>
    [HttpPost]
    [ProducesResponseType<PerfilDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CrearACargo(CrearPerfilDto datos)
    {
        var usuarioId = User.ObtenerUsuarioId();

        var perfil = Perfil.CrearACargo(usuarioId, datos.Nombre);
        _contexto.Perfiles.Add(perfil);
        await _contexto.SaveChangesAsync();

        return StatusCode(StatusCodes.Status201Created, PerfilDto.Desde(perfil, usuarioId));
    }

    /// <summary>Cambia el nombre de un perfil. Solo el titular (lo controla el dominio).</summary>
    [HttpPut("{perfilId:guid}")]
    [ProducesResponseType<PerfilDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CambiarNombre(Guid perfilId, CambiarNombrePerfilDto datos)
    {
        var usuarioId = User.ObtenerUsuarioId();
        var perfil = await _contexto.BuscarPerfilVisibleAsync(perfilId, usuarioId);
        if (perfil is null)
            return PerfilNoEncontrado();

        perfil.CambiarNombre(usuarioId, datos.Nombre);
        await _contexto.SaveChangesAsync();

        return Ok(PerfilDto.Desde(perfil, usuarioId));
    }

    /// <summary>
    /// Borra un perfil a cargo con todo lo suyo: pastillero, medicamentos, historial de tomas, vínculos y códigos.
    /// El perfil propio no se puede borrar (lo controla el dominio).
    /// </summary>
    [HttpDelete("{perfilId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Borrar(Guid perfilId)
    {
        var usuarioId = User.ObtenerUsuarioId();
        var perfil = await _contexto.BuscarPerfilVisibleAsync(perfilId, usuarioId);
        if (perfil is null)
            return PerfilNoEncontrado();

        perfil.VerificarQueSePuedeBorrar(usuarioId);

        // Se borra en orden y en una transacción. Las tomas apuntan a sus medicamentos con Restrict
        // (para no perder historial por accidente), así que se borran explícitamente primero.
        // Después el pastillero (arrastra casilleros y momentos), los medicamentos y el perfil
        // (arrastra vínculos y códigos).
        await using var transaccion = await _contexto.Database.BeginTransactionAsync();

        await _contexto.Tomas
            .Where(toma => _contexto.Medicamentos.Any(m => m.Id == toma.MedicamentoId && m.PerfilId == perfilId))
            .ExecuteDeleteAsync();
        await _contexto.Pastilleros.Where(p => p.PerfilId == perfilId).ExecuteDeleteAsync();
        await _contexto.Medicamentos.Where(m => m.PerfilId == perfilId).ExecuteDeleteAsync();

        _contexto.Perfiles.Remove(perfil);
        await _contexto.SaveChangesAsync();

        await transaccion.CommitAsync();
        return NoContent();
    }

    private ObjectResult PerfilNoEncontrado()
    {
        return Problem(detail: "No existe ese perfil.", statusCode: StatusCodes.Status404NotFound);
    }
}
