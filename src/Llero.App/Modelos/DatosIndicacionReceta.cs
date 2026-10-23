using Llero.Dominio.Entidades;

namespace Llero.App.Modelos;

/// <summary>
/// Un renglón del formulario de receta que completa el profesional (NuevaIndicacionDto de la API).
/// Hora fija: una o más partes del día. Cada X horas: una sola, la de la primera toma.
/// </summary>
public record DatosIndicacionReceta(
    TipoMedicamento Tipo, string NombreMedicamento, string Dosis, IReadOnlyCollection<ParteDelDia> Partes,
    int? IntervaloHoras, int? TomasPorJornada, IReadOnlyCollection<DayOfWeek> Dias,
    DateOnly FechaInicio, DateOnly? FechaFin, string? Indicaciones);
