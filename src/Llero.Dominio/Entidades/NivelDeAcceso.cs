namespace Llero.Dominio.Entidades;

/// <summary>
/// Qué puede hacer una cuenta en un perfil. No depende de los roles de la cuenta sino de su relación
/// con ese perfil: ser el titular o estar vinculado como cuidador o profesional.
/// </summary>
public enum NivelDeAcceso
{
    /// <summary>No tiene relación con el perfil: no puede ver nada.</summary>
    Ninguno,

    /// <summary>Cuidador: ve el pastillero y el historial, sin modificar nada.</summary>
    Lectura,

    /// <summary>Profesional: además de ver, emite recetas (la única forma en que cambia los tratamientos del paciente).</summary>
    Tratamientos,

    /// <summary>Titular (perfil propio o a cargo): puede hacer todo.</summary>
    Total
}
