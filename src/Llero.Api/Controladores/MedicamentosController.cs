using Llero.Api.Controladores.Dtos;
using Llero.Api.Datos;
using Llero.Api.Seguridad;
using Llero.Api.Servicios;
using Llero.Dominio.Excepciones;
using System.Data;
using Llero.Dominio.Entidades;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Llero.Api.Controladores;

[ApiController]
[Authorize]
[Route("api/perfiles/{perfilId:guid}/medicamentos")]
public class MedicamentosController : ControllerBase
{
    private readonly ContextoAplicacion _contexto;
    private readonly ActualizadorTratamientos _actualizador;

    public MedicamentosController(ContextoAplicacion contexto, ActualizadorTratamientos actualizador)
    {
        _contexto = contexto;
        _actualizador = actualizador;
    }

    [HttpPut("{medicamentoId:guid}/programacion")]
    public async Task<IActionResult> ModificarProgramacion(Guid perfilId, Guid medicamentoId, ModificarProgramacionMedicamentoDto datos)
    {
        var usuarioId = User.ObtenerUsuarioId();
        var perfil = await _contexto.BuscarPerfilVisibleAsync(perfilId, usuarioId);
        if (perfil is null)
            return Problem(detail: "No existe ese perfil.", statusCode: 404);
        perfil.VerificarQueEsTitular(usuarioId);
        await using var transaccion = await _contexto.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var medicamento = await _contexto.Medicamentos.FirstOrDefaultAsync(m => m.Id == medicamentoId && m.PerfilId == perfilId);
        if (medicamento is null)
            return Problem(detail: "No existe ese medicamento en el perfil.", statusCode: 404);
        if (datos.IntervaloHoras is not null)
        {
            var dias = await _contexto.Casilleros.Where(c => c.Medicamentos.Any(m => m.Id == medicamentoId))
                .Select(c => c.Dia).ToListAsync();
            if (dias.GroupBy(d => d).Any(g => g.Count() > 1))
                throw new DatoInvalidoException("Antes de usar cada X horas, dejá el medicamento en una sola cajita por día.");
        }
        medicamento.ModificarProgramacion(datos.IntervaloHoras, datos.TomasPorJornada,
            datos.DiasDeLaSemana, datos.FechaInicio, datos.FechaFin);
        await _actualizador.ActualizarAsync(perfilId, DateTime.UtcNow);
        await transaccion.CommitAsync();
        return Ok(MedicamentoDto.Desde(medicamento));
    }

    [HttpGet]
    public async Task<IActionResult> Listar(Guid perfilId)
    {
        var perfil = await _contexto.BuscarPerfilVisibleAsync(perfilId, User.ObtenerUsuarioId());
        if (perfil is null)
            return Problem(detail: "No existe ese perfil.", statusCode: 404);

        var medicamentos = await _contexto.Medicamentos.AsNoTracking()
            .Where(m => m.PerfilId == perfilId && !m.EstaDeBaja).OrderBy(m => m.Nombre).ToListAsync();
        return Ok(medicamentos.Select(MedicamentoDto.Desde).ToList());
    }

    [HttpGet("{medicamentoId:guid}")]
    public async Task<IActionResult> Ver(Guid perfilId, Guid medicamentoId)
    {
        var perfil = await _contexto.BuscarPerfilVisibleAsync(perfilId, User.ObtenerUsuarioId());
        if (perfil is null)
            return Problem(detail: "No existe ese perfil.", statusCode: 404);

        var medicamento = await _contexto.Medicamentos.AsNoTracking()
            .FirstOrDefaultAsync(m => m.Id == medicamentoId && m.PerfilId == perfilId);
        return medicamento is null
            ? Problem(detail: "No existe ese medicamento en el perfil.", statusCode: 404)
            : Ok(MedicamentoDto.Desde(medicamento));
    }

    /// <summary>Edita los datos de una pastilla del perfil. Solo puede hacerlo su titular.</summary>
    [HttpPut("{medicamentoId:guid}")]
    [ProducesResponseType<MedicamentoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Modificar(Guid perfilId, Guid medicamentoId, ModificarMedicamentoDto datos)
    {
        var usuarioId = User.ObtenerUsuarioId();
        var perfil = await _contexto.BuscarPerfilVisibleAsync(perfilId, usuarioId);
        if (perfil is null)
            return Problem(detail: "No existe ese perfil.", statusCode: StatusCodes.Status404NotFound);

        perfil.VerificarQueEsTitular(usuarioId);

        // Sin AsNoTracking: EF necesita seguir este objeto para guardar sus cambios.
        var medicamento = await _contexto.Medicamentos
            .FirstOrDefaultAsync(m => m.Id == medicamentoId && m.PerfilId == perfilId);
        if (medicamento is null)
            return Problem(detail: "No existe ese medicamento en el perfil.", statusCode: StatusCodes.Status404NotFound);

        medicamento.Modificar(datos.Nombre, datos.Dosis, datos.Color, datos.Forma,
            datos.UmbralReposicion, datos.Indicaciones);
        await _contexto.SaveChangesAsync();

        return Ok(MedicamentoDto.Desde(medicamento));
    }

    /// <summary>Suma unidades al stock de una pastilla. Solo puede hacerlo el titular del perfil.</summary>
    [HttpPost("{medicamentoId:guid}/stock")]
    [ProducesResponseType<MedicamentoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CargarStock(Guid perfilId, Guid medicamentoId, CargarStockDto datos)
    {
        var usuarioId = User.ObtenerUsuarioId();
        var perfil = await _contexto.BuscarPerfilVisibleAsync(perfilId, usuarioId);
        if (perfil is null)
            return Problem(detail: "No existe ese perfil.", statusCode: StatusCodes.Status404NotFound);

        perfil.VerificarQueEsTitular(usuarioId);

        var medicamento = await _contexto.Medicamentos
            .FirstOrDefaultAsync(m => m.Id == medicamentoId && m.PerfilId == perfilId);
        if (medicamento is null)
            return Problem(detail: "No existe ese medicamento en el perfil.", statusCode: StatusCodes.Status404NotFound);

        // ApiController ya comprobó que Cantidad tenga un valor positivo.
        medicamento.CargarStock(datos.Cantidad!.Value);
        await _contexto.SaveChangesAsync();

        return Ok(MedicamentoDto.Desde(medicamento));
    }

    /// <summary>Da de baja, retira de las cajitas y elimina las tomas futuras sin respuesta definitiva.</summary>
    [HttpDelete("{medicamentoId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Borrar(Guid perfilId, Guid medicamentoId)
    {
        var usuarioId = User.ObtenerUsuarioId();
        var perfil = await _contexto.BuscarPerfilVisibleAsync(perfilId, usuarioId);
        if (perfil is null)
            return Problem(detail: "No existe ese perfil.", statusCode: StatusCodes.Status404NotFound);

        perfil.VerificarQueEsTitular(usuarioId);
        await using var transaccion = await _contexto.Database.BeginTransactionAsync();
        var medicamento = await _contexto.Medicamentos
            .FirstOrDefaultAsync(m => m.Id == medicamentoId && m.PerfilId == perfilId);
        if (medicamento is null)
            return Problem(detail: "No existe ese medicamento en el perfil.", statusCode: StatusCodes.Status404NotFound);

        var casilleros = await _contexto.Casilleros.Include(c => c.Medicamentos)
            .Where(c => c.Medicamentos.Any(m => m.Id == medicamentoId)).ToListAsync();
        foreach (var casillero in casilleros)
            casillero.QuitarMedicamento(medicamento);

        var ahora = DateTime.UtcNow;
        var futuras = await _contexto.Tomas
            .Where(t => t.MedicamentoId == medicamentoId && t.FechaHoraProgramada >= ahora
                && (t.Estado == EstadoToma.Pendiente || t.Estado == EstadoToma.Pospuesta))
            .ToListAsync();
        _contexto.Tomas.RemoveRange(futuras);
        medicamento.DarDeBaja();
        await _contexto.SaveChangesAsync();
        await transaccion.CommitAsync();
        return NoContent();
    }

    [HttpPost]
    public async Task<IActionResult> Crear(Guid perfilId, CrearMedicamentoDto datos)
    {
        var usuarioId = User.ObtenerUsuarioId();
        var perfil = await _contexto.BuscarPerfilVisibleAsync(perfilId, usuarioId);
        if (perfil is null)
            return Problem(detail: "No existe ese perfil.", statusCode: 404);

        perfil.VerificarQueEsTitular(usuarioId);
        var medicamento = datos.Crear(perfilId);
        _contexto.Medicamentos.Add(medicamento);
        await _contexto.SaveChangesAsync();
        return CreatedAtAction(nameof(Ver), new { perfilId, medicamentoId = medicamento.Id }, MedicamentoDto.Desde(medicamento));
    }
}
