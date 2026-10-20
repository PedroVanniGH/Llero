using System.Security.Cryptography;
using System.Text;

namespace Llero.Api.Seguridad;

/// <summary>
/// Clave secreta con la que cron-job.org llama a /revisar-tomas. No hay usuario ni token: solo
/// quien conoce la clave (guardada en User Secrets o en la configuración de Azure) puede llamarlo.
/// </summary>
public static class ClaveDeRevision
{
    /// <summary>Encabezado HTTP en el que viene la clave.</summary>
    public const string Encabezado = "X-Clave-Revision";

    /// <summary>Dónde está la clave en la configuración (User Secrets en desarrollo, Azure en producción).</summary>
    public const string ClaveDeConfiguracion = "Cron:ClaveSecreta";

    /// <summary>
    /// true si la clave recibida es igual a la configurada. Si no hay clave configurada, rechaza todo.
    /// Compara en tiempo constante (FixedTimeEquals): tarda lo mismo aunque falle en el primer carácter,
    /// así nadie puede adivinar la clave midiendo cuánto tarda la respuesta.
    /// </summary>
    public static bool EsValida(string? recibida, string? configurada)
    {
        if (string.IsNullOrWhiteSpace(configurada) || recibida is null)
            return false;

        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(recibida),
            Encoding.UTF8.GetBytes(configurada));
    }
}
