using Android.App;
using Android.Content.PM;
using Android.OS;
using AndroidX.Core.View;

namespace Llero.App;

[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        // El fondo de la app es claro: la hora y los íconos de la barra de estado van oscuros para que se lean.
        if (Window is null)
            return;

        var controlador = WindowCompat.GetInsetsController(Window, Window.DecorView);
        if (controlador is not null)
            controlador.AppearanceLightStatusBars = true;
    }
}
