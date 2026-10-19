using System.ComponentModel.DataAnnotations;

namespace Llero.Api.Controladores.Dtos;

/// <summary>Datos para crear un perfil a cargo (por ejemplo, un hijo sin cuenta).</summary>
public record CrearPerfilDto(
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [MaxLength(200, ErrorMessage = "El nombre no puede superar los 200 caracteres.")]
    string Nombre);
