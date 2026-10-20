using Llero.Api.Controladores.Dtos;
using Llero.Api.Seguridad;
using Llero.Api.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Llero.Api.Controladores;

/// <summary>
/// Endpoint que llama cron-job.org cada 5 minutos. No usa token de usuario sino una clave secreta en el
/// encabezado X-Clave-Revision. Las alarmas nunca dependen de esto: suenan en el celular aunque no ande.
/// </summary>
[ApiController]
[AllowAnonymous]
[Route("revisar-tomas")]
public class RevisionDeTomasController : ControllerBase
{
    private readonly RevisorDeTomas _revisor;
    private readonly IConfiguration _configuracion;

    public RevisionDeTomasController(RevisorDeTomas revisor, IConfiguration configuracion)
    {
        _revisor = revisor;
        _configuracion = configuracion;
    }

    /// <summary>
    /// Genera las tomas de los próximos días y marca "Sin confirmar" las vencidas. Se puede llamar
    /// cuantas veces se quiera: lo que ya está hecho no se repite.
    /// </summary>
    [HttpPost]
    [ProducesResponseType<ResultadoRevisionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Revisar([FromHeader(Name = ClaveDeRevision.Encabezado)] string? clave)
    {
        if (!ClaveDeRevision.EsValida(clave, _configuracion[ClaveDeRevision.ClaveDeConfiguracion]))
            return Problem(detail: "Falta la clave de revisión o no es correcta.", statusCode: StatusCodes.Status401Unauthorized);

        var resultado = await _revisor.RevisarAsync(DateTime.UtcNow);
        return Ok(resultado);
    }
}
