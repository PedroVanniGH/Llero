namespace Llero.App.Servicios.Api;

/// <summary>
/// La API respondió con un error o no se pudo conectar. El mensaje ya está escrito para mostrárselo
/// al usuario (viene de la API o es un mensaje propio). Las clases hijas traen datos extra para casos puntuales.
/// </summary>
public class ErrorDeApiException : Exception
{
    /// <summary>El código HTTP de la respuesta; null si no hubo respuesta (sin conexión).</summary>
    public int? Estado { get; }

    public ErrorDeApiException(string mensaje, int? estado = null, Exception? causa = null)
        : base(mensaje, causa)
    {
        Estado = estado;
    }
}
