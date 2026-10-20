using Llero.App.Servicios.Dtos;

namespace Llero.App.Servicios;

/// <summary>
/// Una toma descargada junto con su perfil. La toma de la API no trae el perfil, y hace falta para
/// responderla desde la notificación (la ruta es api/perfiles/{perfilId}/tomas/{tomaId}).
/// </summary>
public record TomaDelPerfil(Guid PerfilId, TomaDto Toma);
