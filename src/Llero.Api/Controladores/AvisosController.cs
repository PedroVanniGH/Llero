using Llero.Api.Controladores.Dtos;
using Llero.Api.Datos;
using Llero.Api.Seguridad;
using Llero.Dominio.Entidades;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Llero.Api.Controladores;

/// <summary>
/// Aviso al cuidador, versión 1: al abrir la App, se resaltan las tomas que los pacientes que cuida
/// no tomaron o no confirmaron. La App recuerda cuándo los vio por última vez y pide desde ese momento.
/// (Las notificaciones push con Firebase quedan para más adelante.)
/// </summary>
[ApiController]
[Authorize]
[Route("api/avisos")]
public class AvisosController : ControllerBase
{
    /// <summary>Horas hacia atrás que se miran si la App no indica desde cuándo.</summary>
    private const int HorasPorDefecto = 24;

    /// <summary>Lo más viejo que se puede pedir, para no recorrer todo el historial.</summary>
    private const int DiasMaximos = 7;

    private readonly ContextoAplicacion _contexto;

    public AvisosController(ContextoAplicacion contexto)
    {
        _contexto = contexto;
    }

    /// <summary>
    /// Las tomas No tomada o Sin confirmar de los perfiles que la cuenta cuida, programadas desde esa hora,
    /// de la más nueva a la más vieja. Si desde es anterior a una semana, se toma una semana.
    /// </summary>
    /// <param name="desde">Desde cuándo mirar, con zona horaria (por ejemplo, la última vez que se abrió la App).</param>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<AvisoCuidadorDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Listar([FromQuery] DateTimeOffset? desde)
    {
        var usuarioId = User.ObtenerUsuarioId();
        var ahora = DateTime.UtcNow;

        var limite = ahora.AddDays(-DiasMaximos);
        var inicio = desde?.UtcDateTime ?? ahora.AddHours(-HorasPorDefecto);
        if (inicio < limite)
            inicio = limite;

        // Solo los perfiles en los que es cuidador (acceso de lectura); el titular ya ve lo suyo en su pastillero.
        var perfiles = (await _contexto.PerfilesVinculadosAsync(usuarioId))
            .Where(p => p.AccesoDe(usuarioId) == NivelDeAcceso.Lectura)
            .ToDictionary(p => p.Id);

        var perfilIds = perfiles.Keys.ToList();
        var tomas = await _contexto.Tomas
            .Include(t => t.Medicamento)
            .Where(t => perfilIds.Contains(t.Medicamento.PerfilId)
                && (t.Estado == EstadoToma.NoTomada || t.Estado == EstadoToma.SinConfirmar)
                && t.FechaHoraProgramada >= inicio && t.FechaHoraProgramada <= ahora)
            .OrderByDescending(t => t.FechaHoraProgramada)
            .ToListAsync();

        return Ok(tomas.Select(t => AvisoCuidadorDto.Desde(perfiles[t.Medicamento.PerfilId], t)).ToList());
    }
}
