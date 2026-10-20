using Llero.Api.Controladores.Dtos;
using Llero.Api.Datos;
using Llero.Api.Seguridad;
using Llero.Dominio.Entidades;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Llero.Api.Controladores;

/// <summary>
/// Configuración de las alarmas de la cuenta: cuánto suenan y cuánto esperan para volver a sonar.
/// Vale para todos los perfiles que administra (el propio y los a cargo), y /revisar-tomas la usa para
/// decidir cuándo una toma queda "Sin confirmar".
/// </summary>
[ApiController]
[Authorize]
[Route("api/cuenta/configuracion-alarmas")]
public class ConfiguracionAlarmaController : ControllerBase
{
    private readonly ContextoAplicacion _contexto;

    public ConfiguracionAlarmaController(ContextoAplicacion contexto)
    {
        _contexto = contexto;
    }

    /// <summary>La configuración de la cuenta. Si nunca la cambió, devuelve los valores de fábrica.</summary>
    [HttpGet]
    [ProducesResponseType<ConfiguracionAlarmaDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Obtener()
    {
        var usuarioId = User.ObtenerUsuarioId();
        var configuracion = await BuscarAsync(usuarioId) ?? new ConfiguracionAlarma(usuarioId);

        return Ok(ConfiguracionAlarmaDto.Desde(configuracion));
    }

    /// <summary>
    /// Cambia los tres tiempos. Si alguno está fuera de rango, el dominio lanza DatoInvalidoException (400)
    /// y no cambia nada. La primera vez crea la configuración.
    /// </summary>
    [HttpPut]
    [ProducesResponseType<ConfiguracionAlarmaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Cambiar(ConfiguracionAlarmaDto datos)
    {
        var usuarioId = User.ObtenerUsuarioId();
        var configuracion = await BuscarAsync(usuarioId);

        if (configuracion is null)
        {
            configuracion = new ConfiguracionAlarma(usuarioId);
            _contexto.ConfiguracionesAlarma.Add(configuracion);
        }

        configuracion.Cambiar(datos.MinutosQueSuena, datos.MinutosParaVolverASonar, datos.MinutosDeEsperaAlPosponer);
        await _contexto.SaveChangesAsync();

        return Ok(ConfiguracionAlarmaDto.Desde(configuracion));
    }

    private Task<ConfiguracionAlarma?> BuscarAsync(string usuarioId)
    {
        return _contexto.ConfiguracionesAlarma.FirstOrDefaultAsync(c => c.UsuarioId == usuarioId);
    }
}
