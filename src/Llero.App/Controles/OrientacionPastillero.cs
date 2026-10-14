namespace Llero.App.Controles;

/// <summary>
/// Cómo se acomodan las bandejas del pastillero en pantalla.
/// </summary>
public enum OrientacionPastillero
{
    /// <summary>Una bandeja horizontal por día (los días uno debajo del otro) y los horarios arriba.</summary>
    Vertical,

    /// <summary>Una bandeja vertical por día (los días uno al lado del otro) y los horarios a la izquierda. Es la del diseño.</summary>
    Horizontal
}
