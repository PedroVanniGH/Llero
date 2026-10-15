namespace Llero.App.Servicios;

/// <summary>
/// Dirección de la API. Desde el emulador de Android, 10.0.2.2 es el "localhost" de la PC,
/// y 5216 es el puerto del perfil "http" de Llero.Api (Properties/launchSettings.json).
/// </summary>
public static class ConfiguracionApi
{
    // Pendiente (Tema 2, Issue #8): poner la URL de Azure cuando la API esté publicada.
    public const string UrlBase = "http://10.0.2.2:5216/";
}
