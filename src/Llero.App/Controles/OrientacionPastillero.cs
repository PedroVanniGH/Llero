namespace Llero.App.Controles;

/// <summary>
/// Cómo se acomoda la grilla del pastillero en pantalla.
/// </summary>
public enum OrientacionPastillero
{
    /// <summary>Un día por fila y un momento por columna. Para el teléfono en vertical.</summary>
    Vertical,

    /// <summary>Un día por columna y un momento por fila. Para pantallas anchas o el teléfono acostado.</summary>
    Horizontal
}
