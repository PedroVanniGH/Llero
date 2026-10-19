using Llero.Dominio.Entidades;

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

    /// <summary>El rol de Identity que corresponde a un tipo de vínculo (tienen el mismo nombre).</summary>
    public static string DeTipo(TipoVinculo tipo)
    {
        return tipo switch
        {
            TipoVinculo.Cuidador => Cuidador,
            TipoVinculo.Profesional => Profesional,
            _ => throw new ArgumentOutOfRangeException(nameof(tipo))
        };
    }

    /// <summary>
    /// Traduce los roles de la cuenta a los tipos de vínculo que puede aceptar.
    /// Es el dato que el dominio recibe en Perfil.AceptarInvitacion.
    /// </summary>
    public static IReadOnlyCollection<TipoVinculo> TiposHabilitados(IEnumerable<string> roles)
    {
        return Enum.GetValues<TipoVinculo>()
            .Where(tipo => roles.Contains(DeTipo(tipo)))
            .ToList();
    }
}
