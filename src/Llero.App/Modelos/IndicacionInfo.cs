using Llero.Dominio.Entidades;

namespace Llero.App.Modelos;

/// <summary>Un renglón de una receta, como lo devuelve la API (IndicacionDto).</summary>
public record IndicacionInfo(
    Guid Id, TipoMedicamento Tipo, string NombreMedicamento, string Dosis, IReadOnlyCollection<ParteDelDia> Partes,
    int? IntervaloHoras, int? TomasPorJornada, IReadOnlyCollection<DayOfWeek> Dias,
    DateOnly FechaInicio, DateOnly? FechaFin, string Indicaciones)
{
    public bool EsCadaXHoras => IntervaloHoras is not null;
}
