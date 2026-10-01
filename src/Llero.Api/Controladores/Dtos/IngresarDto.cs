using System.ComponentModel.DataAnnotations;

namespace Llero.Api.Controladores.Dtos;

/// <summary>Credenciales que manda la app para iniciar sesión.</summary>
public record IngresarDto(
    [Required(ErrorMessage = "El email es obligatorio.")]
    [EmailAddress(ErrorMessage = "El email no tiene un formato válido.")]
    string Email,

    [Required(ErrorMessage = "La contraseña es obligatoria.")]
    string Contrasena);
