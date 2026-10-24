using Llero.App.Servicios;
using Llero.App.Servicios.Api;
using Llero.App.Vistas;

namespace Llero.App;

public partial class AppShell : Shell
{
    private readonly IServicioAutenticacion _autenticacion;
    private readonly SincronizadorDeAlarmas _alarmas;
    private readonly IPermisosDeAlarmas _permisos;
    private readonly PedidoDeAlarma _pedidoDeAlarma;

    public AppShell(IServicioAutenticacion autenticacion, ClienteApi clienteApi, SincronizadorDeAlarmas alarmas, IPermisosDeAlarmas permisos, PedidoDeAlarma pedidoDeAlarma)
    {
        InitializeComponent();
        _autenticacion = autenticacion;
        _alarmas = alarmas;
        _permisos = permisos;
        _pedidoDeAlarma = pedidoDeAlarma;

        // Si la sesión vence mientras se usa la app, ClienteApi avisa y acá se vuelve al ingreso.
        // AppShell vive toda la app (singleton), así que no hace falta desuscribirse.
        clienteApi.SesionVencida += AlVencerLaSesion;

        Routing.RegisterRoute("registrar", typeof(RegistrarPagina));
        Routing.RegisterRoute("alarma", typeof(AlarmaPagina));
        Routing.RegisterRoute("medicamento", typeof(MedicamentoPagina));
        Routing.RegisterRoute("asignar", typeof(AsignarCasilleroPagina));
        Routing.RegisterRoute("modelo", typeof(ModeloPastilleroPagina));
        Routing.RegisterRoute("vinculos", typeof(PerfilesVinculosPagina));
        Routing.RegisterRoute("perfilacargo", typeof(PerfilACargoPagina));
        Routing.RegisterRoute("vincularme", typeof(VincularmePagina));
        Routing.RegisterRoute("cuenta", typeof(MiCuentaPagina));
        Routing.RegisterRoute("recetas", typeof(RecetasPagina));
        Routing.RegisterRoute("receta", typeof(RecetaPagina));
        Routing.RegisterRoute("nuevareceta", typeof(NuevaRecetaPagina));

        // Al tocar la notificación de una alarma con la App abierta, se muestra la pantalla de alarma.
        _pedidoDeAlarma.AlarmaPedida += AlPedirAlarma;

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
            if (EstaEnElInicio(e.Current))
            {
                // Si la App se abrió desde una alarma, primero se muestra esa alarma (lo más urgente).
                await AbrirAlarmaPendienteAsync();
                await _permisos.PedirAsync();
                await _alarmas.SincronizarAsync();
            }
        }
        catch (Exception)
        {
            // async void (manejador de evento): una excepción sin atrapar cerraría la App.
        }
    }

    // La pestaña Inicio (ruta "pastillero"), sin otra pantalla apilada encima. Se mira el final de la ruta porque
    // con la barra de pestañas queda "//principal/pastillero", y "pastilleros" es otra pestaña.
    private static bool EstaEnElInicio(ShellNavigationState? estado)
    {
        return estado?.Location.OriginalString.TrimEnd('/').EndsWith("/pastillero") == true;
    }

    // Puede llegar desde el código de Android: la navegación se hace en el hilo principal. Si todavía no hay sesión
    // (pantalla de ingreso), el pedido queda guardado y se abre al llegar al pastillero (AlNavegar).
    private void AlPedirAlarma(object? sender, EventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            try
            {
                // Con sesión y fuera del ingreso, se está usando la App: se muestra la alarma encima de lo que esté abierto.
                if (_autenticacion.SesionActual is not null && CurrentState?.Location.OriginalString.Contains("ingresar") == false)
                    await AbrirAlarmaPendienteAsync();
            }
            catch (Exception)
            {
                // La alarma sigue en la notificación: se puede responder desde ahí.
            }
        });
    }

    // Navega a la pantalla de alarma con las tomas pedidas. Tomar() lo borra, así no se abre dos veces.
    private async Task AbrirAlarmaPendienteAsync()
    {
        var tomaIds = _pedidoDeAlarma.Tomar();
        if (tomaIds is null)
            return;

        await GoToAsync("alarma", new ShellNavigationQueryParameters
        {
            [VistasModelo.AlarmaVistaModelo.ParametroTomas] = tomaIds
        });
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
