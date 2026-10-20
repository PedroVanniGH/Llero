using Android.Graphics;
using Android.Graphics.Pdf;
using Llero.App.Servicios;
using Llero.App.Servicios.Dtos;
using Llero.Dominio.Entidades;
// MAUI también tiene clases Paint y Color: el alias deja claro que acá se usan las de Android.
using Color = Android.Graphics.Color;
using Paint = Android.Graphics.Paint;

namespace Llero.App.Platforms.Android;

/// <summary>
/// Dibuja el historial en un PDF con la clase PdfDocument de Android (sin paquetes externos).
/// Cada página es una hoja A4 (595 × 842 puntos) donde se "pinta" texto con un Canvas, igual que en pantalla.
/// </summary>
public class ExportadorHistorialPdf : IExportadorHistorial
{
    private const int AnchoPagina = 595;
    private const int AltoPagina = 842;
    private const float Margen = 40;
    private const float AltoDeFila = 18;

    // Posición horizontal de cada columna: fecha, hora, medicamento, estado y hora real.
    private static readonly float[] Columnas = [Margen, Margen + 70, Margen + 120, Margen + 340, Margen + 440];
    private static readonly string[] Titulos = ["Fecha", "Hora", "Medicamento", "Estado", "La tomó"];

    public void Generar(string rutaArchivo, string nombrePerfil, DateOnly desde, DateOnly hasta, IReadOnlyList<TomaDto> tomas)
    {
        using var documento = new PdfDocument();
        using var texto = new Paint { TextSize = 10, Color = Color.Black, AntiAlias = true };
        using var negrita = new Paint { TextSize = 10, Color = Color.Black, AntiAlias = true };
        negrita.SetTypeface(Typeface.DefaultBold);
        using var titulo = new Paint { TextSize = 18, Color = Color.Black, AntiAlias = true };
        titulo.SetTypeface(Typeface.DefaultBold);

        // En el papel se lee de la más vieja a la más nueva.
        var ordenadas = tomas.OrderBy(t => t.FechaHoraProgramada).ToList();

        int numeroDePagina = 1;
        var pagina = EmpezarPagina(documento, numeroDePagina);
        float y = Margen + 10;

        pagina.Canvas!.DrawText($"Historial de {nombrePerfil}", Margen, y, titulo);
        y += 22;
        pagina.Canvas.DrawText($"Del {desde:dd/MM/yyyy} al {hasta:dd/MM/yyyy}", Margen, y, texto);
        y += 16;
        pagina.Canvas.DrawText(Resumen(ordenadas), Margen, y, texto);
        y += 26;
        y = DibujarEncabezado(pagina.Canvas, y, negrita);

        foreach (var toma in ordenadas)
        {
            // Si no entra otra fila, se cierra la página y se sigue en una nueva con el encabezado repetido.
            if (y > AltoPagina - Margen)
            {
                documento.FinishPage(pagina);
                pagina = EmpezarPagina(documento, ++numeroDePagina);
                y = DibujarEncabezado(pagina.Canvas!, Margen + 10, negrita);
            }

            DibujarFila(pagina.Canvas!, y, toma, texto);
            y += AltoDeFila;
        }

        if (ordenadas.Count == 0)
            pagina.Canvas!.DrawText("No hay tomas en estas fechas.", Margen, y, texto);

        documento.FinishPage(pagina);

        using var archivo = File.Create(rutaArchivo);
        documento.WriteTo(archivo);
    }

    private static PdfDocument.Page EmpezarPagina(PdfDocument documento, int numero)
    {
        using var info = new PdfDocument.PageInfo.Builder(AnchoPagina, AltoPagina, numero).Create();
        return documento.StartPage(info)!;
    }

    private static float DibujarEncabezado(Canvas lienzo, float y, Paint negrita)
    {
        for (int i = 0; i < Titulos.Length; i++)
            lienzo.DrawText(Titulos[i], Columnas[i], y, negrita);

        lienzo.DrawLine(Margen, y + 5, AnchoPagina - Margen, y + 5, negrita);
        return y + AltoDeFila + 4;
    }

    private static void DibujarFila(Canvas lienzo, float y, TomaDto toma, Paint texto)
    {
        var programada = toma.ProgramadaLocal;
        var horaReal = toma.FechaHoraReal is { } real ? TextosDeToma.HoraLocal(real) : "";

        lienzo.DrawText(programada.ToString("dd/MM"), Columnas[0], y, texto);
        lienzo.DrawText(programada.ToString("HH:mm"), Columnas[1], y, texto);
        lienzo.DrawText(Recortar(TextosDeToma.Medicamento(toma), Columnas[3] - Columnas[2] - 8, texto), Columnas[2], y, texto);
        lienzo.DrawText(TextosDeToma.Estado(toma.Estado), Columnas[3], y, texto);
        lienzo.DrawText(horaReal, Columnas[4], y, texto);
    }

    // Por ejemplo "Tomadas: 12 · No tomadas: 1 · Sin confirmar: 2 · Total: 15".
    private static string Resumen(IReadOnlyCollection<TomaDto> tomas)
    {
        int Contar(EstadoToma estado) => tomas.Count(t => t.Estado == estado);

        return $"Tomadas: {Contar(EstadoToma.Tomada)} · No tomadas: {Contar(EstadoToma.NoTomada)} · " +
               $"Sin confirmar: {Contar(EstadoToma.SinConfirmar)} · Total: {tomas.Count}";
    }

    // Corta el texto con "…" si no entra en el ancho de la columna.
    private static string Recortar(string valor, float ancho, Paint texto)
    {
        if (texto.MeasureText(valor) <= ancho)
            return valor;

        while (valor.Length > 1 && texto.MeasureText(valor + "…") > ancho)
            valor = valor[..^1];

        return valor + "…";
    }
}
