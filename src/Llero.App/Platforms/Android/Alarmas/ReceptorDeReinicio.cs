using Android.App;
using Android.Content;
using Llero.App.Servicios;

namespace Llero.App.Platforms.Android.Alarmas;

/// <summary>
/// Android borra todas las alarmas al apagarse y al actualizar la App, y las corre si cambia la hora o la zona.
/// Este receptor las vuelve a programar con las tomas guardadas en el teléfono (sin necesitar internet).
/// Exported = true porque los avisos vienen del sistema, no de la App.
/// </summary>
[BroadcastReceiver(Enabled = true, Exported = true)]
[IntentFilter([Intent.ActionBootCompleted, Intent.ActionMyPackageReplaced, Intent.ActionTimeChanged, Intent.ActionTimezoneChanged])]
public class ReceptorDeReinicio : BroadcastReceiver
{
    public override void OnReceive(Context? context, Intent? intent)
    {
        var pendiente = GoAsync();
        _ = ReprogramarAsync(pendiente);
    }

    private static async Task ReprogramarAsync(PendingResult? pendiente)
    {
        try
        {
            var sincronizador = IPlatformApplication.Current?.Services.GetService<SincronizadorDeAlarmas>();
            if (sincronizador is not null)
                await sincronizador.ReprogramarDesdeLoGuardadoAsync();
        }
        catch (Exception)
        {
            // Se reprograma la próxima vez que se abra la App.
        }
        finally
        {
            pendiente?.Finish();
        }
    }
}
