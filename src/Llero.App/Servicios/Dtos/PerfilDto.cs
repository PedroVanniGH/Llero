using Llero.Dominio.Entidades;

namespace Llero.App.Servicios.Dtos;

/// <summary>Un perfil tal como lo ve la cuenta (mismo formato que en Llero.Api).</summary>
public record PerfilDto(Guid Id, string Nombre, bool EsACargo, NivelDeAcceso Acceso, TipoVinculo? Vinculo);
