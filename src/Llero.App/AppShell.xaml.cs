using Llero.App.Servicios;
using Llero.App.Servicios.Api;
using Llero.App.Vistas;

namespace Llero.App;

public partial class AppShell : Shell
{
    private readonly IServicioAutenticacion _autenticacion;
    private readonly SincronizadorDeAlarmas _alarmas;
    private readonly IPermisosDeAlarmas _permisos;

    public AppShell(IServicioAutenticacion autenticacion, ClienteApi clienteApi, SincronizadorDeAlarmas alarmas, IPermisosDeAlarmas permisos)
    {
        InitializeComponent();
        _autenticacion = autenticacion;
        _alarmas = alarmas;
        _permisos = permisos;

        // Si la sesión vence mientras se usa la app, ClienteApi avisa y acá se vuelve al ingreso.
        // AppShell vive toda la app (singleton), así que no hace falta desuscribirse.
        clienteApi.SesionVencida += AlVencerLaSesion;

        Routing.RegisterRoute("registrar", typeof(RegistrarPagina));

        // Evento Loaded: el Shell ya está en pantalla y se puede navegar.
        Loaded += AlCargar;
        Navigated += AlNavegar;
    }

    // Al entrar al pastillero (después de ingresar o con la sesión guardada) se piden los permisos y se programan
    // las alarmas. Volver al ingreso NO las cancela: si la sesión vence, las alarmas tienen que seguir sonando.
    // Solo se cancelan al cerrar sesión a propósito (PastilleroPrincipalVistaModelo.CerrarSesionAsync).
    private async void AlNavegar(object? sender, ShellNavigatedEventArgs e)
    {
        try
        {
            if (e.Current?.Location.OriginalString.Contains("pastillero") == true)
            {
                await _permisos.PedirAsync();
                await _alarmas.SincronizarAsync();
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

    // El evento puede llegar desde otro hilo; la interfaz solo se toca desde el hilo principal.
    private void AlVencerLaSesion(object? sender, EventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            await GoToAsync("//ingresar");
            await DisplayAlertAsync("Sesión vencida", "Tu sesión venció. Ingresá de nuevo.", "Entendido");
        });
    }
}
