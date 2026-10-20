namespace Llero.Dominio.Excepciones;

/// <summary>
/// Se lanza al intentar cambiar la hora de una toma que ya tiene respuesta: lo que ya pasó no se mueve.
/// Es distinta de <see cref="AccionNoPermitidaException"/>: no falta permiso, sino que la toma cambió de estado
/// (por ejemplo, otro dispositivo la respondió mientras tanto). La App vuelve a pedir las tomas y reintenta.
/// </summary>
public class TomaYaRespondidaException : DominioException
{
    public TomaYaRespondidaException()
        : base("Esta toma ya tiene una respuesta y no se le puede cambiar la hora. Actualizá la pantalla e intentá de nuevo.")
    {
    }
}
