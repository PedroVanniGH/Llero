using Llero.Dominio.Entidades;

namespace Llero.Api.Controladores.Dtos;

/// <summary>
/// Una receta con quién la emitió y su estado. Las anuladas también se devuelven: son el historial.
/// </summary>
public record RecetaDto(
    Guid Id, Guid PerfilId, string ProfesionalUsuarioId, string ProfesionalNombre,
    DateTime FechaHoraEmision, string Observaciones,
    DateTime? FechaHoraAplicacion, DateTime? FechaHoraAnulacion, bool EstaAplicada, bool EstaAnulada, bool LaDejoElPaciente,
    IReadOnlyList<IndicacionDto> Indicaciones)
{
    public static RecetaDto Desde(Receta receta, string profesionalNombre) => new(
        receta.Id, receta.PerfilId, receta.ProfesionalUsuarioId, profesionalNombre,
        receta.FechaHoraEmision, receta.Observaciones,
        receta.FechaHoraAplicacion, receta.FechaHoraAnulacion, receta.EstaAplicada, receta.EstaAnulada, receta.LaDejoElPaciente,
        receta.Indicaciones.Select(IndicacionDto.Desde).ToList());
}
