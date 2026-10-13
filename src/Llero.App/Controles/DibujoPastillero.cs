using Llero.Dominio.Entidades;

namespace Llero.App.Controles;

/// <summary>
/// Dibuja un pastillero visto desde arriba con Microsoft.Maui.Graphics: un contenedor con borde oscuro,
/// una fila de encabezado (con el cuadradito de la esquina, como el pastillero de referencia),
/// una columna de encabezado y la grilla de casilleros con separadores.
/// La grilla sale del modelo: días (7 o 1) por momentos (1 a 4).
/// Además recuerda dónde dibujó cada casillero, para saber cuál se tocó.
/// </summary>
public class DibujoPastillero : IDrawable
{
    // Medidas en dp. Los casilleros miden más de 44 dp para que se puedan tocar cómodamente.
    private const float AltoFilaVertical = 64;
    private const float AltoFilaHorizontal = 76;
    private const float AnchoEncabezadoVertical = 64;
    private const float AnchoEncabezadoHorizontal = 104;
    private const float AltoEncabezadoVertical = 58;
    private const float AltoEncabezadoHorizontal = 44;
    private const float SeparacionTiras = 8;
    private const float Radio = 14;
    private const float GrosorBorde = 2.5f;
    private const float GrosorSeparador = 1.5f;

    private static readonly Color ColorBorde = Color.FromArgb("#262A30");
    private static readonly Color ColorEncabezado = Color.FromArgb("#F5F6F8");
    private static readonly Color ColorCasillero = Colors.White;
    private static readonly Color ColorHoy = Color.FromArgb("#E3F2F0");
    private static readonly Color ColorSeleccion = Color.FromArgb("#C3E4DF");
    private static readonly Color ColorAcento = Color.FromArgb("#0F766E");
    private static readonly Color ColorTexto = Color.FromArgb("#1C2026");
    private static readonly Color ColorTextoSecundario = Color.FromArgb("#545C66");

    // Rectángulo de cada casillero en el último dibujo. List de tuplas: se recorre en orden para el toque.
    private readonly List<(RectF Area, Casillero Casillero)> _areas = new();

    public Pastillero? Pastillero { get; set; }
    public Casillero? CasilleroSeleccionado { get; set; }
    public OrientacionPastillero Orientacion { get; set; }
    public DayOfWeek Hoy { get; set; } = DateTime.Today.DayOfWeek;

    /// <summary>Alto que necesita el dibujo. No depende del ancho: las columnas se reparten el ancho disponible.</summary>
    public static float CalcularAlto(Pastillero? pastillero, OrientacionPastillero orientacion)
    {
        if (pastillero is null)
            return 0;

        var medidas = Medidas.Calcular(pastillero, orientacion, ancho: 0);
        return medidas.AltoTotal + GrosorBorde * 2;
    }

    /// <summary>El casillero que está en ese punto, o null si el punto cae en un encabezado o fuera de la grilla.</summary>
    public Casillero? CasilleroEn(PointF punto)
    {
        foreach (var (area, casillero) in _areas)
        {
            if (area.Contains(punto))
                return casillero;
        }

        return null;
    }

    public void Draw(ICanvas canvas, RectF area)
    {
        _areas.Clear();

        if (Pastillero is null)
            return;

        // Se achica el área para que el borde grueso no quede cortado.
        var contenido = area.Inflate(-GrosorBorde, -GrosorBorde);
        var medidas = Medidas.Calcular(Pastillero, Orientacion, contenido.Width);
        var dias = TextosPastillero.DiasEnOrden(Pastillero);

        // Rectángulo de cada casillero, calculado una sola vez para dibujar y para detectar toques.
        for (int fila = 0; fila < medidas.Filas; fila++)
        {
            for (int columna = 0; columna < medidas.Columnas; columna++)
            {
                var (dia, momento) = Orientacion == OrientacionPastillero.Vertical
                    ? (dias[fila], Pastillero.Momentos[columna])
                    : (dias[columna], Pastillero.Momentos[fila]);

                var casillero = Pastillero.Casilleros.First(c => c.Dia == dia && c.Momento.Identificador == momento.Identificador);
                _areas.Add((medidas.Casillero(contenido, fila, columna), casillero));
            }
        }

        if (Pastillero.Diseno == DisenoPastillero.Tiras)
            DibujarTiras(canvas, contenido, medidas, dias);
        else
            DibujarCaja(canvas, contenido, medidas, dias);
    }

    // Diseños rectangulares: una sola caja con todos los casilleros adentro.
    private void DibujarCaja(ICanvas canvas, RectF contenido, Medidas medidas, IReadOnlyList<DayOfWeek?> dias)
    {
        var caja = new RectF(contenido.X, contenido.Y, contenido.Width, medidas.AltoTotal);

        canvas.SaveState();
        var forma = new PathF();
        forma.AppendRoundedRectangle(caja, Radio);
        canvas.ClipPath(forma);

        canvas.FillColor = ColorCasillero;
        canvas.FillRectangle(caja);

        // Fondo gris de la fila y la columna de encabezado.
        canvas.FillColor = ColorEncabezado;
        canvas.FillRectangle(caja.X, caja.Y, caja.Width, medidas.AltoEncabezado);
        canvas.FillRectangle(caja.X, caja.Y, medidas.AnchoEncabezado, caja.Height);

        DibujarResaltadoDeHoy(canvas, contenido, medidas, dias);
        DibujarCasilleros(canvas);
        DibujarEncabezados(canvas, contenido, medidas, dias);

        // Separadores: líneas oscuras entre todos los casilleros, como las paredes de un pastillero.
        canvas.StrokeColor = ColorBorde;
        canvas.StrokeSize = GrosorSeparador;
        for (int columna = 0; columna < medidas.Columnas; columna++)
        {
            float x = medidas.Casillero(contenido, 0, columna).Left;
            canvas.StrokeSize = columna == 0 ? GrosorBorde : GrosorSeparador;
            canvas.DrawLine(x, caja.Top, x, caja.Bottom);
        }

        for (int fila = 0; fila < medidas.Filas; fila++)
        {
            float y = medidas.Casillero(contenido, fila, 0).Top;
            canvas.StrokeSize = fila == 0 ? GrosorBorde : GrosorSeparador;
            canvas.DrawLine(caja.Left, y, caja.Right, y);
        }

        canvas.RestoreState();

        DibujarSeleccion(canvas);

        canvas.StrokeColor = ColorBorde;
        canvas.StrokeSize = GrosorBorde;
        canvas.DrawRoundedRectangle(caja, Radio);

        DibujarCuadradoDeEsquina(canvas, new RectF(caja.X, caja.Y, medidas.AnchoEncabezado, medidas.AltoEncabezado));
    }

    // Diseño en tiras: cada día es una tira separada, como los pastilleros que se desarman por día.
    private void DibujarTiras(ICanvas canvas, RectF contenido, Medidas medidas, IReadOnlyList<DayOfWeek?> dias)
    {
        bool vertical = Orientacion == OrientacionPastillero.Vertical;
        int cantidadTiras = vertical ? medidas.Filas : medidas.Columnas;
        int casillerosPorTira = vertical ? medidas.Columnas : medidas.Filas;

        DibujarResaltadoDeHoy(canvas, contenido, medidas, dias);
        DibujarEncabezados(canvas, contenido, medidas, dias);

        for (int tira = 0; tira < cantidadTiras; tira++)
        {
            var primero = vertical ? medidas.Casillero(contenido, tira, 0) : medidas.Casillero(contenido, 0, tira);
            var ultimo = vertical
                ? medidas.Casillero(contenido, tira, casillerosPorTira - 1)
                : medidas.Casillero(contenido, casillerosPorTira - 1, tira);
            var rectTira = new RectF(primero.Left, primero.Top, ultimo.Right - primero.Left, ultimo.Bottom - primero.Top);

            canvas.FillColor = dias[tira] == Hoy ? ColorHoy : ColorCasillero;
            canvas.FillRoundedRectangle(rectTira, 10);

            canvas.StrokeColor = ColorBorde;
            canvas.StrokeSize = GrosorSeparador;
            for (int i = 1; i < casillerosPorTira; i++)
            {
                var casillero = vertical ? medidas.Casillero(contenido, tira, i) : medidas.Casillero(contenido, i, tira);
                if (vertical)
                    canvas.DrawLine(casillero.Left, casillero.Top, casillero.Left, casillero.Bottom);
                else
                    canvas.DrawLine(casillero.Left, casillero.Top, casillero.Right, casillero.Top);
            }
        }

        DibujarCasilleros(canvas);
        DibujarSeleccion(canvas);

        canvas.StrokeColor = ColorBorde;
        canvas.StrokeSize = GrosorBorde;
        for (int tira = 0; tira < cantidadTiras; tira++)
        {
            var primero = vertical ? medidas.Casillero(contenido, tira, 0) : medidas.Casillero(contenido, 0, tira);
            var ultimo = vertical
                ? medidas.Casillero(contenido, tira, casillerosPorTira - 1)
                : medidas.Casillero(contenido, casillerosPorTira - 1, tira);
            canvas.DrawRoundedRectangle(new RectF(primero.Left, primero.Top, ultimo.Right - primero.Left, ultimo.Bottom - primero.Top), 10);
        }
    }

    // El día de hoy se pinta de verde muy suave y su nombre va en negrita (no depende solo del color).
    private void DibujarResaltadoDeHoy(ICanvas canvas, RectF contenido, Medidas medidas, IReadOnlyList<DayOfWeek?> dias)
    {
        if (Pastillero?.Modalidad != ModalidadPastillero.Semanal)
            return;

        int indiceHoy = dias.ToList().IndexOf(Hoy);
        if (indiceHoy < 0)
            return;

        canvas.FillColor = ColorHoy;
        if (Orientacion == OrientacionPastillero.Vertical)
        {
            var celda = medidas.Casillero(contenido, indiceHoy, 0);
            canvas.FillRectangle(contenido.X, celda.Y, contenido.Width, celda.Height);
        }
        else
        {
            var celda = medidas.Casillero(contenido, 0, indiceHoy);
            canvas.FillRectangle(celda.X, contenido.Y, celda.Width, medidas.AltoTotal);
        }
    }

    private void DibujarEncabezados(ICanvas canvas, RectF contenido, Medidas medidas, IReadOnlyList<DayOfWeek?> dias)
    {
        if (Pastillero is null)
            return;

        var momentos = Pastillero.Momentos;
        bool vertical = Orientacion == OrientacionPastillero.Vertical;

        // Fila de arriba: momentos (vertical) o días (horizontal).
        for (int columna = 0; columna < medidas.Columnas; columna++)
        {
            var celda = medidas.Casillero(contenido, 0, columna);
            var rect = new RectF(celda.X, contenido.Y, celda.Width, medidas.AltoEncabezado);

            if (vertical)
                DibujarEtiquetaMomento(canvas, rect, momentos[columna]);
            else
                DibujarEtiquetaDia(canvas, rect, dias[columna]);
        }

        // Columna de la izquierda: días (vertical) o momentos (horizontal).
        for (int fila = 0; fila < medidas.Filas; fila++)
        {
            var celda = medidas.Casillero(contenido, fila, 0);
            var rect = new RectF(contenido.X, celda.Y, medidas.AnchoEncabezado, celda.Height);

            if (vertical)
                DibujarEtiquetaDia(canvas, rect, dias[fila]);
            else
                DibujarEtiquetaMomento(canvas, rect, momentos[fila]);
        }
    }

    private void DibujarEtiquetaDia(ICanvas canvas, RectF rect, DayOfWeek? dia)
    {
        bool esHoy = dia == Hoy && Pastillero?.Modalidad == ModalidadPastillero.Semanal;

        canvas.Font = esHoy ? Microsoft.Maui.Graphics.Font.DefaultBold : Microsoft.Maui.Graphics.Font.Default;
        canvas.FontSize = 15;
        canvas.FontColor = esHoy ? ColorAcento : ColorTexto;

        if (esHoy)
        {
            var mitadSuperior = new RectF(rect.X, rect.Y + 4, rect.Width, rect.Height / 2 - 2);
            var mitadInferior = new RectF(rect.X, rect.Center.Y, rect.Width, rect.Height / 2 - 6);
            canvas.DrawString(TextosPastillero.AbreviaturaDia(dia), mitadSuperior, HorizontalAlignment.Center, VerticalAlignment.Bottom);
            canvas.FontSize = 11;
            canvas.DrawString("HOY", mitadInferior, HorizontalAlignment.Center, VerticalAlignment.Top);
        }
        else
        {
            canvas.DrawString(TextosPastillero.AbreviaturaDia(dia), rect, HorizontalAlignment.Center, VerticalAlignment.Center);
        }
    }

    private static void DibujarEtiquetaMomento(ICanvas canvas, RectF rect, Momento momento)
    {
        var arriba = new RectF(rect.X + 2, rect.Y + 4, rect.Width - 4, rect.Height / 2 - 2);
        var abajo = new RectF(rect.X + 2, rect.Center.Y, rect.Width - 4, rect.Height / 2 - 4);

        canvas.Font = Microsoft.Maui.Graphics.Font.DefaultBold;
        canvas.FontSize = 13;
        canvas.FontColor = ColorTexto;
        canvas.DrawString(TextosPastillero.NombreMomento(momento.Identificador), arriba, HorizontalAlignment.Center, VerticalAlignment.Bottom);

        canvas.Font = Microsoft.Maui.Graphics.Font.Default;
        canvas.FontColor = ColorTextoSecundario;
        canvas.DrawString(TextosPastillero.Hora(momento.HoraConfigurada), abajo, HorizontalAlignment.Center, VerticalAlignment.Top);
    }

    // El cuadradito de la esquina superior izquierda, tomado del pastillero de referencia.
    private static void DibujarCuadradoDeEsquina(ICanvas canvas, RectF esquina)
    {
        float lado = Math.Min(esquina.Width, esquina.Height) * 0.36f;
        var cuadrado = new RectF(esquina.Center.X - lado / 2, esquina.Center.Y - lado / 2, lado, lado);

        canvas.FillColor = Colors.White;
        canvas.FillRoundedRectangle(cuadrado, 3);
        canvas.StrokeColor = ColorBorde;
        canvas.StrokeSize = GrosorSeparador;
        canvas.DrawRoundedRectangle(cuadrado, 3);
    }

    private void DibujarCasilleros(ICanvas canvas)
    {
        foreach (var (area, casillero) in _areas)
        {
            if (casillero.Medicamentos.Count == 0)
                continue;

            if (Pastillero?.Diseno == DisenoPastillero.RectangularTexto)
                DibujarNombres(canvas, area.Inflate(-6, -6), casillero.Medicamentos);
            else
                DibujarPastillas(canvas, area.Inflate(-6, -6), casillero.Medicamentos);
        }
    }

    // El seleccionado lleva un marco grueso de acento: se distingue por el grosor, no solo por el color.
    private void DibujarSeleccion(ICanvas canvas)
    {
        foreach (var (area, casillero) in _areas)
        {
            if (!ReferenceEquals(casillero, CasilleroSeleccionado))
                continue;

            var marco = area.Inflate(-3, -3);
            canvas.StrokeColor = ColorAcento;
            canvas.StrokeSize = 3.5f;
            canvas.DrawRoundedRectangle(marco, 6);
        }
    }

    // Diseño con íconos: cada medicamento se dibuja con su forma y su color.
    private static void DibujarPastillas(ICanvas canvas, RectF area, IReadOnlyList<Medicamento> medicamentos)
    {
        const float Espacio = 4;
        float alto = Math.Min(16, (area.Height - Espacio) / 2);

        // Se reservan hasta 2 renglones de pastillas; si no entran todas, se muestra "+N".
        float anchoMaximo = alto * 2.1f;
        int porRenglon = Math.Max(1, (int)((area.Width + Espacio) / (anchoMaximo + Espacio)));
        int capacidad = porRenglon * 2;
        bool sobran = medicamentos.Count > capacidad;
        int aDibujar = sobran ? capacidad - 1 : medicamentos.Count;
        int renglones = (aDibujar + (sobran ? 1 : 0) + porRenglon - 1) / porRenglon;

        float altoTotal = renglones * alto + (renglones - 1) * Espacio;
        float y = area.Center.Y - altoTotal / 2;

        for (int i = 0; i < aDibujar; i++)
        {
            int renglon = i / porRenglon;
            int enRenglon = Math.Min(porRenglon, aDibujar + (sobran ? 1 : 0) - renglon * porRenglon);
            int posicion = i % porRenglon;
            float anchoRenglon = enRenglon * anchoMaximo + (enRenglon - 1) * Espacio;
            float centroX = area.Center.X - anchoRenglon / 2 + posicion * (anchoMaximo + Espacio) + anchoMaximo / 2;
            float centroY = y + renglon * (alto + Espacio) + alto / 2;

            DibujarPastilla(canvas, medicamentos[i], centroX, centroY, alto);
        }

        if (sobran)
        {
            int indice = aDibujar;
            int renglon = indice / porRenglon;
            int posicion = indice % porRenglon;
            int enRenglon = Math.Min(porRenglon, aDibujar + 1 - renglon * porRenglon);
            float anchoRenglon = enRenglon * anchoMaximo + (enRenglon - 1) * Espacio;
            float x = area.Center.X - anchoRenglon / 2 + posicion * (anchoMaximo + Espacio);

            canvas.Font = Microsoft.Maui.Graphics.Font.DefaultBold;
            canvas.FontSize = 12;
            canvas.FontColor = ColorTexto;
            canvas.DrawString($"+{medicamentos.Count - aDibujar}", new RectF(x, y + renglon * (alto + Espacio), anchoMaximo, alto),
                HorizontalAlignment.Center, VerticalAlignment.Center);
        }
    }

    private static void DibujarPastilla(ICanvas canvas, Medicamento medicamento, float centroX, float centroY, float alto)
    {
        var color = Color.FromArgb(medicamento.Color);

        float ancho = medicamento.Forma switch
        {
            FormaMedicamento.Redonda => alto,
            FormaMedicamento.Ovalada => alto * 1.45f,
            FormaMedicamento.Oblonga => alto * 1.9f,
            FormaMedicamento.Capsula => alto * 2.1f,
            _ => alto
        };
        var rect = new RectF(centroX - ancho / 2, centroY - alto / 2, ancho, alto);

        canvas.FillColor = color;
        canvas.StrokeColor = ColorBorde;
        canvas.StrokeSize = 1.2f;

        switch (medicamento.Forma)
        {
            case FormaMedicamento.Redonda:
            case FormaMedicamento.Ovalada:
                canvas.FillEllipse(rect);
                canvas.DrawEllipse(rect);
                break;

            case FormaMedicamento.Capsula:
                // Mitad de color y mitad blanca, como una cápsula real.
                canvas.FillColor = Colors.White;
                canvas.FillRoundedRectangle(rect, alto / 2);
                canvas.SaveState();
                canvas.ClipRectangle(rect.X, rect.Y, rect.Width / 2, rect.Height);
                canvas.FillColor = color;
                canvas.FillRoundedRectangle(rect, alto / 2);
                canvas.RestoreState();
                canvas.DrawRoundedRectangle(rect, alto / 2);
                canvas.DrawLine(rect.Center.X, rect.Top, rect.Center.X, rect.Bottom);
                break;

            case FormaMedicamento.Oblonga:
                canvas.FillRoundedRectangle(rect, alto / 2.5f);
                canvas.DrawRoundedRectangle(rect, alto / 2.5f);
                break;

            default:
                canvas.FillRoundedRectangle(rect, 3);
                canvas.DrawRoundedRectangle(rect, 3);
                break;
        }
    }

    // Diseño con texto: el nombre de cada medicamento, un renglón por medicamento.
    private static void DibujarNombres(ICanvas canvas, RectF area, IReadOnlyList<Medicamento> medicamentos)
    {
        const float AltoRenglon = 15;
        int entran = Math.Max(1, (int)(area.Height / AltoRenglon));
        bool sobran = medicamentos.Count > entran;
        int aEscribir = sobran ? entran - 1 : medicamentos.Count;

        canvas.Font = Microsoft.Maui.Graphics.Font.Default;
        canvas.FontSize = 12;
        canvas.FontColor = ColorTexto;

        float altoTexto = (aEscribir + (sobran ? 1 : 0)) * AltoRenglon;
        float y = area.Center.Y - altoTexto / 2;

        for (int i = 0; i < aEscribir; i++)
        {
            canvas.DrawString(medicamentos[i].Nombre, new RectF(area.X, y + i * AltoRenglon, area.Width, AltoRenglon),
                HorizontalAlignment.Center, VerticalAlignment.Center, TextFlow.ClipBounds);
        }

        if (sobran)
        {
            canvas.Font = Microsoft.Maui.Graphics.Font.DefaultBold;
            canvas.DrawString($"+{medicamentos.Count - aEscribir} más", new RectF(area.X, y + aEscribir * AltoRenglon, area.Width, AltoRenglon),
                HorizontalAlignment.Center, VerticalAlignment.Center);
        }
    }

    /// <summary>
    /// Medidas de la grilla. Una sola fórmula para dibujar, detectar toques y calcular el alto,
    /// así las tres cosas siempre coinciden.
    /// </summary>
    private readonly record struct Medidas(
        int Filas, int Columnas,
        float AnchoEncabezado, float AltoEncabezado,
        float AnchoCasillero, float AltoCasillero,
        float SeparacionFilas, float SeparacionColumnas)
    {
        public float AltoTotal => AltoEncabezado + Filas * (AltoCasillero + SeparacionFilas);

        public static Medidas Calcular(Pastillero pastillero, OrientacionPastillero orientacion, float ancho)
        {
            bool vertical = orientacion == OrientacionPastillero.Vertical;
            int dias = pastillero.Modalidad == ModalidadPastillero.Semanal ? 7 : 1;
            int momentos = pastillero.Momentos.Count;
            int filas = vertical ? dias : momentos;
            int columnas = vertical ? momentos : dias;

            // En el diseño en tiras se separan los días: filas en vertical, columnas en horizontal.
            float separacion = pastillero.Diseno == DisenoPastillero.Tiras ? SeparacionTiras : 0;
            float separacionFilas = vertical ? separacion : 0;
            float separacionColumnas = vertical ? 0 : separacion;

            float anchoEncabezado = vertical ? AnchoEncabezadoVertical : AnchoEncabezadoHorizontal;
            float altoEncabezado = vertical ? AltoEncabezadoVertical : AltoEncabezadoHorizontal;
            float anchoCasillero = Math.Max(0, (ancho - anchoEncabezado - columnas * separacionColumnas) / columnas);
            float altoCasillero = vertical ? AltoFilaVertical : AltoFilaHorizontal;

            return new Medidas(filas, columnas, anchoEncabezado, altoEncabezado, anchoCasillero, altoCasillero, separacionFilas, separacionColumnas);
        }

        public RectF Casillero(RectF contenido, int fila, int columna)
        {
            float x = contenido.X + AnchoEncabezado + SeparacionColumnas + columna * (AnchoCasillero + SeparacionColumnas);
            float y = contenido.Y + AltoEncabezado + SeparacionFilas + fila * (AltoCasillero + SeparacionFilas);
            return new RectF(x, y, AnchoCasillero, AltoCasillero);
        }
    }
}
