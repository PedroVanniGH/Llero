using Llero.Dominio.Entidades;
using Llero.Dominio.Excepciones;

namespace Llero.Dominio.Reglas;

/// <summary>
/// Cuentas del horario "cada X horas" (diseño en docs/diseno/horario-cada-x-horas.md, §3 y §4).
/// Es estática porque no guarda estado: recibe las tomas y les cambia la hora.
/// Regla de fondo: nunca se toma antes de tiempo, y la app nunca saltea ni junta tomas.
/// </summary>
public static class HorarioCadaXHoras
{
    /// <summary>
    /// Hora de la primera toma de una jornada: la más tardía entre la hora configurada y
    /// la última toma de la jornada anterior más el intervalo.
    /// </summary>
    /// <param name="horaConfigurada">Hora del momento del casillero ese día, en UTC.</param>
    /// <param name="ultimaToma">Hora de referencia de la última toma anterior (ver <see cref="Toma.HoraDeReferencia"/>), en UTC.</param>
    public static DateTime PrimeraTomaDeLaJornada(DateTime horaConfigurada, DateTime ultimaToma, int intervaloHoras)
    {
        var minimaPorIntervalo = ultimaToma.AddHours(intervaloHoras);
        return minimaPorIntervalo > horaConfigurada ? minimaPorIntervalo : horaConfigurada;
    }

    /// <summary>
    /// Las horas de una jornada sin atrasos: la primera es la de la cajita y las demás se suman de a un intervalo
    /// (6:00 cada 8 horas, 3 tomas → 6:00, 14:00 y 22:00). Es la misma cuenta que hace
    /// <see cref="Pastillero.GenerarTomas"/>; sirve para mostrarle al usuario qué arma Llero desde una sola cajita.
    /// Las que pasan de medianoche dan la vuelta (TimeOnly.AddHours) y siguen siendo de la misma jornada.
    /// </summary>
    public static IReadOnlyList<TimeOnly> HorasDeLaJornada(TimeOnly primera, int intervaloHoras, int tomasPorJornada)
    {
        var horas = new List<TimeOnly>();
        for (int numero = 0; numero < tomasPorJornada; numero++)
            horas.Add(primera.AddHours(intervaloHoras * numero));

        return horas;
    }

    /// <summary>
    /// Atrasa las tomas siguientes sin respuesta para que entre cada una pase al menos el intervalo,
    /// contando desde la hora de referencia de <paramref name="desde"/> (la hora real si la tomó tarde).
    /// Nunca adelanta una toma: solo la atrasa lo necesario. Las que ya tienen respuesta no se mueven,
    /// pero la cuenta sigue desde ellas.
    /// Sirve para los dos casos del diseño: reacomodar el resto de la jornada cuando el usuario acepta, y
    /// correr la jornada siguiente cuando la última toma de una jornada se registra tarde.
    /// </summary>
    /// <param name="desde">La toma ya respondida desde la que se cuenta.</param>
    /// <param name="siguientes">Tomas posteriores del mismo medicamento (pueden ser de varias jornadas).</param>
    /// <returns>Las tomas a las que se les cambió la hora, para guardarlas y reprogramar sus alarmas.</returns>
    /// <exception cref="DatoInvalidoException">
    /// Si el medicamento no es cada X horas, si <paramref name="desde"/> no tiene respuesta,
    /// o si alguna toma es de otro medicamento o no es posterior.
    /// </exception>
    public static IReadOnlyList<Toma> Reacomodar(Toma desde, IEnumerable<Toma> siguientes)
    {
        if (desde is null || siguientes is null)
            throw new DatoInvalidoException("Faltan las tomas a reacomodar.");

        if (!desde.Medicamento.EsCadaXHoras)
            throw new DatoInvalidoException("Solo se reacomodan los medicamentos cada X horas.");

        if (desde.Estado is EstadoToma.Pendiente or EstadoToma.Pospuesta)
            throw new DatoInvalidoException("Solo se puede reacomodar desde una toma que ya tiene respuesta.");

        // Se ordenan por jornada y número: el orden natural de la serie.
        var ordenadas = siguientes.OrderBy(t => t.Jornada).ThenBy(t => t.NumeroDeToma).ToList();

        // Primero se valida todo y recién después se modifica: si algo falla, ninguna toma cambia.
        foreach (var toma in ordenadas)
        {
            if (toma.MedicamentoId != desde.MedicamentoId)
                throw new DatoInvalidoException("Solo se pueden reacomodar tomas del mismo medicamento.");

            if (!EsPosterior(toma, desde))
                throw new DatoInvalidoException("Solo se pueden reacomodar las tomas que vienen después.");
        }

        int intervalo = desde.Medicamento.IntervaloHoras!.Value;
        var referencia = desde.HoraDeReferencia;
        var movidas = new List<Toma>();

        foreach (var toma in ordenadas)
        {
            if (toma.Estado == EstadoToma.Pendiente)
            {
                var minima = referencia.AddHours(intervalo);
                if (minima > toma.FechaHoraProgramada)
                {
                    toma.Reprogramar(minima);
                    movidas.Add(toma);
                }
            }

            referencia = toma.HoraDeReferencia;
        }

        return movidas;
    }

    /// <summary>
    /// Vuelve las tomas sin respuesta a la hora configurada en el pastillero (hora del momento más los intervalos).
    /// Como el intervalo desde la última toma queda más corto, hay que confirmarlo: sin confirmar lanza
    /// <see cref="IntervaloMasCortoException"/> y no cambia nada. Si ya están en horario, no hace nada.
    /// </summary>
    /// <param name="pastillero">El pastillero donde está cargado el medicamento.</param>
    /// <param name="tomas">Las tomas a devolver a su horario (normalmente, las de la próxima jornada).</param>
    /// <param name="confirmado">true si el usuario ya aceptó el aviso.</param>
    /// <returns>Las tomas a las que se les cambió la hora.</returns>
    /// <exception cref="DatoInvalidoException">Si alguna toma es de un medicamento que no está en el pastillero.</exception>
    /// <exception cref="IntervaloMasCortoException">Si hay que mover alguna toma y no se confirmó.</exception>
    public static IReadOnlyList<Toma> VolverAlHorarioConfigurado(Pastillero pastillero, IEnumerable<Toma> tomas, bool confirmado)
    {
        if (pastillero is null || tomas is null)
            throw new DatoInvalidoException("Faltan el pastillero o las tomas.");

        // Tupla con cada toma pendiente que hay que mover y su hora nueva.
        var cambios = new List<(Toma Toma, DateTime Hora)>();

        foreach (var toma in tomas)
        {
            if (!pastillero.Casilleros.Any(c => c.Medicamentos.Contains(toma.Medicamento)))
                throw new DatoInvalidoException("Ese medicamento no está cargado en este pastillero.");

            if (toma.Estado != EstadoToma.Pendiente)
                continue;

            var configurada = pastillero.HoraConfiguradaDe(toma);
            if (configurada != toma.FechaHoraProgramada)
                cambios.Add((toma, configurada));
        }

        if (cambios.Count == 0)
            return Array.Empty<Toma>();

        if (!confirmado)
            throw new IntervaloMasCortoException(cambios[0].Toma.Medicamento.IntervaloHoras ?? 0);

        foreach (var (toma, hora) in cambios)
        {
            toma.Reprogramar(hora);
        }

        return cambios.Select(c => c.Toma).ToList();
    }

    // Una toma es posterior si es de una jornada más nueva, o de la misma con un número mayor.
    private static bool EsPosterior(Toma toma, Toma referencia)
    {
        return toma.Jornada > referencia.Jornada
            || (toma.Jornada == referencia.Jornada && toma.NumeroDeToma > referencia.NumeroDeToma);
    }
}
