using Llero.Dominio.Entidades;

namespace Llero.Api.Controladores.Dtos;

/// <summary>
/// Un perfil tal como lo ve quien hizo el pedido. Es lo que usa la App para el selector de perfiles:
/// <see cref="Acceso"/> dice qué botones mostrar y <see cref="Vinculo"/> cómo rotularlo ("lo cuido").
/// </summary>
/// <param name="Vinculo">Cómo está vinculada la cuenta a este perfil; null si es su titular.</param>
public record PerfilDto(Guid Id, string Nombre, bool EsACargo, NivelDeAcceso Acceso, TipoVinculo? Vinculo)
{
    public static PerfilDto Desde(Perfil perfil, string usuarioId)
    {
        var vinculo = perfil.Vinculos.FirstOrDefault(v => v.UsuarioId == usuarioId);

        return new PerfilDto(perfil.Id, perfil.Nombre, perfil.EsACargo, perfil.AccesoDe(usuarioId), vinculo?.Tipo);
    }
}
