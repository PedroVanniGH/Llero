using Llero.Dominio.Entidades;

namespace Llero.App.Controles;

/// <summary>
/// Componente aislado del pastillero: recibe el modelo (<see cref="Pastillero"/>) por binding y lo dibuja
/// con <see cref="DibujoPastillero"/>. Tocar un casillero lo selecciona (<see cref="CasilleroSeleccionado"/>
/// es TwoWay, así la pantalla se entera). Como la apariencia se va a iterar, todo el dibujo está en
/// DibujoPastillero y esta clase solo conecta propiedades, toques y accesibilidad.
/// </summary>
public class VistaPastillero : GraphicsView
{
    public static readonly BindableProperty PastilleroProperty = BindableProperty.Create(
        nameof(Pastillero), typeof(Pastillero), typeof(VistaPastillero), propertyChanged: AlCambiarPropiedad);

    public static readonly BindableProperty CasilleroSeleccionadoProperty = BindableProperty.Create(
        nameof(CasilleroSeleccionado), typeof(Casillero), typeof(VistaPastillero),
        defaultBindingMode: BindingMode.TwoWay, propertyChanged: AlCambiarPropiedad);

    public static readonly BindableProperty OrientacionProperty = BindableProperty.Create(
        nameof(Orientacion), typeof(OrientacionPastillero), typeof(VistaPastillero),
        OrientacionPastillero.Vertical, propertyChanged: AlCambiarPropiedad);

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

    public OrientacionPastillero Orientacion
    {
        get => (OrientacionPastillero)GetValue(OrientacionProperty);
        set => SetValue(OrientacionProperty, value);
    }

    public VistaPastillero()
    {
        Drawable = _dibujo;
        BackgroundColor = Colors.Transparent;

        // Eventos de GraphicsView: el dedo toca el dibujo (Start), lo suelta (End) o el toque
        // se cancela porque la pantalla empezó a desplazarse (Cancel).
        StartInteraction += AlEmpezarToque;
        EndInteraction += AlTerminarToque;
        CancelInteraction += (_, _) => _puntoInicial = null;
    }

    // Se llama cuando cambia cualquiera de las tres propiedades: se pasan al dibujo y se redibuja.
    private static void AlCambiarPropiedad(BindableObject objeto, object? valorAnterior, object? valorNuevo)
    {
        var vista = (VistaPastillero)objeto;
        vista._dibujo.Pastillero = vista.Pastillero;
        vista._dibujo.CasilleroSeleccionado = vista.CasilleroSeleccionado;
        vista._dibujo.Orientacion = vista.Orientacion;
        vista._dibujo.Hoy = DateTime.Today.DayOfWeek;

        vista.HeightRequest = DibujoPastillero.CalcularAlto(vista.Pastillero, vista.Orientacion);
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

        var casillero = _dibujo.CasilleroEn(fin);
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

        if (CasilleroSeleccionado is not null)
            descripcion += $" Casillero seleccionado: {TextosPastillero.DescribirCasillero(CasilleroSeleccionado)}.";

        return descripcion;
    }
}
