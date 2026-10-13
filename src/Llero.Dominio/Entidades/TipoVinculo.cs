namespace Llero.Dominio.Entidades;

/// <summary>
/// Con qué rol entra la persona que acepta una invitación.
/// El cuidador solo puede leer; el profesional además carga y modifica tratamientos.
/// </summary>
public enum TipoVinculo
{
    Cuidador,
    Profesional
}
