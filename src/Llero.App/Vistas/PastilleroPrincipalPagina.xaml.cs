using Llero.App.Controles;
using Llero.App.VistasModelo;

namespace Llero.App.Vistas;

/// <summary>
/// Pantalla principal. El código de acá es solo de presentación: acomodar la pantalla según el ancho
/// y abrir el menú del perfil. La lógica está en <see cref="PastilleroPrincipalVistaModelo"/>.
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

    private async void AlTocarPerfil(object? sender, TappedEventArgs e)
    {
        // Solo opciones que existen hoy. Las demás (vínculos, perfiles a cargo) se suman cuando estén.
        const string CerrarSesion = "Cerrar sesión";
        var eleccion = await DisplayActionSheetAsync(_vistaModelo.NombreUsuario, "Cancelar", null, CerrarSesion);

        if (eleccion == CerrarSesion)
            await _vistaModelo.CerrarSesionAsync();
    }

    // Teléfono en vertical: todo en una columna y el pastillero con un día por fila.
    // Pantalla ancha: widgets en una fila, pastillero con un día por columna y el casillero al costado.
    private void AcomodarSegunAncho(double ancho)
    {
        if (ancho <= 0)
            return;

        bool esAncha = ancho >= AnchoPantallaAncha;
        if (esAncha == _eraAncha)
            return;
        _eraAncha = esAncha;

        VistaDelPastillero.Orientacion = esAncha ? OrientacionPastillero.Horizontal : OrientacionPastillero.Vertical;

        // Widgets: 3 en fila (ancha) o el próximo horario arriba y los otros dos abajo (teléfono).
        GrillaWidgets.ColumnDefinitions = esAncha
            ? new ColumnDefinitionCollection(new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star))
            : new ColumnDefinitionCollection(new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star));
        Ubicar(WidgetProximoHorario, fila: 0, columna: 0, columnas: esAncha ? 1 : 2);
        Ubicar(WidgetHoy, fila: esAncha ? 0 : 1, columna: esAncha ? 1 : 0);
        Ubicar(WidgetReponer, fila: esAncha ? 0 : 1, columna: esAncha ? 2 : 1);

        // Pastillero y casillero: lado a lado (2/3 y 1/3) o uno debajo del otro.
        GrillaPrincipal.ColumnDefinitions = esAncha
            ? new ColumnDefinitionCollection(new ColumnDefinition(new GridLength(2, GridUnitType.Star)), new ColumnDefinition(GridLength.Star))
            : new ColumnDefinitionCollection(new ColumnDefinition(GridLength.Star));
        Ubicar(TarjetaPastillero, fila: 0, columna: 0);
        Ubicar(TarjetaCasillero, fila: esAncha ? 0 : 1, columna: esAncha ? 1 : 0);
        TarjetaCasillero.VerticalOptions = esAncha ? LayoutOptions.Start : LayoutOptions.Fill;
    }

    private static void Ubicar(BindableObject elemento, int fila, int columna, int columnas = 1)
    {
        Grid.SetRow(elemento, fila);
        Grid.SetColumn(elemento, columna);
        Grid.SetColumnSpan(elemento, columnas);
    }
}
