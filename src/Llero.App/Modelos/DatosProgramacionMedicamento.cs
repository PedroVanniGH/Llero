namespace Llero.App.Modelos;

public record DatosProgramacionMedicamento(int? IntervaloHoras, int? TomasPorJornada,
    IReadOnlyCollection<DayOfWeek> DiasDeLaSemana, DateOnly FechaInicio, DateOnly? FechaFin);
