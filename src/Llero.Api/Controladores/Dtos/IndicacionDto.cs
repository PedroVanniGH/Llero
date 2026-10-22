using Llero.Dominio.Entidades;

namespace Llero.Api.Controladores.Dtos;

/// <summary>Un renglón de una receta, tal como lo ve quien la consulta.</summary>
public record IndicacionDto(
    Guid Id, TipoMedicamento Tipo, string NombreMedicamento, string Dosis, IReadOnlyCollection<ParteDelDia> Partes,
    int? IntervaloHoras, int? TomasPorJornada, IReadOnlyCollection<DayOfWeek> Dias,
    DateOnly FechaInicio, DateOnly? FechaFin, string Indicaciones)
{
    public static IndicacionDto Desde(IndicacionDeReceta indicacion) => new(
        indicacion.Id, indicacion.Tipo, indicacion.NombreMedicamento, indicacion.Dosis,
        indicacion.Partes.OrderBy(parte => parte).ToArray(), indicacion.IntervaloHoras, indicacion.TomasPorJornada,
        indicacion.Dias.OrderBy(dia => dia).ToArray(), indicacion.FechaInicio, indicacion.FechaFin, indicacion.Indicaciones);
}
