using Llero.Api.Controladores.Dtos;
using Llero.Api.Datos;
using Llero.Api.Seguridad;
using Llero.Dominio.Reglas;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Llero.Api.Controladores;

/// <summary>
/// Historial de tomas de un perfil: lo que ya tenía que pasar, con su respuesta. Lo puede ver cualquiera
/// con acceso al perfil (el cuidador incluido). Las correcciones se hacen con POST tomas/{id}/correccion.
/// </summary>
[ApiController]
[Authorize]
[Route("api/perfiles/{perfilId:guid}/historial")]
public class HistorialController : ControllerBase
{
    /// <summary>Días que se devuelven si no se indica desde cuándo: hoy y los seis anteriores.</summary>
    private const int DiasPorDefecto = 7;

    private readonly ContextoAplicacion _contexto;

    public HistorialController(ContextoAplicacion contexto)
    {
        _contexto = contexto;
    }

    /// <summary>
    /// Las tomas de las jornadas entre desde y hasta (incluidas) cuya hora ya pasó, de la más nueva a la más vieja.
    /// Sin fechas: la última semana (en Argentina). Como mucho <see cref="RangoDeJornadas.MaximoDias"/> días.
    /// </summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<TomaDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Listar(Guid perfilId, [FromQuery] DateOnly? desde, [FromQuery] DateOnly? hasta)
    {
        var usuarioId = User.ObtenerUsuarioId();
        var perfil = await _contexto.BuscarPerfilVisibleAsync(perfilId, usuarioId);
        if (perfil is null)
            return Problem(detail: "No existe ese perfil.", statusCode: StatusCodes.Status404NotFound);

        var ahora = DateTime.UtcNow;
        var fin = hasta ?? HoraArgentina.Hoy(ahora);
        var rango = new RangoDeJornadas(desde ?? fin.AddDays(-(DiasPorDefecto - 1)), fin);

        // Solo lo que ya sonó: las tomas futuras todavía no son historial.
        var tomas = await _contexto.Tomas
            .Include(t => t.Medicamento)
            .Where(t => t.Medicamento.PerfilId == perfilId
                && t.Jornada >= rango.Desde && t.Jornada <= rango.Hasta
                && t.FechaHoraProgramada <= ahora)
            .OrderByDescending(t => t.FechaHoraProgramada)
            .ToListAsync();

        return Ok(tomas.Select(TomaDto.Desde).ToList());
    }
}
