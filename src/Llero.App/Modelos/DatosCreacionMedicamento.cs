using Llero.Dominio.Entidades;

namespace Llero.App.Modelos;

/// <summary>Datos de alta de una pastilla, incluido su stock inicial. El perfil se indica en la ruta.</summary>
public record DatosCreacionMedicamento(
    string Nombre, string Dosis, string Color, FormaMedicamento Forma,
    int? IntervaloHoras, int? TomasPorJornada, IReadOnlyCollection<DayOfWeek> DiasDeLaSemana,
    DateOnly FechaInicio, DateOnly? FechaFin, int Stock, int UmbralReposicion, string? Indicaciones);
