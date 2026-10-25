using Llero.Dominio.Entidades;

namespace Llero.App.Controles;

/// <summary>
/// Dibuja el pastillero visto desde arriba con Microsoft.Maui.Graphics, como en el diseño de Figma:
/// cada día es una bandeja de un color suave con sus cajitas (una por momento del día), los horarios
/// van al costado y el día de hoy lleva un borde verde. La grilla sale del modelo: días (7 o 1) por
/// momentos (1 a 4). Si el pastillero tiene una distribución personalizada (<see cref="Grilla"/>), dibuja en
/// cambio la grilla física con cada cajita en el lugar que indicó la API y los lugares libres vacíos.
/// Además recuerda dónde dibujó cada cajita, para saber cuál se tocó.
/// </summary>
public class DibujoPastillero : IDrawable
{
    private const float Radio = 26;
    private const float RadioBandeja = 16;
    private const float RadioCajita = 12;

    // El alto se calcula sobre este ancho, así no depende del ancho real del control.
    private const float AnchoReferencia = 360;

    // Un color suave por día, de lunes a domingo (el diario usa el primero).
    private static readonly (Color Bandeja, Color Cajita)[] ColoresDias =
    {
        (Color.FromArgb("#DDF3EC"), Color.FromArgb("#C8EBE1")),
        (Color.FromArgb("#D3EEF0"), Color.FromArgb("#BCE4E7")),
        (Color.FromArgb("#FCF0CF"), Color.FromArgb("#F8E3AE")),
        (Color.FromArgb("#FDE5D3"), Color.FromArgb("#FAD3B6")),
        (Color.FromArgb("#FCDDDD"), Color.FromArgb("#F8C8C8")),
        (Color.FromArgb("#ECE6FA"), Color.FromArgb("#DCD2F6")),
        (Color.FromArgb("#DEEBFB"), Color.FromArgb("#C9DDF8"))
    };

    private static readonly Color ColorCaja = Colors.White;
    private static readonly Color ColorBordeCaja = Color.FromArgb("#F0ECE6");
    private static readonly Color ColorHoy = Color.FromArgb("#0E7F74");
    private static readonly Color ColorSeleccion = Color.FromArgb("#10324A");
    private static readonly Color ColorTexto = Color.FromArgb("#10324A");
    private static readonly Color ColorTextoSecundario = Color.FromArgb("#4A5D6B");
    private static readonly Color ColorLugarLibre = Color.FromArgb("#F7F4EF");
    private static readonly Color ColorBordeLibre = Color.FromArgb("#CFC8BF");

    private static readonly Microsoft.Maui.Graphics.Font FuenteFuerte = new("Nunito-ExtraBold.ttf");
    private static readonly Microsoft.Maui.Graphics.Font FuenteNormal = new("Nunito-Bold.ttf");

    // Rectángulo de cada cajita en el último dibujo. List de tuplas: se recorre en orden para el toque.
    private readonly List<(RectF Area, Casillero Casillero)> _areas = new();

    public Pastillero? Pastillero { get; set; }
    public Casillero? CasilleroSeleccionado { get; set; }

    /// <summary>La distribución personalizada que devolvió la API, o null para dibujar el pastillero de siempre.</summary>
    public GrillaPastillero? Grilla { get; set; }
    public OrientacionPastillero Orientacion { get; set; } = OrientacionPastillero.Horizontal;
    public DateTime Hoy { get; set; } = DateTime.Today;

    /// <summary>Alto que necesita el dibujo. No depende del ancho: las bandejas se reparten el ancho disponible.</summary>
    public static float CalcularAlto(Pastillero? pastillero, OrientacionPastillero orientacion, GrillaPastillero? grilla = null)
    {
        if (pastillero is null)
            return 0;

        // + 8: el margen que deja Draw alrededor para la sombra y el borde de hoy.
        if (grilla is not null)
            return DisposicionGrilla.Calcular(grilla, new RectF(0, 0, AnchoReferencia, 0)).Alto + 8;

        return Disposicion.Calcular(pastillero, orientacion, new RectF(0, 0, AnchoReferencia, 0)).Alto + 8;
    }

    /// <summary>La cajita que está en ese punto, o null si el punto cae en un encabezado o fuera de la grilla.</summary>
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

        // Se deja un margen para que la sombra y el borde de hoy no queden cortados.
        var contenido = area.Inflate(-4, -4);
        if (Grilla is not null)
        {
            DibujarGrilla(canvas, contenido, Pastillero, Grilla);
            return;
        }

        var disposicion = Disposicion.Calcular(Pastillero, Orientacion, contenido);
        var dias = TextosPastillero.DiasEnOrden(Pastillero);
        var lunes = Hoy.AddDays(-(((int)Hoy.DayOfWeek + 6) % 7));

        // En los diseños rectangulares las bandejas van dentro de una caja blanca; en "Tiras" quedan sueltas.
        if (Pastillero.Diseno != DisenoPastillero.Tiras)
        {
            var caja = new RectF(contenido.X, contenido.Y, contenido.Width, disposicion.Alto);
            canvas.SetShadow(new SizeF(0, 6), 18, Color.FromRgba(16, 50, 74, 20));
            canvas.FillColor = ColorCaja;
            canvas.FillRoundedRectangle(caja, Radio);
            canvas.SetShadow(SizeF.Zero, 0, null);
            canvas.StrokeColor = ColorBordeCaja;
            canvas.StrokeSize = 1.5f;
            canvas.DrawRoundedRectangle(caja, Radio);
        }

        for (int i = 0; i < dias.Count; i++)
        {
            var dia = dias[i];
            var colores = ColoresDias[dia is null ? 0 : i % ColoresDias.Length];
            var bandeja = disposicion.Bandejas[i];
            bool esHoy = dia == Hoy.DayOfWeek;

            if (Pastillero.Diseno == DisenoPastillero.Tiras)
                canvas.SetShadow(new SizeF(0, 3), 8, Color.FromRgba(16, 50, 74, 26));
            canvas.FillColor = colores.Bandeja;
            canvas.FillRoundedRectangle(bandeja, RadioBandeja);
            canvas.SetShadow(SizeF.Zero, 0, null);

            DibujarEncabezadoDia(canvas, disposicion.EncabezadosDias[i], dia, dia is null ? null : lunes.AddDays(i), esHoy);

            for (int j = 0; j < Pastillero.Momentos.Count; j++)
            {
                var momento = Pastillero.Momentos[j];
                var casillero = Pastillero.Casilleros.First(c => c.Dia == dia && c.Momento.Parte == momento.Parte);
                var rect = disposicion.Cajitas[i][j];
                _areas.Add((rect, casillero));

                canvas.FillColor = colores.Cajita;
                canvas.FillRoundedRectangle(rect, RadioCajita);

                if (Pastillero.Diseno == DisenoPastillero.RectangularTexto)
                    DibujarNombres(canvas, rect, casillero.Medicamentos);
                else
                    DibujarPastillas(canvas, rect, casillero.Medicamentos);

                // La seleccionada lleva un marco grueso oscuro: se distingue por el grosor, no solo por el color.
                if (ReferenceEquals(casillero, CasilleroSeleccionado))
                {
                    canvas.StrokeColor = ColorSeleccion;
                    canvas.StrokeSize = 2.5f;
                    canvas.DrawRoundedRectangle(rect.Inflate(-1.25f, -1.25f), RadioCajita - 1);
                }
            }

            // Hoy: borde verde alrededor de la bandeja, además del texto "Hoy" en el encabezado.
            if (esHoy && Pastillero.Modalidad == ModalidadPastillero.Semanal)
            {
                canvas.StrokeColor = ColorHoy;
                canvas.StrokeSize = 3;
                canvas.DrawRoundedRectangle(bandeja.Inflate(1.5f, 1.5f), RadioBandeja + 1.5f);
            }
        }

        for (int j = 0; j < Pastillero.Momentos.Count; j++)
            DibujarEtiquetaMomento(canvas, disposicion.EtiquetasMomentos[j], Pastillero.Momentos[j]);
    }

    // Distribución personalizada: el pastillero físico visto desde arriba, con sus filas y columnas. Como los días
    // y momentos no siguen una fila o columna fija, cada cajita lleva escrito su día y su hora. Los lugares libres
    // van vacíos, con la palabra "Libre", y no se agregan a _areas: así no se pueden tocar ni reciben pastillas.
    private void DibujarGrilla(ICanvas canvas, RectF contenido, Pastillero pastillero, GrillaPastillero grilla)
    {
        var disposicion = DisposicionGrilla.Calcular(grilla, contenido);
        var dias = TextosPastillero.DiasEnOrden(pastillero).ToList();

        canvas.SetShadow(new SizeF(0, 6), 18, Color.FromRgba(16, 50, 74, 20));
        canvas.FillColor = ColorCaja;
        canvas.FillRoundedRectangle(disposicion.Caja, Radio);
        canvas.SetShadow(SizeF.Zero, 0, null);
        canvas.StrokeColor = ColorBordeCaja;
        canvas.StrokeSize = 1.5f;
        canvas.DrawRoundedRectangle(disposicion.Caja, Radio);

        for (int fila = 0; fila < grilla.Filas; fila++)
        {
            for (int columna = 0; columna < grilla.Columnas; columna++)
            {
                var rect = disposicion.Lugar(fila, columna);
                var casillero = grilla.CasilleroEn(fila, columna);
                if (casillero is null)
                    DibujarLugarLibre(canvas, rect);
                else
                    DibujarCasilleroDeGrilla(canvas, rect, pastillero, casillero, dias.IndexOf(casillero.Dia));
            }
        }
    }

    private void DibujarCasilleroDeGrilla(ICanvas canvas, RectF rect, Pastillero pastillero, Casillero casillero, int indiceDia)
    {
        _areas.Add((rect, casillero));
        bool esHoy = pastillero.Modalidad == ModalidadPastillero.Semanal && casillero.Dia == Hoy.DayOfWeek;

        canvas.FillColor = ColoresDias[Math.Max(0, indiceDia) % ColoresDias.Length].Cajita;
        canvas.FillRoundedRectangle(rect, RadioCajita);

        // Arriba, el día (o el momento, si es diario) y la hora: la cajita se reconoce sin depender del color.
        string arriba = casillero.Dia is null
            ? TextosPastillero.NombreMomento(casillero.Momento.Parte)[..3]
            : esHoy ? "Hoy" : TextosPastillero.AbreviaturaDia(casillero.Dia);
        canvas.Font = FuenteFuerte;
        canvas.FontSize = 11;
        canvas.FontColor = esHoy ? ColorHoy : ColorTexto;
        canvas.DrawString(arriba, new RectF(rect.X, rect.Y + 3, rect.Width, 14), HorizontalAlignment.Center, VerticalAlignment.Center);
        canvas.Font = FuenteNormal;
        canvas.FontSize = 10;
        canvas.FontColor = ColorTextoSecundario;
        canvas.DrawString(TextosPastillero.Hora(casillero.Momento.HoraConfigurada), new RectF(rect.X, rect.Y + 16, rect.Width, 13),
            HorizontalAlignment.Center, VerticalAlignment.Center);

        var lugarPastillas = new RectF(rect.X, rect.Y + DisposicionGrilla.AltoEtiqueta, rect.Width, rect.Height - DisposicionGrilla.AltoEtiqueta);
        if (pastillero.Diseno == DisenoPastillero.RectangularTexto)
            DibujarNombres(canvas, lugarPastillas, casillero.Medicamentos);
        else
            DibujarPastillas(canvas, lugarPastillas, casillero.Medicamentos);

        // La seleccionada lleva el marco grueso oscuro; la de hoy, uno verde más fino (además del texto "Hoy").
        if (ReferenceEquals(casillero, CasilleroSeleccionado))
        {
            canvas.StrokeColor = ColorSeleccion;
            canvas.StrokeSize = 2.5f;
            canvas.DrawRoundedRectangle(rect.Inflate(-1.25f, -1.25f), RadioCajita - 1);
        }
        else if (esHoy)
        {
            canvas.StrokeColor = ColorHoy;
            canvas.StrokeSize = 2;
            canvas.DrawRoundedRectangle(rect.Inflate(-1, -1), RadioCajita - 1);
        }
    }

    private static void DibujarLugarLibre(ICanvas canvas, RectF rect)
    {
        canvas.FillColor = ColorLugarLibre;
        canvas.FillRoundedRectangle(rect, RadioCajita);
        canvas.StrokeColor = ColorBordeLibre;
        canvas.StrokeSize = 1.5f;
        canvas.StrokeDashPattern = new float[] { 4, 3 };
        canvas.DrawRoundedRectangle(rect.Inflate(-0.75f, -0.75f), RadioCajita);
        canvas.StrokeDashPattern = null;

        canvas.Font = FuenteNormal;
        canvas.FontSize = 11;
        canvas.FontColor = ColorTextoSecundario;
        canvas.DrawString("Libre", rect, HorizontalAlignment.Center, VerticalAlignment.Center);
    }

    private void DibujarEncabezadoDia(ICanvas canvas, RectF rect, DayOfWeek? dia, DateTime? fecha, bool esHoy)
    {
        canvas.FontColor = esHoy ? ColorHoy : ColorTexto;
        canvas.Font = FuenteFuerte;

        string nombre = TextosPastillero.AbreviaturaDia(dia);
        string segunda = fecha is null ? string.Empty : fecha.Value.Day.ToString();
        if (esHoy)
            segunda = "Hoy";

        if (Orientacion == OrientacionPastillero.Horizontal)
        {
            canvas.FontSize = 13;
            canvas.DrawString(nombre, new RectF(rect.X, rect.Y + 6, rect.Width, rect.Height / 2 - 4), HorizontalAlignment.Center, VerticalAlignment.Bottom);
            canvas.FontSize = esHoy ? 13 : 15;
            canvas.DrawString(segunda, new RectF(rect.X, rect.Center.Y + 1, rect.Width, rect.Height / 2 - 6), HorizontalAlignment.Center, VerticalAlignment.Top);
        }
        else
        {
            canvas.FontSize = 14;
            canvas.DrawString(nombre, new RectF(rect.X, rect.Y + 4, rect.Width, rect.Height / 2 - 2), HorizontalAlignment.Center, VerticalAlignment.Bottom);
            canvas.FontSize = esHoy ? 12 : 14;
            canvas.DrawString(segunda, new RectF(rect.X, rect.Center.Y + 1, rect.Width, rect.Height / 2 - 5), HorizontalAlignment.Center, VerticalAlignment.Top);
        }
    }

    private static void DibujarEtiquetaMomento(ICanvas canvas, RectF rect, Momento momento)
    {
        canvas.Font = FuenteFuerte;
        canvas.FontSize = 12;
        canvas.FontColor = ColorTexto;
        canvas.DrawString(TextosPastillero.NombreMomento(momento.Parte),
            new RectF(rect.X - 4, rect.Y, rect.Width + 8, rect.Height / 2 - 1), HorizontalAlignment.Center, VerticalAlignment.Bottom);

        canvas.Font = FuenteNormal;
        canvas.FontSize = 13;
        canvas.FontColor = ColorTextoSecundario;
        canvas.DrawString(TextosPastillero.Hora(momento.HoraConfigurada),
            new RectF(rect.X - 4, rect.Center.Y + 1, rect.Width + 8, rect.Height / 2 - 1), HorizontalAlignment.Center, VerticalAlignment.Top);
    }

    // Diseños con íconos: las pastillas apiladas en la cajita. Si no entran todas, se muestra "+N".
    private static void DibujarPastillas(ICanvas canvas, RectF rect, IReadOnlyList<Medicamento> medicamentos)
    {
        if (medicamentos.Count == 0)
            return;

        var area = rect.Inflate(-3, -4);
        float alto = Math.Min(14, area.Width * 0.42f);
        float altoRenglon = alto + 7;
        float anchoLugar = alto * 2f + 3;

        int porRenglon = Math.Max(1, (int)(area.Width / anchoLugar));
        int renglones = Math.Max(1, (int)(area.Height / altoRenglon));
        int capacidad = porRenglon * renglones;
        bool sobran = medicamentos.Count > capacidad;
        int aDibujar = sobran ? capacidad - 1 : medicamentos.Count;
        int lugares = aDibujar + (sobran ? 1 : 0);
        int renglonesUsados = (lugares + porRenglon - 1) / porRenglon;

        float y0 = area.Center.Y - renglonesUsados * altoRenglon / 2 + altoRenglon / 2;
        for (int k = 0; k < lugares; k++)
        {
            int renglon = k / porRenglon;
            int enRenglon = Math.Min(porRenglon, lugares - renglon * porRenglon);
            float x0 = area.Center.X - enRenglon * anchoLugar / 2 + anchoLugar / 2;
            float cx = x0 + (k % porRenglon) * anchoLugar;
            float cy = y0 + renglon * altoRenglon;

            if (k < aDibujar)
            {
                var medicamento = medicamentos[k];
                // Las alargadas, inclinadas, ocupan más: se achican un poco para que no se salgan.
                float altoPastilla = Math.Min(alto, (area.Width - 2) / (DibujoPastilla.Proporcion(medicamento.Forma) * 0.85f));
                DibujoPastilla.Dibujar(canvas, medicamento, cx, cy, altoPastilla);
            }
            else
            {
                canvas.Font = FuenteFuerte;
                canvas.FontSize = 11;
                canvas.FontColor = ColorTexto;
                canvas.DrawString($"+{medicamentos.Count - aDibujar}", new RectF(cx - anchoLugar / 2, cy - altoRenglon / 2, anchoLugar, altoRenglon),
                    HorizontalAlignment.Center, VerticalAlignment.Center);
            }
        }
    }

    // Diseño con texto: el comienzo del nombre de cada medicamento, un renglón por medicamento.
    private static void DibujarNombres(ICanvas canvas, RectF rect, IReadOnlyList<Medicamento> medicamentos)
    {
        if (medicamentos.Count == 0)
            return;

        const float AltoRenglon = 14;
        var area = rect.Inflate(-2, -4);
        int entran = Math.Max(1, (int)(area.Height / AltoRenglon));
        bool sobran = medicamentos.Count > entran;
        int aEscribir = sobran ? entran - 1 : medicamentos.Count;
        int letras = Math.Max(3, (int)(area.Width / 7));

        canvas.Font = FuenteFuerte;
        canvas.FontSize = 11;
        canvas.FontColor = ColorTexto;
        float y = area.Center.Y - (aEscribir + (sobran ? 1 : 0)) * AltoRenglon / 2;

        for (int k = 0; k < aEscribir; k++)
        {
            string nombre = medicamentos[k].Nombre;
            if (nombre.Length > letras)
                nombre = nombre[..letras];
            canvas.DrawString(nombre, new RectF(area.X, y + k * AltoRenglon, area.Width, AltoRenglon), HorizontalAlignment.Center, VerticalAlignment.Center);
        }

        if (sobran)
            canvas.DrawString($"+{medicamentos.Count - aEscribir}", new RectF(area.X, y + aEscribir * AltoRenglon, area.Width, AltoRenglon), HorizontalAlignment.Center, VerticalAlignment.Center);
    }

    /// <summary>
    /// Dónde va cada lugar de la grilla personalizada. Como en <see cref="Disposicion"/>, la misma cuenta sirve
    /// para dibujar, detectar toques y calcular el alto. Solo reparte el espacio: qué casillero va en cada
    /// lugar ya viene decidido en la <see cref="GrillaPastillero"/>.
    /// </summary>
    private sealed class DisposicionGrilla
    {
        public const float AltoEtiqueta = 30;
        private const float Margen = 10, Separacion = 5, AltoMinimoLugar = 76;

        private float _x0, _y0, _anchoLugar, _altoLugar;

        public RectF Caja { get; private set; }
        public float Alto { get; private set; }

        public static DisposicionGrilla Calcular(GrillaPastillero grilla, RectF area)
        {
            float AnchoLugar(float ancho) => (ancho - 2 * Margen - (grilla.Columnas - 1) * Separacion) / grilla.Columnas;

            // El alto sale del ancho de referencia: si es cuadrado los lugares son cuadrados, y nunca menos que el mínimo.
            float altoLugar = grilla.Forma == FormaPastillero.Cuadrada
                ? Math.Max(AltoMinimoLugar, AnchoLugar(AnchoReferencia))
                : AltoMinimoLugar;
            float alto = 2 * Margen + grilla.Filas * altoLugar + (grilla.Filas - 1) * Separacion;

            return new DisposicionGrilla
            {
                _x0 = area.X + Margen,
                _y0 = area.Y + Margen,
                _anchoLugar = AnchoLugar(area.Width),
                _altoLugar = altoLugar,
                Caja = new RectF(area.X, area.Y, area.Width, alto),
                Alto = alto
            };
        }

        public RectF Lugar(int fila, int columna) => new(
            _x0 + columna * (_anchoLugar + Separacion), _y0 + fila * (_altoLugar + Separacion), _anchoLugar, _altoLugar);
    }

    /// <summary>
    /// Dónde va cada parte del pastillero. Una sola cuenta para dibujar, detectar toques y calcular el alto,
    /// así las tres cosas siempre coinciden.
    /// </summary>
    private sealed class Disposicion
    {
        public List<RectF> Bandejas { get; } = new();
        public List<RectF> EncabezadosDias { get; } = new();
        public List<RectF[]> Cajitas { get; } = new();
        public List<RectF> EtiquetasMomentos { get; } = new();
        public float Alto { get; private set; }

        public static Disposicion Calcular(Pastillero pastillero, OrientacionPastillero orientacion, RectF area)
        {
            int dias = pastillero.Modalidad == ModalidadPastillero.Semanal ? 7 : 1;
            int momentos = pastillero.Momentos.Count;
            return orientacion == OrientacionPastillero.Horizontal
                ? DiasEnColumnas(dias, momentos, area)
                : DiasEnFilas(dias, momentos, area);
        }

        // Como el diseño de Figma: una bandeja vertical por día y los horarios a la izquierda.
        private static Disposicion DiasEnColumnas(int dias, int momentos, RectF area)
        {
            const float Arriba = 12, Abajo = 14, Lados = 10, AnchoHorarios = 46, Separacion = 4;
            const float AltoEncabezado = 52, AltoCajita = 62, SeparacionCajitas = 8, MargenBandeja = 3, PieBandeja = 4;

            var d = new Disposicion();
            float anchoBandeja = (area.Width - 2 * Lados - AnchoHorarios - dias * Separacion) / dias;
            float altoBandeja = AltoEncabezado + momentos * (SeparacionCajitas + AltoCajita) + PieBandeja;

            for (int i = 0; i < dias; i++)
            {
                float x = area.X + Lados + AnchoHorarios + Separacion + i * (anchoBandeja + Separacion);
                float y = area.Y + Arriba;
                d.Bandejas.Add(new RectF(x, y, anchoBandeja, altoBandeja));
                d.EncabezadosDias.Add(new RectF(x, y, anchoBandeja, AltoEncabezado));

                var cajitas = new RectF[momentos];
                for (int j = 0; j < momentos; j++)
                    cajitas[j] = new RectF(x + MargenBandeja, y + AltoEncabezado + SeparacionCajitas + j * (AltoCajita + SeparacionCajitas),
                        anchoBandeja - 2 * MargenBandeja, AltoCajita);
                d.Cajitas.Add(cajitas);
            }

            for (int j = 0; j < momentos; j++)
                d.EtiquetasMomentos.Add(new RectF(area.X + Lados, area.Y + Arriba + AltoEncabezado + SeparacionCajitas + j * (AltoCajita + SeparacionCajitas),
                    AnchoHorarios, AltoCajita));

            d.Alto = Arriba + altoBandeja + Abajo;
            return d;
        }

        // Alternativa: una bandeja horizontal por día y los horarios arriba.
        private static Disposicion DiasEnFilas(int dias, int momentos, RectF area)
        {
            const float Arriba = 10, Abajo = 12, Lados = 10, AltoHorarios = 44, Separacion = 6;
            const float AnchoEncabezado = 50, AltoBandeja = 60, SeparacionCajitas = 6, MargenBandeja = 4;

            var d = new Disposicion();
            float anchoBandeja = area.Width - 2 * Lados;
            float anchoCajita = (anchoBandeja - AnchoEncabezado - MargenBandeja - (momentos - 1) * SeparacionCajitas) / momentos;
            float inicioCajitas = area.X + Lados + AnchoEncabezado;

            for (int i = 0; i < dias; i++)
            {
                float y = area.Y + Arriba + AltoHorarios + Separacion + i * (AltoBandeja + Separacion);
                d.Bandejas.Add(new RectF(area.X + Lados, y, anchoBandeja, AltoBandeja));
                d.EncabezadosDias.Add(new RectF(area.X + Lados, y, AnchoEncabezado, AltoBandeja));

                var cajitas = new RectF[momentos];
                for (int j = 0; j < momentos; j++)
                    cajitas[j] = new RectF(inicioCajitas + j * (anchoCajita + SeparacionCajitas), y + MargenBandeja, anchoCajita, AltoBandeja - 2 * MargenBandeja);
                d.Cajitas.Add(cajitas);
            }

            for (int j = 0; j < momentos; j++)
                d.EtiquetasMomentos.Add(new RectF(inicioCajitas + j * (anchoCajita + SeparacionCajitas), area.Y + Arriba, anchoCajita, AltoHorarios));

            d.Alto = Arriba + AltoHorarios + dias * (Separacion + AltoBandeja) + Abajo;
            return d;
        }
    }
}
