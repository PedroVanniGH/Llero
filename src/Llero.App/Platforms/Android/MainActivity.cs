using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using AndroidX.Core.View;
using Llero.App.Platforms.Android.Alarmas;
using Llero.App.Servicios;

namespace Llero.App;

[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        // Si la App se abrió desde la notificación de una alarma, se muestra la pantalla de alarma.
        AtenderAlarma(Intent);

        // El fondo de la app es claro: la hora y los íconos de la barra de estado van oscuros para que se lean.
        if (Window is null)
            return;

        var controlador = WindowCompat.GetInsetsController(Window, Window.DecorView);
        if (controlador is not null)
            controlador.AppearanceLightStatusBars = true;
    }

    // SingleTop: si la App ya estaba abierta, Android no la crea de nuevo y entrega el Intent acá.
    protected override void OnNewIntent(Intent? intent)
    {
        base.OnNewIntent(intent);
        AtenderAlarma(intent);
    }

    private void AtenderAlarma(Intent? intent)
    {
        if (intent is null)
            return;

        var tomaIds = DatosDeAlarma.LeerTomas(intent);
        if (tomaIds.Count == 0)
            return;

        DatosDeAlarma.BorrarTomas(intent);

        // La alarma se ve aunque el teléfono esté bloqueado y prende la pantalla (Android 8.1 o más).
        if (OperatingSystem.IsAndroidVersionAtLeast(27))
        {
            SetShowWhenLocked(true);
            SetTurnScreenOn(true);
        }

        IPlatformApplication.Current?.Services.GetService<PedidoDeAlarma>()?.Pedir(tomaIds);
    }
}
