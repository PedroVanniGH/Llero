using Llero.Dominio.Entidades;

namespace Llero.Dominio.Reglas;

/// <summary>
/// Calcula qué alarmas programar en el teléfono (diseño §7): una alarma por horario, no por toma, y cada
/// una suena dos veces si nadie responde. Usa las mismas cuentas de <see cref="ConfiguracionAlarma"/> que
/// /revisar-tomas, así el teléfono deja de sonar justo cuando el servidor marca la toma "Sin confirmar".
/// Es estática porque no guarda estado: recibe las tomas y devuelve la lista.
/// </summary>
public static class AgendaDeAlarmas
{
    /// <summary>
    /// Las alarmas que todavía tienen que sonar, ordenadas por hora.
    /// </summary>
    /// <param name="tomas">Tomas descargadas; las que ya tienen respuesta se ignoran.</param>
    /// <param name="ahora">Momento actual en UTC: los sonidos anteriores ya no se programan.</param>
    public static IReadOnlyList<AlarmaProgramada> Planificar(IEnumerable<TomaParaAlarma> tomas, ConfiguracionAlarma configuracion, DateTime ahora)
    {
        // Cada toma que espera respuesta, con la hora en que empieza a sonar.
        var conInicio = tomas
            .Select(t => (t.TomaId, Inicio: configuracion.InicioDelSonido(t.Estado, t.FechaHoraProgramada, t.FechaHoraRespuesta)))
            .Where(t => t.Inicio is not null);

        var alarmas = new List<AlarmaProgramada>();

        // GroupBy junta las tomas que empiezan a sonar a la misma hora: suenan en una sola alarma.
        foreach (var grupo in conInicio.GroupBy(t => t.Inicio!.Value))
        {
            var ids = grupo.Select(t => t.TomaId).ToList();

            AgregarSiFalta(alarmas, new AlarmaProgramada(grupo.Key, ids, 1), ahora);
            AgregarSiFalta(alarmas, new AlarmaProgramada(configuracion.SegundoSonidoDesde(grupo.Key), ids, 2), ahora);
        }

        return alarmas.OrderBy(a => a.Hora).ThenBy(a => a.NumeroDeSonido).ToList();
    }

    // Un sonido que ya pasó no se programa (Android lo haría sonar enseguida).
    private static void AgregarSiFalta(List<AlarmaProgramada> alarmas, AlarmaProgramada alarma, DateTime ahora)
    {
        if (alarma.Hora >= ahora)
            alarmas.Add(alarma);
    }
}
