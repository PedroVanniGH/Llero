using System.ComponentModel.DataAnnotations;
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

    [HttpPut("{pastilleroId:guid}/diseno")]
    public Task<IActionResult> CambiarDiseno(Guid perfilId, Guid pastilleroId, CambiarDisenoPastilleroDto datos) =>
        Modificar(perfilId, pastilleroId, p => p.CambiarDiseno(datos.Diseno));

    [HttpPut("{pastilleroId:guid}/modalidad")]
    public Task<IActionResult> CambiarModalidad(Guid perfilId, Guid pastilleroId, CambiarModalidadPastilleroDto datos) =>
        Modificar(perfilId, pastilleroId, p => p.CambiarModalidad(datos.Modalidad));

    [HttpPost("{pastilleroId:guid}/momentos/{parte}")]
    public Task<IActionResult> AgregarMomento(Guid perfilId, Guid pastilleroId,
        [EnumDataType(typeof(ParteDelDia))] ParteDelDia parte, ConfigurarMomentoDto datos) =>
        Modificar(perfilId, pastilleroId, p => p.AgregarMomento(parte, datos.Hora));

    [HttpPut("{pastilleroId:guid}/momentos/{parte}/hora")]
    public Task<IActionResult> CambiarHora(Guid perfilId, Guid pastilleroId,
        [EnumDataType(typeof(ParteDelDia))] ParteDelDia parte, ConfigurarMomentoDto datos) =>
        Modificar(perfilId, pastilleroId, p => p.CambiarHora(parte, datos.Hora));

    [HttpDelete("{pastilleroId:guid}/momentos/{parte}")]
    public Task<IActionResult> QuitarMomento(Guid perfilId, Guid pastilleroId,
        [EnumDataType(typeof(ParteDelDia))] ParteDelDia parte) =>
        Modificar(perfilId, pastilleroId, p => p.QuitarMomento(parte));

    [HttpPost("{pastilleroId:guid}/casilleros/{casilleroId:guid}/medicamentos/{medicamentoId:guid}")]
    public async Task<IActionResult> AgregarMedicamento(Guid perfilId, Guid pastilleroId, Guid casilleroId, Guid medicamentoId)
    {
        var (pastillero, error) = await BuscarParaModificar(perfilId, pastilleroId);
        if (error is not null)
            return error;

        var casillero = pastillero!.Casilleros.FirstOrDefault(c => c.Id == casilleroId);
        if (casillero is null)
            return NoEncontrado("casillero");

        // Filtrar por perfil evita colocar una pastilla de otro paciente.
        var medicamento = await _contexto.Medicamentos
            .FirstOrDefaultAsync(m => m.Id == medicamentoId && m.PerfilId == perfilId);
        if (medicamento is null)
            return NoEncontrado("medicamento");

        pastillero.AgregarMedicamento(casillero.Dia, casillero.Momento.Parte, medicamento);
        await _contexto.SaveChangesAsync();
        return Ok(PastilleroDto.Desde(pastillero));
    }

    [HttpDelete("{pastilleroId:guid}/casilleros/{casilleroId:guid}/medicamentos/{medicamentoId:guid}")]
    public async Task<IActionResult> QuitarMedicamento(Guid perfilId, Guid pastilleroId, Guid casilleroId, Guid medicamentoId)
    {
        var (pastillero, error) = await BuscarParaModificar(perfilId, pastilleroId);
        if (error is not null)
            return error;

        var casillero = pastillero!.Casilleros.FirstOrDefault(c => c.Id == casilleroId);
        if (casillero is null)
            return NoEncontrado("casillero");

        var medicamento = casillero.Medicamentos.FirstOrDefault(m => m.Id == medicamentoId);
        if (medicamento is null)
            return NoEncontrado("medicamento en ese casillero");

        casillero.QuitarMedicamento(medicamento);
        await _contexto.SaveChangesAsync();
        return Ok(PastilleroDto.Desde(pastillero));
    }

    private IQueryable<Pastillero> ConsultaCompleta() => _contexto.Pastilleros
        .Include(p => p.Momentos)
        .Include(p => p.Casilleros).ThenInclude(c => c.Medicamentos)
        .AsSplitQuery();

    private async Task<(Pastillero? Pastillero, IActionResult? Error)> BuscarParaModificar(Guid perfilId, Guid pastilleroId)
    {
        var usuarioId = User.ObtenerUsuarioId();
        var perfil = await _contexto.BuscarPerfilVisibleAsync(perfilId, usuarioId);
        if (perfil is null)
            return (null, NoEncontrado("perfil"));

        // v1: el cuidador solo lee; el titular administra su perfil y los perfiles a cargo.
        perfil.VerificarQueEsTitular(usuarioId);
        var pastillero = await ConsultaCompleta()
            .FirstOrDefaultAsync(p => p.Id == pastilleroId && p.PerfilId == perfilId);
        return pastillero is null ? (null, NoEncontrado("pastillero")) : (pastillero, null);
    }

    private async Task<IActionResult> Modificar(Guid perfilId, Guid pastilleroId, Action<Pastillero> cambio)
    {
        var (pastillero, error) = await BuscarParaModificar(perfilId, pastilleroId);
        if (error is not null)
            return error;

        cambio(pastillero!);
        await _contexto.SaveChangesAsync();
        return Ok(PastilleroDto.Desde(pastillero!));
    }

    private ObjectResult NoEncontrado(string recurso) =>
        Problem(detail: $"No existe ese {recurso}.", statusCode: StatusCodes.Status404NotFound);

    private ObjectResult YaTienePastillero() =>
        Problem(detail: "El perfil ya tiene un pastillero.", statusCode: StatusCodes.Status409Conflict);
}
