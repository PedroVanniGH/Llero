namespace Llero.Dominio.Entidades;

/// <summary>
/// Forma en que se programa un medicamento: a una hora fija por momento del día
/// o cada cierta cantidad de horas.
/// </summary>
public enum TipoHorario
{
    HoraFija,
    CadaXHoras
}
