namespace Llero.App.Tests.Servicios;

public class HttpSimulado : HttpMessageHandler
{
    public int Pedidos { get; private set; }
    public Func<HttpRequestMessage, Task<HttpResponseMessage>> Responder { get; set; } =
        _ => throw new InvalidOperationException("La prueba debe configurar una respuesta HTTP.");

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Pedidos++;
        return Responder(request);
    }
}
