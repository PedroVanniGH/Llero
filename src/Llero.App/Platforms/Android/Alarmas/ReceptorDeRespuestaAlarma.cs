using Android.Content;
using Llero.App.Servicios;
using Llero.Dominio.Entidades;

namespace Llero.App.Platforms.Android.Alarmas;

/// <summary>
/// Atiende los botones de la notificación ("Tomé todas", "No la tomé", "Ahora la tomo"): cierra la notificación
/// y le pasa la respuesta a <see cref="SincronizadorDeAlarmas"/>.
/// </summary>
[BroadcastReceiver(Enabled = true, Exported = false)]
public class ReceptorDeRespuestaAlarma : BroadcastReceiver
{
    public override void OnReceive(Context? context, Intent? intent)
    {
        if (context is null || intent is null)
            return;

        NotificacionDeAlarma.Cerrar(context, intent.GetIntExtra(DatosDeAlarma.Notificacion, 0));

        var tomaIds = DatosDeAlarma.LeerTomas(intent);
        if (tomaIds.Count == 0 || !Enum.TryParse<EstadoToma>(intent.GetStringExtra(DatosDeAlarma.Estado), out var estado))
            return;

        // GoAsync: le avisa a Android que el trabajo sigue después de OnReceive (lo deja unos segundos más).
        // La respuesta se guarda en la cola antes de intentar mandarla, así que no se pierde si Android corta antes.
        var pendiente = GoAsync();
        _ = ResponderAsync(tomaIds, estado, pendiente);
    }

    private static async Task ResponderAsync(IReadOnlyList<Guid> tomaIds, EstadoToma estado, PendingResult? pendiente)
    {
        try
        {
            // Los servicios salen del mismo contenedor de inyección de dependencias que usa toda la App.
            var sincronizador = IPlatformApplication.Current?.Services.GetService<SincronizadorDeAlarmas>();
            if (sincronizador is not null)
                await sincronizador.ResponderDesdeAlarmaAsync(tomaIds, estado);
        }
        catch (Exception)
        {
            // Lo que no se pudo mandar quedó en la cola.
        }
        finally
        {
            pendiente?.Finish();
        }
    }
}
