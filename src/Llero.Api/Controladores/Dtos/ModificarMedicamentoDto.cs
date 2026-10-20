using System.ComponentModel.DataAnnotations;
using Llero.Dominio.Entidades;

namespace Llero.Api.Controladores.Dtos;

/// <summary>Datos editables de la pastilla en esta versión. El stock se administra por separado.</summary>
public record ModificarMedicamentoDto(
    [Required, MaxLength(200)] string Nombre,
    [Required, MaxLength(100)] string Dosis,
    [Required, RegularExpression("^#[0-9A-Fa-f]{6}$")] string Color,
    [EnumDataType(typeof(FormaMedicamento))] FormaMedicamento Forma,
    [Range(0, int.MaxValue)] int UmbralReposicion,
    [MaxLength(1000)] string? Indicaciones);
