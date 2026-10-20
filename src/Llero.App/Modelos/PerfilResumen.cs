using Llero.Dominio.Entidades;

namespace Llero.App.Modelos;

/// <summary>
/// Un perfil de "mis perfiles", como lo devuelve GET /api/perfiles. Es lo que necesita el selector:
/// <see cref="Acceso"/> dice qué botones mostrar y <see cref="Vinculo"/> cómo rotularlo ("lo cuido").
/// </summary>
/// <param name="Vinculo">Cómo está vinculada la cuenta a este perfil; null si es su titular.</param>
public record PerfilResumen(Guid Id, string Nombre, bool EsACargo, NivelDeAcceso Acceso, TipoVinculo? Vinculo)
{
    /// <summary>true si es el perfil de la propia cuenta (ni a cargo ni de otra persona).</summary>
    public bool EsPropio => !EsACargo && Vinculo is null;

    /// <summary>true si solo se puede mirar (cuidador): la pantalla oculta los botones de edición.</summary>
    public bool EsSoloLectura => Acceso == NivelDeAcceso.Lectura;
}
