namespace Llero.Api.Datos;

/// <summary>
/// Nombres de los roles de Identity, en un solo lugar para no escribirlos a mano en cada uso.
/// Paciente lo tienen todas las cuentas; Cuidador y Profesional se agregan o se quitan.
/// </summary>
public static class NombresDeRoles
{
    public const string Paciente = "Paciente";
    public const string Cuidador = "Cuidador";
    public const string Profesional = "Profesional";
}
