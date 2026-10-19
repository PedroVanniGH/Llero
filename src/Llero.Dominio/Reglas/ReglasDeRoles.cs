using Llero.Dominio.Entidades;
using Llero.Dominio.Excepciones;

namespace Llero.Dominio.Reglas;

/// <summary>
/// Reglas para quitar un rol de una cuenta. Es estática porque no guarda estado, como
/// <see cref="ReglasConfirmacionToma"/>. Agregar un rol no tiene reglas de dominio: lo hace la API en Identity.
/// </summary>
public static class ReglasDeRoles
{
    /// <summary>
    /// Quita los vínculos de la cuenta que dependen del rol. Si hay alguno y el usuario no confirmó,
    /// no toca nada y lanza <see cref="ConfirmacionRequeridaException"/> con los perfiles afectados.
    /// Recibe un <see cref="TipoVinculo"/> y no un rol cualquiera: así es imposible pedir que se quite
    /// el rol Paciente, que todas las cuentas tienen siempre.
    /// </summary>
    /// <param name="perfiles">Los perfiles donde la cuenta está vinculada (los busca la API).</param>
    /// <param name="confirmado">true si el usuario ya aceptó perder esos vínculos.</param>
    /// <returns>Los perfiles de los que se desvinculó, para que la API los guarde.</returns>
    /// <exception cref="DatoInvalidoException">Si falta la cuenta o la lista de perfiles.</exception>
    /// <exception cref="ConfirmacionRequeridaException">Si hay vínculos de ese tipo y no se confirmó.</exception>
    public static IReadOnlyList<Perfil> QuitarRol(
        TipoVinculo rol,
        string usuarioId,
        IReadOnlyCollection<Perfil> perfiles,
        bool confirmado)
    {
        if (string.IsNullOrWhiteSpace(usuarioId))
            throw new DatoInvalidoException("Falta la cuenta a la que se le quita el rol.");

        if (perfiles is null)
            throw new DatoInvalidoException("Falta la lista de perfiles vinculados.");

        // Se filtra acá aunque la API ya mande los vinculados: solo cuentan los vínculos de ese tipo.
        var afectados = perfiles
            .Where(perfil => perfil.Vinculos.Any(v => v.UsuarioId == usuarioId && v.Tipo == rol))
            .ToList();

        // Primero se decide si se puede seguir; recién después se modifica.
        if (afectados.Count > 0 && !confirmado)
            throw new ConfirmacionRequeridaException(rol, afectados.Select(p => p.Nombre).ToList());

        foreach (var perfil in afectados)
        {
            // La persona vinculada se quita a sí misma: es la misma regla de Perfil.Desvincular.
            perfil.Desvincular(solicitanteId: usuarioId, usuarioIdADesvincular: usuarioId);
        }

        return afectados;
    }
}
