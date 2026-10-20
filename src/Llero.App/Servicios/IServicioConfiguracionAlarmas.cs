using Llero.App.Servicios.Dtos;

namespace Llero.App.Servicios;

/// <summary>
/// Cuánto suenan las alarmas y cuánto esperan para volver a sonar. Se guarda una copia en el teléfono
/// porque las alarmas se programan aunque no haya conexión.
/// </summary>
public interface IServicioConfiguracionAlarmas
{
    /// <summary>
    /// La configuración de la cuenta. Si no hay conexión, la última guardada en el teléfono; si nunca se
    /// descargó, los valores de fábrica. No lanza excepciones por falta de conexión.
    /// </summary>
    Task<ConfiguracionAlarmaDto> ObtenerAsync();

    /// <summary>Cambia la configuración en la API y actualiza la copia del teléfono.</summary>
    /// <exception cref="SinConexionException">Si no hay conexión.</exception>
    /// <exception cref="ErrorDeApiException">Si algún valor está fuera de rango (400).</exception>
    Task<ConfiguracionAlarmaDto> CambiarAsync(ConfiguracionAlarmaDto nueva);
}
