using Llero.Dominio.Entidades;

namespace Llero.Api.Controladores.Dtos;

public record PlantillaPastilleroDto(Guid Id, Guid PerfilId, string Nombre, DisenoPastillero Diseno,
    ModalidadPastillero Modalidad, TipoDistribucionPastillero TipoDistribucion, FormaPastillero Forma,
    int? FilasPersonalizadas, int? ColumnasPersonalizadas,
    IReadOnlyList<MomentoPlantilla> Momentos, IReadOnlyList<ColocacionPlantilla> Colocaciones)
{
    public static PlantillaPastilleroDto Desde(PlantillaPastillero plantilla) => new(
        plantilla.Id, plantilla.PerfilId, plantilla.Nombre, plantilla.Diseno, plantilla.Modalidad,
        plantilla.TipoDistribucion, plantilla.Forma, plantilla.FilasPersonalizadas, plantilla.ColumnasPersonalizadas,
        plantilla.Momentos.ToArray(), plantilla.Colocaciones.ToArray());
}
