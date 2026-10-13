namespace Llero.Dominio.Excepciones;

/// <summary>
/// Se lanza cuando se intenta usar un código de invitación después de su vencimiento.
/// </summary>
public class CodigoVencidoException : DominioException
{
    public DateTime FechaHoraVencimiento { get; }

    public CodigoVencidoException(DateTime fechaHoraVencimiento)
        : base("El código de invitación venció. Pedile a la persona que te invitó que genere uno nuevo.")
    {
        FechaHoraVencimiento = fechaHoraVencimiento;
    }
}
