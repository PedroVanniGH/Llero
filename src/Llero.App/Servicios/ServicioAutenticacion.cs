using System.Net.Http.Json;
using System.Text.Json;

namespace Llero.App.Servicios;

/// <summary>
/// Llama a /api/autenticacion de Llero.Api y guarda la sesión en SecureStorage
/// (almacenamiento cifrado de Android), así el usuario no tiene que volver a ingresar
/// cada vez que abre la app.
/// </summary>
public class ServicioAutenticacion : IServicioAutenticacion
{
    private const string ClaveSesion = "sesion";

    // JsonSerializerDefaults.Web: nombres en camelCase, igual que la API.
    private static readonly JsonSerializerOptions OpcionesJson = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _http;

    public SesionUsuario? SesionActual { get; private set; }

    public ServicioAutenticacion(HttpClient http)
    {
        _http = http;
    }

    public Task<SesionUsuario> IngresarAsync(string email, string contrasena)
    {
        return EnviarAsync("api/autenticacion/ingresar", new { email, contrasena });
    }

    public Task<SesionUsuario> RegistrarAsync(string nombreCompleto, string email, string contrasena)
    {
        return EnviarAsync("api/autenticacion/registrar", new { nombreCompleto, email, contrasena });
    }

    public async Task<SesionUsuario?> RecuperarSesionAsync()
    {
        var json = await SecureStorage.Default.GetAsync(ClaveSesion);
        if (json is null)
            return null;

        var sesion = JsonSerializer.Deserialize<SesionUsuario>(json, OpcionesJson);

        // Con el token vencido la API respondería 401: se pide el login de nuevo.
        if (sesion is null || sesion.EstaVencida)
        {
            CerrarSesion();
            return null;
        }

        SesionActual = sesion;
        return sesion;
    }

    public void CerrarSesion()
    {
        SecureStorage.Default.Remove(ClaveSesion);
        SesionActual = null;
    }

    // Manda los datos, y si la API acepta, guarda la sesión. Si no, lanza AutenticacionException
    // con el mensaje que mandó la API (que ya está escrito para el usuario).
    private async Task<SesionUsuario> EnviarAsync(string ruta, object datos)
    {
        HttpResponseMessage respuesta;
        try
        {
            respuesta = await _http.PostAsJsonAsync(ruta, datos, OpcionesJson);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            // HttpRequestException: no hay red o la API no responde.
            // TaskCanceledException: se agotó el tiempo de espera.
            throw new AutenticacionException("No pudimos conectarnos con el servidor. Revisá tu conexión a internet y probá de nuevo.", ex);
        }

        if (!respuesta.IsSuccessStatusCode)
            throw new AutenticacionException(await LeerMensajeDeErrorAsync(respuesta));

        var sesion = await respuesta.Content.ReadFromJsonAsync<SesionUsuario>(OpcionesJson)
            ?? throw new AutenticacionException("El servidor respondió algo inesperado. Probá de nuevo en unos minutos.");

        await SecureStorage.Default.SetAsync(ClaveSesion, JsonSerializer.Serialize(sesion, OpcionesJson));
        SesionActual = sesion;
        return sesion;
    }

    // La API responde los errores con ProblemDetails: un 401 trae el mensaje en "detail" y un 400
    // de validación trae la lista en "errors". Nunca se muestran detalles internos del servidor.
    private static async Task<string> LeerMensajeDeErrorAsync(HttpResponseMessage respuesta)
    {
        const string MensajeGenerico = "No pudimos completar la operación. Probá de nuevo en unos minutos.";

        try
        {
            using var documento = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
            var raiz = documento.RootElement;

            if (raiz.TryGetProperty("errors", out var errores) && errores.ValueKind == JsonValueKind.Object)
            {
                var mensajes = errores.EnumerateObject()
                    .SelectMany(campo => campo.Value.EnumerateArray())
                    .Select(mensaje => mensaje.GetString())
                    .Where(mensaje => !string.IsNullOrWhiteSpace(mensaje));

                var unidos = string.Join("\n", mensajes);
                if (unidos.Length > 0)
                    return unidos;
            }

            if (raiz.TryGetProperty("detail", out var detalle) && detalle.GetString() is { Length: > 0 } texto)
                return texto;
        }
        catch (JsonException)
        {
            // La respuesta no era JSON (por ejemplo, una página de error del hosting).
        }

        return MensajeGenerico;
    }
}
