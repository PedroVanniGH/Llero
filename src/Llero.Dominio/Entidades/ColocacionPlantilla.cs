namespace Llero.Dominio.Entidades;

public record ColocacionPlantilla(Guid Id, DayOfWeek? Dia, ParteDelDia Parte, Guid MedicamentoId);
