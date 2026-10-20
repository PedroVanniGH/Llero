using Llero.App.Modelos;
using Llero.Dominio.Entidades;
using Llero.App.Servicios.Api;

namespace Llero.App.Servicios;

/// <summary>
/// Llama a los endpoints de tomas de Llero.Api. Si no hay conexión al responder, guarda la respuesta en
/// <see cref="ColaDeRespuestas"/> y la manda cuando Android avisa que volvió la red (evento ConnectivityChanged).
/// </summary>
public class ServicioTomas : IServicioTomas
{
    private readonly ClienteApi _api;
    private readonly IServicioAutenticacion _autenticacion;
    private readonly ColaDeRespuestas _cola;

    public event EventHandler? TomasCambiaron;

    public ServicioTomas(ClienteApi api, IServicioAutenticacion autenticacion, ColaDeRespuestas cola)
    {
        _api = api;
        _autenticacion = autenticacion;
        _cola = cola;

        // Es singleton: se suscribe una sola vez y queda escuchando mientras la App esté abierta.
        Connectivity.Current.ConnectivityChanged += AlCambiarLaConexion;
    }

    public async Task<IReadOnlyList<TomaInfo>> ListarAsync(Guid perfilId, DateOnly? desde = null, DateOnly? hasta = null)
    {
        return await _api.GetAsync<List<TomaInfo>>(RutaTomas(perfilId) + FiltroDeFechas.Armar(desde, hasta));
    }

    public Task<RespuestaTomaInfo?> ResponderAsync(Guid perfilId, Guid tomaId, EstadoToma estado)
    {
        return MandarOGuardarAsync(RespuestaPendiente.ParaResponder(perfilId, tomaId, estado, DateTimeOffset.Now));
    }

    public Task<RespuestaTomaInfo?> RegistrarTomaTardiaAsync(Guid perfilId, Guid tomaId, DateTimeOffset horaReal)
    {
        var respuesta = new RespuestaPendiente(perfilId, tomaId, TipoDeRespuesta.TomaTardia, EstadoToma.Tomada, horaReal, DateTimeOffset.Now);
        return MandarOGuardarAsync(respuesta);
    }

    public Task<RespuestaTomaInfo?> CorregirAsync(Guid perfilId, Guid tomaId, EstadoToma estado)
    {
        var respuesta = new RespuestaPendiente(perfilId, tomaId, TipoDeRespuesta.Correccion, estado, null, DateTimeOffset.Now);
        return MandarOGuardarAsync(respuesta);
    }

    public async Task<IReadOnlyList<TomaInfo>> ReacomodarAsync(Guid perfilId, Guid tomaId)
    {
        var movidas = await _api.PostAsync<List<TomaInfo>>($"{RutaTomas(perfilId)}/{tomaId}/reacomodar");
        TomasCambiaron?.Invoke(this, EventArgs.Empty);
        return movidas;
    }

    public async Task<IReadOnlyList<TomaInfo>> VolverAlHorarioAsync(Guid perfilId, Guid medicamentoId, bool confirmado)
    {
        var movidas = await _api.PostAsync<List<TomaInfo>>(
            $"api/perfiles/{perfilId}/medicamentos/{medicamentoId}/volver-al-horario",
            new { confirmado });
        TomasCambiaron?.Invoke(this, EventArgs.Empty);
        return movidas;
    }

    public async Task<int> EnviarPendientesAsync()
    {
        // Se manda en segundo plano (al volver la red o desde una alarma): sin sesión no se llama a la API,
        // porque ClienteApi la daría por vencida y llevaría al usuario a la pantalla de ingreso.
        if (_autenticacion.SesionActual is not { EstaVencida: false })
            return 0;

        int enviadas = await _cola.EnviarPendientesAsync(MandarAsync);
        if (enviadas > 0)
            TomasCambiaron?.Invoke(this, EventArgs.Empty);

        return enviadas;
    }

    // Intenta mandar ya; si no hay conexión (o se puede reintentar más tarde), la guarda en la cola y devuelve null.
    private async Task<RespuestaTomaInfo?> MandarOGuardarAsync(RespuestaPendiente respuesta)
    {
        try
        {
            var resultado = await MandarAsync(respuesta);
            TomasCambiaron?.Invoke(this, EventArgs.Empty);
            return resultado;
        }
        catch (ErrorDeApiException error) when (ColaDeRespuestas.SePuedeReintentar(error))
        {
            await _cola.AgregarAsync(respuesta);
            // Aunque no llegó a la API, la toma ya tiene respuesta: su alarma no tiene que sonar.
            TomasCambiaron?.Invoke(this, EventArgs.Empty);
            return null;
        }
    }

    // Elige el endpoint según el tipo de respuesta. El switch con => devuelve un valor por cada caso.
    private Task<RespuestaTomaInfo> MandarAsync(RespuestaPendiente respuesta)
    {
        var ruta = $"{RutaTomas(respuesta.PerfilId)}/{respuesta.TomaId}";

        return respuesta.Tipo switch
        {
            TipoDeRespuesta.TomaTardia => _api.PostAsync<RespuestaTomaInfo>($"{ruta}/toma-tardia", new { horaReal = respuesta.HoraReal }),
            TipoDeRespuesta.Correccion => _api.PostAsync<RespuestaTomaInfo>($"{ruta}/correccion", new { estado = respuesta.Estado }),
            _ => _api.PostAsync<RespuestaTomaInfo>($"{ruta}/respuesta", new { estado = respuesta.Estado })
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
