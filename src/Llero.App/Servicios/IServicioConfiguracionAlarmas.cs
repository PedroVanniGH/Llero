using Llero.App.Modelos;
using Llero.App.Servicios.Api;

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
    Task<ConfiguracionAlarmaInfo> ObtenerAsync();

    /// <summary>Cambia la configuración en la API y actualiza la copia del teléfono.</summary>
    /// <exception cref="ErrorDeApiException">Sin conexión (Estado null) o si algún valor está fuera de rango (400).</exception>
    Task<ConfiguracionAlarmaInfo> CambiarAsync(ConfiguracionAlarmaInfo nueva);
}
