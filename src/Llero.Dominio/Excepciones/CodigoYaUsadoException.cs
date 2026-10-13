namespace Llero.Dominio.Excepciones;

/// <summary>
/// Se lanza cuando se intenta usar un código de invitación que ya se usó (son de un solo uso).
/// </summary>
public class CodigoYaUsadoException : DominioException
{
    public CodigoYaUsadoException()
        : base("Este código de invitación ya se usó. Pedile a la persona que te invitó que genere uno nuevo.")
    {
    }
}
