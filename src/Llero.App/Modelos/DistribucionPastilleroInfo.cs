using Llero.Dominio.Entidades;

namespace Llero.App.Modelos;

/// <summary>Grilla interpretada por la API; una vista futura solo necesita dibujar estas posiciones.</summary>
public record DistribucionPastilleroInfo(
    TipoDistribucionPastillero Tipo,
    FormaPastillero Forma,
    AcomodoPastillero Acomodo,
    int Filas,
    int Columnas,
    int Capacidad,
    int LugaresLibres,
    IReadOnlyList<PosicionCasilleroInfo> Posiciones);
