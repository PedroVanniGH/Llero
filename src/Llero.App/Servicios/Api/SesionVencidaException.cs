namespace Llero.App.Servicios.Api;

/// <summary>
/// El token venció o la API lo rechazó (401). Cuando se lanza, ClienteApi ya cerró la sesión
/// y avisó con el evento SesionVencida para que la App vuelva al ingreso.
/// </summary>
public class SesionVencidaException : ErrorDeApiException
{
    public SesionVencidaException()
        : base("Tu sesión venció. Ingresá de nuevo.", 401)
    {
    }
}
