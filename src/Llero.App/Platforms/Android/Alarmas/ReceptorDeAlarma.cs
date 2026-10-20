using Android.Content;

namespace Llero.App.Platforms.Android.Alarmas;

/// <summary>
/// Lo llama Android cuando llega la hora de una alarma (aunque la App esté cerrada) y muestra la notificación.
/// Exported = false: solo la propia App puede mandarle Intents.
/// </summary>
[BroadcastReceiver(Enabled = true, Exported = false)]
public class ReceptorDeAlarma : BroadcastReceiver
{
    public override void OnReceive(Context? context, Intent? intent)
    {
        if (context is null || intent is null)
            return;

        var alarma = DatosDeAlarma.Leer(intent);
        if (alarma is not null)
            NotificacionDeAlarma.Mostrar(context, alarma);
    }
}
