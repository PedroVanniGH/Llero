using Llero.Dominio.Reglas;

namespace Llero.Dominio.Excepciones;

/// <summary>
/// Se lanza cuando se intenta marcar una toma como tomada fuera del rango permitido
/// alrededor de la hora programada.
/// </summary>
public class TomaFueraDeRangoException : DominioException
{
    public DateTime FechaHoraProgramada { get; }
    public DateTime FechaHoraIntento { get; }

    public TomaFueraDeRangoException(DateTime fechaHoraProgramada, DateTime fechaHoraIntento, int minutosDeTolerancia)
        : base($"Solo podés marcar esta toma como tomada entre {minutosDeTolerancia} minutos antes y " +
               $"{minutosDeTolerancia} minutos después de las {HoraArgentina.ALocal(fechaHoraProgramada):HH:mm}.")
    {
        FechaHoraProgramada = fechaHoraProgramada;
        FechaHoraIntento = fechaHoraIntento;
    }
}
