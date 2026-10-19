using Llero.Api.Controladores.Dtos;
using Llero.Api.Datos;
using Llero.Api.Seguridad;
using Llero.Api.Servicios;
using Llero.Dominio.Reglas;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Llero.Api.Controladores;

/// <summary>
/// Las tomas de un perfil. Las puede ver cualquiera con acceso al perfil (titular, cuidador o profesional).
/// Si el dominio lanza una excepción, la traduce ManejadorDeExcepcionesDeDominio.
/// </summary>
[ApiController]
[Authorize]
[Route("api/perfiles/{perfilId:guid}/tomas")]
public class TomasController : ControllerBase
{
    /// <summary>Días que se devuelven si no se indica hasta cuándo: hoy y los dos siguientes.</summary>
    private const int DiasPorDefecto = 3;

    private readonly ContextoAplicacion _contexto;
    private readonly GeneradorDeTomas _generador;

    public TomasController(ContextoAplicacion contexto, GeneradorDeTomas generador)
    {
        _contexto = contexto;
        _generador = generador;
    }

    /// <summary>
    /// Las tomas de las jornadas entre desde y hasta (incluidas), ordenadas por hora.
    /// Antes genera las que falten, así la App puede programar las alarmas de los próximos días.
    /// Sin fechas: desde hoy (en Argentina) y los dos días siguientes.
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

        // ?? usa el valor de la izquierda si no es null; si es null, el de la derecha.
        var inicio = desde ?? HoraArgentina.Hoy(DateTime.UtcNow);
        var fin = hasta ?? inicio.AddDays(DiasPorDefecto - 1);

        await _generador.GenerarAsync(perfilId, inicio, fin);

        var tomas = await _contexto.Tomas
            .Include(t => t.Medicamento)
            .Where(t => t.Medicamento.PerfilId == perfilId && t.Jornada >= inicio && t.Jornada <= fin)
            .OrderBy(t => t.FechaHoraProgramada)
            .ToListAsync();

        return Ok(tomas.Select(TomaDto.Desde).ToList());
    }
}
