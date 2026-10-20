using System.ComponentModel.DataAnnotations;
using Llero.Dominio.Entidades;

namespace Llero.Api.Controladores.Dtos;

public record CrearMedicamentoDto(
    [Required, MaxLength(200)] string Nombre,
    [Required, MaxLength(100)] string Dosis,
    [Required, RegularExpression("^#[0-9A-Fa-f]{6}$")] string Color,
    [EnumDataType(typeof(FormaMedicamento))] FormaMedicamento Forma,
    [Range(1, 24)] int? IntervaloHoras,
    [Range(1, 24)] int? TomasPorJornada,
    [Required, MinLength(1)] DayOfWeek[] DiasDeLaSemana,
    DateOnly FechaInicio,
    DateOnly? FechaFin,
    int Stock,
    int UmbralReposicion,
    [MaxLength(1000)] string? Indicaciones) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DiasDeLaSemana is not null && DiasDeLaSemana.Any(dia => !Enum.IsDefined(dia)))
            yield return new ValidationResult("Hay un día de la semana inválido.", [nameof(DiasDeLaSemana)]);
    }

    // En esta versión se crean solo pastillas; el cliente no elige otros tipos del dominio.
    public Medicamento Crear(Guid perfilId) => new(
        perfilId, TipoMedicamento.Pastilla, Nombre, Dosis, Color, Forma,
        IntervaloHoras, TomasPorJornada, DiasDeLaSemana, FechaInicio, FechaFin,
        Stock, UmbralReposicion, Indicaciones ?? string.Empty);
}
