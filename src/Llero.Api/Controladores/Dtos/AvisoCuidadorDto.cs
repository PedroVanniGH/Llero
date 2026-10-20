using Llero.Dominio.Entidades;

namespace Llero.Api.Controladores.Dtos;

/// <summary>
/// Una toma que el cuidador tiene que ver resaltada al abrir la App (No tomada o Sin confirmar),
/// con el nombre del perfil para saber de quién es.
/// </summary>
public record AvisoCuidadorDto(Guid PerfilId, string NombrePerfil, TomaDto Toma)
{
    /// <summary>Arma el DTO. La toma tiene que venir con su medicamento cargado.</summary>
    public static AvisoCuidadorDto Desde(Perfil perfil, Toma toma)
    {
        return new AvisoCuidadorDto(perfil.Id, perfil.Nombre, TomaDto.Desde(toma));
    }
}
