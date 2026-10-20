namespace Llero.App.Modelos;

/// <summary>Una toma No tomada o Sin confirmar de un perfil que la cuenta cuida.</summary>
public record AvisoCuidadorInfo(Guid PerfilId, string NombrePerfil, TomaInfo Toma);
