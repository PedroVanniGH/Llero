using Llero.Dominio.Entidades;

namespace Llero.Api.Controladores.Dtos;

/// <summary>RecetaId no es null si lo indicó un profesional: la App bloquea el nombre, la dosis y el horario.</summary>
public record MedicamentoDto(
    Guid Id, Guid PerfilId, string Nombre, string Dosis, string Color, FormaMedicamento Forma,
    int? IntervaloHoras, int? TomasPorJornada, IReadOnlyCollection<DayOfWeek> DiasDeLaSemana,
    DateOnly FechaInicio, DateOnly? FechaFin, int Stock, int UmbralReposicion, string Indicaciones, bool EstaDeBaja = false,
    Guid? RecetaId = null)
{
    public static MedicamentoDto Desde(Medicamento medicamento) => new(
        medicamento.Id, medicamento.PerfilId, medicamento.Nombre, medicamento.Dosis,
        medicamento.Color, medicamento.Forma, medicamento.IntervaloHoras, medicamento.TomasPorJornada,
        medicamento.DiasDeLaSemana.OrderBy(dia => dia).ToArray(), medicamento.FechaInicio,
        medicamento.FechaFin, medicamento.Stock, medicamento.UmbralReposicion, medicamento.Indicaciones, medicamento.EstaDeBaja,
        medicamento.RecetaId);
}
