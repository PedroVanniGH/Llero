using System.Data;
using Llero.Api.Controladores.Dtos;
using Llero.Api.Datos;
using Llero.Api.Seguridad;
using Llero.Api.Servicios;
using Llero.Dominio.Entidades;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Llero.Api.Controladores;

[ApiController]
[Authorize]
[Route("api/perfiles/{perfilId:guid}/plantillas")]
public class PlantillasController(ContextoAplicacion contexto, ActualizadorTratamientos actualizador) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Listar(Guid perfilId)
    {
        if (await contexto.BuscarPerfilVisibleAsync(perfilId, User.ObtenerUsuarioId()) is null)
            return NoEncontrado();
        var plantillas = await contexto.PlantillasPastilleros.AsNoTracking()
            .Where(p => p.PerfilId == perfilId).OrderBy(p => p.Nombre).ToListAsync();
        return Ok(plantillas.Select(PlantillaPastilleroDto.Desde).ToList());
    }

    [HttpPost]
    public async Task<IActionResult> Guardar(Guid perfilId, GuardarPlantillaDto datos)
    {
        var usuario = User.ObtenerUsuarioId();
        var perfil = await contexto.BuscarPerfilVisibleAsync(perfilId, usuario);
        if (perfil is null) return NoEncontrado();
        perfil.VerificarQueEsTitular(usuario);
        await using var transaccion = await contexto.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var pastillero = await BuscarPastillero(perfilId, datos.PastilleroId);
        if (pastillero is null) return NoEncontrado();
        var plantilla = new PlantillaPastillero(datos.Nombre, pastillero);
        contexto.PlantillasPastilleros.Add(plantilla);
        await contexto.SaveChangesAsync();
        await transaccion.CommitAsync();
        return StatusCode(StatusCodes.Status201Created, PlantillaPastilleroDto.Desde(plantilla));
    }

    [HttpPost("{plantillaId:guid}/aplicar")]
    public async Task<IActionResult> Aplicar(Guid perfilId, Guid plantillaId, AplicarPlantillaDto datos)
    {
        var usuario = User.ObtenerUsuarioId();
        var perfil = await contexto.BuscarPerfilVisibleAsync(perfilId, usuario);
        if (perfil is null) return NoEncontrado();
        perfil.VerificarQueEsTitular(usuario);
        await using var transaccion = await contexto.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var plantilla = await contexto.PlantillasPastilleros.FirstOrDefaultAsync(p => p.Id == plantillaId && p.PerfilId == perfilId);
        var pastillero = await BuscarPastillero(perfilId, datos.PastilleroId);
        if (plantilla is null || pastillero is null) return NoEncontrado();
        var ids = plantilla.Colocaciones.Select(c => c.MedicamentoId).Distinct().ToArray();
        var medicamentos = await contexto.Medicamentos.Where(m => m.PerfilId == perfilId && ids.Contains(m.Id)).ToListAsync();
        plantilla.AplicarEn(pastillero, medicamentos);
        await actualizador.ActualizarAsync(perfilId, DateTime.UtcNow);
        await transaccion.CommitAsync();
        return Ok(PastilleroDto.Desde(pastillero));
    }

    private Task<Pastillero?> BuscarPastillero(Guid perfilId, Guid id) => contexto.Pastilleros
        .Include(p => p.Momentos).Include(p => p.Casilleros).ThenInclude(c => c.Medicamentos)
        .FirstOrDefaultAsync(p => p.PerfilId == perfilId && p.Id == id);

    private ObjectResult NoEncontrado() => Problem(detail: "No existe ese recurso en el perfil.", statusCode: 404);
}
