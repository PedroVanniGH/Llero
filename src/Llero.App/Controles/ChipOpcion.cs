using Llero.Dominio.Entidades;
using Microsoft.Maui.Controls.Shapes;

namespace Llero.App.Controles;

/// <summary>
/// Chip seleccionable del diseño ("Lun", "Cápsula", "Mañana"). Al tocarlo se marca o desmarca
/// (<see cref="Seleccionado"/> es TwoWay: lo que decide si se puede desmarcar es la lista de opciones).
/// Elegido: fondo verde claro, borde verde y un tilde, así no depende solo del color. Mide al menos 44 dp.
/// Opcionalmente muestra una pastilla dibujada arriba del texto o una muestra de color al lado.
/// </summary>
public class ChipOpcion : Border
{
    public static readonly BindableProperty TextoProperty = BindableProperty.Create(
        nameof(Texto), typeof(string), typeof(ChipOpcion), string.Empty, propertyChanged: AlCambiar);

    public static readonly BindableProperty SeleccionadoProperty = BindableProperty.Create(
        nameof(Seleccionado), typeof(bool), typeof(ChipOpcion), false, BindingMode.TwoWay, propertyChanged: AlCambiar);

    public static readonly BindableProperty PastillaProperty = BindableProperty.Create(
        nameof(Pastilla), typeof(Medicamento), typeof(ChipOpcion), propertyChanged: AlCambiar);

    public static readonly BindableProperty MuestraProperty = BindableProperty.Create(
        nameof(Muestra), typeof(Color), typeof(ChipOpcion), propertyChanged: AlCambiar);

    private readonly Label _texto = new() { FontSize = 15, VerticalOptions = LayoutOptions.Center, HorizontalTextAlignment = TextAlignment.Center };
    private readonly Image _tilde = new() { Source = "icono_check.png", WidthRequest = 16, HeightRequest = 16, VerticalOptions = LayoutOptions.Center };
    private readonly Ellipse _muestra = new() { WidthRequest = 18, HeightRequest = 18, StrokeThickness = 1, VerticalOptions = LayoutOptions.Center };
    private readonly VistaPastilla _pastilla = new() { WidthRequest = 44, HeightRequest = 34, HorizontalOptions = LayoutOptions.Center };

    public string Texto
    {
        get => (string)GetValue(TextoProperty);
        set => SetValue(TextoProperty, value);
    }

    public bool Seleccionado
    {
        get => (bool)GetValue(SeleccionadoProperty);
        set => SetValue(SeleccionadoProperty, value);
    }

    /// <summary>Si tiene valor, el chip es una tarjeta con la pastilla dibujada arriba del texto (para elegir la forma).</summary>
    public Medicamento? Pastilla
    {
        get => (Medicamento?)GetValue(PastillaProperty);
        set => SetValue(PastillaProperty, value);
    }

    /// <summary>Si tiene valor, se muestra un círculo de ese color antes del texto (para elegir el color).</summary>
    public Color? Muestra
    {
        get => (Color?)GetValue(MuestraProperty);
        set => SetValue(MuestraProperty, value);
    }

    public ChipOpcion()
    {
        MinimumHeightRequest = 44;
        MinimumWidthRequest = 44;
        _muestra.Stroke = Recurso("BordeCampo");

        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => Seleccionado = !Seleccionado;
        GestureRecognizers.Add(tap);

        Actualizar();
    }

    private static void AlCambiar(BindableObject objeto, object? anterior, object? nuevo) => ((ChipOpcion)objeto).Actualizar();

    // Arma el contenido según lo que tenga (pastilla o no) y aplica los colores de elegido / no elegido.
    private void Actualizar()
    {
        bool conPastilla = Pastilla is not null;
        StrokeShape = new RoundRectangle { CornerRadius = conPastilla ? 18 : 22 };
        Padding = conPastilla ? new Thickness(8, 10) : new Thickness(14, 0, 16, 0);

        _texto.Text = Texto;
        _texto.FontFamily = Seleccionado ? "NunitoExtraBold" : "NunitoBold";
        _texto.TextColor = Recurso(Seleccionado ? "Acento" : "Texto");
        _tilde.IsVisible = Seleccionado;
        _muestra.IsVisible = Muestra is not null;
        _muestra.Fill = Muestra is null ? Brush.Transparent : new SolidColorBrush(Muestra);
        _pastilla.Medicamento = Pastilla;

        BackgroundColor = Recurso(Seleccionado ? "AcentoSuave" : "Superficie");
        Stroke = Recurso(Seleccionado ? "Acento" : "BordeCampo");
        StrokeThickness = Seleccionado ? 2 : 1.5;

        bool cambiaDisposicion = Content is null || (Content is VerticalStackLayout) != conPastilla;
        if (cambiaDisposicion)
            ArmarContenido(conPastilla);

        // TalkBack lee el texto y si está elegido.
        SemanticProperties.SetDescription(this, Seleccionado ? $"{Texto}, elegido" : Texto);
    }

    // Con pastilla: la pastilla arriba y el texto abajo. Sin pastilla: tilde, muestra de color y texto en una fila.
    private void ArmarContenido(bool conPastilla)
    {
        // Un control no puede estar en dos contenedores: primero se sacan del contenido anterior.
        if (Content is Layout anterior)
        {
            foreach (var hijo in anterior.OfType<Layout>().ToList())
                hijo.Clear();
            anterior.Clear();
        }

        Content = conPastilla
            ? new VerticalStackLayout
            {
                Spacing = 6,
                Children = { _pastilla, new HorizontalStackLayout { Spacing = 4, HorizontalOptions = LayoutOptions.Center, Children = { _tilde, _texto } } }
            }
            : new HorizontalStackLayout { Spacing = 6, Children = { _tilde, _muestra, _texto } };
    }

    private static Color Recurso(string clave)
    {
        return Application.Current?.Resources.TryGetValue(clave, out var valor) == true && valor is Color color
            ? color
            : Colors.Gray;
    }
}
