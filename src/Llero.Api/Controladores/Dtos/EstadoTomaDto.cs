using System.ComponentModel.DataAnnotations;
using Llero.Dominio.Entidades;

namespace Llero.Api.Controladores.Dtos;

/// <summary>
/// Estado nuevo de una toma, para responderla (Tomada, NoTomada o Pospuesta) o corregirla desde el historial
/// (Tomada o NoTomada). Qué cambios valen lo decide el dominio.
/// </summary>
public record EstadoTomaDto(
    [Required(ErrorMessage = "Falta el estado de la toma.")]
    EstadoToma? Estado);
