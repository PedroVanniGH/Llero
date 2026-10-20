using Llero.Dominio.Entidades;

namespace Llero.Api.Controladores.Dtos;

public record CasilleroDto(Guid Id, DayOfWeek? Dia, Guid MomentoId, IReadOnlyList<MedicamentoDto> Medicamentos)
{
    public static CasilleroDto Desde(Casillero casillero) => new(
        casillero.Id, casillero.Dia, casillero.MomentoId,
        casillero.Medicamentos.Select(MedicamentoDto.Desde).ToList());
}
