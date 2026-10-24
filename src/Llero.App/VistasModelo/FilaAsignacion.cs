using Llero.App.Controles;
using Llero.App.Modelos;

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

    public FilaAsignacion(MedicamentoInfo info, DayOfWeek? diaDeLaCajita)
    {
        Info = info;
        Medicamento = new MedicamentoResumen(info);

        // En un pastillero diario la cajita vale para todos los días: no hay nada que avisar.
        bool coincide = diaDeLaCajita is null || info.DiasDeLaSemana.Contains(diaDeLaCajita.Value);
        Aviso = coincide
            ? string.Empty
            : $"{info.Nombre} la configuraste para: {TextosDeMedicamento.Dias(info.DiasDeLaSemana).ToLowerInvariant()}. La podés cargar igual. ¿Querés sumar el {TextosPastillero.NombreDia(diaDeLaCajita).ToLowerInvariant()} a sus días?";
    }
}
