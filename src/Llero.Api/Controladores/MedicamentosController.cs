using Llero.Api.Controladores.Dtos;
using Llero.Api.Datos;
using Llero.Api.Seguridad;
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

    public MedicamentosController(ContextoAplicacion contexto) => _contexto = contexto;

    [HttpGet]
    public async Task<IActionResult> Listar(Guid perfilId)
    {
        var perfil = await _contexto.BuscarPerfilVisibleAsync(perfilId, User.ObtenerUsuarioId());
        if (perfil is null)
            return Problem(detail: "No existe ese perfil.", statusCode: 404);

        var medicamentos = await _contexto.Medicamentos.AsNoTracking()
            .Where(m => m.PerfilId == perfilId).OrderBy(m => m.Nombre).ToListAsync();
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
