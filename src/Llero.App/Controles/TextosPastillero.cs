using Llero.Dominio.Entidades;

namespace Llero.App.Controles;

/// <summary>
/// Nombres en español de días y momentos, y el orden en que se muestran (la semana empieza el lunes).
/// Están escritos acá y no se toman de la cultura del teléfono porque la app es solo en español.
/// </summary>
public static class TextosPastillero
{
    // DayOfWeek empieza en domingo; en Argentina la semana del pastillero empieza el lunes.
    private static readonly DayOfWeek[] SemanaDesdeLunes =
    {
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
        DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
    };

    public static string NombreDia(DayOfWeek? dia) => dia switch
    {
        DayOfWeek.Monday => "Lunes",
        DayOfWeek.Tuesday => "Martes",
        DayOfWeek.Wednesday => "Miércoles",
        DayOfWeek.Thursday => "Jueves",
        DayOfWeek.Friday => "Viernes",
        DayOfWeek.Saturday => "Sábado",
        DayOfWeek.Sunday => "Domingo",
        _ => "Todos los días"
    };

    public static string AbreviaturaDia(DayOfWeek? dia) => dia is null ? "Diario" : NombreDia(dia)[..3];

    public static string NombreMomento(MomentoDia momento) => momento switch
    {
        MomentoDia.Manana => "Mañana",
        MomentoDia.Mediodia => "Mediodía",
        MomentoDia.Tarde => "Tarde",
        _ => "Noche"
    };

    public static string Hora(TimeOnly hora) => hora.ToString("HH:mm");

    private static readonly string[] Meses =
    {
        "enero", "febrero", "marzo", "abril", "mayo", "junio",
        "julio", "agosto", "septiembre", "octubre", "noviembre", "diciembre"
    };

    /// <summary>Por ejemplo: "Martes 14 de octubre".</summary>
    public static string FechaLarga(DateTime fecha) => $"{NombreDia(fecha.DayOfWeek)} {fecha.Day} de {Meses[fecha.Month - 1]}";

    /// <summary>Los días del pastillero en el orden en que se dibujan. El diario tiene uno solo (null).</summary>
    public static IReadOnlyList<DayOfWeek?> DiasEnOrden(Pastillero pastillero)
    {
        return pastillero.Modalidad == ModalidadPastillero.Semanal
            ? SemanaDesdeLunes.Select(d => (DayOfWeek?)d).ToList()
            : new DayOfWeek?[] { null };
    }

    /// <summary>Los casilleros en orden de lectura: por día (desde el lunes) y dentro de cada día por momento.</summary>
    public static IReadOnlyList<Casillero> CasillerosEnOrden(Pastillero pastillero)
    {
        var dias = DiasEnOrden(pastillero).ToList();

        return pastillero.Casilleros
            .OrderBy(c => dias.IndexOf(c.Dia))
            .ThenBy(c => c.Momento.Identificador)
            .ToList();
    }

    /// <summary>Por ejemplo: "Lunes, Mañana (08:00)".</summary>
    public static string DescribirCasillero(Casillero casillero)
    {
        return $"{NombreDia(casillero.Dia)}, {NombreMomento(casillero.Momento.Identificador)} ({Hora(casillero.Momento.HoraConfigurada)})";
    }
}
