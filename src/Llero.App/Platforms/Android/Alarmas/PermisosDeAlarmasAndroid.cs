using Android.Content;
using Android.Provider;
using Llero.App.Servicios;

namespace Llero.App.Platforms.Android.Alarmas;

/// <summary>
/// Pide los permisos de las alarmas: notificaciones (Android 13 o más, cartel del sistema) y alarmas exactas
/// (solo Android 12: hay que activarlo en Ajustes; desde Android 13 lo da USE_EXACT_ALARM del manifiesto).
/// </summary>
public class PermisosDeAlarmasAndroid : IPermisosDeAlarmas
{
    // Ajustes se abre una sola vez: si el usuario no lo activa, no se insiste cada vez que abre la App.
    private const string ClaveYaSePidioExacta = "permiso-alarma-exacta-pedido";

    public async Task PedirAsync()
    {
        if (OperatingSystem.IsAndroidVersionAtLeast(33))
        {
            var estado = await Permissions.CheckStatusAsync<Permissions.PostNotifications>();
            if (estado != PermissionStatus.Granted)
                await Permissions.RequestAsync<Permissions.PostNotifications>();
        }

        var contexto = global::Android.App.Application.Context;
        var administrador = ProgramadorDeAlarmasAndroid.ObtenerAdministrador(contexto);

        if (OperatingSystem.IsAndroidVersionAtLeast(31)
            && !ProgramadorDeAlarmasAndroid.PuedeUsarAlarmasExactas(administrador)
            && !Preferences.Default.Get(ClaveYaSePidioExacta, false))
        {
            Preferences.Default.Set(ClaveYaSePidioExacta, true);

            var intent = new Intent(Settings.ActionRequestScheduleExactAlarm, global::Android.Net.Uri.Parse("package:" + contexto.PackageName));
            intent.AddFlags(ActivityFlags.NewTask);
            contexto.StartActivity(intent);
        }
    }
}
