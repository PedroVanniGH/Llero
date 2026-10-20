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
