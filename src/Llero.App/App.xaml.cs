namespace Llero.App;

public partial class App : Application
{
    private readonly AppShell _shell;

    // El Shell llega por inyección de dependencias (se registra en MauiProgram).
    public App(AppShell shell)
    {
        InitializeComponent();
        _shell = shell;

        // La identidad visual de Llero es clara: no se sigue el modo oscuro del teléfono.
        UserAppTheme = AppTheme.Light;
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        return new Window(_shell);
    }
}
