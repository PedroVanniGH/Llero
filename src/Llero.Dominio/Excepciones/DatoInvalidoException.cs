namespace Llero.Dominio.Excepciones;

/// <summary>
/// Se lanza cuando un constructor recibe datos que no cumplen las reglas del dominio
/// (por ejemplo, un nombre vacío o un stock negativo).
/// </summary>
public class DatoInvalidoException : DominioException
{
    public DatoInvalidoException(string mensaje) : base(mensaje)
    {
    }
}
