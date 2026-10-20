using System.Text.Json;

namespace Llero.App.Servicios;

/// <summary>
/// Saca de una respuesta de error de la API el mensaje para el usuario. La API responde los errores con
/// ProblemDetails: un error de negocio trae el mensaje en "detail" y un 400 de validación trae la lista
/// en "errors". Nunca se muestran detalles internos del servidor.
/// </summary>
public static class LectorDeErrores
{
    public const string MensajeGenerico = "No pudimos completar la operación. Probá de nuevo en unos minutos.";

    public static async Task<string> LeerMensajeAsync(HttpResponseMessage respuesta)
    {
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
