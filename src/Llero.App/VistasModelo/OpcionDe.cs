namespace Llero.App.VistasModelo;

/// <summary>
/// Una opción con su valor: por ejemplo <c>OpcionDe&lt;DayOfWeek&gt;</c> para un día. Es genérica para usar
/// la misma clase con días, formas, partes del día o roles, sin repetir código.
/// </summary>
/// <typeparam name="T">El tipo del valor (un enum, un texto...).</typeparam>
public class OpcionDe<T> : OpcionElegible
{
    public T Valor { get; }

    public OpcionDe(T valor, string texto, bool seleccionada = false) : base(texto, seleccionada)
    {
        Valor = valor;
    }
}
