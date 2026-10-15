using Llero.Dominio.Entidades;

namespace Llero.App.Controles;

/// <summary>
/// Dibuja una pastilla vista desde arriba con aspecto real: volumen con degradados, sombra,
/// ranura en los comprimidos y reflejo en las perlas. Usa el color y la forma del medicamento,
/// así cada uno se reconoce en el pastillero. Lo comparten <see cref="DibujoPastillero"/>
/// y <see cref="VistaPastilla"/>, para que la pastilla se vea igual en todas las pantallas.
/// </summary>
public static class DibujoPastilla
{
    private static readonly Color ColorSombra = Color.FromRgba(16, 30, 40, 80);
    private static readonly Color ColorRanura = Color.FromRgba(0, 0, 0, 46);
    private static readonly Color ColorBrillo = Color.FromRgba(255, 255, 255, 190);

    /// <summary>Cuánto más ancha que alta es cada forma. Sirve para saber cuánto lugar ocupa.</summary>
    public static float Proporcion(FormaMedicamento forma) => forma switch
    {
        FormaMedicamento.Redonda => 1f,
        FormaMedicamento.Ovalada => 1.6f,
        FormaMedicamento.Oblonga => 2.25f,
        FormaMedicamento.Capsula => 2.5f,
        _ => 1f
    };

    /// <summary>
    /// Dibuja la pastilla centrada en (centroX, centroY). <paramref name="alto"/> es el alto de la pastilla;
    /// el ancho sale de la forma. Las alargadas se dibujan inclinadas, como caen en una cajita.
    /// </summary>
    public static void Dibujar(ICanvas canvas, Medicamento medicamento, float centroX, float centroY, float alto)
    {
        var color = Color.FromArgb(medicamento.Color);
        float ancho = alto * Proporcion(medicamento.Forma);
        var rect = new RectF(centroX - ancho / 2, centroY - alto / 2, ancho, alto);

        canvas.SaveState();
        switch (medicamento.Forma)
        {
            case FormaMedicamento.Redonda:
                DibujarRedonda(canvas, rect, color);
                break;
            case FormaMedicamento.Ovalada:
                canvas.Rotate(-20, centroX, centroY);
                DibujarOvalada(canvas, rect, color);
                break;
            case FormaMedicamento.Oblonga:
                canvas.Rotate(-30, centroX, centroY);
                DibujarOblonga(canvas, rect, color);
                break;
            case FormaMedicamento.Capsula:
                canvas.Rotate(-30, centroX, centroY);
                DibujarCapsula(canvas, rect, color);
                break;
            default:
                DibujarOtra(canvas, rect, color);
                break;
        }
        canvas.RestoreState();
    }

    // Comprimido redondo: luz arriba a la izquierda, borde apenas marcado y ranura para partirlo.
    private static void DibujarRedonda(ICanvas canvas, RectF rect, Color color)
    {
        canvas.SetShadow(new SizeF(0, rect.Height * 0.07f), rect.Height * 0.12f, ColorSombra);
        canvas.SetFillPaint(Radial(color, 0.35, 0.3), rect);
        canvas.FillEllipse(rect);
        canvas.SetShadow(SizeF.Zero, 0, null);

        canvas.StrokeColor = Color.FromRgba(0, 0, 0, 26);
        canvas.StrokeSize = 0.75f;
        canvas.DrawEllipse(rect);

        Ranura(canvas, rect.X + rect.Width * 0.15f, rect.Center.Y, rect.Right - rect.Width * 0.15f, rect.Center.Y);
    }

    // Perla blanda: forma ovalada, más brillante, con un reflejo de luz arriba.
    private static void DibujarOvalada(ICanvas canvas, RectF rect, Color color)
    {
        canvas.SetShadow(new SizeF(0, rect.Height * 0.08f), rect.Height * 0.14f, ColorSombra);
        canvas.SetFillPaint(Radial(color, 0.38, 0.32, brillo: 0.3f), rect);
        canvas.FillEllipse(rect);
        canvas.SetShadow(SizeF.Zero, 0, null);

        canvas.FillColor = ColorBrillo;
        canvas.FillEllipse(rect.X + rect.Width * 0.22f, rect.Y + rect.Height * 0.15f, rect.Width * 0.32f, rect.Height * 0.2f);
    }

    // Comprimido alargado: degradado de arriba hacia abajo y ranura en el medio.
    private static void DibujarOblonga(ICanvas canvas, RectF rect, Color color)
    {
        float radio = rect.Height / 2;
        canvas.SetShadow(new SizeF(0, rect.Height * 0.1f), rect.Height * 0.15f, ColorSombra);
        canvas.SetFillPaint(Vertical(color.AddLuminosity(0.12f), color, color.AddLuminosity(-0.16f)), rect);
        canvas.FillRoundedRectangle(rect, radio);
        canvas.SetShadow(SizeF.Zero, 0, null);

        canvas.FillColor = Color.FromRgba(255, 255, 255, 110);
        canvas.FillRoundedRectangle(rect.X + rect.Width * 0.14f, rect.Y + rect.Height * 0.16f, rect.Width * 0.72f, rect.Height * 0.18f, rect.Height * 0.09f);

        Ranura(canvas, rect.Center.X, rect.Y + rect.Height * 0.15f, rect.Center.X, rect.Bottom - rect.Height * 0.15f);
    }

    // Cápsula: una mitad del color del medicamento y la otra blanca, con la unión marcada.
    private static void DibujarCapsula(ICanvas canvas, RectF rect, Color color)
    {
        float radio = rect.Height / 2;
        var forma = new PathF();
        forma.AppendRoundedRectangle(rect, radio);

        canvas.SetShadow(new SizeF(0, rect.Height * 0.1f), rect.Height * 0.15f, ColorSombra);
        canvas.SetFillPaint(Vertical(Colors.White, Color.FromArgb("#ECE9E3"), Color.FromArgb("#CFCAC0")), rect);
        canvas.FillPath(forma);
        canvas.SetShadow(SizeF.Zero, 0, null);

        float union = rect.X + rect.Width * 0.53f;
        canvas.SaveState();
        canvas.ClipPath(forma);
        var tapa = new RectF(rect.X, rect.Y, union - rect.X, rect.Height);
        canvas.SetFillPaint(Vertical(color.AddLuminosity(0.14f), color, color.AddLuminosity(-0.16f)), tapa);
        canvas.FillRectangle(tapa);
        canvas.RestoreState();

        canvas.StrokeColor = ColorRanura;
        canvas.StrokeSize = 1;
        canvas.DrawLine(union, rect.Top, union, rect.Bottom);

        canvas.FillColor = Color.FromRgba(255, 255, 255, 120);
        canvas.FillRoundedRectangle(rect.X + rect.Width * 0.12f, rect.Y + rect.Height * 0.14f, rect.Width * 0.76f, rect.Height * 0.2f, rect.Height * 0.1f);
    }

    private static void DibujarOtra(ICanvas canvas, RectF rect, Color color)
    {
        canvas.SetShadow(new SizeF(0, rect.Height * 0.08f), rect.Height * 0.12f, ColorSombra);
        canvas.SetFillPaint(Radial(color, 0.35, 0.3), rect);
        canvas.FillRoundedRectangle(rect, rect.Height * 0.22f);
        canvas.SetShadow(SizeF.Zero, 0, null);
    }

    // Línea fina oscura con otra clara al lado: así se ve una ranura hundida.
    private static void Ranura(ICanvas canvas, float x1, float y1, float x2, float y2)
    {
        canvas.StrokeSize = 1;
        canvas.StrokeColor = ColorRanura;
        canvas.DrawLine(x1, y1, x2, y2);
        canvas.StrokeColor = Color.FromRgba(255, 255, 255, 200);
        bool horizontal = y1 == y2;
        canvas.DrawLine(x1 + (horizontal ? 0 : 1), y1 + (horizontal ? 1 : 0), x2 + (horizontal ? 0 : 1), y2 + (horizontal ? 1 : 0));
    }

    // Degradado circular: claro donde pega la luz, el color en el medio y más oscuro en el borde.
    private static RadialGradientPaint Radial(Color color, double centroX, double centroY, float brillo = 0.2f)
    {
        return new RadialGradientPaint
        {
            Center = new Point(centroX, centroY),
            Radius = 0.75,
            GradientStops = new[]
            {
                new PaintGradientStop(0f, color.AddLuminosity(brillo)),
                new PaintGradientStop(0.5f, color),
                new PaintGradientStop(1f, color.AddLuminosity(-0.2f))
            }
        };
    }

    private static LinearGradientPaint Vertical(Color arriba, Color medio, Color abajo)
    {
        return new LinearGradientPaint
        {
            StartPoint = new Point(0.5, 0),
            EndPoint = new Point(0.5, 1),
            GradientStops = new[]
            {
                new PaintGradientStop(0f, arriba),
                new PaintGradientStop(0.55f, medio),
                new PaintGradientStop(1f, abajo)
            }
        };
    }
}
