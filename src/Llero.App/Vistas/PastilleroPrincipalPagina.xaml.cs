using Llero.App.VistasModelo;

namespace Llero.App.Vistas;

/// <summary>
/// Pantalla principal (Inicio). El código de acá es solo de presentación: acomodar la pantalla según el ancho
/// y abrir los menús. La lógica está en <see cref="PastilleroPrincipalVistaModelo"/>.
/// </summary>
public partial class PastilleroPrincipalPagina : ContentPage
{
    // Desde este ancho (dp) se considera pantalla ancha: tablet o teléfono acostado.
    private const double AnchoPantallaAncha = 720;

    private readonly PastilleroPrincipalVistaModelo _vistaModelo;
    private bool? _eraAncha;

    public PastilleroPrincipalPagina(PastilleroPrincipalVistaModelo vistaModelo)
    {
        InitializeComponent();
        BindingContext = _vistaModelo = vistaModelo;

        // Evento: se dispara cada vez que cambia el tamaño (por ejemplo, al girar el teléfono).
        SizeChanged += (_, _) => AcomodarSegunAncho(Width);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vistaModelo.CargarCommand.ExecuteAsync(null);
    }

    private async void AlTocarCuenta(object? sender, TappedEventArgs e)
    {
        const string Vinculos = "Perfiles y vínculos";
        const string Codigo = "Ingresar un código";
        const string Cuenta = "Mi cuenta y roles";
        const string CerrarSesion = "Cerrar sesión";
        var eleccion = await DisplayActionSheetAsync(_vistaModelo.NombreUsuario, "Cancelar", null, Vinculos, Codigo, Cuenta, CerrarSesion);

        switch (eleccion)
        {
            case Cuenta:
                await Shell.Current.GoToAsync("cuenta");
                break;
            case Vinculos:
                await Shell.Current.GoToAsync("vinculos");
                break;
            case Codigo:
                await Shell.Current.GoToAsync("vincularme");
                break;
            case CerrarSesion:
                await _vistaModelo.CerrarSesionAsync();
                break;
        }
    }

    // El selector de perfil es un menú con botones grandes: fácil de usar y lo lee TalkBack.
    private async void AlCambiarPerfil(object? sender, EventArgs e)
    {
        var perfiles = _vistaModelo.Perfiles;
        var opciones = perfiles.Select(TextosDePerfil.ParaElegir).ToArray();
        var eleccion = await DisplayActionSheetAsync("¿Qué perfil querés ver?", "Cancelar", null, opciones);

        int indice = Array.IndexOf(opciones, eleccion);
        if (indice >= 0)
            await _vistaModelo.ElegirPerfilAsync(perfiles[indice]);
    }

    // El pastillero ocupa el ancho del ScrollView a zoom 100 %; con más zoom, más ancho (y se desplaza).
    private void AlCambiarAnchoPastillero(object? sender, EventArgs e)
    {
        if (DesplazamientoPastillero.Width > 0)
            DibujoPastillero.AnchoBase = DesplazamientoPastillero.Width;
    }

    // ===== Arrastrar y soltar =====
    // Al empezar a arrastrar, el paquete del arrastre lleva la pastilla (su MedicamentoResumen).
    // El sender es la tarjeta de la bandeja (la vista que tiene el DragGestureRecognizer).
    private const string ClaveMedicamento = "medicamento";

    private void AlEmpezarArrastre(object? sender, DragStartingEventArgs e)
    {
        if (sender is BindableObject { BindingContext: MedicamentoResumen medicamento })
        {
            e.Data.Properties[ClaveMedicamento] = medicamento;
            e.Data.Text = medicamento.Nombre;
        }
        else
        {
            e.Cancel = true;
        }
    }

    // Solo se acepta si lo que se arrastra es una pastilla de la bandeja.
    private void AlArrastrarSobrePastillero(object? sender, DragEventArgs e)
    {
        e.AcceptedOperation = e.Data.Properties.ContainsKey(ClaveMedicamento) ? DataPackageOperation.Copy : DataPackageOperation.None;
    }

    // Se busca la cajita en el punto donde se soltó (el control corrige el zoom) y se agrega ahí.
    private async void AlSoltarEnPastillero(object? sender, DropEventArgs e)
    {
        if (!e.Data.Properties.TryGetValue(ClaveMedicamento, out var valor) || valor is not MedicamentoResumen medicamento)
            return;

        var punto = e.GetPosition(DibujoPastillero);
        var casillero = punto is { } p ? DibujoPastillero.CasilleroEn(p) : null;
        if (casillero is not null)
            await _vistaModelo.SoltarAsync(medicamento, casillero);
    }

    // Teléfono en vertical: todo en una columna.
    // Pantalla ancha (tablet o teléfono acostado): el pastillero a la izquierda y la cajita al costado.
    private void AcomodarSegunAncho(double ancho)
    {
        if (ancho <= 0)
            return;

        bool esAncha = ancho >= AnchoPantallaAncha;
        if (esAncha == _eraAncha)
            return;
        _eraAncha = esAncha;

        GrillaPrincipal.ColumnDefinitions = esAncha
            ? new ColumnDefinitionCollection(new ColumnDefinition(new GridLength(2, GridUnitType.Star)), new ColumnDefinition(GridLength.Star))
            : new ColumnDefinitionCollection(new ColumnDefinition(GridLength.Star));
        Grid.SetRow(TarjetaCasillero, esAncha ? 0 : 1);
        Grid.SetColumn(TarjetaCasillero, esAncha ? 1 : 0);
        TarjetaCasillero.VerticalOptions = esAncha ? LayoutOptions.Start : LayoutOptions.Fill;
    }
}
