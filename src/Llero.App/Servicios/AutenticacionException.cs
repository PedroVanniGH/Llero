namespace Llero.App.Servicios;

/// <summary>
/// No se pudo ingresar o crear la cuenta. El mensaje ya está escrito para mostrárselo al usuario
/// (viene de la API o es un mensaje propio si no hubo conexión).
/// </summary>
public class AutenticacionException : Exception
{
    public AutenticacionException(string mensaje) : base(mensaje)
    {
    }

    public AutenticacionException(string mensaje, Exception causa) : base(mensaje, causa)
    {
    }
}
