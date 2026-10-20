using Llero.App.Servicios;

namespace Llero.App;

public partial class App : Application
{
    private readonly AppShell _shell;
    private readonly SincronizadorDeAlarmas _alarmas;

    // El Shell llega por inyección de dependencias (se registra en MauiProgram).
    public App(AppShell shell, SincronizadorDeAlarmas alarmas)
    {
        InitializeComponent();
        _shell = shell;
        _alarmas = alarmas;

        // La identidad visual de Llero es clara: no se sigue el modo oscuro del teléfono.
        UserAppTheme = AppTheme.Light;
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        return new Window(_shell);
    }

    // Cada vez que se vuelve a la App se actualizan las tomas y las alarmas (si no hay sesión, no hace nada).
    protected override async void OnResume()
    {
        base.OnResume();

        try
        {
            await _alarmas.SincronizarAsync();
        }
        catch (Exception)
        {
            // async void: se atrapa todo para no cerrar la App; se reintenta la próxima vez.
        }
    }
}
