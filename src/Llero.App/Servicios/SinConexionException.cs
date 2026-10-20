namespace Llero.App.Servicios;

/// <summary>
/// No se pudo hablar con la API: no hay red, el servidor no responde o se agotó el tiempo.
/// Es distinta de <see cref="ErrorDeApiException"/>: acá el pedido nunca llegó, así que se puede
/// guardar en la cola y reintentar después.
/// </summary>
public class SinConexionException : Exception
{
    public SinConexionException(Exception causa)
        : base("No pudimos conectarnos con el servidor. Revisá tu conexión a internet y probá de nuevo.", causa)
    {
    }
}
