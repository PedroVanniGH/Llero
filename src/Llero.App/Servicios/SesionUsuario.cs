namespace Llero.App.Servicios;

/// <summary>
/// Datos de la sesión iniciada. Tiene los mismos campos que TokenRespuestaDto de la API,
/// así se puede leer directamente la respuesta de /ingresar y /registrar.
/// </summary>
/// <param name="Expira">Fecha y hora (UTC) en que vence el token.</param>
public record SesionUsuario(string Token, DateTime Expira, string Email, string Nombre)
{
    public bool EstaVencida => Expira <= DateTime.UtcNow;
}
