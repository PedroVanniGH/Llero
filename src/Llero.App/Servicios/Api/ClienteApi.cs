using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Llero.App.Servicios.Api;

/// <summary>
/// Puerta de entrada a los endpoints que requieren sesión. Agrega el token a cada pedido, convierte
/// los errores de la API en excepciones con mensajes para el usuario y, si la sesión venció,
/// la cierra y avisa con el evento <see cref="SesionVencida"/>. Los servicios (perfiles, vínculos y
/// más adelante pastilleros) la usan en vez de usar HttpClient directamente.
/// El ingreso y el registro no pasan por acá: ahí un 401 significa "datos incorrectos", no "sesión vencida".
/// </summary>
public class ClienteApi
{
    /// <summary>
    /// Igual que la API: nombres en camelCase y enums como texto ("Cuidador", "Lectura").
    /// Es público para que ServicioAutenticacion use exactamente las mismas opciones.
    /// </summary>
    public static readonly JsonSerializerOptions OpcionesJson = CrearOpcionesJson();

    private readonly HttpClient _http;
    private readonly IServicioAutenticacion _autenticacion;

    /// <summary>
    /// Se dispara cuando la sesión venció (o la API rechazó el token). Quien maneja la navegación
    /// (AppShell) se suscribe y lleva al ingreso: este cliente no sabe nada de pantallas.
    /// </summary>
    public event EventHandler? SesionVencida;

    public ClienteApi(HttpClient http, IServicioAutenticacion autenticacion)
    {
        _http = http;
        _autenticacion = autenticacion;
    }

    public Task<T> GetAsync<T>(string ruta)
    {
        return EnviarAsync<T>(HttpMethod.Get, ruta, cuerpo: null);
    }

    public Task<T> PostAsync<T>(string ruta, object? cuerpo = null)
    {
        return EnviarAsync<T>(HttpMethod.Post, ruta, cuerpo);
    }

    public Task<T> PutAsync<T>(string ruta, object cuerpo)
    {
        return EnviarAsync<T>(HttpMethod.Put, ruta, cuerpo);
    }

    public Task<T> DeleteAsync<T>(string ruta)
    {
        return EnviarAsync<T>(HttpMethod.Delete, ruta, cuerpo: null);
    }

    /// <summary>Para endpoints que no devuelven nada (204 No Content).</summary>
    public async Task DeleteAsync(string ruta)
    {
        using var respuesta = await EnviarYVerificarAsync(HttpMethod.Delete, ruta, cuerpo: null);
    }

    private async Task<T> EnviarAsync<T>(HttpMethod metodo, string ruta, object? cuerpo)
    {
        using var respuesta = await EnviarYVerificarAsync(metodo, ruta, cuerpo);

        return await respuesta.Content.ReadFromJsonAsync<T>(OpcionesJson)
            ?? throw new ErrorDeApiException("El servidor respondió algo inesperado. Probá de nuevo en unos minutos.");
    }

    // Arma el pedido con el token, lo manda y, si la respuesta no es exitosa, lanza la excepción que corresponde.
    private async Task<HttpResponseMessage> EnviarYVerificarAsync(HttpMethod metodo, string ruta, object? cuerpo)
    {
        var sesion = _autenticacion.SesionActual;

        // Sin sesión o con el token vencido, la API respondería 401: no vale la pena llamarla.
        if (sesion is null || sesion.EstaVencida)
            throw TerminarSesion();

        using var pedido = new HttpRequestMessage(metodo, ruta);
        pedido.Headers.Authorization = new AuthenticationHeaderValue("Bearer", sesion.Token);
        if (cuerpo is not null)
            pedido.Content = JsonContent.Create(cuerpo, options: OpcionesJson);

        HttpResponseMessage respuesta;
        try
        {
            respuesta = await _http.SendAsync(pedido);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            // HttpRequestException: no hay red o la API no responde. TaskCanceledException: se agotó el tiempo.
            throw new ErrorDeApiException(LectorDeErrores.MensajeSinConexion, causa: ex);
        }

        if (respuesta.IsSuccessStatusCode)
            return respuesta;

        using (respuesta)
        {
            if (respuesta.StatusCode == HttpStatusCode.Unauthorized)
                throw TerminarSesion();

            throw await LectorDeErrores.CrearExcepcionAsync(respuesta);
        }
    }

    // Cierra la sesión guardada y avisa a quien esté suscripto. Devuelve la excepción para que el que llama la lance.
    private SesionVencidaException TerminarSesion()
    {
        _autenticacion.CerrarSesion();
        SesionVencida?.Invoke(this, EventArgs.Empty);
        return new SesionVencidaException();
    }

    private static JsonSerializerOptions CrearOpcionesJson()
    {
        var opciones = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        opciones.Converters.Add(new JsonStringEnumConverter());
        return opciones;
    }
}
