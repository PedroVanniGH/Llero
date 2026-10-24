using Llero.App.Modelos;
using Llero.Dominio.Entidades;

namespace Llero.App.VistasModelo;

/// <summary>
/// Los controles que dibujan pastillas (VistaPastilla y VistaPastillero) reciben entidades del dominio,
/// pero la API devuelve MedicamentoInfo y TomaInfo. Esta clase arma la entidad solo para dibujarla:
/// nunca se guarda ni se manda a la API.
/// </summary>
public static class MedicamentoParaDibujar
{
    // El tipo no llega de la API (hoy siempre es Pastilla) y no se muestra: para dibujar alcanzan la forma y el color.
    public static Medicamento Desde(MedicamentoInfo info)
    {
        return new Medicamento(
            info.PerfilId, TipoMedicamento.Pastilla, info.Nombre, info.Dosis, info.Color, info.Forma,
            info.IntervaloHoras, info.TomasPorJornada, info.DiasDeLaSemana, info.FechaInicio, info.FechaFin,
            info.Stock, info.UmbralReposicion, info.Indicaciones);
    }

    /// <summary>Una pastilla con ese color y esa forma, por ejemplo para la vista previa del formulario o una toma del historial.</summary>
    public static Medicamento Muestra(string color, FormaMedicamento forma)
    {
        // El perfil y los demás datos no importan para dibujar, pero el dominio los valida: van valores fijos válidos.
        return new Medicamento(
            Guid.NewGuid(), TipoMedicamento.Pastilla, "Vista previa", "1", color, forma,
            intervaloHoras: null, tomasPorJornada: null, Enum.GetValues<DayOfWeek>(),
            DateOnly.FromDateTime(DateTime.Today), fechaFin: null, stock: 0, umbralReposicion: 0, indicaciones: string.Empty);
    }
}
