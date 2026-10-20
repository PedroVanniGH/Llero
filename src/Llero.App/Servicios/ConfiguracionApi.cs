namespace Llero.App.Servicios;

/// <summary>
/// Dirección de la API según cómo se compiló la App. El compilador elige una sola con #if:
/// - Debug (desarrollo): la API corriendo en la PC. Desde el emulador de Android, 10.0.2.2 es el
///   "localhost" de la PC, y 5216 es el puerto del perfil "http" de Llero.Api (launchSettings.json).
///   En un celular real 10.0.2.2 no funciona: hay que usar la IP de la PC en la red local.
/// - Release (la App publicada): la API en Azure App Service.
/// </summary>
public static class ConfiguracionApi
{
#if DEBUG
    public const string UrlBase = "http://10.0.2.2:5216/";
#else
    // Pendiente (Issue #8, PR 4 de infraestructura): reemplazar por la URL real cuando la API esté publicada en Azure.
    // ".invalid" es un dominio reservado que nunca existe: si alguien compila en Release antes de tiempo, falla claro.
    public const string UrlBase = "https://pendiente-url-de-azure.invalid/";
#endif
}
