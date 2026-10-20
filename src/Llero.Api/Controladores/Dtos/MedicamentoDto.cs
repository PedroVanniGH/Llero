using Llero.Dominio.Entidades;

namespace Llero.Api.Controladores.Dtos;

public record MedicamentoDto(
    Guid Id, Guid PerfilId, string Nombre, string Dosis, string Color, FormaMedicamento Forma,
    int? IntervaloHoras, int? TomasPorJornada, IReadOnlyCollection<DayOfWeek> DiasDeLaSemana,
    DateOnly FechaInicio, DateOnly? FechaFin, int Stock, int UmbralReposicion, string Indicaciones, bool EstaDeBaja = false)
{
    public static MedicamentoDto Desde(Medicamento medicamento) => new(
        medicamento.Id, medicamento.PerfilId, medicamento.Nombre, medicamento.Dosis,
        medicamento.Color, medicamento.Forma, medicamento.IntervaloHoras, medicamento.TomasPorJornada,
        medicamento.DiasDeLaSemana.OrderBy(dia => dia).ToArray(), medicamento.FechaInicio,
        medicamento.FechaFin, medicamento.Stock, medicamento.UmbralReposicion, medicamento.Indicaciones, medicamento.EstaDeBaja);
}
