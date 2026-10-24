using Llero.Dominio.Entidades;

namespace Llero.Api.Controladores.Dtos;

public record PosicionCasilleroDto(Guid CasilleroId, int Fila, int Columna)
{
    public static PosicionCasilleroDto Desde(PosicionCasillero posicion) =>
        new(posicion.CasilleroId, posicion.Fila, posicion.Columna);
}
