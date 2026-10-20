using Llero.App.Modelos;

namespace Llero.App.Servicios;

/// <summary>
/// "Mis perfiles" y los perfiles a cargo. Las reglas (quién puede renombrar o borrar) las aplica la API;
/// si algo no se permite, se lanza Api.ErrorDeApiException con el mensaje para el usuario.
/// </summary>
public interface IServicioPerfiles
{
    /// <summary>El perfil propio, los a cargo y los vinculados, en ese orden. Es la lista del selector.</summary>
    Task<IReadOnlyList<PerfilResumen>> ObtenerMisPerfilesAsync();

    /// <summary>Crea un perfil a cargo (por ejemplo, un hijo sin cuenta).</summary>
    Task<PerfilResumen> CrearACargoAsync(string nombre);

    Task<PerfilResumen> CambiarNombreAsync(Guid perfilId, string nombre);

    /// <summary>Borra un perfil a cargo con todo lo suyo. El perfil propio no se puede borrar.</summary>
    Task BorrarAsync(Guid perfilId);
}
