using Llero.App.Servicios;
using Llero.App.Vistas;

namespace Llero.App;

public partial class AppShell : Shell
{
    private readonly IServicioAutenticacion _autenticacion;

    public AppShell(IServicioAutenticacion autenticacion)
    {
        InitializeComponent();
        _autenticacion = autenticacion;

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
}
