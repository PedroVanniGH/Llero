using Llero.Api.Controladores.Dtos;
using Llero.Api.Datos;
using Llero.Api.Seguridad;
using Llero.Api.Servicios;
using Llero.Dominio.Entidades;
using Llero.Dominio.Reglas;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Llero.Api.Controladores;

/// <summary>
/// Las tomas de un perfil. Las puede ver cualquiera con acceso al perfil (titular, cuidador o profesional),
/// pero solo el titular las responde, corrige o reacomoda. Todas usan DateTime.UtcNow como "ahora".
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

    /// <summary>
    /// Responde la alarma: Tomada (solo dentro de los 15 minutos), NoTomada o Pospuesta ("Ahora la tomo").
    /// Solo el titular del perfil. Si es la última toma de una jornada cada X horas, reacomoda las siguientes.
    /// </summary>
    [HttpPost("{tomaId:guid}/respuesta")]
    [ProducesResponseType<RespuestaTomaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Responder(Guid perfilId, Guid tomaId, EstadoTomaDto datos)
    {
        var toma = await BuscarTomaDelTitularAsync(perfilId, tomaId);
        if (toma is null)
            return TomaNoEncontrada();

        // [Required] ya controló que venga el estado: por eso .Value no falla.
        bool avisoReposicion = toma.Confirmar(datos.Estado!.Value, DateTime.UtcNow);

        return await GuardarYResponderAsync(toma, avisoReposicion);
    }

    /// <summary>
    /// Registra que la tomó fuera de los 15 minutos, con la hora real que indica el usuario.
    /// Vale para tomas Pendiente, Pospuesta o Sin confirmar. Solo el titular del perfil.
    /// </summary>
    [HttpPost("{tomaId:guid}/toma-tardia")]
    [ProducesResponseType<RespuestaTomaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RegistrarTomaTardia(Guid perfilId, Guid tomaId, RegistrarTomaTardiaDto datos)
    {
        var toma = await BuscarTomaDelTitularAsync(perfilId, tomaId);
        if (toma is null)
            return TomaNoEncontrada();

        bool avisoReposicion = toma.RegistrarTomaTardia(datos.HoraRealUtc, DateTime.UtcNow);

        return await GuardarYResponderAsync(toma, avisoReposicion);
    }

    /// <summary>
    /// Corrige una respuesta desde el historial (Tomada ↔ NoTomada, o Sin confirmar → Tomada / NoTomada).
    /// Ajusta el stock. Solo el titular del perfil.
    /// </summary>
    [HttpPost("{tomaId:guid}/correccion")]
    [ProducesResponseType<RespuestaTomaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Corregir(Guid perfilId, Guid tomaId, EstadoTomaDto datos)
    {
        var toma = await BuscarTomaDelTitularAsync(perfilId, tomaId);
        if (toma is null)
            return TomaNoEncontrada();

        bool avisoReposicion = toma.Corregir(datos.Estado!.Value, DateTime.UtcNow);

        return await GuardarYResponderAsync(toma, avisoReposicion);
    }

    /// <summary>
    /// El usuario acepta reacomodar el resto de la jornada a partir de una toma ya respondida (normalmente,
    /// una tomada tarde). Solo mueve las siguientes de la misma jornada que no tienen respuesta.
    /// Devuelve las tomas que cambiaron de hora, para que la App reprograme sus alarmas.
    /// </summary>
    [HttpPost("{tomaId:guid}/reacomodar")]
    [ProducesResponseType<IReadOnlyList<TomaDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Reacomodar(Guid perfilId, Guid tomaId)
    {
        var toma = await BuscarTomaDelTitularAsync(perfilId, tomaId);
        if (toma is null)
            return TomaNoEncontrada();

        var restoDeLaJornada = await _contexto.Tomas
            .Include(t => t.Medicamento)
            .Where(t => t.MedicamentoId == toma.MedicamentoId && t.Jornada == toma.Jornada && t.NumeroDeToma > toma.NumeroDeToma)
            .ToListAsync();

        var movidas = HorarioCadaXHoras.Reacomodar(toma, restoDeLaJornada);
        await _contexto.SaveChangesAsync();

        return Ok(movidas.Select(TomaDto.Desde).ToList());
    }

    /// <summary>
    /// Vuelve las jornadas que todavía no empezaron a la hora configurada en el pastillero.
    /// Sin confirmar, si hay que mover alguna toma responde 409 con el aviso de que el intervalo queda más corto
    /// (lo lanza el dominio); la App repite el pedido con Confirmado = true. Solo el titular del perfil.
    /// </summary>
    [HttpPost("~/api/perfiles/{perfilId:guid}/medicamentos/{medicamentoId:guid}/volver-al-horario")]
    [ProducesResponseType<IReadOnlyList<TomaDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> VolverAlHorarioConfigurado(Guid perfilId, Guid medicamentoId, VolverAlHorarioDto datos)
    {
        var usuarioId = User.ObtenerUsuarioId();
        var perfil = await _contexto.BuscarPerfilVisibleAsync(perfilId, usuarioId);
        if (perfil is null)
            return Problem(detail: "No existe ese perfil.", statusCode: StatusCodes.Status404NotFound);

        perfil.VerificarQueEsTitular(usuarioId);

        // El dominio necesita los momentos (hora configurada) y los casilleros con sus medicamentos.
        var pastillero = await _contexto.Pastilleros
            .Include(p => p.Momentos)
            .Include(p => p.Casilleros).ThenInclude(c => c.Medicamentos)
            .FirstOrDefaultAsync(p => p.PerfilId == perfilId);

        bool existeMedicamento = await _contexto.Medicamentos.AnyAsync(m => m.Id == medicamentoId && m.PerfilId == perfilId);
        if (pastillero is null || !existeMedicamento)
            return Problem(detail: "Ese medicamento no está en el pastillero de este perfil.", statusCode: StatusCodes.Status404NotFound);

        var ahora = DateTime.UtcNow;
        var pendientes = await _contexto.Tomas
            .Include(t => t.Medicamento)
            .Where(t => t.MedicamentoId == medicamentoId && t.Estado == EstadoToma.Pendiente)
            .ToListAsync();

        // La próxima jornada es la primera cuya toma 1 todavía no sonó. Las jornadas ya empezadas no se tocan.
        // Se convierte a DateOnly? para que Min() devuelva null si no hay ninguna, en vez de lanzar una excepción.
        var proximaJornada = pendientes
            .Where(t => t.NumeroDeToma == 1 && t.FechaHoraProgramada > ahora)
            .Select(t => (DateOnly?)t.Jornada)
            .Min();

        if (proximaJornada is null)
            return Ok(Array.Empty<TomaDto>());

        var aMover = pendientes.Where(t => t.Jornada >= proximaJornada);
        var movidas = HorarioCadaXHoras.VolverAlHorarioConfigurado(pastillero, aMover, datos.Confirmado);
        await _contexto.SaveChangesAsync();

        return Ok(movidas.Select(TomaDto.Desde).ToList());
    }

    // Busca la toma con su medicamento (Confirmar descuenta stock). Devuelve null si el perfil no es visible
    // o la toma no es de ese perfil (404). Si quien pide no es el titular (por ejemplo, un cuidador),
    // el dominio lanza AccionNoPermitidaException (403).
    private async Task<Toma?> BuscarTomaDelTitularAsync(Guid perfilId, Guid tomaId)
    {
        var usuarioId = User.ObtenerUsuarioId();
        var perfil = await _contexto.BuscarPerfilVisibleAsync(perfilId, usuarioId);
        if (perfil is null)
            return null;

        perfil.VerificarQueEsTitular(usuarioId);

        return await _contexto.Tomas
            .Include(t => t.Medicamento)
            .FirstOrDefaultAsync(t => t.Id == tomaId && t.Medicamento.PerfilId == perfilId);
    }

    // Opción (a) del diseño §4: al responder la última toma de una jornada cada X horas, se atrasan las tomas
    // ya guardadas de las jornadas siguientes para que ninguna se tome antes de tiempo. Después guarda todo
    // junto (la toma, el stock y las horas nuevas) en un solo SaveChanges.
    private async Task<IActionResult> GuardarYResponderAsync(Toma toma, bool avisoReposicion)
    {
        IReadOnlyList<Toma> reprogramadas = Array.Empty<Toma>();

        // Pospuesta todavía no tiene respuesta definitiva: se reacomoda cuando la responda.
        if (toma.EsUltimaDeLaJornada && toma.Estado != EstadoToma.Pospuesta)
        {
            var siguientes = await _contexto.Tomas
                .Include(t => t.Medicamento)
                .Where(t => t.MedicamentoId == toma.MedicamentoId && t.Jornada > toma.Jornada)
                .ToListAsync();

            reprogramadas = HorarioCadaXHoras.Reacomodar(toma, siguientes);
        }

        await _contexto.SaveChangesAsync();

        return Ok(RespuestaTomaDto.Desde(toma, avisoReposicion, reprogramadas));
    }

    private ObjectResult TomaNoEncontrada()
    {
        return Problem(detail: "No existe esa toma.", statusCode: StatusCodes.Status404NotFound);
    }
}
