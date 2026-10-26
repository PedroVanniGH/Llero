using Llero.Dominio.Entidades;

namespace Llero.Dominio.Reglas;

/// <summary>
/// Cómo se nombra una cajita en los mensajes del dominio ("del lunes a la mañana").
/// La usan <see cref="Receta"/> y <see cref="Pastillero"/>, así los dos dicen lo mismo.
/// </summary>
internal static class NombresDeCajita
{
    /// <summary>"del lunes a la mañana", o "de la mañana" en el pastillero diario (día null).</summary>
    public static string DeCajita(DayOfWeek? dia, ParteDelDia parte) =>
        dia is null ? $"de {DeParte(parte)}" : $"del {DeDia(dia.Value)} a {DeParte(parte)}";

    public static string DeParte(ParteDelDia parte) => parte switch
    {
        ParteDelDia.Manana => "la mañana",
        ParteDelDia.Mediodia => "el mediodía",
        ParteDelDia.Tarde => "la tarde",
        _ => "la noche"
    };

    public static string DeDia(DayOfWeek dia) => dia switch
    {
        DayOfWeek.Monday => "lunes",
        DayOfWeek.Tuesday => "martes",
        DayOfWeek.Wednesday => "miércoles",
        DayOfWeek.Thursday => "jueves",
        DayOfWeek.Friday => "viernes",
        DayOfWeek.Saturday => "sábado",
        _ => "domingo"
    };
}
