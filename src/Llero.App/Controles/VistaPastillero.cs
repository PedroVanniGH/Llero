using Llero.Dominio.Entidades;

namespace Llero.App.Controles;

/// <summary>
/// Componente aislado del pastillero: recibe el modelo (<see cref="Pastillero"/>) por binding y lo dibuja
/// con <see cref="DibujoPastillero"/>. Tocar un casillero lo selecciona (<see cref="CasilleroSeleccionado"/>
/// es TwoWay, así la pantalla se entera). Como la apariencia se va a iterar, todo el dibujo está en
/// DibujoPastillero y esta clase solo conecta propiedades, toques, zoom y accesibilidad.
/// </summary>
public class VistaPastillero : GraphicsView, IDrawable
{
    public static readonly BindableProperty PastilleroProperty = BindableProperty.Create(
        nameof(Pastillero), typeof(Pastillero), typeof(VistaPastillero), propertyChanged: AlCambiarPropiedad);

    public static readonly BindableProperty CasilleroSeleccionadoProperty = BindableProperty.Create(
        nameof(CasilleroSeleccionado), typeof(Casillero), typeof(VistaPastillero),
        defaultBindingMode: BindingMode.TwoWay, propertyChanged: AlCambiarPropiedad);

    public static readonly BindableProperty GrillaProperty = BindableProperty.Create(
        nameof(Grilla), typeof(GrillaPastillero), typeof(VistaPastillero), propertyChanged: AlCambiarPropiedad);

    public static readonly BindableProperty OrientacionProperty =BindableProperty.Create(
        nameof(Orientacion), typeof(OrientacionPastillero), typeof(VistaPastillero),
        OrientacionPastillero.Horizontal, propertyChanged: AlCambiarPropiedad);

    public static readonly BindableProperty ZoomProperty = BindableProperty.Create(
        nameof(Zoom), typeof(double), typeof(VistaPastillero), 1.0, propertyChanged: AlCambiarPropiedad);

    public static readonly BindableProperty AnchoBaseProperty = BindableProperty.Create(
        nameof(AnchoBase), typeof(double), typeof(VistaPastillero), -1.0, propertyChanged: AlCambiarPropiedad);

    // Si el dedo se mueve más que esto (dp) entre que toca y levanta, se considera que desplazó la pantalla.
    private const float DistanciaMaximaToque = 12;

    private readonly DibujoPastillero _dibujo = new();
    private PointF? _puntoInicial;

    public Pastillero? Pastillero
    {
        get => (Pastillero?)GetValue(PastilleroProperty);
        set => SetValue(PastilleroProperty, value);
    }

    public Casillero? CasilleroSeleccionado
    {
        get => (Casillero?)GetValue(CasilleroSeleccionadoProperty);
        set => SetValue(CasilleroSeleccionadoProperty, value);
    }

    /// <summary>
    /// La distribución personalizada (filas, columnas y lugar de cada casillero). Si es null se dibuja el
    /// pastillero de siempre. Con grilla, <see cref="Orientacion"/> no se usa: se respeta el pastillero físico.
    /// </summary>
    public GrillaPastillero? Grilla
    {
        get => (GrillaPastillero?)GetValue(GrillaProperty);
        set => SetValue(GrillaProperty, value);
    }

    public OrientacionPastillero Orientacion
    {
        get => (OrientacionPastillero)GetValue(OrientacionProperty);
        set => SetValue(OrientacionProperty, value);
    }

    /// <summary>1 = tamaño normal; 1.5 = 50 % más grande. Con zoom, el pastillero queda más ancho que la pantalla y se desplaza.</summary>
    public double Zoom
    {
        get => (double)GetValue(ZoomProperty);
        set => SetValue(ZoomProperty, value);
    }

    /// <summary>
    /// El ancho disponible sin zoom (por ejemplo, el del ScrollView que lo contiene). Con zoom, el ancho del
    /// control es AnchoBase × Zoom. Si no se indica (-1), ocupa el ancho que le den.
    /// </summary>
    public double AnchoBase
    {
        get => (double)GetValue(AnchoBaseProperty);
        set => SetValue(AnchoBaseProperty, value);
    }

    public VistaPastillero()
    {
        Drawable = this;
        BackgroundColor = Colors.Transparent;

        // Eventos de GraphicsView: el dedo toca el dibujo (Start), lo suelta (End) o el toque
        // se cancela porque la pantalla empezó a desplazarse (Cancel).
        StartInteraction += AlEmpezarToque;
        EndInteraction += AlTerminarToque;
        CancelInteraction += (_, _) => _puntoInicial = null;
    }

    // El dibujo se hace a tamaño normal y se agranda con canvas.Scale: así DibujoPastillero no sabe nada del zoom.
    public void Draw(ICanvas canvas, RectF area)
    {
        float zoom = (float)Zoom;
        canvas.Scale(zoom, zoom);
        _dibujo.Draw(canvas, new RectF(0, 0, area.Width / zoom, area.Height / zoom));
    }

    /// <summary>
    /// La cajita que está en un punto del control (en sus coordenadas, con zoom), o null si no hay ninguna.
    /// Lo usa la pantalla para saber dónde se soltó una pastilla arrastrada.
    /// </summary>
    public Casillero? CasilleroEn(Point punto)
    {
        return _dibujo.CasilleroEn(new PointF((float)(punto.X / Zoom), (float)(punto.Y / Zoom)));
    }

    // Se llama cuando cambia cualquiera de las propiedades: se pasan al dibujo, se ajusta el tamaño y se redibuja.
    private static void AlCambiarPropiedad(BindableObject objeto, object? valorAnterior, object? valorNuevo)
    {
        var vista = (VistaPastillero)objeto;
        vista._dibujo.Pastillero = vista.Pastillero;
        vista._dibujo.CasilleroSeleccionado = vista.CasilleroSeleccionado;
        vista._dibujo.Grilla = vista.Grilla;
        vista._dibujo.Orientacion = vista.Orientacion;
        vista._dibujo.Hoy = DateTime.Today;

        vista.HeightRequest = DibujoPastillero.CalcularAlto(vista.Pastillero, vista.Orientacion, vista.Grilla) * vista.Zoom;
        vista.WidthRequest = vista.AnchoBase > 0 ? vista.AnchoBase * vista.Zoom : -1;
        SemanticProperties.SetDescription(vista, vista.Describir());
        vista.Invalidate();
    }

    private void AlEmpezarToque(object? sender, TouchEventArgs e)
    {
        _puntoInicial = e.Touches.Length > 0 ? e.Touches[0] : null;
    }

    // Se selecciona al soltar y solo si fue un toque: así desplazar la pantalla
    // apoyando el dedo sobre el pastillero no cambia la selección.
    private void AlTerminarToque(object? sender, TouchEventArgs e)
    {
        if (_puntoInicial is not { } inicio || e.Touches.Length == 0 || !e.IsInsideBounds)
            return;

        _puntoInicial = null;
        var fin = e.Touches[0];
        if (inicio.Distance(fin) > DistanciaMaximaToque)
            return;

        var casillero = CasilleroEn(fin);
        if (casillero is not null)
            CasilleroSeleccionado = casillero;
    }

    // Texto para el lector de pantalla (TalkBack): el dibujo no se puede "leer", así que se describe.
    private string Describir()
    {
        if (Pastillero is null)
            return "Pastillero sin datos.";

        string dias = Pastillero.Modalidad == ModalidadPastillero.Semanal ? "semanal, de 7 días" : "diario";
        string descripcion = $"{Pastillero.Nombre}: pastillero {dias} con {Pastillero.Momentos.Count} momentos por día.";
        if (Grilla is not null)
            descripcion += $" Armado como el tuyo: {Grilla.Filas} filas por {Grilla.Columnas} columnas, "
                + $"con {Grilla.LugaresLibres} lugares libres.";

        if (CasilleroSeleccionado is not null)
            descripcion += $" Casillero seleccionado: {TextosPastillero.DescribirCasillero(CasilleroSeleccionado)}.";

        return descripcion;
    }
}
