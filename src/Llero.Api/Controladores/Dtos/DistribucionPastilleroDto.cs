using Llero.Dominio.Entidades;

namespace Llero.Api.Controladores.Dtos;

public record DistribucionPastilleroDto(
    TipoDistribucionPastillero Tipo,
    FormaPastillero Forma,
    AcomodoPastillero Acomodo,
    int Filas,
    int Columnas,
    int Capacidad,
    int LugaresLibres,
    IReadOnlyList<PosicionCasilleroDto> Posiciones)
{
    public static DistribucionPastilleroDto Desde(DistribucionPastillero distribucion) => new(
        distribucion.Tipo,
        distribucion.Forma,
        distribucion.Acomodo,
        distribucion.Filas,
        distribucion.Columnas,
        distribucion.Capacidad,
        distribucion.LugaresLibres,
        distribucion.Posiciones.Select(PosicionCasilleroDto.Desde).ToList());
}
