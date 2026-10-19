using Llero.Api.Controladores.Dtos;
using Llero.Api.Datos;
using Llero.Api.Seguridad;
using Llero.Dominio.Entidades;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Llero.Api.Controladores;

/// <summary>
/// Códigos de invitación y vínculos. La API reúne los datos (quién pide, sus roles, la hora) y el dominio
/// aplica las reglas: titular para invitar, rol requerido, duplicados, vencimiento y quién puede desvincular.
/// </summary>
[ApiController]
[Authorize]
public class VinculosController : ControllerBase
{
    // Cuántas veces se reintenta si el texto generado al azar ya existe (en la práctica, nunca pasa).
    private const int IntentosParaTextoUnico = 5;

    private readonly ContextoAplicacion _contexto;
    private readonly UserManager<UsuarioAplicacion> _usuarios;

    public VinculosController(ContextoAplicacion contexto, UserManager<UsuarioAplicacion> usuarios)
    {
        _contexto = contexto;
        _usuarios = usuarios;
    }

    /// <summary>Genera un código para compartir. Solo el titular del perfil (lo controla el dominio).</summary>
    [HttpPost("api/perfiles/{perfilId:guid}/codigos")]
    [ProducesResponseType<CodigoInvitacionDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GenerarCodigo(Guid perfilId, GenerarCodigoDto datos)
    {
        var usuarioId = User.ObtenerUsuarioId();
        var perfil = await _contexto.BuscarPerfilVisibleAsync(perfilId, usuarioId);
        if (perfil is null)
            return PerfilNoEncontrado();

        var ahora = DateTime.UtcNow;
        var codigo = perfil.GenerarCodigo(usuarioId, datos.Tipo, ahora);

        // El texto tiene índice único: si por casualidad ya existe, se genera otro.
        for (var intento = 1; await _contexto.CodigosInvitacion.AnyAsync(c => c.Texto == codigo.Texto); intento++)
        {
            if (intento == IntentosParaTextoUnico)
                throw new InvalidOperationException("No se pudo generar un código de invitación único.");

            codigo = perfil.GenerarCodigo(usuarioId, datos.Tipo, ahora);
        }

        // Limpieza: los códigos vencidos de este perfil ya no sirven, así la tabla queda chica.
        var limiteDeVigencia = ahora.AddHours(-CodigoInvitacion.HorasDeVigencia);
        await _contexto.CodigosInvitacion
            .Where(c => c.PerfilId == perfilId && c.FechaHoraCreacion <= limiteDeVigencia)
            .ExecuteDeleteAsync();

        _contexto.CodigosInvitacion.Add(codigo);
        await _contexto.SaveChangesAsync();

        return StatusCode(StatusCodes.Status201Created, CodigoInvitacionDto.Desde(codigo));
    }

    /// <summary>
    /// Acepta un código. Los roles de la cuenta se leen de Identity y se le pasan al dominio,
    /// que decide si alcanza. Si se acepta, el código se borra (el vínculo ya guarda la fecha).
    /// </summary>
    [HttpPost("api/vinculos/aceptar")]
    [ProducesResponseType<PerfilDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AceptarInvitacion(AceptarInvitacionDto datos)
    {
        var usuarioId = User.ObtenerUsuarioId();
        var texto = CodigoInvitacion.Normalizar(datos.Codigo);

        var codigo = await _contexto.CodigosInvitacion.FirstOrDefaultAsync(c => c.Texto == texto);
        if (codigo is null)
        {
            return Problem(
                detail: "Ese código no existe o ya se usó. Pedile a la persona que te invitó que genere uno nuevo.",
                statusCode: StatusCodes.Status404NotFound);
        }

        // El código existe, así que su perfil también (se borran juntos).
        var perfil = (await _contexto.BuscarPerfilAsync(codigo.PerfilId))!;

        var usuario = await _usuarios.FindByIdAsync(usuarioId)
            ?? throw new InvalidOperationException("La cuenta del token no existe.");
        var tiposHabilitados = NombresDeRoles.TiposHabilitados(await _usuarios.GetRolesAsync(usuario));

        perfil.AceptarInvitacion(codigo, usuarioId, tiposHabilitados, DateTime.UtcNow);

        _contexto.CodigosInvitacion.Remove(codigo);
        await _contexto.SaveChangesAsync();

        return Ok(PerfilDto.Desde(perfil, usuarioId));
    }

    /// <summary>Quiénes están vinculados a un perfil. Solo el titular (lo controla el dominio).</summary>
    [HttpGet("api/perfiles/{perfilId:guid}/vinculos")]
    [ProducesResponseType<IReadOnlyList<VinculoDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ListarVinculos(Guid perfilId)
    {
        var usuarioId = User.ObtenerUsuarioId();
        var perfil = await _contexto.BuscarPerfilVisibleAsync(perfilId, usuarioId);
        if (perfil is null)
            return PerfilNoEncontrado();

        perfil.VerificarQueEsTitular(usuarioId);

        var ids = perfil.Vinculos.Select(v => v.UsuarioId).ToList();

        // El nombre de cada persona está en su perfil propio; el email, en su cuenta.
        var nombres = await _contexto.Perfiles
            .Where(p => ids.Contains(p.TitularUsuarioId) && !p.EsACargo)
            .ToDictionaryAsync(p => p.TitularUsuarioId, p => p.Nombre);
        var emails = await _contexto.Users
            .Where(u => ids.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.Email ?? string.Empty);

        var respuesta = perfil.Vinculos
            .Select(v => new VinculoDto(
                v.UsuarioId,
                nombres.GetValueOrDefault(v.UsuarioId, string.Empty),
                emails.GetValueOrDefault(v.UsuarioId, string.Empty),
                v.Tipo,
                v.FechaHoraCreacion))
            .OrderBy(v => v.Nombre)
            .ToList();

        return Ok(respuesta);
    }

    /// <summary>
    /// Quita un vínculo. Lo puede pedir el titular (quita a cualquiera) o la propia persona vinculada
    /// (se quita a sí misma): lo controla el dominio.
    /// </summary>
    [HttpDelete("api/perfiles/{perfilId:guid}/vinculos/{usuarioIdADesvincular}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Desvincular(Guid perfilId, string usuarioIdADesvincular)
    {
        var usuarioId = User.ObtenerUsuarioId();
        var perfil = await _contexto.BuscarPerfilVisibleAsync(perfilId, usuarioId);
        if (perfil is null)
            return PerfilNoEncontrado();

        perfil.Desvincular(usuarioId, usuarioIdADesvincular);
        await _contexto.SaveChangesAsync();

        return NoContent();
    }

    private ObjectResult PerfilNoEncontrado()
    {
        return Problem(detail: "No existe ese perfil.", statusCode: StatusCodes.Status404NotFound);
    }
}
