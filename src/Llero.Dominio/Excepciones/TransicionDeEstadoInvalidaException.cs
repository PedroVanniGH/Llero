using Llero.Dominio.Entidades;

namespace Llero.Dominio.Excepciones;

/// <summary>
/// Se lanza cuando se intenta pasar una toma a un estado que no está permitido
/// desde su estado actual.
/// </summary>
public class TransicionDeEstadoInvalidaException : DominioException
{
    public EstadoToma EstadoActual { get; }
    public EstadoToma EstadoPedido { get; }

    public TransicionDeEstadoInvalidaException(EstadoToma estadoActual, EstadoToma estadoPedido)
        : base($"No se puede pasar una toma de \"{Describir(estadoActual)}\" a \"{Describir(estadoPedido)}\".")
    {
        EstadoActual = estadoActual;
        EstadoPedido = estadoPedido;
    }

    // Texto legible para el usuario de cada estado (los nombres del enum no llevan espacios).
    private static string Describir(EstadoToma estado) => estado switch
    {
        EstadoToma.Pendiente => "Pendiente",
        EstadoToma.Pospuesta => "Pospuesta",
        EstadoToma.Tomada => "Tomada",
        EstadoToma.NoTomada => "No tomada",
        EstadoToma.SinConfirmar => "Sin confirmar",
        _ => estado.ToString()
    };
}
