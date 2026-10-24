namespace Llero.Dominio.Entidades;

/// <summary>Regla que eligió Llero para ubicar los casilleros lógicos dentro de la grilla física.</summary>
public enum AcomodoPastillero
{
    /// <summary>Cada columna representa un día y cada fila un momento.</summary>
    DiasEnColumnas,

    /// <summary>Cada fila representa un día y cada columna un momento.</summary>
    DiasEnFilas,

    /// <summary>Los casilleros se recorren por día y momento, de izquierda a derecha y de arriba abajo.</summary>
    Secuencial
}
