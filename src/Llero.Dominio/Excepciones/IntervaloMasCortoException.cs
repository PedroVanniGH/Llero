namespace Llero.Dominio.Excepciones;

/// <summary>
/// Se lanza al pedir volver al horario configurado sin confirmar: para volver, el intervalo desde la última
/// toma queda más corto que el que indicó el médico. La App muestra el mensaje y, si el usuario acepta,
/// repite el pedido confirmado.
/// </summary>
public class IntervaloMasCortoException : DominioException
{
    public int IntervaloHoras { get; }

    public IntervaloMasCortoException(int intervaloHoras)
        : base($"Para volver al horario configurado, esta vez van a pasar menos de {intervaloHoras} horas entre una toma y la siguiente. " +
               "Consultá a tu médico antes. Confirmá para continuar.")
    {
        IntervaloHoras = intervaloHoras;
    }
}
