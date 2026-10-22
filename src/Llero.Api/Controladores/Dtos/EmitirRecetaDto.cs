using System.ComponentModel.DataAnnotations;

namespace Llero.Api.Controladores.Dtos;

/// <summary>El formulario de receta: uno o más medicamentos indicados y observaciones generales.</summary>
public record EmitirRecetaDto(
    [Required, MinLength(1, ErrorMessage = "La receta tiene que tener al menos un medicamento.")] NuevaIndicacionDto[] Indicaciones,
    [MaxLength(1000, ErrorMessage = "Las observaciones no pueden superar los 1000 caracteres.")] string? Observaciones);
