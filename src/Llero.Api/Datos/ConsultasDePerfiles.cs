using Llero.Dominio.Entidades;
using Microsoft.EntityFrameworkCore;

namespace Llero.Api.Datos;

/// <summary>
/// Consultas de perfiles que usan varios controladores. Son métodos de extensión del contexto,
/// así cada consulta está escrita una sola vez. Siempre traen los vínculos, porque las reglas
/// del dominio (AccesoDe, AceptarInvitacion, Desvincular) los necesitan.
/// </summary>
public static class ConsultasDePerfiles
{
    /// <summary>El perfil con sus vínculos, o null si no existe.</summary>
    public static Task<Perfil?> BuscarPerfilAsync(this ContextoAplicacion contexto, Guid perfilId)
    {
        return contexto.Perfiles
            .Include(perfil => perfil.Vinculos)
            .FirstOrDefaultAsync(perfil => perfil.Id == perfilId);
    }

    /// <summary>
    /// El perfil solo si la cuenta tiene alguna relación con él (titular o vinculada); si no, null.
    /// Un perfil ajeno se trata como inexistente: así nadie puede averiguar qué Ids existen probando.
    /// </summary>
    public static async Task<Perfil?> BuscarPerfilVisibleAsync(this ContextoAplicacion contexto, Guid perfilId, string usuarioId)
    {
        var perfil = await contexto.BuscarPerfilAsync(perfilId);

        return perfil is null || perfil.AccesoDe(usuarioId) == NivelDeAcceso.Ninguno ? null : perfil;
    }

    /// <summary>"Mis perfiles": los que la cuenta administra (propio y a cargo) y aquellos a los que está vinculada.</summary>
    public static Task<List<Perfil>> PerfilesDeLaCuentaAsync(this ContextoAplicacion contexto, string usuarioId)
    {
        return contexto.Perfiles
            .Include(perfil => perfil.Vinculos)
            .Where(perfil => perfil.TitularUsuarioId == usuarioId
                || perfil.Vinculos.Any(vinculo => vinculo.UsuarioId == usuarioId))
            .ToListAsync();
    }

    /// <summary>Solo los perfiles ajenos a los que la cuenta está vinculada (para quitar un rol).</summary>
    public static Task<List<Perfil>> PerfilesVinculadosAsync(this ContextoAplicacion contexto, string usuarioId)
    {
        return contexto.Perfiles
            .Include(perfil => perfil.Vinculos)
            .Where(perfil => perfil.Vinculos.Any(vinculo => vinculo.UsuarioId == usuarioId))
            .ToListAsync();
    }
}
