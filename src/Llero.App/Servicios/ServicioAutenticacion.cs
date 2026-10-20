using System.Net.Http.Json;
using System.Text.Json;
using Llero.App.Servicios.Api;
using Llero.Dominio.Entidades;

namespace Llero.App.Servicios;

/// <summary>
/// Llama a /api/autenticacion de Llero.Api y guarda la sesión en SecureStorage
/// (almacenamiento cifrado de Android), así el usuario no tiene que volver a ingresar
/// cada vez que abre la app.
/// </summary>
public class ServicioAutenticacion : IServicioAutenticacion
{
    private const string ClaveSesion = "sesion";

    // Las mismas opciones que ClienteApi: camelCase y enums como texto, igual que la API.
    private static readonly JsonSerializerOptions OpcionesJson = ClienteApi.OpcionesJson;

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

    public Task<SesionUsuario> RegistrarAsync(
        string nombreCompleto,
        string email,
        string contrasena,
        IReadOnlyList<TipoVinculo>? rolesAdicionales = null)
    {
        return EnviarAsync("api/autenticacion/registrar", new { nombreCompleto, email, contrasena, rolesAdicionales });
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
            throw new AutenticacionException(LectorDeErrores.MensajeSinConexion, ex);
        }

        // El mensaje lo arma LectorDeErrores, el mismo que usa ClienteApi para el resto de la API.
        if (!respuesta.IsSuccessStatusCode)
            throw new AutenticacionException((await LectorDeErrores.CrearExcepcionAsync(respuesta)).Message);

        var sesion = await respuesta.Content.ReadFromJsonAsync<SesionUsuario>(OpcionesJson)
            ?? throw new AutenticacionException("El servidor respondió algo inesperado. Probá de nuevo en unos minutos.");

        await SecureStorage.Default.SetAsync(ClaveSesion, JsonSerializer.Serialize(sesion, OpcionesJson));
        SesionActual = sesion;
        return sesion;
    }
}
