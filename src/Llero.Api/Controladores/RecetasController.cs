using System.Data;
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
/// Recetas de un perfil. El controlador no decide permisos: quién emite lo controla Receta.Emitir
/// (profesional vinculado), quién aplica Receta.Aplicar (titular) y quién anula Receta.Anular (quien la emitió).
/// Acá solo se buscan los datos, se llama al dominio y se guarda. Las recetas anuladas también se listan: son el historial.
/// </summary>
[ApiController]
[Authorize]
[Route("api/perfiles/{perfilId:guid}/recetas")]
public class RecetasController : ControllerBase
{
    private readonly ContextoAplicacion _contexto;
    private readonly ActualizadorTratamientos _actualizador;

    public RecetasController(ContextoAplicacion contexto, ActualizadorTratamientos actualizador)
    {
        _contexto = contexto;
        _actualizador = actualizador;
    }

    /// <summary>El profesional emite una receta para el perfil.</summary>
    [HttpPost]
    [ProducesResponseType<RecetaDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Emitir(Guid perfilId, EmitirRecetaDto datos)
    {
        var usuarioId = User.ObtenerUsuarioId();
        var perfil = await _contexto.BuscarPerfilVisibleAsync(perfilId, usuarioId);
        if (perfil is null)
            return PerfilNoEncontrado();

        var indicaciones = datos.Indicaciones.Select(indicacion => indicacion.Crear()).ToList();
        var receta = Receta.Emitir(perfil, usuarioId, indicaciones, datos.Observaciones, DateTime.UtcNow);

        _contexto.Recetas.Add(receta);
        await _contexto.SaveChangesAsync();

        return StatusCode(StatusCodes.Status201Created, await ADtoAsync(receta));
    }

    /// <summary>Todas las recetas del perfil, las más nuevas primero (incluidas las anuladas, como historial).</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<RecetaDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Listar(Guid perfilId)
    {
        var usuarioId = User.ObtenerUsuarioId();
        if (await _contexto.BuscarPerfilVisibleAsync(perfilId, usuarioId) is null)
            return PerfilNoEncontrado();

        var recetas = await _contexto.Recetas
            .Where(receta => receta.PerfilId == perfilId)
            .OrderByDescending(receta => receta.FechaHoraEmision)
            .ToListAsync();

        var nombres = await NombresDeProfesionalesAsync(recetas.Select(receta => receta.ProfesionalUsuarioId));

        return Ok(recetas
            .Select(receta => RecetaDto.Desde(receta, nombres.GetValueOrDefault(receta.ProfesionalUsuarioId, string.Empty)))
            .ToList());
    }

    [HttpGet("{recetaId:guid}")]
    [ProducesResponseType<RecetaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Ver(Guid perfilId, Guid recetaId)
    {
        var usuarioId = User.ObtenerUsuarioId();
        if (await _contexto.BuscarPerfilVisibleAsync(perfilId, usuarioId) is null)
            return PerfilNoEncontrado();

        var receta = await BuscarRecetaAsync(perfilId, recetaId);
        return receta is null ? RecetaNoEncontrada() : Ok(await ADtoAsync(receta));
    }

    /// <summary>
    /// Los avisos para mostrarle al titular antes de aplicar. Si algo impide aplicarla, responde 400 con el motivo.
    /// </summary>
    [HttpGet("{recetaId:guid}/revision")]
    [ProducesResponseType<RevisionDeRecetaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Revisar(Guid perfilId, Guid recetaId)
    {
        var usuarioId = User.ObtenerUsuarioId();
        var perfil = await _contexto.BuscarPerfilVisibleAsync(perfilId, usuarioId);
        if (perfil is null)
            return PerfilNoEncontrado();

        perfil.VerificarQueEsTitular(usuarioId);

        var receta = await BuscarRecetaAsync(perfilId, recetaId);
        if (receta is null)
            return RecetaNoEncontrada();

        var pastillero = await BuscarPastilleroAsync(perfilId);
        var medicamentos = await _contexto.Medicamentos.Where(m => m.PerfilId == perfilId).ToListAsync();

        var advertencias = receta.Revisar(pastillero, medicamentos, HoraArgentina.Hoy(DateTime.UtcNow));
        return Ok(new RevisionDeRecetaDto(advertencias));
    }

    /// <summary>
    /// El titular aplica la receta: se crean sus medicamentos (dosis bloqueada, stock 0) ya ubicados en el pastillero,
    /// y se regeneran las tomas futuras. Todo en una transacción: o se aplica entera, o nada.
    /// </summary>
    [HttpPost("{recetaId:guid}/aplicar")]
    [ProducesResponseType<RecetaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Aplicar(Guid perfilId, Guid recetaId)
    {
        await using var transaccion = await _contexto.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        var usuarioId = User.ObtenerUsuarioId();
        var perfil = await _contexto.BuscarPerfilVisibleAsync(perfilId, usuarioId);
        if (perfil is null)
            return PerfilNoEncontrado();

        var receta = await BuscarRecetaAsync(perfilId, recetaId);
        if (receta is null)
            return RecetaNoEncontrada();

        var pastillero = await BuscarPastilleroAsync(perfilId);
        var ahora = DateTime.UtcNow;

        var creados = receta.Aplicar(perfil, usuarioId, pastillero, HoraArgentina.Hoy(ahora), ahora);
        _contexto.Medicamentos.AddRange(creados);

        // Guarda los cambios y rearma la agenda de tomas futuras con los medicamentos nuevos.
        await _actualizador.ActualizarAsync(perfilId, ahora);
        await transaccion.CommitAsync();

        return Ok(await ADtoAsync(receta));
    }

    /// <summary>
    /// El profesional que la emitió la anula (baja lógica): sus medicamentos salen de las cajitas, se dan de baja y dejan de sonar,
    /// pero la receta y el historial de tomas se conservan.
    /// </summary>
    [HttpDelete("{recetaId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Anular(Guid perfilId, Guid recetaId)
    {
        await using var transaccion = await _contexto.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        var usuarioId = User.ObtenerUsuarioId();
        var perfil = await _contexto.BuscarPerfilVisibleAsync(perfilId, usuarioId);
        if (perfil is null)
            return PerfilNoEncontrado();

        var receta = await BuscarRecetaAsync(perfilId, recetaId);
        if (receta is null)
            return RecetaNoEncontrada();

        var medicamentos = await _contexto.Medicamentos.Where(m => m.RecetaId == recetaId).ToListAsync();
        var pastillero = await BuscarPastilleroAsync(perfilId);
        var ahora = DateTime.UtcNow;

        // La receta decide quién la puede terminar (el profesional que la emitió o el titular) y saca sus medicamentos.
        receta.Anular(perfil, usuarioId, medicamentos, pastillero, ahora);

        // Guarda los cambios y saca de la agenda las tomas futuras de los medicamentos dados de baja.
        await _actualizador.ActualizarAsync(perfilId, ahora);
        await transaccion.CommitAsync();

        return NoContent();
    }

    // Las indicaciones son parte de la receta (OwnsMany): EF las trae solas.
    private Task<Receta?> BuscarRecetaAsync(Guid perfilId, Guid recetaId) =>
        _contexto.Recetas.FirstOrDefaultAsync(receta => receta.Id == recetaId && receta.PerfilId == perfilId);

    // El pastillero completo (momentos y cajitas con sus medicamentos): Receta lo necesita para revisar y ubicar.
    private Task<Pastillero?> BuscarPastilleroAsync(Guid perfilId) => _contexto.Pastilleros
        .Include(pastillero => pastillero.Momentos)
        .Include(pastillero => pastillero.Casilleros).ThenInclude(casillero => casillero.Momento)
        .Include(pastillero => pastillero.Casilleros).ThenInclude(casillero => casillero.Medicamentos)
        .AsSplitQuery()
        .FirstOrDefaultAsync(pastillero => pastillero.PerfilId == perfilId);

    // El nombre de cada profesional está en su perfil propio (como en la lista de vínculos).
    private Task<Dictionary<string, string>> NombresDeProfesionalesAsync(IEnumerable<string> usuarioIds)
    {
        var ids = usuarioIds.Distinct().ToList();
        return _contexto.Perfiles
            .Where(perfil => ids.Contains(perfil.TitularUsuarioId) && !perfil.EsACargo)
            .ToDictionaryAsync(perfil => perfil.TitularUsuarioId, perfil => perfil.Nombre);
    }

    private async Task<RecetaDto> ADtoAsync(Receta receta)
    {
        var nombres = await NombresDeProfesionalesAsync([receta.ProfesionalUsuarioId]);
        return RecetaDto.Desde(receta, nombres.GetValueOrDefault(receta.ProfesionalUsuarioId, string.Empty));
    }

    private ObjectResult PerfilNoEncontrado() =>
        Problem(detail: "No existe ese perfil.", statusCode: StatusCodes.Status404NotFound);

    private ObjectResult RecetaNoEncontrada() =>
        Problem(detail: "No existe esa receta.", statusCode: StatusCodes.Status404NotFound);
}
