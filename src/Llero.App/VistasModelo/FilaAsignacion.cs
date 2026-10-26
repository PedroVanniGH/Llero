using System.Globalization;
using Llero.App.Controles;
using Llero.App.Modelos;
using Llero.Dominio.Reglas;

namespace Llero.App.VistasModelo;

/// <summary>
/// Un medicamento en la pantalla de asignar: el resumen para mostrarlo y, si la cajita es de un día que no está
/// entre los días del medicamento, el aviso. El aviso no impide cargarlo (decisión del equipo del 16/10:
/// el día lo decide la cajita).
/// </summary>
public class FilaAsignacion
{
    public MedicamentoResumen Medicamento { get; }
    public MedicamentoInfo Info { get; }

    /// <summary>Por ejemplo "Magnesio la configuraste para lunes, miércoles y viernes." (vacío si coincide).</summary>
    public string Aviso { get; }

    public bool HayAviso => Aviso.Length > 0;

    /// <summary>
    /// En los cada X horas, las horas que arma Llero desde esta cajita: "Cada 8 horas: desde esta cajita suena a las
    /// 06:00, 14:00 y 22:00." Así se entiende que no hace falta ponerlo en otra cajita del mismo día. Vacío si es a hora fija.
    /// </summary>
    public string Horario { get; }

    public bool HayHorario => Horario.Length > 0;

    /// <summary>
    /// Está en esta cajita y faltan otros días suyos en el mismo momento: se ofrece "Poner en todos sus días".
    /// </summary>
    public bool PuedeCompletarSemana { get; }

    public FilaAsignacion(MedicamentoInfo info, DayOfWeek? diaDeLaCajita, TimeOnly horaDeLaCajita, bool puedeCompletarSemana = false)
    {
        Info = info;
        Medicamento = new MedicamentoResumen(info);
        PuedeCompletarSemana = puedeCompletarSemana;
        Horario = TextoHorario(info, horaDeLaCajita);

        // En un pastillero diario la cajita vale para todos los días: no hay nada que avisar.
        bool coincide = diaDeLaCajita is null || info.DiasDeLaSemana.Contains(diaDeLaCajita.Value);
        Aviso = coincide
            ? string.Empty
            : $"{info.Nombre} la configuraste para: {TextosDeMedicamento.Dias(info.DiasDeLaSemana).ToLowerInvariant()}. La podés cargar igual. ¿Querés sumar el {TextosPastillero.NombreDia(diaDeLaCajita).ToLowerInvariant()} a sus días?";
    }

    private static string TextoHorario(MedicamentoInfo info, TimeOnly horaDeLaCajita)
    {
        if (info.IntervaloHoras is not int intervalo)
            return string.Empty;

        // Misma cuenta que usa el dominio para generar las tomas.
        var horas = HorarioCadaXHoras.HorasDeLaJornada(horaDeLaCajita, intervalo, info.TomasPorJornada ?? 1)
            .Select(h => h.ToString("HH:mm", CultureInfo.InvariantCulture))
            .ToList();
        string listado = horas.Count == 1 ? horas[0] : $"{string.Join(", ", horas.Take(horas.Count - 1))} y {horas[^1]}";
        return $"Cada {intervalo} horas: desde esta cajita suena a las {listado}.";
    }
}
