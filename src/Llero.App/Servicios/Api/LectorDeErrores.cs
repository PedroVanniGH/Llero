using System.Net;
using System.Text.Json;
using Llero.Dominio.Entidades;

namespace Llero.App.Servicios.Api;

/// <summary>
/// Convierte una respuesta de error de la API (formato ProblemDetails) en la excepción que corresponde,
/// con un mensaje para el usuario. Nunca se muestran detalles internos del servidor.
/// </summary>
public static class LectorDeErrores
{
    public const string MensajeGenerico = "No pudimos completar la operación. Probá de nuevo en unos minutos.";
    public const string MensajeSinConexion = "No pudimos conectarnos con el servidor. Revisá tu conexión a internet y probá de nuevo.";

    public static async Task<ErrorDeApiException> CrearExcepcionAsync(HttpResponseMessage respuesta)
    {
        var estado = (int)respuesta.StatusCode;
        var contenido = await respuesta.Content.ReadAsStringAsync();
        return CrearExcepcion(estado, contenido);
    }

    /// <summary>Lo mismo, a partir del código y el texto ya leídos. Separado para poder probarlo sin HTTP.</summary>
    public static ErrorDeApiException CrearExcepcion(int estado, string contenido)
    {
        try
        {
            using var documento = JsonDocument.Parse(contenido);
            var raiz = documento.RootElement;
            var mensaje = LeerMensaje(raiz);

            // 409 de la API: hace falta confirmar. Trae el rol y los perfiles afectados.
            if (estado == (int)HttpStatusCode.Conflict
                && LeerTipo(raiz, "rol") is { } rol
                && raiz.TryGetProperty("perfilesAfectados", out var afectados)
                && afectados.ValueKind == JsonValueKind.Array)
            {
                var nombres = afectados.EnumerateArray().Select(nombre => nombre.GetString() ?? string.Empty).ToList();
                return new ConfirmacionNecesariaException(mensaje, rol, nombres);
            }

            // 400 con "rolRequerido": falta un rol para aceptar la invitación.
            if (LeerTipo(raiz, "rolRequerido") is { } rolRequerido)
                return new RolFaltanteException(mensaje, rolRequerido);

            return new ErrorDeApiException(mensaje, estado);
        }
        catch (JsonException)
        {
            // La respuesta no era JSON (por ejemplo, una página de error del hosting).
            return new ErrorDeApiException(MensajeGenerico, estado);
        }
    }

    // Un 400 de validación trae la lista en "errors"; el resto, el mensaje en "detail".
    private static string LeerMensaje(JsonElement raiz)
    {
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

        return MensajeGenerico;
    }

    // La API manda los enums como texto ("Cuidador"). Devuelve null si no está o no es válido.
    private static TipoVinculo? LeerTipo(JsonElement raiz, string propiedad)
    {
        return raiz.TryGetProperty(propiedad, out var valor)
               && Enum.TryParse<TipoVinculo>(valor.GetString(), out var tipo)
            ? tipo
            : null;
    }
}
