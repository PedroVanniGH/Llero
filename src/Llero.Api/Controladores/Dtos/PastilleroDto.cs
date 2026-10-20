using Llero.Dominio.Entidades;

namespace Llero.Api.Controladores.Dtos;

public record PastilleroDto(
    Guid Id, Guid PerfilId, string Nombre, DisenoPastillero Diseno, ModalidadPastillero Modalidad,
    IReadOnlyList<MomentoDto> Momentos, IReadOnlyList<CasilleroDto> Casilleros)
{
    public static PastilleroDto Desde(Pastillero pastillero) => new(
        pastillero.Id, pastillero.PerfilId, pastillero.Nombre, pastillero.Diseno, pastillero.Modalidad,
        pastillero.Momentos.Select(MomentoDto.Desde).ToList(),
        pastillero.Casilleros.Select(CasilleroDto.Desde).ToList());
}
