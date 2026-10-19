using System.ComponentModel.DataAnnotations;

namespace Llero.Api.Controladores.Dtos;

/// <summary>El código que ingresó la persona invitada. Puede venir con guiones o espacios.</summary>
public record AceptarInvitacionDto(
    [Required(ErrorMessage = "Ingresá el código de invitación.")]
    string Codigo);
