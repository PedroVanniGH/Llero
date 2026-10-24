namespace Llero.Dominio.Entidades;

/// <summary>
/// Resultado listo para dibujar de interpretar la configuración física de un pastillero.
/// No modifica qué medicamento corresponde a cada día y momento.
/// </summary>
public record DistribucionPastillero(
    TipoDistribucionPastillero Tipo,
    FormaPastillero Forma,
    AcomodoPastillero Acomodo,
    int Filas,
    int Columnas,
    IReadOnlyList<PosicionCasillero> Posiciones)
{
    public int Capacidad => Filas * Columnas;
    public int LugaresLibres => Capacidad - Posiciones.Count;
}
