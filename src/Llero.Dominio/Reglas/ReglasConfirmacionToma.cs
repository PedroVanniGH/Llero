using Llero.Dominio.Entidades;
using Llero.Dominio.Excepciones;

namespace Llero.Dominio.Reglas;

/// <summary>
/// Reglas de negocio para responder una toma. Es estática porque no guarda estado:
/// solo recibe datos y decide si son válidos.
/// </summary>
public static class ReglasConfirmacionToma
{
    /// <summary>Minutos antes y después de la hora programada en los que se puede marcar como tomada.</summary>
    public const int MinutosDeTolerancia = 15;

    /// <summary>Cantidad máxima de veces que se puede posponer una toma ("Ahora la tomo").</summary>
    public const int MaximoPostergaciones = 2;

    /// <summary>
    /// Indica si el momento del intento está entre 15 minutos antes y 15 minutos después
    /// de la hora programada (ambos extremos incluidos).
    /// </summary>
    public static bool EstaDentroDelRango(DateTime fechaHoraProgramada, DateTime ahora)
    {
        double minutosDeDiferencia = Math.Abs((ahora - fechaHoraProgramada).TotalMinutes);
        return minutosDeDiferencia <= MinutosDeTolerancia;
    }

    /// <summary>
    /// Lanza <see cref="TomaFueraDeRangoException"/> si el intento está fuera del rango permitido.
    /// </summary>
    public static void ValidarRango(DateTime fechaHoraProgramada, DateTime ahora)
    {
        if (!EstaDentroDelRango(fechaHoraProgramada, ahora))
        {
            throw new TomaFueraDeRangoException(fechaHoraProgramada, ahora, MinutosDeTolerancia);
        }
    }

    /// <summary>
    /// Indica si se puede pasar del estado actual al nuevo.
    /// Pendiente → Tomada / NoTomada / Pospuesta.
    /// Pospuesta → Tomada / NoTomada, o Pospuesta otra vez si no se llegó al máximo de postergaciones.
    /// SinConfirmar → Tomada / NoTomada (corrección tardía).
    /// </summary>
    public static bool EsTransicionValida(EstadoToma estadoActual, EstadoToma nuevoEstado, int vecesPospuesta)
    {
        return (estadoActual, nuevoEstado) switch
        {
            (EstadoToma.Pendiente, EstadoToma.Tomada) => true,
            (EstadoToma.Pendiente, EstadoToma.NoTomada) => true,
            (EstadoToma.Pendiente, EstadoToma.Pospuesta) => true,

            (EstadoToma.Pospuesta, EstadoToma.Tomada) => true,
            (EstadoToma.Pospuesta, EstadoToma.NoTomada) => true,
            (EstadoToma.Pospuesta, EstadoToma.Pospuesta) => vecesPospuesta < MaximoPostergaciones,

            (EstadoToma.SinConfirmar, EstadoToma.Tomada) => true,
            (EstadoToma.SinConfirmar, EstadoToma.NoTomada) => true,

            _ => false
        };
    }

    /// <summary>
    /// Lanza <see cref="TransicionDeEstadoInvalidaException"/> si la transición no está permitida.
    /// </summary>
    public static void ValidarTransicion(EstadoToma estadoActual, EstadoToma nuevoEstado, int vecesPospuesta)
    {
        if (!EsTransicionValida(estadoActual, nuevoEstado, vecesPospuesta))
        {
            throw new TransicionDeEstadoInvalidaException(estadoActual, nuevoEstado);
        }
    }

    /// <summary>
    /// Indica si el stock quedó en el umbral de reposición o por debajo.
    /// </summary>
    public static bool StockLlegoAlUmbral(int stock, int umbralReposicion)
    {
        return stock <= umbralReposicion;
    }
}
