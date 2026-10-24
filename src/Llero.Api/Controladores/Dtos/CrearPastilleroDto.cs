using System.ComponentModel.DataAnnotations;
using Llero.Dominio.Entidades;

namespace Llero.Api.Controladores.Dtos;

public record CrearPastilleroDto(
    [Required, MaxLength(100)] string Nombre,
    [EnumDataType(typeof(DisenoPastillero))] DisenoPastillero Diseno,
    [EnumDataType(typeof(ModalidadPastillero))] ModalidadPastillero Modalidad,
    [Required] Dictionary<ParteDelDia, TimeOnly> Horas,
    PersonalizarDistribucionPastilleroDto? DistribucionPersonalizada = null) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Horas is not null && Horas.Keys.Any(parte => !Enum.IsDefined(parte)))
            yield return new ValidationResult("Hay un momento del día inválido.", [nameof(Horas)]);
    }
}
