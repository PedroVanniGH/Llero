using System.ComponentModel.DataAnnotations;

namespace Llero.Api.Controladores.Dtos;

public record ModificarProgramacionMedicamentoDto(
    [Range(1, 24)] int? IntervaloHoras,
    [Range(1, 24)] int? TomasPorJornada,
    [Required, MinLength(1)] DayOfWeek[] DiasDeLaSemana,
    DateOnly FechaInicio, DateOnly? FechaFin);
