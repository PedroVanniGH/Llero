using Llero.App.Servicios.Api;

namespace Llero.App.Servicios;

/// <summary>
/// Cola de respuestas sin conexión. Se guarda como JSON en la carpeta privada de la App, así sobrevive
/// si se cierra la App o se apaga el teléfono, y se manda en orden (primero la más vieja) cuando vuelve la red.
/// </summary>
public class ColaDeRespuestas
{
    private readonly ArchivoJson<List<RespuestaPendiente>> _archivo = new("cola-respuestas.json");

    // SemaphoreSlim(1, 1) funciona como un candado que se puede esperar con await: evita que dos envíos
    // (por ejemplo, el de volver la red y el de abrir la App) lean y escriban el archivo al mismo tiempo.
    private readonly SemaphoreSlim _candado = new(1, 1);

    /// <summary>
    /// true si el error se puede arreglar reintentando más tarde: sin conexión (Estado null), sesión vencida (401)
    /// o servidor caído (5xx). Cualquier otro rechazo (400, 404, 409) es definitivo: reintentar no cambia nada.
    /// </summary>
    public static bool SePuedeReintentar(ErrorDeApiException error)
    {
        return error.Estado is null or 401 or >= 500;
    }

    /// <summary>Guarda una respuesta al final de la cola.</summary>
    public async Task AgregarAsync(RespuestaPendiente respuesta)
    {
        await _candado.WaitAsync();
        try
        {
            var pendientes = await LeerAsync();
            pendientes.Add(respuesta);
            await _archivo.GuardarAsync(pendientes);
        }
        finally
        {
            _candado.Release();
        }
    }

    /// <summary>
    /// Las respuestas que todavía no se mandaron. Sirve para que las tomas descargadas de la API (que todavía
    /// no las conocen) se vean en el teléfono con la respuesta que dio el usuario y no vuelvan a sonar.
    /// </summary>
    public async Task<IReadOnlyList<RespuestaPendiente>> ObtenerPendientesAsync()
    {
        await _candado.WaitAsync();
        try
        {
            return await LeerAsync();
        }
        finally
        {
            _candado.Release();
        }
    }

    /// <summary>
    /// Manda las respuestas en orden con la función que recibe. Si no hay conexión o el error es transitorio
    /// (sesión vencida, servidor caído), se detiene y deja el resto para la próxima. Si la API rechaza una
    /// respuesta para siempre (por ejemplo, 409 porque la toma ya cambió), la descarta y sigue con la siguiente.
    /// </summary>
    /// <param name="enviar">Función que manda una respuesta a la API (la pone el servicio de tomas).</param>
    /// <returns>Cuántas respuestas aceptó la API.</returns>
    public async Task<int> EnviarPendientesAsync(Func<RespuestaPendiente, Task> enviar)
    {
        await _candado.WaitAsync();
        try
        {
            var pendientes = await LeerAsync();
            int enviadas = 0;

            while (pendientes.Count > 0)
            {
                try
                {
                    await enviar(pendientes[0]);
                    enviadas++;
                }
                catch (ErrorDeApiException error) when (SePuedeReintentar(error))
                {
                    break;
                }
                catch (ErrorDeApiException)
                {
                    // Rechazo definitivo: reintentarla no sirve y bloquearía a las que vienen atrás.
                }

                pendientes.RemoveAt(0);
                await _archivo.GuardarAsync(pendientes);
            }

            return enviadas;
        }
        finally
        {
            _candado.Release();
        }
    }

    /// <summary>Vacía la cola (al cerrar sesión: las respuestas eran de la cuenta anterior).</summary>
    public async Task VaciarAsync()
    {
        await _candado.WaitAsync();
        try
        {
            _archivo.Borrar();
        }
        finally
        {
            _candado.Release();
        }
    }

    // ?? devuelve una lista vacía si todavía no hay archivo.
    private async Task<List<RespuestaPendiente>> LeerAsync()
    {
        return await _archivo.LeerAsync() ?? new List<RespuestaPendiente>();
    }
}
