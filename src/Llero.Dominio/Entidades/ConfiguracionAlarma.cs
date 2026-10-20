using Llero.Dominio.Excepciones;

namespace Llero.Dominio.Entidades;

/// <summary>
/// Cómo suenan las alarmas de un usuario. Empieza con los valores de la especificación
/// (suena 1 minuto, vuelve a sonar a los 5, "Ahora la tomo" espera 5) y el usuario los puede cambiar.
/// La cantidad máxima de postergaciones no se configura: es <see cref="Reglas.ReglasConfirmacionToma.MaximoPostergaciones"/>.
/// </summary>
public class ConfiguracionAlarma
{
    public const int MaximoMinutosQueSuena = 5;
    public const int MaximoMinutosDeEspera = 30;

    public Guid Id { get; private set; }

    /// <summary>Usuario (cuenta de Identity) dueño de la configuración.</summary>
    public string UsuarioId { get; private set; }

    /// <summary>Cuántos minutos suena la alarma cada vez.</summary>
    public int MinutosQueSuena { get; private set; }

    /// <summary>Cuántos minutos espera para volver a sonar si nadie respondió.</summary>
    public int MinutosParaVolverASonar { get; private set; }

    /// <summary>Cuántos minutos espera para volver a sonar después de "Ahora la tomo".</summary>
    public int MinutosDeEsperaAlPosponer { get; private set; }

    /// <exception cref="DatoInvalidoException">Si falta el usuario.</exception>
    public ConfiguracionAlarma(string usuarioId)
    {
        if (string.IsNullOrWhiteSpace(usuarioId))
            throw new DatoInvalidoException("La configuración de alarmas tiene que ser de un usuario.");

        Id = Guid.NewGuid();
        UsuarioId = usuarioId;
        MinutosQueSuena = 1;
        MinutosParaVolverASonar = 5;
        MinutosDeEsperaAlPosponer = 5;
    }

    private ConfiguracionAlarma()
    {
        UsuarioId = null!;
    }

    /// <summary>
    /// Cambia los tres tiempos juntos. Si alguno está fuera de rango, no cambia ninguno.
    /// </summary>
    /// <exception cref="DatoInvalidoException">Si algún valor está fuera de rango.</exception>
    public void Cambiar(int minutosQueSuena, int minutosParaVolverASonar, int minutosDeEsperaAlPosponer)
    {
        ValidarRango(minutosQueSuena, MaximoMinutosQueSuena, "La alarma");
        ValidarRango(minutosParaVolverASonar, MaximoMinutosDeEspera, "La espera para volver a sonar");
        ValidarRango(minutosDeEsperaAlPosponer, MaximoMinutosDeEspera, "La espera de \"Ahora la tomo\"");

        MinutosQueSuena = minutosQueSuena;
        MinutosParaVolverASonar = minutosParaVolverASonar;
        MinutosDeEsperaAlPosponer = minutosDeEsperaAlPosponer;
    }

    /// <summary>
    /// Cuándo vuelve a sonar si nadie respondió: después de sonar y de esperar.
    /// </summary>
    /// <param name="inicioDelSonido">Cuándo empezó a sonar, en UTC.</param>
    public DateTime SegundoSonidoDesde(DateTime inicioDelSonido)
    {
        return inicioDelSonido.AddMinutes(MinutosQueSuena + MinutosParaVolverASonar);
    }

    /// <summary>
    /// Cuándo pasa a "Sin confirmar" si nadie respondió: al terminar el segundo sonido.
    /// La App programa las alarmas con la misma cuenta, así el teléfono y el servidor coinciden.
    /// </summary>
    /// <param name="inicioDelSonido">Cuándo empezó a sonar, en UTC.</param>
    public DateTime VencimientoDesde(DateTime inicioDelSonido)
    {
        return SegundoSonidoDesde(inicioDelSonido).AddMinutes(MinutosQueSuena);
    }

    /// <summary>
    /// Cuándo vence una toma que espera respuesta. Pendiente: el circuito arranca a la hora programada.
    /// Pospuesta: arranca cuando vuelve a sonar, después de la espera de "Ahora la tomo".
    /// </summary>
    /// <returns>La hora de vencimiento en UTC, o null si la toma ya tiene respuesta (no vence).</returns>
    /// <exception cref="DatoInvalidoException">Si falta la toma.</exception>
    public DateTime? VencimientoDe(Toma toma)
    {
        if (toma is null)
            throw new DatoInvalidoException("Falta la toma.");

        // Pospuesta siempre tiene FechaHoraRespuesta: la registró Confirmar.
        return toma.Estado switch
        {
            EstadoToma.Pendiente => VencimientoDesde(toma.FechaHoraProgramada),
            EstadoToma.Pospuesta => VencimientoDesde(toma.FechaHoraRespuesta!.Value.AddMinutes(MinutosDeEsperaAlPosponer)),
            _ => null
        };
    }

    private static void ValidarRango(int minutos, int maximo, string que)
    {
        if (minutos < 1 || minutos > maximo)
            throw new DatoInvalidoException($"{que} tiene que durar entre 1 y {maximo} minutos.");
    }
}
