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

    /// <summary>
    /// Solo el titular (perfil propio o a cargo) edita el pastillero y los medicamentos. El cuidador y el
    /// profesional solo los miran: la pantalla oculta esos botones.
    /// </summary>
    public bool PuedeEditarPastillero => Acceso == NivelDeAcceso.Total;

    /// <summary>Solo un profesional vinculado emite recetas para este perfil (la API también lo controla).</summary>
    public bool PuedeEmitirRecetas => Acceso == NivelDeAcceso.Tratamientos;
}
