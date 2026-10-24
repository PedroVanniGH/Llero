using Llero.App.Modelos;

namespace Llero.App.VistasModelo;

/// <summary>Un medicamento de una receta, con sus textos: nombre, dosis, tipo, horario, días, fechas e indicaciones.</summary>
public class FilaIndicacion
{
    public string Nombre { get; }
    public string Detalle { get; }
    public string Horario { get; }
    public string Dias { get; }
    public string Fechas { get; }
    public string Indicaciones { get; }
    public bool HayIndicaciones => Indicaciones.Length > 0;

    public FilaIndicacion(IndicacionInfo indicacion)
    {
        Nombre = indicacion.NombreMedicamento;
        Detalle = $"{indicacion.Dosis} · {TextosDeMedicamento.NombreTipo(indicacion.Tipo)}";
        Horario = indicacion.EsCadaXHoras
            ? $"{TextosDeMedicamento.Horario(indicacion.IntervaloHoras, indicacion.TomasPorJornada)} · primera toma: {TextosDeMedicamento.Partes(indicacion.Partes).ToLowerInvariant()}"
            : $"A hora fija: {TextosDeMedicamento.Partes(indicacion.Partes).ToLowerInvariant()}";
        Dias = TextosDeMedicamento.Dias(indicacion.Dias);
        Fechas = TextosDeMedicamento.Fechas(indicacion.FechaInicio, indicacion.FechaFin);
        Indicaciones = indicacion.Indicaciones;
    }
}
