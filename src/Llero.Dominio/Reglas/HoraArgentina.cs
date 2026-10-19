namespace Llero.Dominio.Reglas;

/// <summary>
/// Convierte entre la hora argentina (la que ve y configura el usuario) y UTC (como se guardan las tomas).
/// Argentina usa UTC−3 todo el año: no tiene horario de verano desde 2009.
/// </summary>
public static class HoraArgentina
{
    private static readonly TimeSpan DiferenciaConUtc = TimeSpan.FromHours(-3);

    /// <summary>
    /// Pasa un día y una hora de Argentina al mismo instante en UTC.
    /// Por ejemplo, 5/10 a las 12:00 en Argentina es 5/10 a las 15:00 UTC.
    /// </summary>
    public static DateTime AUtc(DateOnly fecha, TimeOnly hora)
    {
        return new DateTimeOffset(fecha.ToDateTime(hora), DiferenciaConUtc).UtcDateTime;
    }

    /// <summary>
    /// El día de hoy en Argentina. Entre las 21:00 y la medianoche, en UTC ya es el día siguiente.
    /// </summary>
    public static DateOnly Hoy(DateTime utcAhora)
    {
        return DateOnly.FromDateTime(ALocal(utcAhora));
    }

    /// <summary>
    /// Pasa un instante en UTC a la hora argentina, para mostrárselo al usuario.
    /// </summary>
    public static DateTime ALocal(DateTime utc)
    {
        return DateTime.SpecifyKind(utc + DiferenciaConUtc, DateTimeKind.Unspecified);
    }
}
