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
    /// Lanza <see cref="DatoInvalidoException"/> si la hora real de una toma tardía no tiene sentido:
    /// no puede ser futura ni anterior a los 15 minutos de tolerancia (nunca se toma antes de tiempo).
    /// </summary>
    public static void ValidarHoraReal(DateTime fechaHoraProgramada, DateTime horaReal, DateTime ahora)
    {
        if (horaReal > ahora)
            throw new DatoInvalidoException("La hora en que la tomaste no puede ser posterior a este momento.");

        if (horaReal < fechaHoraProgramada.AddMinutes(-MinutosDeTolerancia))
            throw new DatoInvalidoException(
                $"La hora en que la tomaste no puede ser más de {MinutosDeTolerancia} minutos antes de la hora programada.");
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
    /// Indica si una toma se puede marcar como "Sin confirmar" porque nadie respondió la alarma.
    /// Solo vale para tomas que todavía esperan respuesta: Pendiente o Pospuesta.
    /// </summary>
    public static bool PuedeMarcarseSinConfirmar(EstadoToma estadoActual)
    {
        return estadoActual is EstadoToma.Pendiente or EstadoToma.Pospuesta;
    }

    /// <summary>
    /// Lanza <see cref="TransicionDeEstadoInvalidaException"/> si la toma no se puede marcar como "Sin confirmar".
    /// </summary>
    public static void ValidarMarcarSinConfirmar(EstadoToma estadoActual)
    {
        if (!PuedeMarcarseSinConfirmar(estadoActual))
        {
            throw new TransicionDeEstadoInvalidaException(estadoActual, EstadoToma.SinConfirmar);
        }
    }

    /// <summary>
    /// Indica si se puede corregir una toma desde el historial.
    /// Tomada ↔ NoTomada (el usuario se equivocó al responder).
    /// SinConfirmar → Tomada / NoTomada (nadie respondió a tiempo y se aclara después).
    /// </summary>
    public static bool EsCorreccionValida(EstadoToma estadoActual, EstadoToma nuevoEstado)
    {
        return (estadoActual, nuevoEstado) switch
        {
            (EstadoToma.Tomada, EstadoToma.NoTomada) => true,
            (EstadoToma.NoTomada, EstadoToma.Tomada) => true,

            (EstadoToma.SinConfirmar, EstadoToma.Tomada) => true,
            (EstadoToma.SinConfirmar, EstadoToma.NoTomada) => true,

            _ => false
        };
    }

    /// <summary>
    /// Lanza <see cref="TransicionDeEstadoInvalidaException"/> si la corrección no está permitida.
    /// </summary>
    public static void ValidarCorreccion(EstadoToma estadoActual, EstadoToma nuevoEstado)
    {
        if (!EsCorreccionValida(estadoActual, nuevoEstado))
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
