namespace Llero.Dominio.Entidades;

/// <summary>
/// Estados posibles de una toma de medicamento.
/// </summary>
public enum EstadoToma
{
    Pendiente,
    Pospuesta,
    Tomada,
    NoTomada,
    SinConfirmar
}
