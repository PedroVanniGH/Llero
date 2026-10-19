using System.ComponentModel.DataAnnotations;
using Llero.Dominio.Entidades;

namespace Llero.Api.Controladores.Dtos;

/// <summary>
/// Datos que manda la app para crear una cuenta. [ApiController] valida los atributos
/// automáticamente y responde 400 si algo no cumple, antes de llegar al controlador.
/// </summary>
public record RegistrarUsuarioDto(
    [Required(ErrorMessage = "El nombre completo es obligatorio.")]
    [MaxLength(200, ErrorMessage = "El nombre completo no puede superar los 200 caracteres.")]
    string NombreCompleto,

    [Required(ErrorMessage = "El email es obligatorio.")]
    [EmailAddress(ErrorMessage = "El email no tiene un formato válido.")]
    string Email,

    [Required(ErrorMessage = "La contraseña es obligatoria.")]
    string Contrasena,

    // Opcional: Paciente se asigna siempre; acá se pueden sumar Cuidador y/o Profesional.
    IReadOnlyList<TipoVinculo>? RolesAdicionales = null);
