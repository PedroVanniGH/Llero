using Llero.App.Controles;
using Llero.Dominio.Entidades;

namespace Llero.App.VistasModelo;

/// <summary>
/// Textos del horario de un medicamento ("Cada 8 horas · 3 tomas", "Lunes, miércoles y viernes").
/// Los usan la lista de medicamentos, el formulario y las recetas.
/// </summary>
public static class TextosDeMedicamento
{
    // La semana empieza el lunes, como en el pastillero.
    public static readonly DayOfWeek[] SemanaDesdeLunes =
    {
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
        DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
    };

    public static string NombreTipo(TipoMedicamento tipo) => tipo switch
    {
        TipoMedicamento.Pastilla => "Pastilla",
        TipoMedicamento.Capsula => "Cápsula",
        TipoMedicamento.Inyeccion => "Inyección",
        TipoMedicamento.Jarabe => "Jarabe",
        _ => "Gotas"
    };

    /// <summary>"A hora fija" o "Cada 8 horas · 3 tomas por día".</summary>
    public static string Horario(int? intervaloHoras, int? tomasPorJornada)
    {
        if (intervaloHoras is null)
            return "A hora fija";

        string tomas = tomasPorJornada == 1 ? "1 toma por día" : $"{tomasPorJornada} tomas por día";
        return $"Cada {intervaloHoras} horas · {tomas}";
    }

    /// <summary>"Todos los días", o la lista en orden: "Lunes, miércoles y viernes".</summary>
    public static string Dias(IEnumerable<DayOfWeek> dias)
    {
        var elegidos = SemanaDesdeLunes.Where(dias.Contains).ToList();
        if (elegidos.Count == 7)
            return "Todos los días";

        if (elegidos.Count == 0)
            return "Ningún día";

        var nombres = elegidos.Select(d => TextosPastillero.NombreDia(d).ToLowerInvariant()).ToList();
        nombres[0] = TextosPastillero.NombreDia(elegidos[0]);
        return nombres.Count == 1
            ? nombres[0]
            : $"{string.Join(", ", nombres.Take(nombres.Count - 1))} y {nombres[^1]}";
    }

    /// <summary>"Mañana y noche".</summary>
    public static string Partes(IEnumerable<ParteDelDia> partes)
    {
        var nombres = partes.Order().Select(p => TextosPastillero.NombreMomento(p).ToLowerInvariant()).ToList();
        if (nombres.Count == 0)
            return string.Empty;

        nombres[0] = char.ToUpperInvariant(nombres[0][0]) + nombres[0][1..];
        return nombres.Count == 1
            ? nombres[0]
            : $"{string.Join(", ", nombres.Take(nombres.Count - 1))} y {nombres[^1]}";
    }

    /// <summary>"Desde el 14/10/2026" o "Del 14/10/2026 al 21/10/2026".</summary>
    public static string Fechas(DateOnly inicio, DateOnly? fin)
    {
        return fin is null ? $"Desde el {inicio:dd/MM/yyyy}" : $"Del {inicio:dd/MM/yyyy} al {fin:dd/MM/yyyy}";
    }
}
