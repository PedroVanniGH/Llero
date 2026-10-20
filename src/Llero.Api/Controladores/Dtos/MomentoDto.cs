using Llero.Dominio.Entidades;

namespace Llero.Api.Controladores.Dtos;

public record MomentoDto(Guid Id, ParteDelDia Parte, TimeOnly HoraConfigurada)
{
    public static MomentoDto Desde(Momento momento) => new(momento.Id, momento.Parte, momento.HoraConfigurada);
}
