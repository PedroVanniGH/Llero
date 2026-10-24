using Llero.App.Servicios;
using Llero.Dominio.Entidades;
using Microsoft.Maui.Controls.Shapes;

namespace Llero.App.Controles;

/// <summary>
/// Etiqueta con el estado de una toma, como el componente "Estado de toma" del diseño. Cada estado tiene su
/// ícono y su texto además del color (Tomada ✓, No tomada ✗, Sin confirmar ?, Pospuesta ↻, Pendiente ◷),
/// así la información nunca depende solo del color.
/// </summary>
public class InsigniaEstado : Border
{
    public static readonly BindableProperty EstadoProperty = BindableProperty.Create(
        nameof(Estado), typeof(EstadoToma), typeof(InsigniaEstado), EstadoToma.Pendiente,
        propertyChanged: (objeto, _, _) => ((InsigniaEstado)objeto).Actualizar());

    private readonly Image _icono = new() { WidthRequest = 16, HeightRequest = 16, VerticalOptions = LayoutOptions.Center };
    private readonly Label _texto = new() { FontFamily = "NunitoExtraBold", FontSize = 14, VerticalOptions = LayoutOptions.Center };

    public EstadoToma Estado
    {
        get => (EstadoToma)GetValue(EstadoProperty);
        set => SetValue(EstadoProperty, value);
    }

    public InsigniaEstado()
    {
        StrokeShape = new RoundRectangle { CornerRadius = 15 };
        Padding = new Thickness(10, 4);
        HorizontalOptions = LayoutOptions.Start;
        Content = new HorizontalStackLayout { Spacing = 6, Children = { _icono, _texto } };
        Actualizar();
    }

    private void Actualizar()
    {
        var (icono, fondo, texto, borde) = Estado switch
        {
            EstadoToma.Tomada => ("icono_estado_tomada.png", "AcentoSuave", "Acento", (string?)null),
            EstadoToma.NoTomada => ("icono_estado_no_tomada.png", "ErrorSuave", "Error", null),
            EstadoToma.SinConfirmar => ("icono_estado_sin_confirmar.png", "AdvertenciaSuave", "Advertencia", null),
            EstadoToma.Pospuesta => ("icono_estado_pospuesta.png", "Superficie", "Texto", "BordeCampo"),
            _ => ("icono_estado_pendiente.png", "SuperficieCalida", "TextoSecundario", null)
        };

        _icono.Source = icono;
        _texto.Text = TextosDeToma.Estado(Estado);
        _texto.TextColor = Recurso(texto);
        BackgroundColor = Recurso(fondo);
        Stroke = borde is null ? Colors.Transparent : Recurso(borde);
        StrokeThickness = borde is null ? 0 : 1.5;
        SemanticProperties.SetDescription(this, $"Estado: {_texto.Text}");
    }

    private static Color Recurso(string clave)
    {
        return Application.Current?.Resources.TryGetValue(clave, out var valor) == true && valor is Color color
            ? color
            : Colors.Gray;
    }
}
