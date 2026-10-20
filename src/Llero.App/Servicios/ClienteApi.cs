using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Llero.App.Servicios;

/// <summary>
/// Hace los pedidos autenticados a la API: agrega el token de la sesión, manda y lee JSON con las mismas
/// convenciones que la API (camelCase y enums como texto) y convierte los fallos en dos excepciones:
/// <see cref="SinConexionException"/> (no llegó) y <see cref="ErrorDeApiException"/> (llegó y se rechazó).
/// Los métodos son genéricos: el tipo T dice qué se espera recibir, así cada servicio no repite este código.
/// </summary>
public class ClienteApi
{
    /// <summary>Opciones de JSON compartidas (también las usa la cola para guardar en el teléfono).</summary>
    public static readonly JsonSerializerOptions OpcionesJson = CrearOpcionesJson();

    private readonly HttpClient _http;
    private readonly IServicioAutenticacion _autenticacion;

    public ClienteApi(HttpClient http, IServicioAutenticacion autenticacion)
    {
        _http = http;
        _autenticacion = autenticacion;
    }

    /// <summary>true si hay una sesión iniciada (si no, cualquier pedido daría 401).</summary>
    public bool HaySesion => _autenticacion.SesionActual is { EstaVencida: false };

    /// <exception cref="SinConexionException">Si no se pudo hablar con la API.</exception>
    /// <exception cref="ErrorDeApiException">Si la API rechazó el pedido.</exception>
    public Task<T> GetAsync<T>(string ruta) => EnviarAsync<T>(HttpMethod.Get, ruta, cuerpo: null);

    /// <inheritdoc cref="GetAsync{T}"/>
    public Task<T> PostAsync<T>(string ruta, object? cuerpo = null) => EnviarAsync<T>(HttpMethod.Post, ruta, cuerpo);

    /// <inheritdoc cref="GetAsync{T}"/>
    public Task<T> PutAsync<T>(string ruta, object cuerpo) => EnviarAsync<T>(HttpMethod.Put, ruta, cuerpo);

    private async Task<T> EnviarAsync<T>(HttpMethod metodo, string ruta, object? cuerpo)
    {
        var sesion = _autenticacion.SesionActual;
        if (sesion is null || sesion.EstaVencida)
            throw new ErrorDeApiException("Tu sesión terminó. Ingresá de nuevo.", 401);

        // using: el pedido y la respuesta liberan sus recursos al terminar el método.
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
            // HttpRequestException: no hay red o la API no responde. TaskCanceledException: tiempo agotado.
            throw new SinConexionException(ex);
        }

        using (respuesta)
        {
            if (!respuesta.IsSuccessStatusCode)
                throw new ErrorDeApiException(await LectorDeErrores.LeerMensajeAsync(respuesta), (int)respuesta.StatusCode);

            return await respuesta.Content.ReadFromJsonAsync<T>(OpcionesJson)
                ?? throw new ErrorDeApiException(LectorDeErrores.MensajeGenerico, (int)respuesta.StatusCode);
        }
    }

    // JsonSerializerDefaults.Web: nombres en camelCase, igual que la API. Los enums viajan como texto ("Tomada").
    private static JsonSerializerOptions CrearOpcionesJson()
    {
        var opciones = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        opciones.Converters.Add(new JsonStringEnumConverter());
        return opciones;
    }
}
