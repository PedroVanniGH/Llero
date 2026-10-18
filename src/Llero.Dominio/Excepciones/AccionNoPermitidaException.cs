namespace Llero.Dominio.Excepciones;

/// <summary>
/// Se lanza cuando alguien intenta hacer algo que las reglas no le permiten sobre un dato que no le
/// corresponde (por ejemplo, quitar el vínculo de otra persona en un perfil que no administra).
/// Es distinta de <see cref="DatoInvalidoException"/>: los datos están bien, lo que falta es permiso.
/// </summary>
public class AccionNoPermitidaException : DominioException
{
    public AccionNoPermitidaException(string mensaje) : base(mensaje)
    {
    }
}
