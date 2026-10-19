using Llero.App.Servicios;
using Llero.App.Servicios.Api;
using Llero.App.Vistas;

namespace Llero.App;

public partial class AppShell : Shell
{
    private readonly IServicioAutenticacion _autenticacion;

    public AppShell(IServicioAutenticacion autenticacion, ClienteApi clienteApi)
    {
        InitializeComponent();
        _autenticacion = autenticacion;

        // Si la sesión vence mientras se usa la app, ClienteApi avisa y acá se vuelve al ingreso.
        // AppShell vive toda la app (singleton), así que no hace falta desuscribirse.
        clienteApi.SesionVencida += AlVencerLaSesion;

        Routing.RegisterRoute("registrar", typeof(RegistrarPagina));

        // Evento Loaded: el Shell ya está en pantalla y se puede navegar.
        Loaded += AlCargar;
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
