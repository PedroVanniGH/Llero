using Llero.Dominio.Entidades;

namespace Llero.Api.Controladores.Dtos;

/// <summary>El código para compartir, con su tipo y cuándo vence (UTC).</summary>
public record CodigoInvitacionDto(string Texto, TipoVinculo Tipo, DateTime Vence)
{
    public static CodigoInvitacionDto Desde(CodigoInvitacion codigo)
    {
        return new CodigoInvitacionDto(codigo.Texto, codigo.Tipo, codigo.FechaHoraVencimiento);
    }
}
