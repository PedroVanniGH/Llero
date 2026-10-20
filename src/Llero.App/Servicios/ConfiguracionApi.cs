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
    // Azure App Service (plan F1, Brazil South). Es el "Dominio predeterminado" que muestra Azure en Información general.
    public const string UrlBase = "https://llero-api-ddc8hhgzfneqgkbz.brazilsouth-01.azurewebsites.net/";
#endif
}
