using Llero.App.Servicios.Dtos;
using Llero.Dominio.Entidades;

namespace Llero.App.Servicios;

/// <summary>
/// Llama a los endpoints de tomas de Llero.Api. Si no hay conexión al responder, guarda la respuesta en
/// <see cref="ColaDeRespuestas"/> y la manda cuando Android avisa que volvió la red (evento ConnectivityChanged).
/// </summary>
public class ServicioTomas : IServicioTomas
{
    private readonly ClienteApi _api;
    private readonly ColaDeRespuestas _cola;

    public event EventHandler? TomasCambiaron;

    public ServicioTomas(ClienteApi api, ColaDeRespuestas cola)
    {
        _api = api;
        _cola = cola;

        // Es singleton: se suscribe una sola vez y queda escuchando mientras la App esté abierta.
        Connectivity.Current.ConnectivityChanged += AlCambiarLaConexion;
    }

    public async Task<IReadOnlyList<TomaDto>> ListarAsync(Guid perfilId, DateOnly? desde = null, DateOnly? hasta = null)
    {
        return await _api.GetAsync<List<TomaDto>>(RutaTomas(perfilId) + FiltroDeFechas.Armar(desde, hasta));
    }

    public Task<RespuestaTomaDto?> ResponderAsync(Guid perfilId, Guid tomaId, EstadoToma estado)
    {
        return MandarOGuardarAsync(RespuestaPendiente.ParaResponder(perfilId, tomaId, estado, DateTimeOffset.Now));
    }

    public Task<RespuestaTomaDto?> RegistrarTomaTardiaAsync(Guid perfilId, Guid tomaId, DateTimeOffset horaReal)
    {
        var respuesta = new RespuestaPendiente(perfilId, tomaId, TipoDeRespuesta.TomaTardia, EstadoToma.Tomada, horaReal, DateTimeOffset.Now);
        return MandarOGuardarAsync(respuesta);
    }

    public Task<RespuestaTomaDto?> CorregirAsync(Guid perfilId, Guid tomaId, EstadoToma estado)
    {
        var respuesta = new RespuestaPendiente(perfilId, tomaId, TipoDeRespuesta.Correccion, estado, null, DateTimeOffset.Now);
        return MandarOGuardarAsync(respuesta);
    }

    public async Task<IReadOnlyList<TomaDto>> ReacomodarAsync(Guid perfilId, Guid tomaId)
    {
        var movidas = await _api.PostAsync<List<TomaDto>>($"{RutaTomas(perfilId)}/{tomaId}/reacomodar");
        TomasCambiaron?.Invoke(this, EventArgs.Empty);
        return movidas;
    }

    public async Task<IReadOnlyList<TomaDto>> VolverAlHorarioAsync(Guid perfilId, Guid medicamentoId, bool confirmado)
    {
        var movidas = await _api.PostAsync<List<TomaDto>>(
            $"api/perfiles/{perfilId}/medicamentos/{medicamentoId}/volver-al-horario",
            new { confirmado });
        TomasCambiaron?.Invoke(this, EventArgs.Empty);
        return movidas;
    }

    public async Task<int> EnviarPendientesAsync()
    {
        if (!_api.HaySesion)
            return 0;

        int enviadas = await _cola.EnviarPendientesAsync(MandarAsync);
        if (enviadas > 0)
            TomasCambiaron?.Invoke(this, EventArgs.Empty);

        return enviadas;
    }

    // Intenta mandar ya; si no hay conexión, la guarda en la cola y devuelve null.
    private async Task<RespuestaTomaDto?> MandarOGuardarAsync(RespuestaPendiente respuesta)
    {
        try
        {
            var resultado = await MandarAsync(respuesta);
            TomasCambiaron?.Invoke(this, EventArgs.Empty);
            return resultado;
        }
        catch (SinConexionException)
        {
            await _cola.AgregarAsync(respuesta);
            return null;
        }
    }

    // Elige el endpoint según el tipo de respuesta. El switch con => devuelve un valor por cada caso.
    private Task<RespuestaTomaDto> MandarAsync(RespuestaPendiente respuesta)
    {
        var ruta = $"{RutaTomas(respuesta.PerfilId)}/{respuesta.TomaId}";

        return respuesta.Tipo switch
        {
            TipoDeRespuesta.TomaTardia => _api.PostAsync<RespuestaTomaDto>($"{ruta}/toma-tardia", new { horaReal = respuesta.HoraReal }),
            TipoDeRespuesta.Correccion => _api.PostAsync<RespuestaTomaDto>($"{ruta}/correccion", new { estado = respuesta.Estado }),
            _ => _api.PostAsync<RespuestaTomaDto>($"{ruta}/respuesta", new { estado = respuesta.Estado })
        };
    }

    // async void solo se usa en manejadores de eventos: nadie puede esperar al evento.
    // Por eso atrapa todo: una excepción sin atrapar acá cerraría la App.
    private async void AlCambiarLaConexion(object? sender, ConnectivityChangedEventArgs e)
    {
        if (e.NetworkAccess != NetworkAccess.Internet)
            return;

        try
        {
            await EnviarPendientesAsync();
        }
        catch (Exception)
        {
            // Lo que no se pudo mandar sigue en la cola para la próxima vez.
        }
    }

    private static string RutaTomas(Guid perfilId) => $"api/perfiles/{perfilId}/tomas";
}
