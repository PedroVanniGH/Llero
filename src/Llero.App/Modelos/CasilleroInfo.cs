namespace Llero.App.Modelos;

/// <summary>MomentoId identifica el momento de esta cajita dentro de PastilleroInfo.Momentos.</summary>
public record CasilleroInfo(Guid Id, DayOfWeek? Dia, Guid MomentoId, IReadOnlyList<MedicamentoInfo> Medicamentos);
