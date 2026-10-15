using Llero.Dominio.Entidades;

namespace Llero.App.Controles;

/// <summary>
/// Muestra una sola pastilla (la del medicamento que recibe por binding), dibujada igual que en el pastillero.
/// Se usa en las tarjetas de "Tus pastillas" y en la lista de la cajita seleccionada.
/// </summary>
public class VistaPastilla : GraphicsView, IDrawable
{
    public static readonly BindableProperty MedicamentoProperty = BindableProperty.Create(
        nameof(Medicamento), typeof(Medicamento), typeof(VistaPastilla),
        propertyChanged: (objeto, _, _) => ((VistaPastilla)objeto).Invalidate());

    public Medicamento? Medicamento
    {
        get => (Medicamento?)GetValue(MedicamentoProperty);
        set => SetValue(MedicamentoProperty, value);
    }

    public VistaPastilla()
    {
        Drawable = this;
        BackgroundColor = Colors.Transparent;
        InputTransparent = true;
    }

    public void Draw(ICanvas canvas, RectF area)
    {
        if (Medicamento is null)
            return;

        // La pastilla ocupa como mucho el 80 % del ancho (ya inclinada) y el 55 % del alto.
        float proporcion = DibujoPastilla.Proporcion(Medicamento.Forma);
        float alto = Math.Min(area.Height * 0.55f, area.Width * 0.8f / proporcion);
        DibujoPastilla.Dibujar(canvas, Medicamento, area.Center.X, area.Center.Y, alto);
    }
}
