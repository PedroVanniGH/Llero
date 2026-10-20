using Llero.Api.Controladores.Dtos;
using Llero.Api.Datos;
using Llero.Api.Seguridad;
using Llero.Dominio.Entidades;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Llero.Api.Controladores;

[ApiController]
[Authorize]
[Route("api/perfiles/{perfilId:guid}/pastilleros")]
public class PastillerosController : ControllerBase
{
    private readonly ContextoAplicacion _contexto;

    public PastillerosController(ContextoAplicacion contexto) => _contexto = contexto;

    [HttpGet]
    public async Task<IActionResult> Listar(Guid perfilId)
    {
        var perfil = await _contexto.BuscarPerfilVisibleAsync(perfilId, User.ObtenerUsuarioId());
        if (perfil is null)
            return NoEncontrado("perfil");

        var pastilleros = await ConsultaCompleta().AsNoTracking()
            .Where(p => p.PerfilId == perfilId).OrderBy(p => p.Nombre).ToListAsync();
        return Ok(pastilleros.Select(PastilleroDto.Desde).ToList());
    }

    [HttpGet("{pastilleroId:guid}")]
    public async Task<IActionResult> Ver(Guid perfilId, Guid pastilleroId)
    {
        var perfil = await _contexto.BuscarPerfilVisibleAsync(perfilId, User.ObtenerUsuarioId());
        if (perfil is null)
            return NoEncontrado("perfil");

        var pastillero = await ConsultaCompleta().AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == pastilleroId && p.PerfilId == perfilId);
        return pastillero is null ? NoEncontrado("pastillero") : Ok(PastilleroDto.Desde(pastillero));
    }

    [HttpPost]
    public async Task<IActionResult> Crear(Guid perfilId, CrearPastilleroDto datos)
    {
        var usuarioId = User.ObtenerUsuarioId();
        var perfil = await _contexto.BuscarPerfilVisibleAsync(perfilId, usuarioId);
        if (perfil is null)
            return NoEncontrado("perfil");

        perfil.VerificarQueEsTitular(usuarioId);
        if (await _contexto.Pastilleros.AnyAsync(p => p.PerfilId == perfilId))
            return YaTienePastillero();

        var pastillero = new Pastillero(perfilId, datos.Nombre, datos.Diseno, datos.Modalidad, datos.Horas);
        _contexto.Pastilleros.Add(pastillero);
        try
        {
            await _contexto.SaveChangesAsync();
        }
        catch (DbUpdateException error) when (error.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "IX_Pastilleros_PerfilId" })
        {
            // También cubre dos peticiones que intenten crear el pastillero al mismo tiempo.
            return YaTienePastillero();
        }

        return CreatedAtAction(nameof(Ver), new { perfilId, pastilleroId = pastillero.Id }, PastilleroDto.Desde(pastillero));
    }

    private IQueryable<Pastillero> ConsultaCompleta() => _contexto.Pastilleros
        .Include(p => p.Momentos)
        .Include(p => p.Casilleros).ThenInclude(c => c.Medicamentos)
        .AsSplitQuery();

    private ObjectResult NoEncontrado(string recurso) =>
        Problem(detail: $"No existe ese {recurso}.", statusCode: StatusCodes.Status404NotFound);

    private ObjectResult YaTienePastillero() =>
        Problem(detail: "El perfil ya tiene un pastillero.", statusCode: StatusCodes.Status409Conflict);
}
