namespace Llero.App.Servicios;

/// <summary>
/// La API recibió el pedido y lo rechazó (por ejemplo, 400 por un dato inválido o 409 porque la toma
/// ya cambió de estado). El mensaje viene de la API y ya está escrito para el usuario.
/// </summary>
public class ErrorDeApiException : Exception
{
    /// <summary>Código HTTP de la respuesta (400, 401, 403, 404, 409, 500...).</summary>
    public int CodigoHttp { get; }

    /// <summary>
    /// true si reintentar más tarde podría funcionar: sesión vencida (401) o error del servidor (5xx).
    /// Un 4xx distinto de 401 no se arregla reintentando: la cola lo descarta.
    /// </summary>
    public bool EsTransitorio => CodigoHttp == 401 || CodigoHttp >= 500;

    public ErrorDeApiException(string mensaje, int codigoHttp) : base(mensaje)
    {
        CodigoHttp = codigoHttp;
    }
}
