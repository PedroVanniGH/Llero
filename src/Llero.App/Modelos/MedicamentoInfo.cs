using Llero.Dominio.Entidades;

namespace Llero.App.Modelos;

/// <summary>Datos recibidos de MedicamentoDto de la API, sin reconstruir una entidad del dominio.</summary>
public record MedicamentoInfo(
    Guid Id, Guid PerfilId, string Nombre, string Dosis, string Color, FormaMedicamento Forma,
    int? IntervaloHoras, int? TomasPorJornada, IReadOnlyCollection<DayOfWeek> DiasDeLaSemana,
    DateOnly FechaInicio, DateOnly? FechaFin, int Stock, int UmbralReposicion, string Indicaciones, bool EstaDeBaja = false,
    Guid? RecetaId = null)
{
    /// <summary>Lo indicó un profesional: la pantalla no deja cambiar el nombre, la dosis, las indicaciones ni el horario.</summary>
    public bool FueIndicadoPorProfesional => RecetaId is not null;
}
