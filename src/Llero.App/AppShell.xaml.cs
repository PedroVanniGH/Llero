using Llero.App.Servicios;
using Llero.App.Vistas;

namespace Llero.App;

public partial class AppShell : Shell
{
    private readonly IServicioAutenticacion _autenticacion;
    private readonly SincronizadorDeAlarmas _alarmas;
    private readonly IPermisosDeAlarmas _permisos;

    public AppShell(IServicioAutenticacion autenticacion, SincronizadorDeAlarmas alarmas, IPermisosDeAlarmas permisos)
    {
        InitializeComponent();
        _autenticacion = autenticacion;
        _alarmas = alarmas;
        _permisos = permisos;

        Routing.RegisterRoute("registrar", typeof(RegistrarPagina));

        // Evento Loaded: el Shell ya está en pantalla y se puede navegar.
        Loaded += AlCargar;
        Navigated += AlNavegar;
    }

    // Al entrar al pastillero (después de ingresar o con la sesión guardada) se piden los permisos y se programan
    // las alarmas. Al volver al ingreso desde el pastillero (cerrar sesión) se cancelan. El arranque de la App
    // también pasa por el ingreso, pero sin página anterior: ahí no se cancela nada.
    private async void AlNavegar(object? sender, ShellNavigatedEventArgs e)
    {
        try
        {
            var actual = e.Current?.Location.OriginalString ?? string.Empty;
            var anterior = e.Previous?.Location.OriginalString ?? string.Empty;

            if (actual.Contains("pastillero"))
            {
                await _permisos.PedirAsync();
                await _alarmas.SincronizarAsync();
            }
            else if (actual.Contains("ingresar") && anterior.Contains("pastillero"))
            {
                await _alarmas.DetenerAsync();
            }
        }
        catch (Exception)
        {
            // async void (manejador de evento): una excepción sin atrapar cerraría la App.
        }
    }

    // Sesión persistente: si hay un token guardado que no venció, se entra directo al pastillero.
    private async void AlCargar(object? sender, EventArgs e)
    {
        Loaded -= AlCargar;

        var sesion = await _autenticacion.RecuperarSesionAsync();
        if (sesion is not null)
            await GoToAsync("//pastillero");
    }
}
