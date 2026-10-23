using System.ComponentModel.DataAnnotations;
using Llero.Dominio.Entidades;

namespace Llero.Api.Controladores.Dtos;

/// <summary>
/// Un renglón del formulario de receta que completa el profesional. Las reglas (dosis, horario, partes del día)
/// las valida el dominio al crear la IndicacionDeReceta; acá solo se exige que vengan los datos.
/// </summary>
public record NuevaIndicacionDto(
    TipoMedicamento Tipo,
    [Required(ErrorMessage = "Indicá el nombre del medicamento.")] string NombreMedicamento,
    [Required(ErrorMessage = "Indicá la dosis.")] string Dosis,
    [Required, MinLength(1, ErrorMessage = "Indicá en qué momento del día se toma.")] ParteDelDia[] Partes,
    int? IntervaloHoras,
    int? TomasPorJornada,
    [Required, MinLength(1, ErrorMessage = "Indicá al menos un día.")] DayOfWeek[] Dias,
    DateOnly FechaInicio,
    DateOnly? FechaFin,
    string? Indicaciones)
{
    public IndicacionDeReceta Crear() => new(
        Tipo, NombreMedicamento, Dosis, Partes, IntervaloHoras, TomasPorJornada, Dias, FechaInicio, FechaFin, Indicaciones);
}
