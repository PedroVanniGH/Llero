namespace Llero.App.Servicios.Dtos;

/// <summary>Una toma No tomada o Sin confirmar de un perfil que la cuenta cuida.</summary>
public record AvisoCuidadorDto(Guid PerfilId, string NombrePerfil, TomaDto Toma);
