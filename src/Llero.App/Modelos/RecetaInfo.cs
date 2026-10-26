namespace Llero.App.Modelos;

/// <summary>
/// Una receta, como la devuelve la API (RecetaDto). Las anuladas también llegan: la App las muestra en el historial.
/// </summary>
public record RecetaInfo(
    Guid Id, Guid PerfilId, string ProfesionalUsuarioId, string ProfesionalNombre,
    DateTime FechaHoraEmision, string Observaciones,
    DateTime? FechaHoraAplicacion, DateTime? FechaHoraAnulacion, bool EstaAplicada, bool EstaAnulada,
    IReadOnlyList<IndicacionInfo> Indicaciones, bool LaDejoElPaciente = false)
{
    /// <summary>Vigente y todavía sin aplicar: la que el paciente puede aplicar.</summary>
    public bool EstaPendienteDeAplicar => !EstaAplicada && !EstaAnulada;
}
